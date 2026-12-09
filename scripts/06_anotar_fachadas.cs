// SKILL EXECUTIVO REVIT — Fase 6: anotação das FACHADAS (elevações) — mesmas regras dos cortes (30/11/2026)
// send_code_to_revit · transactionMode "none"
// Fachadas = elevações com nome "FACHADA …".
// parameters[0] = vistas separadas por ";" (vazio = todas as fachadas)
// parameters[1] = modo: cotas | elementos | tudo (padrão tudo)
//   cotas     — NÍVEIS: os níveis passam a aparecer nas fachadas (a extensão 3D dos níveis é aumentada até o plano de cada
//               fachada; nos cortes e elevações onde já apareciam, as pontas ficam travadas como estão). Linha de cada nível
//               de ponta a ponta do desenho; símbolo e nome de TODOS do mesmo lado (esquerdo), níveis de osso (N.O) sem
//               símbolo, níveis coincidentes (< 4 mm no papel) só com um símbolo (prioridade N.A).
//               COTAS VERTICAIS EXTERNAS (resposta nº 12 do arquiteto, 09/12/2026): DUAS CADEIAS INTEGRAIS E CONTÍNUAS, uma
//               de cada lado, 4 mm depois do desenho, do piso acabado do térreo até o ponto mais alto da construção, cotando
//               as trocas de material daquele lado: topo do muro, piso de cada pavimento (N.A), topo de cada parede, face de
//               cima e de baixo de laje/beiral/marquise/pingadeira, topo do telhado (face ou aresta horizontal mais alta).
//               A cadeia integral faz o papel da linha total (a linha total separada saiu, até o arquiteto decidir — dúvida
//               C12). Troca de material no meio de uma mesma face de parede não tem referência: não entra (confira).
//               O símbolo do nível fica do lado esquerdo, 3 mm depois da cadeia.
//   elementos — identificador de material ("VIZZE_IDENTIFICADOR DE MATERIAL CORTE", o mesmo dos cortes: mostra a Descrição do material), um por material
//               VISÍVEL na fachada (revestimentos e pinturas das paredes, muros, platibanda, laje/beiral, pingadeira, rufo,
//               telha, guarda-corpo, caixa d'água/boiler aparentes), em DUAS colunas, uma de cada lado (resposta nº 12,
//               09/12/2026): cada material vai para o lado mais próximo dele, 15 mm (papel) por fora da cadeia de cotas daquele
//               lado (à esquerda, por fora também do símbolo do nível), escalonados a no mínimo 5 mm (papel); calhas com o identificador de calha ("VIZZE_ANOTAÇÃO CALHA"). Portas e janelas não
//               (vão para o quadro de esquadrias). Só conta face que se vê de fato da fachada (raio a partir do plano da vista).
// parameters[2] = "refazer" apaga antes o que a rotina fez (cotas lineares, identificadores de material e de calha da vista)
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

var lista = P(0) != "" ? P(0).Split(';').Select(s => s.Trim()).Where(s => s != "").ToList() : null;
Func<List<ViewSection>> AcharFachadas = () => new FilteredElementCollector(doc).OfClass(typeof(ViewSection)).Cast<ViewSection>()
    .Where(v => !v.IsTemplate && v.ViewType == ViewType.Elevation && (lista != null ? lista.Contains(v.Name) : Sem(v.Name).StartsWith("FACHADA")))
    .OrderBy(v => v.Name).ToList();
var fachadas = AcharFachadas();
// vista que não existe é criada em vez de dar erro (pedido do Vizze, 09/12/2026): roda 05_criar_fachadas.cs (cria as 4 fachadas e, se faltar, a planta do térreo) pelo suplemento
Func<string> CriarVistas = () => {
    var __asm = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "VZExecutivo");
    var __arq = __asm?.GetType("VZExecutivo.Catalogo")?.GetMethod("ArquivoScript")?.Invoke(null, new object[] { "05_criar_fachadas.cs" }) as string;
    if (__arq == null) { try { var __cfg = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SkillExecutivoRevit", "config.json"); var __m = System.Text.RegularExpressions.Regex.Match(System.IO.File.ReadAllText(__cfg), "\"pastaBase\"\\s*:\\s*\"([^\"]*)\""); if (__m.Success) { var __c = System.IO.Path.Combine(__m.Groups[1].Value.Replace("\\\\", "\\"), "skill", "scripts", "05_criar_fachadas.cs"); if (System.IO.File.Exists(__c)) __arq = __c; } } catch { } }
    if (__asm == null || __arq == null) return "ERRO: rotina 05_criar_fachadas.cs não encontrada — clique em Recarregar menu";
    var __mi = (System.Reflection.MethodInfo)__asm.GetType("VZExecutivo.Executor").GetMethod("Compilar").Invoke(null, new object[] { __arq });
    return (__mi.Invoke(null, new object[] { doc, new object[] { "", "VIZZE_ELEVAÇÃO FACHADA", "", "50", "" } }) ?? "").ToString().Trim();
};
if (fachadas.Count == 0 && lista == null) {
    var rCriar = CriarVistas();
    if (rCriar.StartsWith("ERRO")) return "ERRO: nenhuma fachada no projeto e não consegui criar: " + rCriar.Substring(5).Trim();
    log.AppendLine("Não havia fachadas: criadas pela 05_criar_fachadas.cs");
    foreach (var l in rCriar.Split('\n').Select(l => l.Trim()).Where(l => l != "")) log.AppendLine("  " + l);
    fachadas = AcharFachadas();
}
if (fachadas.Count == 0) return "ERRO: nenhuma fachada encontrada (elevação com nome \"FACHADA …\")" + (lista != null ? ": " + string.Join(", ", lista) : "");

// paredes que delimitam ambientes internos (separam prédio de muro); parede empilhada conta pela dona
var ambientes = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Rooms).WhereElementIsNotElementType().Cast<Autodesk.Revit.DB.Architecture.Room>().Where(r => r.Area > 0).ToList();
var externos = new[] { "JARDIM", "CALCADA", "QUINTAL", "AREA EXTERNA", "PISCINA", "DECK", "ESTACIONAMENTO", "GARAGEM DESCOBERTA", "SOLARIUM", "PRAINHA" };
var limites = new HashSet<ElementId>();
foreach (var r in ambientes.Where(r => !externos.Any(x => Sem(r.get_Parameter(BuiltInParameter.ROOM_NAME)?.AsString()).Contains(x))))
    foreach (var lp in r.GetBoundarySegments(new SpatialElementBoundaryOptions())) foreach (var sg in lp) limites.Add(sg.ElementId);
Func<Wall, ElementId> Dono = w => w.IsStackedWallMember ? w.StackedWallOwnerId : w.Id;
var nivs = new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>().ToList();
var terreo = nivs.Where(l => Sem(l.Name).Contains("TERREO") && Sem(l.Name).Contains("N.A")).FirstOrDefault() ?? nivs.Where(l => Sem(l.Name).Contains("TERREO")).OrderByDescending(l => l.Elevation).FirstOrDefault();
double zT = terreo != null ? terreo.Elevation : 0;
Func<Level, bool> Osso = l => Sem(l.Name).Contains("N.O") || Sem(doc.GetElement(l.GetTypeId())?.Name).Contains("OSSO");
EventHandler<Autodesk.Revit.DB.Events.FailuresProcessingEventArgs> __avisos = (__s, __e) => { __e.GetFailuresAccessor().DeleteAllWarnings(); };

// geometria de cada fachada: faixa do desenho, paredes (topo e referência), muros
Func<ViewSection, Tuple<double, double, List<Tuple<Wall, double, double, double, Reference>>>> Desenho = v => {
    var dirH = v.RightDirection; var cb = v.CropBox; double c0 = Math.Min(cb.Transform.OfPoint(cb.Min).DotProduct(dirH), cb.Transform.OfPoint(cb.Max).DotProduct(dirH)), c1 = Math.Max(cb.Transform.OfPoint(cb.Min).DotProduct(dirH), cb.Transform.OfPoint(cb.Max).DotProduct(dirH));
    var go = new Options { ComputeReferences = true, View = v };
    var paredes = new List<Tuple<Wall, double, double, double, Reference>>();   // parede, h início, h fim, topo, referência da face de cima
    foreach (var w in new FilteredElementCollector(doc, v.Id).OfClass(typeof(Wall)).Cast<Wall>().Where(w => !w.IsStackedWall)) {
        var bb = w.get_BoundingBox(null); if (bb == null) continue;
        double a = Math.Max(c0, Math.Min(bb.Min.DotProduct(dirH), bb.Max.DotProduct(dirH))), b = Math.Min(c1, Math.Max(bb.Min.DotProduct(dirH), bb.Max.DotProduct(dirH)));
        if (b - a < F(0.02)) continue;   // fora do recorte
        PlanarFace topo = null; GeometryElement ge; try { ge = w.get_Geometry(go); } catch { continue; }
        foreach (var g in ge) { var so = g as Solid; if (so == null) continue; foreach (Face fc in so.Faces) { var pf = fc as PlanarFace; if (pf != null && pf.Reference != null && pf.FaceNormal.Z > 0.999 && (topo == null || pf.Origin.Z > topo.Origin.Z)) topo = pf; } }
        if (topo == null) continue;
        paredes.Add(Tuple.Create(w, a, b, topo.Origin.Z, topo.Reference));   // guarda Z e referência (a face muda com o documento)
    }
    double d0 = double.MaxValue, d1 = double.MinValue;
    foreach (var e in new FilteredElementCollector(doc, v.Id).WhereElementIsNotElementType().Where(e => e.Category != null && e.Category.CategoryType == CategoryType.Model && !(e is Autodesk.Revit.DB.Architecture.Room))) {
        var bb = e.get_BoundingBox(null); if (bb == null) continue;
        double a = Math.Min(bb.Min.DotProduct(dirH), bb.Max.DotProduct(dirH)), b = Math.Max(bb.Min.DotProduct(dirH), bb.Max.DotProduct(dirH));
        if (b < c0 || a > c1) continue; d0 = Math.Min(d0, Math.Max(a, c0)); d1 = Math.Max(d1, Math.Min(b, c1));
    }
    if (d0 > d1) { d0 = c0; d1 = c1; }
    return Tuple.Create(d0, d1, paredes);
};
Func<ViewSection, double> Prof = v => v.Origin.DotProduct(v.ViewDirection);

// ---------- NÍVEIS E COTAS ----------
var extDireita = new Dictionary<ElementId, double>();   // até onde vão as cotas do lado direito (para a coluna dos identificadores)
var extEsquerda = new Dictionary<ElementId, double>();
if (modo == "cotas" || modo == "tudo") {
    log.AppendLine("NÍVEIS:");
    doc.Application.FailuresProcessing += __avisos;
    try {
    using (var t = new Transaction(doc, "Skill: níveis nas fachadas")) {
        t.Start();
        var vistasLado = new FilteredElementCollector(doc).OfClass(typeof(ViewSection)).Cast<ViewSection>().Where(v => !v.IsTemplate && (v.ViewType == ViewType.Section || v.ViewType == ViewType.Elevation)).ToList();
        int nExt = 0; var soltos = new List<string>(); var guardados = new List<Tuple<Level, View, Curve, bool, bool>>();
        foreach (var nv in nivs) {
            var falta = fachadas.Where(v => !nv.CanBeVisibleInView(v)).ToList(); if (falta.Count == 0) continue;
            if (!vistasLado.Any(vv => nv.CanBeVisibleInView(vv))) continue;   // nível que não aparece em corte nenhum (ex.: RESPALDO) também fica fora das fachadas
            // nível preso a uma caixa de escopo que não alcança a fachada: solta (a extensão fica a mesma da caixa, e aí é aumentada)
            var pEsc = nv.get_Parameter(BuiltInParameter.DATUM_VOLUME_OF_INTEREST);
            if (pEsc != null && !pEsc.IsReadOnly && pEsc.AsElementId() != ElementId.InvalidElementId) {
                var nomeCx = doc.GetElement(pEsc.AsElementId())?.Name;
                // soltar da caixa de escopo faz o Revit voltar as pontas do nível em TODAS as vistas para a extensão da caixa:
                // guarda a linha e os símbolos de cada corte/elevação e devolve depois (lição 30/11/2026)
                foreach (var vv in vistasLado.Where(vv => nv.CanBeVisibleInView(vv) && !fachadas.Any(f => f.Id == vv.Id))) {
                    try { var cv0 = nv.GetCurvesInView(DatumExtentType.ViewSpecific, vv).FirstOrDefault(); if (cv0 != null) guardados.Add(Tuple.Create(nv, (View)vv, cv0, nv.IsBubbleVisibleInView(DatumEnds.End0, vv), nv.IsBubbleVisibleInView(DatumEnds.End1, vv))); } catch { }
                }
                pEsc.Set(ElementId.InvalidElementId); doc.Regenerate(); soltos.Add(nv.Name + " (" + nomeCx + ")");
            }
            // trava as pontas onde o nível já aparece (a extensão 3D vai mudar)
            foreach (var vv in vistasLado.Where(vv => nv.CanBeVisibleInView(vv))) foreach (var en in new[] { DatumEnds.End0, DatumEnds.End1 }) { try { if (nv.GetDatumExtentTypeInView(en, vv) == DatumExtentType.Model) nv.SetDatumExtentType(en, vv, DatumExtentType.ViewSpecific); } catch { } }
            // extensão 3D: em X (vista que olha ao longo de Y) e em Y (vista que olha ao longo de X), até o plano de cada fachada + 30 cm
            foreach (var eixoX in new[] { true, false }) {
                var precisa = fachadas.Where(v => eixoX ? Math.Abs(v.ViewDirection.X) > 0.9 : Math.Abs(v.ViewDirection.Y) > 0.9).Select(v => eixoX ? v.Origin.X : v.Origin.Y).ToList();
                if (precisa.Count == 0) continue;
                var vref = vistasLado.FirstOrDefault(vv => nv.CanBeVisibleInView(vv) && (eixoX ? Math.Abs(vv.ViewDirection.Y) > 0.9 : Math.Abs(vv.ViewDirection.X) > 0.9));
                if (vref == null) { log.AppendLine("  ⚠ nível " + nv.Name + ": nenhum corte/elevação " + (eixoX ? "no sentido X" : "no sentido Y") + " para estender"); continue; }
                Curve cm = null; try { cm = nv.GetCurvesInView(DatumExtentType.Model, vref).FirstOrDefault(); } catch { } if (cm == null) continue;
                var p0 = cm.GetEndPoint(0); var p1 = cm.GetEndPoint(1);
                Func<XYZ, double> C = p => eixoX ? p.X : p.Y;
                double lo = Math.Min(Math.Min(C(p0), C(p1)), precisa.Min() - F(0.30)), hi = Math.Max(Math.Max(C(p0), C(p1)), precisa.Max() + F(0.30));
                if (lo >= Math.Min(C(p0), C(p1)) - 1e-6 && hi <= Math.Max(C(p0), C(p1)) + 1e-6) continue;
                Func<XYZ, double, XYZ> Com = (p, c) => eixoX ? new XYZ(c, p.Y, p.Z) : new XYZ(p.X, c, p.Z);
                bool cresce = C(p0) < C(p1);
                try { nv.SetCurveInView(DatumExtentType.Model, vref, Line.CreateBound(Com(p0, cresce ? lo : hi), Com(p1, cresce ? hi : lo))); nExt++; }
                catch (Exception ex) { log.AppendLine("  ⚠ nível " + nv.Name + ": extensão 3D — " + ex.Message); }
            }
        }
        doc.Regenerate();
        foreach (var gd in guardados) {   // devolve as pontas e os símbolos dos níveis nos cortes/elevações
            try {
                foreach (var en in new[] { DatumEnds.End0, DatumEnds.End1 }) gd.Item1.SetDatumExtentType(en, gd.Item2, DatumExtentType.ViewSpecific);
                gd.Item1.SetCurveInView(DatumExtentType.ViewSpecific, gd.Item2, gd.Item3);
                if (gd.Item4) gd.Item1.ShowBubbleInView(DatumEnds.End0, gd.Item2); else gd.Item1.HideBubbleInView(DatumEnds.End0, gd.Item2);
                if (gd.Item5) gd.Item1.ShowBubbleInView(DatumEnds.End1, gd.Item2); else gd.Item1.HideBubbleInView(DatumEnds.End1, gd.Item2);
            } catch (Exception ex) { log.AppendLine("  ⚠ nível " + gd.Item1.Name + " em " + gd.Item2.Name + ": pontas não devolvidas — " + ex.Message); }
        }
        if (guardados.Count > 0) doc.Regenerate();
        if (soltos.Count > 0) log.AppendLine("  níveis soltos da caixa de escopo (ela não alcançava as fachadas): " + string.Join(", ", soltos));
        if (nExt > 0) log.AppendLine("  extensão 3D de " + nExt + " nível(is) aumentada até as fachadas");
        foreach (var v in fachadas) { var nao = nivs.Where(l => !l.CanBeVisibleInView(v) && vistasLado.Any(vv => vv.ViewType == ViewType.Section && l.CanBeVisibleInView(vv))).Select(l => l.Name).ToList(); if (nao.Count > 0) log.AppendLine("  ⚠ " + v.Name + ": níveis ainda sem aparecer — " + string.Join(", ", nao)); }
        t.Commit();
    }
    } finally { doc.Application.FailuresProcessing -= __avisos; }

    log.AppendLine("COTAS EXTERNAS (piso → muro → pavimentos → platibanda) E NÍVEIS:");
    doc.Application.FailuresProcessing += __avisos;
    try {
    using (var t = new Transaction(doc, "Skill: cotas e níveis das fachadas")) {
        t.Start();
        foreach (var v in fachadas) {
            int esc = v.Scale; Func<double, double> Pap = mm => mm / 304.8 * esc;
            var dirH = v.RightDirection; var dirV = v.ViewDirection; double prof = Prof(v);
            Func<double, double, XYZ> Pt = (h, z) => { var q = dirH.Multiply(h) + dirV.Multiply(prof); return new XYZ(q.X, q.Y, z); };
            var cotasV = new FilteredElementCollector(doc, v.Id).OfClass(typeof(Dimension)).Cast<Dimension>().Where(d => !(d is SpotDimension) && d.DimensionType?.StyleType == DimensionStyleType.Linear).Select(d => d.Id).ToList();
            if (cotasV.Count > 0 && !refazer) { log.AppendLine("  " + v.Name + ": já tem " + cotasV.Count + " cota(s) — use \"refazer\""); continue; }
            if (cotasV.Count > 0) doc.Delete(cotasV);
            var tipo = new FilteredElementCollector(doc).OfClass(typeof(DimensionType)).Cast<DimensionType>()
                .Where(d => d.StyleType == DimensionStyleType.Linear && (Sem(d.Name).Contains("EXECUTIVO") && !Sem(d.Name).Contains("AZUL") || NomesVZ("cota_escala_prefixo", new[] { "VIZZE_COTA 1-", "VZ-Cota 1-" }).Any(px => d.Name.StartsWith(px, StringComparison.OrdinalIgnoreCase))))
                .OrderBy(d => Sem(d.Name).Contains("EXECUTIVO") ? 0 : 1).ThenBy(d => { var m = System.Text.RegularExpressions.Regex.Match(d.Name, @"1-(\d+)"); return m.Success ? Math.Abs(int.Parse(m.Groups[1].Value) - esc) : 999; }).FirstOrDefault();   /* executiva vermelha (resposta nº 25, 09/12/2026) */
            var des = Desenho(v); double hD0 = des.Item1, hD1 = des.Item2; var paredes = des.Item3;
            if (paredes.Count == 0) { log.AppendLine("  " + v.Name + ": nenhuma parede na vista"); continue; }
            // prédio = paredes que delimitam ambiente interno; muro = as outras com até 3 m acima do térreo
            var predio = paredes.Where(p => limites.Contains(Dono(p.Item1))).ToList();
            Func<Tuple<Wall, double, double, double, Reference>, bool> EhMuro = p => !limites.Contains(Dono(p.Item1)) && p.Item4 - zT <= F(3.0) && p.Item4 - zT > F(0.10);
            var naoMuro = paredes.Where(p => !EhMuro(p)).ToList();
            var maisAlta = (naoMuro.Count > 0 ? naoMuro : paredes).OrderByDescending(p => p.Item4).First();
            double hP0 = predio.Count > 0 ? predio.Min(p => p.Item2) : hD0, hP1 = predio.Count > 0 ? predio.Max(p => p.Item3) : hD1;
            var pavs = nivs.Where(l => !Osso(l) && Sem(l.Name).Contains("N.A") && l.CanBeVisibleInView(v) && l.Elevation > zT + F(0.10) && l.Elevation < maisAlta.Item4 - F(0.10)).OrderBy(l => l.Elevation).ToList();
            /* pontos de troca de material (resposta nº 12, 09/12/2026): (z, referência, faixa h do elemento) */
            var trocas = new List<Tuple<double, Reference, double, double>>();
            foreach (var pw in paredes) trocas.Add(Tuple.Create(pw.Item4, pw.Item5, pw.Item2, pw.Item3));
            Reference topoRef = maisAlta.Item5; double topoZ = maisAlta.Item4;
            var goF = new Options { ComputeReferences = true, View = v };
            Func<Element, string> NomeF = e => Sem((e as FamilyInstance)?.Symbol.FamilyName + " " + doc.GetElement(e.GetTypeId())?.Name);
            var horiz = new FilteredElementCollector(doc, v.Id).OfCategory(BuiltInCategory.OST_Floors).WhereElementIsNotElementType().Where(e => { var nm = NomeF(e); return nm.Contains("LAJE") || nm.Contains("BEIRAL") || nm.Contains("MARQUISE") || nm.Contains("PINGADEIRA"); })
                .Concat(new FilteredElementCollector(doc, v.Id).OfCategory(BuiltInCategory.OST_Roofs).WhereElementIsNotElementType()).ToList();
            foreach (var e in horiz) {
                var bbE = e.get_BoundingBox(null); if (bbE == null) continue;
                double eh0 = Math.Max(hD0, Math.Min(bbE.Min.DotProduct(dirH), bbE.Max.DotProduct(dirH))), eh1 = Math.Min(hD1, Math.Max(bbE.Min.DotProduct(dirH), bbE.Max.DotProduct(dirH))); if (eh1 - eh0 < F(0.02)) continue;
                bool telhado = e.Category != null && e.Category.Id.Value == (long)BuiltInCategory.OST_Roofs;
                GeometryElement ge; try { ge = e.get_Geometry(goF); } catch { continue; }
                foreach (var g in ge) { var so = g as Solid; if (so == null || so.Faces.Size == 0) continue;
                    foreach (Face fc in so.Faces) { var pf = fc as PlanarFace; if (pf == null || pf.Reference == null || Math.Abs(pf.FaceNormal.Z) < 0.999) continue;
                        if (telhado && pf.FaceNormal.Z < 0) continue;
                        trocas.Add(Tuple.Create(pf.Origin.Z, pf.Reference, eh0, eh1));
                        if (pf.FaceNormal.Z > 0 && pf.Origin.Z > topoZ + F(0.01)) { topoZ = pf.Origin.Z; topoRef = pf.Reference; } }
                    if (telhado) foreach (Edge ed in so.Edges) { var cv = ed.AsCurve(); if (cv == null || ed.Reference == null) continue; var a0 = cv.GetEndPoint(0); var a1 = cv.GetEndPoint(1);
                        if (Math.Abs(a0.Z - a1.Z) > F(0.001) || Math.Abs((a1 - a0).Normalize().DotProduct(dirV)) > 0.99) continue;
                        if (a0.Z > topoZ + F(0.01)) { topoZ = a0.Z; topoRef = ed.Reference; } } }
            }
            var hExts = new double[2]; int n = 0; double hMeio = (hD0 + hD1) / 2;
            foreach (var lado in new[] { -1, 1 }) {
                double hE = (lado < 0 ? hD0 : hD1) + lado * Pap(4); hExts[lado < 0 ? 0 : 1] = hE;
                var itens = new List<Tuple<double, Reference>>();
                if (terreo != null && terreo.CanBeVisibleInView(v)) itens.Add(Tuple.Create(terreo.Elevation, new Reference(terreo)));
                var muro = paredes.Where(p => EhMuro(p) && (lado < 0 ? (p.Item2 + p.Item3) / 2 < hP0 + F(0.01) : (p.Item2 + p.Item3) / 2 > hP1 - F(0.01))).OrderBy(p => lado * (p.Item2 + p.Item3)).LastOrDefault();   // o mais de fora
                if (muro != null) itens.Add(Tuple.Create(muro.Item4, muro.Item5));
                foreach (var l in pavs) itens.Add(Tuple.Create(l.Elevation, new Reference(l)));
                foreach (var tc in trocas.Where(tc => (lado < 0 ? tc.Item3 < hMeio : tc.Item4 > hMeio) && tc.Item1 > zT + F(0.05) && tc.Item1 < topoZ - F(0.05))) itens.Add(Tuple.Create(tc.Item1, tc.Item2));
                itens.Add(Tuple.Create(topoZ, topoRef));
                var refs = new ReferenceArray(); double zAnt = double.MinValue, zIni = double.NaN, zFim = 0;
                foreach (var it in itens.OrderBy(i => i.Item1)) { if (it.Item1 - zAnt < F(0.05)) continue; refs.Append(it.Item2); zAnt = it.Item1; if (double.IsNaN(zIni)) zIni = it.Item1; zFim = it.Item1; }
                if (refs.Size < 2) continue;
                try { var dm = doc.Create.NewDimension(v, Line.CreateBound(Pt(hE, zIni), Pt(hE, zFim)), refs); if (tipo != null) dm.ChangeTypeId(tipo.Id); n++; }
                catch (Exception ex) {
                    /* alguma referência de troca não aceitou: refaz só com térreo, muro, pavimentos e o topo */
                    try { var rb = new ReferenceArray(); double za = double.MinValue; foreach (var it in itens.Where(i => !trocas.Any(tc => tc.Item2 == i.Item2) || i.Item2 == topoRef).OrderBy(i => i.Item1)) { if (it.Item1 - za < F(0.05)) continue; rb.Append(it.Item2); za = it.Item1; }
                        var dm = doc.Create.NewDimension(v, Line.CreateBound(Pt(hE, zIni), Pt(hE, zFim)), rb); if (tipo != null) dm.ChangeTypeId(tipo.Id); n++;
                        log.AppendLine("  ⚠ " + v.Name + " lado " + (lado < 0 ? "esquerdo" : "direito") + ": cadeia sem as trocas de material (" + ex.Message + ")"); }
                    catch (Exception ex2) { log.AppendLine("  ⚠ " + v.Name + " lado " + (lado < 0 ? "esquerdo" : "direito") + ": " + ex2.Message); } }
            }
            /* sem linha total separada: a cadeia integral vai até o ponto mais alto (resposta nº 12; dúvida C12) */
            double hTot = hExts[0];
            extDireita[v.Id] = hExts[1];
            // níveis: linha de ponta a ponta; à esquerda depois da linha total + 3 mm + o texto do nível, à direita 3 mm depois da cadeia
            doc.Regenerate();
            double larguraTexto = Pap(8 + 2.4 * Math.Max(8, nivs.Max(l => l.Name.Length)));
            double hEsq = hTot - Pap(3) - larguraTexto, hDir = hExts[1] + Pap(3);
            extEsquerda[v.Id] = hEsq;
            var pontas = new List<Tuple<Level, DatumEnds, DatumEnds>>();   // nível, ponta esquerda, ponta direita
            foreach (var nv in nivs.Where(l => l.CanBeVisibleInView(v))) {
                Curve cv = null; try { cv = nv.GetCurvesInView(DatumExtentType.ViewSpecific, v).FirstOrDefault(); } catch { } if (cv == null) continue;
                var p0 = cv.GetEndPoint(0); var p1 = cv.GetEndPoint(1); bool e0Esq = p0.DotProduct(dirH) < p1.DotProduct(dirH);
                try {
                    nv.SetDatumExtentType(DatumEnds.End0, v, DatumExtentType.ViewSpecific); nv.SetDatumExtentType(DatumEnds.End1, v, DatumExtentType.ViewSpecific);
                    var a = Pt(hEsq, p0.Z); var b = Pt(hDir, p0.Z);
                    nv.SetCurveInView(DatumExtentType.ViewSpecific, v, e0Esq ? Line.CreateBound(a, b) : Line.CreateBound(b, a));
                } catch (Exception ex) { log.AppendLine("  ⚠ " + v.Name + " nível " + nv.Name + ": " + ex.Message); }
                pontas.Add(Tuple.Create(nv, e0Esq ? DatumEnds.End0 : DatumEnds.End1, e0Esq ? DatumEnds.End1 : DatumEnds.End0));
            }
            // símbolo à esquerda em todos (osso sem símbolo); coincidentes: só um (prioridade N.A, outro de pavimento, demais)
            var mantidos = new List<double>();
            foreach (var p in pontas.OrderBy(p => Osso(p.Item1) ? 9 : Sem(p.Item1.Name).Contains("N.A") ? 0 : Sem(p.Item1.Name).StartsWith("PAV") ? 1 : 2).ThenBy(p => p.Item1.Elevation)) {
                bool mostra = !Osso(p.Item1) && !mantidos.Any(z => Math.Abs(z - p.Item1.Elevation) < Pap(4));
                try {
                    if (p.Item1.IsBubbleVisibleInView(p.Item3, v)) p.Item1.HideBubbleInView(p.Item3, v);
                    if (mostra) { if (!p.Item1.IsBubbleVisibleInView(p.Item2, v)) p.Item1.ShowBubbleInView(p.Item2, v); mantidos.Add(p.Item1.Elevation); }
                    else if (p.Item1.IsBubbleVisibleInView(p.Item2, v)) p.Item1.HideBubbleInView(p.Item2, v);
                } catch { }
            }
            log.AppendLine("  " + v.Name + ": " + n + " cota(s) (cadeias integrais dos dois lados), " + mantidos.Count + " nível(is) com símbolo à esquerda — piso " + (zT * 0.3048).ToString("0.00") + " → ponto mais alto " + (topoZ * 0.3048).ToString("0.00") + " m");
        }
        t.Commit();
    }
    } finally { doc.Application.FailuresProcessing -= __avisos; }
}

// ---------- ELEMENTOS (identificador de material) ----------
if (modo == "elementos" || modo == "tudo") {
    log.AppendLine("IDENTIFICAÇÃO DOS MATERIAIS:");
    var tagMat = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_MaterialTags).OfClass(typeof(FamilySymbol)).Cast<FamilySymbol>()
        .OrderBy(s => Sem(s.FamilyName).Contains("MATERIAL CORTE") ? 0 : (Sem(s.FamilyName).StartsWith("VIZZE") || Sem(s.FamilyName).StartsWith("VZ")) ? 1 : 2).FirstOrDefault();
    var tagCalha = new FilteredElementCollector(doc).OfClass(typeof(FamilySymbol)).Cast<FamilySymbol>().FirstOrDefault(s => s.Category != null && Sem(s.Category.Name).Contains("CALHA") && Sem(s.Category.Name).Contains("IDENTIFICADOR"));
    if (tagMat == null) log.AppendLine("  ⚠ nenhum identificador de material carregado (\"VIZZE_IDENTIFICADOR DE MATERIAL CORTE\")");
    else {
        doc.Application.FailuresProcessing += __avisos;
        Autodesk.Revit.UI.UIDocument uidocM = null; try { uidocM = new Autodesk.Revit.UI.UIApplication(doc.Application).ActiveUIDocument; } catch { }
        var vistaInicial = uidocM?.ActiveView;
        // vista 3D para saber o que se vê de fato (raio a partir do plano da fachada): uma 3D isométrica sem caixa de corte,
        // ou uma auxiliar, apagada no fim
        View3D v3 = new FilteredElementCollector(doc).OfClass(typeof(View3D)).Cast<View3D>().FirstOrDefault(x => !x.IsTemplate && !x.IsPerspective && !x.IsSectionBoxActive && x.ViewTemplateId == ElementId.InvalidElementId);
        ElementId v3Aux = null;
        try {
            if (v3 == null) using (var t = new Transaction(doc, "Skill: vista 3D auxiliar")) { t.Start(); var vft = new FilteredElementCollector(doc).OfClass(typeof(ViewFamilyType)).Cast<ViewFamilyType>().First(x => x.ViewFamily == ViewFamily.ThreeDimensional); v3 = View3D.CreateIsometric(doc, vft.Id); v3Aux = v3.Id; t.Commit(); }
            var ri = new ReferenceIntersector(v3) { FindReferencesInRevitLinks = false };
            foreach (var v in fachadas) {
                try { if (uidocM != null && uidocM.ActiveView.Id != v.Id) uidocM.ActiveView = v; } catch (Exception ex) { log.AppendLine("  ⚠ " + v.Name + ": não abriu a vista (" + ex.Message + ") — identificadores podem sair vazios"); }
                using (var t = new Transaction(doc, "Skill: identificadores de material — " + v.Name)) {
                    t.Start();
                    int esc = v.Scale; Func<double, double> Pap = mm => mm / 304.8 * esc;
                    var dirH = v.RightDirection; var dirV = v.ViewDirection; double prof = Prof(v);
                    Func<XYZ, XYZ> NoPlano = p => p - dirV.Multiply(p.DotProduct(dirV) - prof);
                    var cb = v.CropBox; var k0 = cb.Transform.OfPoint(cb.Min); var k1 = cb.Transform.OfPoint(cb.Max);
                    double c0 = Math.Min(k0.DotProduct(dirH), k1.DotProduct(dirH)), c1 = Math.Max(k0.DotProduct(dirH), k1.DotProduct(dirH)), z0 = Math.Min(k0.Z, k1.Z), z1 = Math.Max(k0.Z, k1.Z);
                    var existentes = new FilteredElementCollector(doc, v.Id).OfClass(typeof(IndependentTag)).Cast<IndependentTag>().Where(x => x.Category != null && (x.Category.Id.Value == (long)BuiltInCategory.OST_MaterialTags || (tagCalha != null && x.GetTypeId() == tagCalha.Id))).Select(x => x.Id).ToList();
                    if (existentes.Count > 0 && !refazer) { log.AppendLine("  " + v.Name + ": já tem " + existentes.Count + " identificador(es) — use \"refazer\""); continue; }
                    if (existentes.Count > 0) doc.Delete(existentes);
                    Func<BuiltInCategory, IEnumerable<Element>> Vis = c => new FilteredElementCollector(doc, v.Id).OfCategory(c).WhereElementIsNotElementType();
                    Func<Element, string> NomeEl = e => Sem((e as FamilyInstance)?.Symbol.FamilyName + " " + doc.GetElement(e.GetTypeId())?.Name);
                    var cand = new List<Element>();
                    cand.AddRange(Vis(BuiltInCategory.OST_Walls).Where(e => !(e is Wall w && w.IsStackedWall)));
                    cand.AddRange(Vis(BuiltInCategory.OST_Roofs)); cand.AddRange(Vis(BuiltInCategory.OST_Fascia)); cand.AddRange(Vis(BuiltInCategory.OST_Cornices));
                    cand.AddRange(Vis(BuiltInCategory.OST_Floors).Where(e => { var nm = NomeEl(e); return (nm.Contains("LAJE") || nm.Contains("BEIRAL") || nm.Contains("MARQUISE") || nm.Contains("PINGADEIRA")) && !Sem(doc.GetElement(e.LevelId)?.Name).Contains("CALCADA"); }));   // borda de laje/beiral sim; contrapiso, grama e calçada não
                    cand.AddRange(Vis(BuiltInCategory.OST_StairsRailing));
                    cand.AddRange(Vis(BuiltInCategory.OST_GenericModel).Where(e => { var nm = NomeEl(e); return nm.Contains("PINGADEIRA") || nm.Contains("RUFO") || nm.Contains("BRISE") || nm.Contains("CAIXA D") || nm.Contains("RESERVATORIO") || nm.Contains("BOILER"); }));
                    cand.AddRange(Vis(BuiltInCategory.OST_PlumbingFixtures).Concat(Vis(BuiltInCategory.OST_MechanicalEquipment)).Concat(Vis(BuiltInCategory.OST_SpecialityEquipment)).Where(e => { var nm = NomeEl(e); return nm.Contains("CAIXA D") || nm.Contains("RESERVATORIO") || nm.Contains("BOILER") || nm.Contains("AQUECEDOR"); }));
                    // por material: a face voltada para a fachada que se vê de fato, a de maior área; ponto visível nela
                    var go = new Options { ComputeReferences = true, View = v };
                    var opcoes = new Dictionary<ElementId, List<Tuple<Element, XYZ, double>>>();   // material → (elemento, ponto visível, área da face)
                    foreach (var e in cand.GroupBy(x => x.Id).Select(g => g.First())) {
                        var mats = e.GetMaterialIds(false).ToList(); if (mats.Count == 0) continue;
                        var principal = mats.OrderByDescending(id => { try { return e.GetMaterialVolume(id); } catch { return 0; } }).First();
                        GeometryElement ge; try { ge = e.get_Geometry(go); } catch { continue; }
                        var solidos = new List<Solid>();
                        foreach (var g in ge) { if (g is Solid s0) solidos.Add(s0); else if (g is GeometryInstance gi) foreach (var g2 in gi.GetInstanceGeometry()) if (g2 is Solid s2) solidos.Add(s2); }
                        foreach (var pf in solidos.SelectMany(so => so.Faces.Cast<Face>()).OfType<PlanarFace>().Where(pf => pf.FaceNormal.DotProduct(dirV) > 0.99 && pf.Area > F(0.05) * F(0.05))) {
                            var mat = pf.MaterialElementId != ElementId.InvalidElementId ? pf.MaterialElementId : principal;
                            try { if (pf.Reference != null && doc.IsPainted(e.Id, pf)) mat = doc.GetPaintedMaterial(e.Id, pf); } catch { }   // pintura aplicada na face
                            var bbu = pf.GetBoundingBox(); XYZ ponto = null;
                            for (int iu = 0; iu < 7 && ponto == null; iu++) for (int iv = 0; iv < 7 && ponto == null; iv++) {
                                var uv = new UV(bbu.Min.U + (bbu.Max.U - bbu.Min.U) * (0.5 + (iu % 2 == 0 ? 1 : -1) * ((iu + 1) / 2) / 8.0), bbu.Min.V + (bbu.Max.V - bbu.Min.V) * (0.5 + (iv % 2 == 0 ? 1 : -1) * ((iv + 1) / 2) / 8.0));
                                if (!pf.IsInside(uv)) continue; var pt = pf.Evaluate(uv);
                                double h = pt.DotProduct(dirH); if (h < c0 || h > c1 || pt.Z < z0 || pt.Z > z1) continue;   // fora do recorte
                                double dist = prof - pt.DotProduct(dirV); if (dist < -F(0.01)) continue;   // na frente do plano da fachada
                                var hit = ri.FindNearest(NoPlano(pt) + dirV * F(0.02), dirV.Negate());
                                if (hit == null || (hit.GetReference().ElementId != e.Id && !(e is Wall we && we.IsStackedWallMember && hit.GetReference().ElementId == we.StackedWallOwnerId)) || Math.Abs(hit.Proximity - dist - F(0.02)) > F(0.02)) continue;   // escondido atrás de outra coisa
                                ponto = pt;
                            }
                            if (ponto != null) { if (!opcoes.ContainsKey(mat)) opcoes[mat] = new List<Tuple<Element, XYZ, double>>(); opcoes[mat].Add(Tuple.Create(e, ponto, pf.Area)); }
                        }
                    }
                    // por material, as faces visíveis da maior para a menor (um elemento só uma vez)
                    var melhor = opcoes.ToDictionary(k => k.Key, k => k.Value.OrderByDescending(x => x.Item3).GroupBy(x => x.Item1.Id).Select(g => g.First()).Take(4).ToList());
                    if (melhor.Count == 0) { log.AppendLine("  " + v.Name + ": nenhum material visível a identificar"); t.Commit(); continue; }
                    /* duas colunas (resposta nº 12, 09/12/2026): cada material do lado mais próximo, 15 mm por fora das cotas daquele lado */
                    var desF = Desenho(v); double hMeioF = (desF.Item1 + desF.Item2) / 2;
                    double hColDir = (extDireita.ContainsKey(v.Id) ? extDireita[v.Id] : desF.Item2 + Pap(4)) + Pap(15);
                    double hColEsq = (extEsquerda.ContainsKey(v.Id) ? extEsquerda[v.Id] : desF.Item1 - Pap(4)) - Pap(15);
                    var zAntLado = new Dictionary<int, double> { { -1, double.MaxValue }, { 1, double.MaxValue } };
                    double zAnt = double.MaxValue, hCol = hColDir; int n = 0; var semDesc = new List<string>();
                    Action<XYZ> Coluna = pt => { int ld = pt.DotProduct(dirH) < hMeioF ? -1 : 1; hCol = ld < 0 ? hColEsq : hColDir; zAnt = zAntLado[ld]; };
                    Action<XYZ, double> Guardar = (pt, z) => { zAntLado[pt.DotProduct(dirH) < hMeioF ? -1 : 1] = z; };
                    // calhas entram na mesma coluna, na ordem da altura (senão a chamada cruza a fachada)
                    var calhas = new List<Tuple<Element, XYZ>>();
                    if (tagCalha != null) foreach (var gc in Vis(BuiltInCategory.OST_Gutter).GroupBy(x => x.GetTypeId()).Select(g => g.First())) {
                        var bbc = gc.get_BoundingBox(null); if (bbc == null) continue; var pc = NoPlano((bbc.Min + bbc.Max) / 2);
                        double hc = pc.DotProduct(dirH); if (hc < c0 || hc > c1) continue; calhas.Add(Tuple.Create(gc, pc)); }
                    var fila = melhor.Select(k => Tuple.Create(k.Value[0].Item2.Z, (object)k)).Concat(calhas.Select(c => Tuple.Create(c.Item2.Z, (object)c))).OrderByDescending(x => x.Item1).ToList();
                    foreach (var item in fila) {
                        if (item.Item2 is Tuple<Element, XYZ> cal) {
                            Coluna(cal.Item2); double ztc = Math.Min(cal.Item2.Z, zAnt - Pap(5)); zAnt = ztc; Guardar(cal.Item2, ztc);
                            var qc = dirH.Multiply(hCol) + dirV.Multiply(prof); var cabc = new XYZ(qc.X, qc.Y, ztc);
                            try { var tc = IndependentTag.Create(doc, tagCalha.Id, v.Id, new Reference(cal.Item1), true, TagOrientation.Horizontal, cal.Item2 + XYZ.BasisZ * F(0.6));
                                tc.LeaderEndCondition = LeaderEndCondition.Free; tc.SetLeaderEnd(tc.GetTaggedReferences().First(), cal.Item2); tc.TagHeadPosition = cabc; n++; }
                            catch (Exception ex) { log.AppendLine("  ⚠ " + v.Name + ": calha — " + ex.Message); }
                            continue;
                        }
                        var kv = (KeyValuePair<ElementId, List<Tuple<Element, XYZ, double>>>)item.Item2;
                        var a = kv.Value[0]; Coluna(a.Item2); double zt = Math.Min(a.Item2.Z, zAnt - Pap(5)); zAnt = zt; Guardar(a.Item2, zt);
                        var q = dirH.Multiply(hCol) + dirV.Multiply(prof); var cab = new XYZ(q.X, q.Y, zt);
                        var matA = doc.GetElement(kv.Key) as Material; var esperado = matA?.get_Parameter(BuiltInParameter.ALL_MODEL_DESCRIPTION)?.AsString() ?? "";
                        if (esperado == "") semDesc.Add(matA?.Name ?? "?");
                        try {
                            // na fachada o identificador mostra o material que aparece no ponto onde NASCE, se nascer SEM linha de chamada (com ela, o
                            // Revit lê em outro ponto); a linha entra depois, presa nesse ponto. Tenta o ponto
                            // visível e depois uma grade sobre o elemento (5 x 5) até sair a Descrição esperada; a linha de chamada termina nesse ponto
                            IndependentTag tg = null; XYZ fim = a.Item2; bool achou = false;
                            foreach (var op in kv.Value) {   // tenta a maior face visível; se não sair o texto, a próxima
                                var rf = new Reference(op.Item1);
                                var offs = new List<XYZ> { op.Item2 };
                                var bbE = op.Item1.get_BoundingBox(null);
                                if (bbE != null) { double e0 = Math.Max(c0, Math.Min(bbE.Min.DotProduct(dirH), bbE.Max.DotProduct(dirH))), e1 = Math.Min(c1, Math.Max(bbE.Min.DotProduct(dirH), bbE.Max.DotProduct(dirH))), ez0 = Math.Max(z0, bbE.Min.Z), ez1 = Math.Min(z1, bbE.Max.Z);
                                    for (int iz = 1; iz <= 5; iz++) for (int ih = 1; ih <= 5; ih++) { var q2 = dirH * (e0 + (e1 - e0) * ih / 6.0) + dirV * prof; offs.Add(new XYZ(q2.X, q2.Y, ez0 + (ez1 - ez0) * iz / 6.0)); } }
                                foreach (var o in offs) {
                                    var tt = IndependentTag.Create(doc, tagMat.Id, v.Id, rf, false, TagOrientation.Horizontal, o); doc.Regenerate();   // sem linha de chamada: lê o material exatamente no ponto
                                    if (esperado != "" && tt.TagText == esperado) { if (tg != null) doc.Delete(tg.Id); tg = tt; fim = o; achou = true; break; }
                                    if (tg == null) tg = tt; else doc.Delete(tt.Id);
                                    if (esperado == "") break;
                                }
                                if (achou || esperado == "") break;
                            }
                            tg.HasLeader = true; tg.LeaderEndCondition = LeaderEndCondition.Free; tg.SetLeaderEnd(tg.GetTaggedReferences().First(), NoPlano(fim));
                            tg.TagHeadPosition = cab; n++;
                            doc.Regenerate(); if (esperado != "" && tg.TagText != esperado) log.AppendLine("  ⚠ " + v.Name + ": identificador de \"" + matA?.Name + "\" saiu \"" + tg.TagText + "\" — confira");
                        } catch (Exception ex) { log.AppendLine("  ⚠ " + v.Name + ": " + (matA?.Name ?? "?") + " — " + ex.Message); }
                    }
                    log.AppendLine("  " + v.Name + ": " + n + " identificador(es) — " + string.Join(", ", melhor.Keys.Select(id => { var m = doc.GetElement(id) as Material; var d = m?.get_Parameter(BuiltInParameter.ALL_MODEL_DESCRIPTION)?.AsString(); return string.IsNullOrEmpty(d) ? (m?.Name ?? "?") + " (sem Descrição!)" : d; })));
                    t.Commit();
                }
            }
        } finally {
            try { if (uidocM != null && vistaInicial != null && uidocM.ActiveView.Id != vistaInicial.Id) uidocM.ActiveView = vistaInicial; } catch { }
            if (v3Aux != null) using (var t = new Transaction(doc, "Skill: apagar vista 3D auxiliar")) { t.Start(); try { doc.Delete(v3Aux); } catch { } t.Commit(); }
            doc.Application.FailuresProcessing -= __avisos;
        }
    }
}
return log.ToString();
