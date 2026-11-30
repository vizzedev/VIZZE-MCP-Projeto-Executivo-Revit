// SKILL EXECUTIVO REVIT — Fase 5: folhas dos CORTES e das FACHADAS, 2 vistas por folha (regra do arquiteto, 30/11/2026)
// send_code_to_revit · transactionMode "none" · precisa do suplemento VZ Executivo (chama 05_folha_destino.cs)
// Anotados (níveis à esquerda, cotas dos dois lados, identificadores à direita), cada corte/fachada a 1:50 fica com cerca de
// 360 × 190 mm: 4 vistas + perspectivas não cabem numa folha com o carimbo. Regra: 2 vistas por folha, empilhadas à esquerda;
// a perspectiva de cada par à direita, acima do carimbo. Folhas do grupo EXECUTIVO (05_folha_destino, chaves cortes:1, cortes:2,
// fachadas:1, fachadas:2 …); nunca folha solta.
// parameters[0] = cortes | fachadas
// Pares: cortes pela letra (A+B, C+D…), cada um com a "PERSPECTIVA CORTE <letra>" do par; fachadas FRONTAL+POSTERIOR e
// LATERAL DIREITA+ESQUERDA, as "PERSPECTIVA LATERAL …" com as laterais (outras perspectivas de fachada vão com o 1º par).
// Vista que está em outra folha é tirada de lá e colocada aqui (mesmo tipo de título). Confere área útil e sobreposição.
Func<int, string> P = i => parameters != null && parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
var doc = document;
Func<string, string> Sem = s => new string((s ?? "").Normalize(System.Text.NormalizationForm.FormD).Where(ch => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray()).ToUpper().Trim();
Func<double, double> MM = mm => mm / 304.8;
var tipo = P(0).ToLower();
if (tipo != "cortes" && tipo != "fachadas") return "ERRO: parâmetro 0 = cortes ou fachadas";
var log = new System.Text.StringBuilder();
var todas = new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>().Where(v => !v.IsTemplate).ToList();
var pares = new List<Tuple<List<View>, List<View>>>();   // vistas, perspectivas
var persp = todas.OfType<View3D>().Where(v => Sem(v.Name).StartsWith("PERSPECTIVA")).ToList();
if (tipo == "cortes") {
    var cortes = todas.OfType<ViewSection>().Where(v => v.ViewType == ViewType.Section && (Sem(v.Name).StartsWith("CORTE") || System.Text.RegularExpressions.Regex.IsMatch(v.Name.Trim(), "^[A-Z]$"))).OrderBy(v => v.Name).ToList();
    Func<View, string> Letra = v => { var m = System.Text.RegularExpressions.Regex.Match(Sem(v.Name), @"([A-Z])\s*$"); return m.Success ? m.Groups[1].Value : v.Name; };
    for (int i = 0; i < cortes.Count; i += 2) {
        var vs = cortes.Skip(i).Take(2).Cast<View>().ToList(); var letras = vs.Select(Letra).ToList();
        pares.Add(Tuple.Create(vs, persp.Where(p => Sem(p.Name).Contains("CORTE") && letras.Contains(Letra(p))).Cast<View>().ToList()));
    }
} else {
    var fach = todas.OfType<ViewSection>().Where(v => v.ViewType == ViewType.Elevation && Sem(v.Name).StartsWith("FACHADA")).ToList();
    var frente = fach.Where(v => Sem(v.Name).Contains("FRONTAL") || Sem(v.Name).Contains("POSTERIOR")).OrderBy(v => Sem(v.Name).Contains("FRONTAL") ? 0 : 1).Cast<View>().ToList();
    var lados = fach.Where(v => !frente.Contains(v)).OrderBy(v => v.Name).Cast<View>().ToList();
    var pFach = persp.Where(p => !Sem(p.Name).Contains("CORTE")).Cast<View>().ToList();
    var pLat = pFach.Where(p => Sem(p.Name).Contains("LATERAL")).ToList();
    if (frente.Count > 0) pares.Add(Tuple.Create(frente, pFach.Where(p => !pLat.Contains(p)).ToList()));
    for (int i = 0; i < lados.Count; i += 2) pares.Add(Tuple.Create(lados.Skip(i).Take(2).ToList(), i == 0 ? pLat : new List<View>()));
    if (frente.Count == 0 && pares.Count > 0) pares[0] = Tuple.Create(pares[0].Item1, pFach);
}
if (pares.Count == 0) return "ERRO: nenhum " + (tipo == "cortes" ? "corte" : "fachada") + " encontrado";

// folha de destino (05_folha_destino.cs pelo suplemento)
var asm = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "VZExecutivo");
if (asm == null) return "ERRO: precisa do suplemento VZ Executivo";
var arq = asm.GetType("VZExecutivo.Catalogo")?.GetMethod("ArquivoScript")?.Invoke(null, new object[] { "05_folha_destino.cs" }) as string;
if (arq == null) { try { var cfg = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SkillExecutivoRevit", "config.json"); var m = System.Text.RegularExpressions.Regex.Match(System.IO.File.ReadAllText(cfg), "\"pastaBase\"\\s*:\\s*\"([^\"]*)\""); if (m.Success) { var c = System.IO.Path.Combine(m.Groups[1].Value.Replace("\\\\", "\\"), "skill", "scripts", "05_folha_destino.cs"); if (System.IO.File.Exists(c)) arq = c; } } catch { } }
if (arq == null) return "ERRO: rotina 05_folha_destino.cs não encontrada — clique em Recarregar menu";
var miDest = (System.Reflection.MethodInfo)asm.GetType("VZExecutivo.Executor").GetMethod("Compilar").Invoke(null, new object[] { arq });

for (int k = 0; k < pares.Count; k++) {
    var r = (miDest.Invoke(null, new object[] { doc, new object[] { tipo + ":" + (k + 1) } }) ?? "").ToString().Split(new[] { '|' }, 2);
    foreach (var l in (r.Length > 1 ? r[1] : "").Split('\n').Where(l => l.Trim() != "")) log.AppendLine("  " + l.Trim());
    var num = r[0].Trim(); if (num == "") { log.AppendLine("⚠ sem folha de destino para " + tipo + ":" + (k + 1)); continue; }
    var folha = new FilteredElementCollector(doc).OfClass(typeof(ViewSheet)).Cast<ViewSheet>().First(s => s.SheetNumber == num);
    var tb = new FilteredElementCollector(doc, folha.Id).OfCategory(BuiltInCategory.OST_TitleBlocks).WhereElementIsNotElementType().FirstOrDefault() as FamilyInstance;
    var o = (tb?.Location as LocationPoint)?.Point ?? XYZ.Zero;
    using (var t = new Transaction(doc, "Skill: folha " + num + " — " + string.Join(", ", pares[k].Item1.Select(v => v.Name)))) {
        t.Start();
        var tipoTitulo = new FilteredElementCollector(doc, folha.Id).OfClass(typeof(Viewport)).Cast<Viewport>().Select(vp => vp.GetTypeId()).FirstOrDefault();
        // tira desta folha o que não é do par (ex.: vistas do arranjo antigo de 4 por folha)
        var doPar = pares[k].Item1.Concat(pares[k].Item2).Select(v => v.Id).ToList();
        foreach (var vp in new FilteredElementCollector(doc, folha.Id).OfClass(typeof(Viewport)).Cast<Viewport>().ToList()) {
            var vw = doc.GetElement(vp.ViewId) as View;
            if (!doPar.Contains(vp.ViewId) && (vw is ViewSection || (vw is View3D && Sem(vw.Name).StartsWith("PERSPECTIVA")))) { doc.Delete(vp.Id); log.AppendLine("  " + vw.Name + " sai da " + num + " (vai para a folha do seu par)"); }
        }
        var vps = new List<Viewport>();
        foreach (var v in pares[k].Item1.Concat(pares[k].Item2)) {
            var vp = new FilteredElementCollector(doc).OfClass(typeof(Viewport)).Cast<Viewport>().FirstOrDefault(x => x.ViewId == v.Id);
            if (vp != null && vp.SheetId == folha.Id) { vps.Add(vp); continue; }
            ElementId tipoVp = vp?.GetTypeId() ?? tipoTitulo;
            if (vp != null) { var de = (doc.GetElement(vp.SheetId) as ViewSheet)?.SheetNumber; doc.Delete(vp.Id); log.AppendLine("  " + v.Name + ": " + de + " → " + num); }
            var novo = Viewport.Create(doc, folha.Id, v.Id, o); if (tipoVp != null && tipoVp != ElementId.InvalidElementId) try { novo.ChangeTypeId(tipoVp); } catch { }
            vps.Add(novo);
        }
        doc.Regenerate();
        // arranjo: vistas empilhadas à esquerda (de cima para baixo), perspectivas à direita, no alto
        Func<Viewport, double[]> Tam = vp => { var b = vp.GetBoxOutline(); var l = vp.GetLabelOutline(); double minY = Math.Min(b.MinimumPoint.Y, l.MinimumPoint.Y); return new[] { (b.MaximumPoint.X - b.MinimumPoint.X) * 304.8, (b.MaximumPoint.Y - minY) * 304.8, (b.MaximumPoint.Y - b.MinimumPoint.Y) * 304.8 }; };
        Action<Viewport, double, double> Por = (vp, xEsq, yTopo) => { var tm = Tam(vp); vp.SetBoxCenter(new XYZ(o.X + MM(xEsq + tm[0] / 2), o.Y + MM(yTopo - tm[2] / 2), 0)); };
        var principais = vps.Where(vp => doc.GetElement(vp.ViewId) is ViewSection).ToList();
        var pers = vps.Where(vp => !(doc.GetElement(vp.ViewId) is ViewSection)).ToList();
        double alturaTot = principais.Sum(vp => Tam(vp)[1]); double folga = principais.Count > 1 ? Math.Min(30, (574 - alturaTot) / (principais.Count - 1)) : 0;
        double larg = principais.Count > 0 ? principais.Max(vp => Tam(vp)[0]) : 0;
        double topo = 582;
        foreach (var vp in principais) { Por(vp, 27 + (larg - Tam(vp)[0]) / 2, topo); topo -= Tam(vp)[1] + Math.Max(4, folga); }
        double xP = 27 + larg + 15, yP = 582;
        foreach (var vp in pers) { var tm = Tam(vp); if (xP + tm[0] > 832) { xP = 27 + larg + 15; yP -= tm[1] + 8; } Por(vp, xP, yP); xP += tm[0] + 12; }
        doc.Regenerate();
        foreach (var vp in vps) {
            var b = vp.GetBoxOutline(); var l = vp.GetLabelOutline();
            double x1 = (b.MinimumPoint.X - o.X) * 304.8, x2 = (b.MaximumPoint.X - o.X) * 304.8, y1 = (Math.Min(b.MinimumPoint.Y, l.MinimumPoint.Y) - o.Y) * 304.8, y2 = (b.MaximumPoint.Y - o.Y) * 304.8;
            bool fora = x1 < 25 || x2 > 832 || y1 < 10 || y2 > 584 || (x2 > 656 && y1 < 297);
            log.AppendLine("  " + num + " " + doc.GetElement(vp.ViewId).Name + ": " + (x2 - x1).ToString("0") + " × " + (y2 - y1).ToString("0") + " mm" + (fora ? "  ⚠ FORA DA ÁREA ÚTIL" : ""));
        }
        for (int i = 0; i < vps.Count; i++) for (int j = i + 1; j < vps.Count; j++) {
            var a = vps[i].GetBoxOutline(); var b = vps[j].GetBoxOutline();
            double ox = Math.Min(a.MaximumPoint.X, b.MaximumPoint.X) - Math.Max(a.MinimumPoint.X, b.MinimumPoint.X), oy = Math.Min(a.MaximumPoint.Y, b.MaximumPoint.Y) - Math.Max(a.MinimumPoint.Y, b.MinimumPoint.Y);
            if (ox > 0 && oy > 0) log.AppendLine("  ⚠ SOBREPOSIÇÃO: " + doc.GetElement(vps[i].ViewId).Name + " × " + doc.GetElement(vps[j].ViewId).Name);
        }
        t.Commit();
    }
}
return log.ToString();
