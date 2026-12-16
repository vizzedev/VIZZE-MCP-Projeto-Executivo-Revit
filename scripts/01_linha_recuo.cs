// SKILL EXECUTIVO REVIT — Fase 1 (bloco 2c): linha de recuo (linha de divisa azul) × recuos informados
// send_code_to_revit · transactionMode "none"
// Lote = linha de propriedade cujo comentário NÃO tem "RECUO" (a maior); linha de recuo = a que tem "RECUO" no comentário
// ou, sem comentário, a linha de propriedade que está inteira dentro do lote (template: a interna, 1,50 m da divisa).
// Frente = lado do lote mais próximo do ambiente CALÇADA (ou do piso VIZZE_ACABAMENTO CALÇADA); esquerda/direita/fundos olhando da rua.
// Mede cada lado da linha de recuo até o lado do lote e compara com os recuos (tolerância 1 cm). A linha de recuo nunca
// pode sair do lote. Recuo 0 / "recuos livres" = a linha de recuo coincide com o lote naquele lado.
// parameters[0] = recuos "frente;esquerda;direita;fundo" em metros (ex.: "0;0;0;0" ou "4;1,5;1,5;2")
// parameters[1] = modo: "conferir" (padrão; só relata) | "ajustar"
//   ajustar: move os lados do esboço da linha de recuo para (lado do lote − recuo informado), lado a lado (teste de 16/12/2026:
//   a linha do template não mudava). Sem linha de recuo, copia a do lote e ajusta a cópia. Só lados retos alinhados ao lote;
//   lado inclinado ou curvo: o relatório diz quanto mover para o projetista editar o esboço. Grava "LINHA DE RECUO" em Comentários.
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
/* campos de recuo vazios: não move nada (recuos livres = digite 0) */
bool informado = P(0).Split(';').Any(x => x.Trim() != "");
if (!informado) ajustar = false;
var log = new System.Text.StringBuilder();
var props = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_SiteProperty).OfClass(typeof(PropertyLine)).ToElements().ToList();
Func<Element, string> Com = e => e.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString() ?? "";
var recuo = props.FirstOrDefault(e => Sem(Com(e)).Contains("RECUO"));
Func<Element, double> Area = e => e.get_Parameter(BuiltInParameter.PROPERTY_AREA)?.AsDouble() ?? 0;
var lote = props.Where(e => (recuo == null || e.Id != recuo.Id) && !Sem(Com(e)).Contains("RECUO")).OrderByDescending(Area).FirstOrDefault();
if (lote == null) return "ERRO: sem linha de propriedade do lote.";
var L = lote.get_BoundingBox(null);
if (recuo == null) recuo = props.Where(e => e.Id != lote.Id).Where(e => { var b = e.get_BoundingBox(null); return b != null && b.Min.X >= L.Min.X - F(0.005) && b.Min.Y >= L.Min.Y - F(0.005) && b.Max.X <= L.Max.X + F(0.005) && b.Max.Y <= L.Max.Y + F(0.005); }).OrderByDescending(Area).FirstOrDefault();
var calc = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Rooms).Cast<SpatialElement>().FirstOrDefault(r => Sem(r.Name).Contains("CALCADA") && r.Location is LocationPoint);
XYZ pc = null;
if (calc != null) pc = ((LocationPoint)calc.Location).Point;
else { var pisoC = new FilteredElementCollector(doc).OfClass(typeof(Floor)).Cast<Floor>().FirstOrDefault(f => Sem(f.Name).Contains("CALCADA")); var bc = pisoC?.get_BoundingBox(null); if (bc != null) pc = (bc.Min + bc.Max) / 2; }
if (pc == null) return "ERRO: sem ambiente CALÇADA nem piso VIZZE_ACABAMENTO CALÇADA para achar a frente (rode a 1.0 ou modele o piso da calçada).";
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
if (recuo == null) log.AppendLine("Sem linha de recuo (linha de propriedade com \"RECUO\" nos Comentários ou dentro do lote).");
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
if (!ajustar) { log.AppendLine(informado ? "Modo conferir: nada alterado. Para ajustar, rode com \"ajustar\"." : "Recuos não informados: preencha frente, esquerda, direita e fundos nos Dados do projeto (0 = recuo livre) e rode de novo. Nada alterado."); foreach (var d in difs) log.AppendLine("  " + d); return log.ToString(); }
EventHandler<Autodesk.Revit.DB.Events.FailuresProcessingEventArgs> __avisos = (__s, __e) => { __e.GetFailuresAccessor().DeleteAllWarnings(); };
doc.Application.FailuresProcessing += __avisos;
try {
using (var t = new Transaction(doc, "Skill: linha de recuo conforme recuos informados")) {
    t.Start();
    if (recuo == null) {
        recuo = doc.GetElement(ElementTransformUtils.CopyElement(doc, lote.Id, XYZ.Zero).First());
        log.AppendLine("linha de recuo criada a partir do lote: Id " + recuo.Id + " (confira a cor nas vistas)");
    }
    recuo.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.Set(tudoZero ? "LINHA DE RECUO (RECUOS LIVRES = 0)" : "LINHA DE RECUO");
    var R0 = recuo.get_BoundingBox(null);
    /* valor atual e valor novo de cada lado da linha de recuo */
    var alvo = new List<Tuple<bool, double, double>>();   // (eixo X?, coordenada atual, coordenada nova)
    foreach (var o in ordem) {
        var l = lados[o.Item2]; double atual = l.Item3 ? (l.Item2 > 0 ? R0.Max.X : R0.Min.X) : (l.Item2 > 0 ? R0.Max.Y : R0.Min.Y);
        alvo.Add(Tuple.Create(l.Item3, atual, l.Item1 - l.Item2 * F(o.Item3)));
    }
    var linhas = recuo.GetDependentElements(new ElementClassFilter(typeof(CurveElement))).Select(i => doc.GetElement(i) as CurveElement).Where(c => c != null).ToList();
    bool retos = linhas.Count > 0 && linhas.All(c => c.GeometryCurve is Line ln && (Math.Abs(ln.Direction.X) < 1e-6 || Math.Abs(ln.Direction.Y) < 1e-6));
    if (!retos) {
        t.RollBack();
        log.AppendLine("A linha de recuo tem lado inclinado ou curvo: ajuste à mão (selecione a linha, Modificar > Editar esboço):");
        foreach (var d in difs) log.AppendLine("  " + d);
        return log.ToString();
    }
    Func<XYZ, XYZ> Mover = q => {
        double x = q.X, y = q.Y;
        foreach (var a in alvo) { if (a.Item1 && Math.Abs(q.X - a.Item2) < F(0.01)) x = a.Item3; if (!a.Item1 && Math.Abs(q.Y - a.Item2) < F(0.01)) y = a.Item3; }
        return new XYZ(x, y, q.Z);
    };
    foreach (var c in linhas) { var g = c.GeometryCurve; c.SetGeometryCurve(Line.CreateBound(Mover(g.GetEndPoint(0)), Mover(g.GetEndPoint(1))), true); }
    if (t.Commit() != TransactionStatus.Committed) return log.AppendLine("ERRO: o Revit não aceitou o novo contorno da linha de recuo.").ToString();
}
} finally { doc.Application.FailuresProcessing -= __avisos; }
/* confere de novo */
var R2 = recuo.get_BoundingBox(null); var ok = true;
log.AppendLine("depois do ajuste:");
foreach (var o in ordem) {
    var l = lados[o.Item2]; double vr = l.Item3 ? (l.Item2 > 0 ? R2.Max.X : R2.Min.X) : (l.Item2 > 0 ? R2.Max.Y : R2.Min.Y);
    double des = (l.Item1 - vr) * l.Item2 * 0.3048; bool b0 = Math.Abs(des - o.Item3) <= 0.01; ok &= b0;
    log.AppendLine("  " + o.Item1.PadRight(10) + " " + (Math.Abs(des) < 0.005 ? 0 : des).ToString("0.00") + " m" + (b0 ? "  ✓" : "  ✗"));
}
log.AppendLine(ok ? "✓ linha de recuo [" + recuo.Id + "] ajustada aos recuos informados (Ctrl+Z desfaz). Não salvo." : "✗ algum lado não ficou certo: confira o esboço da linha de recuo [" + recuo.Id + "].");
return log.ToString();
