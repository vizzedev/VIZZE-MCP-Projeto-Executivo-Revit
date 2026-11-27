// SKILL EXECUTIVO REVIT — Fase 2: proposta em folha única quando couber (regra do escritório)
// send_code_to_revit · transactionMode "none" · rode DEPOIS de 02_proposta.cs, das cotas (02_cotas_lote.cs, 06_cotar_pranchas.cs
// modo layout) e dos recortes, porque o tamanho das vistas na folha muda com eles.
// parameters[0] = "testar" (monta, confere e desfaz; 1ª linha COUBE / NAO_COUBE) | vazio = aplica
// Regra: as plantas de layout de todos os pavimentos na mesma folha, uma abaixo da outra, com o mesmo centro em X (térreo em
// cima); implantação de layout e legenda numa coluna livre ao lado, centralizada no espaço que sobra até a borda.
// Área útil do carimbo de proposta (a partir da origem do carimbo): x 25–832, y 58–584 mm. Título de cada vista: mesmo
// deslocamento do título do térreo (o da implantação vinha do template a −189 mm e caía em cima da planta).
// Se couber: as plantas dos outros pavimentos saem das folhas delas, as folhas vazias são apagadas, a folha vira "1/1" e o
// CONTEÚDO DA PRANCHA vira "PROPOSTA DE LAYOUT - PAV. X, PAV. Y E IMPLANTAÇÃO". Uma transação (Ctrl+Z desfaz). Não salva.
// Depois: 06_norte.cs para o norte de cada desenho.
Func<double, double> MM = v => v / 304.8; Func<double, double> ToMM = v => v * 304.8;
bool testar = parameters.Length > 0 && ((parameters[0] as string) ?? "").Trim().ToLower() == "testar";
var log = new System.Text.StringBuilder();
var carimbo = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_TitleBlocks).OfClass(typeof(FamilySymbol)).Cast<FamilySymbol>().FirstOrDefault(f => f.FamilyName.ToUpper().Contains("PROPOSTA"));
if (carimbo == null) return "ERRO: carimbo de proposta não encontrado.";
var folhas = new FilteredElementCollector(document).OfClass(typeof(ViewSheet)).Cast<ViewSheet>()
    .Where(s => new FilteredElementCollector(document, s.Id).OfCategory(BuiltInCategory.OST_TitleBlocks).Cast<FamilyInstance>().Any(f => f.Symbol.FamilyName == carimbo.FamilyName))
    .OrderBy(s => s.SheetNumber).ToList();
if (folhas.Count == 0) return "ERRO: nenhuma folha de proposta (rode 02_proposta.cs).";
var niveis = new FilteredElementCollector(document).OfClass(typeof(Level)).Cast<Level>().OrderBy(l => l.Elevation).ToList();
// plantas de layout por pavimento (ordem dos níveis) e o viewport de cada uma
var plantas = new List<Tuple<ViewPlan, Viewport>>();
foreach (var s in folhas) foreach (var id in s.GetAllViewports()) { var vp = document.GetElement(id) as Viewport; var v = document.GetElement(vp.ViewId) as ViewPlan;
    if (v != null && v.Name.ToUpper().EndsWith("LAYOUT") && !v.Name.ToUpper().Contains("IMPLANTA")) plantas.Add(Tuple.Create(v, vp)); }
plantas = plantas.OrderBy(p => p.Item1.GenLevel != null ? p.Item1.GenLevel.Elevation : 0).ToList();
if (plantas.Count < 2) return "Só " + plantas.Count + " planta de layout nas folhas de proposta: nada a juntar.";
var A = folhas.First(s => s.GetAllViewports().Contains(plantas[0].Item2.Id));
var tb = new FilteredElementCollector(document, A.Id).OfCategory(BuiltInCategory.OST_TitleBlocks).FirstElement() as FamilyInstance;
var o = tb.GetTransform().Origin;
string pavs = string.Join(", ", plantas.Select(p => "PAV. " + p.Item1.GenLevel.Name.Substring(4).Replace("N.A", "").Trim().Replace("TERREO", "TÉRREO")));
using (var t = new Transaction(document, "Skill: proposta em folha única")) {
    t.Start();
    // traz para a folha A as plantas que estão em outras folhas (mesmo tipo de viewport)
    var vps = new List<Viewport>();
    foreach (var p in plantas) {
        var vp = p.Item2;
        if (vp.SheetId != A.Id) { var tipo = vp.GetTypeId(); var vid = vp.ViewId; document.Delete(vp.Id); vp = Viewport.Create(document, A.Id, vid, o); vp.ChangeTypeId(tipo); }
        vps.Add(vp);
    }
    document.Regenerate();
    var outros = A.GetAllViewports().Select(id => document.GetElement(id) as Viewport).Where(vp => !vps.Any(x => x.Id == vp.Id)).ToList();
    var vpImp = outros.FirstOrDefault(vp => document.GetElement(vp.ViewId) is ViewPlan);
    var vpLeg = outros.FirstOrDefault(vp => (document.GetElement(vp.ViewId) as View).ViewType == ViewType.Legend);
    Func<Viewport, double[]> Tam = vp => { var b = vp.GetBoxOutline(); return new[] { ToMM(b.MaximumPoint.X - b.MinimumPoint.X), ToMM(b.MaximumPoint.Y - b.MinimumPoint.Y) }; };
    Action<Viewport, double, double> Pos = (vp, cx, topo) => { var sz = Tam(vp); vp.SetBoxCenter(new XYZ(o.X + MM(cx), o.Y + MM(topo - sz[1] / 2), 0)); };
    double larg = vps.Max(vp => Tam(vp)[0]), colX = 25 + 20 + larg / 2, topo = 578, y = topo;
    foreach (var vp in vps) { Pos(vp, colX, y); y -= Tam(vp)[1] + 30; }
    double base1 = y + 30;
    bool coube = base1 >= 58;
    double livreIni = colX + larg / 2 + 30, livreFim = 832;
    double largCol = Math.Max(vpImp != null ? Tam(vpImp)[0] : 0, vpLeg != null ? Tam(vpLeg)[0] : 0), cx2 = (livreIni + livreFim) / 2;
    if (largCol > livreFim - livreIni) coube = false;
    double y2 = topo;
    if (vpImp != null) { Pos(vpImp, cx2, y2); y2 -= Tam(vpImp)[1] + 35; vpImp.LabelOffset = vps[0].LabelOffset; }
    if (vpLeg != null) { Pos(vpLeg, cx2, y2); y2 -= Tam(vpLeg)[1]; }
    if (y2 < 58) coube = false;
    log.AppendLine((coube ? "COUBE" : "NAO_COUBE") + " — " + vps.Count + " plantas de layout empilhadas até y=" + Math.Round(base1) + " mm; coluna livre x " + Math.Round(livreIni) + "–" + Math.Round(livreFim) + " mm (precisa de " + Math.Round(largCol) + ")");
    if (testar || !coube) { t.RollBack(); log.AppendLine(testar ? "teste: nada foi gravado" : "não coube: mantidas uma folha por pavimento"); return log.ToString(); }
    foreach (var s in folhas.Where(s => s.Id != A.Id).ToList()) { if (s.GetAllViewports().Count == 0) { log.AppendLine("folha apagada: " + s.SheetNumber); document.Delete(s.Id); } else log.AppendLine("folha mantida (tem vistas): " + s.SheetNumber); }
    A.SheetNumber = "1/1";
    var pc = A.LookupParameter("CONTEÚDO DA PRANCHA"); if (pc != null && !pc.IsReadOnly) pc.Set("PROPOSTA DE LAYOUT - " + pavs + " E IMPLANTAÇÃO");
    t.Commit();
}
log.AppendLine("Folha 1/1 montada. Rode 06_norte.cs e confira a imagem exportada.");
return log.ToString();
