// 09_cotas_detalhes.cs — Fase 9 (caderno DET): cotas automáticas das montagens (resposta nº 22 do arquiteto, 09/12/2026)
// send_code_to_revit · transactionMode "none"
// ESQUADRIAS (portas e janelas): na elevação de cada montagem, 2 cotas de 1 trecho — LARGURA (embaixo) e ALTURA (à direita),
//   presas às referências Esquerda/Direita e Inferior/Superior da própria família, a 4,5 mm (papel) da peça.
//   Tipo "VIZZE_COTA EXECUTIVO 1-<escala da vista>" (resposta nº 25: executivo para elementos).
// BANCADAS (componentes de gabinete): na elevação, uma cadeia vertical à direita com todos os níveis de face horizontal da
//   pedra (base, topo, frontão) — espessura e frontão; na vista de topo, a PROFUNDIDADE (faces de frente e de fundo).
//   Tipo "VIZZE_COTA AZUL 1-50" (resposta nº 25: azul só nas bancadas).
//   A altura do piso fica de fora: a vista de montagem só mostra as peças da montagem (o piso não aparece para cotar) —
//   o relatório avisa.
// parameters[0] = grupos "esquadrias;bancadas" (vazio = os dois)
// parameters[1] = filtro de nomes de montagem separados por ";" (vazio = todas)
// parameters[2] = "refazer" apaga antes as cotas lineares das vistas dessas montagens
// Uma transação "Skill: cotas das montagens" (Ctrl+Z desfaz). Não salva.
Func<int, string> P = i => parameters != null && parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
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
var grupos = (P(0) == "" ? "esquadrias;bancadas" : P(0).ToLower()).Split(';').Select(s => s.Trim()).ToList();
var filtro = P(1) == "" ? new List<string>() : P(1).ToUpper().Split(';').Select(s => s.Trim()).Where(s => s != "").ToList();
bool refazer = P(2).ToLower() == "refazer";
var tiposCota = new FilteredElementCollector(document).OfClass(typeof(DimensionType)).Cast<DimensionType>().Where(d => d.StyleType == DimensionStyleType.Linear).ToList();
Func<int, DimensionType> TipoExec = esc => (AcharNomeVZ(tiposCota.Cast<Element>(), esc == 50 ? NomesVZ("cota_executivo_1_50", new[] { "VIZZE_COTA EXECUTIVO 1-50" }) : esc == 100 ? NomesVZ("cota_executivo_1_100", new[] { "VIZZE_COTA EXECUTIVO 1-100" }) : new[] { "VIZZE_COTA EXECUTIVO 1-" + esc }) as DimensionType)
    ?? tiposCota.Where(d => d.Name.ToUpper().Contains("EXECUTIVO") && !d.Name.ToUpper().Contains("AZUL")).OrderBy(d => { var m = System.Text.RegularExpressions.Regex.Match(d.Name, @"1-(\d+)"); return m.Success ? Math.Abs(int.Parse(m.Groups[1].Value) - esc) : 999; }).FirstOrDefault();
var tipoAzul = AcharNomeVZ(tiposCota.Cast<Element>(), NomesVZ("cota_azul_1_50", new[] { "VIZZE_COTA AZUL 1-50" })) as DimensionType;
if (grupos.Contains("bancadas") && tipoAzul == null) log.AppendLine("⚠ tipo \"VIZZE_COTA AZUL 1-50\" não encontrado — bancadas com o tipo padrão");
/* faces planas (com referência) de um elemento na vista: símbolo transformado para coordenadas do modelo */
Func<Element, View, List<Tuple<PlanarFace, Transform>>> Faces = (e, v) => {
    var res = new List<Tuple<PlanarFace, Transform>>(); GeometryElement ge; try { ge = e.get_Geometry(new Options { ComputeReferences = true, View = v }); } catch { return res; } if (ge == null) return res;
    foreach (var g in ge) {
        if (g is Solid so) { foreach (Face f in so.Faces) if (f is PlanarFace pf && pf.Reference != null) res.Add(Tuple.Create(pf, Transform.Identity)); }
        else if (g is GeometryInstance gi) foreach (var g2 in gi.GetSymbolGeometry()) if (g2 is Solid s2) foreach (Face f in s2.Faces) if (f is PlanarFace pf2 && pf2.Reference != null) res.Add(Tuple.Create(pf2, gi.Transform));
    }
    return res;
};
int nEsq = 0, nBanc = 0; var avisos = new List<string>();
var vistasMont = new FilteredElementCollector(document).OfClass(typeof(View)).Cast<View>().Where(v => !v.IsTemplate && v.AssociatedAssemblyInstanceId != ElementId.InvalidElementId).ToList();
using (var t = new Transaction(document, "Skill: cotas das montagens")) {
    t.Start();
    foreach (var a in new FilteredElementCollector(document).OfClass(typeof(AssemblyInstance)).Cast<AssemblyInstance>().OrderBy(x => x.AssemblyTypeName)) {
        if (filtro.Count > 0 && !filtro.Contains(a.AssemblyTypeName.ToUpper())) continue;
        var membros = a.GetMemberIds().Select(i => document.GetElement(i)).ToList();
        var fi = membros.OfType<FamilyInstance>().FirstOrDefault(e => e.Category != null && (e.Category.Id.Value == (long)BuiltInCategory.OST_Doors || e.Category.Id.Value == (long)BuiltInCategory.OST_Windows));
        var banc = membros.FirstOrDefault(e => e.Category != null && e.Category.Id.Value == (long)BuiltInCategory.OST_Casework);
        bool ehEsq = fi != null && grupos.Contains("esquadrias"), ehBanc = fi == null && banc != null && grupos.Contains("bancadas");
        if (!ehEsq && !ehBanc) continue;
        var vistas = vistasMont.Where(v => v.AssociatedAssemblyInstanceId == a.Id).ToList();
        var elev = vistas.FirstOrDefault(v => v.ViewType == ViewType.Detail && Math.Abs(v.ViewDirection.Z) < 0.1);
        var topo = vistas.FirstOrDefault(v => v.ViewType == ViewType.Detail && v.ViewDirection.Z > 0.9);
        if (elev == null) { avisos.Add(a.AssemblyTypeName + ": sem elevação na montagem"); continue; }
        if (refazer) foreach (var v in new[] { elev, topo }.Where(x => x != null)) { var ds = new FilteredElementCollector(document, v.Id).OfClass(typeof(Dimension)).Where(d => !(d is SpotDimension)).Select(d => d.Id).ToList(); if (ds.Count > 0) document.Delete(ds); }
        else if (new FilteredElementCollector(document, elev.Id).OfClass(typeof(Dimension)).GetElementCount() > 0) { avisos.Add(a.AssemblyTypeName + ": já tem cotas (use \"refazer\")"); continue; }
        Func<View, double, double> Pap = (v, mm) => mm / 304.8 * v.Scale;
        var dR = elev.RightDirection; var dV = elev.ViewDirection; double prof = elev.Origin.DotProduct(dV);
        if (ehEsq) {
            var bb = fi.get_BoundingBox(null); if (bb == null) continue;
            var rl = fi.GetReferences(FamilyInstanceReferenceType.Left); var rr = fi.GetReferences(FamilyInstanceReferenceType.Right);
            var rb = fi.GetReferences(FamilyInstanceReferenceType.Bottom); var rt = fi.GetReferences(FamilyInstanceReferenceType.Top);
            var hs = new[] { bb.Min, bb.Max, new XYZ(bb.Min.X, bb.Max.Y, 0), new XYZ(bb.Max.X, bb.Min.Y, 0) }.Select(q => q.DotProduct(dR)).ToList();
            double hMin = hs.Min(), hMax = hs.Max(); var tipo = TipoExec(elev.Scale);
            Func<double, double, XYZ> Pt = (h, z) => { var q = dR.Multiply(h) + dV.Multiply(prof); return new XYZ(q.X, q.Y, z); };
            int feitas = 0;
            if (rl.Count > 0 && rr.Count > 0) { var ra = new ReferenceArray(); ra.Append(rl[0]); ra.Append(rr[0]); double z = bb.Min.Z - Pap(elev, 4.5);
                try { if (tipo != null) document.Create.NewDimension(elev, Line.CreateBound(Pt(hMin, z), Pt(hMax, z)), ra, tipo); else document.Create.NewDimension(elev, Line.CreateBound(Pt(hMin, z), Pt(hMax, z)), ra); feitas++; } catch (Exception ex) { avisos.Add(a.AssemblyTypeName + ": largura — " + ex.Message); } }
            else avisos.Add(a.AssemblyTypeName + ": a família não tem referências Esquerda/Direita (largura não cotada)");
            if (rb.Count > 0 && rt.Count > 0) { var ra = new ReferenceArray(); ra.Append(rb[0]); ra.Append(rt[0]); double h = hMax + Pap(elev, 4.5);
                try { if (tipo != null) document.Create.NewDimension(elev, Line.CreateBound(Pt(h, bb.Min.Z), Pt(h, bb.Max.Z)), ra, tipo); else document.Create.NewDimension(elev, Line.CreateBound(Pt(h, bb.Min.Z), Pt(h, bb.Max.Z)), ra); feitas++; } catch (Exception ex) { avisos.Add(a.AssemblyTypeName + ": altura — " + ex.Message); } }
            else avisos.Add(a.AssemblyTypeName + ": a família não tem referências Inferior/Superior (altura não cotada)");
            if (feitas > 0) nEsq++;
        } else {
            var bb = banc.get_BoundingBox(null); if (bb == null) continue;
            /* elevação: cadeia vertical com os níveis de face horizontal da pedra (espessura, frontão) */
            var fz = Faces(banc, elev).Where(q => Math.Abs(q.Item2.OfVector(q.Item1.FaceNormal).Z) > 0.999).Select(q => Tuple.Create(q.Item2.OfPoint(q.Item1.Origin).Z, q.Item1.Reference)).OrderBy(q => q.Item1).ToList();
            var uz = new List<Tuple<double, Reference>>(); foreach (var q in fz) if (uz.Count == 0 || q.Item1 - uz[uz.Count - 1].Item1 > 0.005 / 0.3048) uz.Add(q);
            var hs = new[] { bb.Min, bb.Max, new XYZ(bb.Min.X, bb.Max.Y, 0), new XYZ(bb.Max.X, bb.Min.Y, 0) }.Select(q => q.DotProduct(dR)).ToList();
            Func<double, double, XYZ> Pt = (h, z) => { var q = dR.Multiply(h) + dV.Multiply(prof); return new XYZ(q.X, q.Y, z); };
            int feitas = 0;
            if (uz.Count >= 2) { var ra = new ReferenceArray(); foreach (var q in uz) ra.Append(q.Item2); double h = hs.Max() + Pap(elev, 4.5);
                try { var ln = Line.CreateBound(Pt(h, uz[0].Item1), Pt(h, uz[uz.Count - 1].Item1)); if (tipoAzul != null) document.Create.NewDimension(elev, ln, ra, tipoAzul); else document.Create.NewDimension(elev, ln, ra); feitas++; } catch (Exception ex) { avisos.Add(a.AssemblyTypeName + ": espessura — " + ex.Message); } }
            else avisos.Add(a.AssemblyTypeName + ": faces horizontais da pedra não encontradas na elevação");
            /* topo: profundidade = faces verticais paralelas à elevação (frente e fundo) */
            if (topo != null) {
                var fy = Faces(banc, topo).Where(q => Math.Abs(q.Item2.OfVector(q.Item1.FaceNormal).DotProduct(dV)) > 0.999).Select(q => Tuple.Create(q.Item2.OfPoint(q.Item1.Origin).DotProduct(dV), q.Item1.Reference)).OrderBy(q => q.Item1).ToList();
                if (fy.Count >= 2) { var ra = new ReferenceArray(); ra.Append(fy[0].Item2); ra.Append(fy[fy.Count - 1].Item2); double hx = hs.Max() + Pap(topo, 4.5); double zt = bb.Max.Z;
                    var p0 = dR.Multiply(hx) + dV.Multiply(fy[0].Item1); var p1 = dR.Multiply(hx) + dV.Multiply(fy[fy.Count - 1].Item1);
                    try { var ln = Line.CreateBound(new XYZ(p0.X, p0.Y, zt), new XYZ(p1.X, p1.Y, zt)); if (tipoAzul != null) document.Create.NewDimension(topo, ln, ra, tipoAzul); else document.Create.NewDimension(topo, ln, ra); feitas++; } catch (Exception ex) { avisos.Add(a.AssemblyTypeName + ": profundidade — " + ex.Message); } }
                else avisos.Add(a.AssemblyTypeName + ": faces de frente/fundo não encontradas no topo");
            }
            if (feitas > 0) nBanc++;
        }
    }
    t.Commit();
}
log.AppendLine("esquadrias cotadas (L × H): " + nEsq + " | bancadas cotadas: " + nBanc + (grupos.Contains("bancadas") ? " (altura do piso: manual — o piso não aparece na vista da montagem)" : ""));
foreach (var av in avisos) log.AppendLine("⚠ " + av);
return log.ToString();
