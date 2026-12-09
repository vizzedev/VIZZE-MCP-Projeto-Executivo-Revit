// SKILL EXECUTIVO REVIT — 6.6 Legenda da planta de hidro e gás (aprovada pelo arquiteto, 09/12/2026)
// send_code_to_revit · transactionMode "none"
// Legenda própria "LEGENDA HIDRO E GÁS" com quatro linhas, cada uma com o símbolo (componente de legenda) e o nome ao lado:
//   PONTO DE ÁGUA FRIA       — VIZZE_PONTOS HIDRÁULICOS, tipo com "FRIA" e sem "QUENTE" (antigo "Ponto Agua")
//   PONTO DE ÁGUA QUENTE     — VIZZE_PONTOS HIDRÁULICOS, tipo com "QUENTE"
//   PONTO DE ESGOTO          — VIZZE_PONTO ESGOTO (o template ainda não tem: a linha sai só com o texto)
//   PONTO DE GÁS             — VIZZE_PONTO GÁS
//   Nomes pela config\nomenclatura.json (ponto_hidraulico, ponto_esgoto, ponto_gas). Símbolo que não existe no projeto:
//   a linha sai só com o texto e o relatório avisa.
// O Revit não cria vista de legenda do zero: a rotina duplica uma legenda do projeto (de preferência uma com componente de
//   legenda, que é copiado para os símbolos), apaga o conteúdo e monta as linhas. Sem nenhuma legenda no projeto → avisa e para.
// parameters[0] = "refazer" apaga e refaz a "LEGENDA HIDRO E GÁS" se já existir
// parameters[1] = folhas onde pôr a legenda, separadas por ";" (vazio = folhas com uma vista "HIDRO E GÁS"), canto inferior direito
// Uma transação "Skill: legenda hidro". Não salva.
Func<int, string> P = i => parameters != null && parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
Func<double, double> MM = v => v / 304.8;
var log = new System.Text.StringBuilder();
/* nomenclatura única do escritório (config\nomenclatura.json): procura o nome VIZZE_ e depois os antigos, nessa ordem;
   sem o json usa a lista escrita no script. Avisa quando acha só um nome antigo. */
var __nomesVZ = new Dictionary<string, string[]>();
try {
    var __pastasVZ = new List<string>();
    var __cfgVZ = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SkillExecutivoRevit", "config.json");
    if (System.IO.File.Exists(__cfgVZ)) using (var __j = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(__cfgVZ))) {
        System.Text.Json.JsonElement __p;
        if (__j.RootElement.TryGetProperty("pastaBase", out __p) && __p.ValueKind == System.Text.Json.JsonValueKind.String) { __pastasVZ.Add(System.IO.Path.Combine(__p.GetString(), "config")); __pastasVZ.Add(System.IO.Path.Combine(__p.GetString(), "skill", "config")); }
    }
    __pastasVZ.Add(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VZExecutivo", "rotinas"));
    var __arqVZ = __pastasVZ.Select(p => System.IO.Path.Combine(p, "nomenclatura.json")).FirstOrDefault(System.IO.File.Exists);
    if (__arqVZ != null) using (var __j = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(__arqVZ))) {
        foreach (var __k in __j.RootElement.EnumerateObject()) {
            if (__k.Value.ValueKind != System.Text.Json.JsonValueKind.Object) continue;
            var __l = new List<string>(); System.Text.Json.JsonElement __v;
            if (__k.Value.TryGetProperty("nome", out __v) && __v.ValueKind == System.Text.Json.JsonValueKind.String) __l.Add(__v.GetString());
            if (__k.Value.TryGetProperty("antigos", out __v) && __v.ValueKind == System.Text.Json.JsonValueKind.Array)
                foreach (var __a in __v.EnumerateArray()) if (__a.ValueKind == System.Text.Json.JsonValueKind.String) __l.Add(__a.GetString());
            if (__l.Count > 0) __nomesVZ[__k.Name] = __l.ToArray();
        }
    }
} catch { }
Func<string, string[], string[]> NomesVZ = (chave, padrao) => { string[] l; return __nomesVZ.TryGetValue(chave, out l) ? l : padrao; };
var __avisadosVZ = new HashSet<string>();
Action<string, string> AvisoNomeVZ = (usado, novo) => { if (!string.Equals(usado, novo, StringComparison.OrdinalIgnoreCase) && __avisadosVZ.Add(usado)) log.AppendLine("⚠ nome antigo em uso: \"" + usado + "\" (o padrão agora é \"" + novo + "\")"); };
Func<IEnumerable<Element>, string[], Element> AcharNomeVZ = (els, nomes) => {
    var lista = els.ToList();
    foreach (var n in nomes) {
        var e = lista.FirstOrDefault(x => string.Equals((x is FamilySymbol ? ((FamilySymbol)x).FamilyName : x.Name ?? "").Trim(), n.Trim(), StringComparison.OrdinalIgnoreCase));
        if (e != null) { AvisoNomeVZ(n, nomes[0]); return e; }
    }
    return null;
};
Func<string, string> SemAc = s => new string((s ?? "").Normalize(System.Text.NormalizationForm.FormD).Where(ch => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray()).ToUpper();
const string NOME = "LEGENDA HIDRO E GÁS";
var simb = new FilteredElementCollector(document).OfClass(typeof(FamilySymbol)).Cast<FamilySymbol>().ToList();
Func<string, string[], Func<FamilySymbol, bool>, FamilySymbol> Simb = (chave, padrao, filtro) => {
    var nomesF = NomesVZ(chave, padrao).Select(SemAc).ToList();
    foreach (var nf in nomesF) { var achou = simb.Where(fs => SemAc(fs.FamilyName) == nf && filtro(fs)).OrderBy(fs => fs.Name).FirstOrDefault(); if (achou != null) return achou; }
    return null; };
var linhas = new List<Tuple<string, FamilySymbol>> {
    Tuple.Create("PONTO DE ÁGUA FRIA", Simb("ponto_hidraulico", new[] { "VIZZE_PONTOS HIDRÁULICOS", "Ponto Agua" }, fs => SemAc(fs.Name).Contains("FRIA") && !SemAc(fs.Name).Contains("QUENTE"))),
    Tuple.Create("PONTO DE ÁGUA QUENTE", Simb("ponto_hidraulico", new[] { "VIZZE_PONTOS HIDRÁULICOS", "Ponto Agua" }, fs => SemAc(fs.Name).Contains("QUENTE"))),
    Tuple.Create("PONTO DE ESGOTO", Simb("ponto_esgoto", new[] { "VIZZE_PONTO ESGOTO" }, fs => true)),
    Tuple.Create("PONTO DE GÁS", Simb("ponto_gas", new[] { "VIZZE_PONTO GÁS" }, fs => true)) };
foreach (var l in linhas.Where(l => l.Item2 == null)) log.AppendLine("⚠ " + l.Item1 + ": símbolo não existe no projeto — linha só com o texto");
var legendas = new FilteredElementCollector(document).OfClass(typeof(View)).Cast<View>().Where(v => !v.IsTemplate && v.ViewType == ViewType.Legend).ToList();
var existente = legendas.FirstOrDefault(v => SemAc(v.Name) == SemAc(NOME));
if (existente != null && P(0).ToLower() != "refazer") return "\"" + NOME + "\" já existe — use \"refazer\".";
Func<View, List<Element>> Comps = v => new FilteredElementCollector(document, v.Id).OfCategory(BuiltInCategory.OST_LegendComponents).WhereElementIsNotElementType().ToList();
var base0 = legendas.Where(v => v != existente).OrderByDescending(v => Comps(v).Count > 0).FirstOrDefault();
if (base0 == null) return log + "Nada feito: o projeto não tem nenhuma vista de legenda para duplicar (o Revit não cria legenda do zero).";
var tiposT = new FilteredElementCollector(document).OfClass(typeof(TextNoteType)).Cast<TextNoteType>().ToList();
var tTxt = AcharNomeVZ(tiposT.Cast<Element>(), NomesVZ("texto_arial_1_8_cinza", new[] { "VIZZE_TEXTO ARIAL 1,8 CINZA", "ARIAL 1,8mm PRETO" })) as TextNoteType ?? tiposT.First();
var tTit = AcharNomeVZ(tiposT.Cast<Element>(), NomesVZ("texto_arial_2_5_preto", new[] { "VIZZE_TEXTO ARIAL 2,5 PRETO" })) as TextNoteType ?? tTxt;
View leg;
using (var t = new Transaction(document, "Skill: legenda hidro")) {
    t.Start();
    if (existente != null) document.Delete(existente.Id);
    leg = document.GetElement(base0.Duplicate(ViewDuplicateOption.WithDetailing)) as View; leg.Name = NOME;
    var modelo = Comps(leg).FirstOrDefault();
    var resto = new FilteredElementCollector(document, leg.Id).WhereElementIsNotElementType().Where(e => (modelo == null || e.Id != modelo.Id) && e.OwnerViewId == leg.Id && e.Category != null).Select(e => e.Id).ToList();
    if (resto.Count > 0) document.Delete(resto);
    double esc = leg.Scale, passo = MM(12) * esc; int i = 0; bool modeloUsado = false;
    TextNote.Create(document, leg.Id, new XYZ(0, passo, 0), NOME, new TextNoteOptions(tTit.Id) { HorizontalAlignment = HorizontalTextAlignment.Left });
    foreach (var l in linhas) {
        var fs = l.Item2;
        if (fs != null && modelo == null) log.AppendLine("⚠ " + l.Item1 + ": nenhuma legenda do projeto tem componente para copiar — linha só com o texto");
        else if (fs != null) {
            Element c = !modeloUsado ? modelo : document.GetElement(ElementTransformUtils.CopyElement(document, modelo.Id, XYZ.Zero).First());
            var prm = c.get_Parameter(BuiltInParameter.LEGEND_COMPONENT); bool ok = false;
            try { ok = prm != null && !prm.IsReadOnly && prm.Set(fs.Id); } catch { ok = false; }
            if (!ok) { log.AppendLine("⚠ " + l.Item1 + ": " + fs.FamilyName + " : " + fs.Name + " não aceito como componente de legenda — linha só com o texto"); if (modeloUsado) document.Delete(c.Id); }
            else {
                modeloUsado = true; document.Regenerate();
                var b = c.get_BoundingBox(leg); var alvo = new XYZ(0, -i * passo, 0);
                if (b != null) ElementTransformUtils.MoveElement(document, c.Id, alvo - new XYZ((b.Min.X + b.Max.X) / 2, (b.Min.Y + b.Max.Y) / 2, 0));
            }
        }
        TextNote.Create(document, leg.Id, new XYZ(MM(10) * esc, -i * passo, 0), l.Item1, new TextNoteOptions(tTxt.Id) { HorizontalAlignment = HorizontalTextAlignment.Left, VerticalAlignment = VerticalTextAlignment.Middle });
        log.AppendLine("  " + l.Item1 + (fs != null ? " (" + fs.FamilyName + " : " + fs.Name + ")" : " (só texto)")); i++;
    }
    if (modelo != null && !modeloUsado) document.Delete(modelo.Id);
    /* folhas */
    var folhas = new FilteredElementCollector(document).OfClass(typeof(ViewSheet)).Cast<ViewSheet>().ToList();
    var alvoF = P(1) != "" ? folhas.Where(s => P(1).Split(';').Select(x => x.Trim()).Contains(s.Name) || P(1).Split(';').Select(x => x.Trim()).Contains(s.SheetNumber)).ToList()
        : folhas.Where(s => s.GetAllPlacedViews().Select(id => document.GetElement(id) as View).Any(v => v != null && SemAc(v.Name).Contains("HIDRO E GAS"))).ToList();
    foreach (var s in alvoF) {
        var o = s.Outline; var vp = Viewport.Create(document, s.Id, leg.Id, XYZ.Zero); document.Regenerate();
        var bo = vp.GetBoxOutline(); double w = bo.MaximumPoint.X - bo.MinimumPoint.X, h = bo.MaximumPoint.Y - bo.MinimumPoint.Y;
        vp.SetBoxCenter(new XYZ(o.Max.U - MM(200) - w / 2, o.Min.V + MM(60) + h / 2, 0));
        log.AppendLine("legenda na folha " + s.SheetNumber + " - " + s.Name + " (confira a posição)");
    }
    if (alvoF.Count == 0) log.AppendLine("nenhuma folha com a planta HIDRO E GÁS — legenda criada sem folha");
    t.Commit();
}
return NOME + ":\n" + log.ToString();
