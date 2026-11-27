// SKILL EXECUTIVO REVIT — Fase 6: símbolo de norte DENTRO das vistas (regra do arquiteto, 23/11/2026)
// send_code_to_revit · transactionMode "none"
// Regra: a família de anotação "VZ-Norte" vai em cada planta — implantação (layout e executiva), plantas baixas executivas
//   de todos os pavimentos, plantas de layout e cobertura — nunca solta na folha. Junto à quina do lote do lado da rua, por
//   fora das cotas (~22 mm de papel além da cota mais externa da frente e ~20 mm além da divisa lateral de cima/direita).
//   Se o recorte estiver ligado, amplia o recorte para conter o norte e repõe as vistas na folha pelo canto superior esquerdo.
// parameters[0] = vistas separadas por ";" (vazio = plantas com EXECUTIVO, LAYOUT, IMPLANTA ou COBERTURA no nome)
// parameters[1] = cardeal para onde a frente do lote está voltada: N, S, L ou O (vazio = N)
// parameters[2] = "refazer" apaga antes os nortes dessas vistas
// Também apaga nortes soltos nas folhas. Frente = lado do lote mais próximo do ambiente CALÇADA. Lote retangular.
// Uma transação "Skill: norte nas vistas" (Ctrl+Z desfaz). Não salva.
if (parameters != null && parameters.Length > 0 && ((parameters[0] as string) ?? "").StartsWith("DOC:")) {
    var __c = ((string)parameters[0]).Substring(4).Trim(); Document __d0 = null;
    foreach (Document __d in document.Application.Documents) if (!__d.IsLinked && string.Equals(__d.PathName, __c, StringComparison.OrdinalIgnoreCase)) __d0 = __d;
    if (__d0 == null) return "ERRO: projeto não aberto: " + __c; document = __d0; parameters = parameters.Skip(1).ToArray();
}
var doc = document;
Func<int, string> P = i => parameters != null && parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
Func<double, double> MM = v => v / 304.8;
Func<string, string> Sem = s => new string((s ?? "").Normalize(System.Text.NormalizationForm.FormD).Where(ch => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray()).ToUpper();
var log = new System.Text.StringBuilder();
var simbolo = new FilteredElementCollector(doc).OfClass(typeof(FamilySymbol)).Cast<FamilySymbol>().FirstOrDefault(s => Sem(s.FamilyName).Contains("NORTE") && s.Category != null && s.Category.Id.Value == (long)BuiltInCategory.OST_GenericAnnotation);
if (simbolo == null) return "ERRO: família de anotação de norte (\"VZ-Norte\") não carregada.";
var lote = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_SiteProperty).OfClass(typeof(PropertyLine)).ToElements()
    .Where(e => !Sem(e.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString()).Contains("RECUO"))
    .OrderByDescending(e => e.get_Parameter(BuiltInParameter.PROPERTY_AREA)?.AsDouble() ?? 0).FirstOrDefault();
if (lote == null) return "ERRO: sem linha de propriedade do lote.";
var lb = lote.get_BoundingBox(null); double x0 = lb.Min.X, x1 = lb.Max.X, y0 = lb.Min.Y, y1 = lb.Max.Y; var cen = new XYZ((x0 + x1) / 2, (y0 + y1) / 2, 0);
// frente: lado do lote mais próximo da calçada
var calc = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Rooms).Cast<SpatialElement>().FirstOrDefault(r => Sem(r.Name).Contains("CALCADA") && r.Location is LocationPoint);
XYZ n = XYZ.BasisX;
if (calc != null) { var pc = ((LocationPoint)calc.Location).Point; var d = new[] { Tuple.Create(XYZ.BasisX, Math.Abs(pc.X - x1)), Tuple.Create(-XYZ.BasisX, Math.Abs(pc.X - x0)), Tuple.Create(XYZ.BasisY, Math.Abs(pc.Y - y1)), Tuple.Create(-XYZ.BasisY, Math.Abs(pc.Y - y0)) }; n = d.OrderBy(q => q.Item2).First().Item1; }
else log.AppendLine("⚠ sem ambiente CALÇADA: frente assumida à direita (+X)");
var t = Math.Abs(n.X) > 0.5 ? XYZ.BasisY : XYZ.BasisX;                 // lado "de cima/direita" ao longo da frente
double meiaN = Math.Abs(n.X) > 0.5 ? (x1 - x0) / 2 : (y1 - y0) / 2, meiaT = Math.Abs(n.X) > 0.5 ? (y1 - y0) / 2 : (x1 - x0) / 2;
var quina = cen + n * meiaN + t * meiaT;
// direção do norte na vista: frente N → norte = n; S → −n; L → n girado +90°; O → n girado −90°
var card = Sem(P(1)); XYZ norte = n;
if (card.StartsWith("S")) norte = -n; else if (card.StartsWith("L") || card.StartsWith("E")) norte = new XYZ(-n.Y, n.X, 0); else if (card.StartsWith("O") || card.StartsWith("W")) norte = new XYZ(n.Y, -n.X, 0);
double ang = Math.Atan2(norte.Y, norte.X) - Math.PI / 2;
var lista = P(0) != "" ? P(0).Split(';').Select(s => s.Trim()).Where(s => s != "").ToList() : null;
var vistas = new FilteredElementCollector(doc).OfClass(typeof(ViewPlan)).Cast<ViewPlan>().Where(v => !v.IsTemplate && (lista != null ? lista.Contains(v.Name) : new[] { "EXECUTIVO", "LAYOUT", "IMPLANTA", "COBERTURA" }.Any(k => Sem(v.Name).Contains(k)))).ToList();
if (vistas.Count == 0) return "Nenhuma planta encontrada.";
EventHandler<Autodesk.Revit.DB.Events.FailuresProcessingEventArgs> __avisos = (__s, __e) => { __e.GetFailuresAccessor().DeleteAllWarnings(); };
doc.Application.FailuresProcessing += __avisos;
try {
using (var tr = new Transaction(doc, "Skill: norte nas vistas")) {
    tr.Start();
    var soltos = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_GenericAnnotation).WhereElementIsNotElementType().Cast<FamilyInstance>().Where(f => f.Symbol.Id == simbolo.Id && doc.GetElement(f.OwnerViewId) is ViewSheet).Select(f => f.Id).ToList();
    if (soltos.Count > 0) { doc.Delete(soltos); log.AppendLine(soltos.Count + " norte(s) solto(s) nas folhas apagado(s)"); }
    var vps = new FilteredElementCollector(doc).OfClass(typeof(Viewport)).Cast<Viewport>().ToList();
    var cantos = vps.ToDictionary(vp => vp.Id, vp => { var b = vp.GetBoxOutline(); return new XYZ(b.MinimumPoint.X, b.MaximumPoint.Y, 0); });
    foreach (var v in vistas) {
        var ja = new FilteredElementCollector(doc, v.Id).OfCategory(BuiltInCategory.OST_GenericAnnotation).WhereElementIsNotElementType().Cast<FamilyInstance>().Where(f => f.Symbol.Id == simbolo.Id && f.OwnerViewId == v.Id).Select(f => f.Id).ToList();
        if (ja.Count > 0 && P(2).ToLower() != "refazer") { log.AppendLine(v.Name + ": já tem norte (use \"refazer\")"); continue; }
        if (ja.Count > 0) doc.Delete(ja);
        double s = v.Scale;
        // cota mais externa do lado da frente e do lado t
        double extN = 0, extT = 0;
        foreach (var dm in new FilteredElementCollector(doc, v.Id).OfClass(typeof(Dimension)).Cast<Dimension>().Where(d => d.OwnerViewId == v.Id)) {
            var b = dm.get_BoundingBox(v); if (b == null) continue;
            foreach (var p in new[] { b.Min, b.Max }) { extN = Math.Max(extN, (p - quina).DotProduct(n)); extT = Math.Max(extT, (p - quina).DotProduct(t)); }
        }
        var pos = quina + n * (extN + MM(22) * s) + t * (Math.Max(0, Math.Min(extT, MM(6) * s)) + MM(20) * s);
        pos = new XYZ(pos.X, pos.Y, v.GenLevel != null ? v.GenLevel.Elevation : 0);
        var inst = doc.Create.NewFamilyInstance(pos, simbolo, v);
        if (Math.Abs(ang) > 1e-6) ElementTransformUtils.RotateElement(doc, inst.Id, Line.CreateBound(pos, pos + XYZ.BasisZ), ang);
        if (v.CropBoxActive) {
            var cb = v.CropBox; double mx = MM(16) * s, my = MM(16) * s;
            var mn = new XYZ(Math.Min(cb.Min.X, pos.X - mx), Math.Min(cb.Min.Y, pos.Y - my), cb.Min.Z);
            var mxp = new XYZ(Math.Max(cb.Max.X, pos.X + mx), Math.Max(cb.Max.Y, pos.Y + my), cb.Max.Z);
            if (!mn.IsAlmostEqualTo(cb.Min) || !mxp.IsAlmostEqualTo(cb.Max)) { cb.Min = mn; cb.Max = mxp; v.CropBox = cb; log.AppendLine("  recorte de " + v.Name + " ampliado"); }
        }
        log.AppendLine("norte em " + v.Name + " (1:" + s + ")");
    }
    doc.Regenerate();
    foreach (var vp in vps) { if (!vp.IsValidObject) continue; var b = vp.GetBoxOutline(); var c = cantos[vp.Id]; var d = new XYZ(c.X - b.MinimumPoint.X, c.Y - b.MaximumPoint.Y, 0); if (d.GetLength() > MM(0.5)) ElementTransformUtils.MoveElement(doc, vp.Id, d); }
    tr.Commit();
}
} finally { doc.Application.FailuresProcessing -= __avisos; }
return log.ToString();
