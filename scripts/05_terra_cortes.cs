// SKILL EXECUTIVO REVIT — Fase 5 (e de novo na 6): nível da calçada + TERRA nos cortes
// send_code_to_revit · transactionMode "none"
// Regra do escritório (resposta nº 10 do arquiteto, 09/12/2026): todo corte leva região preenchida "VIZZE_TERRA" do piso
//   do térreo até 1,50 m abaixo dele, na largura do lote (de divisa a divisa, onde o plano do corte atravessa o lote).
//   Topo da terra = nível "TERREO N.O" (osso) se existir, senão o "TERREO N.A"; base = "TERREO N.A" − 1,50 m.
//   Antes (até 09/12/2026) a base era o nível "CALÇADA"; o nível da calçada continua como linha de nível.
// parameters[0] = vistas separadas por ";" (vazio = todos os cortes cujo nome começa com "CORTE" ou é só a letra: "A".."D")
// parameters[1] = cota da calçada em metros, relativa ao térreo (ex.: "-0,30"). Vazio = mantém o nível como está.
//   Com valor: move o nível CALÇADA e passa os pisos de fora do lote (calçada, asfalto) para o nível CALÇADA, desvio 0.
// parameters[2] = "refazer" apaga antes as regiões de terra que a skill fez nessas vistas (comentário "SKILL TERRA")
// parameters[3] = profundidade da terra abaixo do piso do térreo, em metros (vazio = 1,50)
// parameters[4] = "sem_fachadas" para não fazer a faixa cinza das fachadas
// FACHADAS (resposta nº 24 + C18 do arquiteto, 09/12/2026): toda elevação com "FACHADA" no nome leva a faixa de solo
//   "VIZZE_CINZA" (comentário "SKILL CINZA"), na largura do lote projetada na fachada (de muro a muro), do nível CALÇADA
//   (senão do piso do térreo) até 1,50 m abaixo do piso do térreo — a mesma base da terra dos cortes.
// Também ajusta o recorte inferior dos cortes à base da terra (tira a faixa vazia abaixo dela).
// Uma transação "Skill: terra nos cortes". Não salva. Lote retangular (caixa da linha de propriedade sem "RECUO").
// --- projeto pelo caminho (regra 5): se o 1º parâmetro for "DOC:<caminho do .rvt>", trabalha nesse arquivo aberto.
if (parameters != null && parameters.Length > 0 && ((parameters[0] as string) ?? "").StartsWith("DOC:")) {
    var __caminho = ((string)parameters[0]).Substring(4).Trim(); Document __doc = null;
    foreach (Document __d in document.Application.Documents) if (!__d.IsLinked && string.Equals(__d.PathName, __caminho, StringComparison.OrdinalIgnoreCase)) __doc = __d;
    if (__doc == null) return "ERRO: o projeto não está aberto no Revit: " + __caminho;
    document = __doc; parameters = parameters.Skip(1).ToArray();
}
Func<int, string> P = i => parameters != null && parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
Func<double, double> F = m => m / 0.3048;
Func<string, string> N = s => s.ToUpper().Replace("Ç", "C").Replace("É", "E");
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
var niveis = new FilteredElementCollector(document).OfClass(typeof(Level)).Cast<Level>().ToList();
var nCalc = niveis.FirstOrDefault(l => N(l.Name).Contains("CALCADA"));
var nTerreoNA = niveis.FirstOrDefault(l => N(l.Name).Contains("TERREO") && N(l.Name).Contains("N.A")) ?? niveis.OrderBy(l => Math.Abs(l.Elevation)).First();
var nTerreoNO = niveis.FirstOrDefault(l => N(l.Name).Contains("TERREO") && N(l.Name).Contains("N.O"));
if (nCalc == null && P(1) != "") return "ERRO: não há nível com \"CALÇADA\" no nome. Crie o nível da calçada ou informe o nome.";
double prof = P(3) == "" ? 1.50 : double.Parse(P(3).Replace(",", "."), System.Globalization.CultureInfo.InvariantCulture);
var tipo = new FilteredElementCollector(document).OfClass(typeof(FilledRegionType)).Cast<FilledRegionType>().FirstOrDefault(t => N(t.Name).Contains("TERRA"));
if (tipo == null) return "ERRO: não há tipo de região com \"TERRA\" no nome (o template tem VIZZE_TERRA).";
var props = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_SiteProperty).OfClass(typeof(PropertyLine)).ToElements()
    .Where(e => !((e.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString() ?? "").ToUpper().Contains("RECUO"))).ToList();
if (props.Count == 0) return "ERRO: sem linha de propriedade do lote.";
var lote = props.OrderByDescending(e => e.get_Parameter(BuiltInParameter.PROPERTY_AREA)?.AsDouble() ?? 0).First();
var lb = lote.get_BoundingBox(null); double x0 = lb.Min.X, y0 = lb.Min.Y, x1 = lb.Max.X, y1 = lb.Max.Y;
var nomes = P(0) == "" ? new List<string>() : P(0).Split(';').Select(s => s.Trim()).Where(s => s != "").ToList();
Func<List<ViewSection>> AcharCortes = () => new FilteredElementCollector(document).OfClass(typeof(ViewSection)).Cast<ViewSection>().Where(v => !v.IsTemplate && v.ViewType == ViewType.Section &&
    (nomes.Count > 0 ? nomes.Contains(v.Name) : N(v.Name).StartsWith("CORTE") || (v.ViewType == ViewType.Section && System.Text.RegularExpressions.Regex.IsMatch(v.Name.Trim(), "^[A-Z]$")))).ToList();
var cortes = AcharCortes();
// vista que não existe é criada em vez de dar erro (pedido do Vizze, 09/12/2026): roda 05_propor_cortes.cs (propõe os cortes A–D pelos ambientes) pelo suplemento
Func<string> CriarVistas = () => {
    var __asm = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "VZExecutivo");
    var __arq = __asm?.GetType("VZExecutivo.Catalogo")?.GetMethod("ArquivoScript")?.Invoke(null, new object[] { "05_propor_cortes.cs" }) as string;
    if (__arq == null) { try { var __cfg = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SkillExecutivoRevit", "config.json"); var __m = System.Text.RegularExpressions.Regex.Match(System.IO.File.ReadAllText(__cfg), "\"pastaBase\"\\s*:\\s*\"([^\"]*)\""); if (__m.Success) { var __c = System.IO.Path.Combine(__m.Groups[1].Value.Replace("\\\\", "\\"), "skill", "scripts", "05_propor_cortes.cs"); if (System.IO.File.Exists(__c)) __arq = __c; } } catch { } }
    if (__asm == null || __arq == null) return "ERRO: rotina 05_propor_cortes.cs não encontrada — clique em Recarregar menu";
    var __mi = (System.Reflection.MethodInfo)__asm.GetType("VZExecutivo.Executor").GetMethod("Compilar").Invoke(null, new object[] { __arq });
    return (__mi.Invoke(null, new object[] { document, new object[] { "", "VIZZE_CORTE EXECUTIVO", "", "50", "" } }) ?? "").ToString().Trim();
};
if (cortes.Count == 0 && nomes.Count == 0) {
    var rCriar = CriarVistas();
    if (rCriar.StartsWith("ERRO")) return "ERRO: nenhum corte no projeto e não consegui criar: " + rCriar.Substring(5).Trim();
    log.AppendLine("Não havia cortes: propostos pela 05_propor_cortes.cs (confira as linhas em planta)");
    foreach (var l in rCriar.Split('\n').Select(l => l.Trim()).Where(l => l != "")) log.AppendLine("  " + l);
    cortes = AcharCortes();
}
if (cortes.Count == 0) return "ERRO: nenhum corte encontrado" + (nomes.Count > 0 ? ": " + string.Join(", ", nomes) : ".");
EventHandler<Autodesk.Revit.DB.Events.FailuresProcessingEventArgs> __avisos = (__s, __e) => { __e.GetFailuresAccessor().DeleteAllWarnings(); };
document.Application.FailuresProcessing += __avisos;
try {
    using (var t = new Transaction(document, "Skill: terra nos cortes")) {
        t.Start();
        // 1) nível da calçada + pisos de fora do lote
        if (P(1) != "") {
            double cota = double.Parse(P(1).Replace(",", "."), System.Globalization.CultureInfo.InvariantCulture);
            nCalc.Elevation = nTerreoNA.Elevation + F(cota);
            log.AppendLine("nível " + nCalc.Name + " → " + (nCalc.Elevation * 0.3048).ToString("0.00") + " m");
            foreach (Floor fl in new FilteredElementCollector(document).OfClass(typeof(Floor)).WhereElementIsNotElementType()) {
                var bb = fl.get_BoundingBox(null); if (bb == null || bb.Max.Z > nTerreoNA.Elevation + F(0.5)) continue;
                double cx = (bb.Min.X + bb.Max.X) / 2, cy = (bb.Min.Y + bb.Max.Y) / 2;
                if (cx > x0 && cx < x1 && cy > y0 && cy < y1) continue; // dentro do lote: fica no térreo
                var pl = fl.get_Parameter(BuiltInParameter.LEVEL_PARAM); var po = fl.get_Parameter(BuiltInParameter.FLOOR_HEIGHTABOVELEVEL_PARAM);
                if (pl != null && !pl.IsReadOnly) pl.Set(nCalc.Id); if (po != null && !po.IsReadOnly) po.Set(0.0);
                log.AppendLine("piso " + fl.Name + " (" + fl.Id + ") → nível " + nCalc.Name);
            }
        }
        double zBase = nTerreoNA.Elevation - F(prof), zTopo = (nTerreoNO ?? nTerreoNA).Elevation;
        if (zTopo - zBase < F(0.01)) { t.RollBack(); return "ERRO: profundidade da terra inválida (nada a preencher)."; }
        foreach (var v in cortes) {
            if (P(2).ToLower() == "refazer")
                foreach (var r in new FilteredElementCollector(document, v.Id).OfClass(typeof(FilledRegion)).ToElements()
                    .Where(e => (e.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString() ?? "") == "SKILL TERRA").Select(e => e.Id).ToList())
                    document.Delete(r);
            // 2) trecho do plano do corte dentro do lote (recorte da reta origem + u·R pela caixa do lote)
            XYZ o = v.Origin, R = v.RightDirection; double umin = double.MinValue, umax = double.MaxValue; bool ok = true;
            foreach (var par in new[] { Tuple.Create(o.X, R.X, x0, x1), Tuple.Create(o.Y, R.Y, y0, y1) }) {
                if (Math.Abs(par.Item2) < 1e-9) { if (par.Item1 < par.Item3 || par.Item1 > par.Item4) ok = false; continue; }
                double a = (par.Item3 - par.Item1) / par.Item2, b = (par.Item4 - par.Item1) / par.Item2;
                umin = Math.Max(umin, Math.Min(a, b)); umax = Math.Min(umax, Math.Max(a, b));
            }
            if (!ok || umax - umin < F(0.05)) { log.AppendLine(v.Name + ": o corte não atravessa o lote — pulei"); continue; }
            Func<double, double, XYZ> Pt = (u, z) => new XYZ(o.X + R.X * u, o.Y + R.Y * u, z);
            var loop = new CurveLoop();
            var pts = new[] { Pt(umin, zBase), Pt(umax, zBase), Pt(umax, zTopo), Pt(umin, zTopo) };
            for (int i = 0; i < 4; i++) loop.Append(Line.CreateBound(pts[i], pts[(i + 1) % 4]));
            var reg = FilledRegion.Create(document, tipo.Id, v.Id, new List<CurveLoop> { loop });
            reg.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.Set("SKILL TERRA");
            // 3) recorte inferior: na base da terra
            if (v.CropBoxActive) {
                var cb = v.CropBox; var inv = cb.Transform.Inverse; double yLoc = inv.OfPoint(new XYZ(o.X, o.Y, zBase)).Y;
                if (yLoc > cb.Min.Y || cb.Min.Y < yLoc - F(0.30)) { cb.Min = new XYZ(cb.Min.X, yLoc, cb.Min.Z); v.CropBox = cb; }
            }
            log.AppendLine(v.Name + ": terra " + ((umax - umin) * 0.3048).ToString("0.00") + " m × " + ((zTopo - zBase) * 0.3048).ToString("0.00") + " m");
        }
        /* faixa cinza das fachadas (resposta nº 24 + C18) */
        if (P(4).ToLower() != "sem_fachadas") {
            var tiposR = new FilteredElementCollector(document).OfClass(typeof(FilledRegionType)).Cast<FilledRegionType>().ToList();
            var cinza = AcharNomeVZ(tiposR.Cast<Element>(), NomesVZ("regiao_cinza", new[] { "VIZZE_CINZA" })) as FilledRegionType ?? tiposR.FirstOrDefault(t2 => N(t2.Name).Contains("CINZA"));
            var fachadas = new FilteredElementCollector(document).OfClass(typeof(ViewSection)).Cast<ViewSection>().Where(v => !v.IsTemplate && v.ViewType == ViewType.Elevation && N(v.Name).Contains("FACHADA")
                && (nomes.Count == 0 || nomes.Contains(v.Name))).ToList();
            if (cinza == null) log.AppendLine("⚠ faixa cinza das fachadas: tipo de região \"VIZZE_CINZA\" não encontrado");
            else foreach (var v in fachadas) {
                foreach (var r in new FilteredElementCollector(document, v.Id).OfClass(typeof(FilledRegion)).ToElements().Where(e => (e.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString() ?? "") == "SKILL CINZA").Select(e => e.Id).ToList()) {
                    if (P(2).ToLower() == "refazer") document.Delete(r);
                }
                if (P(2).ToLower() != "refazer" && new FilteredElementCollector(document, v.Id).OfClass(typeof(FilledRegion)).ToElements().Any(e => (e.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString() ?? "") == "SKILL CINZA")) { log.AppendLine(v.Name + ": já tem a faixa cinza (use \"refazer\")"); continue; }
                XYZ o = v.Origin, R = v.RightDirection;
                var us = new[] { new XYZ(x0, y0, 0), new XYZ(x1, y0, 0), new XYZ(x1, y1, 0), new XYZ(x0, y1, 0) }.Select(q => (q.X - o.X) * R.X + (q.Y - o.Y) * R.Y).ToList();
                double umin = us.Min(), umax = us.Max();
                double zT = nCalc != null && nCalc.Elevation < nTerreoNA.Elevation ? nCalc.Elevation : nTerreoNA.Elevation, zB = nTerreoNA.Elevation - F(prof);
                if (zT - zB < F(0.01)) continue;
                Func<double, double, XYZ> PtF = (u, z) => new XYZ(o.X + R.X * u, o.Y + R.Y * u, z);
                var loopF = new CurveLoop(); var ptsF = new[] { PtF(umin, zB), PtF(umax, zB), PtF(umax, zT), PtF(umin, zT) };
                for (int i = 0; i < 4; i++) loopF.Append(Line.CreateBound(ptsF[i], ptsF[(i + 1) % 4]));
                try { var rg = FilledRegion.Create(document, cinza.Id, v.Id, new List<CurveLoop> { loopF }); rg.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.Set("SKILL CINZA");
                    log.AppendLine(v.Name + ": faixa cinza " + ((umax - umin) * 0.3048).ToString("0.00") + " m × " + ((zT - zB) * 0.3048).ToString("0.00") + " m"); }
                catch (Exception ex) { log.AppendLine("⚠ " + v.Name + ": faixa cinza — " + ex.Message); }
            }
        }
        t.Commit();
    }
} finally { document.Application.FailuresProcessing -= __avisos; }
return log.ToString();
