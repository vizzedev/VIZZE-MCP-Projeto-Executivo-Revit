// SKILL EXECUTIVO REVIT — Fase 6: inclinação e tipo do telhado na planta de cobertura (regra 27/11/2026)
// send_code_to_revit · transactionMode "none"
// Em cada ÁGUA do telhado (face de cima inclinada): símbolo "VIZZE_INCLINAÇÃO DE TELHADO 1-50" (1-100 em vista 1:100 ou
//   maior) no ponto mais afastado das bordas da água, girado com a ponta do triângulo no sentido do CAIMENTO (descida).
//   O texto nunca fica de cabeça para baixo: se o giro passar de 90°, gira 180° e usa a ponta do lado "Abaixo".
//   O valor "I = x%" é o tipo do símbolo (parâmetro de tipo Inclinação) — cria o tipo "x%" se faltar.
// Junto de cada símbolo, logo abaixo e centralizado: identificador de telhado "VIZZE_ANOTAÇÃO TELHADO : Descrição"
//   (sem linha de chamada) — mostra a Descrição do tipo do telhado (ex. "TELHA METÁLICA SANDUÍCHE").
//   Tipo de telhado sem Descrição: avisa (o identificador sai vazio) — preencha a Descrição do tipo.
// Anotações genéricas e identificadores não têm Comentários: "refazer" apaga, nas vistas pedidas, TODOS os símbolos
//   VZ-Inclinação Telhado e os identificadores de telhado do tipo usado (Descrição) — inclusive os colocados à mão.
// parameters[0] = vistas de cobertura separadas por ";" (vazio = plantas com "COBERTURA" no nome, exceto "TRABALHO")
// parameters[1] = "refazer" apaga antes os símbolos de inclinação e identificadores de tipo de telhado dessas vistas
// Uma transação "Skill: inclinação do telhado". Não salva.
if (parameters != null && parameters.Length > 0 && ((parameters[0] as string) ?? "").StartsWith("DOC:")) {
    var __c = ((string)parameters[0]).Substring(4).Trim(); Document __d0 = null;
    foreach (Document __d in document.Application.Documents) if (!__d.IsLinked && string.Equals(__d.PathName, __c, StringComparison.OrdinalIgnoreCase)) __d0 = __d;
    if (__d0 == null) return "ERRO: projeto não aberto: " + __c; document = __d0; parameters = parameters.Skip(1).ToArray();
}
var doc = document;
Func<int, string> P = i => parameters != null && parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
Func<double, double> MM = v => v / 304.8;
Func<string, string> Sem = s => new string((s ?? "").Normalize(System.Text.NormalizationForm.FormD).Where(ch => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray()).ToUpper();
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
var vCob = new FilteredElementCollector(doc).OfClass(typeof(ViewPlan)).Cast<ViewPlan>().Where(v => !v.IsTemplate &&
    (lista != null ? lista.Contains(v.Name) : Sem(v.Name).Contains("COBERTURA") && !Sem(v.Name).Contains("TRABALHO"))).ToList();
if (vCob.Count == 0) return "ERRO: nenhuma planta de cobertura encontrada" + (lista != null ? ": " + P(0) : "");
var simbolos = new FilteredElementCollector(doc).OfClass(typeof(FamilySymbol)).Cast<FamilySymbol>().Where(s => { var nf = Sem(SemPrefixoVZ(s.FamilyName)); return nf.StartsWith("INCLINACAO") && nf.Contains("TELHADO"); }).ToList();
if (simbolos.Count == 0) return "ERRO: família \"VIZZE_INCLINAÇÃO DE TELHADO\" não carregada (está no template).";
var tagTipo = new FilteredElementCollector(doc).OfClass(typeof(FamilySymbol)).Cast<FamilySymbol>()
    .Where(s => s.Category != null && s.Category.Id.Value == (long)BuiltInCategory.OST_RoofTags).OrderBy(s => Sem(s.Name) == "DESCRICAO" ? 0 : 1).FirstOrDefault();
if (tagTipo == null) log.AppendLine("⚠ sem identificador de telhado no projeto (\"VIZZE_ANOTAÇÃO TELHADO : Descrição\") — só os símbolos de inclinação");

// água = face de cima inclinada de um telhado
Func<PlanarFace, List<List<XYZ>>> Contornos = f => f.GetEdgesAsCurveLoops().Select(cl => cl.SelectMany(c => c.Tessellate()).Select(p => new XYZ(p.X, p.Y, 0)).ToList()).ToList();
Func<XYZ, List<List<XYZ>>, double> DistBorda = (p, cs) => {
    double m = double.MaxValue;
    foreach (var c in cs) for (int i = 0; i < c.Count; i++) { var a = c[i]; var b = c[(i + 1) % c.Count]; var ab = b - a; double t = ab.GetLength() < 1e-9 ? 0 : Math.Max(0, Math.Min(1, (p - a).DotProduct(ab) / ab.DotProduct(ab))); m = Math.Min(m, (p - (a + ab * t)).GetLength()); }
    return m;
};
EventHandler<Autodesk.Revit.DB.Events.FailuresProcessingEventArgs> __avisos = (__s, __e) => { __e.GetFailuresAccessor().DeleteAllWarnings(); };
doc.Application.FailuresProcessing += __avisos;
try {
using (var tr = new Transaction(doc, "Skill: inclinação do telhado")) {
    tr.Start();
    foreach (var v in vCob) {
        var antigos = new FilteredElementCollector(doc, v.Id).WhereElementIsNotElementType()
            .Where(e => (e is FamilyInstance fi && simbolos.Any(s => s.Family.Id == fi.Symbol.Family.Id)) || (e is IndependentTag it && tagTipo != null && it.GetTypeId() == tagTipo.Id))
            .Select(e => e.Id).ToList();
        if (antigos.Count > 0 && P(1).ToLower() != "refazer") { log.AppendLine(v.Name + ": já tem " + antigos.Count + " símbolo(s)/identificador(es) de inclinação — use \"refazer\""); continue; }
        if (antigos.Count > 0) { doc.Delete(antigos); log.AppendLine(v.Name + ": " + antigos.Count + " anotação(ões) antiga(s) apagada(s)"); }
        int esc = v.Scale;
        var nomesIncl = esc >= 100 ? NomesVZ("inclinacao_telhado_1_100", new[] { "VIZZE_INCLINAÇÃO DE TELHADO 1-100", "VIZZE_INCLINAÇÃO DE TELHADO ESC.MENOR", "VZ-Inclinação Telhado ESC 1/100" }) : NomesVZ("inclinacao_telhado_1_50", new[] { "VIZZE_INCLINAÇÃO DE TELHADO 1-50", "VIZZE_INCLINAÇÃO DE TELHADO", "VZ-INCLINACAO TELHADO", "VZ-Inclinação Telhado ESC 1/50" });
        var famNome = nomesIncl.FirstOrDefault(nf => simbolos.Any(s => string.Equals(s.FamilyName, nf, StringComparison.OrdinalIgnoreCase)));
        if (famNome != null) AvisoNomeVZ(famNome, nomesIncl[0]);
        var fam = famNome != null ? simbolos.Where(s => string.Equals(s.FamilyName, famNome, StringComparison.OrdinalIgnoreCase)).ToList() : simbolos.Where(s => Sem(s.FamilyName).Replace("-", "/").Contains(esc >= 100 ? "1/100" : "1/50")).ToList(); if (fam.Count == 0) fam = simbolos;
        var telhados = new FilteredElementCollector(doc, v.Id).OfCategory(BuiltInCategory.OST_Roofs).WhereElementIsNotElementType().ToList();
        var opt = new Options { ComputeReferences = true, DetailLevel = ViewDetailLevel.Fine };
        int nAguas = 0;
        foreach (var tel in telhados) {
            var tipoTel = doc.GetElement(tel.GetTypeId());
            var desc = tipoTel?.get_Parameter(BuiltInParameter.ALL_MODEL_DESCRIPTION)?.AsString() ?? "";
            if (tagTipo != null && desc.Trim() == "") log.AppendLine("⚠ tipo de telhado \"" + tipoTel?.Name + "\" sem Descrição — o identificador sai vazio");
            var faces = new List<PlanarFace>();
            foreach (var g in tel.get_Geometry(opt)) { var so = g as Solid; if (so == null) { var gi = g as GeometryInstance; if (gi != null) foreach (var g2 in gi.GetInstanceGeometry()) if (g2 is Solid s2) foreach (Face f in s2.Faces) if (f is PlanarFace pf2) faces.Add(pf2); continue; } foreach (Face f in so.Faces) if (f is PlanarFace pf) faces.Add(pf); }
            // só as faces de cima inclinadas (água); a de baixo tem normal para baixo; laterais ~horizontais
            var aguas = faces.Where(f => f.FaceNormal.Z > 0.05 && f.FaceNormal.Z < 0.9999 && f.Area > 0.5 / 0.0929).ToList();
            foreach (var f in aguas) {
                var n = f.FaceNormal; var desce = new XYZ(n.X, n.Y, 0).Normalize();       // normal da face de cima aponta para o lado baixo
                double incl = Math.Round(Math.Sqrt(n.X * n.X + n.Y * n.Y) / n.Z * 200) / 2.0;   // %, de 0,5 em 0,5
                // ponto mais afastado das bordas da água (amostragem na face)
                var cs = Contornos(f); var bb = f.GetBoundingBox(); XYZ melhor = null; double dm = -1;
                for (int i = 1; i < 20; i++) for (int j = 1; j < 20; j++) {
                    var uv = new UV(bb.Min.U + (bb.Max.U - bb.Min.U) * i / 20.0, bb.Min.V + (bb.Max.V - bb.Min.V) * j / 20.0);
                    if (!f.IsInside(uv)) continue; var q = f.Evaluate(uv); q = new XYZ(q.X, q.Y, 0); var d = DistBorda(q, cs); if (d > dm) { dm = d; melhor = q; }
                }
                if (melhor == null) continue;
                // tipo "x%" do símbolo
                var nomeTipo = incl.ToString("0.#", new System.Globalization.CultureInfo("pt-BR")) + "%";
                var sim = fam.FirstOrDefault(s => s.Name == nomeTipo);
                if (sim == null) { sim = (FamilySymbol)fam[0].Duplicate(nomeTipo); sim.LookupParameter("Inclinação")?.Set(incl / 100.0); fam.Add(sim); simbolos.Add(sim); log.AppendLine("tipo \"" + sim.FamilyName + " : " + nomeTipo + "\" criado"); }
                if (!sim.IsActive) sim.Activate();
                var inst = doc.Create.NewFamilyInstance(melhor, sim, v);
                // giro: a ponta "Acima" (+Y local) aponta para o caimento; texto sempre legível
                double ang = Math.Atan2(desce.Y, desce.X) - Math.PI / 2; while (ang > Math.PI) ang -= 2 * Math.PI; while (ang <= -Math.PI) ang += 2 * Math.PI;
                bool acima = true; if (Math.Abs(ang) > Math.PI / 2 + 1e-6) { ang += ang > 0 ? -Math.PI : Math.PI; acima = false; }
                inst.LookupParameter("Acima")?.Set(acima ? 1 : 0);
                if (Math.Abs(ang) > 1e-6) ElementTransformUtils.RotateElement(doc, inst.Id, Line.CreateBound(melhor, melhor + XYZ.BasisZ), ang);
                nAguas++;
                string sTag = "";
                if (tagTipo != null) {
                    doc.Regenerate();
                    var sb = inst.get_BoundingBox(v);
                    var cx = (sb.Min.X + sb.Max.X) / 2;
                    var tg = IndependentTag.Create(doc, tagTipo.Id, v.Id, new Reference(tel), false, TagOrientation.Horizontal, new XYZ(cx, sb.Min.Y - MM(4) * esc, 0));
                    doc.Regenerate();
                    // encosta: topo do identificador 1,5 mm abaixo do símbolo, centralizado
                    var tb = tg.get_BoundingBox(v);
                    if (tb != null) { var mv = new XYZ(cx - (tb.Min.X + tb.Max.X) / 2, (sb.Min.Y - MM(1.5) * esc) - tb.Max.Y, 0); tg.TagHeadPosition = tg.TagHeadPosition + mv; }
                    sTag = " + identificador \"" + desc + "\"";
                }
                log.AppendLine(v.Name + ": água caindo para " + (Math.Abs(desce.Y) > Math.Abs(desce.X) ? (desce.Y > 0 ? "+Y" : "−Y") : (desce.X > 0 ? "+X" : "−X")) + " · I = " + nomeTipo + " em " + (melhor.X * 0.3048).ToString("0.00") + "; " + (melhor.Y * 0.3048).ToString("0.00") + sTag);
            }
        }
        if (nAguas == 0) log.AppendLine("⚠ " + v.Name + ": nenhuma água inclinada visível");
    }
    tr.Commit();
}
} finally { doc.Application.FailuresProcessing -= __avisos; }
return log.ToString();
