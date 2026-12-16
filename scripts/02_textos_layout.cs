// SKILL EXECUTIVO REVIT — 1.8 Textos do layout (respostas E1 a E11 do arquiteto, 09/12/2026)
// send_code_to_revit · transactionMode "none" · o nome da rua (E1) é do 06_nome_rua.cs (o menu 1.8 roda os dois)
// Escreve, em "VIZZE_TEXTO ARIAL 1,8 CINZA" sem chamada, só o que existe no desenho:
//   "PROJEÇÃO BEIRAL" em cada telhado (E2); "CASA DE GÁS" (E3); "CASA DE MÁQUINAS h = x,xx m" com a altura do elemento (E4);
//   "CASCATA" só se houver (E5); "MURO H= x,xx m" junto de cada muro, com a altura = topo do muro − nível CALÇADA (E7),
//   em "VIZZE_TEXTO ARIAL 1,8 CINZA CLARO" (cor mais clara, Vizze 16/12/2026; sem ele, "VIZZE_LEGENDA (H) CINZA").
// Ralos (E10): em todo banheiro (BANHEIRO, WC, BWC, BANHO, LAVABO no nome), duas regiões de ralo — uma na área seca, ao lado
//   do vaso, e outra dentro do box, sem texto (Vizze, 16/12/2026: anotação "ponto do ralo" não é necessária).
//   Vaso = peça hidrossanitária com VASO, BACIA ou SANITÁRIO no nome; box = piso rebaixado dentro do banheiro, senão o
//   chuveiro/ducha. Onde não acha vaso ou box, não inventa: lista no relatório.
//   Região: quadrado de 10 × 10 cm, tipo "VIZZE_PREENCHIMENTO PRETO", só no layout (proposta aprovada pelo arquiteto, 09/12/2026).
// NÃO escreve (E6, E8, E9, E11): altura de bancada, rótulos de elemento (GRADE, PAREDE, PORTÃO), notas de mobiliário,
//   especificação de porta.
// parameters[0] = vistas separadas por ";" (vazio = plantas com "LAYOUT" no nome, menos as de IMPLANTAÇÃO)
// parameters[1] = "refazer" apaga antes os textos e as regiões de ralo desta rotina nessas vistas
// parameters[2] = lado da região de ralo do box em metros (vazio = 0,10)
// Uma transação "Skill: textos do layout" (Ctrl+Z desfaz). Não salva.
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
double ladoRalo = P(2) == "" ? 0.10 : double.Parse(P(2).Replace(",", "."), System.Globalization.CultureInfo.InvariantCulture);
Func<string, string> SemAc = s => new string((s ?? "").Normalize(System.Text.NormalizationForm.FormD).Where(ch => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray()).ToUpper();
var nomes = P(0) == "" ? null : new HashSet<string>(P(0).Split(';').Select(s => s.Trim()).Where(s => s != ""));
var vistas = new FilteredElementCollector(document).OfClass(typeof(ViewPlan)).Cast<ViewPlan>().Where(v => !v.IsTemplate && v.GenLevel != null && (nomes != null ? nomes.Contains(v.Name) : SemAc(v.Name).Contains("LAYOUT") && !SemAc(v.Name).Contains("IMPLANTA"))).ToList();
if (vistas.Count == 0) return "ERRO: nenhuma planta de layout.";
var tiposT = new FilteredElementCollector(document).OfClass(typeof(TextNoteType)).Cast<TextNoteType>().ToList();
Func<TextNoteType, double> Tam = tt => (tt.get_Parameter(BuiltInParameter.TEXT_SIZE)?.AsDouble() ?? 0) * 304.8;
var tRot = AcharNomeVZ(tiposT.Cast<Element>(), NomesVZ("texto_arial_1_8_cinza", new[] { "VIZZE_TEXTO ARIAL 1,8 CINZA", "ARIAL 1,8mm PRETO" })) as TextNoteType ?? tiposT.OrderBy(tt => Math.Abs(Tam(tt) - 1.8)).First();
var tRalo = AcharNomeVZ(tiposT.Cast<Element>(), NomesVZ("texto_arial_1_0_vermelho", new[] { "VIZZE_TEXTO ARIAL 1,0 VERMELHO" })) as TextNoteType ?? tiposT.Where(tt => SemAc(tt.Name).Contains("VERMELH")).OrderBy(tt => Math.Abs(Tam(tt) - 1.0)).FirstOrDefault() ?? tRot;
/* muros em texto de cor mais clara (Vizze, 16/12/2026) */
var tMuro = AcharNomeVZ(tiposT.Cast<Element>(), NomesVZ("texto_arial_1_8_cinza_claro", new[] { "VIZZE_TEXTO ARIAL 1,8 CINZA CLARO", "VIZZE_LEGENDA (H) CINZA" })) as TextNoteType ?? tRot;
var tiposR = new FilteredElementCollector(document).OfClass(typeof(FilledRegionType)).Cast<FilledRegionType>().ToList();
var regRalo = AcharNomeVZ(tiposR.Cast<Element>(), NomesVZ("regiao_ralo", new[] { "VIZZE_PREENCHIMENTO PRETO" })) as FilledRegionType;
var nCalc = new FilteredElementCollector(document).OfClass(typeof(Level)).Cast<Level>().FirstOrDefault(l => SemAc(l.Name).Contains("CALCADA"));
var cult = new System.Globalization.CultureInfo("pt-BR");
var rotulos = new[] { "PROJEÇÃO BEIRAL", "CASA DE GÁS", "CASA DE MÁQUINAS", "CASCATA", "MURO H=", "ponto do ralo" };
var avisos = new List<string>(); int nTxt = 0, nReg = 0;
var lote = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_SiteProperty).OfClass(typeof(PropertyLine)).ToElements()
    .Where(e => !SemAc(e.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString()).Contains("RECUO")).Select(e => e.get_BoundingBox(null)).Where(b => b != null)
    .OrderByDescending(b => (b.Max.X - b.Min.X) * (b.Max.Y - b.Min.Y)).FirstOrDefault();
using (var t = new Transaction(document, "Skill: textos do layout")) {
    t.Start();
    foreach (var v in vistas) {
        double esc = v.Scale; Func<double, double> Pap = mm => mm / 304.8 * esc; double z = v.GenLevel.Elevation;
        var velhosT = new FilteredElementCollector(document, v.Id).OfClass(typeof(TextNote)).Cast<TextNote>().Where(x => rotulos.Any(r => x.Text.StartsWith(r))).Select(x => x.Id).ToList();
        var velhosR = new FilteredElementCollector(document, v.Id).OfClass(typeof(FilledRegion)).ToElements().Where(e => (e.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString() ?? "") == "SKILL RALO").Select(e => e.Id).ToList();
        if (velhosT.Count + velhosR.Count > 0) { if (refazer) document.Delete(velhosT.Concat(velhosR).ToList()); else { log.AppendLine(v.Name + ": já tem textos do layout — use \"refazer\""); continue; } }
        var opR = new TextNoteOptions(tRot.Id) { HorizontalAlignment = HorizontalTextAlignment.Left, VerticalAlignment = VerticalTextAlignment.Top };
        Action<string, XYZ, double> Rot = (txt, p, ang) => { try { var o = new TextNoteOptions(tRot.Id) { HorizontalAlignment = HorizontalTextAlignment.Center, VerticalAlignment = VerticalTextAlignment.Middle, Rotation = ang }; TextNote.Create(document, v.Id, new XYZ(p.X, p.Y, z), txt, o); nTxt++; } catch (Exception ex) { avisos.Add(v.Name + " \"" + txt + "\": " + ex.Message); } };
        Func<Element, string> NomeEl = el => { var tp = document.GetElement(el.GetTypeId()) as ElementType; return SemAc(((tp as FamilySymbol)?.FamilyName ?? "") + " " + (tp?.Name ?? "") + " " + (el.Name ?? "")); };
        var visV = new FilteredElementCollector(document, v.Id).WhereElementIsNotElementType().Where(el => el.Category != null && el.Category.CategoryType == CategoryType.Model && el.get_BoundingBox(null) != null).ToList();
        Func<Element, XYZ> Centro = el => { var b = el.get_BoundingBox(null); return new XYZ((b.Min.X + b.Max.X) / 2, (b.Min.Y + b.Max.Y) / 2, z); };
        var rooms = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_Rooms).WhereElementIsNotElementType().Cast<Autodesk.Revit.DB.Architecture.Room>().Where(r => r.Area > 0 && r.LevelId == v.GenLevel.Id).ToList();
        Func<string, Autodesk.Revit.DB.Architecture.Room> SalaCom = k => rooms.FirstOrDefault(r => SemAc(r.get_Parameter(BuiltInParameter.ROOM_NAME)?.AsString()).Contains(k));
        /* E2 projeção do beiral */
        var tel = visV.Where(el => el.Category.Id.Value == (long)BuiltInCategory.OST_Roofs).ToList();
        foreach (var r in tel) { var b = r.get_BoundingBox(null); TextNote.Create(document, v.Id, new XYZ(b.Min.X + Pap(2), b.Max.Y - Pap(1.5), z), "PROJEÇÃO BEIRAL", opR); nTxt++; }
        /* E3, E5 */
        var gas = visV.FirstOrDefault(el => NomeEl(el).Contains("CASA DE GAS") || NomeEl(el).Contains("ABRIGO DE GAS")); var gasR = gas == null ? SalaCom("GAS") : null;
        if (gas != null) Rot("CASA DE GÁS", Centro(gas), 0); else if (gasR != null) Rot("CASA DE GÁS", ((LocationPoint)gasR.Location).Point, 0);
        var casc = visV.FirstOrDefault(el => NomeEl(el).Contains("CASCATA")); if (casc != null) Rot("CASCATA", Centro(casc), 0);
        /* E4 casa de máquinas com a altura */
        var cm = visV.FirstOrDefault(el => NomeEl(el).Contains("CASA DE MAQUINAS")); var cmR = cm == null ? SalaCom("CASA DE MAQUINAS") : null;
        if (cm != null) { var b = cm.get_BoundingBox(null); Rot("CASA DE MÁQUINAS h = " + ((b.Max.Z - b.Min.Z) * 0.3048).ToString("0.00", cult) + " m", Centro(cm), 0); }
        else if (cmR != null) avisos.Add(v.Name + ": CASA DE MÁQUINAS só como ambiente — altura não calculada, texto não colocado");
        /* E7 altura do muro pela calçada */
        if (lote != null) {
            var muros = visV.OfType<Wall>().Where(w => { var b = w.get_BoundingBox(null); bool divisa = Math.Abs(b.Min.X - lote.Min.X) < F(0.3) || Math.Abs(b.Max.X - lote.Max.X) < F(0.3) || Math.Abs(b.Min.Y - lote.Min.Y) < F(0.3) || Math.Abs(b.Max.Y - lote.Max.Y) < F(0.3);
                return SemAc(w.WallType.Name).Contains("MURO") || (divisa && (b.Max.Z - b.Min.Z) <= F(3.0)); }).ToList();
            if (muros.Count > 0 && nCalc == null) avisos.Add(v.Name + ": sem nível CALÇADA — altura dos muros pelo nível da vista");
            double zRef = nCalc != null ? nCalc.Elevation : z;
            var feitos = new List<XYZ>();   /* muro com duas paredes no mesmo lugar: um texto só (teste de 16/12/2026: saíam dobrados) */
            foreach (var w in muros) {
                var lc = (w.Location as LocationCurve)?.Curve as Line; if (lc == null || lc.Length < F(1.0)) continue; var b = w.get_BoundingBox(null);
                var mid = lc.Evaluate(0.5, true); var dirW = lc.Direction; var nIn = new XYZ(-dirW.Y, dirW.X, 0);
                var cl = new XYZ((lote.Min.X + lote.Max.X) / 2, (lote.Min.Y + lote.Max.Y) / 2, 0); if ((cl - new XYZ(mid.X, mid.Y, 0)).DotProduct(nIn) < 0) nIn = nIn.Negate();
                var p = mid + nIn.Multiply(w.Width / 2 + Pap(2.5)); double ang = Math.Abs(dirW.Y) > Math.Abs(dirW.X) ? Math.PI / 2 : 0;
                if (feitos.Any(q => q.DistanceTo(p) < Pap(3))) continue; feitos.Add(p);
                try { TextNote.Create(document, v.Id, new XYZ(p.X, p.Y, z), "MURO H= " + ((b.Max.Z - zRef) * 0.3048).ToString("0.00", cult) + " m", new TextNoteOptions(tMuro.Id) { HorizontalAlignment = HorizontalTextAlignment.Center, VerticalAlignment = VerticalTextAlignment.Middle, Rotation = ang }); nTxt++; }
                catch (Exception ex) { avisos.Add(v.Name + ": texto do muro — " + ex.Message); }
            }
        }
        /* E10 ralos nos banheiros */
        var chBan = new[] { "BANHEIRO", "WC", "BWC", "BANHO", "LAVABO" };
        var pecas = visV.Where(el => el.Category.Id.Value == (long)BuiltInCategory.OST_PlumbingFixtures).OfType<FamilyInstance>().ToList();
        var pisosV = visV.OfType<Floor>().ToList();
        Action<XYZ, string> Ralo = (c, onde) => {
            if (regRalo != null) { double h = F(ladoRalo) / 2; var lp = new CurveLoop(); var q = new[] { new XYZ(c.X - h, c.Y - h, z), new XYZ(c.X + h, c.Y - h, z), new XYZ(c.X + h, c.Y + h, z), new XYZ(c.X - h, c.Y + h, z) };
                for (int i = 0; i < 4; i++) lp.Append(Line.CreateBound(q[i], q[(i + 1) % 4]));
                try { var fr = FilledRegion.Create(document, regRalo.Id, v.Id, new List<CurveLoop> { lp }); fr.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.Set("SKILL RALO"); nReg++; } catch (Exception ex) { avisos.Add(onde + ": região do ralo — " + ex.Message); } }
            /* sem o texto "ponto do ralo" (Vizze, 16/12/2026: as anotações de ralo não são necessárias) */
        };
        if (regRalo == null) avisos.Add("tipo de região \"VIZZE_PREENCHIMENTO PRETO\" não encontrado — ralos só com o texto");
        foreach (var r in rooms.Where(r => { var nm = SemAc(r.get_Parameter(BuiltInParameter.ROOM_NAME)?.AsString()); return chBan.Any(k => System.Text.RegularExpressions.Regex.IsMatch(nm, @"\b" + k + @"\b")); })) {
            var nm = r.get_Parameter(BuiltInParameter.ROOM_NAME)?.AsString() ?? "?"; double zr = z + F(1.0);
            Func<XYZ, bool> Dentro = p => { try { return r.IsPointInRoom(new XYZ(p.X, p.Y, zr)); } catch { return false; } };
            var vaso = pecas.FirstOrDefault(fi => { var nmF = NomeEl(fi); var lp = (fi.Location as LocationPoint)?.Point; return lp != null && (nmF.Contains("VASO") || nmF.Contains("BACIA") || nmF.Contains("SANITARIO")) && Dentro(lp); });
            if (vaso == null) avisos.Add(nm + ": vaso não achado — ralo da área seca não colocado");
            else {
                var lp = ((LocationPoint)vaso.Location).Point; var hd = vaso.HandOrientation; XYZ alvo = null;
                foreach (var d0 in new[] { 0.45, -0.45, 0.35, -0.35 }) { var c0 = lp + new XYZ(hd.X, hd.Y, 0).Multiply(F(d0)); if (Dentro(c0)) { alvo = c0; break; } }
                if (alvo == null) avisos.Add(nm + ": sem espaço ao lado do vaso dentro do banheiro — ralo da área seca não colocado"); else Ralo(alvo, nm);
            }
            /* box: piso rebaixado dentro do banheiro, senão chuveiro/ducha */
            var pisoAmb = pisosV.Where(f => Dentro(Centro(f))).Select(f => f.get_BoundingBox(null).Max.Z).DefaultIfEmpty(double.NaN).Max();
            var reb = pisosV.FirstOrDefault(f => Dentro(Centro(f)) && !double.IsNaN(pisoAmb) && f.get_BoundingBox(null).Max.Z < pisoAmb - F(0.01));
            XYZ box = reb != null ? Centro(reb) : null;
            if (box == null) { var ch = pecas.FirstOrDefault(fi => { var nmF = NomeEl(fi); var lp = (fi.Location as LocationPoint)?.Point; return lp != null && (nmF.Contains("CHUVEIRO") || nmF.Contains("DUCHA")) && Dentro(lp); }); if (ch != null) box = ((LocationPoint)ch.Location).Point; }
            if (box == null) avisos.Add(nm + ": box não achado (sem piso rebaixado nem chuveiro) — ralo do box não colocado"); else Ralo(box, nm);
        }
        log.AppendLine(v.Name + ": textos e ralos colocados");
    }
    t.Commit();
}
log.AppendLine("total: " + nTxt + " texto(s), " + nReg + " região(ões) de ralo (10 × 10 cm)");
foreach (var a in avisos) log.AppendLine("⚠ " + a);
return log.ToString();
