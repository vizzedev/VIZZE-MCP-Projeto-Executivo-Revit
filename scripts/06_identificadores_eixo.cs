// SKILL EXECUTIVO REVIT — Fase 6: identificadores de portas e janelas sobre a linha da parede (regra do arquiteto, 23/11/2026)
// send_code_to_revit · transactionMode "none"
// A cabeça do identificador vai para o EIXO DA PAREDE, no ponto de inserção do vão (LocationPoint da porta/janela projetado
//   na LocationCurve da parede hospedeira), sem linha de chamada. Nunca só "perto" da esquadria.
// Planta: alinhado sobre a linha da parede (resposta nº 29 do arquiteto, 09/12/2026).
// Elevação/corte (resposta C21 do arquiteto, 09/12/2026): centralizado na esquadria, a 1,50 m acima do piso de referência
//   do nível da esquadria, sem linha de chamada.
// parameters[0] = vistas separadas por ";" (vazio = todas as plantas, elevações e cortes que têm identificador de porta ou janela)
// Uma transação "Skill: identificadores no eixo da parede" (Ctrl+Z desfaz). Não salva.
if (parameters != null && parameters.Length > 0 && ((parameters[0] as string) ?? "").StartsWith("DOC:")) {
    var __c = ((string)parameters[0]).Substring(4).Trim(); Document __d0 = null;
    foreach (Document __d in document.Application.Documents) if (!__d.IsLinked && string.Equals(__d.PathName, __c, StringComparison.OrdinalIgnoreCase)) __d0 = __d;
    if (__d0 == null) return "ERRO: projeto não aberto: " + __c; document = __d0; parameters = parameters.Skip(1).ToArray();
}
var doc = document;
Func<int, string> P = i => parameters != null && parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
var lista = P(0) != "" ? new HashSet<string>(P(0).Split(';').Select(s => s.Trim()).Where(s => s != "")) : null;
var log = new System.Text.StringBuilder(); var porVista = new Dictionary<string, int>();
EventHandler<Autodesk.Revit.DB.Events.FailuresProcessingEventArgs> __avisos = (__s, __e) => { __e.GetFailuresAccessor().DeleteAllWarnings(); };
doc.Application.FailuresProcessing += __avisos;
try {
using (var t = new Transaction(doc, "Skill: identificadores no eixo da parede")) {
    t.Start();
    foreach (var tag in new FilteredElementCollector(doc).OfClass(typeof(IndependentTag)).Cast<IndependentTag>()) {
        if (tag.Category == null) continue; var bic = (BuiltInCategory)tag.Category.Id.Value;
        if (bic != BuiltInCategory.OST_DoorTags && bic != BuiltInCategory.OST_WindowTags) continue;
        var v = doc.GetElement(tag.OwnerViewId) as View; if (v == null || !(v is ViewPlan || v is ViewSection)) continue;
        if (lista != null && !lista.Contains(v.Name)) continue;
        var host = tag.GetTaggedLocalElements().FirstOrDefault() as FamilyInstance; if (host == null) continue;
        var lp = host.Location as LocationPoint; if (lp == null) continue;
        if (v is ViewSection) {
            /* resposta C21: centro da esquadria na horizontal da vista; altura = nível + 1,50 m */
            var bbE = host.get_BoundingBox(null); var nv = doc.GetElement(host.LevelId) as Level; if (bbE == null || nv == null) continue;
            var cen = (bbE.Min + bbE.Max) / 2; var dR = v.RightDirection; var curE = tag.TagHeadPosition;
            double dh = (cen - curE).DotProduct(dR);
            tag.HasLeader = false; tag.TagHeadPosition = new XYZ(curE.X + dR.X * dh, curE.Y + dR.Y * dh, nv.Elevation + 1.50 / 0.3048);
            porVista[v.Name] = porVista.TryGetValue(v.Name, out var k0) ? k0 + 1 : 1; continue;
        }
        XYZ alvo = lp.Point;
        if (host.Host is Wall w && w.Location is LocationCurve lc) { var pr = lc.Curve.Project(lp.Point); if (pr != null) alvo = pr.XYZPoint; }
        tag.HasLeader = false; var cur = tag.TagHeadPosition; tag.TagHeadPosition = new XYZ(alvo.X, alvo.Y, cur.Z);
        porVista[v.Name] = porVista.TryGetValue(v.Name, out var k) ? k + 1 : 1;
    }
    t.Commit();
}
} finally { doc.Application.FailuresProcessing -= __avisos; }
if (porVista.Count == 0) return "Nenhum identificador de porta/janela encontrado nas vistas.";
foreach (var kv in porVista) log.AppendLine(kv.Key + ": " + kv.Value + " identificador(es) ajustado(s) (planta: eixo da parede; elevação: centro da esquadria, nível + 1,50 m)");
return log.ToString();
