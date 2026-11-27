// SKILL EXECUTIVO REVIT — Fase 1 (bloco 2c): linha de recuo (linha de divisa azul) × recuos informados
// send_code_to_revit · transactionMode "none"
// Lote = linha de propriedade cujo comentário NÃO tem "RECUO" (a maior); linha de recuo = a que tem "RECUO" no comentário.
// Frente = lado do lote mais próximo do ambiente CALÇADA; esquerda/direita/fundos olhando da rua.
// Mede cada lado da linha de recuo até o lado do lote e compara com os recuos (tolerância 1 cm). A linha de recuo nunca
// pode sair do lote. Recuo 0 / "recuos livres" = a linha de recuo coincide com o lote naquele lado.
// parameters[0] = recuos "frente;esquerda;direita;fundo" em metros (ex.: "0;0;0;0" ou "4;1,5;1,5;2")
// parameters[1] = modo: "conferir" (padrão; só relata) | "ajustar"
//   ajustar, com todos os recuos = 0: copia a linha do lote (deslocamento zero), copia as sobreposições de cor da linha antiga
//   em cada vista, apaga a antiga e grava em Comentários "LINHA DE RECUO (RECUOS LIVRES = 0)".
//   Com recuos diferentes de 0: a API não edita o esboço da linha de propriedade — o relatório diz quanto mover cada lado
//   para o projetista editar o esboço (Modificar > Editar esboço) e rodar "conferir" de novo.
// Uma transação "Skill: linha de recuo conforme recuos informados" (Ctrl+Z desfaz). Não salva.
if (parameters != null && parameters.Length > 0 && ((parameters[0] as string) ?? "").StartsWith("DOC:")) {
    var __c = ((string)parameters[0]).Substring(4).Trim(); Document __d0 = null;
    foreach (Document __d in document.Application.Documents) if (!__d.IsLinked && string.Equals(__d.PathName, __c, StringComparison.OrdinalIgnoreCase)) __d0 = __d;
    if (__d0 == null) return "ERRO: projeto não aberto: " + __c; document = __d0; parameters = parameters.Skip(1).ToArray();
}
var doc = document;
Func<int, string> P = i => parameters != null && parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
Func<double, double> F = m => m / 0.3048; Func<double, string> M = v => (v * 0.3048).ToString("0.00");
Func<string, string> Sem = s => new string((s ?? "").Normalize(System.Text.NormalizationForm.FormD).Where(ch => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray()).ToUpper();
var inf = P(0).Split(';').Select(x => { double v; return double.TryParse(x.Trim().Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) ? v : 0; }).ToList();
while (inf.Count < 4) inf.Add(0);
bool ajustar = P(1).ToLower() == "ajustar";
var log = new System.Text.StringBuilder();
var props = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_SiteProperty).OfClass(typeof(PropertyLine)).ToElements().ToList();
Func<Element, string> Com = e => e.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString() ?? "";
var lote = props.Where(e => !Sem(Com(e)).Contains("RECUO")).OrderByDescending(e => e.get_Parameter(BuiltInParameter.PROPERTY_AREA)?.AsDouble() ?? 0).FirstOrDefault();
var recuo = props.FirstOrDefault(e => Sem(Com(e)).Contains("RECUO"));
if (lote == null) return "ERRO: sem linha de propriedade do lote.";
var L = lote.get_BoundingBox(null);
var calc = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Rooms).Cast<SpatialElement>().FirstOrDefault(r => Sem(r.Name).Contains("CALCADA") && r.Location is LocationPoint);
if (calc == null) return "ERRO: sem ambiente CALÇADA para achar a frente.";
var pc = ((LocationPoint)calc.Location).Point;
// lados do lote: nome → (valor no lote, sinal para fora)
var lados = new Dictionary<string, Tuple<double, int, bool>> {   // (coordenada, +1 se o lado é o máximo, eixo X?)
    { "x1", Tuple.Create(L.Max.X, 1, true) }, { "x0", Tuple.Create(L.Min.X, -1, true) }, { "y1", Tuple.Create(L.Max.Y, 1, false) }, { "y0", Tuple.Create(L.Min.Y, -1, false) } };
var frente = lados.OrderBy(kv => Math.Abs((kv.Value.Item3 ? pc.X : pc.Y) - kv.Value.Item1)).First().Key;
// olhando da rua: esquerda e direita
var esquerda = frente == "x1" ? "y0" : frente == "x0" ? "y1" : frente == "y1" ? "x1" : "x0";
var direita = frente == "x1" ? "y1" : frente == "x0" ? "y0" : frente == "y1" ? "x0" : "x1";
var fundo = frente == "x1" ? "x0" : frente == "x0" ? "x1" : frente == "y1" ? "y0" : "y1";
var ordem = new[] { Tuple.Create("FRENTE", frente, inf[0]), Tuple.Create("ESQUERDA", esquerda, inf[1]), Tuple.Create("DIREITA", direita, inf[2]), Tuple.Create("FUNDOS", fundo, inf[3]) };
bool tudoZero = inf.All(v => Math.Abs(v) < 0.005);
var difs = new List<string>(); bool foraDoLote = false;
if (recuo == null) log.AppendLine("Sem linha de recuo (linha de propriedade com \"RECUO\" nos Comentários).");
else {
    var R = recuo.get_BoundingBox(null);
    log.AppendLine("LADO       INFORMADO  DESENHADO  DIFERENÇA");
    foreach (var o in ordem) {
        var l = lados[o.Item2]; double vr = l.Item3 ? (l.Item2 > 0 ? R.Max.X : R.Min.X) : (l.Item2 > 0 ? R.Max.Y : R.Min.Y);
        double des = (l.Item1 - vr) * l.Item2 * 0.3048;   // positivo = recuo para dentro do lote
        if (des < -0.005) foraDoLote = true;
        double dif = des - o.Item3;
        log.AppendLine(o.Item1.PadRight(10) + " " + o.Item3.ToString("0.00").PadLeft(9) + "  " + des.ToString("0.00").PadLeft(9) + "  " + dif.ToString("+0.00;-0.00;0.00").PadLeft(9) + (Math.Abs(dif) > 0.01 ? "  ✗" : "  ✓"));
        if (Math.Abs(dif) > 0.01) difs.Add(o.Item1 + ": mover " + Math.Abs(dif).ToString("0.00") + " m " + (dif > 0 ? "para fora (em direção à divisa)" : "para dentro do lote"));
    }
    if (foraDoLote) log.AppendLine("✗ a linha de recuo sai do lote — corrija.");
}
if (recuo != null && difs.Count == 0 && !foraDoLote) { log.AppendLine("✓ linha de recuo confere com os recuos informados."); return log.ToString(); }
if (!ajustar) { log.AppendLine("Modo conferir: nada alterado. Para ajustar, rode com \"ajustar\"."); foreach (var d in difs) log.AppendLine("  " + d); return log.ToString(); }
if (!tudoZero) {
    log.AppendLine("Recuos diferentes de 0: a API do Revit não edita o esboço da linha de propriedade. Selecione a linha de recuo,");
    log.AppendLine("Modificar > Editar esboço, ajuste os lados abaixo e rode \"conferir\" de novo:");
    foreach (var d in difs) log.AppendLine("  " + d);
    return log.ToString();
}
EventHandler<Autodesk.Revit.DB.Events.FailuresProcessingEventArgs> __avisos = (__s, __e) => { __e.GetFailuresAccessor().DeleteAllWarnings(); };
doc.Application.FailuresProcessing += __avisos;
try {
using (var t = new Transaction(doc, "Skill: linha de recuo conforme recuos informados")) {
    t.Start();
    var novo = doc.GetElement(ElementTransformUtils.CopyElement(doc, lote.Id, XYZ.Zero).First());
    novo.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.Set("LINHA DE RECUO (RECUOS LIVRES = 0)");
    int nv = 0;
    if (recuo != null) {
        foreach (var v in new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>().Where(v => !v.IsTemplate && (v is ViewPlan))) {
            OverrideGraphicSettings og; try { og = v.GetElementOverrides(recuo.Id); } catch { continue; }
            if (og.ProjectionLineColor.IsValid || og.ProjectionLinePatternId != ElementId.InvalidElementId || og.ProjectionLineWeight > 0) { try { v.SetElementOverrides(novo.Id, og); nv++; } catch { } }
        }
        doc.Delete(recuo.Id);
        log.AppendLine("linha de recuo antiga " + recuo.Id + " apagada");
    }
    log.AppendLine("linha de recuo recriada sobre o lote (recuos livres = 0): Id " + novo.Id + (nv > 0 ? " · cor copiada em " + nv + " vista(s)" : " · sem sobreposição de cor para copiar — confira se está azul"));
    t.Commit();
}
} finally { doc.Application.FailuresProcessing -= __avisos; }
return log.ToString();
