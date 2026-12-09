// SKILL EXECUTIVO REVIT — Fase 6: calhas nas bordas baixas do telhado (regras e lições de 23/11/2026)
// send_code_to_revit · transactionMode "none"
// Regra: toda água que cai contra platibanda/parede precisa de calha. Para cada borda do esboço do telhado que define
//   inclinação (beiral = borda baixa), cria UMA calha do tipo do template (categoria Calhas, tipo com "CALHA" no nome) na
//   aresta DE CIMA do beiral (a de baixo duplica). Se a calha cair dentro de uma parede (platibanda), vira para dentro
//   (HorizontalFlip): fica encostada na face interna, sob a borda do telhado — confira num corte.
// Nas plantas de cobertura: identificador de calha (família com "CALHA" no nome, ex. "VIZZE_ANOTAÇÃO CALHA") com linha de
//   chamada, e faixa de 0,15 m com a região "VIZZE_CALHA METÁLICA" (tipo com "CALHA" no nome) — a calha fica sob o telhado.
// parameters[0] = nome do tipo de calha (vazio = primeiro tipo com "CALHA" no nome)
// parameters[1] = "refazer" apaga antes as calhas, identificadores e faixas de calha existentes
// parameters[2] = vistas de cobertura separadas por ";" (vazio = plantas com "COBERTURA" no nome)
// Referências de aresta coletadas DEPOIS de qualquer troca de tipo do telhado. Uma transação "Skill: calhas". Não salva.
if (parameters != null && parameters.Length > 0 && ((parameters[0] as string) ?? "").StartsWith("DOC:")) {
    var __c = ((string)parameters[0]).Substring(4).Trim(); Document __d0 = null;
    foreach (Document __d in document.Application.Documents) if (!__d.IsLinked && string.Equals(__d.PathName, __c, StringComparison.OrdinalIgnoreCase)) __d0 = __d;
    if (__d0 == null) return "ERRO: projeto não aberto: " + __c; document = __d0; parameters = parameters.Skip(1).ToArray();
}
var doc = document;
Func<int, string> P = i => parameters != null && parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
Func<double, double> F = m => m / 0.3048; Func<double, double> MM = v => v / 304.8; Func<double, string> M = v => (v * 0.3048).ToString("0.00");
Func<string, string> Sem = s => new string((s ?? "").Normalize(System.Text.NormalizationForm.FormD).Where(ch => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray()).ToUpper();
var log = new System.Text.StringBuilder();
var tipos = new FilteredElementCollector(doc).OfClass(typeof(Autodesk.Revit.DB.Architecture.GutterType)).Cast<Autodesk.Revit.DB.Architecture.GutterType>().ToList();
var tipo = P(0) != "" ? tipos.FirstOrDefault(t => t.Name == P(0)) : tipos.FirstOrDefault(t => Sem(t.Name).Contains("CALHA")) ?? tipos.FirstOrDefault();
if (tipo == null) return "ERRO: nenhum tipo de calha no projeto (carregue a calha do template).";
var telhados = new FilteredElementCollector(doc).OfClass(typeof(FootPrintRoof)).Cast<FootPrintRoof>().ToList();
if (telhados.Count == 0) return "ERRO: nenhum telhado por perímetro no projeto.";
var paredes = new FilteredElementCollector(doc).OfClass(typeof(Wall)).Cast<Wall>().Select(w => w.get_BoundingBox(null)).Where(b => b != null).ToList();
Func<XYZ, bool> DentroDeParede = p => paredes.Any(b => p.X > b.Min.X && p.X < b.Max.X && p.Y > b.Min.Y && p.Y < b.Max.Y && p.Z > b.Min.Z && p.Z < b.Max.Z);
var vistas = (P(2) != "" ? P(2).Split(';').Select(s => s.Trim()).ToList() : null);
var vCob = new FilteredElementCollector(doc).OfClass(typeof(ViewPlan)).Cast<ViewPlan>().Where(v => !v.IsTemplate && (vistas != null ? vistas.Contains(v.Name) : Sem(v.Name).Contains("COBERTURA"))).ToList();
var tag = new FilteredElementCollector(doc).OfClass(typeof(FamilySymbol)).Cast<FamilySymbol>().FirstOrDefault(s => Sem(s.FamilyName).Contains("CALHA") && s.Category != null && s.Category.CategoryType == CategoryType.Annotation);
var regiao = new FilteredElementCollector(doc).OfClass(typeof(FilledRegionType)).Cast<FilledRegionType>().FirstOrDefault(t => Sem(t.Name).Contains("CALHA"));
EventHandler<Autodesk.Revit.DB.Events.FailuresProcessingEventArgs> __avisos = (__s, __e) => { __e.GetFailuresAccessor().DeleteAllWarnings(); };
doc.Application.FailuresProcessing += __avisos;
try {
using (var tr = new Transaction(doc, "Skill: calhas")) {
    tr.Start();
    var existentes = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Gutter).WhereElementIsNotElementType().ToElementIds().ToList();
    if (existentes.Count > 0 && P(1).ToLower() != "refazer") { tr.RollBack(); return "Já existem " + existentes.Count + " calha(s). Use \"refazer\" para refazer."; }
    if (existentes.Count > 0) {
        var apagar = new List<ElementId>(existentes);
        foreach (var v in vCob) apagar.AddRange(new FilteredElementCollector(doc, v.Id).OfClass(typeof(FilledRegion)).Cast<FilledRegion>().Where(r => regiao != null && r.GetTypeId() == regiao.Id && r.OwnerViewId == v.Id).Select(r => r.Id));
        doc.Delete(apagar); log.AppendLine(existentes.Count + " calha(s) antiga(s) apagada(s) com identificadores e faixas");
        doc.Regenerate();
    }
    var criadas = new List<Tuple<Element, Line, XYZ>>();   // calha, borda (planta), direção para dentro do telhado
    foreach (var tel in telhados) {
        var tb = tel.get_BoundingBox(null); var centro = new XYZ((tb.Min.X + tb.Max.X) / 2, (tb.Min.Y + tb.Max.Y) / 2, 0);
        var bordas = new List<Line>();
        foreach (ModelCurveArray arr in tel.GetProfiles()) foreach (ModelCurve mc in arr) { bool incl = false; try { incl = tel.get_DefinesSlope(mc); } catch { } if (incl && mc.GeometryCurve is Line ln) bordas.Add(ln); }
        if (bordas.Count == 0) { log.AppendLine("⚠ telhado " + tel.Id + ": nenhuma borda com inclinação — sem calha"); continue; }
        var arestas = new List<Edge>();
        foreach (var g in tel.get_Geometry(new Options { ComputeReferences = true })) { var so = g as Solid; if (so == null) continue; foreach (Edge e in so.Edges) arestas.Add(e); }
        foreach (var b in bordas) {
            var d = (b.GetEndPoint(1) - b.GetEndPoint(0)); d = new XYZ(d.X, d.Y, 0).Normalize(); var nrm = new XYZ(-d.Y, d.X, 0);
            var p0 = new XYZ(b.GetEndPoint(0).X, b.GetEndPoint(0).Y, 0);
            Edge melhor = null; double zMax = double.MinValue, comp = 0;
            foreach (var e in arestas) {
                var c = e.AsCurve() as Line; if (c == null || e.Reference == null) continue;
                var a = c.GetEndPoint(0); var z = c.GetEndPoint(1);
                if (Math.Abs(a.Z - z.Z) > 1e-4) continue;                                                    // horizontal
                var dc = new XYZ(z.X - a.X, z.Y - a.Y, 0); if (dc.GetLength() < F(0.3)) continue;
                if (Math.Abs(dc.Normalize().DotProduct(d)) < 0.999) continue;                                // paralela
                if (Math.Abs((new XYZ(a.X, a.Y, 0) - p0).DotProduct(nrm)) > F(0.02)) continue;               // sobre a borda
                if (a.Z > zMax + 1e-4 || (Math.Abs(a.Z - zMax) < 1e-4 && dc.GetLength() > comp)) { melhor = e; zMax = a.Z; comp = dc.GetLength(); }
            }
            if (melhor == null) { log.AppendLine("⚠ borda " + M(p0.X) + "," + M(p0.Y) + ": aresta do beiral não encontrada"); continue; }
            var ra = new ReferenceArray(); ra.Append(melhor.Reference);
            HostedSweep gu;
            try { gu = doc.Create.NewGutter(tipo, ra); } catch (Exception ex) { log.AppendLine("⚠ calha não criada: " + ex.Message); continue; }
            doc.Regenerate();
            var meio = (b.GetEndPoint(0) + b.GetEndPoint(1)) / 2; var dentro = ((centro - new XYZ(meio.X, meio.Y, 0)).DotProduct(nrm) >= 0 ? nrm : -nrm);
            var fora = new XYZ(meio.X, meio.Y, zMax - F(0.05)) - dentro * F(0.08);
            bool virou = false;
            if (DentroDeParede(fora)) { gu.HorizontalFlip(); virou = true; }
            criadas.Add(Tuple.Create((Element)gu, Line.CreateBound(new XYZ(b.GetEndPoint(0).X, b.GetEndPoint(0).Y, 0), new XYZ(b.GetEndPoint(1).X, b.GetEndPoint(1).Y, 0)), dentro));
            log.AppendLine("calha " + gu.Id + " (" + tipo.Name + ") na borda " + M(b.Length) + " m" + (virou ? " — virada para dentro da platibanda" : ""));
        }
    }
    doc.Regenerate();
    foreach (var v in vCob) {
        double s = v.Scale, z = v.GenLevel != null ? v.GenLevel.Elevation : 0; int nt = 0, nr = 0;
        foreach (var c in criadas) {
            var a = c.Item2.GetEndPoint(0); var b = c.Item2.GetEndPoint(1); var dentro = c.Item3;
            if (regiao != null) {
                var pts = new[] { a, b, b + dentro * F(0.15), a + dentro * F(0.15) }.Select(p => new XYZ(p.X, p.Y, z)).ToList();
                var cl = new CurveLoop(); for (int i = 0; i < 4; i++) cl.Append(Line.CreateBound(pts[i], pts[(i + 1) % 4]));
                try { FilledRegion.Create(doc, regiao.Id, v.Id, new List<CurveLoop> { cl }); nr++; } catch { }
            }
            if (tag != null) {
                if (!tag.IsActive) tag.Activate();
                var meio = (a + b) / 2; var cab = new XYZ(meio.X, meio.Y, z) + dentro * (MM(9) * s);
                try { var it = IndependentTag.Create(doc, tag.Id, v.Id, new Reference(c.Item1), true, TagOrientation.Horizontal, cab);
                      it.LeaderEndCondition = LeaderEndCondition.Free; it.SetLeaderEnd(new Reference(c.Item1), new XYZ(meio.X, meio.Y, z) + dentro * F(0.07)); it.TagHeadPosition = cab; nt++; } catch { }
            }
        }
        log.AppendLine(v.Name + ": " + nt + " identificador(es), " + nr + " faixa(s) de calha");
    }
    if (tag == null) log.AppendLine("⚠ família de identificador de calha não encontrada");
    if (regiao == null) log.AppendLine("⚠ região \"…CALHA…\" não encontrada");
    if (vCob.Count == 0) log.AppendLine("⚠ nenhuma planta de cobertura");
    log.AppendLine("Condutores (descidas): defina com o arquiteto onde ficam.");
    tr.Commit();
}
} finally { doc.Application.FailuresProcessing -= __avisos; }
return log.ToString();
