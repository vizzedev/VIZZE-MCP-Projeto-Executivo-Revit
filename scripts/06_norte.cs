// OBSOLETO desde 27/11/2026: o norte vai DENTRO das vistas — use 06_norte_vistas.cs.
// SKILL EXECUTIVO REVIT — Fases 2 e 6: símbolo de norte junto a cada planta, nas folhas
// send_code_to_revit · transactionMode "none" · rode depois de montar/diagramar as folhas (e de novo se as vistas mudarem)
// parameters[0] = folhas separadas por ";" (vazio = todas as que têm planta de LAYOUT, EXECUTIVO ou IMPLANTA)
// parameters[1] = cardeal para onde a frente do lote está voltada (N, NE, L, SE, S, SO, O, NO — questionário, bloco 2b).
//                 Vazio = norte verdadeiro do projeto (ProjectPosition.Angle); confira.
// Regra (19/11/2026): um norte por planta (layout de cada pavimento, executivo de cada pavimento, implantação), na quina livre
//   do lado da rua, por fora das cotas: cada planta recebe o norte no canto superior direito da vista; se à direita da vista
//   houver 30 mm livres na folha, ele vai para fora (14 mm), senão fica dentro do canto (12 mm), onde as cadeias de cota não chegam.
// Família: anotação genérica com "NORTE" no nome (no master: "VIZZE_NORTE", antes "VZ-Norte"). Apaga os nortes que já estavam nessas folhas.
// Uma transação (Ctrl+Z desfaz). Não salva.
Func<int, string> P = i => parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
Func<double, double> MM = v => v / 304.8; Func<double, double> ToMM = v => v * 304.8;
var log = new System.Text.StringBuilder();
var norte = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_GenericAnnotation).OfClass(typeof(FamilySymbol)).Cast<FamilySymbol>().FirstOrDefault(f => (f.FamilyName + " " + f.Name).ToUpper().Contains("NORTE"));
if (norte == null) return "ERRO: família de anotação de norte não encontrada (carregue \"VIZZE_NORTE\").";
var pedidas = P(0).Split(';').Select(x => x.Trim()).Where(x => x != "").ToList();
Func<ViewPlan, bool> EhPlanta = v => { var n = v.Name.ToUpper(); return n.Contains("LAYOUT") || n.Contains("EXECUTIVO") || n.Contains("IMPLANTA"); };
var folhas = new FilteredElementCollector(document).OfClass(typeof(ViewSheet)).Cast<ViewSheet>()
    .Where(s => pedidas.Count > 0 ? pedidas.Contains(s.SheetNumber) : s.GetAllViewports().Any(id => { var v = document.GetElement((document.GetElement(id) as Viewport).ViewId) as ViewPlan; return v != null && EhPlanta(v); })).ToList();
// ângulo do norte na planta (anti-horário a partir de +Y)
double ang = 0;
var cardeais = new Dictionary<string, double> { { "N", 0 }, { "NE", 45 }, { "L", 90 }, { "E", 90 }, { "SE", 135 }, { "S", 180 }, { "SO", 225 }, { "SW", 225 }, { "O", 270 }, { "W", 270 }, { "NO", 315 }, { "NW", 315 } };
if (P(1) != "" && cardeais.ContainsKey(P(1).ToUpper())) {
    // frente = normal do lote para a CALÇADA; norte = frente girada (anti-horário) pelo ângulo do cardeal
    var calc = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_Rooms).WhereElementIsNotElementType().Cast<Autodesk.Revit.DB.Architecture.Room>().FirstOrDefault(r => r.Area > 0 && (r.get_Parameter(BuiltInParameter.ROOM_NAME).AsString() ?? "").ToUpper().Replace("Ç", "C").Contains("CALCADA"));
    var lote = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_SiteProperty).OfClass(typeof(PropertyLine)).ToElements().Where(e => !((e.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString() ?? "").ToUpper().Contains("RECUO"))).Select(e => e.get_BoundingBox(null)).FirstOrDefault();
    if (calc == null || lote == null) return "ERRO: para usar o cardeal é preciso o ambiente CALÇADA e a linha de propriedade do lote.";
    var cb = calc.get_BoundingBox(null); var cc = (cb.Min + cb.Max) / 2; var lc = (lote.Min + lote.Max) / 2; var d = cc - lc;
    var nF = Math.Abs(d.X) * (lote.Max.Y - lote.Min.Y) > Math.Abs(d.Y) * (lote.Max.X - lote.Min.X) ? new XYZ(Math.Sign(d.X), 0, 0) : new XYZ(0, Math.Sign(d.Y), 0);
    double a = cardeais[P(1).ToUpper()] * Math.PI / 180; var nN = new XYZ(nF.X * Math.Cos(a) - nF.Y * Math.Sin(a), nF.X * Math.Sin(a) + nF.Y * Math.Cos(a), 0);
    ang = Math.Atan2(-nN.X, nN.Y);
    log.AppendLine("frente para " + P(1).ToUpper() + " → norte girado " + Math.Round(ang * 180 / Math.PI) + "°");
} else { ang = document.ActiveProjectLocation.GetProjectPosition(XYZ.Zero).Angle; log.AppendLine("norte verdadeiro do projeto: " + Math.Round(ang * 180 / Math.PI) + "° (sem cardeal no questionário — confira)"); }
using (var t = new Transaction(document, "Skill: norte junto a cada planta")) {
    t.Start();
    if (!norte.IsActive) norte.Activate();
    foreach (var s in folhas) {
        var velhos = new FilteredElementCollector(document, s.Id).OfCategory(BuiltInCategory.OST_GenericAnnotation).WhereElementIsNotElementType().Cast<FamilyInstance>().Where(i => i.Symbol.FamilyName == norte.FamilyName).Select(i => i.Id).ToList();
        if (velhos.Count > 0) document.Delete(velhos);
        var vps = s.GetAllViewports().Select(id => document.GetElement(id) as Viewport).ToList();
        foreach (var vp in vps) {
            var v = document.GetElement(vp.ViewId) as ViewPlan; if (v == null || !EhPlanta(v)) continue;
            var b = vp.GetBoxOutline();
            // há 30 mm livres à direita (nenhuma outra vista nessa faixa)?
            double x0 = b.MaximumPoint.X, x1 = x0 + MM(30), y0 = b.MaximumPoint.Y - MM(30), y1 = b.MaximumPoint.Y;
            bool livre = !vps.Any(o => { if (o.Id == vp.Id) return false; var ob = o.GetBoxOutline(); return ob.MinimumPoint.X < x1 && ob.MaximumPoint.X > x0 && ob.MinimumPoint.Y < y1 && ob.MaximumPoint.Y > y0; });
            var p = livre ? new XYZ(b.MaximumPoint.X + MM(14), b.MaximumPoint.Y - MM(14), 0) : new XYZ(b.MaximumPoint.X - MM(12), b.MaximumPoint.Y - MM(14), 0);
            var n = document.Create.NewFamilyInstance(p, norte, s);
            if (Math.Abs(ang) > 1e-6) ElementTransformUtils.RotateElement(document, n.Id, Line.CreateBound(p, p + XYZ.BasisZ), ang);
            log.AppendLine(s.SheetNumber + " · " + v.Name + ": norte " + (livre ? "ao lado" : "no canto") + " (" + Math.Round(ToMM(p.X)) + ", " + Math.Round(ToMM(p.Y)) + ") mm");
        }
    }
    t.Commit();
}
return log.ToString() + "Confira na imagem: o norte não pode cobrir cota, rua ou título.";
