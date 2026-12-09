// SKILL EXECUTIVO REVIT — Fase 6: anotações de texto das pranchas, no padrão do projeto de referência
// send_code_to_revit · transactionMode "none"
// O que a referência anota, por prancha, e o que este script gera a partir do modelo:
//   executivo  — respostas D5 e D6 do arquiteto (09/12/2026): rótulos em "VIZZE_TEXTO ARIAL 1,8 CINZA", sem chamada, só quando
//                o elemento existe no desenho — "CASA DE GÁS" (família/ambiente com GÁS), "PROJEÇÃO BEIRAL" (cada telhado),
//                "CASCATA" (só se houver); os cinco textos da frente em "VIZZE_TEXTO ARIAL 1,0 VERMELHO" com chamada, cada um
//                só quando acha o elemento: ligação de água e energia (hidrômetro, padrão/entrada de energia, medidor),
//                numeração predial, caixa de captação, árvore dentro do lote (diâmetro da copa) e acesso externo/laje
//                técnica; o que não achar vai para o relatório.
//                Antes: "PROJEÇÃO COBERTURA" sobre a projeção do telhado; "PROJEÇÃO PERGOLADO" em cada pergolado (checklist:
//                nome da projeção nos pergolados e beirais); X tracejado nos vazios de volumetria (ambientes "VAZIO",
//                "PÉ DIREITO DUPLO", "POÇO") com linha de detalhe tracejada
//   cobertura  — tipo da telha + inclinação ("TELHA METÁLICA  i = 10%") no centro de cada água; "PROJEÇÃO EDIFICAÇÃO"
//   corte      — chamadas com linha de chamada (vermelho) dos elementos cortados: telha, laje, forro, pingadeira, caixa d'água, boiler (nome do
//                tipo); em cada ambiente cortado: "REVEST. <acabamento da parede>" e "PISO <acabamento do piso>"
//   fachada    — chamadas dos materiais de acabamento externo das paredes vistas e do telhado
//   forro      — no meio de cada ambiente, texto COM FUNDO (opaco) com nome do ambiente, altura e tipo do forro
//                (resposta nº 13 + C9 do arquiteto, 09/12/2026): "SALA" / "FORRO= 2,80m" / "<TIPO DO FORRO>". Usa um tipo de
//                texto opaco do tamanho da nota; se não houver, cria "<tipo da nota> FUNDO" (cópia com fundo opaco).
//   tomadas / iluminacao — rótulo SEM linha de chamada, junto do ponto, em "VIZZE_TEXTO ARIAL 1,0 VERMELHO" (pontos
//                especiais como no padrão — resposta C19 do arquiteto, 09/12/2026) nas peças que fogem do padrão: alturas padrão 0,30 / 1,10 / 2,40 m
//                (resposta nº 14 do arquiteto, 09/12/2026; antes 0,30 / 0,70 / 1,10 / 1,40 / 2,20); peça em outra altura
//                ganha a altura em texto ("Tomada h= 90cm"); com Comentários preenchidos também ("Ponto p/ geladeira h= 1,10m");
//                na iluminação, luminária de parede ou prateleira (hospedada em parede ou "ARANDELA", "PAREDE",
//                "PRATELEIRA", "BALIZADOR" no nome) fora das alturas padrão ganha a altura ("ARANDELA h= 1,80m")
//   ar         — planta de ar-condicionado: em cada equipamento, "<BTU> BTU/h · <modelo>" (parâmetros com "BTU" e
//                "Modelo"; senão o tipo); entre cada evaporadora e a condensadora mais próxima, a distância em linha reta
//                ("DIST. EVAP./COND. ≈ 6,40m") — o trajeto real das linhas fica com o projeto do instalador
//   hidro      — planta de hidro e gás: torneiras, pontos de água quente/fria, gás e nichos técnicos com linha de chamada
//                e altura ("TORNEIRA DE PAREDE h= 1,10m"; "ÁGUA QUENTE"/"ÁGUA FRIA" e "PONTO DE GÁS" pelo nome da peça)
//   paginacao  — (resposta nº 4 + C8 do arquiteto, 09/12/2026) símbolo "VIZZE_SÍMBOLO PAGINAÇÃO PISO 2" (ligado à LEGENDA
//                PAGINAÇÃO — o número/tipo da legenda é escolhido à mão) + texto "PISO <acabamento>" logo abaixo; seta
//                "VIZZE_SETA PAGINAÇÃO DE PISO" no início (sem a família, texto "INÍCIO DA PAGINAÇÃO" com chamada); soleira
//                (piso com SOLEIRA no tipo) → contorno com a linha "VIZZE_PROJEÇÃO MAGENTA" + chamada "SOLEIRA DE PEDRA / <material>"
//                ("VIZZE_TEXTO ARIAL 1,8 VERMELHO NEGRITO"). Antes: em cada ambiente, "PISO <acabamento>" no centro e "INÍCIO DA PAGINAÇÃO" com linha de
//                chamada na porta principal (banheiros iniciam na porta — checklist); nota geral "RALOS CONFORME PROJETO
//                HIDROSSANITÁRIO" acima do desenho; nas áreas externas, "CANALETA DE CONCRETO P/ ÁGUA ENTRE REJUNTES"
//                quando o piso externo tiver "CANALETA" no nome do tipo
//   bancada    — vista de montagem da bancada (DET): chamadas das louças/metais (família + tipo + fabricante) e do material
//                da bancada; nota "Medidas livres, não considerado 2cm embutimento." (padrão da referência)
// Fonte dos textos: nome do tipo (sem o prefixo "VIZZE_"/"VZ-"/"Acabamento"), parâmetros "Acabamento do piso/da parede" do
// ambiente, camada de acabamento da parede e Comentários das peças. O que não está no modelo vira aviso, não texto inventado.
// parameters[0] = vistas separadas por ";" ("BANCADAS" = elevações de todas as montagens de bancada)
// parameters[1] = modo (padrão "auto": pelo nome da vista/modelo de vista)
// Chamadas de corte/fachada ficam numa coluna à direita do desenho, escalonadas de 4 mm (à esquerda ficam os níveis).
// parameters[3] = "sem chamadas" (corte): só REVEST./PISO — telha, laje etc. ganham identificador de material (06_anotar_cortes)
// parameters[2] = "refazer" apaga antes os textos do tipo de chamada da skill (vermelho) e os de "FORRO=" nessa vista
// Tipos de texto: chamada = tipo vermelho de ~1,8 mm ("ARIAL 1,8 mm VERMELHO"); nota = preto de ~1,8 mm.
// Uma transação "Skill: textos" (Ctrl+Z desfaz). Não salva.
Func<int, string> P = i => parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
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
var nomes = P(0).Split(';').Select(s => s.Trim()).Where(s => s != "").ToList();
if (nomes.Count == 0) return "ERRO: informe as vistas em parameters[0].";
var modoPedido = P(1) == "" ? "auto" : P(1).ToLower(); bool refazer = P(2).ToLower() == "refazer";
Func<string, string> SemAcento = s => new string((s ?? "").Normalize(System.Text.NormalizationForm.FormD).Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray()).ToUpper();
// tipos de texto
var tiposT = new FilteredElementCollector(document).OfClass(typeof(TextNoteType)).Cast<TextNoteType>().ToList();
Func<TextNoteType, double> Tam = tt => (tt.get_Parameter(BuiltInParameter.TEXT_SIZE)?.AsDouble() ?? 0) * 304.8;
Func<TextNoteType, int> Cor = tt => tt.get_Parameter(BuiltInParameter.LINE_COLOR)?.AsInteger() ?? 0;
Func<TextNoteType, bool> Vermelho = tt => { int c = Cor(tt); return (c & 255) > 120 && ((c >> 8) & 255) < 60 && ((c >> 16) & 255) < 60; };
var tChamada = tiposT.Where(Vermelho).Where(tt => Tam(tt) >= 1.5).OrderBy(tt => Math.Abs(Tam(tt) - 1.8)).FirstOrDefault() ?? tiposT.OrderBy(tt => Math.Abs(Tam(tt) - 1.8)).First();
var tNota = tiposT.Where(tt => !Vermelho(tt) && Tam(tt) >= 1.5).OrderBy(tt => Math.Abs(Tam(tt) - 1.8)).ThenBy(tt => SemAcento(tt.Name).Contains("PRETO") ? 0 : 1).FirstOrDefault() ?? tChamada;
/* pontos especiais de tomadas e iluminação (resposta C19): 1,0 mm vermelho, sem chamada */
var tEsp = AcharNomeVZ(tiposT.Cast<Element>(), NomesVZ("texto_arial_1_0_vermelho", new[] { "VIZZE_TEXTO ARIAL 1,0 VERMELHO" })) as TextNoteType
    ?? tiposT.Where(Vermelho).OrderBy(tt => Math.Abs(Tam(tt) - 1.0)).FirstOrDefault() ?? tChamada;
/* texto do forro com fundo opaco (resposta C9): TEXT_BACKGROUND 0 = opaco */
TextNoteType tFundo = null;
Func<TextNoteType> TipoFundo = () => {
    if (tFundo != null) return tFundo;
    tFundo = tiposT.Where(tt => !Vermelho(tt) && tt.get_Parameter(BuiltInParameter.TEXT_BACKGROUND)?.AsInteger() == 0 && Math.Abs(Tam(tt) - Tam(tNota)) < 0.05).OrderBy(tt => SemAcento(tt.Name).Contains("FUNDO") ? 0 : 1).FirstOrDefault();
    if (tFundo == null) { var nmF = tNota.Name + " FUNDO"; tFundo = new FilteredElementCollector(document).OfClass(typeof(TextNoteType)).Cast<TextNoteType>().FirstOrDefault(tt => tt.Name == nmF);
        if (tFundo == null) { tFundo = tNota.Duplicate(nmF) as TextNoteType; tFundo.get_Parameter(BuiltInParameter.TEXT_BACKGROUND)?.Set(0); } }
    return tFundo;
};
// nome limpo de um tipo: sem prefixo do escritório, sem "Acabamento", em maiúsculas
Func<string, string> Limpo = n => { var s = n ?? ""; s = System.Text.RegularExpressions.Regex.Replace(s, @"^(VIZZE|VZ|CBC)[-_ ]", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    s = System.Text.RegularExpressions.Regex.Replace(s, @"^Acabamento\s+", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase); return s.Trim().ToUpper(); };
Func<string, string> NomeLaje = n => SemAcento(n).Contains("LAJE") ? "LAJE DE CONCRETO ARMADO" : Limpo(n);
Func<View, string> Modo = v => {
    if (modoPedido != "auto") return modoPedido;
    var tn = v.ViewTemplateId != ElementId.InvalidElementId ? SemAcento(document.GetElement(v.ViewTemplateId).Name) : ""; var n = SemAcento(v.Name) + " " + tn;
    if (v.IsAssemblyView && v.ViewType != ViewType.ThreeD && Math.Abs(v.ViewDirection.Z) < 0.1 && document.GetElement(v.AssociatedAssemblyInstanceId) is AssemblyInstance ai && ai.GetMemberIds().Any(i => document.GetElement(i)?.Category?.Id.Value == (long)BuiltInCategory.OST_Casework)) return "bancada";
    if (v.ViewType == ViewType.Section) return "corte";
    if (v.ViewType == ViewType.Elevation && n.Contains("FACHADA")) return "fachada";
    if (n.Contains("AR CONDICIONADO") || n.Contains("AR-CONDICIONADO") || n.Contains("CLIMATIZA")) return "ar";
    if (n.Contains("HIDRO") || n.Contains(" GAS")) return "hidro";
    if (n.Contains("TOMADA") || n.Contains("PONTOS ELETRICOS")) return "tomadas";
    if (n.Contains("ILUMINA") || n.Contains("LUMINOTEC")) return "iluminacao";
    if (n.Contains("PAGINA")) return "paginacao";
    if (v.ViewType == ViewType.CeilingPlan || n.Contains("FORRO")) return "forro";
    if (n.Contains("COBERTURA")) return "cobertura";
    if (n.Contains("EXECUTIVO")) return "executivo";
    return "";
};
var rooms = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_Rooms).WhereElementIsNotElementType().Cast<Autodesk.Revit.DB.Architecture.Room>().Where(r => r.Area > 0).ToList();
Func<Autodesk.Revit.DB.Architecture.Room, string> NomeAmb = r => r.get_Parameter(BuiltInParameter.ROOM_NAME)?.AsString() ?? "";
var pisos = new FilteredElementCollector(document).OfClass(typeof(Floor)).Cast<Floor>().ToList();
var forros = new FilteredElementCollector(document).OfClass(typeof(Ceiling)).Cast<Ceiling>().ToList();
var paredes = new FilteredElementCollector(document).OfClass(typeof(Wall)).Cast<Wall>().ToList();
// elemento de uma lista cuja caixa contém o ponto (em planta), opcionalmente numa faixa de Z
Func<IEnumerable<Element>, XYZ, double, double, Element> Sob = (els, p, z0, z1) => els.FirstOrDefault(e => { var b = e.get_BoundingBox(null); return b != null && p.X >= b.Min.X && p.X <= b.Max.X && p.Y >= b.Min.Y && p.Y <= b.Max.Y && b.Max.Z >= z0 && b.Min.Z <= z1; });
// acabamento do piso/parede de um ambiente: parâmetro do ambiente; senão o piso de acabamento sob ele / a camada de acabamento da parede
Func<Autodesk.Revit.DB.Architecture.Room, string> AcabPiso = r => {
    var s = r.get_Parameter(BuiltInParameter.ROOM_FINISH_FLOOR)?.AsString(); if (!string.IsNullOrWhiteSpace(s)) return s.ToUpper();
    var lp = r.Location as LocationPoint; if (lp == null) return null; var b = r.get_BoundingBox(null);
    var f = Sob(pisos.Where(x => !SemAcento(document.GetElement(x.GetTypeId())?.Name).Contains("LAJE")), lp.Point, b.Min.Z - F(0.3), b.Min.Z + F(0.3));
    return f == null ? null : Limpo(document.GetElement(f.GetTypeId()).Name);
};
Func<Autodesk.Revit.DB.Architecture.Room, string> AcabParede = r => {
    var s = r.get_Parameter(BuiltInParameter.ROOM_FINISH_WALL)?.AsString(); if (!string.IsNullOrWhiteSpace(s)) return s.ToUpper();
    var segs = r.GetBoundarySegments(new SpatialElementBoundaryOptions()); if (segs == null) return null;
    foreach (var lp in segs) foreach (var sg in lp) { var w = document.GetElement(sg.ElementId) as Wall; var cs = w?.WallType.GetCompoundStructure(); if (cs == null) continue;
        var cam = cs.GetLayers(); if (cam.Count < 2) continue;
        foreach (var c in new[] { cam.First(), cam.Last() }) if (c.Function == MaterialFunctionAssignment.Finish1 || c.Function == MaterialFunctionAssignment.Finish2) { var m = document.GetElement(c.MaterialId) as Material; if (m != null) return Limpo(m.Name); } }
    return null;
};

using (var t = new Transaction(document, "Skill: textos")) {
    t.Start();
    // "BANCADAS" = todas as elevações das montagens de bancada (os nomes das vistas de montagem se repetem)
    var todasV = new FilteredElementCollector(document).OfClass(typeof(View)).Cast<View>().Where(v => !v.IsTemplate).ToList();
    var alvosV = new List<Tuple<string, View>>();
    foreach (var nm in nomes) {
        if (nm.ToUpper() == "BANCADAS") { foreach (var v in todasV.Where(x => x.IsAssemblyView && Modo(x) == "bancada")) alvosV.Add(Tuple.Create((document.GetElement(v.AssociatedAssemblyInstanceId) as AssemblyInstance)?.AssemblyTypeName + " / " + v.Name, v)); }
        else alvosV.Add(Tuple.Create(nm, todasV.FirstOrDefault(v => v.Name == nm)));
    }
    foreach (var alvoV in alvosV) {
        var nome = alvoV.Item1; var vista = alvoV.Item2;
        if (vista == null) { log.AppendLine(nome + ": vista não encontrada"); continue; }
        var modo = Modo(vista); if (modo == "") { log.AppendLine(nome + ": modo não reconhecido (informe em parameters[1])"); continue; }
        double esc = vista.Scale; Func<double, double> Pap = mm => F(mm / 1000.0 * esc);   // mm no papel → pés no modelo
        var existentes = new FilteredElementCollector(document, vista.Id).OfClass(typeof(TextNote)).Cast<TextNote>().Where(x => x.GetTypeId() == tChamada.Id || (modo == "executivo" && (x.Text.StartsWith("CASA DE GÁS") || x.Text.StartsWith("CASCATA") || x.Text.StartsWith("LOCAL P/") || x.Text.StartsWith("CAIXA DE CAPTAÇÃO") || x.Text.StartsWith("ÁRVORE DENTRO") || x.Text.StartsWith("ACESSO EXTERNO"))) || ((modo == "tomadas" || modo == "iluminacao") && x.GetTypeId() == tEsp.Id && !System.Text.RegularExpressions.Regex.IsMatch(x.Text.Trim(), @"^\d{1,3}(\s*,\s*\d{1,3})*$")) || x.Text.StartsWith("FORRO=") || (modo == "forro" && x.Text.Contains("FORRO= ")) || x.Text.StartsWith("PROJEÇÃO ") || x.Text.StartsWith("Medidas livres")
            || (modo == "paginacao" && (x.Text.StartsWith("PISO ") || x.Text.StartsWith("SOLEIRA DE PEDRA") || x.Text.StartsWith("RALOS CONFORME") || x.Text.StartsWith("ÁREAS EXTERNAS: CANALETA")))
            || (modo == "corte" && x.GetTypeId() == tNota.Id && (x.Text.StartsWith("REVEST. ") || x.Text.StartsWith("PISO "))) || (modo == "cobertura" && x.GetTypeId() == tNota.Id && x.Text.Contains("i = "))).ToList();
        if (existentes.Count > 0) { if (refazer) document.Delete(existentes.Select(x => x.Id).ToList()); else { log.AppendLine(nome + " [" + modo + "]: já tem " + existentes.Count + " anotações da skill — pulada (use \"refazer\")"); continue; } }
        int n = 0; var avisos = new List<string>();
        var optE = new TextNoteOptions(tChamada.Id) { HorizontalAlignment = HorizontalTextAlignment.Left };
        var optC = new TextNoteOptions(tNota.Id) { HorizontalAlignment = HorizontalTextAlignment.Center };
        var optEsp = new TextNoteOptions(tEsp.Id) { HorizontalAlignment = HorizontalTextAlignment.Center };
        // texto com linha de chamada até o ponto "alvo"
        Action<string, XYZ, XYZ> Chamada = (txt, pos, alvo) => { try { var tn = TextNote.Create(document, vista.Id, pos, txt, optE); var ld = tn.AddLeader(TextNoteLeaderTypes.TNLT_STRAIGHT_L); ld.End = alvo; n++; } catch (Exception ex) { avisos.Add("\"" + txt + "\": " + ex.Message); } };
        Action<string, XYZ, TextNoteOptions> Texto = (txt, pos, op) => { try { TextNote.Create(document, vista.Id, pos, txt, op); n++; } catch (Exception ex) { avisos.Add("\"" + txt + "\": " + ex.Message); } };
        var nivel = (vista as ViewPlan)?.GenLevel; double z = nivel != null ? nivel.Elevation : 0;
        var noNivel = rooms.Where(r => nivel != null && r.LevelId == nivel.Id).ToList();

        if (modo == "executivo" || modo == "cobertura") {
            var tel = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_Roofs).WhereElementIsNotElementType().ToElements();
            var casa = paredes.Where(w => { var b = w.get_BoundingBox(null); return b != null && b.Max.Z - b.Min.Z > F(3.0); }).Select(w => w.get_BoundingBox(null)).ToList();
            if (modo == "executivo") {
                /* resposta D6: rótulos só quando existem no desenho (casa de gás e beiral sempre há; cascata só se houver) */
                var tRot = AcharNomeVZ(tiposT.Cast<Element>(), NomesVZ("texto_arial_1_8_cinza", new[] { "VIZZE_TEXTO ARIAL 1,8 CINZA", "ARIAL 1,8mm PRETO" })) as TextNoteType ?? tNota;
                var optR = new TextNoteOptions(tRot.Id) { HorizontalAlignment = HorizontalTextAlignment.Left, VerticalAlignment = VerticalTextAlignment.Top };
                foreach (var r in tel) { var b = r.get_BoundingBox(null); if (b == null) continue;
                    Texto("PROJEÇÃO BEIRAL", new XYZ(b.Min.X + Pap(2), b.Max.Y - Pap(1.5), z), optR); }
                if (tel.Count == 0) avisos.Add("⚠ sem telhado: \"PROJEÇÃO BEIRAL\" não colocada (o arquiteto diz que todo projeto tem beiral)");
                Func<Element, string> NomeEl = el => { var tp = document.GetElement(el.GetTypeId()) as ElementType; return SemAcento(((tp as FamilySymbol)?.FamilyName ?? "") + " " + (tp?.Name ?? "") + " " + (el.Name ?? "")); };
                var visV = new FilteredElementCollector(document, vista.Id).WhereElementIsNotElementType().Where(el => el.Category != null && el.Category.CategoryType == CategoryType.Model && !(el is Wall) && !(el is Floor) && el.get_BoundingBox(null) != null).ToList();
                Func<string[], Element> Achar = chs => visV.FirstOrDefault(el => { var nm = NomeEl(el); return chs.Any(c => nm.Contains(c)); });
                Func<Element, XYZ> Centro = el => { var b = el.get_BoundingBox(null); return new XYZ((b.Min.X + b.Max.X) / 2, (b.Min.Y + b.Max.Y) / 2, z); };
                bool terreoV = nivel != null && !rooms.Any(rr => rr.Level != null && rr.Level.Elevation < nivel.Elevation - F(1.0));
                var gas = Achar(new[] { "CASA DE GAS", "ABRIGO DE GAS", "CENTRAL DE GAS" });
                var gasR = gas == null ? noNivel.FirstOrDefault(rr => SemAcento(NomeAmb(rr)).Contains("GAS")) : null;
                if (gas != null) Texto("CASA DE GÁS", Centro(gas), optR); else if (gasR != null) Texto("CASA DE GÁS", ((LocationPoint)gasR.Location).Point, optR);
                else if (terreoV) avisos.Add("⚠ casa de gás não achada no desenho (o arquiteto diz que todo projeto tem): rótulo não colocado");
                var casc = Achar(new[] { "CASCATA" }); if (casc != null) Texto("CASCATA", Centro(casc), optR);
                /* resposta D5: os cinco textos vermelhos com chamada da frente — só onde há o elemento */
                var optV = new TextNoteOptions(tEsp.Id) { HorizontalAlignment = HorizontalTextAlignment.Center, VerticalAlignment = VerticalTextAlignment.Top };
                Action<string, Element> ChamV = (txt, el) => { var c0 = Centro(el); try { var tn = TextNote.Create(document, vista.Id, c0 + new XYZ(Pap(12), Pap(10), 0), txt, optV); var ld = tn.AddLeader(TextNoteLeaderTypes.TNLT_STRAIGHT_L); ld.End = c0; n++; } catch (Exception ex) { avisos.Add("\"" + txt + "\": " + ex.Message); } };
                var frente = new[] {
                    Tuple.Create("LOCAL P/ LIGAÇÃO E ABASTECIMENTO DE ÁGUA E ENERGIA ELÉTRICA", new[] { "HIDROMETRO", "PADRAO DE ENERGIA", "PADRAO ENERGIA", "ENTRADA DE ENERGIA", "MEDIDOR" }),
                    Tuple.Create("LOCAL P/ NUMERAÇÃO PREDIAL", new[] { "NUMERACAO PREDIAL", "NUMERO PREDIAL", "NUMERACAO" }),
                    Tuple.Create("CAIXA DE CAPTAÇÃO", new[] { "CAIXA DE CAPTACAO", "CAPTACAO" }),
                    Tuple.Create("ÁRVORE", new[] { "ARVORE" }),
                    Tuple.Create("ACESSO EXTERNO / LAJE TÉCNICA", new[] { "LAJE TECNICA", "ACESSO TECNICO", "ACESSO EXTERNO" }) };
                foreach (var fr in frente.Where(q => terreoV)) {
                    var el = fr.Item1 == "ÁRVORE" ? (visV.FirstOrDefault(x => x.Category.Id.Value == (long)BuiltInCategory.OST_Planting) ?? Achar(fr.Item2)) : Achar(fr.Item2);
                    if (el == null) { avisos.Add("texto da frente não colocado (elemento não achado no desenho): " + fr.Item1); continue; }
                    var txt = fr.Item1;
                    if (fr.Item1 == "ÁRVORE") { var b = el.get_BoundingBox(null); txt = "ÁRVORE DENTRO DO LOTE / DIAM. DA COPA " + Math.Round(Math.Max(b.Max.X - b.Min.X, b.Max.Y - b.Min.Y) * 30.48) + "CM"; }
                    ChamV(txt, el);
                }
                // pergolados: qualquer elemento com "PERGOL" na família ou no tipo
                foreach (var bc in new[] { BuiltInCategory.OST_GenericModel, BuiltInCategory.OST_StructuralFraming, BuiltInCategory.OST_Roofs, BuiltInCategory.OST_SpecialityEquipment, BuiltInCategory.OST_Site })
                    foreach (var el in new FilteredElementCollector(document).OfCategory(bc).WhereElementIsNotElementType()) {
                        var tp = document.GetElement(el.GetTypeId()) as ElementType; var nmP = SemAcento(((tp as FamilySymbol)?.FamilyName ?? "") + " " + (tp?.Name ?? ""));
                        if (!nmP.Contains("PERGOL")) continue; var b = el.get_BoundingBox(null); if (b == null) continue;
                        Texto("PROJEÇÃO PERGOLADO", new XYZ((b.Min.X + b.Max.X) / 2, (b.Min.Y + b.Max.Y) / 2, z), optC); }
                // vazios de volumetria (pé-direito duplo, poço): X em linha tracejada sobre o ambiente
                var estiloTr = new FilteredElementCollector(document).OfClass(typeof(GraphicsStyle)).Cast<GraphicsStyle>()
                    .Where(gs => gs.GraphicsStyleCategory != null && gs.GraphicsStyleCategory.Parent != null && gs.GraphicsStyleCategory.Parent.Id.Value == (long)BuiltInCategory.OST_Lines)
                    .OrderBy(gs => { var nn = SemAcento(gs.Name); return nn.Contains("TRACEJ") ? 0 : nn.Contains("OCULT") || nn.Contains("HIDDEN") || nn.Contains("DASH") ? 1 : 9; }).FirstOrDefault();
                foreach (var r in rooms.Where(x => { var nn = SemAcento(NomeAmb(x)); return nn.Contains("VAZIO") || nn.Contains("PE DIREITO DUPLO") || nn.Contains("PE-DIREITO DUPLO") || nn.Contains("POCO"); })) {
                    if (nivel == null || r.Level == null || r.Level.Elevation > nivel.Elevation + F(0.5)) continue;   // vazio aparece no pavimento dele e nos de cima
                    var b = r.get_BoundingBox(null); if (b == null) continue;
                    foreach (var ln in new[] { Line.CreateBound(new XYZ(b.Min.X, b.Min.Y, z), new XYZ(b.Max.X, b.Max.Y, z)), Line.CreateBound(new XYZ(b.Min.X, b.Max.Y, z), new XYZ(b.Max.X, b.Min.Y, z)) }) {
                        try { var dc = document.Create.NewDetailCurve(vista, ln); if (estiloTr != null) dc.LineStyle = estiloTr; n++; } catch (Exception ex) { avisos.Add("X do vazio " + NomeAmb(r) + ": " + ex.Message); } }
                    if (estiloTr == null || !SemAcento(estiloTr.Name).Contains("TRACEJ")) avisos.Add("X do vazio " + NomeAmb(r) + ": sem estilo de linha \"tracejado\" no modelo — confira o estilo");
                }
            } else {
                foreach (var r in tel) { var b = r.get_BoundingBox(null); if (b == null) continue;
                    var fp = r as FootPrintRoof; string incl = "";
                    if (fp != null) { foreach (ModelCurve mc in fp.GetProfiles().get_Item(0)) { if (fp.get_DefinesSlope(mc)) { var sl = fp.get_SlopeAngle(mc); incl = "  i = " + Math.Round(sl * 100) + "%"; break; } } }
                    Texto(Limpo(document.GetElement(r.GetTypeId()).Name) + incl, new XYZ((b.Min.X + b.Max.X) / 2, (b.Min.Y + b.Max.Y) / 2, b.Max.Z), optC); }
                if (casa.Count > 0) { double x0 = casa.Min(b => b.Min.X), x1 = casa.Max(b => b.Max.X), y1 = casa.Max(b => b.Max.Y);
                    Texto("PROJEÇÃO EDIFICAÇÃO", new XYZ((x0 + x1) / 2, y1 - Pap(1.5), z), optC); }
            }
        }
        else if (modo == "forro") {
            foreach (var r in noNivel) {
                var lp = r.Location as LocationPoint; if (lp == null) continue; var b = r.get_BoundingBox(null);
                var c = Sob(forros.Cast<Element>(), lp.Point, b.Min.Z + F(1.0), b.Max.Z + F(1.0));
                if (c == null) { avisos.Add(NomeAmb(r) + ": sem forro"); continue; }
                double h = (c.get_BoundingBox(null).Min.Z - b.Min.Z) * 0.3048;
                /* resposta nº 13 + C9: nome, altura e tipo do forro, com fundo */
                var tf = TipoFundo(); var optF = new TextNoteOptions(tf.Id) { HorizontalAlignment = HorizontalTextAlignment.Center };
                Texto(NomeAmb(r).ToUpper() + "\r" + "FORRO= " + h.ToString("0.00", new System.Globalization.CultureInfo("pt-BR")) + "m" + "\r" + Limpo(document.GetElement(c.GetTypeId())?.Name).ToUpper(), new XYZ(lp.Point.X, lp.Point.Y, z), optF);
            }
        }
        else if (modo == "tomadas" || modo == "iluminacao") {
            var cats = modo == "tomadas" ? new[] { BuiltInCategory.OST_ElectricalFixtures, BuiltInCategory.OST_LightingDevices, BuiltInCategory.OST_ElectricalEquipment } : new[] { BuiltInCategory.OST_LightingFixtures };
            var padrao = new[] { 0.30, 1.10, 2.40 }; var jaRot = new HashSet<string>();
            foreach (var c in cats) foreach (var fi in new FilteredElementCollector(document, vista.Id).OfCategory(c).WhereElementIsNotElementType().OfType<FamilyInstance>()) {
                var lp = fi.Location as LocationPoint; if (lp == null) continue;
                var com = fi.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString(); if (string.IsNullOrWhiteSpace(com)) com = fi.Symbol.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_COMMENTS)?.AsString();
                /* luminária: Comentários só com número = número do comando (resposta C1), escrito pelo 06_circuitos.cs */
                if (modo == "iluminacao" && com != null && System.Text.RegularExpressions.Regex.IsMatch(com.Trim(), @"^\d{1,3}$")) com = null;
                // altura real do ponto sobre o nível (o parâmetro de elevação de família hospedada em face vem 0)
                double h = nivel != null ? Math.Round((lp.Point.Z - nivel.Elevation) * 0.3048, 2) : -1;
                var chave = Math.Round(lp.Point.X, 2) + "|" + Math.Round(lp.Point.Y, 2); if (!jaRot.Add(chave)) continue;   // tomada dupla: um rótulo só
                bool foraPadrao = modo == "tomadas" && h >= 0 && !padrao.Any(pd => Math.Abs(pd - h) < 0.02);
                // iluminação: luminária de parede ou prateleira sempre leva a altura (checklist)
                string nmLum = SemAcento(fi.Symbol.FamilyName + " " + fi.Symbol.Name);
                bool deParede = modo == "iluminacao" && h > 0.05 && (fi.Host is Wall || nmLum.Contains("ARANDELA") || nmLum.Contains("PAREDE") || nmLum.Contains("PRATELEIRA") || nmLum.Contains("BALIZADOR"));
                if (deParede && !padrao.Any(pd => Math.Abs(pd - h) < 0.02)) foraPadrao = true;
                if (string.IsNullOrWhiteSpace(com) && !foraPadrao) continue;
                string hTxt = h < 0 ? "" : (h < 1.0 ? Math.Round(h * 100) + "cm" : h.ToString("0.00", new System.Globalization.CultureInfo("pt-BR")) + "m");
                string txt = !string.IsNullOrWhiteSpace(com) ? com.Trim() + ((modo == "tomadas" || deParede) && hTxt != "" && !com.Contains("h=") ? " h= " + hTxt : "")
                    : deParede ? Limpo(fi.Symbol.Name) + " h= " + hTxt : "Tomada h= " + hTxt;
                var f = new XYZ(fi.FacingOrientation.X, fi.FacingOrientation.Y, 0); if (f.GetLength() < 0.5) f = XYZ.BasisY; f = f.Normalize();
                /* resposta C19: como no padrão — texto 1,0 mm vermelho, sem chamada, junto do ponto */
                var pos = lp.Point + f.Multiply(Pap(4)); Texto(txt, new XYZ(pos.X, pos.Y, z), optEsp);
            }
            if (n == 0) avisos.Add("nenhuma peça fora do padrão ou com Comentários — nada a anotar");
        }
        else if (modo == "paginacao") {
            Phase faseP = null; try { faseP = document.GetElement(vista.get_Parameter(BuiltInParameter.VIEW_PHASE).AsElementId()) as Phase; } catch { }
            var portas = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_Doors).WhereElementIsNotElementType().Cast<FamilyInstance>().ToList();
            Func<FamilyInstance, double> LargP = fi => { var p = fi.Symbol.get_Parameter(BuiltInParameter.DOOR_WIDTH) ?? fi.Symbol.get_Parameter(BuiltInParameter.FAMILY_WIDTH_PARAM); return p != null && p.HasValue ? p.AsDouble() : 0; };
            /* resposta nº 4 + C8: símbolo + legenda + texto; seta de início; soleira magenta */
            var simbs = new FilteredElementCollector(document).OfClass(typeof(FamilySymbol)).Cast<FamilySymbol>().ToList();
            var simbPiso = AcharNomeVZ(simbs.Cast<Element>(), NomesVZ("simbolo_paginacao_piso", new[] { "VIZZE_SÍMBOLO PAGINAÇÃO PISO 2" })) as FamilySymbol;
            var seta = AcharNomeVZ(simbs.Cast<Element>(), NomesVZ("seta_paginacao", new[] { "VIZZE_SETA PAGINAÇÃO DE PISO", "VIZZE_PAGINAÇÃO DE PISO" })) as FamilySymbol;
            if (simbPiso == null) avisos.Add("símbolo \"VIZZE_SÍMBOLO PAGINAÇÃO PISO 2\" não carregado — só o texto");
            if (seta == null) avisos.Add("seta \"VIZZE_SETA PAGINAÇÃO DE PISO\" não carregada — início da paginação em texto");
            if (simbPiso != null && !simbPiso.IsActive) simbPiso.Activate(); if (seta != null && !seta.IsActive) seta.Activate();
            var velhosSimb = new FilteredElementCollector(document, vista.Id).OfClass(typeof(FamilyInstance)).Cast<FamilyInstance>().Where(fi => (simbPiso != null && fi.Symbol.Id == simbPiso.Id) || (seta != null && fi.Symbol.Id == seta.Id)).Select(fi => fi.Id).ToList();
            if (velhosSimb.Count > 0) { if (refazer) document.Delete(velhosSimb); else avisos.Add("símbolos de paginação já existentes mantidos: " + velhosSimb.Count); }
            bool porSimb = velhosSimb.Count == 0 || refazer;
            foreach (var r in noNivel) {
                var lp = r.Location as LocationPoint; if (lp == null) continue;
                var piso = AcabPiso(r);
                if (simbPiso != null && porSimb) { try { document.Create.NewFamilyInstance(new XYZ(lp.Point.X, lp.Point.Y + Pap(4), z), simbPiso, vista); n++; } catch (Exception ex) { avisos.Add(NomeAmb(r) + ": símbolo — " + ex.Message); } }
                if (piso != null) Texto("PISO " + piso, new XYZ(lp.Point.X, lp.Point.Y - Pap(4), z), optC); else avisos.Add(NomeAmb(r) + ": sem acabamento de piso");
                // porta principal: a mais larga que dá para o ambiente
                var dele = portas.Where(fi => { try { var a = faseP != null ? fi.get_FromRoom(faseP) : fi.FromRoom; var b = faseP != null ? fi.get_ToRoom(faseP) : fi.ToRoom; return (a != null && a.Id == r.Id) || (b != null && b.Id == r.Id); } catch { return false; } })
                    .OrderByDescending(LargP).FirstOrDefault();
                if (dele == null) continue;
                var pp = (dele.Location as LocationPoint)?.Point; if (pp == null) continue;
                // ponto alvo: 30 cm para dentro do ambiente a partir da porta
                var dirIn = new XYZ(lp.Point.X - pp.X, lp.Point.Y - pp.Y, 0); if (dirIn.GetLength() < 1e-6) continue; dirIn = dirIn.Normalize();
                var alvo = new XYZ(pp.X, pp.Y, z) + dirIn.Multiply(F(0.30));
                if (seta != null) { if (porSimb) try { document.Create.NewFamilyInstance(alvo, seta, vista); n++; } catch (Exception ex) { avisos.Add(NomeAmb(r) + ": seta — " + ex.Message); } }
                else Chamada("INÍCIO DA PAGINAÇÃO", alvo + dirIn.Multiply(Pap(10)) + new XYZ(Pap(3), 0, 0), alvo);
            }
            /* soleiras: contorno magenta + chamada "SOLEIRA DE PEDRA / <material>" */
            var estilos = new FilteredElementCollector(document).OfClass(typeof(GraphicsStyle)).Cast<GraphicsStyle>().Where(gs => gs.GraphicsStyleCategory?.Parent != null && gs.GraphicsStyleCategory.Parent.Id.Value == (long)BuiltInCategory.OST_Lines).ToList();
            var magenta = AcharNomeVZ(estilos.Cast<Element>(), NomesVZ("linha_projecao_magenta", new[] { "VIZZE_PROJEÇÃO MAGENTA" })) as GraphicsStyle;
            var tSol = AcharNomeVZ(tiposT.Cast<Element>(), NomesVZ("texto_arial_1_8_vermelho_negrito", new[] { "VIZZE_TEXTO ARIAL 1,8 VERMELHO NEGRITO", "ARIAL 1,8 mm VERMELHO" })) as TextNoteType ?? tChamada;
            var soleiras = new FilteredElementCollector(document, vista.Id).OfCategory(BuiltInCategory.OST_Floors).WhereElementIsNotElementType().Where(f => SemAcento(document.GetElement(f.GetTypeId())?.Name).Contains("SOLEIRA")).ToList();
            if (soleiras.Count > 0 && magenta == null) avisos.Add("estilo de linha \"VIZZE_PROJEÇÃO MAGENTA\" não encontrado — soleira só com a chamada");
            if (refazer && magenta != null) {
                var velhasM = new FilteredElementCollector(document, vista.Id).OfClass(typeof(CurveElement)).Cast<CurveElement>().Where(ce => ce.LineStyle != null && ce.LineStyle.Id == magenta.Id && soleiras.Any(so => { var b0 = so.get_BoundingBox(null); var cb = ce.GeometryCurve; if (b0 == null || cb == null) return false; var m = cb.Evaluate(0.5, true); return m.X >= b0.Min.X - F(0.01) && m.X <= b0.Max.X + F(0.01) && m.Y >= b0.Min.Y - F(0.01) && m.Y <= b0.Max.Y + F(0.01); })).Select(ce => ce.Id).ToList();
                if (velhasM.Count > 0) document.Delete(velhasM);
            }
            foreach (var so in soleiras) {
                var bs = so.get_BoundingBox(null); if (bs == null) continue;
                var tpS = document.GetElement(so.GetTypeId()) as HostObjAttributes; string matS = null;
                try { var cs = tpS?.GetCompoundStructure(); if (cs != null && cs.LayerCount > 0) matS = (document.GetElement(cs.GetMaterialId(0)) as Material)?.Name; } catch { }
                matS = Limpo(matS ?? tpS?.Name ?? "");
                if (magenta != null) {
                    var c0 = new XYZ(bs.Min.X, bs.Min.Y, z); var c1 = new XYZ(bs.Max.X, bs.Min.Y, z); var c2 = new XYZ(bs.Max.X, bs.Max.Y, z); var c3 = new XYZ(bs.Min.X, bs.Max.Y, z);
                    foreach (var ln in new[] { Line.CreateBound(c0, c1), Line.CreateBound(c1, c2), Line.CreateBound(c2, c3), Line.CreateBound(c3, c0) }) { try { var dc = document.Create.NewDetailCurve(vista, ln); dc.LineStyle = magenta; } catch { } }
                }
                var cen = new XYZ((bs.Min.X + bs.Max.X) / 2, (bs.Min.Y + bs.Max.Y) / 2, z);
                try { var tn = TextNote.Create(document, vista.Id, cen + new XYZ(Pap(12), Pap(8), 0), "SOLEIRA DE PEDRA / " + matS, new TextNoteOptions(tSol.Id) { HorizontalAlignment = HorizontalTextAlignment.Left }); var ld = tn.AddLeader(TextNoteLeaderTypes.TNLT_STRAIGHT_L); ld.End = cen; n++; }
                catch (Exception ex) { avisos.Add("soleira: " + ex.Message); }
            }
            // nota geral acima do desenho
            var bbs = noNivel.Select(r => r.get_BoundingBox(null)).Where(b => b != null).ToList();
            if (bbs.Count > 0) {
                double xm = (bbs.Min(b => b.Min.X) + bbs.Max(b => b.Max.X)) / 2, yt = bbs.Max(b => b.Max.Y) + Pap(12);
                Texto("RALOS CONFORME PROJETO HIDROSSANITÁRIO (TIPO DE RALO POR AMBIENTE)", new XYZ(xm, yt, z), optC);
                if (pisos.Any(f => SemAcento(document.GetElement(f.GetTypeId())?.Name).Contains("CANALETA")))
                    Texto("ÁREAS EXTERNAS: CANALETA DE CONCRETO P/ DESCIDA DE ÁGUA ENTRE REJUNTES (VER INDICAÇÃO)", new XYZ(xm, yt - Pap(5), z), optC);
            }
        }
        else if (modo == "ar") {
            var eqs = new FilteredElementCollector(document, vista.Id).OfCategory(BuiltInCategory.OST_MechanicalEquipment).WhereElementIsNotElementType().OfType<FamilyInstance>().ToList();
            Func<FamilyInstance, string, string> ParNome = (fi, chave) => { foreach (Parameter pp in fi.Parameters) if (pp.Definition != null && SemAcento(pp.Definition.Name).Contains(chave) && pp.HasValue) { var v = pp.StorageType == StorageType.String ? pp.AsString() : pp.AsValueString(); if (!string.IsNullOrWhiteSpace(v)) return v; }
                foreach (Parameter pp in fi.Symbol.Parameters) if (pp.Definition != null && SemAcento(pp.Definition.Name).Contains(chave) && pp.HasValue) { var v = pp.StorageType == StorageType.String ? pp.AsString() : pp.AsValueString(); if (!string.IsNullOrWhiteSpace(v)) return v; } return null; };
            Func<FamilyInstance, bool> EhCond = fi => SemAcento(fi.Symbol.FamilyName + " " + fi.Symbol.Name).Contains("CONDENSADORA");
            foreach (var fi in eqs) {
                var lp = fi.Location as LocationPoint; if (lp == null) continue;
                var btu = ParNome(fi, "BTU"); var mod = ParNome(fi, "MODELO") ?? Limpo(fi.Symbol.Name);
                if (btu == null && !EhCond(fi)) avisos.Add(Limpo(fi.Symbol.Name) + " [" + fi.Id.Value + "]: sem parâmetro de BTU");
                string txt = (btu != null ? btu.Replace("BTU/h", "").Replace("BTU", "").Trim() + " BTU/h · " : "") + mod.ToUpper();
                Chamada(txt, new XYZ(lp.Point.X + Pap(8), lp.Point.Y + Pap(8), z), new XYZ(lp.Point.X, lp.Point.Y, z));
            }
            var conds = eqs.Where(EhCond).ToList(); var evaps = eqs.Where(fi => !EhCond(fi)).ToList();
            if (conds.Count > 0) foreach (var ev in evaps) {
                var pe = (ev.Location as LocationPoint)?.Point; if (pe == null) continue;
                var cd = conds.OrderBy(c => ((LocationPoint)c.Location).Point.DistanceTo(pe)).First(); var pc = ((LocationPoint)cd.Location).Point;
                double dist = pc.DistanceTo(pe) * 0.3048; var meio = (pe + pc) / 2;
                Texto("DIST. EVAP./COND. ≈ " + dist.ToString("0.00", new System.Globalization.CultureInfo("pt-BR")) + "m", new XYZ(meio.X, meio.Y, z), optC);
            }
            else if (evaps.Count > 0) avisos.Add("nenhuma condensadora (\"CONDENSADORA\" no nome) nesta planta: distâncias não anotadas");
            if (eqs.Count == 0) avisos.Add("nenhum equipamento de ar-condicionado nesta vista");
        }
        else if (modo == "hidro") {
            int nH = 0; var jaH = new HashSet<string>();
            foreach (var bc in new[] { BuiltInCategory.OST_PlumbingFixtures, BuiltInCategory.OST_PipeAccessory, BuiltInCategory.OST_MechanicalEquipment, BuiltInCategory.OST_GenericModel })
            foreach (var fi in new FilteredElementCollector(document, vista.Id).OfCategory(bc).WhereElementIsNotElementType().OfType<FamilyInstance>()) {
                var nmH = SemAcento(fi.Symbol.FamilyName + " " + fi.Symbol.Name);
                if (bc == BuiltInCategory.OST_MechanicalEquipment || bc == BuiltInCategory.OST_GenericModel) { if (!nmH.Contains("GAS") && !nmH.Contains("NICHO")) continue; }
                var lp = fi.Location as LocationPoint; if (lp == null) continue;
                var chave = Math.Round(lp.Point.X, 2) + "|" + Math.Round(lp.Point.Y, 2); if (!jaH.Add(chave)) continue;
                double h = nivel != null ? Math.Round((lp.Point.Z - nivel.Elevation) * 0.3048, 2) : -1;
                string hTxt = h > 0.05 ? " h= " + (h < 1.0 ? Math.Round(h * 100) + "cm" : h.ToString("0.00", new System.Globalization.CultureInfo("pt-BR")) + "m") : "";
                string rot = nmH.Contains("GAS") ? "PONTO DE GÁS" : nmH.Contains("QUENTE") ? "ÁGUA QUENTE" : nmH.Contains("FRIA") ? "ÁGUA FRIA" : Limpo(fi.Symbol.Name);
                var com = fi.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString(); if (!string.IsNullOrWhiteSpace(com)) rot = com.Trim();
                var f = new XYZ(fi.FacingOrientation.X, fi.FacingOrientation.Y, 0); if (f.GetLength() < 0.5) f = XYZ.BasisY; f = f.Normalize();
                var pos = lp.Point + f.Multiply(Pap(9)) + new XYZ(Pap(2), 0, 0); Chamada(rot + hTxt, new XYZ(pos.X, pos.Y, z), new XYZ(lp.Point.X, lp.Point.Y, z)); nH++;
            }
            if (nH == 0) avisos.Add("nenhum ponto hidráulico ou de gás nesta vista");
        }
        else if (modo == "corte" || modo == "fachada") {
            var vs = vista as ViewSection; var dirH = vista.RightDirection; var dirV = vista.ViewDirection;
            var orig = vs != null ? vs.CropBox.Transform.Origin : (vista.Origin ?? vista.CropBox.Transform.Origin); double prof = orig.DotProduct(dirV);
            Func<XYZ, XYZ> NoPlano = p => p - dirV.Multiply(p.DotProduct(dirV) - prof);
            var visiveis = new Func<BuiltInCategory, List<Element>>(c => new FilteredElementCollector(document, vista.Id).OfCategory(c).WhereElementIsNotElementType().ToList());
            var paredesV = visiveis(BuiltInCategory.OST_Walls);
            if (paredesV.Count == 0) { log.AppendLine(nome + ": sem paredes visíveis"); continue; }
            double hMin = paredesV.Select(w => w.get_BoundingBox(null)).Where(b => b != null).Min(b => Math.Min(b.Min.DotProduct(dirH), b.Max.DotProduct(dirH)));
            // coluna de chamadas à DIREITA do desenho (à esquerda ficam as cabeças de nível), 12 mm no papel além das paredes
            double hMax = paredesV.Select(w => w.get_BoundingBox(null)).Where(b => b != null).Max(b => Math.Max(b.Min.DotProduct(dirH), b.Max.DotProduct(dirH)));
            double xTxt = hMax + Pap(12);
            // chamadas: (texto, ponto-alvo) — elementos horizontais cortados/vistos
            var alvos = new List<Tuple<string, XYZ>>();
            Func<Element, XYZ> Centro = e => { var b = e.get_BoundingBox(null); return b == null ? null : NoPlano((b.Min + b.Max) / 2); };
            foreach (var r in visiveis(BuiltInCategory.OST_Roofs)) { var c = Centro(r); if (c != null) alvos.Add(Tuple.Create(Limpo(document.GetElement(r.GetTypeId()).Name), c)); }
            foreach (var f in visiveis(BuiltInCategory.OST_Floors).Where(x => SemAcento(document.GetElement(x.GetTypeId())?.Name).Contains("LAJE"))) { var c = Centro(f); if (c != null) alvos.Add(Tuple.Create(NomeLaje(document.GetElement(f.GetTypeId()).Name), c)); }
            if (modo == "corte") foreach (var c0 in visiveis(BuiltInCategory.OST_Ceilings)) { var c = Centro(c0); if (c != null) alvos.Add(Tuple.Create(Limpo(document.GetElement(c0.GetTypeId()).Name), c)); }
            foreach (var g in visiveis(BuiltInCategory.OST_GenericModel).Concat(visiveis(BuiltInCategory.OST_Gutter)).Concat(visiveis(BuiltInCategory.OST_Fascia)).Concat(visiveis(BuiltInCategory.OST_Cornices))) {   // + molduras de parede (pingadeira)
                var nm = SemAcento(document.GetElement(g.GetTypeId())?.Name + " " + (g as FamilyInstance)?.Symbol.FamilyName);
                if (nm.Contains("PINGADEIRA") || nm.Contains("CALHA") || nm.Contains("RUFO")) { var c = Centro(g); if (c != null) alvos.Add(Tuple.Create(Limpo(document.GetElement(g.GetTypeId()).Name), c)); } }
            // caixa d'água e boiler (30/11/2026): qualquer categoria, pelo nome da família/tipo (CAIXA D, RESERVATÓRIO, BOILER, AQUECEDOR)
            if (modo == "corte") foreach (var cxE in visiveis(BuiltInCategory.OST_PlumbingFixtures).Concat(visiveis(BuiltInCategory.OST_MechanicalEquipment)).Concat(visiveis(BuiltInCategory.OST_GenericModel)).Concat(visiveis(BuiltInCategory.OST_SpecialityEquipment))) {
                var cxFam = (cxE as FamilyInstance)?.Symbol.FamilyName ?? ""; var cxTp = document.GetElement(cxE.GetTypeId())?.Name ?? "";
                var cxNm = SemAcento(cxFam + " " + cxTp).ToUpper();
                if (!(cxNm.Contains("CAIXA D") || cxNm.Contains("RESERVATORIO") || cxNm.Contains("BOILER") || cxNm.Contains("AQUECEDOR"))) continue;
                var cxC = Centro(cxE); if (cxC == null) continue;
                var cxRot = Limpo(cxFam); if (!SemAcento(cxRot).ToUpper().Contains(SemAcento(Limpo(cxTp)).ToUpper())) cxRot += " " + Limpo(cxTp);
                alvos.Add(Tuple.Create(cxRot.Trim(), cxC));
            }
            if (modo == "fachada") {
                // acabamento externo das paredes vistas: material da 1ª camada (externa) do tipo
                foreach (var grp in paredesV.OfType<Wall>().GroupBy(w => { var cs = w.WallType.GetCompoundStructure(); var cam = cs?.GetLayers(); return cam != null && cam.Count > 0 ? cam.First().MaterialId : ElementId.InvalidElementId; })) {
                    var m = document.GetElement(grp.Key) as Material; if (m == null) continue;
                    var w0 = grp.OrderByDescending(w => (w.Location as LocationCurve)?.Curve.Length ?? 0).First(); var c = Centro(w0); if (c == null) continue;
                    alvos.Add(Tuple.Create(Limpo(m.Name), c));
                }
            }
            // uma chamada por texto (o elemento mais alto de cada nome), escalonadas a no mínimo 4 mm no papel
            var unicos = alvos.GroupBy(a => a.Item1).Select(g => g.OrderByDescending(a => a.Item2.Z).First()).OrderByDescending(a => a.Item2.Z).ToList();
            double zAnt = double.MaxValue;
            if (modo == "corte" && P(3).ToLower() == "sem chamadas") unicos.Clear();   // elementos viram identificador de material (06_anotar_cortes)
            foreach (var a in unicos) {
                double zt = Math.Min(a.Item2.Z, zAnt - Pap(4)); zAnt = zt;
                var p = dirH.Multiply(xTxt) + dirV.Multiply(prof); var pos = new XYZ(p.X, p.Y, zt + Pap(1));
                Chamada(a.Item1, pos, a.Item2);
            }
            // corte: textos de revestimento e piso no meio de cada ambiente cortado
            if (modo == "corte") {
                foreach (var r in rooms) {
                    var bb = r.get_BoundingBox(null); if (bb == null) continue;
                    double hA = Math.Min(bb.Min.DotProduct(dirH), bb.Max.DotProduct(dirH)), hB = Math.Max(bb.Min.DotProduct(dirH), bb.Max.DotProduct(dirH));
                    XYZ pIn = null; for (double h = hA + F(0.2); h < hB; h += F(0.2)) { var q = dirH.Multiply(h) + dirV.Multiply(prof); var q3 = new XYZ(q.X, q.Y, bb.Min.Z + F(1.0)); if (r.IsPointInRoom(q3)) { if (pIn == null) pIn = q3; } }
                    if (pIn == null) continue;
                    // centro do trecho cortado do ambiente
                    double hs = pIn.DotProduct(dirH), he = hs; for (double h = hs; h < hB; h += F(0.1)) { var q = dirH.Multiply(h) + dirV.Multiply(prof); if (r.IsPointInRoom(new XYZ(q.X, q.Y, bb.Min.Z + F(1.0)))) he = h; else break; }
                    if ((he - hs) < F(1.2)) continue;   // trecho cortado estreito demais para o texto
                    var mid = dirH.Multiply((hs + he) / 2) + dirV.Multiply(prof);
                    var ap = AcabParede(r); var pp = AcabPiso(r);
                    if (ap != null) Texto("REVEST. " + ap, new XYZ(mid.X, mid.Y, bb.Min.Z + F(1.6)), optC); else avisos.Add(NomeAmb(r) + ": sem acabamento de parede (preencha \"Acabamento da parede\" no ambiente)");
                    // "PISO …" junto da parede esquerda: no eixo central ficam o identificador e o nível (06_anotar_cortes)
                    // alinhado à esquerda, junto da parede esquerda do ambiente
                    var qPiso = dirH.Multiply(hs + F(0.10)) + dirV.Multiply(prof);
                    var optEsq = new TextNoteOptions(optC.TypeId) { HorizontalAlignment = HorizontalTextAlignment.Left };
                    if (pp != null) Texto((pp.StartsWith("PISO") ? "" : "PISO ") + pp, new XYZ(qPiso.X, qPiso.Y, bb.Min.Z + Pap(3)), optEsq); else avisos.Add(NomeAmb(r) + ": sem acabamento de piso");
                }
            }
        }
        else if (modo == "bancada") {
            // vista de montagem (DET): chamadas das louças/metais (nome do tipo) e do material da bancada + nota padrão da referência
            var asm = document.GetElement(vista.AssociatedAssemblyInstanceId) as AssemblyInstance;
            if (asm == null) { log.AppendLine(nome + ": não é vista de montagem"); continue; }
            var dirH = vista.RightDirection; var dirV = vista.ViewDirection; double prof = (vista.Origin ?? vista.CropBox.Transform.Origin).DotProduct(dirV);
            Func<XYZ, XYZ> NoPlano = p => p - dirV.Multiply(p.DotProduct(dirV) - prof);
            var membros = asm.GetMemberIds().Select(i => document.GetElement(i)).Where(e => e != null && e.get_BoundingBox(null) != null).ToList();
            if (membros.Count == 0) { log.AppendLine(nome + ": montagem sem geometria"); continue; }
            // a caixa da montagem pode vir nula: usa a união das caixas dos membros
            var bbA = new BoundingBoxXYZ { Min = new XYZ(membros.Min(e => e.get_BoundingBox(null).Min.X), membros.Min(e => e.get_BoundingBox(null).Min.Y), membros.Min(e => e.get_BoundingBox(null).Min.Z)),
                                           Max = new XYZ(membros.Max(e => e.get_BoundingBox(null).Max.X), membros.Max(e => e.get_BoundingBox(null).Max.Y), membros.Max(e => e.get_BoundingBox(null).Max.Z)) };
            double hMax = Math.Max(bbA.Min.DotProduct(dirH), bbA.Max.DotProduct(dirH)), zTopo = bbA.Max.Z;
            var alvos = new List<Tuple<string, XYZ>>();
            foreach (var e in membros) { var b = e.get_BoundingBox(null); if (b == null) continue; var c = NoPlano((b.Min + b.Max) / 2);
                if (e.Category != null && e.Category.Id.Value == (long)BuiltInCategory.OST_PlumbingFixtures) {
                    var fi = e as FamilyInstance; var fab = fi?.Symbol.get_Parameter(BuiltInParameter.ALL_MODEL_MANUFACTURER)?.AsString();
                    // família + tipo, sem repetir (família "Cuba Cozinha Paramétrica", tipo "Cuba cozinha paramétrica" → um só)
                    var famL = fi != null ? Limpo(fi.Symbol.FamilyName) : Limpo(e.Name); var tipL = fi != null ? Limpo(fi.Name) : "";
                    var txt = (tipL == "" || SemAcento(famL).Contains(SemAcento(tipL)) ? famL : SemAcento(tipL).Contains(SemAcento(famL)) ? tipL : famL + " " + tipL).Replace(" PARAMÉTRICA", "").Replace(" PARAMETRICA", "").Trim();
                    if (!string.IsNullOrWhiteSpace(fab) && !SemAcento(txt).Contains(SemAcento(fab))) txt += " - " + fab.ToUpper();
                    alvos.Add(Tuple.Create(txt, c)); }
                else { var mats = e.GetMaterialIds(false).Select(i => document.GetElement(i) as Material).Where(m => m != null).ToList();
                    if (mats.Count > 0) alvos.Add(Tuple.Create(Limpo(mats.OrderByDescending(m => e.GetMaterialArea(m.Id, false)).First().Name), new XYZ(c.X, c.Y, b.Max.Z - F(0.02)))); else avisos.Add(e.Name + ": sem material — preencha o material da bancada"); } }
            double zAnt = double.MaxValue;
            foreach (var a2 in alvos.GroupBy(x => x.Item1).Select(g => g.First()).OrderByDescending(x => x.Item2.Z)) {
                double zt = Math.Min(Math.Max(a2.Item2.Z, zTopo), zAnt - Pap(4)); zAnt = zt; var p = dirH.Multiply(hMax + Pap(10)) + dirV.Multiply(prof);
                Chamada(a2.Item1, new XYZ(p.X, p.Y, zt + Pap(1)), a2.Item2); }
            var pb = dirH.Multiply((Math.Min(bbA.Min.DotProduct(dirH), bbA.Max.DotProduct(dirH)) + hMax) / 2) + dirV.Multiply(prof);
            Texto("Medidas livres, não considerado 2cm embutimento.", new XYZ(pb.X, pb.Y, bbA.Min.Z - Pap(6)), optC);
        }
        else { log.AppendLine(nome + ": modo \"" + modo + "\" desconhecido"); continue; }
        log.AppendLine(nome + " [" + modo + "]: " + n + " textos" + (avisos.Count > 0 ? "\n  " + string.Join("\n  ", avisos.Distinct().Take(12)) : ""));
    }
    t.Commit();
}
return "Tipos: chamada \"" + tChamada.Name + "\", nota \"" + tNota.Name + "\"\n" + log.ToString();
