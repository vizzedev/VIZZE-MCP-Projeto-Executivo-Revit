// SKILL EXECUTIVO REVIT — Fases 2 e 6: implantação — cotas de todos os lados das hachuras, recorte e nome da rua
// send_code_to_revit · transactionMode "none" · rode depois de 02_areas_legenda.cs (hachuras) e de 02_cotas_lote.cs (lote)
// parameters[0] = vistas separadas por ";" (vazio = todas as plantas com "IMPLANTA" no nome)
// parameters[1] = nome da rua da frente (questionário, bloco 2b; ex.: "RUA NELSON MAIA"). Vazio = não escreve a rua.
// parameters[2] = "sim" se a rua é asfaltada (escreve "RUA POSSUI PAV. ASFÁLTICA" na linha de baixo)
// Regras (19/11/2026):
//   - cada LADO de cada polígono de hachura (área construída de cada pavimento, permeável, piscina) leva sua cota POR FORA do
//     polígono, junto da face que mede (resposta nº 20 do arquiteto, 09/12/2026; antes ficava por dentro); lado igual em duas
//     hachuras (térreo × superior) leva uma cota só. Térreo, permeável e piscina a 4 mm (papel) da face (dúvida C17, 09/12/2026); pavimentos de cima a
//     10 mm (as hachuras se sobrepõem e as cotas não podem cair umas sobre as outras). Lado que fica sobre a divisa do lote é
//     cotado por dentro: por fora dele ficam as cotas externas do terreno (02_cotas_lote.cs, que também cota o lote nesta vista);
//   - referências: arestas da própria região preenchida (geometria com ComputeReferences); tipo de cota "…Executivo 1-<escala>";
//   - nome da rua (SKILL.md › Planta de layout): ~4,5–5 mm no papel, paralelo à testada, justo à calçada (0,15 m depois do
//     meio-fio/asfalto) e alinhado pela esquerda na divisa esquerda (olhando o lote da rua); "RUA POSSUI PAV. ASFÁLTICA" em
//     2,5 mm logo depois, para fora. Lido da rua: o texto corre da esquerda para a direita de quem olha o lote;
//   - recorte: lote + 1,0 m nos três lados e, do lado da rua, até depois dos textos.
// Apaga antes as cotas desta rotina (as que medem arestas de regiões preenchidas) e os textos da rua que ela pôs. Uma transação (Ctrl+Z desfaz). Não salva.
Func<int, string> P = i => parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
Func<double, double> F = m => m / 0.3048;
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
string rua = P(1).ToUpper(); bool asfalto = P(2).ToLower().StartsWith("s");
const string NOTA_ASF = "RUA POSSUI PAV. ASFÁLTICA";
var nomes = P(0).Split(';').Select(x => x.Trim()).Where(x => x != "").ToList();
var vistas = new FilteredElementCollector(document).OfClass(typeof(ViewPlan)).Cast<ViewPlan>().Where(v => !v.IsTemplate && (nomes.Count > 0 ? nomes.Contains(v.Name) : v.Name.ToUpper().Contains("IMPLANTA"))).ToList();
if (vistas.Count == 0) return "ERRO: nenhuma vista de implantação encontrada.";
// lote e lado da rua
var lote = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_SiteProperty).OfClass(typeof(PropertyLine)).ToElements()
    .Where(e => !((e.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString() ?? "").ToUpper().Contains("RECUO")))
    .OrderByDescending(e => { var b = e.get_BoundingBox(null); return (b.Max.X - b.Min.X) * (b.Max.Y - b.Min.Y); }).Select(e => e.get_BoundingBox(null)).FirstOrDefault();
if (lote == null) return "ERRO: sem linha de propriedade do lote.";
double lx0 = lote.Min.X, ly0 = lote.Min.Y, lx1 = lote.Max.X, ly1 = lote.Max.Y;
var calc = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_Rooms).WhereElementIsNotElementType().Cast<Autodesk.Revit.DB.Architecture.Room>().FirstOrDefault(r => r.Area > 0 && (r.get_Parameter(BuiltInParameter.ROOM_NAME).AsString() ?? "").ToUpper().Replace("Ç", "C").Contains("CALCADA"));
XYZ n = null;   // normal do lote para a rua
double borda = 0;   // coordenada (ao longo de n) onde a rua começa: meio-fio/sarjeta da skill, senão fim da calçada
if (calc != null) { var cb = calc.get_BoundingBox(null);
    if (cb.Min.X >= lx1 - F(0.1)) n = XYZ.BasisX; else if (cb.Max.X <= lx0 + F(0.1)) n = -XYZ.BasisX; else if (cb.Min.Y >= ly1 - F(0.1)) n = XYZ.BasisY; else if (cb.Max.Y <= ly0 + F(0.1)) n = -XYZ.BasisY;
    if (n != null) { borda = Math.Max(cb.Max.DotProduct(n), cb.Min.DotProduct(n));
        foreach (var mf in new FilteredElementCollector(document).OfClass(typeof(FamilyInstance)).Cast<FamilyInstance>().Where(i => NomesVZ("meio_fio", new[] { "VIZZE_MEIO-FIO", "VZ-MEIO-FIO", "VZ-Meio-Fio com Rebaixo" }).Any(px => i.Symbol.FamilyName.StartsWith(px, StringComparison.OrdinalIgnoreCase)))) { var mb = mf.get_BoundingBox(null); borda = Math.Max(borda, Math.Max(mb.Max.DotProduct(n), mb.Min.DotProduct(n))); } } }
if (n == null && rua != "") log.AppendLine("⚠ sem ambiente CALÇADA encostado no lote: rua não escrita (não sei qual lado é a frente)");
var u = n != null ? new XYZ(-n.Y, n.X, 0) : XYZ.BasisX;   // ao longo da testada, da esquerda para a direita de quem olha o lote da rua
// divisa esquerda (olhando da rua) = menor coordenada em u entre os cantos do lote
var cantos = new[] { new XYZ(lx0, ly0, 0), new XYZ(lx1, ly0, 0), new XYZ(lx1, ly1, 0), new XYZ(lx0, ly1, 0) };
double uEsq = cantos.Min(c => c.DotProduct(u));
var tiposT = new FilteredElementCollector(document).OfClass(typeof(TextNoteType)).Cast<TextNoteType>().ToList();
Func<TextNoteType, double> Tam = tt => (tt.get_Parameter(BuiltInParameter.TEXT_SIZE)?.AsDouble() ?? 0) * 304.8;
Func<TextNoteType, bool> Preto = tt => (tt.get_Parameter(BuiltInParameter.LINE_COLOR)?.AsInteger() ?? 0) == 0;
var tGr = tiposT.Where(Preto).OrderBy(tt => Math.Abs(Tam(tt) - 4.75)).FirstOrDefault() ?? tiposT.First();
var tPq = tiposT.Where(Preto).OrderBy(tt => Math.Abs(Tam(tt) - 2.5)).FirstOrDefault() ?? tiposT.First();
var tiposC = new FilteredElementCollector(document).OfClass(typeof(DimensionType)).Cast<DimensionType>().Where(d => d.StyleType == DimensionStyleType.Linear).ToList();
Func<DimensionType, int> Esc = d => { var m = System.Text.RegularExpressions.Regex.Match(d.Name.Replace("/", "-"), @"1-(\d+)\s*$"); return m.Success ? int.Parse(m.Groups[1].Value) : 0; };
Func<List<XYZ>, XYZ, bool> Dentro = (pol, p) => { bool d = false; for (int i = 0, j = pol.Count - 1; i < pol.Count; j = i++) { var a = pol[i]; var b = pol[j]; if (((a.Y > p.Y) != (b.Y > p.Y)) && (p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X)) d = !d; } return d; };
using (var t = new Transaction(document, "Skill: implantação — cotas das hachuras e rua")) {
    t.Start();
    foreach (var v in vistas) {
        var tipo = tiposC.Where(d => Esc(d) > 0).OrderByDescending(d => d.Name.ToUpper().Contains("EXECUTIVO")).ThenBy(d => Math.Abs(Esc(d) - v.Scale)).FirstOrDefault();
        double esc = v.Scale;
        // limpa o que esta rotina fez antes
        var velhas = new FilteredElementCollector(document, v.Id).OfClass(typeof(Dimension)).Cast<Dimension>().Where(d => { if (d is SpotDimension) return false; try { foreach (Reference r in d.References) if (document.GetElement(r.ElementId) is FilledRegion) return true; } catch { } return false; }).Select(d => d.Id).ToList();
        velhas.AddRange(new FilteredElementCollector(document, v.Id).OfClass(typeof(TextNote)).Cast<TextNote>().Where(x => { var tx = x.Text.Trim().ToUpper(); return tx == NOTA_ASF || (rua != "" && tx == rua); }).Select(x => x.Id));
        if (velhas.Count > 0) document.Delete(velhas);
        // cotas de todos os lados das hachuras
        var feitos = new HashSet<string>(); int nd = 0, falhas = 0;
        var regs = new FilteredElementCollector(document, v.Id).OfClass(typeof(FilledRegion)).Cast<FilledRegion>().ToList();
        /* ordem: térreo, pavimentos de cima, permeável/piscina — lado repetido fica com a primeira (a casa é cotada por fora
           pelo térreo, não pelo furo da permeável) */
        foreach (var fr in regs.OrderBy(r => { var nm = document.GetElement(r.GetTypeId()).Name.ToUpper(); return nm.Contains("TÉRREO") || nm.Contains("TERREO") ? 0 : nm.Contains("PERME") || nm.Contains("PISCINA") ? 2 : 1; })) {
            var nm = document.GetElement(fr.GetTypeId()).Name.ToUpper();
            if (!(nm.Contains("ÁREA") || nm.Contains("AREA"))) continue;
            double off = F((nm.Contains("TÉRREO") || nm.Contains("TERREO") || nm.Contains("PERME") || nm.Contains("PISCINA") ? 4.0 : 10.0) / 1000.0 * esc);
            var pol = fr.GetBoundaries()[0].Select(c => c.GetEndPoint(0)).ToList();
            var furos = fr.GetBoundaries().Skip(1).Select(lo => lo.Select(c => c.GetEndPoint(0)).ToList()).ToList();
            /* dentro da hachura = dentro do contorno e fora dos furos (vão da escada): a cota de um furo vai para dentro dele */
            Func<XYZ, bool> NaRegiao = pt => Dentro(pol, pt) && !furos.Any(f => Dentro(f, pt));
            var ar = new List<Tuple<Line, Reference>>();
            /* lados a cotar: guardados antes, para pôr na MESMA linha todas as cotas do mesmo lado da hachura (Vizze, 16/12/2026:
               cotas a distâncias diferentes; devem ficar alinhadas, como uma cadeia contínua) */
            var pend = new List<Tuple<XYZ, XYZ, ReferenceArray, XYZ, bool>>();   // p0, p1, referências, direção da cota, na divisa
            foreach (var g in fr.get_Geometry(new Options { View = v, ComputeReferences = true })) { var so = g as Solid; if (so == null) continue;
                foreach (Edge e in so.Edges) { var c = e.AsCurve() as Line; if (c != null && e.Reference != null) ar.Add(Tuple.Create(c, e.Reference)); } }
            foreach (var a in ar) {
                var L = a.Item1; var p0 = L.GetEndPoint(0); var p1 = L.GetEndPoint(1); bool hz = Math.Abs(L.Direction.X) > 0.99; if (!hz && Math.Abs(L.Direction.Y) < 0.99) { falhas++; continue; }
                var chave = string.Join("|", new[] { p0, p1 }.Select(p => Math.Round(p.X * 0.3048, 2) + "," + Math.Round(p.Y * 0.3048, 2)).OrderBy(x => x));
                if (!feitos.Add(chave)) continue;
                Func<XYZ, Reference> Ponta = pt => ar.Where(q => q.Item2 != a.Item2 && (hz ? Math.Abs(q.Item1.Direction.Y) > 0.99 : Math.Abs(q.Item1.Direction.X) > 0.99) && (q.Item1.GetEndPoint(0).DistanceTo(pt) < 1e-3 || q.Item1.GetEndPoint(1).DistanceTo(pt) < 1e-3)).Select(q => q.Item2).FirstOrDefault();
                var r0 = Ponta(p0); var r1 = Ponta(p1); if (r0 == null || r1 == null) { falhas++; continue; }
                var nr = hz ? XYZ.BasisY : XYZ.BasisX; var dnDentro = NaRegiao((p0 + p1) / 2 + nr * F(0.05)) ? nr : -nr;
                double cLado = hz ? p0.Y : p0.X; bool naDivisa = hz ? (Math.Abs(cLado - ly0) < F(0.02) || Math.Abs(cLado - ly1) < F(0.02)) : (Math.Abs(cLado - lx0) < F(0.02) || Math.Abs(cLado - lx1) < F(0.02));
                var dn = naDivisa ? dnDentro : -dnDentro;
                var ra = new ReferenceArray(); ra.Append(r0); ra.Append(r1);
                pend.Add(Tuple.Create(p0, p1, ra, dn, naDivisa));
            }
            /* linha de cada lado = face mais externa daquele lado + afastamento; todas as cotas do lado nela */
            /* só os lados do contorno externo se alinham; lado de um furo (ex.: a casa dentro da permeável) fica na sua própria linha */
            Func<XYZ, bool> NoExterno = pt => { for (int i = 0; i < pol.Count; i++) { var a0 = pol[i]; var a1 = pol[(i + 1) % pol.Count]; var sg = Line.CreateBound(new XYZ(a0.X, a0.Y, 0), new XYZ(a1.X, a1.Y, 0)); if (sg.Distance(new XYZ(pt.X, pt.Y, 0)) < 1e-3) return true; } return false; };
            int k = 0;
            foreach (var grp in pend.GroupBy(q => NoExterno(q.Item1) && NoExterno(q.Item2) ? Math.Round(q.Item4.X) + "," + Math.Round(q.Item4.Y) + "," + q.Item5 : "furo" + (k++))) {
                var dn = grp.First().Item4;
                double ext = grp.Max(q => q.Item1.DotProduct(dn));
                foreach (var q in grp) {
                    /* furo (vão da escada) é pequeno: cota a 4 mm, para as cotas de lados opostos não se cruzarem */
                    double desl = ext - q.Item1.DotProduct(dn) + (grp.Key.StartsWith("furo") ? F(4.0 / 1000.0 * esc) : off);
                    try { var q0 = q.Item1 + dn * desl; var q1 = q.Item2 + dn * desl; var ln = Line.CreateBound(new XYZ(q0.X, q0.Y, 0), new XYZ(q1.X, q1.Y, 0));
                        if (tipo != null) document.Create.NewDimension(v, ln, q.Item3, tipo); else document.Create.NewDimension(v, ln, q.Item3); nd++; } catch { falhas++; }
                }
            }
        }
        // rua
        double alcance = 0;
        if (n != null && rua != "") {
            double hG = tGr.get_Parameter(BuiltInParameter.TEXT_SIZE).AsDouble() * esc, hP = tPq.get_Parameter(BuiltInParameter.TEXT_SIZE).AsDouble() * esc;
            double rot = Math.Atan2(u.Y, u.X);
            // ponto de inserção: canto inferior esquerdo do texto; o "para cima" do texto aponta para o lote (−n)
            double d1 = borda + F(0.15) + hG;
            var p1 = new XYZ(u.X * uEsq + n.X * d1, u.Y * uEsq + n.Y * d1, 0);
            TextNote.Create(document, v.Id, p1, rua, new TextNoteOptions(tGr.Id) { HorizontalAlignment = HorizontalTextAlignment.Left, Rotation = rot });
            alcance = d1;
            if (asfalto) { double d2 = d1 + F(0.25) + hP * 1.6; var p2 = new XYZ(u.X * uEsq + n.X * d2, u.Y * uEsq + n.Y * d2, 0);
                TextNote.Create(document, v.Id, p2, NOTA_ASF, new TextNoteOptions(tPq.Id) { HorizontalAlignment = HorizontalTextAlignment.Left, Rotation = rot }); alcance = d2; }
        }
        // recorte: lote + 1,0 m; do lado da rua até depois dos textos
        double m = F(1.0); double x0 = lx0 - m, y0 = ly0 - m, x1 = lx1 + m, y1 = ly1 + m;
        if (n != null && alcance > 0) { double fim = alcance + F(0.6); if (n.X > 0.5) x1 = Math.Max(x1, fim); if (n.X < -0.5) x0 = Math.Min(x0, -fim); if (n.Y > 0.5) y1 = Math.Max(y1, fim); if (n.Y < -0.5) y0 = Math.Min(y0, -fim); }
        v.CropBoxActive = true; v.CropBoxVisible = false;
        var cbx = v.CropBox; cbx.Min = new XYZ(x0, y0, cbx.Min.Z); cbx.Max = new XYZ(x1, y1, cbx.Max.Z); v.CropBox = cbx;
        log.AppendLine(v.Name + ": " + nd + " cotas de lados das hachuras" + (falhas > 0 ? " (" + falhas + " lados sem referência)" : "") + (rua != "" && n != null ? "; rua \"" + rua + "\"" + (asfalto ? " + pavimentação" : "") : "") + "; recorte ajustado");
    }
    t.Commit();
}
return log.ToString() + "Depois: reposicione a implantação na folha e rode 06_norte.cs.";
