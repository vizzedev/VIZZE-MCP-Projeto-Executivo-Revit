// SKILL EXECUTIVO REVIT — Fase 1: ajustar o projeto ao número de pavimentos
// send_code_to_revit · transactionMode "none"
// parameters[0] = número de pavimentos (1 ou 2)
// parameters[1] = nome da família de carimbo da proposta (padrão: chave prancha_a1_proposta do config\nomenclatura.json,
//                 "VIZZE_PRANCHA A1 PROPOSTA ARQUITETÔNICO", e os nomes antigos)
// Regra: uma folha de proposta de layout por pavimento. Remove as folhas de proposta excedentes
// (só se estiverem vazias — se tiverem vistas, não remove e avisa).
if (document.IsFamilyDocument || document.PathName.EndsWith(".rte", StringComparison.OrdinalIgnoreCase)) return "ERRO: documento ativo não é um projeto (.rvt).";
int pav = (parameters != null && parameters.Length > 0) ? int.Parse((string)parameters[0]) : 1;
var log = new List<string>();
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
Action<string, string> AvisoNomeVZ = (usado, novo) => { if (!string.Equals(usado, novo, StringComparison.OrdinalIgnoreCase) && __avisadosVZ.Add(usado)) log.Add("⚠ nome antigo em uso: \"" + usado + "\" (o padrão agora é \"" + novo + "\")"); };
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
var carimbos = (parameters != null && parameters.Length > 1 && !string.IsNullOrWhiteSpace(parameters[1] as string)) ? new[] { (string)parameters[1] } : NomesVZ("prancha_a1_proposta", new[] { "VIZZE_PRANCHA A1 PROPOSTA ARQUITETÔNICO", "VZ-Prancha A1 Proposta Layout" });
var carimbo = carimbos.FirstOrDefault(n => new FilteredElementCollector(document).OfClass(typeof(Family)).Any(fm => string.Equals(fm.Name, n, StringComparison.OrdinalIgnoreCase))) ?? carimbos[0];
AvisoNomeVZ(carimbo, carimbos[0]);
var folhas = new FilteredElementCollector(document).OfClass(typeof(ViewSheet)).Cast<ViewSheet>()
    .Where(s => new FilteredElementCollector(document, s.Id).OfCategory(BuiltInCategory.OST_TitleBlocks).Cast<FamilyInstance>().Any(f => string.Equals(f.Symbol.FamilyName, carimbo, StringComparison.OrdinalIgnoreCase)))
    .OrderBy(s => s.SheetNumber).ToList();
using (var t = new Transaction(document, "Skill: folhas de proposta por pavimento")) {
    t.Start();
    for (int i = 0; i < folhas.Count; i++) {
        var s = folhas[i];
        if (i < pav) { var novo = (i + 1) + "/" + pav; if (s.SheetNumber != novo) { var antigo = s.SheetNumber; s.SheetNumber = "tmp_" + i; log.Add("renumerar " + antigo + " → " + novo); } continue; }
        if (s.GetAllViewports().Count > 0) { log.Add("MANTIDA " + s.SheetNumber + " (tem vistas)"); continue; }
        log.Add("removida " + s.SheetNumber + " (vazia)"); document.Delete(s.Id);
    }
    // segunda passada: números finais (evita conflito de número duplicado)
    for (int i = 0; i < Math.Min(pav, folhas.Count); i++) { var s = folhas[i]; if (s.IsValidObject) s.SheetNumber = (i + 1) + "/" + pav; }
    t.Commit();
}
return "Pavimentos: " + pav + " | folhas de proposta encontradas: " + folhas.Count + "\n  " + string.Join("\n  ", log);
