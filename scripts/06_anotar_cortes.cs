// SKILL EXECUTIVO REVIT — Fase 6: anotação dos CORTES (regras do arquiteto, 30/11/2026)
// send_code_to_revit · transactionMode "none" · precisa do suplemento VZ Executivo (chama 06_cotar_pranchas e 06_textos)
// Cortes = vistas de corte com nome "CORTE …" ou só a letra ("A".."D").
// parameters[0] = vistas separadas por ";" (vazio = todos os cortes)
// parameters[1] = modo: cotas | ambientes | elementos | tudo (padrão tudo)
//   cotas     — INTERNAS (06_cotar_pranchas, modo corte): por ambiente cortado, piso acabado → forro → laje (com a espessura)
//               → até a cobertura; linha total à esquerda com o piso de cada pavimento.
//               EXTERNAS (esta rotina): de cada lado, 4 mm depois do muro ou da divisa (antes do símbolo do nível), piso acabado do térreo → topo do muro
//               → PONTO MAIS ALTO DA COBERTURA (resposta nº 3 do arquiteto, 09/12/2026: do chão até o ponto mais alto do
//               telhado; antes ia até a alvenaria mais alta). Referência no topo: face horizontal ou aresta horizontal mais alta
//               do telhado cortado/visto; se o telhado não der referência acima da alvenaria, fica a alvenaria mais alta, com aviso.
//               Muro = parede cortada que não delimita ambiente interno e tem até 3 m acima do térreo.
//               INTERNAS: integrais, contínuas (06_cotar_pranchas, modo corte), como já era.
//               Níveis: símbolo e nome de todos do mesmo lado (o da maioria); pontas estendidas para o texto não cruzar as cotas.
//   ambientes — em cada ambiente cortado, no meio do trecho cortado (resposta nº 9 + C11 do arquiteto, 09/12/2026): bloco
//               NOME + ÁREA + PERÍMETRO (tipo "VIZZE_NOME + ÁREA + PERÍMETRO" do identificador de ambiente; senão o de corte),
//               alinhado ao centro, com a base 13 mm (papel) acima do piso; o nível ("VIZZE_NÍVEL CORTE") com a origem no
//               piso acabado, no mesmo eixo. (Antes: base a 6 mm.)
//   elementos — identificador de material ("VIZZE_IDENTIFICADOR DE MATERIAL CORTE", Descrição do material) em telha, laje,
//               forro, pingadeira, calha, rufo, caixa d'água, boiler; "REVEST." e "PISO" (texto) em cada ambiente.
// parameters[2] = "refazer" apaga antes o que a rotina faz em cada modo (cotas do tipo da escala, identificadores de
//                 ambiente, níveis "VIZZE_NÍVEL CORTE", chamadas vermelhas)
// Uma transação por etapa ("Skill: …"; no menu tudo vira uma ação só, Ctrl+Z). Não salva.
Func<int, string> P = i => parameters != null && parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
var doc = document;
Func<double, double> F = m => m / 0.3048;
Func<string, string> Sem = s => new string((s ?? "").Normalize(System.Text.NormalizationForm.FormD).Where(ch => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray()).ToUpper().Trim();
var modo = P(1) == "" ? "tudo" : P(1).ToLower();
bool refazer = P(2).ToLower() == "refazer";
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

// cortes
var lista = P(0) != "" ? P(0).Split(';').Select(s => s.Trim()).Where(s => s != "").ToList() : null;
Func<List<ViewSection>> AcharCortes = () => new FilteredElementCollector(doc).OfClass(typeof(ViewSection)).Cast<ViewSection>()
    .Where(v => !v.IsTemplate && v.ViewType == ViewType.Section && (lista != null ? lista.Contains(v.Name) : (Sem(v.Name).StartsWith("CORTE") || System.Text.RegularExpressions.Regex.IsMatch(v.Name.Trim(), "^[A-Z]$"))))
    .OrderBy(v => v.Name).ToList();
var cortes = AcharCortes();
// vista que não existe é criada em vez de dar erro (pedido do Vizze, 09/12/2026): roda 05_propor_cortes.cs (propõe os cortes A–D pelos ambientes) pelo suplemento
Func<string> CriarVistas = () => {
    var __asm = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "VZExecutivo");
    var __arq = __asm?.GetType("VZExecutivo.Catalogo")?.GetMethod("ArquivoScript")?.Invoke(null, new object[] { "05_propor_cortes.cs" }) as string;
    if (__arq == null) { try { var __cfg = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SkillExecutivoRevit", "config.json"); var __m = System.Text.RegularExpressions.Regex.Match(System.IO.File.ReadAllText(__cfg), "\"pastaBase\"\\s*:\\s*\"([^\"]*)\""); if (__m.Success) { var __c = System.IO.Path.Combine(__m.Groups[1].Value.Replace("\\\\", "\\"), "skill", "scripts", "05_propor_cortes.cs"); if (System.IO.File.Exists(__c)) __arq = __c; } } catch { } }
    if (__asm == null || __arq == null) return "ERRO: rotina 05_propor_cortes.cs não encontrada — clique em Recarregar menu";
    var __mi = (System.Reflection.MethodInfo)__asm.GetType("VZExecutivo.Executor").GetMethod("Compilar").Invoke(null, new object[] { __arq });
    return (__mi.Invoke(null, new object[] { doc, new object[] { "", "VIZZE_CORTE EXECUTIVO", "", "50", "" } }) ?? "").ToString().Trim();
};
if (cortes.Count == 0 && lista == null) {
    var rCriar = CriarVistas();
    if (rCriar.StartsWith("ERRO")) return "ERRO: nenhum corte no projeto e não consegui criar: " + rCriar.Substring(5).Trim();
    log.AppendLine("Não havia cortes: propostos pela 05_propor_cortes.cs (confira as linhas em planta)");
    foreach (var l in rCriar.Split('\n').Select(l => l.Trim()).Where(l => l != "")) log.AppendLine("  " + l);
    cortes = AcharCortes();
}
if (cortes.Count == 0) return "ERRO: nenhum corte encontrado (nome \"CORTE …\" ou só a letra)" + (lista != null ? ": " + string.Join(", ", lista) : "");
var nomes = string.Join(";", cortes.Select(v => v.Name));

// outras rotinas, pelo suplemento (pasta-base no PC de desenvolvimento; rotinas do GitHub nos PCs dos usuários)
var asm = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "VZExecutivo");
string pastaCfg = null;
try {
    var cfg = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SkillExecutivoRevit", "config.json");
    if (System.IO.File.Exists(cfg)) { var m = System.Text.RegularExpressions.Regex.Match(System.IO.File.ReadAllText(cfg), "\"pastaBase\"\\s*:\\s*\"([^\"]*)\""); if (m.Success) pastaCfg = System.IO.Path.Combine(m.Groups[1].Value.Replace("\\\\", "\\"), "skill", "scripts"); }
} catch { }
Func<string, string[], string> Rodar = (script, pars) => {
    if (asm == null) { log.AppendLine("⚠ suplemento VZ Executivo não carregado: " + script + " não rodou"); return ""; }
    var achado = asm.GetType("VZExecutivo.Catalogo")?.GetMethod("ArquivoScript")?.Invoke(null, new object[] { script }) as string;
    if (achado == null && pastaCfg != null && System.IO.File.Exists(System.IO.Path.Combine(pastaCfg, script))) achado = System.IO.Path.Combine(pastaCfg, script);
    if (achado == null) { log.AppendLine("⚠ rotina não encontrada: " + script); return ""; }
    var mi = (System.Reflection.MethodInfo)asm.GetType("VZExecutivo.Executor").GetMethod("Compilar").Invoke(null, new object[] { achado });
    var txt = (mi.Invoke(null, new object[] { doc, pars.Cast<object>().ToArray() })?.ToString() ?? "").Trim();
    foreach (var l in txt.Split('\n').Select(l => l.TrimEnd()).Where(l => l.Trim() != "")) log.AppendLine("  " + l);
    return txt;
};

// lote (linha de propriedade sem "RECUO") e nível do térreo
var lote = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_SiteProperty).WhereElementIsNotElementType()
    .Where(e => !Sem(e.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString()).Contains("RECUO")).Select(e => e.get_BoundingBox(null)).Where(b => b != null).ToList();
var ambientes = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Rooms).WhereElementIsNotElementType().Cast<Autodesk.Revit.DB.Architecture.Room>()
    .Where(r => r.Area > 0 && !Sem(r.get_Parameter(BuiltInParameter.ROOM_NAME)?.AsString()).Contains("CALCADA")).ToList();   // calçada não é ambiente da casa
// paredes que delimitam ambientes internos (as de fora — jardim, quintal, calçada… — não contam): servem para separar muro de prédio
var externos = new[] { "JARDIM", "CALCADA", "QUINTAL", "AREA EXTERNA", "PISCINA", "DECK", "ESTACIONAMENTO", "GARAGEM DESCOBERTA", "SOLARIUM", "PRAINHA" };
var limites = new HashSet<ElementId>();
foreach (var r in ambientes.Where(r => !externos.Any(x => Sem(r.get_Parameter(BuiltInParameter.ROOM_NAME)?.AsString()).Contains(x))))
    foreach (var lp in r.GetBoundarySegments(new SpatialElementBoundaryOptions())) foreach (var sg in lp) limites.Add(sg.ElementId);
EventHandler<Autodesk.Revit.DB.Events.FailuresProcessingEventArgs> __avisos = (__s, __e) => { __e.GetFailuresAccessor().DeleteAllWarnings(); };

// ---------- COTAS ----------
if (modo == "cotas" || modo == "tudo") {
    log.AppendLine("COTAS INTERNAS (piso → forro → laje → cobertura):");
    Rodar("06_cotar_pranchas.cs", new[] { nomes, "corte", refazer ? "refazer" : "" });
    log.AppendLine("COTAS EXTERNAS (piso → muro → ponto mais alto da cobertura):");
    doc.Application.FailuresProcessing += __avisos;
    try {
    using (var t = new Transaction(doc, "Skill: cotas externas dos cortes")) {
        t.Start();
        foreach (var v in cortes) {
            int esc = v.Scale; Func<double, double> Pap = mm => mm / 304.8 * esc;
            var dirH = v.RightDirection; var dirV = v.ViewDirection; double prof = v.CropBox.Transform.Origin.DotProduct(dirV);
            Func<double, double, XYZ> Pt = (h, z) => { var q = dirH.Multiply(h) + dirV.Multiply(prof); return new XYZ(q.X, q.Y, z); };
            var tipo = new FilteredElementCollector(doc).OfClass(typeof(DimensionType)).Cast<DimensionType>()
                .Where(d => d.StyleType == DimensionStyleType.Linear && (Sem(d.Name).Contains("EXECUTIVO") && !Sem(d.Name).Contains("AZUL") || NomesVZ("cota_escala_prefixo", new[] { "VIZZE_COTA 1-", "VZ-Cota 1-" }).Any(px => d.Name.StartsWith(px, StringComparison.OrdinalIgnoreCase))))
                .OrderBy(d => Sem(d.Name).Contains("EXECUTIVO") ? 0 : 1).ThenBy(d => { var m = System.Text.RegularExpressions.Regex.Match(d.Name, @"1-(\d+)"); return m.Success ? Math.Abs(int.Parse(m.Groups[1].Value) - esc) : 999; }).FirstOrDefault();   /* executiva vermelha (resposta nº 25, 09/12/2026) */
            var go = new Options { ComputeReferences = true, View = v };
            // paredes cortadas: (posição h no corte, topo, referência da face de cima, é muro)
            var cortadas = new List<Tuple<double, double, Reference, bool>>();
            foreach (var w in new FilteredElementCollector(doc, v.Id).OfClass(typeof(Wall)).Cast<Wall>()) {
                var lc = (w.Location as LocationCurve)?.Curve; if (lc == null) continue;
                double d0 = lc.GetEndPoint(0).DotProduct(dirV) - prof, d1 = lc.GetEndPoint(1).DotProduct(dirV) - prof;
                if (Math.Sign(d0) == Math.Sign(d1) && Math.Abs(d0) > F(0.01) && Math.Abs(d1) > F(0.01)) continue;   // não cortada
                double tt = Math.Abs(d0 - d1) < 1e-9 ? 0.5 : d0 / (d0 - d1); var pc = lc.Evaluate(Math.Max(0, Math.Min(1, tt)), true); double h = pc.DotProduct(dirH);
                PlanarFace topo = null;
                GeometryElement ge; try { ge = w.get_Geometry(go); } catch { continue; }
                foreach (var g in ge) { var so = g as Solid; if (so == null) continue; foreach (Face fc in so.Faces) { var pf = fc as PlanarFace; if (pf != null && pf.Reference != null && pf.FaceNormal.Z > 0.999 && (topo == null || pf.Origin.Z > topo.Origin.Z)) topo = pf; } }
                if (topo == null) continue;
                // muro: não delimita ambiente interno e tem até 3 m (a platibanda também não delimita, mas é alta)
                var zT0 = new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>().Where(l => Sem(l.Name).Contains("TERREO") && Sem(l.Name).Contains("N.A")).Select(l => l.Elevation).FirstOrDefault();
                bool muro = !limites.Contains(w.Id) && topo.Origin.Z - zT0 <= F(3.0);
                cortadas.Add(Tuple.Create(h, topo.Origin.Z, topo.Reference, muro));
            }
            if (cortadas.Count == 0) { log.AppendLine("  " + v.Name + ": nenhuma parede cortada"); continue; }
            var predio = cortadas.Where(c => !c.Item4).ToList();
            var maisAlta = (predio.Count > 0 ? predio : cortadas).OrderByDescending(c => c.Item2).First();
            // piso acabado do térreo: face de cima do piso mais alto perto do nível do térreo, dentro do prédio
            Reference pisoRef = null; double pisoZ = 0;
            var terreo = new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>().Where(l => Sem(l.Name).Contains("TERREO") && Sem(l.Name).Contains("N.A")).FirstOrDefault();
            double zT = terreo != null ? terreo.Elevation : 0;
            double hP0 = predio.Count > 0 ? predio.Min(c => c.Item1) : cortadas.Min(c => c.Item1), hP1 = predio.Count > 0 ? predio.Max(c => c.Item1) : cortadas.Max(c => c.Item1);
            foreach (var fl in new FilteredElementCollector(doc, v.Id).OfCategory(BuiltInCategory.OST_Floors).WhereElementIsNotElementType()) {
                GeometryElement ge; try { ge = fl.get_Geometry(go); } catch { continue; }
                foreach (var g in ge) { var so = g as Solid; if (so == null) continue;
                    foreach (Face fc in so.Faces) { var pf = fc as PlanarFace; if (pf == null || pf.Reference == null || pf.FaceNormal.Z < 0.999) continue;
                        if (Math.Abs(pf.Origin.Z - zT) > F(0.30)) continue;
                        var pr = pf.Project(Pt((hP0 + hP1) / 2, pf.Origin.Z)); if (pr == null || pr.Distance > F(0.01)) continue;
                        if (pisoRef == null || pf.Origin.Z > pisoZ) { pisoRef = pf.Reference; pisoZ = pf.Origin.Z; } } }
            }
            if (pisoRef == null) { log.AppendLine("  " + v.Name + ": piso acabado do térreo não encontrado no corte"); continue; }
            /* ponto mais alto da cobertura (resposta nº 3, 09/12/2026): face ou aresta horizontal mais alta dos telhados da vista */
            Reference topoRef = maisAlta.Item3; double topoZ = maisAlta.Item2; string topoDe = "alvenaria mais alta"; double zTelhadoMax = double.MinValue;
            var candTopo = new List<Tuple<double, Reference, int>>();
            foreach (var rf in new FilteredElementCollector(doc, v.Id).OfCategory(BuiltInCategory.OST_Roofs).WhereElementIsNotElementType()) {
                GeometryElement ge; try { ge = rf.get_Geometry(go); } catch { continue; }
                foreach (var g in ge) { var so = g as Solid; if (so == null || so.Faces.Size == 0) continue;
                    foreach (Face fc in so.Faces) { var pf = fc as PlanarFace; if (pf != null && pf.Reference != null && pf.FaceNormal.Z > 0.999) candTopo.Add(Tuple.Create(pf.Origin.Z, pf.Reference, 0)); }
                    foreach (Edge ed in so.Edges) { var cv = ed.AsCurve(); if (cv == null) continue; var a0 = cv.GetEndPoint(0); var a1 = cv.GetEndPoint(1);
                        zTelhadoMax = Math.Max(zTelhadoMax, Math.Max(a0.Z, a1.Z));
                        if (ed.Reference == null || Math.Abs(a0.Z - a1.Z) > F(0.001)) continue;
                        var dd = (a1 - a0).Normalize(); candTopo.Add(Tuple.Create(a0.Z, ed.Reference, Math.Abs(dd.DotProduct(dirV)) < 0.99 ? 1 : 2)); } }
            }
            var melhorTopo = candTopo.Where(c => c.Item1 > topoZ + F(0.01)).OrderByDescending(c => Math.Round(c.Item1 * 304.8)).ThenBy(c => c.Item3).FirstOrDefault();
            if (melhorTopo != null) { topoRef = melhorTopo.Item2; topoZ = melhorTopo.Item1; topoDe = "ponto mais alto da cobertura"; }
            if (zTelhadoMax > topoZ + F(0.05)) log.AppendLine("  ⚠ " + v.Name + ": o telhado vai até " + (zTelhadoMax * 0.3048).ToString("0.00") + " m, mas não deu referência horizontal lá; a cota externa vai até " + topoDe + " (" + (topoZ * 0.3048).ToString("0.00") + " m)");
            int n = 0; var hExts = new double[] { double.NaN, double.NaN };
            foreach (var lado in new[] { -1, 1 }) {
                var muros = cortadas.Where(c => c.Item4 && (lado < 0 ? c.Item1 < hP0 + F(0.01) : c.Item1 > hP1 - F(0.01))).OrderBy(c => lado * c.Item1).ToList();
                var muro = muros.LastOrDefault();   // o mais de fora
                var refs = new ReferenceArray(); refs.Append(pisoRef);
                double zTopo = pisoZ;
                if (muro != null && muro.Item2 > pisoZ + F(0.05) && muro.Item2 < topoZ - F(0.05)) { refs.Append(muro.Item3); zTopo = muro.Item2; }
                var refsAlv = new ReferenceArray(); foreach (Reference rr in refs) refsAlv.Append(rr); refsAlv.Append(maisAlta.Item3);
                refs.Append(topoRef); zTopo = topoZ;
                // colada no desenho (regra 30/11/2026): 4 mm (papel) depois do muro cortado ou da divisa do lote — o que estiver mais
                // para fora, limitado ao recorte da vista — e sempre antes do símbolo do nível (ponta da linha de nível)
                var hLote = lote.SelectMany(b => new[] { b.Min.DotProduct(dirH), b.Max.DotProduct(dirH), new XYZ(b.Min.X, b.Max.Y, 0).DotProduct(dirH), new XYZ(b.Max.X, b.Min.Y, 0).DotProduct(dirH) }).ToList();
                double hParede = lado < 0 ? cortadas.Min(c => c.Item1) - F(0.15) : cortadas.Max(c => c.Item1) + F(0.15);   // face de fora da parede cortada mais externa
                double hBorda = lado < 0 ? Math.Min(hParede, hLote.Count > 0 ? hLote.Min() : hParede) : Math.Max(hParede, hLote.Count > 0 ? hLote.Max() : hParede);
                if (v.CropBoxActive) { var cb0 = v.CropBox; var c0 = cb0.Transform.OfPoint(cb0.Min).DotProduct(dirH); var c1 = cb0.Transform.OfPoint(cb0.Max).DotProduct(dirH);
                    hBorda = lado < 0 ? Math.Max(hBorda, Math.Min(c0, c1)) : Math.Min(hBorda, Math.Max(c0, c1)); }
                double hExt = hBorda + lado * Pap(4);
                var nvT = new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>().Where(l => Sem(l.Name).Contains("TERREO")).FirstOrDefault();
                var crvN = nvT?.GetCurvesInView(DatumExtentType.ViewSpecific, v).FirstOrDefault();
                if (crvN != null) { double e0 = crvN.GetEndPoint(0).DotProduct(dirH), e1 = crvN.GetEndPoint(1).DotProduct(dirH); double ponta = lado < 0 ? Math.Min(e0, e1) : Math.Max(e0, e1);
                    if (lado * (hExt - ponta) > -Pap(3)) hExt = ponta - lado * Pap(3); }   // não passa do símbolo do nível
                hExts[lado < 0 ? 0 : 1] = hExt;
                try {
                    Dimension dm;
                    try { dm = doc.Create.NewDimension(v, Line.CreateBound(Pt(hExt, pisoZ), Pt(hExt, zTopo)), refs); }
                    catch when (topoRef != maisAlta.Item3) { dm = doc.Create.NewDimension(v, Line.CreateBound(Pt(hExt, pisoZ), Pt(hExt, maisAlta.Item2)), refsAlv); log.AppendLine("  ⚠ " + v.Name + ": a referência do telhado não aceitou cota; ficou até a alvenaria mais alta"); }
                    if (tipo != null) dm.ChangeTypeId(tipo.Id);
                    n++;
                } catch (Exception ex) { log.AppendLine("  ⚠ " + v.Name + " lado " + (lado < 0 ? "esquerdo" : "direito") + ": " + ex.Message); }
            }
            // ordem do lado de fora (regra 30/11/2026): desenho → cadeia externa (4 mm) → linha total (12 mm) → símbolo e texto do nível.
            // A linha total (06_cotar_pranchas) vai para 8 mm depois da cadeia externa; as pontas das linhas de nível DESTA vista
            // vão para fora o bastante para o texto do nível (que sai do símbolo em direção ao desenho) não cruzar as cotas.
            doc.Regenerate();
            var nivs = new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>().ToList();
            double larguraTexto = Pap(8 + 2.4 * Math.Max(8, nivs.Max(l => l.Name.Length)));   // ~2,4 mm por letra no texto do nível
            foreach (var lado in new[] { -1, 1 }) {
                double hE = hExts[lado < 0 ? 0 : 1]; if (double.IsNaN(hE)) continue;
                double hMaisFora = hE;
                // linha total: cota vertical do lado de fora que não é a cadeia externa
                foreach (var dm in new FilteredElementCollector(doc, v.Id).OfClass(typeof(Dimension)).Cast<Dimension>().Where(d => !(d is SpotDimension))) {
                    var ln = dm.Curve as Line; if (ln == null || Math.Abs(ln.Direction.Z) < 0.99) continue;
                    double hd = ln.Origin.DotProduct(dirH);
                    bool foraDoDesenho = lado < 0 ? hd < hE - F(0.01) : hd > hE + F(0.01);
                    if (!foraDoDesenho) continue;
                    double alvo = hE + lado * Pap(8);
                    ElementTransformUtils.MoveElement(doc, dm.Id, dirH.Multiply(alvo - hd)); hMaisFora = alvo;
                }
                // pontas das linhas de nível: depois da última cota + 3 mm + o texto do nível
                double ponta = hMaisFora + lado * (Pap(3) + larguraTexto);
                foreach (var nv in nivs) {
                    if (!nv.CanBeVisibleInView(v)) continue;   // nível que não aparece neste corte
                    Line crv = null; try { crv = nv.GetCurvesInView(DatumExtentType.ViewSpecific, v).FirstOrDefault() as Line; } catch { } if (crv == null) continue;
                    var p0 = crv.GetEndPoint(0); var p1 = crv.GetEndPoint(1);
                    bool p0Lado = lado < 0 ? p0.DotProduct(dirH) < p1.DotProduct(dirH) : p0.DotProduct(dirH) > p1.DotProduct(dirH);
                    var pe = p0Lado ? p0 : p1; double he0 = pe.DotProduct(dirH);
                    if (lado * (he0 - ponta) >= 0) continue;   // já está para fora
                    var pn = pe + dirH.Multiply(ponta - he0);
                    try {
                        nv.SetDatumExtentType(p0Lado ? DatumEnds.End0 : DatumEnds.End1, v, DatumExtentType.ViewSpecific);
                        nv.SetCurveInView(DatumExtentType.ViewSpecific, v, p0Lado ? Line.CreateBound(pn, p1) : Line.CreateBound(p0, pn));
                    } catch (Exception ex) { log.AppendLine("  ⚠ " + v.Name + " nível " + nv.Name + ": " + ex.Message); }
                }
            }
            // símbolo e nome de TODOS os níveis do mesmo lado (regra 30/11/2026: nível desenhado ao contrário, como a CALÇADA,
            // ficava com o símbolo do lado oposto): vale o lado da maioria (empate: esquerdo); o outro lado fica sem símbolo
            var pontas = new List<Tuple<Level, DatumEnds, DatumEnds, bool, bool>>();   // nível, ponta esquerda, ponta direita, símbolo esq., símbolo dir.
            foreach (var nv in nivs.Where(l => l.CanBeVisibleInView(v))) {
                Curve cv = null; try { cv = nv.GetCurvesInView(DatumExtentType.ViewSpecific, v).FirstOrDefault(); } catch { } if (cv == null) continue;
                bool e0Esq = cv.GetEndPoint(0).DotProduct(dirH) < cv.GetEndPoint(1).DotProduct(dirH);
                var esq = e0Esq ? DatumEnds.End0 : DatumEnds.End1; var dir = e0Esq ? DatumEnds.End1 : DatumEnds.End0;
                pontas.Add(Tuple.Create(nv, esq, dir, nv.IsBubbleVisibleInView(esq, v), nv.IsBubbleVisibleInView(dir, v)));
            }
            bool ladoEsq = pontas.Count(p => p.Item4 && !p.Item5) >= pontas.Count(p => p.Item5 && !p.Item4);
            int nInv = 0;
            foreach (var p in pontas.Where(p => p.Item4 || p.Item5 || Sem(p.Item1.Name).Contains("CALCADA"))) {   // nível sem símbolo (ex.: os N.O, osso) continua sem
                var mostrar = ladoEsq ? p.Item2 : p.Item3; var esconder = ladoEsq ? p.Item3 : p.Item2;
                try { if (!p.Item1.IsBubbleVisibleInView(mostrar, v)) { p.Item1.ShowBubbleInView(mostrar, v); nInv++; } if (p.Item1.IsBubbleVisibleInView(esconder, v)) p.Item1.HideBubbleInView(esconder, v); } catch { }
            }
            if (nInv > 0) log.AppendLine("  " + v.Name + ": " + nInv + " nível(is) com o símbolo trocado para o lado " + (ladoEsq ? "esquerdo" : "direito") + " (como os demais)");
            // níveis coincidentes (a menos de 4 mm no papel, ex.: CALÇADA = TÉRREO quando a cota da calçada ainda não foi definida):
            // só um mostra símbolo e nome (prioridade: N.A, outro de pavimento, demais), senão os textos se sobrepõem
            var visiveis = pontas.Where(p => p.Item1.IsBubbleVisibleInView(ladoEsq ? p.Item2 : p.Item3, v)).OrderBy(p => Sem(p.Item1.Name).Contains("N.A") ? 0 : Sem(p.Item1.Name).StartsWith("PAV") ? 1 : 2).ThenBy(p => p.Item1.Elevation).ToList();   // prioridade: N.A, outros de pavimento, demais
            var mantidos = new List<double>();
            foreach (var p in visiveis) {
                if (mantidos.Any(z => Math.Abs(z - p.Item1.Elevation) < Pap(4))) { try { p.Item1.HideBubbleInView(ladoEsq ? p.Item2 : p.Item3, v); log.AppendLine("  " + v.Name + ": símbolo do nível " + p.Item1.Name + " escondido (coincide com outro nível)"); } catch { } }
                else mantidos.Add(p.Item1.Elevation);
            }
            log.AppendLine("  " + v.Name + ": " + n + " cadeia(s) externa(s) — piso " + (pisoZ * 0.3048).ToString("0.00") + " → " + (cortadas.Any(c => c.Item4) ? "muro → " : "(sem muro cortado) → ") + topoDe + " " + (topoZ * 0.3048).ToString("0.00") + " m");
        }
        t.Commit();
    }
    } finally { doc.Application.FailuresProcessing -= __avisos; }
}

// ---------- AMBIENTES E NÍVEIS ----------
if (modo == "ambientes" || modo == "tudo") {
    log.AppendLine("AMBIENTES E NÍVEIS:");
    var tagsAmb = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_RoomTags).OfClass(typeof(FamilySymbol)).Cast<FamilySymbol>().ToList();
    var tagCorte = tagsAmb.FirstOrDefault(s => Sem(s.Name).Contains("NOME") && Sem(s.Name).Contains("AREA") && Sem(s.Name).Contains("PERIMETRO"))
        ?? tagsAmb.FirstOrDefault(s => Sem(s.FamilyName).Contains("CORTE"));
    var nivelCorte = new FilteredElementCollector(doc).OfClass(typeof(SpotDimensionType)).Cast<SpotDimensionType>().FirstOrDefault(s => Sem(s.Name).Contains("NIVEL CORTE"));
    if (tagCorte == null) log.AppendLine("  ⚠ identificador \"VIZZE_IDENTIFICADOR DE AMBIENTE CORTE\" não carregado — usa o padrão do projeto");
    if (nivelCorte == null) log.AppendLine("  ⚠ tipo de cota de elevação \"VIZZE_NÍVEL CORTE\" não encontrado — usa o padrão do projeto");
    doc.Application.FailuresProcessing += __avisos;
    try {
    using (var t = new Transaction(doc, "Skill: ambientes e níveis dos cortes")) {
        t.Start();
        foreach (var v in cortes) {
            int esc = v.Scale; Func<double, double> Pap = mm => mm / 304.8 * esc;
            var dirH = v.RightDirection; var dirV = v.ViewDirection; double prof = v.CropBox.Transform.Origin.DotProduct(dirV);
            Func<double, double, XYZ> Pt = (h, z) => { var q = dirH.Multiply(h) + dirV.Multiply(prof); return new XYZ(q.X, q.Y, z); };
            var tagsV = new FilteredElementCollector(doc, v.Id).OfCategory(BuiltInCategory.OST_RoomTags).WhereElementIsNotElementType().ToList();
            var niveisV = new FilteredElementCollector(doc, v.Id).OfClass(typeof(SpotDimension)).Cast<SpotDimension>().Where(s => nivelCorte != null && s.GetTypeId() == nivelCorte.Id).ToList();
            if (tagsV.Count + niveisV.Count > 0 && !refazer) { log.AppendLine("  " + v.Name + ": já tem " + tagsV.Count + " identificador(es) e " + niveisV.Count + " nível(is) — use \"refazer\""); continue; }
            if (refazer && tagsV.Count + niveisV.Count > 0) doc.Delete(tagsV.Select(e => e.Id).Concat(niveisV.Select(e => e.Id)).ToList());
            var go = new Options { ComputeReferences = true, View = v };
            // faces de cima dos pisos visíveis (o documento muda ao criar as anotações: coleta antes)
            var pisos = new List<PlanarFace>();
            foreach (var fl in new FilteredElementCollector(doc, v.Id).OfCategory(BuiltInCategory.OST_Floors).WhereElementIsNotElementType()) {
                GeometryElement ge; try { ge = fl.get_Geometry(go); } catch { continue; }
                foreach (var g in ge) { var so = g as Solid; if (so == null) continue; foreach (Face fc in so.Faces) { var pf = fc as PlanarFace; if (pf != null && pf.Reference != null && pf.FaceNormal.Z > 0.999) pisos.Add(pf); } }
            }
            var planos = new List<Tuple<Autodesk.Revit.DB.Architecture.Room, double, double, Reference, double>>();   // ambiente, início, fim, piso (referência e altura)
            foreach (var r in ambientes) {
                var bb = r.get_BoundingBox(null); if (bb == null) continue;
                double hA = Math.Min(bb.Min.DotProduct(dirH), bb.Max.DotProduct(dirH)), hB = Math.Max(bb.Min.DotProduct(dirH), bb.Max.DotProduct(dirH));
                double zl = bb.Min.Z + F(1.0); double hs = double.NaN, he = double.NaN;
                for (double h = hA + F(0.05); h < hB; h += F(0.05)) { if (r.IsPointInRoom(Pt(h, zl))) { if (double.IsNaN(hs)) hs = h; he = h; } else if (!double.IsNaN(hs)) break; }
                if (double.IsNaN(hs) || he - hs < F(0.60)) continue;   // não cortado (ou trecho estreito demais)
                var hm = (hs + he) / 2;
                var piso = pisos.Where(pf => pf.Origin.Z <= bb.Min.Z + F(0.30) && pf.Origin.Z >= bb.Min.Z - F(0.50)).Where(pf => { var pr = pf.Project(Pt(hm, pf.Origin.Z)); return pr != null && pr.Distance < F(0.01); }).OrderByDescending(pf => pf.Origin.Z).FirstOrDefault();
                planos.Add(Tuple.Create(r, hs, he, piso?.Reference, piso != null ? piso.Origin.Z : bb.Min.Z));   // guarda antes de mudar o documento
            }
            int nT = 0, nN = 0;
            foreach (var pl in planos) {
                var r = pl.Item1; double hm = (pl.Item2 + pl.Item3) / 2; double zPiso = pl.Item5;
                try {
                    var tg = doc.Create.NewRoomTag(new LinkElementId(r.Id), new UV(0, 0), v.Id);
                    if (tg != null) {
                        if (tagCorte != null) tg.ChangeTypeId(tagCorte.Id);
                        /* centralizado no trecho cortado; base do bloco a 13 mm (papel) acima do piso (resposta nº 9) */
                        var alvo = Pt(hm, zPiso + F(1.0)); var atual = (tg.Location as LocationPoint)?.Point ?? tg.TagHeadPosition;
                        ElementTransformUtils.MoveElement(doc, tg.Id, alvo - atual); doc.Regenerate();
                        var bt = tg.get_BoundingBox(v);
                        if (bt != null) { var cH = ((bt.Min + bt.Max) / 2).DotProduct(dirH); ElementTransformUtils.MoveElement(doc, tg.Id, dirH.Multiply(hm - cH) + XYZ.BasisZ.Multiply(zPiso + Pap(13) - bt.Min.Z)); }
                        nT++;
                    }
                } catch (Exception ex) { log.AppendLine("  ⚠ " + v.Name + " / " + r.Name + ": identificador — " + ex.Message); }
                if (pl.Item4 != null) {
                    try {
                        var o = Pt(hm - Pap(3), zPiso);   // no eixo do identificador, logo abaixo; 3 mm à esquerda porque o valor sai à direita do triângulo
                        var sp = doc.Create.NewSpotElevation(v, pl.Item4, o, o, o, o, false);
                        if (sp != null && nivelCorte != null) sp.ChangeTypeId(nivelCorte.Id);
                        nN++;
                    } catch (Exception ex) { log.AppendLine("  ⚠ " + v.Name + " / " + r.Name + ": nível — " + ex.Message); }
                } else log.AppendLine("  ⚠ " + v.Name + " / " + r.Name + ": piso não encontrado no corte (nível não colocado)");
            }
            log.AppendLine("  " + v.Name + ": " + nT + " ambiente(s) identificado(s), " + nN + " nível(is)");
        }
        t.Commit();
    }
    } finally { doc.Application.FailuresProcessing -= __avisos; }
}

// ---------- ELEMENTOS ----------
// Identificador de MATERIAL (regra do arquiteto, 30/11/2026): laje, forro, telha, calha, rufo, pingadeira, caixa d'água, boiler
// ganham "VIZZE_IDENTIFICADOR DE MATERIAL CORTE" (mostra a Descrição do material) com linha de chamada até o elemento, numa coluna
// à direita, por fora das cotas externas. Um por material (o elemento mais alto), escalonados a no mínimo 5 mm no papel.
// Material identificado = o principal do elemento (maior volume: na laje, o concreto; não o contrapiso).
// REVEST. e PISO de cada ambiente continuam como texto (06_textos, modo corte, sem as chamadas).
// EQUIPAMENTOS (caixa d'água, boiler, aquecedor, reservatório, condensadora; resposta nº 11 + C14 do arquiteto, 09/12/2026):
// identificador PRIMEIRO; se ele falhar (sem face para marcar, texto vazio ou diferente da Descrição), sai o identificador e
// entra texto vermelho com o nome do equipamento e linha de chamada até ele — "VIZZE_TEXTO ARIAL 1,5 VERMELHO" a 1:75 e
// "VIZZE_TEXTO ARIAL 1,0 VERMELHO" a 1:50.
if (modo == "elementos" || modo == "tudo") {
    log.AppendLine("IDENTIFICAÇÃO DOS ELEMENTOS (identificador de material):");
    var tagMat = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_MaterialTags).OfClass(typeof(FamilySymbol)).Cast<FamilySymbol>()
        .OrderBy(s => Sem(s.FamilyName).Contains("MATERIAL CORTE") ? 0 : (Sem(s.FamilyName).StartsWith("VIZZE") || Sem(s.FamilyName).StartsWith("VZ")) ? 1 : 2).FirstOrDefault();
    if (tagMat == null) log.AppendLine("  ⚠ nenhum identificador de material carregado (\"VIZZE_IDENTIFICADOR DE MATERIAL CORTE\")");
    else {
        doc.Application.FailuresProcessing += __avisos;
        try {
        // o identificador de material só resolve o texto na vista ABERTA (regra do Revit, 30/11/2026): abre cada corte antes
        // e volta para a vista inicial no fim
        Autodesk.Revit.UI.UIDocument uidocM = null; try { uidocM = new Autodesk.Revit.UI.UIApplication(doc.Application).ActiveUIDocument; } catch { }
        var vistaInicial = uidocM?.ActiveView;
        var tagCalha = new FilteredElementCollector(doc).OfClass(typeof(FamilySymbol)).Cast<FamilySymbol>().FirstOrDefault(s => s.Category != null && Sem(s.Category.Name).Contains("CALHA") && Sem(s.Category.Name).Contains("IDENTIFICADOR"));
        {
            foreach (var v in cortes) {
            try { if (uidocM != null && uidocM.ActiveView.Id != v.Id) uidocM.ActiveView = v; } catch (Exception ex) { log.AppendLine("  ⚠ " + v.Name + ": não abriu a vista (" + ex.Message + ") — identificadores podem sair vazios"); }
            using (var t = new Transaction(doc, "Skill: identificadores de material — " + v.Name)) {
                t.Start();
                int esc = v.Scale; Func<double, double> Pap = mm => mm / 304.8 * esc;
                var dirH = v.RightDirection; var dirV = v.ViewDirection; double prof = v.CropBox.Transform.Origin.DotProduct(dirV);
                Func<XYZ, XYZ> NoPlano = p => p - dirV.Multiply(p.DotProduct(dirV) - prof);
                var existentes = new FilteredElementCollector(doc, v.Id).OfClass(typeof(IndependentTag)).Cast<IndependentTag>().Where(x => x.Category != null && (x.Category.Id.Value == (long)BuiltInCategory.OST_MaterialTags || (tagCalha != null && x.GetTypeId() == tagCalha.Id))).Select(x => x.Id).ToList();   // material + calha
                if (existentes.Count > 0 && !refazer) { log.AppendLine("  " + v.Name + ": já tem " + existentes.Count + " identificador(es) de material — use \"refazer\""); continue; }
                if (existentes.Count > 0) doc.Delete(existentes);
                Func<BuiltInCategory, IEnumerable<Element>> Vis = c => new FilteredElementCollector(doc, v.Id).OfCategory(c).WhereElementIsNotElementType();
                Func<Element, string> NomeEl = e => Sem((e as FamilyInstance)?.Symbol.FamilyName + " " + doc.GetElement(e.GetTypeId())?.Name);
                var cand = new List<Element>();
                cand.AddRange(Vis(BuiltInCategory.OST_Roofs));
                cand.AddRange(Vis(BuiltInCategory.OST_Ceilings));
                cand.AddRange(Vis(BuiltInCategory.OST_Floors).Where(e => NomeEl(e).Contains("LAJE") && !Sem(doc.GetElement(e.LevelId)?.Name).Contains("CALCADA")));   // laje da calçada (fora do lote) não é laje da casa
                cand.AddRange(Vis(BuiltInCategory.OST_Fascia));   // calha: identificador de calha (abaixo), não de material — ela é presa ao telhado
                cand.AddRange(Vis(BuiltInCategory.OST_Cornices).Concat(Vis(BuiltInCategory.OST_GenericModel)).Where(e => { var n = NomeEl(e); return n.Contains("PINGADEIRA") || n.Contains("RUFO") || n.Contains("CALHA"); }));
                cand.AddRange(Vis(BuiltInCategory.OST_PlumbingFixtures).Concat(Vis(BuiltInCategory.OST_MechanicalEquipment)).Concat(Vis(BuiltInCategory.OST_GenericModel)).Concat(Vis(BuiltInCategory.OST_SpecialityEquipment))
                    .Where(e => { var n = NomeEl(e); return n.Contains("CAIXA D") || n.Contains("RESERVATORIO") || n.Contains("BOILER") || n.Contains("AQUECEDOR") || n.Contains("CONDENSADORA"); }));
                Func<Element, bool> EhEquip = e => { var n = NomeEl(e); return n.Contains("CAIXA D") || n.Contains("RESERVATORIO") || n.Contains("BOILER") || n.Contains("AQUECEDOR") || n.Contains("CONDENSADORA"); };
                var semFace = new List<Element>();
                // para cada elemento: material principal e face (desta vista) com esse material mais perto do plano do corte
                var go = new Options { ComputeReferences = true, View = v };
                var alvos = new List<Tuple<ElementId, Reference, XYZ, double>>();   // material, face, ponto no elemento, z
                foreach (var e in cand.GroupBy(x => x.Id).Select(g => g.First())) {
                    var mats = e.GetMaterialIds(false).ToList(); if (mats.Count == 0) continue;
                    var principal = mats.OrderByDescending(id => { try { return e.GetMaterialVolume(id); } catch { return 0; } }).First();
                    var bb = e.get_BoundingBox(null); if (bb == null) continue;
                    var alvoC = NoPlano((bb.Min + bb.Max) / 2);
                    // o identificador de material mostra o material do PONTO onde a linha de chamada termina: o ponto é o meio da face
                    // do material principal no plano do corte (elemento cortado) ou, se o elemento está em vista (ex.: calha atrás),
                    // o meio da face voltada para quem olha, a mais próxima. A referência é o elemento (face de geometria não é aceita).
                    GeometryElement ge; try { ge = e.get_Geometry(go); } catch { continue; }
                    var solidos = new List<Solid>();
                    foreach (var g in ge) { if (g is Solid s0) solidos.Add(s0); else if (g is GeometryInstance gi) foreach (var g2 in gi.GetInstanceGeometry()) if (g2 is Solid s2) solidos.Add(s2); }
                    var faces = solidos.SelectMany(so => so.Faces.Cast<Face>()).OfType<PlanarFace>().Where(pf => mats.Count == 1 || pf.MaterialElementId == principal).ToList();
                    var noCorte = faces.Where(pf => Math.Abs(Math.Abs(pf.FaceNormal.DotProduct(dirV)) - 1) < 1e-3 && Math.Abs(pf.Origin.DotProduct(dirV) - prof) < F(0.02)).OrderByDescending(pf => pf.Area).FirstOrDefault();
                    var face = noCorte ?? faces.Where(pf => pf.FaceNormal.DotProduct(dirV) > 0.99).OrderByDescending(pf => pf.Origin.DotProduct(dirV)).ThenByDescending(pf => pf.Area).FirstOrDefault();
                    if (face == null) { if (EhEquip(e)) semFace.Add(e); continue; }
                    XYZ ponto = null; var bbu = face.GetBoundingBox();
                    var uvC = new UV((bbu.Min.U + bbu.Max.U) / 2, (bbu.Min.V + bbu.Max.V) / 2);
                    if (face.IsInside(uvC)) ponto = face.Evaluate(uvC);
                    else for (int iu = 1; iu < 10 && ponto == null; iu++) for (int iv = 1; iv < 10 && ponto == null; iv++) { var u2 = new UV(bbu.Min.U + (bbu.Max.U - bbu.Min.U) * iu / 10, bbu.Min.V + (bbu.Max.V - bbu.Min.V) * iv / 10); if (face.IsInside(u2)) ponto = face.Evaluate(u2); }
                    if (ponto == null) { if (EhEquip(e)) semFace.Add(e); continue; }
                    alvos.Add(Tuple.Create(principal, new Reference(e), ponto, ponto.Z));
                }
                // um por material (o mais alto), de cima para baixo
                var unicos = alvos.GroupBy(a => a.Item1).Select(g => g.OrderByDescending(a => a.Item4).First()).OrderByDescending(a => a.Item4).ToList();
                if (unicos.Count == 0 && semFace.Count == 0) { log.AppendLine("  " + v.Name + ": nenhum elemento a identificar (laje, forro, telha, calha, pingadeira, caixa d'água, boiler)"); continue; }
                /* texto vermelho de reserva para equipamento (resposta nº 11 + C14) */
                var tiposTx = new FilteredElementCollector(doc).OfClass(typeof(TextNoteType)).Cast<TextNoteType>().ToList();
                var tVerm = AcharNomeVZ(tiposTx.Cast<Element>(), esc >= 75 ? NomesVZ("texto_arial_1_5_vermelho", new[] { "VIZZE_TEXTO ARIAL 1,5 VERMELHO" }) : NomesVZ("texto_arial_1_0_vermelho", new[] { "VIZZE_TEXTO ARIAL 1,0 VERMELHO" })) as TextNoteType
                    ?? tiposTx.Where(tt => Sem(tt.Name).Contains("VERMELHO")).OrderBy(tt => Math.Abs((tt.get_Parameter(BuiltInParameter.TEXT_SIZE)?.AsDouble() ?? 0) * 304.8 - (esc >= 75 ? 1.5 : 1.0))).FirstOrDefault();
                int nTxt = 0;
                Action<Element, XYZ, XYZ> TextoEquip = (e, ponto, cabeca) => {
                    if (tVerm == null) { log.AppendLine("  ⚠ " + v.Name + ": sem tipo de texto vermelho para " + NomeEl(e)); return; }
                    var nm = System.Text.RegularExpressions.Regex.Replace(((e as FamilyInstance)?.Symbol.FamilyName ?? doc.GetElement(e.GetTypeId())?.Name ?? "EQUIPAMENTO").ToUpper(), @"^(VIZZE|VZ)\s*[-_ ]\s*", "");
                    var tn = TextNote.Create(doc, v.Id, cabeca, nm, tVerm.Id); var ld = tn.AddLeader(TextNoteLeaderTypes.TNLT_STRAIGHT_L); ld.End = ponto; nTxt++;
                };
                // coluna à direita, por fora das paredes, da divisa do lote e das cotas externas
                var hParedes = new FilteredElementCollector(doc, v.Id).OfClass(typeof(Wall)).Select(w => w.get_BoundingBox(null)).Where(b => b != null).SelectMany(b => new[] { b.Min.DotProduct(dirH), b.Max.DotProduct(dirH) }).ToList();
                var hLote = lote.SelectMany(b => new[] { b.Min.DotProduct(dirH), b.Max.DotProduct(dirH), new XYZ(b.Min.X, b.Max.Y, 0).DotProduct(dirH), new XYZ(b.Max.X, b.Min.Y, 0).DotProduct(dirH) }).ToList();
                double hCol = Math.Max(hParedes.Count > 0 ? hParedes.Max() : 0, hLote.Count > 0 ? hLote.Max() : double.MinValue) + F(0.15) + Pap(8) + Pap(12);
                double zAnt = double.MaxValue; int n = 0;
                foreach (var a in unicos) {
                    double zt = Math.Min(a.Item4, zAnt - Pap(5)); zAnt = zt;
                    var q = dirH.Multiply(hCol) + dirV.Multiply(prof); var cab = new XYZ(q.X, q.Y, zt);
                    try {
                        // o material é lido quando o identificador NASCE (posição inicial da cabeça): testa posições em volta do ponto
                        // (acima, abaixo, para os lados; 0,3 / 0,6 / 1,2 m) até o texto ser a Descrição do material; depois prende a
                        // linha de chamada no ponto e leva a cabeça para a coluna
                        var matA = doc.GetElement(a.Item1) as Material; var esperado = matA?.get_Parameter(BuiltInParameter.ALL_MODEL_DESCRIPTION)?.AsString() ?? "";
                        IndependentTag tg = null;
                        // pontos de nascimento: o ponto na face e o centro do elemento no plano do corte, cada um com deslocamentos
                        // para cima/baixo (0,3 a 2,0 m) e para os lados (0,9 m) — o Revit não é previsível aqui; vale a 1ª que der o texto certo
                        var bbE = doc.GetElement(a.Item2)?.get_BoundingBox(null);
                        var bases = new List<XYZ> { a.Item3 }; if (bbE != null) bases.Add(NoPlano((bbE.Min + bbE.Max) / 2));
                        var offs = new List<XYZ>();
                        foreach (var bs in bases) { foreach (var d0 in new[] { 0.6, 0.3, 1.2, 2.0 }) { offs.Add(bs + XYZ.BasisZ * F(d0)); offs.Add(bs - XYZ.BasisZ * F(d0)); } offs.Add(bs + dirH * F(0.9)); offs.Add(bs - dirH * F(0.9)); offs.Add(bs); }
                        foreach (var o in offs) {
                            var tt = IndependentTag.Create(doc, tagMat.Id, v.Id, a.Item2, true, TagOrientation.Horizontal, o); doc.Regenerate();
                            if (esperado != "" && tt.TagText == esperado) { if (tg != null) doc.Delete(tg.Id); tg = tt; break; }
                            if (tg == null) tg = tt; else doc.Delete(tt.Id);   // guarda a primeira tentativa se nenhuma acertar
                        }
                        tg.LeaderEndCondition = LeaderEndCondition.Free; tg.SetLeaderEnd(tg.GetTaggedReferences().First(), a.Item3);
                        tg.TagHeadPosition = cab; n++;
                        doc.Regenerate();
                        var elA = doc.GetElement(a.Item2.ElementId);
                        if (elA != null && EhEquip(elA) && (string.IsNullOrWhiteSpace(tg.TagText) || (esperado != "" && tg.TagText != esperado))) { doc.Delete(tg.Id); n--; TextoEquip(elA, a.Item3, cab); log.AppendLine("  " + v.Name + ": identificador de " + NomeEl(elA) + " falhou — texto vermelho"); continue; }
                        if (string.IsNullOrWhiteSpace(tg.TagText)) log.AppendLine("  ⚠ " + v.Name + ": material \"" + ((doc.GetElement(a.Item1) as Material)?.Name ?? "?") + "\" sem Descrição — o identificador sai vazio (preencha a Descrição do material)");
                    } catch (Exception ex) { log.AppendLine("  ⚠ " + v.Name + ": " + ((doc.GetElement(a.Item1) as Material)?.Name ?? "?") + " — " + ex.Message); }
                }
                foreach (var e in semFace.GroupBy(x => x.Id).Select(g => g.First())) {
                    var bbq = e.get_BoundingBox(null); if (bbq == null) continue; var pq = NoPlano((bbq.Min + bbq.Max) / 2);
                    double zq = Math.Min(pq.Z, zAnt - Pap(5)); zAnt = zq; var qq = dirH.Multiply(hCol) + dirV.Multiply(prof);
                    try { TextoEquip(e, pq, new XYZ(qq.X, qq.Y, zq)); log.AppendLine("  " + v.Name + ": " + NomeEl(e) + " sem face para o identificador — texto vermelho"); } catch (Exception ex) { log.AppendLine("  ⚠ " + v.Name + ": " + NomeEl(e) + " — " + ex.Message); }
                }
                // calhas: identificador de calha do template ("VIZZE_ANOTAÇÃO CALHA"), linha de chamada até a calha, abaixo dos de material
                if (tagCalha != null) {
                    foreach (var gc in Vis(BuiltInCategory.OST_Gutter).GroupBy(x => x.GetTypeId()).Select(g => g.First())) {
                        var bbc = gc.get_BoundingBox(null); if (bbc == null) continue; var pc = NoPlano((bbc.Min + bbc.Max) / 2);
                        double zt = Math.Min(pc.Z, zAnt - Pap(5)); zAnt = zt;
                        var q = dirH.Multiply(hCol) + dirV.Multiply(prof); var cab = new XYZ(q.X, q.Y, zt);
                        try { var tc = IndependentTag.Create(doc, tagCalha.Id, v.Id, new Reference(gc), true, TagOrientation.Horizontal, pc + XYZ.BasisZ * F(0.6));
                            tc.LeaderEndCondition = LeaderEndCondition.Free; tc.SetLeaderEnd(tc.GetTaggedReferences().First(), pc); tc.TagHeadPosition = cab; n++;
                            log.AppendLine("  " + v.Name + ": calha identificada (" + tagCalha.FamilyName + ")"); }
                        catch (Exception ex) { log.AppendLine("  ⚠ " + v.Name + ": calha — " + ex.Message); }
                    }
                }
                log.AppendLine("  " + v.Name + ": " + n + " identificador(es) de material — " + string.Join(", ", unicos.Select(a => { var m = doc.GetElement(a.Item1) as Material; var dsc = m?.get_Parameter(BuiltInParameter.ALL_MODEL_DESCRIPTION)?.AsString(); return string.IsNullOrEmpty(dsc) ? (m?.Name ?? "?") + " (sem Descrição!)" : dsc; })));
                t.Commit();
            }
            }
            try { if (uidocM != null && vistaInicial != null && uidocM.ActiveView.Id != vistaInicial.Id) uidocM.ActiveView = vistaInicial; } catch { }
        }
        } finally { doc.Application.FailuresProcessing -= __avisos; }
    }
    log.AppendLine("REVESTIMENTO E PISO DOS AMBIENTES (texto):");
    Rodar("06_textos.cs", new[] { nomes, "corte", refazer ? "refazer" : "", "sem chamadas" });
}
return log.ToString();
