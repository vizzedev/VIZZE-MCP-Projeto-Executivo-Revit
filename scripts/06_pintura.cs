// SKILL EXECUTIVO REVIT — caderno de pintura (resposta nº 17 + C20 do arquiteto, 09/12/2026)
// send_code_to_revit · transactionMode "none"
// Regra: em cada face de parede com pintura ou papel de parede, do lado do ambiente, um NÚMERO em nota de texto (01, 02,
//   03 … sem limite), um número por tinta/acabamento, na ordem em que aparecem. Ambiente com todas as paredes iguais: um
//   número só no meio do ambiente + "ACABAMENTO IGUAL EM TODAS PAREDES" ("VIZZE_TEXTO ARIAL 1,0 VERMELHO").
//   Acabamento da face = material pintado na face (Pintar do Revit); senão a camada da parede do lado do ambiente. Conta
//   como pintura o material com PINTURA, TINTA, PAPEL, LÁTEX, ACRÍLICA, ESMALTE, EFEITO, SUVINIL ou CORAL no nome ou na
//   Descrição. Ao lado do desenho, a lista "LEGENDA PINTURA" (número — "PINTURA - <Descrição ou nome do material>").
//   Números em "VIZZE_TEXTO ARIAL 1,5 VERMELHO". O caderno entra no detalhamento, depois de esquadrias e bancadas.
// parameters[0] = plantas separadas por ";" (vazio = plantas com "PINTURA" no nome)
// parameters[1] = "refazer" apaga antes os números, as notas "ACABAMENTO IGUAL…" e a lista "LEGENDA PINTURA" das vistas
// Uma transação "Skill: caderno de pintura" (Ctrl+Z desfaz). Não salva.
Func<int, string> P = i => parameters != null && parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
Func<double, double> F = m => m / 0.3048;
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
bool refazer = P(1).ToLower() == "refazer";
var nomes = P(0) == "" ? null : new HashSet<string>(P(0).Split(';').Select(s => s.Trim()).Where(s => s != ""));
var vistas = new FilteredElementCollector(document).OfClass(typeof(ViewPlan)).Cast<ViewPlan>().Where(v => !v.IsTemplate && v.GenLevel != null && (nomes != null ? nomes.Contains(v.Name) : v.Name.ToUpper().Contains("PINTURA"))).ToList();
if (vistas.Count == 0) return "ERRO: nenhuma planta de pintura (\"PINTURA\" no nome). Crie a planta do caderno de pintura ou informe o nome no 1º parâmetro.";
var tiposT = new FilteredElementCollector(document).OfClass(typeof(TextNoteType)).Cast<TextNoteType>().ToList();
Func<TextNoteType, double> Tam = tt => (tt.get_Parameter(BuiltInParameter.TEXT_SIZE)?.AsDouble() ?? 0) * 304.8;
var tNum = AcharNomeVZ(tiposT.Cast<Element>(), NomesVZ("texto_arial_1_5_vermelho", new[] { "VIZZE_TEXTO ARIAL 1,5 VERMELHO" })) as TextNoteType ?? tiposT.Where(tt => tt.Name.ToUpper().Contains("VERMELH")).OrderBy(tt => Math.Abs(Tam(tt) - 1.5)).FirstOrDefault();
var tNota = AcharNomeVZ(tiposT.Cast<Element>(), NomesVZ("texto_arial_1_0_vermelho", new[] { "VIZZE_TEXTO ARIAL 1,0 VERMELHO" })) as TextNoteType ?? tNum;
var tLeg = AcharNomeVZ(tiposT.Cast<Element>(), NomesVZ("texto_arial_1_5_preto", new[] { "VIZZE_TEXTO ARIAL 1,5 PRETO" })) as TextNoteType ?? tNum;
if (tNum == null) return "ERRO: nenhum tipo de texto vermelho no projeto.";
Func<string, string> SemAc = s => new string((s ?? "").Normalize(System.Text.NormalizationForm.FormD).Where(ch => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray()).ToUpper();
var chavesP = new[] { "PINTURA", "TINTA", "PAPEL", "LATEX", "ACRILIC", "ESMALTE", "EFEITO", "SUVINIL", "CORAL" };
Func<Material, string> Desc = m => { var d = m.get_Parameter(BuiltInParameter.ALL_MODEL_DESCRIPTION)?.AsString(); return string.IsNullOrWhiteSpace(d) ? m.Name : d; };
Func<Material, bool> EhPintura = m => m != null && chavesP.Any(k => SemAc(m.Name + " " + Desc(m)).Contains(k));
/* acabamento da face da parede voltada para o ponto pRoom */
Func<Wall, XYZ, Material> Acab = (w, pRoom) => {
    var lc = (w.Location as LocationCurve)?.Curve; if (lc == null) return null;
    var pr = lc.Project(new XYZ(pRoom.X, pRoom.Y, lc.GetEndPoint(0).Z)); if (pr == null) return null;
    bool ladoExt = (new XYZ(pRoom.X, pRoom.Y, 0) - new XYZ(pr.XYZPoint.X, pr.XYZPoint.Y, 0)).DotProduct(w.Orientation) > 0;
    try { foreach (var rf in HostObjectUtils.GetSideFaces(w, ladoExt ? ShellLayerType.Exterior : ShellLayerType.Interior)) { var fc = w.GetGeometryObjectFromReference(rf) as Face; if (fc != null && document.IsPainted(w.Id, fc)) { var pm = document.GetElement(document.GetPaintedMaterial(w.Id, fc)) as Material; if (pm != null) return pm; } } } catch { }
    var cs = w.WallType.GetCompoundStructure(); if (cs == null || cs.LayerCount == 0) return null;
    return document.GetElement(cs.GetMaterialId(ladoExt ? 0 : cs.LayerCount - 1)) as Material;
};
var codigos = new Dictionary<ElementId, string>(); var ordem = new List<Material>();
Func<Material, string> Cod = m => { string c; if (!codigos.TryGetValue(m.Id, out c)) { c = (codigos.Count + 1).ToString("00"); codigos[m.Id] = c; ordem.Add(m); } return c; };
var soNumero = new System.Text.RegularExpressions.Regex(@"^\s*\d{2,3}\s*$");
int nTxt = 0; var avisos = new List<string>();
using (var t = new Transaction(document, "Skill: caderno de pintura")) {
    t.Start();
    foreach (var v in vistas) {
        double esc = v.Scale; Func<double, double> Pap = mm => mm / 304.8 * esc; double z = v.GenLevel.Elevation;
        var velhos = new FilteredElementCollector(document, v.Id).OfClass(typeof(TextNote)).Cast<TextNote>().Where(x => (x.GetTypeId() == tNum.Id && soNumero.IsMatch(x.Text)) || x.Text.StartsWith("ACABAMENTO IGUAL") || x.Text.StartsWith("LEGENDA PINTURA")).Select(x => x.Id).ToList();
        if (velhos.Count > 0) { if (refazer) document.Delete(velhos); else { log.AppendLine(v.Name + ": já tem " + velhos.Count + " anotação(ões) de pintura — use \"refazer\""); continue; } }
        var rooms = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_Rooms).WhereElementIsNotElementType().Cast<Autodesk.Revit.DB.Architecture.Room>().Where(r => r.Area > 0 && r.LevelId == v.GenLevel.Id).ToList();
        foreach (var r in rooms) {
            var lpR = (r.Location as LocationPoint)?.Point; if (lpR == null) continue;
            IList<IList<Autodesk.Revit.DB.BoundarySegment>> segs = null; try { segs = r.GetBoundarySegments(new SpatialElementBoundaryOptions()); } catch { } if (segs == null) continue;
            var faces = new List<Tuple<XYZ, XYZ, Material>>();   /* meio do trecho, direção para dentro, acabamento */
            foreach (var lp in segs) foreach (var sg in lp) {
                var w = document.GetElement(sg.ElementId) as Wall; var cv = sg.GetCurve(); if (w == null || cv == null || cv.Length < F(0.30)) continue;
                var mid = cv.Evaluate(0.5, true); var dir = (cv.GetEndPoint(1) - cv.GetEndPoint(0)).Normalize(); var nIn = new XYZ(-dir.Y, dir.X, 0);
                if ((lpR - mid).DotProduct(nIn) < 0) nIn = nIn.Negate();
                var m = Acab(w, mid + nIn.Multiply(F(0.05))); if (!EhPintura(m)) continue;
                faces.Add(Tuple.Create(mid, nIn, m));
            }
            if (faces.Count == 0) continue;
            var nmR = r.get_Parameter(BuiltInParameter.ROOM_NAME)?.AsString() ?? "";
            if (faces.Select(f => f.Item3.Id).Distinct().Count() == 1 && faces.Count >= 3) {
                TextNote.Create(document, v.Id, new XYZ(lpR.X, lpR.Y - Pap(8), z), Cod(faces[0].Item3), tNum.Id);
                TextNote.Create(document, v.Id, new XYZ(lpR.X, lpR.Y - Pap(11), z), "ACABAMENTO IGUAL EM TODAS PAREDES", new TextNoteOptions(tNota.Id) { HorizontalAlignment = HorizontalTextAlignment.Center }); nTxt += 2;
            } else foreach (var f in faces) { var q = f.Item1 + f.Item2.Multiply(Pap(4)); TextNote.Create(document, v.Id, new XYZ(q.X, q.Y, z), Cod(f.Item3), new TextNoteOptions(tNum.Id) { HorizontalAlignment = HorizontalTextAlignment.Center }); nTxt++; }
        }
        /* lista ao lado do desenho */
        if (ordem.Count > 0 && rooms.Count > 0) {
            var bbs = rooms.Select(r => r.get_BoundingBox(null)).Where(b => b != null).ToList();
            double xr = bbs.Max(b => b.Max.X) + Pap(15), yt = bbs.Max(b => b.Max.Y);
            var txt = "LEGENDA PINTURA" + string.Concat(ordem.Select(m => "\r" + codigos[m.Id] + " - " + (SemAc(Desc(m)).Contains("PAPEL") ? Desc(m).ToUpper() : "PINTURA - " + Desc(m).ToUpper())));
            TextNote.Create(document, v.Id, new XYZ(xr, yt, z), txt, tLeg.Id); nTxt++;
        }
        log.AppendLine(v.Name + ": " + nTxt + " texto(s) de pintura");
    }
    t.Commit();
}
if (ordem.Count == 0) log.AppendLine("⚠ nenhuma face de parede com material de pintura (PINTURA, TINTA, PAPEL… no nome ou na Descrição)");
else foreach (var m in ordem) log.AppendLine("  " + codigos[m.Id] + " = " + Desc(m));
return log.ToString();
