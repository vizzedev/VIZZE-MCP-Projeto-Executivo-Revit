// SKILL EXECUTIVO REVIT — Fases 2 e 6: nome da rua na implantação (padrão Família Agra, folha 1/7)
// send_code_to_revit · transactionMode "none"
// Regra: nome da rua da frente em texto grande (~4,5 mm de papel), PARALELO à testada, JUSTO À CALÇADA (logo depois do
//   meio-fio: 0,25 m além da borda externa da calçada) e alinhado pela face do muro de divisa do lado ESQUERDO (olhando o lote
//   da rua). Logo depois, para fora, "RUA POSSUI PAV. ASFÁLTICA" em 2,5 mm quando a rua é asfaltada, com o mesmo alinhamento.
//   Começa 6 mm de papel para dentro do canto do lote (respiro, Vizze 16/12/2026).
//   O texto lê sempre da esquerda para a direita ou de baixo para cima (nunca de cabeça para baixo).
// parameters[0] = nome da rua (obrigatório)
// parameters[1] = asfalto: "sim" | "nao"
// Resposta D4 do arquiteto (09/12/2026): o nome da rua vai na IMPLANTAÇÃO e na PLANTA EXECUTIVA, alinhado com o canto da
//   planta (a ponta da divisa esquerda, olhando da rua). Na planta executiva: nome em "VIZZE_TEXTO ARIAL 2,5 PRETO" e
//   "RUA POSSUI PAV. ASFÁLTICA" em "VIZZE_TEXTO ARIAL 1,5 PRETO" (o tamanho da 3.5); na implantação, como antes.
// Layout (resposta E1): o menu 1.8 passa as plantas LAYOUT; nelas vale o tamanho da implantação (4,5 mm).
// parameters[2] = vistas separadas por ";" (vazio = só as plantas com "IMPLANTA" no nome — executiva e layout;
//                 "executivo" = só as plantas EXECUTIVO do térreo, que o menu 3.5 passa). Regra de 16/12/2026: o que a
//                 seção 2 do menu gera fica só nas implantações; a rua da planta executiva (resposta D4) vem da 3.5.
// parameters[3] = "refazer" apaga antes os textos da rua e "RUA POSSUI…" dessas vistas (achados pelo conteúdo)
// Frente = lado do lote mais próximo do ambiente CALÇADA. Abre o recorte da vista se o texto ficar fora.
// Uma transação "Skill: nome da rua". Não salva.
if (parameters != null && parameters.Length > 0 && ((parameters[0] as string) ?? "").StartsWith("DOC:")) {
    var __c = ((string)parameters[0]).Substring(4).Trim(); Document __d0 = null;
    foreach (Document __d in document.Application.Documents) if (!__d.IsLinked && string.Equals(__d.PathName, __c, StringComparison.OrdinalIgnoreCase)) __d0 = __d;
    if (__d0 == null) return "ERRO: projeto não aberto: " + __c; document = __d0; parameters = parameters.Skip(1).ToArray();
}
var doc = document;
Func<int, string> P = i => parameters != null && parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
Func<double, double> F = m => m / 0.3048; Func<double, double> MM = v => v / 304.8;
Func<string, string> Sem = s => new string((s ?? "").Normalize(System.Text.NormalizationForm.FormD).Where(ch => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray()).ToUpper();
var rua = P(0).ToUpper(); if (rua == "") return "ERRO: informe o nome da rua.";
bool asfalto = P(1).ToLower().StartsWith("s");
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
/* nome sem o prefixo do escritório (VIZZE_, VZ-, .VIZZE_), em maiúsculas: compara "VZ-PLANTA BAIXA EXECUTIVO" com "VIZZE_PLANTA BAIXA EXECUTIVO" */
Func<string, string> SemPrefixoVZ = n => { var s = System.Text.RegularExpressions.Regex.Replace((n ?? "").Trim().TrimStart('.').ToUpperInvariant(), @"^(VIZZE|VZ)\s*[-_ ]\s*", ""); return System.Text.RegularExpressions.Regex.Replace(s.Replace('_', ' '), @"\s+", " ").Trim(); };
Func<IEnumerable<View>, string, View> ModeloVZ = (mods, nome) => {
    var l = mods.Where(m => m.IsTemplate).ToList();
    var exato = l.FirstOrDefault(m => m.Name == nome); if (exato != null) return exato;
    var alvo = SemPrefixoVZ(nome);
    var achado = l.Where(m => SemPrefixoVZ(m.Name) == alvo).OrderByDescending(m => m.Name.StartsWith("VIZZE_")).FirstOrDefault();
    if (achado != null && !achado.Name.StartsWith("VIZZE_")) AvisoNomeVZ(achado.Name, "VIZZE_" + alvo);
    return achado;
};
var lote = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_SiteProperty).OfClass(typeof(PropertyLine)).ToElements()
    .Where(e => !Sem(e.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString()).Contains("RECUO"))
    .OrderByDescending(e => e.get_Parameter(BuiltInParameter.PROPERTY_AREA)?.AsDouble() ?? 0).FirstOrDefault();
if (lote == null) return "ERRO: sem linha de propriedade do lote.";
var lb = lote.get_BoundingBox(null); double x0 = lb.Min.X, x1 = lb.Max.X, y0 = lb.Min.Y, y1 = lb.Max.Y;
var calc = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Rooms).Cast<SpatialElement>().FirstOrDefault(r => Sem(r.Name).Contains("CALCADA") && r.Location is LocationPoint);
if (calc == null) return "ERRO: sem ambiente CALÇADA para achar a frente.";
var pc = ((LocationPoint)calc.Location).Point;
var lados = new[] { Tuple.Create("x1", XYZ.BasisX, Math.Abs(pc.X - x1)), Tuple.Create("x0", -XYZ.BasisX, Math.Abs(pc.X - x0)), Tuple.Create("y1", XYZ.BasisY, Math.Abs(pc.Y - y1)), Tuple.Create("y0", -XYZ.BasisY, Math.Abs(pc.Y - y0)) };
var frente = lados.OrderBy(q => q.Item3).First(); var n = frente.Item2;
bool vertical = Math.Abs(n.X) > 0.5;                     // testada vertical na vista → texto de baixo para cima
var dir = vertical ? XYZ.BasisY : XYZ.BasisX;            // direção de leitura
double testada = vertical ? x1 : y1; if (n.X < -0.5) testada = x0; if (n.Y < -0.5) testada = y0; if (n.X > 0.5) testada = x1; if (n.Y > 0.5) testada = y1;
// esquerda olhando da rua (de fora, olhando −n): esquerda = n girado −90°… (n.Y, −n.X)
var esq = new XYZ(n.Y, -n.X, 0);
double cMin = vertical ? y0 : x0, cMax = vertical ? y1 : x1;
bool esqNoMin = esq.DotProduct(dir) < 0;                 // o muro esquerdo fica na ponta mínima da direção de leitura?
double ancoraAo = esqNoMin ? cMin : cMax;
// borda externa da calçada: pisos fora do lote do lado da frente (sem asfalto)
double borda = double.NaN;
foreach (var fl in new FilteredElementCollector(doc).OfClass(typeof(Floor)).Cast<Floor>()) {
    if (Sem(fl.Name).Contains("ASFALTO")) continue; var b = fl.get_BoundingBox(null); if (b == null) continue;
    double ext = n.X > 0.5 ? b.Max.X : n.X < -0.5 ? -b.Min.X : n.Y > 0.5 ? b.Max.Y : -b.Min.Y;
    double lim = n.X > 0.5 ? x1 : n.X < -0.5 ? -x0 : n.Y > 0.5 ? y1 : -y0;
    if (ext > lim + F(0.5) && (double.IsNaN(borda) || ext > borda)) borda = ext;
}
double sinal = (n.X + n.Y) > 0 ? 1 : -1;
double perp = double.IsNaN(borda) ? testada + sinal * F(2.25) : sinal * borda + sinal * F(0.25);
if (double.IsNaN(borda)) log.AppendLine("⚠ calçada não achada: texto a 2,25 m da divisa");
var tipos = new FilteredElementCollector(doc).OfClass(typeof(TextNoteType)).Cast<TextNoteType>().ToList();
Func<TextNoteType, double> Tam = tt => (tt.get_Parameter(BuiltInParameter.TEXT_SIZE)?.AsDouble() ?? 0) * 304.8;
Func<TextNoteType, bool> Vermelho = tt => { int c = tt.get_Parameter(BuiltInParameter.LINE_COLOR)?.AsInteger() ?? 0; return (c & 255) > 120 && ((c >> 8) & 255) < 60; };
var tGrande = (AcharNomeVZ(tipos, new[] { "VIZZE_TEXTO ARIAL 4,5 CINZA", "ARIAL 4,5mm CINZA" }) as TextNoteType) ?? tipos.Where(t => !Vermelho(t)).OrderBy(t => Math.Abs(Tam(t) - 4.5)).First();
var tPeq = (AcharNomeVZ(tipos, new[] { "VIZZE_TEXTO ARIAL 2,5 PRETO NEGRITO", "ARIAL 2,5mm PRETO" }) as TextNoteType) ?? tipos.Where(t => !Vermelho(t)).OrderBy(t => Math.Abs(Tam(t) - 2.5)).First();
double ang = vertical ? Math.PI / 2 : 0;
var up = vertical ? -XYZ.BasisX : XYZ.BasisY;            // "para cima" do texto girado
var va = up.DotProduct(n) < 0 ? VerticalTextAlignment.Top : VerticalTextAlignment.Bottom;   // corpo do texto cresce para fora
var ha = esqNoMin ? HorizontalTextAlignment.Left : HorizontalTextAlignment.Right;
bool soExec = P(2).ToLower() == "executivo";
var lista = P(2) != "" && !soExec ? P(2).Split(';').Select(s => s.Trim()).ToList() : null;
var vistas = new FilteredElementCollector(doc).OfClass(typeof(ViewPlan)).Cast<ViewPlan>().Where(v => !v.IsTemplate && (lista != null ? lista.Contains(v.Name) : soExec ? Sem(v.Name).Contains("EXECUTIVO") && Sem(v.Name).Contains("TERREO") && !Sem(v.Name).Contains("IMPLANTA") : Sem(v.Name).Contains("IMPLANTA"))).ToList();
/* planta executiva (resposta D4): tamanhos da 3.5 */
var tExNome = (AcharNomeVZ(tipos, NomesVZ("texto_arial_2_5_preto", new[] { "VIZZE_TEXTO ARIAL 2,5 PRETO" })) as TextNoteType) ?? tPeq;
var tExAsf = (AcharNomeVZ(tipos, NomesVZ("texto_arial_1_5_preto", new[] { "VIZZE_TEXTO ARIAL 1,5 PRETO" })) as TextNoteType) ?? tPeq;
if (vistas.Count == 0) return "Nenhuma implantação encontrada.";
EventHandler<Autodesk.Revit.DB.Events.FailuresProcessingEventArgs> __avisos = (__s, __e) => { __e.GetFailuresAccessor().DeleteAllWarnings(); };
doc.Application.FailuresProcessing += __avisos;
try {
using (var tr = new Transaction(doc, "Skill: nome da rua")) {
    tr.Start();
    foreach (var v in vistas) {
        var ja = new FilteredElementCollector(doc, v.Id).OfClass(typeof(TextNote)).Cast<TextNote>().Where(t => t.OwnerViewId == v.Id && (t.Text.Trim().ToUpper() == rua || t.Text.Trim().ToUpper().StartsWith("RUA POSSUI"))).Select(t => t.Id).ToList();
        if (ja.Count > 0 && P(3).ToLower() != "refazer") { log.AppendLine(v.Name + ": já tem o nome da rua (use \"refazer\")"); continue; }
        if (ja.Count > 0) doc.Delete(ja);
        double s = v.Scale, z = v.GenLevel != null ? v.GenLevel.Elevation : 0;
        Func<double, double, XYZ> Pt = (alongo, perpend) => vertical ? new XYZ(perpend, alongo, z) : new XYZ(alongo, perpend, z);
        bool exec = Sem(v.Name).Contains("EXECUTIVO") && !Sem(v.Name).Contains("IMPLANTA");
        /* respiro do canto (Vizze, 16/12/2026: o texto começava colado no limite do lote): 6 mm de papel para dentro */
        double ao = ancoraAo + (esqNoMin ? 1 : -1) * MM(6) * s;
        var t1 = TextNote.Create(doc, v.Id, Pt(ao, perp), rua, new TextNoteOptions((exec ? tExNome : tGrande).Id) { HorizontalAlignment = ha, VerticalAlignment = va, Rotation = ang });
        var extra = new List<TextNote> { t1 };
        if (asfalto) extra.Add(TextNote.Create(doc, v.Id, Pt(ao, perp + sinal * MM(exec ? 4.0 : 7.7) * s), "RUA POSSUI PAV. ASFÁLTICA", new TextNoteOptions((exec ? tExAsf : tPeq).Id) { HorizontalAlignment = ha, VerticalAlignment = va, Rotation = ang }));
        doc.Regenerate();
        if (v.CropBoxActive) {
            var cb = v.CropBox; var mn = cb.Min; var mx = cb.Max;
            foreach (var t in extra) { var b = t.get_BoundingBox(v); if (b == null) continue; mn = new XYZ(Math.Min(mn.X, b.Min.X - MM(5) * s), Math.Min(mn.Y, b.Min.Y - MM(5) * s), mn.Z); mx = new XYZ(Math.Max(mx.X, b.Max.X + MM(5) * s), Math.Max(mx.Y, b.Max.Y + MM(5) * s), mx.Z); }
            if (!mn.IsAlmostEqualTo(cb.Min) || !mx.IsAlmostEqualTo(cb.Max)) { cb.Min = mn; cb.Max = mx; v.CropBox = cb; log.AppendLine("  recorte de " + v.Name + " aberto para o texto"); }
        }
        log.AppendLine(v.Name + ": \"" + rua + "\"" + (asfalto ? " + \"RUA POSSUI PAV. ASFÁLTICA\"" : "") + " junto à calçada, alinhado com o canto da planta (divisa esquerda)");
    }
    tr.Commit();
}
} finally { doc.Application.FailuresProcessing -= __avisos; }
return log.ToString();
