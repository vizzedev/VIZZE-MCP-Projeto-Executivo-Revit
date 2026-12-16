// SKILL EXECUTIVO REVIT — Fase 6: anotações da implantação e linhas de recuo (checklist executivo, etapa 1)
// send_code_to_revit · transactionMode "none"
// Escreve na implantação, a partir dos dados do questionário de abertura:
//   nome da rua + largura + pavimentação ("RUA DAS FLORES" / "LARGURA 12,00 m · RUA ASFALTADA") no leito da rua, em frente ao lote;
//   números dos lotes vizinhos ("LOTE 11") fora de cada divisa; numeração predial ("Nº 123") junto à frente. O norte é da 2.3
//   (06_norte_vistas), igual em todas as plantas.
// Desenha as linhas de recuo (frente, laterais, fundo) em azul tracejado, estilo de linha "VIZZE_PROJEÇÃO RECUO" (criado se não existir; aproveita o antigo "VZ-RECUO"),
// na implantação e nas plantas listadas em "vistas_recuo". Cada recuo leva LINHA + COTA + TEXTO (resposta nº 19 do
// arquiteto, 09/12/2026): cota da divisa até a linha (tipo VIZZE_COTA EXECUTIVO da escala da vista) e o texto que identifica a
// linha ("RECUO FRONTAL 4,00 m"), ao longo dela, por dentro. A referência da divisa é uma linha de detalhe invisível.
// parameters[0] = dados "chave=valor" separados por ";":
//   rua=RUA DAS FLORES; largura=12; asfalto=sim|nao; numero=123; lote_esq=11; lote_dir=13; lote_fundo=25;
//   recuo_frente=4; recuo_lateral=1.5; recuo_esq=; recuo_dir=; recuo_fundo=2;
//   vista=IMPLANTAÇÃO (padrão); vistas_recuo=IMPLANTAÇÃO|PAVIMENTO TERREO EXECUTIVO (padrão: implantação + executivo do térreo)
//   (esquerda/direita olhando o lote da rua; recuo vazio ou 0 = sem linha naquele lado)
// parameters[1] = "refazer" apaga antes os textos e as linhas de recuo que a skill colocou nessas vistas
// Lote: linhas de propriedade; sem elas, as paredes de até 3 m (muros). Frente = lado mais próximo do ambiente CALÇADA.
// Uma transação "Skill: implantação" (Ctrl+Z desfaz). Não salva.
Func<int, string> P = i => parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
Func<double, double> F = m => m / 0.3048;
var dados = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
foreach (var par in P(0).Split(';')) { var k = par.IndexOf('='); if (k > 0) dados[par.Substring(0, k).Trim()] = par.Substring(k + 1).Trim(); }
Func<string, string> D = k => dados.ContainsKey(k) ? dados[k] : "";
Func<string, double> N = k => { double v; return double.TryParse(D(k).Replace(",", "."), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out v) ? v : 0; };
bool refazer = P(1).ToLower() == "refazer";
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
var cult = new System.Globalization.CultureInfo("pt-BR");
var planos = new FilteredElementCollector(document).OfClass(typeof(ViewPlan)).Cast<ViewPlan>().Where(v => !v.IsTemplate).ToList();
/* vistas da implantação: sem "vista=", TODAS as plantas com IMPLANTA no nome (executiva e layout recebem o mesmo;
   regra do arquiteto, 16/12/2026: "o que se aplica na implantação também se aplica na implantação layout") */
Func<string, string> SemAc = x => new string((x ?? "").ToUpperInvariant().Normalize(System.Text.NormalizationForm.FormD).Where(ch => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray());
var vImps = (D("vista") != "" ? planos.Where(v => v.Name == D("vista")) : planos.Where(v => SemAc(v.Name).Contains("IMPLANTA"))).OrderBy(v => SemAc(v.Name).Contains("LAYOUT")).ThenBy(v => v.Name).ToList();
/* so_recuo=sim (menu 3.5): só as linhas de recuo da planta executiva do térreo; nada nas implantações */
bool soRecuo = D("so_recuo").ToLower().StartsWith("s");
if (soRecuo) vImps.Clear();
else if (vImps.Count == 0) return "ERRO: vista " + (D("vista") != "" ? "\"" + D("vista") + "\"" : "de implantação (nome com IMPLANTA)") + " não encontrada.";
var vImp = vImps.FirstOrDefault();
var nomeImp = string.Join(" e ", vImps.Select(v => v.Name));
var rooms = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_Rooms).WhereElementIsNotElementType().Cast<Autodesk.Revit.DB.Architecture.Room>().Where(r => r.Area > 0).ToList();
Func<Autodesk.Revit.DB.Architecture.Room, string> NomeAmb = r => (r.get_Parameter(BuiltInParameter.ROOM_NAME).AsString() ?? "").ToUpper();

// --- lote (retângulo alinhado aos eixos)
var props = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_SiteProperty).WhereElementIsNotElementType().ToElements().Select(e => e.get_BoundingBox(null)).Where(b => b != null).ToList();
var caixas = props;
string origemLote = "linhas de propriedade";
if (caixas.Count == 0) {
    caixas = new FilteredElementCollector(document).OfClass(typeof(Wall)).Cast<Wall>().Select(w => w.get_BoundingBox(null)).Where(b => b != null && b.Max.Z - b.Min.Z <= F(3.0)).ToList();
    origemLote = "muros (paredes até 3 m)";
}
if (caixas.Count == 0) return "ERRO: sem linhas de propriedade nem muros para achar o lote.";
double x0 = caixas.Min(b => b.Min.X), x1 = caixas.Max(b => b.Max.X), y0 = caixas.Min(b => b.Min.Y), y1 = caixas.Max(b => b.Max.Y);
// frente: lado do lote mais próximo do centro da calçada
var calc = rooms.FirstOrDefault(r => NomeAmb(r).Contains("CALÇADA") || NomeAmb(r).Contains("CALCADA"));
string frente = "y0";
if (calc != null) { var bc = calc.get_BoundingBox(null); var c = (bc.Min + bc.Max) / 2;
    var dist = new Dictionary<string, double> { { "y0", Math.Abs(c.Y - y0) }, { "y1", Math.Abs(c.Y - y1) }, { "x0", Math.Abs(c.X - x0) }, { "x1", Math.Abs(c.X - x1) } };
    frente = dist.OrderBy(kv => kv.Value).First().Key; }
else log.AppendLine("⚠ sem ambiente CALÇADA: frente assumida no lado de menor Y");
// referencial: u ao longo da frente (esquerda → direita olhando da rua), v para dentro do lote; Pt(u, v) → ponto do modelo
double W = frente == "y0" || frente == "y1" ? x1 - x0 : y1 - y0, Dp = frente == "y0" || frente == "y1" ? y1 - y0 : x1 - x0;
Func<double, double, XYZ> Pt = (u, v) => {
    switch (frente) {
        case "y0": return new XYZ(x0 + u, y0 + v, 0);   // da rua (−Y) olhando para +Y: a esquerda é −X
        case "y1": return new XYZ(x1 - u, y1 - v, 0);   // da rua (+Y) olhando para −Y: a esquerda é +X
        case "x0": return new XYZ(x0 + v, y1 - u, 0);   // da rua (−X) olhando para +X: a esquerda é +Y
        default:   return new XYZ(x1 - v, y0 + u, 0);   // da rua (+X) olhando para −X: a esquerda é −Y
    } };
// largura da calçada (para pôr a rua além dela)
double cw = F(2.0);
if (calc != null) { var bc = calc.get_BoundingBox(null); cw = frente == "y0" ? y0 - bc.Min.Y : frente == "y1" ? bc.Max.Y - y1 : frente == "x0" ? x0 - bc.Min.X : bc.Max.X - x1; if (cw < F(0.5)) cw = F(2.0); }

var tiposT = new FilteredElementCollector(document).OfClass(typeof(TextNoteType)).Cast<TextNoteType>().ToList();
Func<TextNoteType, double> Tam = tt => (tt.get_Parameter(BuiltInParameter.TEXT_SIZE)?.AsDouble() ?? 0) * 304.8;
Func<TextNoteType, bool> Vermelho = tt => { int c = tt.get_Parameter(BuiltInParameter.LINE_COLOR)?.AsInteger() ?? 0; return (c & 255) > 120 && ((c >> 8) & 255) < 60 && ((c >> 16) & 255) < 60; };
var tNota = tiposT.Where(tt => !Vermelho(tt) && Tam(tt) >= 1.5).OrderBy(tt => Math.Abs(Tam(tt) - 1.8)).FirstOrDefault() ?? tiposT.First();
var tRua = tiposT.Where(tt => !Vermelho(tt)).OrderBy(tt => Math.Abs(Tam(tt) - 3.0)).FirstOrDefault() ?? tNota;
string rua = D("rua").ToUpper();
string linhaRua2 = (N("largura") > 0 ? "LARGURA " + N("largura").ToString("0.00", cult) + " m" : "") +
    (D("asfalto") != "" ? (N("largura") > 0 ? " · " : "") + (D("asfalto").ToLower().StartsWith("s") ? "RUA ASFALTADA" : "RUA SEM PAVIMENTAÇÃO") : "");
var nossosTextos = new List<string>();
if (rua != "") nossosTextos.Add(rua); if (linhaRua2 != "") nossosTextos.Add(linhaRua2);
foreach (var k in new[] { "lote_esq", "lote_dir", "lote_fundo" }) if (D(k) != "") nossosTextos.Add("LOTE " + D(k).ToUpper());
if (D("numero") != "") nossosTextos.Add("Nº " + D("numero"));
var avisos = new List<string>();

// --- estilo de linha de recuo: azul, tracejado
using (var t = new Transaction(document, "Skill: implantação")) {
    t.Start();
    var catLinhas = document.Settings.Categories.get_Item(BuiltInCategory.OST_Lines);
    Category sub = null; foreach (Category cs in catLinhas.SubCategories) if (cs.Name.ToUpper().Contains("RECUO")) { sub = cs; break; }
    if (sub == null) {
        sub = document.Settings.Categories.NewSubcategory(catLinhas, NomesVZ("linha_recuo", new[] { "VIZZE_PROJEÇÃO RECUO", "VZ-Projeção Recúo", "VZ-RECUO" })[0]);
        sub.LineColor = new Color(0, 0, 255); sub.SetLineWeight(1, GraphicsStyleType.Projection);
        var padrao = new FilteredElementCollector(document).OfClass(typeof(LinePatternElement)).Cast<LinePatternElement>()
            .OrderBy(lp => { var nn = lp.Name.ToUpper(); return nn.Contains("TRACEJ") ? 0 : nn.Contains("DASH") || nn.Contains("OCULT") || nn.Contains("HIDDEN") ? 1 : 9; }).FirstOrDefault();
        if (padrao != null) sub.SetLinePatternId(padrao.Id, GraphicsStyleType.Projection);
        log.AppendLine("estilo de linha \"" + sub.Name + "\" criado (azul" + (padrao != null ? ", " + padrao.Name : "") + ")");
    }
    var estilo = sub.GetGraphicsStyle(GraphicsStyleType.Projection);

    // vistas que recebem as linhas de recuo
    var nomesRecuo = D("vistas_recuo") != "" ? D("vistas_recuo").Split('|').Select(x => x.Trim()).ToList()
        /* regra de 16/12/2026: a seção 2 escreve só nas implantações; o recuo da planta executiva do térreo vem da 3.5 (so_recuo=sim) */
        : soRecuo ? planos.Where(v => SemAc(v.Name).Contains("EXECUTIVO") && v.GenLevel != null && SemAc(v.Name).Contains("TERREO") && !SemAc(v.Name).Contains("IMPLANTA")).Select(v => v.Name).Take(1).ToList()
        : vImps.Select(v => v.Name).ToList();
    var vistasRecuo = nomesRecuo.Select(nm => planos.FirstOrDefault(v => v.Name == nm)).Where(v => v != null).ToList();
    foreach (var nm in nomesRecuo.Where(nm => !planos.Any(v => v.Name == nm))) avisos.Add("vista de recuo \"" + nm + "\" não encontrada");

    if (refazer) {
        var apagar = new List<ElementId>();
        foreach (var vi in vImps) apagar.AddRange(new FilteredElementCollector(document, vi.Id).OfClass(typeof(TextNote)).Cast<TextNote>().Where(tn => nossosTextos.Contains(tn.Text.Trim()) || tn.Text.StartsWith("LOTE ") || tn.Text.StartsWith("Nº ")).Select(tn => tn.Id));
        foreach (var v in vistasRecuo) apagar.AddRange(new FilteredElementCollector(document, v.Id).OfClass(typeof(CurveElement)).Cast<CurveElement>().Where(ce => { try { return ce.LineStyle != null && ce.LineStyle.Id == estilo.Id; } catch { return false; } }).Select(ce => ce.Id));
        foreach (var v in vistasRecuo) apagar.AddRange(new FilteredElementCollector(document, v.Id).OfClass(typeof(TextNote)).Cast<TextNote>().Where(tn => tn.Text.Trim().StartsWith("RECUO ")).Select(tn => tn.Id));
        if (apagar.Count > 0) document.Delete(apagar.Distinct().ToList());
        /* linhas invisíveis da divisa que ficaram sem cota nenhuma (eram só das cotas de recuo apagadas) */
        document.Regenerate();
        foreach (var v in vistasRecuo) {
            var usadas = new HashSet<ElementId>(new FilteredElementCollector(document, v.Id).OfClass(typeof(Dimension)).Cast<Dimension>().SelectMany(d => { var l = new List<ElementId>(); try { foreach (Reference r in d.References) l.Add(r.ElementId); } catch { } return l; }));
            var soltas = new FilteredElementCollector(document, v.Id).OfClass(typeof(CurveElement)).Cast<CurveElement>().Where(ce => { try { return ce.LineStyle != null && (ce.LineStyle.Name == "<Linhas invisíveis>" || ce.LineStyle.Name == "<Invisible lines>") && !usadas.Contains(ce.Id) && (ce.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString() ?? "") == "SKILL RECUO"; } catch { return false; } }).Select(ce => ce.Id).ToList();
            if (soltas.Count > 0) document.Delete(soltas);
        }
        log.AppendLine("refazer: " + apagar.Count + " elementos anteriores apagados");
    } else if (vImps.Any(vi => new FilteredElementCollector(document, vi.Id).OfClass(typeof(TextNote)).Cast<TextNote>().Any(tn => nossosTextos.Contains(tn.Text.Trim())))) {
        t.RollBack(); return "A implantação já tem as anotações da skill — use \"refazer\" para gerar de novo.";
    }

    int n = 0;
    double esc = 0, z = 0;
    foreach (var vi in vImps) { vImp = vi;
    esc = vImp.Scale; Func<double, double> Pap = mm => F(mm / 1000.0 * esc);
    z = vImp.GenLevel != null ? vImp.GenLevel.Elevation : 0;
    Func<XYZ, XYZ> Z = p => new XYZ(p.X, p.Y, z);
    var optC = new TextNoteOptions(tNota.Id) { HorizontalAlignment = HorizontalTextAlignment.Center };
    var optR = new TextNoteOptions(tRua.Id) { HorizontalAlignment = HorizontalTextAlignment.Center };
    // direção da frente: rotação do texto da rua ao longo da testada (frente em X: texto horizontal)
    double ang = (frente == "x0" || frente == "x1") ? Math.PI / 2 : 0;
    Action<string, XYZ, TextNoteOptions, double> Texto = (txt, p, op, a) => { try { var o = new TextNoteOptions(op.TypeId) { HorizontalAlignment = op.HorizontalAlignment, Rotation = a }; TextNote.Create(document, vImp.Id, Z(p), txt, o); n++; } catch (Exception ex) { avisos.Add("\"" + txt + "\": " + ex.Message); } };
    // rua: no leito, 3 m além da calçada
    if (rua != "") Texto(rua, Pt(W / 2, -cw - F(3.0)), optR, ang); else avisos.Add("sem nome da rua (rua=…)");
    if (linhaRua2 != "") Texto(linhaRua2, Pt(W / 2, -cw - F(3.0) - Pap(6)), optC, ang); else avisos.Add("sem largura/pavimentação da rua (largura=…; asfalto=…)");
    // lotes vizinhos: 2 m fora de cada divisa, no meio da profundidade
    if (D("lote_esq") != "") Texto("LOTE " + D("lote_esq").ToUpper(), Pt(-F(2.0), Dp / 2), optC, 0);
    if (D("lote_dir") != "") Texto("LOTE " + D("lote_dir").ToUpper(), Pt(W + F(2.0), Dp / 2), optC, 0);
    if (D("lote_fundo") != "") Texto("LOTE " + D("lote_fundo").ToUpper(), Pt(W / 2, Dp + F(2.0)), optC, 0);
    if (D("lote_esq") == "" && D("lote_dir") == "") avisos.Add("sem números dos lotes vizinhos (lote_esq=…; lote_dir=…)");
    // numeração predial: junto à frente, dentro do lote
    if (D("numero") != "") Texto("Nº " + D("numero"), Pt(W / 2, F(1.0)), optC, 0); else avisos.Add("sem numeração predial (numero=…)");
    /* norte: fica só com a 2.3 (06_norte_vistas), que gira e posiciona igual às outras plantas (teste de 16/12/2026: o norte
       que esta rotina punha na IMPLANTAÇÃO saía sem girar, diferente dos demais) */
    }
    // linhas de recuo
    double rf = N("recuo_frente"), rfu = N("recuo_fundo"), rl = N("recuo_lateral"), re = N("recuo_esq") > 0 ? N("recuo_esq") : rl, rd = N("recuo_dir") > 0 ? N("recuo_dir") : rl;
    var linhas = new List<Tuple<string, XYZ, XYZ>>();
    if (rf > 0) linhas.Add(Tuple.Create("frente " + rf.ToString("0.00", cult), Pt(0, F(rf)), Pt(W, F(rf))));
    if (rfu > 0) linhas.Add(Tuple.Create("fundo " + rfu.ToString("0.00", cult), Pt(0, Dp - F(rfu)), Pt(W, Dp - F(rfu))));
    if (re > 0) linhas.Add(Tuple.Create("esquerda " + re.ToString("0.00", cult), Pt(F(re), 0), Pt(F(re), Dp)));
    if (rd > 0) linhas.Add(Tuple.Create("direita " + rd.ToString("0.00", cult), Pt(W - F(rd), 0), Pt(W - F(rd), Dp)));
    if (linhas.Count == 0) avisos.Add("sem recuos informados (recuo_frente=…; recuo_lateral=…; recuo_fundo=…): linhas de recuo não desenhadas");
    /* divisa correspondente a cada recuo (mesmo lado) e nome do texto */
    var divisas = new Dictionary<string, Tuple<XYZ, XYZ, string, double>> {
        { "frente", Tuple.Create(Pt(0, 0), Pt(W, 0), "RECUO FRONTAL", rf) }, { "fundo", Tuple.Create(Pt(0, Dp), Pt(W, Dp), "RECUO DE FUNDO", rfu) },
        { "esquerda", Tuple.Create(Pt(0, 0), Pt(0, Dp), "RECUO LATERAL ESQUERDO", re) }, { "direita", Tuple.Create(Pt(W, 0), Pt(W, Dp), "RECUO LATERAL DIREITO", rd) } };
    var tiposCota = new FilteredElementCollector(document).OfClass(typeof(DimensionType)).Cast<DimensionType>().Where(d => d.StyleType == DimensionStyleType.Linear).ToList();
    Func<int, DimensionType> TipoCota = e => {
        var ach = AcharNomeVZ(tiposCota.Cast<Element>(), NomesVZ(e > 50 ? "cota_executivo_1_100" : "cota_executivo_1_50", e > 50 ? new[] { "VIZZE_COTA EXECUTIVO 1-100", "VZ-Cota Executivo 1-100" } : new[] { "VIZZE_COTA EXECUTIVO 1-50", "VZ-Cota Executivo 1-50" })) as DimensionType;
        return ach ?? tiposCota.Where(d => d.Name.StartsWith("VIZZE") || d.Name.StartsWith("VZ")).FirstOrDefault(); };
    var invis = new FilteredElementCollector(document).OfClass(typeof(GraphicsStyle)).Cast<GraphicsStyle>().FirstOrDefault(g => g.Name == "<Linhas invisíveis>" || g.Name == "<Invisible lines>");
    int nl = 0, nCotaR = 0, nTxtR = 0;
    var textosRecuo = new List<Tuple<TextNote, XYZ, XYZ, double, View>>();   // texto, ponto da linha, lado de dentro, afastamento, vista
    foreach (var v in vistasRecuo) { double zv = v.GenLevel != null ? v.GenLevel.Elevation : 0; double escV = v.Scale; Func<double, double> PapV = mm => F(mm / 1000.0 * escV);
        Func<XYZ, XYZ> ZV = q => new XYZ(q.X, q.Y, zv); var tCota = TipoCota(v.Scale);
        foreach (var ln in linhas) {
            DetailCurve dc;
            try { dc = document.Create.NewDetailCurve(v, Line.CreateBound(ZV(ln.Item2), ZV(ln.Item3))); dc.LineStyle = estilo; nl++; }
            catch (Exception ex) { avisos.Add("recuo " + ln.Item1 + " em " + v.Name + ": " + ex.Message); continue; }
            var lado = ln.Item1.Split(' ')[0]; var dv = divisas[lado];
            var dirL = (ln.Item3 - ln.Item2).Normalize(); var perp = (ZV(ln.Item2) - ZV(dv.Item1)); var perpN = perp.Subtract(dirL.Multiply(perp.DotProduct(dirL)));
            /* cota: divisa → linha de recuo, a 1/4 do comprimento */
            try {
                var dd = document.Create.NewDetailCurve(v, Line.CreateBound(ZV(dv.Item1), ZV(dv.Item2))); if (invis != null) dd.LineStyle = invis;
                dd.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.Set("SKILL RECUO");
                var pBase = ZV(dv.Item1) + (ZV(dv.Item2) - ZV(dv.Item1)).Multiply(0.25);
                var ra = new ReferenceArray(); ra.Append(dd.GeometryCurve.Reference); ra.Append(dc.GeometryCurve.Reference);
                var linhaCota = Line.CreateBound(pBase, pBase + perpN);
                if (tCota != null) document.Create.NewDimension(v, linhaCota, ra, tCota); else document.Create.NewDimension(v, linhaCota, ra);
                nCotaR++;
            } catch (Exception ex) { avisos.Add("cota do recuo " + ln.Item1 + " em " + v.Name + ": " + ex.Message); }
            /* texto: ao longo da linha, a 60% do comprimento, por dentro do recuo; o afastamento de 1,5 mm de papel
               (da linha até a borda do texto, igual nos quatro lados) é acertado depois de regenerar, pela caixa do texto */
            try {
                var dentro = perpN.GetLength() > 1e-9 ? perpN.Normalize() : XYZ.BasisY;
                var pT = ZV(ln.Item2) + (ZV(ln.Item3) - ZV(ln.Item2)).Multiply(0.6) + dentro.Multiply(PapV(1.5));
                double rot = Math.Abs(dirL.X) >= Math.Abs(dirL.Y) ? 0 : Math.PI / 2;
                var tn = TextNote.Create(document, v.Id, pT, dv.Item3 + " " + dv.Item4.ToString("0.00", cult) + " m", new TextNoteOptions(tNota.Id) { HorizontalAlignment = HorizontalTextAlignment.Center, Rotation = rot });
                textosRecuo.Add(Tuple.Create(tn, ZV(ln.Item2), dentro, PapV(1.5), (View)v));
                nTxtR++;
            } catch (Exception ex) { avisos.Add("texto do recuo " + ln.Item1 + " em " + v.Name + ": " + ex.Message); }
        } }
    if (textosRecuo.Count > 0) {
        document.Regenerate();
        foreach (var tr in textosRecuo) { var bb = tr.Item1.get_BoundingBox(tr.Item5); if (bb == null) continue;
            /* distância da linha até a borda do texto mais perto dela, medida para dentro do recuo */
            double d = Math.Min((bb.Min - tr.Item2).DotProduct(tr.Item3), (bb.Max - tr.Item2).DotProduct(tr.Item3));
            if (Math.Abs(tr.Item4 - d) > F(0.001)) ElementTransformUtils.MoveElement(document, tr.Item1.Id, tr.Item3.Multiply(tr.Item4 - d)); }
    }
    t.Commit();
    log.AppendLine("Implantação \"" + nomeImp + "\": lote " + (W * 0.3048).ToString("0.00", cult) + " × " + (Dp * 0.3048).ToString("0.00", cult) + " m (" + origemLote + "), frente " + frente
        + " | " + n + " anotações | " + nl + " linhas de recuo (" + nCotaR + " cotas, " + nTxtR + " textos) em " + vistasRecuo.Count + " vista(s)" + (linhas.Count > 0 ? " (" + string.Join(", ", linhas.Select(l => l.Item1)) + " m)" : ""));
}
if (avisos.Count > 0) log.AppendLine("Avisos:\n  " + string.Join("\n  ", avisos.Distinct()));
return log.ToString();
