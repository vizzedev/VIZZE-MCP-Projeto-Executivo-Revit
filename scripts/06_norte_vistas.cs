// SKILL EXECUTIVO REVIT — Fase 6: símbolo de norte DENTRO das vistas (regra do arquiteto, 23/11/2026)
// send_code_to_revit · transactionMode "none"
// Respiro (Vizze, 16/12/2026): o norte nunca fica sobre o desenho; "desenho" inclui o modelo visível (calçada, rua, muros).
// Regra: a família de anotação "VIZZE_NORTE" (antes "VZ-Norte") vai em cada planta — implantação (layout e executiva), plantas baixas executivas
//   de todos os pavimentos, plantas de layout e cobertura — nunca solta na folha. SEMPRE no canto superior direito do
//   desenho (regra do arquiteto, 09/12/2026): à direita do desenho, 12 mm de papel além do que estiver mais à direita
//   (lote, cotas, anotações), com o topo alinhado ao topo do desenho. "Direita" e "cima" são as da vista.
//   Se o recorte estiver ligado, amplia o recorte para conter o norte e repõe as vistas na folha pelo canto superior esquerdo.
// Resposta nº 27 do arquiteto (09/12/2026): o norte aponta SEMPRE PARA O MESMO LADO e fica SEMPRE NA MESMA POSIÇÃO da vista,
//   em TODAS as plantas (layout, executivo, implantação, cobertura, iluminação, tomadas, forro, paginação, ar, hidro).
//   A direção vem do cardeal da frente (a mesma para todas as vistas); vista com orientação diferente das demais (recorte
//   girado) é avisada, porque nela o norte apareceria virado na folha.
// parameters[0] = vistas separadas por ";" (vazio = todas as plantas que mostram o lote inteiro; ampliações ficam de fora)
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
if (simbolo == null) return "ERRO: família de anotação de norte (\"VIZZE_NORTE\") não carregada.";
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
/* planta que mostra o lote inteiro: sem recorte, ou recorte cobrindo ao menos 90% da caixa do lote (ampliação fica de fora) */
Func<ViewPlan, bool> PegaLote = v => {
    if (!v.CropBoxActive) return true;
    var cb = v.CropBox; var tr0 = cb.Transform; var cps = new[] { tr0.OfPoint(cb.Min), tr0.OfPoint(cb.Max), tr0.OfPoint(new XYZ(cb.Min.X, cb.Max.Y, cb.Min.Z)), tr0.OfPoint(new XYZ(cb.Max.X, cb.Min.Y, cb.Min.Z)) };
    double ix = Math.Max(0, Math.Min(cps.Max(q => q.X), x1) - Math.Max(cps.Min(q => q.X), x0)), iy = Math.Max(0, Math.Min(cps.Max(q => q.Y), y1) - Math.Max(cps.Min(q => q.Y), y0));
    return ix * iy >= 0.9 * (x1 - x0) * (y1 - y0); };
var vistas = new FilteredElementCollector(doc).OfClass(typeof(ViewPlan)).Cast<ViewPlan>().Where(v => !v.IsTemplate && (lista != null ? lista.Contains(v.Name) :
    (v.ViewType == ViewType.FloorPlan || v.ViewType == ViewType.CeilingPlan || v.ViewType == ViewType.EngineeringPlan) && v.GenLevel != null && PegaLote(v))).ToList();
/* mesmo lado na folha: a direção do norte no papel tem de ser igual em todas as vistas */
var angPapel = vistas.GroupBy(v => Math.Round(Math.Atan2(norte.DotProduct(v.UpDirection), norte.DotProduct(v.RightDirection)) * 180 / Math.PI)).ToList();
if (angPapel.Count > 1) log.AppendLine("⚠ as plantas não têm a mesma orientação: o norte aparece em " + angPapel.Count + " direções na folha (" + string.Join("; ", angPapel.Select(g => g.Key + "°: " + string.Join(", ", g.Take(3).Select(v => v.Name)))) + "). Alinhe a orientação das vistas.");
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
        /* extremos do desenho na direção direita/cima da vista: lote + cotas e anotações da própria vista */
        XYZ dir = v.RightDirection, cima = v.UpDirection; double maxR = double.MinValue, maxU = double.MinValue;
        var pts = new List<XYZ> { new XYZ(x0, y0, 0), new XYZ(x1, y0, 0), new XYZ(x0, y1, 0), new XYZ(x1, y1, 0) };
        /* desenho = tudo o que aparece na vista: anotações da vista e também os elementos do modelo (calçada, asfalto,
           muros, mobiliário); teste de 16/12/2026: o norte caía sobre a calçada e o asfalto, que passam do lote */
        var foraDesenho = new HashSet<long> { (long)BuiltInCategory.OST_Levels, (long)BuiltInCategory.OST_Grids, (long)BuiltInCategory.OST_CLines,
            (long)BuiltInCategory.OST_Viewers, (long)BuiltInCategory.OST_VolumeOfInterest, (long)BuiltInCategory.OST_Cameras, (long)BuiltInCategory.OST_Elev,
            (long)BuiltInCategory.OST_Sections, (long)BuiltInCategory.OST_SectionBox, (long)BuiltInCategory.OST_Matchline, (long)BuiltInCategory.OST_ReferenceViewer };
        double cR0 = double.MinValue, cR1 = double.MaxValue, cU0 = double.MinValue, cU1 = double.MaxValue;
        if (v.CropBoxActive) { var cbx = v.CropBox; var trc = cbx.Transform; var cc = new[] { trc.OfPoint(cbx.Min), trc.OfPoint(cbx.Max), trc.OfPoint(new XYZ(cbx.Min.X, cbx.Max.Y, cbx.Min.Z)), trc.OfPoint(new XYZ(cbx.Max.X, cbx.Min.Y, cbx.Min.Z)) };
            cR0 = cc.Min(q => q.DotProduct(dir)); cR1 = cc.Max(q => q.DotProduct(dir)); cU0 = cc.Min(q => q.DotProduct(cima)); cU1 = cc.Max(q => q.DotProduct(cima)); }
        foreach (var el in new FilteredElementCollector(doc, v.Id).WhereElementIsNotElementType().Where(e => e.Category != null && !foraDesenho.Contains(e.Category.Id.Value) && !(e is FamilyInstance fi0 && fi0.Symbol.Id == simbolo.Id))) {
            if (el.Category.CategoryType == CategoryType.Annotation && el.OwnerViewId != v.Id) continue;
            if (el.Category.CategoryType != CategoryType.Annotation && el.Category.CategoryType != CategoryType.Model) continue;
            var b = el.get_BoundingBox(v); if (b == null) continue;
            double r0 = Math.Min(b.Min.DotProduct(dir), b.Max.DotProduct(dir)), r1 = Math.Max(b.Min.DotProduct(dir), b.Max.DotProduct(dir));
            double u0 = Math.Min(b.Min.DotProduct(cima), b.Max.DotProduct(cima)), u1 = Math.Max(b.Min.DotProduct(cima), b.Max.DotProduct(cima));
            if (r1 < cR0 || r0 > cR1 || u1 < cU0 || u0 > cU1) continue;   /* fora do recorte: não aparece */
            maxR = Math.Max(maxR, Math.Min(r1, cR1)); maxU = Math.Max(maxU, Math.Min(u1, cU1));
        }
        foreach (var p in pts) { maxR = Math.Max(maxR, p.DotProduct(dir)); maxU = Math.Max(maxU, p.DotProduct(cima)); }
        double baseR = cen.DotProduct(dir), baseU = cen.DotProduct(cima);
        var pos = cen + dir * (maxR - baseR + MM(12) * s) + cima * (maxU - baseU - MM(8) * s);
        pos = new XYZ(pos.X, pos.Y, v.GenLevel != null ? v.GenLevel.Elevation : 0);
        var inst = doc.Create.NewFamilyInstance(pos, simbolo, v);
        if (Math.Abs(ang) > 1e-6) ElementTransformUtils.RotateElement(doc, inst.Id, Line.CreateBound(pos, pos + XYZ.BasisZ), ang);
        /* respiro: a borda esquerda do símbolo fica 12 mm de papel depois do desenho e o topo dele alinhado ao topo do desenho,
           qualquer que seja o ponto de inserção da família */
        doc.Regenerate();
        var bN = inst.get_BoundingBox(v);
        if (bN != null) {
            double nR0 = Math.Min(bN.Min.DotProduct(dir), bN.Max.DotProduct(dir)), nU1 = Math.Max(bN.Min.DotProduct(cima), bN.Max.DotProduct(cima));
            var mv = dir * (maxR + MM(12) * s - nR0) + cima * (maxU - nU1);
            if (mv.GetLength() > MM(0.1) * s) { ElementTransformUtils.MoveElement(doc, inst.Id, mv); pos = pos + mv; }
        }
        if (v.CropBoxActive) {
            var cb = v.CropBox; double mx = MM(16) * s, my = MM(16) * s;
            doc.Regenerate(); var bN2 = inst.get_BoundingBox(v); double fol = MM(4) * s;
            var nMin = bN2 != null ? new XYZ(Math.Min(bN2.Min.X, bN2.Max.X) - fol, Math.Min(bN2.Min.Y, bN2.Max.Y) - fol, 0) : new XYZ(pos.X - mx, pos.Y - my, 0);
            var nMax = bN2 != null ? new XYZ(Math.Max(bN2.Min.X, bN2.Max.X) + fol, Math.Max(bN2.Min.Y, bN2.Max.Y) + fol, 0) : new XYZ(pos.X + mx, pos.Y + my, 0);
            var mn = new XYZ(Math.Min(cb.Min.X, nMin.X), Math.Min(cb.Min.Y, nMin.Y), cb.Min.Z);
            var mxp = new XYZ(Math.Max(cb.Max.X, nMax.X), Math.Max(cb.Max.Y, nMax.Y), cb.Max.Z);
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
