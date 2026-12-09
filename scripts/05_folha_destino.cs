// SKILL EXECUTIVO REVIT — Fase 5: folha de destino no grupo EXECUTIVO (regra do arquiteto, 27/11/2026)
// send_code_to_revit · transactionMode "none" · chamado pelos scripts de montagem quando o número da folha é "auto:<chave>".
// As folhas do caderno ficam nos grupos do Navegador (parâmetro de folha VISTAS = EXECUTIVO, DETALHAMENTO ou PROPOSTA).
// Nunca cria folha solta: usa a folha do grupo EXECUTIVO na posição da chave; se faltar, cria já no grupo (VISTAS =
// EXECUTIVO, ETAPA DO PROJETO e carimbo copiados de uma folha do grupo).
// Ordem do caderno (hidro logo depois de iluminação e tomadas — resposta C5 do arquiteto, 09/12/2026):
// 1 executivo · 2 cobertura + maquetes · 3 cortes · 4 fachadas · 5 iluminação e tomadas · hidro e gás ·
//   forro de cada pavimento · paginação de cada pavimento · ar-condicionado (se houver planta).
//   N = total; numeração i/N. Folhas do grupo com outro total são renumeradas (k/9 → k/N).
// parameters[0] = chave: executivo | cobertura | cortes | fachadas | iluminacao | forro:<PAV> | paginacao:<PAV> | ar | hidro
//   (<PAV> = trecho do nome do nível, ex. TERREO, SUPERIOR)
// Retorno: "<número>|<relatório>"; número vazio = folha não necessária (ex.: ar sem planta de ar).
Func<int, string> P = i => parameters != null && parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
var doc = document;
Func<string, string> Sem = s => new string((s ?? "").Normalize(System.Text.NormalizationForm.FormD).Where(ch => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray()).ToUpper().Trim();
var log = new System.Text.StringBuilder();
var chave = Sem(P(0)).ToLower();
// pavimentos com ambientes, do mais baixo para o mais alto
var pavs = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Rooms).WhereElementIsNotElementType().Cast<SpatialElement>()
    .Where(r => r.Area > 0 && r.Level != null && !Sem(r.Level.Name).Contains("COBERTURA")).Select(r => r.Level).GroupBy(l => l.Id).Select(g => g.First())
    .OrderBy(l => l.Elevation).ToList();
Func<Level, string> Tag = l => Sem(l.Name).Replace("PAV.", "").Replace("PAVIMENTO", "").Replace("N.A", "").Trim();
var vistas = new FilteredElementCollector(doc).OfClass(typeof(ViewPlan)).Cast<View>().Where(v => !v.IsTemplate).Select(v => Sem(v.Name)).ToList();
// cortes e fachadas: 2 vistas por folha (regra 30/11/2026, 05_folhas_cortes_fachadas.cs) — chaves cortes:1, cortes:2 …
var todasV = new FilteredElementCollector(doc).OfClass(typeof(ViewSection)).Cast<ViewSection>().Where(v => !v.IsTemplate).ToList();
int nCortes = todasV.Count(v => v.ViewType == ViewType.Section && (Sem(v.Name).StartsWith("CORTE") || System.Text.RegularExpressions.Regex.IsMatch(v.Name.Trim(), "^[A-Z]$")));
var nomesFach = todasV.Where(v => v.ViewType == ViewType.Elevation && Sem(v.Name).StartsWith("FACHADA")).Select(v => Sem(v.Name)).ToList();
int nFrente = nomesFach.Count(n => n.Contains("FRONTAL") || n.Contains("POSTERIOR"));
int fCortes = Math.Max(1, (nCortes + 1) / 2), fFach = Math.Max(1, (nFrente > 0 ? 1 : 0) + (nomesFach.Count - nFrente + 1) / 2);
var ordem = new List<string> { "executivo", "cobertura" };
for (int q = 1; q <= fCortes; q++) ordem.Add("cortes:" + q);
for (int q = 1; q <= fFach; q++) ordem.Add("fachadas:" + q);
ordem.Add("iluminacao");
if (vistas.Any(n => n.Contains("HIDRO E GAS"))) ordem.Add("hidro");   /* resposta C5 (09/12/2026): logo depois de iluminação e tomadas; HIDROSSANITÁRIO do template não conta */
foreach (var p in pavs) ordem.Add("forro:" + Tag(p));
foreach (var p in pavs) ordem.Add("paginacao:" + Tag(p));
if (vistas.Any(n => n.Contains("AR CONDICIONADO"))) ordem.Add("ar");
int idx = -1;
for (int k = 0; k < ordem.Count && idx < 0; k++) {
    var o = ordem[k];
    if (o == chave || o == chave + ":1") idx = k;   // "cortes" sem número = a primeira folha dos cortes
    else if (o.Contains(":") && chave.Contains(":") && o.Split(':')[0] == chave.Split(':')[0].ToLower()) {
        var a = o.Split(':')[1]; var b = chave.Split(':')[1].ToUpper();
        if (a.Contains(b) || b.Contains(a)) idx = k;
    }
}
if (idx < 0) return "|folha \"" + P(0) + "\" não necessária neste projeto (ordem do caderno: " + string.Join(", ", ordem) + ")";
int N = ordem.Count, I = idx + 1;
var folhas = new FilteredElementCollector(doc).OfClass(typeof(ViewSheet)).Cast<ViewSheet>().Where(s => !s.IsPlaceholder).ToList();
Func<ViewSheet, string> Grupo = s => Sem(s.LookupParameter("VISTAS")?.AsString());
var grupo = folhas.Where(s => Grupo(s) == "EXECUTIVO").ToList();
Func<ViewSheet, int> Pos = s => { var m = System.Text.RegularExpressions.Regex.Match(s.SheetNumber ?? "", @"^\s*(\d+)\s*/\s*(\d+)\s*$"); return m.Success ? int.Parse(m.Groups[1].Value) : -1; };
string numero = I + "/" + N;
using (var t = new Transaction(doc, "Skill: folha de destino " + numero)) {
    t.Start();
    // libera um número ocupado por folha fora do grupo (ex.: folha criada solta antes desta regra)
    Action<string> Liberar = num => {
        foreach (var s in folhas.Where(s => s.SheetNumber == num && Grupo(s) != "EXECUTIVO")) {
            var novo = "SOLTA " + num; int c = 2; while (folhas.Any(x => x.SheetNumber == novo)) novo = "SOLTA" + (c++) + " " + num;
            s.SheetNumber = novo; log.AppendLine("folha fora dos grupos renumerada: " + num + " → " + novo + " (fica vazia e é apagada pela limpeza)");
        }
    };
    // renumera o grupo para o total N
    foreach (var s in grupo.Where(s => Pos(s) > 0).OrderBy(Pos)) {
        var alvo = Pos(s) + "/" + N;
        if (s.SheetNumber != alvo) { Liberar(alvo); var ant = s.SheetNumber; s.SheetNumber = alvo; log.AppendLine("folha do grupo renumerada: " + ant + " → " + alvo); }
    }
    var folha = grupo.FirstOrDefault(s => Pos(s) == I);
    if (folha == null) {
        Liberar(numero);
        var modelo = grupo.OrderBy(Pos).FirstOrDefault();
        var tb = modelo != null ? new FilteredElementCollector(doc, modelo.Id).OfCategory(BuiltInCategory.OST_TitleBlocks).WhereElementIsNotElementType().Cast<FamilyInstance>().FirstOrDefault() : null;
        var tipoCarimbo = tb != null ? tb.Symbol.Id : new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_TitleBlocks).OfClass(typeof(FamilySymbol)).Cast<FamilySymbol>().FirstOrDefault(f => f.FamilyName.ToUpper().Contains("EXECUTIVO"))?.Id;
        if (tipoCarimbo == null) { t.RollBack(); return "|ERRO: carimbo não encontrado"; }
        folha = ViewSheet.Create(doc, tipoCarimbo);
        folha.SheetNumber = numero; folha.Name = "PRANCHA " + I.ToString().PadLeft(2, '0');
        folha.LookupParameter("VISTAS")?.Set("EXECUTIVO");
        var etapa = modelo?.LookupParameter("ETAPA DO PROJETO")?.AsString(); if (!string.IsNullOrEmpty(etapa)) folha.LookupParameter("ETAPA DO PROJETO")?.Set(etapa);
        log.AppendLine("folha criada no grupo EXECUTIVO: " + numero);
    } else log.AppendLine("folha do grupo EXECUTIVO: " + numero);
    t.Commit();
}
return numero + "|" + log.ToString();
