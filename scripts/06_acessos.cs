// SKILL EXECUTIVO REVIT — Fase 6: símbolos de acesso de veículos e pedestres na calçada, apontando para o lote
// send_code_to_revit · transactionMode "none" · rode depois de 06_meio_fio.cs
// parameters[0] = vistas separadas por ";" (vazio = plantas EXECUTIVO e LAYOUT do térreo — respostas D2 e D3 do arquiteto,
//                 09/12/2026: o símbolo vai na calçada no executivo E no layout)
// parameters[1] = posições ao longo da testada (resposta D2): distância, em metros, do EIXO do símbolo até o CANTO ESQUERDO
//                 DA FACHADA FRONTAL (olhando da rua): "veiculos=5,84;pedestres=2,10". Fachada frontal = a face das paredes da
//                 casa (sem os muros) mais perto da calçada; o canto esquerdo é a ponta dela do lado esquerdo.
//                 Sem a distância, a rotina NÃO adivinha: avisa e pede (antes usava o centro do rebaixo).
// Regra (19/11/2026): famílias "VIZZE_ACESSO VEÍCULOS" / "VIZZE_ACESSO PEDESTRES" (antes "VZ-Acesso …") (a seta da família aponta para +Y); giradas para
//   apontar para dentro do lote; centro a 0,45 m da divisa, na faixa da calçada entre a divisa e a rampa do rebaixo.
//   O identificador do ambiente CALÇADA que cair sobre a rampa ou sobre um símbolo vai para a ponta livre da calçada.
// Apaga os símbolos de acesso que já estavam na vista. Uma transação (Ctrl+Z desfaz). Não salva.
Func<int, string> P = i => parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
Func<double, double> F = m => m / 0.3048; var inv = System.Globalization.CultureInfo.InvariantCulture;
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
var plantas = new FilteredElementCollector(document).OfClass(typeof(ViewPlan)).Cast<ViewPlan>().Where(v => !v.IsTemplate && v.GenLevel != null).ToList();
var listaV = P(0) != "" ? P(0).Split(';').Select(x => x.Trim()).Where(x => x != "").Select(x => plantas.FirstOrDefault(v => v.Name == x)).Where(v => v != null).ToList()
    : plantas.Where(v => { var nm = v.Name.ToUpper().Replace("É", "E"); return nm.Contains("TERREO") && !nm.Contains("IMPLANTA") && (nm.Contains("EXECUTIVO") || nm.Contains("LAYOUT")); }).ToList();
if (listaV.Count == 0) return "ERRO: vista não encontrada (planta EXECUTIVO ou LAYOUT do térreo).";
var lote = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_SiteProperty).OfClass(typeof(PropertyLine)).ToElements()
    .Where(e => !((e.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString() ?? "").ToUpper().Contains("RECUO")))
    .OrderByDescending(e => { var b = e.get_BoundingBox(null); return (b.Max.X - b.Min.X) * (b.Max.Y - b.Min.Y); }).Select(e => e.get_BoundingBox(null)).FirstOrDefault();
var calc = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_Rooms).WhereElementIsNotElementType().Cast<Autodesk.Revit.DB.Architecture.Room>().FirstOrDefault(r => r.Area > 0 && (r.get_Parameter(BuiltInParameter.ROOM_NAME).AsString() ?? "").ToUpper().Replace("Ç", "C").Contains("CALCADA"));
if (lote == null || calc == null) return "ERRO: preciso da linha de propriedade do lote e do ambiente CALÇADA.";
var cb = calc.get_BoundingBox(null); XYZ n;
if (cb.Min.X >= lote.Max.X - F(0.1)) n = XYZ.BasisX; else if (cb.Max.X <= lote.Min.X + F(0.1)) n = -XYZ.BasisX; else if (cb.Min.Y >= lote.Max.Y - F(0.1)) n = XYZ.BasisY; else if (cb.Max.Y <= lote.Min.Y + F(0.1)) n = -XYZ.BasisY; else return "ERRO: a CALÇADA não encosta num lado do lote.";
var u = new XYZ(-n.Y, n.X, 0);
var cantos = new[] { lote.Min, new XYZ(lote.Max.X, lote.Min.Y, 0), lote.Max, new XYZ(lote.Min.X, lote.Max.Y, 0) };
double uEsq = cantos.Min(c => c.DotProduct(u)), dDiv = cantos.Max(c => c.DotProduct(n));
/* canto esquerdo da fachada frontal (resposta D2): paredes da casa — sem os muros (até 3 m de altura encostados na divisa) */
double tolD = F(0.30);
var paredesCasa = new FilteredElementCollector(document).OfClass(typeof(Wall)).Cast<Wall>().Where(w => { var b = w.get_BoundingBox(null); if (b == null) return false;
    bool muro = (b.Max.Z - b.Min.Z) <= F(3.0) && (Math.Abs(b.Min.X - lote.Min.X) < tolD || Math.Abs(b.Max.X - lote.Max.X) < tolD || Math.Abs(b.Min.Y - lote.Min.Y) < tolD || Math.Abs(b.Max.Y - lote.Max.Y) < tolD);
    return !muro && !(w.WallType.Name ?? "").ToUpper().Contains("MURO"); }).ToList();
if (paredesCasa.Count == 0) return "ERRO: não achei as paredes da casa para localizar a fachada frontal.";
Func<BoundingBoxXYZ, IEnumerable<XYZ>> Cantos = b => new[] { b.Min, new XYZ(b.Max.X, b.Min.Y, 0), b.Max, new XYZ(b.Min.X, b.Max.Y, 0) };
double dFach = paredesCasa.Max(w => Cantos(w.get_BoundingBox(null)).Max(c => c.DotProduct(n)));
var frontais = paredesCasa.Where(w => Cantos(w.get_BoundingBox(null)).Max(c => c.DotProduct(n)) > dFach - F(1.0)).ToList();
double uFachEsq = frontais.Min(w => Cantos(w.get_BoundingBox(null)).Min(c => c.DotProduct(u)));
log.AppendLine("canto esquerdo da fachada frontal a " + ((uFachEsq - uEsq) * 0.3048).ToString("0.00") + " m da divisa esquerda");
var pos = new Dictionary<string, double>();
foreach (var kv in P(1).Split(';').Where(x => x.Contains("="))) { var a = kv.Split('='); pos[a[0].Trim().ToLower()] = double.Parse(a[1].Trim().Replace(",", "."), inv); }
var fams = new Dictionary<string, string> { { "veiculos", "VEÍCULOS" }, { "pedestres", "PEDESTRES" } };
foreach (var k in fams.Keys) if (!pos.ContainsKey(k)) log.AppendLine("⚠ falta a distância de " + k + " no campo Acessos (m do eixo do símbolo ao canto esquerdo da fachada frontal, olhando da rua) — símbolo não colocado");
if (!pos.Keys.Any(k => fams.ContainsKey(k))) return log.ToString() + "Nada feito: informe as distâncias no campo Acessos (ex.: veiculos=5,84;pedestres=2,10).";
var simbolos = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_GenericAnnotation).OfClass(typeof(FamilySymbol)).Cast<FamilySymbol>().Where(f => f.FamilyName.ToUpper().Contains("ACESSO")).ToList();
double ang = Math.Atan2(n.Y, n.X) - Math.PI / 2 + Math.PI;   // +Y da família → −n (para dentro do lote)
using (var t = new Transaction(document, "Skill: símbolos de acesso")) {
    t.Start();
    foreach (var vista in listaV) {
    log.AppendLine(vista.Name + ":");
    var velhos = new FilteredElementCollector(document, vista.Id).OfCategory(BuiltInCategory.OST_GenericAnnotation).WhereElementIsNotElementType().Cast<FamilyInstance>().Where(i => i.Symbol.FamilyName.ToUpper().Contains("ACESSO")).Select(i => i.Id).ToList();
    if (velhos.Count > 0) document.Delete(velhos);
    var caixas = new List<BoundingBoxXYZ>();
    foreach (var kv in pos) {
        if (!fams.ContainsKey(kv.Key)) continue;
        var fs = simbolos.FirstOrDefault(f => f.FamilyName.ToUpper().Replace("Í", "I").Contains(fams[kv.Key].Replace("Í", "I").Substring(0, 6))); if (fs == null) { log.AppendLine("⚠ família de acesso de " + kv.Key + " não carregada"); continue; }
        if (!fs.IsActive) fs.Activate();
        var alvo = u * (uFachEsq + F(kv.Value)) + n * (dDiv + F(0.45)); alvo = new XYZ(alvo.X, alvo.Y, 0);
        var e = document.Create.NewFamilyInstance(alvo, fs, vista); document.Regenerate();
        var bb = e.get_BoundingBox(vista); var c = (bb.Min + bb.Max) / 2; c = new XYZ(c.X, c.Y, 0);
        ElementTransformUtils.RotateElement(document, e.Id, Line.CreateBound(c, c + XYZ.BasisZ), ang); document.Regenerate();
        bb = e.get_BoundingBox(vista); c = (bb.Min + bb.Max) / 2;
        ElementTransformUtils.MoveElement(document, e.Id, new XYZ(alvo.X - c.X, alvo.Y - c.Y, 0)); document.Regenerate();
        caixas.Add(e.get_BoundingBox(vista));
        log.AppendLine("  " + fs.FamilyName + " a " + kv.Value.ToString("0.00") + " m do canto esquerdo da fachada frontal");
    }
    // identificador da CALÇADA: se cair sobre um símbolo ou sobre o rebaixo, vai para a ponta livre da calçada
    var tag = new FilteredElementCollector(document, vista.Id).OfCategory(BuiltInCategory.OST_RoomTags).Cast<Autodesk.Revit.DB.Architecture.RoomTag>().FirstOrDefault(x => x.Room != null && x.Room.Id == calc.Id);
    if (tag != null) {
        double testada = cantos.Max(c => c.DotProduct(u)) - uEsq, larg = (Math.Max(cb.Max.DotProduct(n), cb.Min.DotProduct(n)) - dDiv);
        double uTag = tag.TagHeadPosition.DotProduct(u) - uEsq;
        var ocupados = pos.Values.Select(x => x + (uFachEsq - uEsq) * 0.3048).ToList(); if (pos.ContainsKey("veiculos")) { var vOff = pos["veiculos"] + (uFachEsq - uEsq) * 0.3048; ocupados.Add(vOff - 2); ocupados.Add(vOff + 2); }
        if (ocupados.Any(o => Math.Abs(o - uTag * 0.3048) < 1.2)) {
            double uNovo = new[] { 0.9, testada * 0.3048 - 0.9 }.OrderByDescending(cand => ocupados.Min(o => Math.Abs(o - cand))).First();
            var dest = u * (uEsq + F(uNovo)) + n * (dDiv + larg * 0.55);
            var d = new XYZ(dest.X - tag.TagHeadPosition.X, dest.Y - tag.TagHeadPosition.Y, 0);
            ElementTransformUtils.MoveElement(document, tag.Id, d);
            foreach (var s in new FilteredElementCollector(document, vista.Id).OfClass(typeof(SpotDimension)).Cast<SpotDimension>().Where(s => s.Origin.DistanceTo(tag.TagHeadPosition - d) < F(1.5))) ElementTransformUtils.MoveElement(document, s.Id, d);
            log.AppendLine("  identificador da CALÇADA movido para " + uNovo.ToString("0.00") + " m (estava sobre acesso/rebaixo)");
        }
    }
    }
    t.Commit();
}
return log.ToString() + "Confira na imagem: a seta aponta para o lote e não cobre a rampa.";
