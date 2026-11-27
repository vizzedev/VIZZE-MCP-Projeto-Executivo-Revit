// SKILL EXECUTIVO REVIT — Fase 6: identificadores de portas e janelas sobre a linha da parede (regra do arquiteto, 23/11/2026)
// send_code_to_revit · transactionMode "none"
// A cabeça do identificador vai para o EIXO DA PAREDE, no ponto de inserção do vão (LocationPoint da porta/janela projetado
//   na LocationCurve da parede hospedeira), sem linha de chamada. Nunca só "perto" da esquadria.
// parameters[0] = vistas separadas por ";" (vazio = todas as plantas que têm identificador de porta ou janela)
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
        var v = doc.GetElement(tag.OwnerViewId) as ViewPlan; if (v == null) continue;
        if (lista != null && !lista.Contains(v.Name)) continue;
        var host = tag.GetTaggedLocalElements().FirstOrDefault() as FamilyInstance; if (host == null) continue;
        var lp = host.Location as LocationPoint; if (lp == null) continue;
        XYZ alvo = lp.Point;
        if (host.Host is Wall w && w.Location is LocationCurve lc) { var pr = lc.Curve.Project(lp.Point); if (pr != null) alvo = pr.XYZPoint; }
        tag.HasLeader = false; var cur = tag.TagHeadPosition; tag.TagHeadPosition = new XYZ(alvo.X, alvo.Y, cur.Z);
        porVista[v.Name] = porVista.TryGetValue(v.Name, out var k) ? k + 1 : 1;
    }
    t.Commit();
}
} finally { doc.Application.FailuresProcessing -= __avisos; }
if (porVista.Count == 0) return "Nenhum identificador de porta/janela encontrado nas vistas.";
foreach (var kv in porVista) log.AppendLine(kv.Key + ": " + kv.Value + " identificador(es) no eixo da parede");
return log.ToString();
