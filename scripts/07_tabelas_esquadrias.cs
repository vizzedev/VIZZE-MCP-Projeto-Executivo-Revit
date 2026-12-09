// SKILL EXECUTIVO REVIT — Fase 7: tabelas de janelas e portas completas e sem quebra errada (regras de 23/11/2026)
// send_code_to_revit · transactionMode "none"
// 1. Preenche ABERTURA e MATERIAL (parâmetros de instância que o template não preenche) a partir do MODELO, nunca inventando:
//    abertura pelo nome da família (PIVOTANTE, DE GIRO, DE CORRER; janela com "NJ Abertura Central" = "DE CORRER - n FOLHAS
//    MÓVEIS"); material pelos parâmetros de material do tipo (Material Porta/Janela/Vidro, Maçaneta, Fechadura), sem "VIZZE_"/"VZ-".
// 2. Larguras de coluna que não quebram cabeçalho (mm) — janelas: ID 14 | LARGURA 29 | ALTURA 24 | PEITORIL 27 | QTD. 17 |
//    ABERTURA 52 | MATERIAL 50 | AMBIENTE 60; portas: ID 14 | LARGURA 29 | ALTURA 24 | QTD. 17 | ABERTURA 30 | MATERIAL 96 |
//    AMBIENTE 85. Colunas achadas pelo cabeçalho.
// 3. Formato uniforme: PEITORIL e AMBIENTE com o estilo da coluna ALTURA; cabeçalho AMBIENTE igual ao de ALTURA.
// parameters[0] = "refazer" sobrescreve ABERTURA/MATERIAL já preenchidos (sem isso, só preenche os vazios)
// Uma transação "Skill: tabelas de esquadrias" (Ctrl+Z desfaz). Não salva.
if (parameters != null && parameters.Length > 0 && ((parameters[0] as string) ?? "").StartsWith("DOC:")) {
    var __c = ((string)parameters[0]).Substring(4).Trim(); Document __d0 = null;
    foreach (Document __d in document.Application.Documents) if (!__d.IsLinked && string.Equals(__d.PathName, __c, StringComparison.OrdinalIgnoreCase)) __d0 = __d;
    if (__d0 == null) return "ERRO: projeto não aberto: " + __c; document = __d0; parameters = parameters.Skip(1).ToArray();
}
var doc = document;
Func<int, string> P = i => parameters != null && parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
bool refazer = P(0).ToLower() == "refazer";
Func<double, double> MM = v => v / 304.8;
var log = new System.Text.StringBuilder();
Func<Element, string, string> Mat = (e, nome) => { var p = e.LookupParameter(nome); if (p == null || p.StorageType != StorageType.ElementId || p.AsElementId() == ElementId.InvalidElementId) return ""; var m = doc.GetElement(p.AsElementId()); return m == null ? "" : m.Name.Replace("VIZZE_", "").Replace("VZ-", "").ToUpper(); };
Func<Element, string, string, bool> Grava = (e, nome, val) => { var p = e.LookupParameter(nome); if (p == null || p.IsReadOnly || p.StorageType != StorageType.String || string.IsNullOrEmpty(val)) return false; if (!refazer && !string.IsNullOrWhiteSpace(p.AsString())) return false; p.Set(val); return true; };
int np = 0, nj = 0; var semDado = new List<string>();
EventHandler<Autodesk.Revit.DB.Events.FailuresProcessingEventArgs> __avisos = (__s, __e) => { __e.GetFailuresAccessor().DeleteAllWarnings(); };
doc.Application.FailuresProcessing += __avisos;
try {
using (var t = new Transaction(doc, "Skill: tabelas de esquadrias")) {
    t.Start();
    foreach (var fi in new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Doors).WhereElementIsNotElementType().Cast<FamilyInstance>()) {
        var fam = fi.Symbol.FamilyName.ToUpper(); var s = fi.Symbol;
        string ab = fam.Contains("PIVOT") ? "PIVOTANTE" : fam.Contains("GIRO") ? "DE GIRO" : fam.Contains("CORRER") ? "DE CORRER" : fam.Contains("CAMAR") ? "CAMARÃO" : fam.Contains("BASCUL") ? "BASCULANTE" : "";
        var extra = new List<string>();
        if (Mat(s, "Material Maçaneta") != "") extra.Add("MAÇANETA " + Mat(s, "Material Maçaneta"));
        if (Mat(s, "Material Fechadura Eletrônica Borda") != "") extra.Add("FECHADURA ELETRÔNICA " + Mat(s, "Material Fechadura Eletrônica Borda"));
        string mp = Mat(s, "Material Porta"); string m = (mp != "" ? "FOLHA " + mp : "") + (extra.Count > 0 ? (mp != "" ? " / " : "") + string.Join(" / ", extra) : "");
        bool a = Grava(fi, "Abertura", ab), b = Grava(fi, "Material", m); if (a || b) np++;
        if (ab == "" || m == "") semDado.Add(s.get_Parameter(BuiltInParameter.WINDOW_TYPE_ID)?.AsString() + " (" + s.FamilyName + ")" + (ab == "" ? " sem abertura" : "") + (m == "" ? " sem material" : ""));
    }
    foreach (var fi in new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Windows).WhereElementIsNotElementType().Cast<FamilyInstance>()) {
        var s = fi.Symbol; var fam = s.FamilyName.ToUpper(); var njp = s.LookupParameter("NJ Abertura Central");
        string ab = njp != null ? "DE CORRER - " + njp.AsValueString() + " FOLHAS MÓVEIS" : fam.Contains("MAXIM") ? "MAXIM-AR" : fam.Contains("BASCUL") ? "BASCULANTE" : fam.Contains("CORRER") ? "DE CORRER" : fam.Contains("FIX") ? "FIXA" : "";
        string mj = Mat(s, "Material Janela"), mv = Mat(s, "Material Vidro"); string m = mj + (mv != "" ? (mj != "" ? " / " : "") + mv : "");
        bool a = Grava(fi, "Tipo de Abertura", ab), b = Grava(fi, "Material da Janela", m); if (a || b) nj++;
        if (ab == "" || m == "") semDado.Add(s.get_Parameter(BuiltInParameter.WINDOW_TYPE_ID)?.AsString() + " (" + s.FamilyName + ")" + (ab == "" ? " sem abertura" : "") + (m == "" ? " sem material" : ""));
    }
    log.AppendLine("ABERTURA/MATERIAL preenchidos: " + np + " porta(s), " + nj + " janela(s)" + (refazer ? " (refazer)" : " (só vazios)"));
    var larg = new Dictionary<string, Dictionary<string, double>> {
        { "JANELA", new Dictionary<string, double> { { "ID", 14 }, { "LARGURA", 29 }, { "ALTURA", 24 }, { "PEITORIL", 27 }, { "QTD.", 17 }, { "ABERTURA", 52 }, { "MATERIAL", 50 }, { "AMBIENTE", 60 } } },
        { "PORTA", new Dictionary<string, double> { { "ID", 14 }, { "LARGURA", 29 }, { "ALTURA", 24 }, { "QTD.", 17 }, { "ABERTURA", 30 }, { "MATERIAL", 96 }, { "AMBIENTE", 85 } } } };
    foreach (var vs in new FilteredElementCollector(doc).OfClass(typeof(ViewSchedule)).Cast<ViewSchedule>().Where(x => !x.IsTemplate && (x.Name.ToUpper().Contains("TABELA DE JANELA") || x.Name.ToUpper().Contains("TABELA DE PORTA")))) {
        var tab = vs.Name.ToUpper().Contains("JANELA") ? larg["JANELA"] : larg["PORTA"];
        var def = vs.Definition; ScheduleField alt = null;
        for (int i = 0; i < def.GetFieldCount(); i++) { var f = def.GetField(i); if (f.ColumnHeading.ToUpper() == "ALTURA") alt = f; }
        for (int i = 0; i < def.GetFieldCount(); i++) {
            var f = def.GetField(i); var cab = f.ColumnHeading.ToUpper();
            if (tab.ContainsKey(cab)) f.GridColumnWidth = MM(tab[cab]);
            if (alt != null && (cab == "PEITORIL" || cab == "AMBIENTE")) { try { f.SetStyle(alt.GetStyle()); } catch { } f.HorizontalAlignment = alt.HorizontalAlignment; }
        }
        try {
            var bd = vs.GetTableData().GetSectionData(SectionType.Body); int cAmb = -1, cAlt = -1;
            for (int c = 0; c < bd.NumberOfColumns; c++) { var tx = vs.GetCellText(SectionType.Body, 0, c).ToUpper(); if (tx == "AMBIENTE") cAmb = c; if (tx == "ALTURA") cAlt = c; }
            if (cAmb >= 0 && cAlt >= 0) bd.SetCellStyle(0, cAmb, bd.GetTableCellStyle(0, cAlt));
        } catch { }
        log.AppendLine(vs.Name + ": larguras e formato ajustados");
    }
    t.Commit();
}
} finally { doc.Application.FailuresProcessing -= __avisos; }
foreach (var s in semDado.Distinct()) log.AppendLine("⚠ sem dado no modelo: " + s);
return log.ToString();
