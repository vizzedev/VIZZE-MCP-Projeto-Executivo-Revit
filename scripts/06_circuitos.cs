// SKILL EXECUTIVO REVIT — Fase 6: número do comando (circuito) nas plantas de iluminação (resposta C1 do arquiteto, 09/12/2026)
// send_code_to_revit · transactionMode "none"
// Regra: o número do comando vem do parâmetro Comentários da LUMINÁRIA (ex.: "1" ou "01"; sai com dois dígitos). A rotina
//   escreve o número junto da luminária e junto do INTERRUPTOR que a liga, em "VIZZE_TEXTO ARIAL 1,0 VERMELHO", sem linha de
//   chamada. Um interruptor que liga vários comandos mostra todos ("01, 02"); luminária em paralelo (vários interruptores
//   com o mesmo ID) mostra o número em cada um.
// Ligação luminária → interruptor: o "ID do interruptor" (Switch ID) igual na luminária e no interruptor; sem ID, o
//   interruptor mais próximo no mesmo ambiente — o relatório avisa que foi deduzido.
// parameters[0] = vistas separadas por ";" (vazio = plantas com "ILUMINA" no nome, menos as EXTERNA)
// parameters[1] = "refazer" apaga antes os números (textos só com números, no tipo vermelho 1,0) das vistas
// Uma transação "Skill: número do comando" (Ctrl+Z desfaz). Não salva.
Func<int, string> P = i => parameters != null && parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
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
bool refazer = P(1).ToLower() == "refazer";
var nomes = P(0) == "" ? null : new HashSet<string>(P(0).Split(';').Select(s => s.Trim()).Where(s => s != ""));
var vistas = new FilteredElementCollector(document).OfClass(typeof(ViewPlan)).Cast<ViewPlan>().Where(v => !v.IsTemplate && (nomes != null ? nomes.Contains(v.Name) : v.Name.ToUpper().Contains("ILUMINA") && !v.Name.ToUpper().Contains("EXTERNA"))).ToList();
if (vistas.Count == 0) return "ERRO: nenhuma planta de iluminação encontrada.";
var tiposT = new FilteredElementCollector(document).OfClass(typeof(TextNoteType)).Cast<TextNoteType>().ToList();
var tNum = AcharNomeVZ(tiposT.Cast<Element>(), NomesVZ("texto_arial_1_0_vermelho", new[] { "VIZZE_TEXTO ARIAL 1,0 VERMELHO" })) as TextNoteType
    ?? tiposT.Where(tt => tt.Name.ToUpper().Contains("VERMELH")).OrderBy(tt => Math.Abs((tt.get_Parameter(BuiltInParameter.TEXT_SIZE)?.AsDouble() ?? 0) * 304.8 - 1.0)).FirstOrDefault();
if (tNum == null) return "ERRO: tipo de texto \"VIZZE_TEXTO ARIAL 1,0 VERMELHO\" não encontrado.";
var soNumero = new System.Text.RegularExpressions.Regex(@"^\s*\d{1,3}(\s*,\s*\d{1,3})*\s*$");
Func<string, string> Num = s => { s = (s ?? "").Trim(); int k; return int.TryParse(s, out k) ? k.ToString("00") : s; };
Func<Element, string> SwId = e => { var p = e.get_Parameter(BuiltInParameter.RBS_ELEC_SWITCH_ID_PARAM); return p == null ? "" : (p.AsString() ?? p.AsValueString() ?? "").Trim(); };
Func<Element, XYZ> Pt = e => (e.Location as LocationPoint)?.Point;
var avisos = new List<string>(); int nLum = 0, nInt = 0;
using (var t = new Transaction(document, "Skill: número do comando")) {
    t.Start();
    foreach (var v in vistas) {
        double esc = v.Scale; Func<double, double> Pap = mm => mm / 304.8 * esc; double z = v.GenLevel != null ? v.GenLevel.Elevation : 0;
        var velhos = new FilteredElementCollector(document, v.Id).OfClass(typeof(TextNote)).Cast<TextNote>().Where(x => x.GetTypeId() == tNum.Id && soNumero.IsMatch(x.Text)).Select(x => x.Id).ToList();
        if (velhos.Count > 0) { if (refazer) document.Delete(velhos); else { log.AppendLine(v.Name + ": já tem " + velhos.Count + " número(s) — use \"refazer\""); continue; } }
        var lums = new FilteredElementCollector(document, v.Id).OfCategory(BuiltInCategory.OST_LightingFixtures).WhereElementIsNotElementType().Where(e => Pt(e) != null && !string.IsNullOrWhiteSpace(e.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString())).ToList();
        var ints = new FilteredElementCollector(document, v.Id).OfCategory(BuiltInCategory.OST_LightingDevices).WhereElementIsNotElementType().Where(e => Pt(e) != null).ToList();
        var porInt = new Dictionary<ElementId, SortedSet<string>>(); int deduz = 0, semInt = 0;
        foreach (var l in lums) {
            var n = Num(l.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS).AsString()); var p = Pt(l);
            TextNote.Create(document, v.Id, new XYZ(p.X + Pap(2.5), p.Y + Pap(2.5), z), n, tNum.Id); nLum++;
            var id = SwId(l); var alvo = id != "" ? ints.Where(i => SwId(i) == id).ToList() : new List<Element>();
            if (alvo.Count == 0) {
                Autodesk.Revit.DB.Architecture.Room rl = null; try { rl = document.GetRoomAtPoint(new XYZ(p.X, p.Y, z + F(1.0))); } catch { }
                var perto = ints.Where(i => { if (rl == null) return true; try { var pi = Pt(i); return rl.IsPointInRoom(new XYZ(pi.X, pi.Y, z + F(1.0))) || rl.IsPointInRoom(new XYZ(pi.X, pi.Y, pi.Z)); } catch { return false; } })
                    .OrderBy(i => Pt(i).DistanceTo(new XYZ(p.X, p.Y, Pt(i).Z))).FirstOrDefault();
                if (perto != null) { alvo.Add(perto); deduz++; } else semInt++;
            }
            foreach (var i in alvo) { SortedSet<string> ss; if (!porInt.TryGetValue(i.Id, out ss)) porInt[i.Id] = ss = new SortedSet<string>(); ss.Add(n); }
        }
        foreach (var kv in porInt) { var p = Pt(document.GetElement(kv.Key)); TextNote.Create(document, v.Id, new XYZ(p.X + Pap(2.5), p.Y - Pap(2.5), z), string.Join(", ", kv.Value), tNum.Id); nInt++; }
        log.AppendLine(v.Name + ": " + lums.Count + " luminária(s) com número, " + porInt.Count + " interruptor(es)" + (deduz > 0 ? " — ⚠ " + deduz + " ligação(ões) deduzida(s) pelo interruptor mais próximo no ambiente (preencha o ID do interruptor)" : "") + (semInt > 0 ? " — ⚠ " + semInt + " luminária(s) sem interruptor encontrado" : ""));
    }
    t.Commit();
}
if (nLum == 0) log.AppendLine("⚠ nenhuma luminária com Comentários (número do comando) nas vistas");
return log.ToString();
