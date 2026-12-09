// SKILL EXECUTIVO REVIT — Manutenção: padroniza os nomes do escritório para a nomenclatura única "VIZZE_" (MAIÚSCULAS)
// send_code_to_revit · transactionMode "none"
// Lê config/nomenclatura_tabela.tsv (classe, família antiga, nome antigo, nome novo) e renomeia, no documento indicado,
// cada item da tabela que existir nele. A convenção e a tabela completa estão em references/nomenclatura.md.
// NUNCA rodar no template master da rede: o modo "aplicar" recusa documento aberto de unidade de rede (P:\, \\servidor).
// Trabalhe numa cópia local e use "salvar como" para gerar a versão nova; a troca do master é decisão do responsável.
// parameters[0] = caminho do documento (.rte/.rvt) — se já estiver aberto, usa o aberto; senão abre em segundo plano.
//                 Vazio = documento ativo.
// parameters[1] = "simular" (padrão: só lista o que mudaria, sem transação) | "aplicar"
// parameters[2] = caminho de config/nomenclatura_tabela.tsv
// parameters[3] = (opcional, só "aplicar") caminho para "Salvar como" depois de renomear (não sobrescreve arquivo existente)
// parameters[4] = (opcional) classes a tratar, separadas por ";" (padrão: todas). Ex.: "DimensionType;TextNoteType"
// Classes: DimensionType, SpotDimensionType, TextNoteType, Family, FamilySymbol, FilledRegionType, LineStyle, FillPattern,
//          LinePattern, ViewTemplate, ViewFilter, ViewFamilyType, Material, WallType, FloorType, CeilingType, RoofType.
// Estilo de linha não tem renomear na API: cria o estilo novo com a mesma cor, espessura e padrão, passa para ele as linhas e
// apaga o antigo. Se a borda de alguma região preenchida usa o antigo, ele fica (a API não troca o estilo dessas bordas).
// Conflito (já existe outro item com o nome novo, ou dois antigos indo para o mesmo novo): não renomeia, só avisa.
// Exceção: linhas da tabela marcadas UNIFICAR (decisão do arquiteto): os elementos passam para um tipo só e o duplicado
// é apagado (no modo simular, só lista).
// Uma transação "Skill: padronizar nomes" (Ctrl+Z desfaz, se não salvar como).
Func<int, string> P = i => parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
var caminhoDoc = P(0); var modo = P(1) == "" ? "simular" : P(1).ToLower(); var caminhoTab = P(2); var salvarComo = P(3);
var classes = P(4) == "" ? null : new HashSet<string>(P(4).Split(';').Select(x => x.Trim()));
if (!System.IO.File.Exists(caminhoTab)) return "ERRO: tabela não encontrada: " + caminhoTab;

Document doc = null; bool abriu = false;
if (caminhoDoc == "") doc = document;
else {
    foreach (Document d in document.Application.Documents)
        if (!d.IsLinked && string.Equals(System.IO.Path.GetFullPath(d.PathName ?? "x"), System.IO.Path.GetFullPath(caminhoDoc), StringComparison.OrdinalIgnoreCase)) { doc = d; break; }
    if (doc == null) { if (!System.IO.File.Exists(caminhoDoc)) return "ERRO: documento não encontrado: " + caminhoDoc; doc = document.Application.OpenDocumentFile(caminhoDoc); abriu = true; }
}
var pathDoc = doc.PathName ?? "";
bool rede = pathDoc.StartsWith(@"\\");
if (!rede && pathDoc.Length > 1 && pathDoc[1] == ':') {   // unidade mapeada de rede (P:, etc.)
    try { var tDi = Type.GetType("System.IO.DriveInfo, System.IO.FileSystem.DriveInfo") ?? Type.GetType("System.IO.DriveInfo");
          rede = tDi.GetProperty("DriveType").GetValue(Activator.CreateInstance(tDi, pathDoc.Substring(0, 1))).ToString() == "Network"; }
    catch { rede = true; }   // na dúvida, trata como rede
}
if (modo == "aplicar" && rede) return "RECUSADO: o documento está numa unidade de rede (" + pathDoc + "). Copie para uma pasta local e rode na cópia.";
if (modo == "aplicar" && salvarComo != "" && System.IO.File.Exists(salvarComo)) return "RECUSADO: já existe " + salvarComo + " (não sobrescrevo).";

// tabela
var tab = new List<string[]>();
foreach (var linha in System.IO.File.ReadAllLines(caminhoTab, System.Text.Encoding.UTF8).Skip(1)) {
    var c = linha.Split('\t'); if (c.Length < 4 || c[2] == c[3]) continue;
    if (classes != null && !classes.Contains(c[0])) continue;
    tab.Add(c);
}
var log = new System.Text.StringBuilder(); var conflitos = new List<string>(); var feitos = new Dictionary<string, int>(); int naoExiste = 0;
Action<string> Ok = cl => { feitos[cl] = (feitos.ContainsKey(cl) ? feitos[cl] : 0) + 1; };

// índices do documento (antes de mudar qualquer nome)
Func<Type, List<Element>> Todos = t => new FilteredElementCollector(doc).OfClass(t).ToElements().ToList();
var porClasse = new Dictionary<string, List<Element>> {
    { "DimensionType", Todos(typeof(DimensionType)).Where(e => !(e is SpotDimensionType)).ToList() },
    { "SpotDimensionType", Todos(typeof(SpotDimensionType)) },
    { "TextNoteType", Todos(typeof(TextNoteType)) },
    { "Family", Todos(typeof(Family)) },
    { "FilledRegionType", Todos(typeof(FilledRegionType)) },
    { "FillPattern", Todos(typeof(FillPatternElement)) },
    { "LinePattern", Todos(typeof(LinePatternElement)) },
    { "ViewTemplate", Todos(typeof(View)).Where(v => ((View)v).IsTemplate).ToList() },
    { "ViewFilter", Todos(typeof(ParameterFilterElement)) },
    { "ViewFamilyType", Todos(typeof(ViewFamilyType)) },
    { "Material", Todos(typeof(Material)) },
    { "WallType", Todos(typeof(WallType)) },
    { "FloorType", Todos(typeof(FloorType)) },
    { "CeilingType", Todos(typeof(CeilingType)) },
    { "RoofType", Todos(typeof(RoofType)) },
    { "AreaScheme", Todos(typeof(AreaScheme)) },   // o tipo de vista de planta de área segue o nome do esquema
};
// grupo de unicidade: para cotas e tipos de vista o Revit exige nome único só dentro da mesma família de sistema
Func<string, Element, string> Grupo = (cl, e) => {
    if (e is DimensionType) return ((DimensionType)e).StyleType.ToString();
    if (e is ViewFamilyType) return ((ViewFamilyType)e).ViewFamily.ToString();
    if (e is FillPatternElement) return ((FillPatternElement)e).GetFillPattern().Target.ToString();
    return "";
};
var catLinhas = doc.Settings.Categories.get_Item(BuiltInCategory.OST_Lines);
var estilos = new Dictionary<string, Category>(StringComparer.Ordinal);
foreach (Category sc in catLinhas.SubCategories) estilos[sc.Name] = sc;
// estilos de linha usados nas bordas das regiões preenchidas (pela geometria na vista dona)
var estiloEmRegioes = new Dictionary<ElementId, int>();
foreach (FilledRegion fr in new FilteredElementCollector(doc).OfClass(typeof(FilledRegion))) {
    var vDono = doc.GetElement(fr.OwnerViewId) as View; if (vDono == null) continue;
    var ge = fr.get_Geometry(new Options { View = vDono }); if (ge == null) continue;
    var usados = new HashSet<ElementId>();
    foreach (var go in ge) { if (go is Curve) usados.Add(go.GraphicsStyleId); else if (go is GeometryInstance) foreach (var g2 in ((GeometryInstance)go).GetInstanceGeometry()) if (g2 is Curve) usados.Add(g2.GraphicsStyleId); }
    foreach (var id in usados) estiloEmRegioes[id] = (estiloEmRegioes.ContainsKey(id) ? estiloEmRegioes[id] : 0) + 1;
}
var familiaPorNome = porClasse["Family"].GroupBy(f => f.Name).ToDictionary(g => g.Key, g => (Family)g.First());

// destino repetido (dois antigos -> mesmo novo, ambos existentes no documento)
var existentes = new List<string[]>();
foreach (var c in tab) {
    bool existe = false;
    if (c[0] == "LineStyle") existe = estilos.ContainsKey(c[2]);
    else if (c[0] == "FamilySymbol") existe = familiaPorNome.ContainsKey(c[1]) && familiaPorNome[c[1]].GetFamilySymbolIds().Any(id => doc.GetElement(id).Name == c[2]);
    else if (porClasse.ContainsKey(c[0])) existe = porClasse[c[0]].Any(e => e.Name == c[2]);
    if (existe) existentes.Add(c); else naoExiste++;
}
var destinoRepetido = new HashSet<string>(existentes.GroupBy(c => c[0] + "|" + (c[0] == "FamilySymbol" ? c[1] : "") + "|" + c[3]).Where(g => g.Count() > 1).SelectMany(g => g.Select(c => c[0] + "|" + c[1] + "|" + c[2])));

Transaction t = null;
if (modo == "aplicar") { t = new Transaction(doc, "Skill: padronizar nomes"); t.Start(); }
try {
    // UNIFICAR (decisão do arquiteto na tabela): nomes diferentes da mesma coisa no mesmo documento viram um tipo só.
    // Fica o que já tem o nome novo; senão o mais usado. Os elementos dos outros passam para ele e os outros são apagados.
    var unificados = new HashSet<string>(); var log2 = new List<string>();
    foreach (var g in tab.Where(c => porClasse.ContainsKey(c[0]) && c.Length > 5 && c[5].Contains("UNIFICAR")).GroupBy(c => c[0] + "|" + c[3])) {
        string cl = g.First()[0], novo = g.First()[3];
        var membros = porClasse[cl].Where(e => e.Name == novo || g.Any(c => c[2] == e.Name)).ToList();
        if (membros.Count < 2) continue;   // um só: renomeia no laço normal
        var uso = membros.ToDictionary(e => e.Id, e => new FilteredElementCollector(doc).WhereElementIsNotElementType().Where(x => x.GetTypeId() == e.Id).Select(x => x.Id).ToList());
        var fica = membros.FirstOrDefault(e => e.Name == novo) ?? membros.OrderByDescending(e => uso[e.Id].Count).First();
        foreach (var e in membros.Where(e => e.Id != fica.Id)) {
            log2.Add(cl + ": UNIFICAR \"" + e.Name + "\" (" + uso[e.Id].Count + " elementos) -> \"" + fica.Name + "\", apagar \"" + e.Name + "\"");
            unificados.Add(cl + "|" + e.Name);
            if (modo == "aplicar") { foreach (var id in uso[e.Id]) doc.GetElement(id).ChangeTypeId(fica.Id); doc.Delete(e.Id); }
        }
        unificados.Add(cl + "|" + fica.Name); unificados.Add(cl + "|" + novo);
        if (fica.Name != novo) { log2.Add(cl + ": " + fica.Name + " -> " + novo); if (modo == "aplicar") fica.Name = novo; }
        foreach (var c in g) unificados.Add(cl + "|" + c[2]);
        Ok(cl);
    }
    foreach (var x in log2) log.AppendLine(x);
    foreach (var c in existentes.OrderBy(c => c[0] == "FamilySymbol" ? 1 : 0)) {
        string cl = c[0], famAnt = c[1], antigo = c[2], novo = c[3];
        if (unificados.Contains(cl + "|" + antigo)) continue;
        if (destinoRepetido.Contains(cl + "|" + famAnt + "|" + antigo)) { conflitos.Add(cl + ": \"" + antigo + "\" -> \"" + novo + "\" (outro nome antigo também vai para este)"); continue; }
        if (cl == "LineStyle") {
            // objetos Category ficam inválidos depois de criar/apagar subcategorias: busca de novo a cada estilo
            var catL = doc.Settings.Categories.get_Item(BuiltInCategory.OST_Lines);
            Category velho = null; foreach (Category sc in catL.SubCategories) if (sc.Name == antigo) velho = sc;
            if (velho == null) { naoExiste++; continue; }
            if (estilos.ContainsKey(novo)) { conflitos.Add(cl + ": \"" + novo + "\" já existe"); continue; }
            var gsVelho = velho.GetGraphicsStyle(GraphicsStyleType.Projection);
            var linhas = new FilteredElementCollector(doc).OfClass(typeof(CurveElement)).Cast<CurveElement>().Where(x => x.LineStyle != null && x.LineStyle.Id == gsVelho.Id).ToList();
            // bordas de regiões preenchidas não têm troca de estilo na API: se alguma usa o antigo, ele fica
            int nRegioes = estiloEmRegioes.ContainsKey(gsVelho.Id) ? estiloEmRegioes[gsVelho.Id] : 0;
            if (modo == "aplicar") {
                var sub = doc.Settings.Categories.NewSubcategory(catL, novo);
                sub.LineColor = velho.LineColor;
                var peso = velho.GetLineWeight(GraphicsStyleType.Projection); if (peso.HasValue) sub.SetLineWeight(peso.Value, GraphicsStyleType.Projection);
                var lpId = velho.GetLinePatternId(GraphicsStyleType.Projection);
                if (lpId != null && lpId != ElementId.InvalidElementId) sub.SetLinePatternId(lpId, GraphicsStyleType.Projection);
                var gsNovo = sub.GetGraphicsStyle(GraphicsStyleType.Projection);
                foreach (var x in linhas) x.LineStyle = gsNovo;
                if (nRegioes == 0) { doc.Delete(velho.Id); estilos.Remove(antigo); }
                estilos[novo] = sub;
            }
            log.AppendLine(cl + ": " + antigo + " -> " + novo + " (" + linhas.Count + " linhas passadas" + (nRegioes > 0 ? "; antigo MANTIDO: borda de " + nRegioes + " região(ões) preenchida(s) usa este estilo — troque a borda e apague o antigo à mão" : "; antigo apagado") + ")"); Ok(cl); continue;
        }
        if (cl == "FamilySymbol") {
            var fam = familiaPorNome[famAnt];
            var simbolos = fam.GetFamilySymbolIds().Select(id => doc.GetElement(id)).ToList();
            var alvo = simbolos.First(s => s.Name == antigo);
            if (simbolos.Any(s => s.Id != alvo.Id && s.Name == novo)) { conflitos.Add(cl + " (" + famAnt + "): \"" + novo + "\" já existe"); continue; }
            if (modo == "aplicar") { try { alvo.Name = novo; } catch (Exception ex) { conflitos.Add(cl + " (" + famAnt + "): \"" + antigo + "\" -> \"" + novo + "\": " + ex.Message); continue; } }
            log.AppendLine(cl + " (" + famAnt + "): " + antigo + " -> " + novo); Ok(cl); continue;
        }
        var lista = porClasse[cl];
        var el = lista.First(e => e.Name == antigo);
        var g = Grupo(cl, el);
        if (lista.Any(e => e.Id != el.Id && e.Name == novo && Grupo(cl, e) == g)) { conflitos.Add(cl + ": \"" + novo + "\" já existe"); continue; }
        if (modo == "aplicar") {
            try {
                if (el is FillPatternElement) {   // troca só de maiúsculas/minúsculas: passa por um nome provisório
                    var fpe = (FillPatternElement)el; var fp = fpe.GetFillPattern();
                    if (string.Equals(antigo, novo, StringComparison.OrdinalIgnoreCase)) { fp.Name = novo + " _"; fpe.SetFillPattern(fp); fp = fpe.GetFillPattern(); }
                    fp.Name = novo; fpe.SetFillPattern(fp);
                }
                else if (el is LinePatternElement) { var lpe = (LinePatternElement)el; var lp = lpe.GetLinePattern(); lp.Name = novo; lpe.SetLinePattern(lp); }
                else el.Name = novo;
            } catch (Exception ex) {
                try { el.Name = novo; } catch { conflitos.Add(cl + ": \"" + antigo + "\" -> \"" + novo + "\": " + ex.Message); continue; }
            }
        }
        log.AppendLine(cl + ": " + antigo + " -> " + novo); Ok(cl);
    }
    if (t != null) t.Commit();
} catch (Exception ex) { if (t != null && t.HasStarted() && !t.HasEnded()) t.RollBack(); return "ERRO (nada foi alterado): " + ex; }

var res = new System.Text.StringBuilder();
res.AppendLine(doc.Title + " — " + (modo == "aplicar" ? "APLICADO" : "SIMULAÇÃO (nada alterado)") + (abriu ? " — aberto em segundo plano" : ""));
res.AppendLine((modo == "aplicar" ? "renomeados: " : "renomearia: ") + feitos.Values.Sum() + " (" + string.Join(", ", feitos.Select(k => k.Key + " " + k.Value)) + ")");
res.AppendLine("conflitos: " + conflitos.Count + (conflitos.Count > 0 ? "\n  " + string.Join("\n  ", conflitos) : ""));
res.AppendLine("linhas da tabela que não existem neste documento: " + naoExiste);
if (modo == "aplicar" && salvarComo != "") {
    doc.SaveAs(salvarComo, new SaveAsOptions { OverwriteExistingFile = false });
    res.AppendLine("salvo como: " + doc.PathName);
}
res.AppendLine("---"); res.Append(log.ToString());
return res.ToString();
