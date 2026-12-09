// SKILL EXECUTIVO REVIT — Fase 10: conferência final antes de emitir (somente leitura)
// send_code_to_revit · transactionMode "none"
// parameters[0] = (opcional) prefixo do número das folhas a conferir (ex.: "SKILL " em teste; vazio = todas)
//
// Cadernos pelo carimbo: PROPOSTA ("Proposta"), ARQ ("Executivo Arquitetônico"), DET ("Detalhamento").
// BLOQUEIA: folha sem nenhuma vista/tabela; numeração "i/N" quebrada (falta número, N errado, repetida) no caderno;
//           campos obrigatórios do carimbo vazios (cliente, endereço, autor, CAU, nome do projeto, área do lote).
// CORRIGIR: tabela na folha sem itens; vista fora da moldura ou sobre o carimbo; vistas sobrepostas (> 15 mm);
//           CONTEÚDO DA PRANCHA vazio (quando o parâmetro existe).
// ATENÇÃO:  vistas do caderno fora de folha (cortes, fachadas, plantas executivas, vistas de ambiente, perspectivas);
//           RRT/ART/executor vazios; avisos do Revit.
// CHECKLIST EXECUTIVO (ATENÇÃO): itens do checklist do escritório que dá para procurar no modelo — campos do carimbo
//           (tipo de construção, data, desenhista, ART/RRT, QR code, nomes e CPF dos clientes); implantação (norte, nome e
//           largura da rua, asfalto, lotes vizinhos, recuos em linha "RECUO"); elementos (abrigo de medidores/padrão de
//           energia, caixa de captação, lixeira, piso tátil, rebaixo de meio-fio, ducha quando há piscina, casa de gás);
//           legenda na folha da planta executiva; paisagismo visível nas plantas executivas; colunas das tabelas
//           (esquadrias: altura, largura, quantidade, ambiente, material; luminárias: nome e cor). Só procura e aponta.
// REGRAS DO ARQUITETO (09/12/2026): confere, por ação do menu, as regras confirmadas (35 respostas e seções C, D e E):
//           escalas, lote cotado, norte, recuo, rua, hachuras, cotas no tipo da escala, esquadrias, níveis, meio-fio,
//           acessos, textos da executiva e do layout, ralos, terra e faixa cinza, cotas de cortes e fachadas, tomadas,
//           comando, forro, paginação, pintura, hidro, folhas (cortes/fachadas, cobertura + maquetes, bancadas), carimbo,
//           nomes antigos, folhas e tabelas vazias. Cada item sai OK, FALTA, NÃO SE APLICA ou CONFERIR À MÃO, com a
//           vista/folha, o MOTIVO ([não rodada], [não achou], [fora da regra], [não vale aqui]) e o item do menu que
//           resolve. Onde a conferência automática não é confiável, diz "conferir à mão". No fim, as contagens e as faltas
//           agrupadas por motivo. Lê o <projeto>.skill.json (campos do menu) só para ler. Nenhuma transação, nada salvo.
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
var prefixo = parameters.Length > 0 ? ((parameters[0] as string) ?? "") : "";
Func<double, double> ToMM = v => v * 304.8;
var bloqueia = new List<string>(); var corrigir = new List<string>(); var atencao = new List<string>(); var ok = new List<string>();

// --- carimbo (Informações do projeto)
var pi = document.ProjectInformation;
Func<string, string> Valor = n => { var p = pi.LookupParameter(n); return p == null ? null : (p.StorageType == StorageType.String ? (p.AsString() ?? "") : p.AsValueString() ?? ""); };
foreach (var n in new[] { "Nome do cliente", "Endereço do projeto", "Autor do projeto", "Numero CAU", "Nome do projeto", "Área do lote" }) {
    var v = Valor(n); if (v == null) continue;
    if (v.Trim() == "" || v.Trim() == "0" || v.StartsWith("0,00") || v.StartsWith("0.00")) bloqueia.Add("Carimbo: \"" + n + "\" vazio.");
}
foreach (var n in new[] { "RRT", "ART", "Executor da obra", "Numero CREA", "Desenhista", "ETAPA DO PROJETO" }) { var v = Valor(n); if (v != null && v.Trim() == "") atencao.Add("Carimbo: \"" + n + "\" vazio."); }

// --- folhas por caderno
var folhas = new FilteredElementCollector(document).OfClass(typeof(ViewSheet)).Cast<ViewSheet>().Where(s => !s.IsPlaceholder && s.SheetNumber.StartsWith(prefixo)).ToList();
var cadernos = new Dictionary<string, List<Tuple<ViewSheet, FamilyInstance>>>();
foreach (var s in folhas) {
    var tb = new FilteredElementCollector(document, s.Id).OfCategory(BuiltInCategory.OST_TitleBlocks).FirstElement() as FamilyInstance;
    var fam = tb == null ? "" : tb.Symbol.FamilyName.ToUpper();
    var cad = fam.Contains("PROPOSTA") ? "PROPOSTA" : fam.Contains("DETALHAMENTO") || fam.Contains("INTERIORES") ? "DET" : fam.Contains("EXECUTIVO") ? "ARQ" : "OUTRO";
    if (!cadernos.ContainsKey(cad)) cadernos[cad] = new List<Tuple<ViewSheet, FamilyInstance>>();
    cadernos[cad].Add(Tuple.Create(s, tb));
}
var vistasEmFolha = new HashSet<ElementId>();
foreach (var kv in cadernos) {
    var lista = kv.Value;
    // numeração i/N
    var nums = lista.Select(x => x.Item1.SheetNumber.Substring(prefixo.Length).Trim()).ToList();
    var partes = nums.Select(n => { var p = n.Split('/'); int a, b; return (p.Length == 2 && int.TryParse(p[0], out a) && int.TryParse(p[1], out b)) ? new[] { a, b } : null; }).ToList();
    if (partes.Any(p => p == null)) corrigir.Add("Caderno " + kv.Key + ": números fora do padrão i/N → " + string.Join(", ", nums.Where((n, i) => partes[i] == null)));
    var validas = partes.Where(p => p != null).ToList();
    if (validas.Count > 0) {
        int total = lista.Count;
        var errados = validas.Where(p => p[1] != total).Select(p => p[0] + "/" + p[1]).ToList();
        var faltam = Enumerable.Range(1, total).Where(i => !validas.Any(p => p[0] == i)).ToList();
        var repetidos = validas.GroupBy(p => p[0]).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (errados.Count > 0 || faltam.Count > 0 || repetidos.Count > 0)
            bloqueia.Add("Caderno " + kv.Key + " (" + total + " folhas): numeração quebrada" + (errados.Count > 0 ? " · total diferente de " + total + ": " + string.Join(", ", errados) : "") + (faltam.Count > 0 ? " · falta " + string.Join(", ", faltam.Select(f => f + "/" + total)) : "") + (repetidos.Count > 0 ? " · repetido: " + string.Join(", ", repetidos) : ""));
        else ok.Add("Caderno " + kv.Key + ": " + total + " folhas, numeração 1/" + total + " a " + total + "/" + total);
    }
    foreach (var x in lista) {
        var s = x.Item1; var o = x.Item2 != null ? x.Item2.GetTransform().Origin : XYZ.Zero;
        var vps = s.GetAllViewports().Select(id => (Viewport)document.GetElement(id)).ToList();
        var tabs = new FilteredElementCollector(document, s.Id).OfClass(typeof(ScheduleSheetInstance)).Cast<ScheduleSheetInstance>().Where(si => !si.IsTitleblockRevisionSchedule).ToList();
        foreach (var vp in vps) vistasEmFolha.Add(vp.ViewId);
        if (vps.Count == 0 && tabs.Count == 0) { bloqueia.Add("Folha " + s.SheetNumber + " (" + s.Name + ") está vazia."); continue; }
        var pc = s.LookupParameter("CONTEÚDO DA PRANCHA"); if (pc != null && string.IsNullOrWhiteSpace(pc.AsString())) corrigir.Add("Folha " + s.SheetNumber + ": CONTEÚDO DA PRANCHA vazio.");
        foreach (var si in tabs) {
            int nItens = new FilteredElementCollector(document, si.ScheduleId).WhereElementIsNotElementType().GetElementCount();
            if (nItens == 0) corrigir.Add("Folha " + s.SheetNumber + ": tabela \"" + document.GetElement(si.ScheduleId).Name + "\" sem itens.");
        }
        // área útil por caderno (A1): ARQ = moldura menos o carimbo no canto; PROPOSTA = acima da faixa do carimbo
        if (kv.Key == "ARQ" || kv.Key == "PROPOSTA") {
            var caixas = vps.Select(vp => { var b = vp.GetBoxOutline(); return new { Nome = ((View)document.GetElement(vp.ViewId)).Name, x0 = ToMM(b.MinimumPoint.X - o.X), y0 = ToMM(b.MinimumPoint.Y - o.Y), x1 = ToMM(b.MaximumPoint.X - o.X), y1 = ToMM(b.MaximumPoint.Y - o.Y) }; }).ToList();
            foreach (var c in caixas) {
                bool fora = c.x0 < 20 || c.x1 > 837 || c.y1 > 612 || c.y0 < 5 || (kv.Key == "ARQ" && c.x1 > 661 && c.y0 < 297) || (kv.Key == "PROPOSTA" && c.y0 < 53);
                if (fora) corrigir.Add("Folha " + s.SheetNumber + ": \"" + c.Nome + "\" fora da área útil ou sobre o carimbo.");
            }
            for (int i = 0; i < caixas.Count; i++) for (int j = i + 1; j < caixas.Count; j++) {
                var a = caixas[i]; var b = caixas[j];
                double sx = Math.Min(a.x1, b.x1) - Math.Max(a.x0, b.x0), sy = Math.Min(a.y1, b.y1) - Math.Max(a.y0, b.y0);
                if (sx > 25 && sy > 25) corrigir.Add("Folha " + s.SheetNumber + ": \"" + a.Nome + "\" e \"" + b.Nome + "\" se sobrepõem (" + Math.Round(sx) + " × " + Math.Round(sy) + " mm) — confira na imagem.");
            }
        }
    }
}
// --- vistas do caderno fora de folha
var comAmbientes = new HashSet<ElementId>(new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_Rooms).WhereElementIsNotElementType().Cast<Autodesk.Revit.DB.Architecture.Room>().Where(r => r.Area > 0).Select(r => r.LevelId));
Func<View, bool> PavSemAmbientes = v => { var pv = v as ViewPlan; if (pv == null || pv.GenLevel == null) return false; var nn = pv.GenLevel.Name.ToUpper(); return nn.StartsWith("PAV.") && !comAmbientes.Contains(pv.GenLevel.Id); };   // pavimento que o projeto não usa (ex.: superior numa casa térrea)
var palavras = new[] { "CORTE", "FACHADA", "EXECUTIVO", "PERSPECTIVA", "PAGINAÇÃO", "ILUMINAÇÃO", "TOMADA", "FORRO", "COBERTURA", "IMPLANTA", "SITUAÇÃO", "LAYOUT" };
var foraDeFolha = new FilteredElementCollector(document).OfClass(typeof(View)).Cast<View>()
    .Where(v => !v.IsTemplate && !(v is ViewSheet) && !(v is ViewSchedule) && v.ViewType != ViewType.Legend && v.ViewType != ViewType.ProjectBrowser && v.ViewType != ViewType.SystemBrowser && v.ViewType != ViewType.Internal
        && v.Name.StartsWith(prefixo) && palavras.Any(p => v.Name.ToUpper().Contains(p)) && !v.Name.ToUpper().Contains("TRABALHO") && !vistasEmFolha.Contains(v.Id) && !PavSemAmbientes(v)).Select(v => v.Name).OrderBy(n => n).ToList();
if (foraDeFolha.Count > 0) atencao.Add("Vistas do caderno que não estão em nenhuma folha (" + foraDeFolha.Count + "): " + string.Join("; ", foraDeFolha.Take(12)) + (foraDeFolha.Count > 12 ? "; …" : ""));
var avisos = document.GetWarnings().Count; if (avisos > 0) atencao.Add("Avisos do Revit: " + avisos + " (detalhes na conferência do modelo, fase 3).");

// --- checklist executivo (procura por nome; só aponta)
var checklist = new List<string>();
Func<string, string> SemAc = x => new string((x ?? "").Normalize(System.Text.NormalizationForm.FormD).Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray()).ToUpper();
// carimbo: parâmetros das Informações do projeto pelo nome
var paramsPI = pi.Parameters.Cast<Parameter>().Where(p => p.Definition != null).ToList();
foreach (var campo in new[] { new[] { "TIPO DE CONSTRU", "tipo de construção" }, new[] { "DATA", "data" }, new[] { "DESENHISTA", "desenhista" }, new[] { "RRT", "ART/RRT" }, new[] { "QR", "QR code" }, new[] { "CPF", "CPF dos clientes" }, new[] { "CLIENTE", "nome dos clientes" } }) {
    var ps = paramsPI.Where(p => SemAc(p.Definition.Name).Contains(campo[0])).ToList();
    if (ps.Count == 0) checklist.Add("Carimbo: não há campo de " + campo[1] + " nas Informações do projeto (confira o carimbo).");
    else if (ps.All(p => (p.StorageType == StorageType.String ? (p.AsString() ?? "") : (p.AsValueString() ?? "")).Trim() == "")) checklist.Add("Carimbo: " + campo[1] + " vazio (" + ps[0].Definition.Name + ").");
}
// tudo o que tem nome no modelo: tipos colocados + textos de todas as vistas
var nomesModelo = new HashSet<string>(new FilteredElementCollector(document).WhereElementIsNotElementType().ToElements()
    .Select(e => { var tp = document.GetElement(e.GetTypeId()) as ElementType; return tp == null ? "" : SemAc(((tp as FamilySymbol)?.FamilyName ?? "") + " " + tp.Name); }).Where(x => x != ""));
var textos = new FilteredElementCollector(document).OfClass(typeof(TextNote)).Cast<TextNote>().Select(tn => new { V = tn.OwnerViewId, T = SemAc(tn.Text) }).ToList();
Func<string[], bool> Existe = chaves => nomesModelo.Any(nm => chaves.Any(k => nm.Contains(k))) || textos.Any(tx => chaves.Any(k => tx.T.Contains(k)));
var itens = new List<Tuple<string, string[]>> {
    Tuple.Create("abrigo de medidores / padrão de energia", new[] { "MEDIDOR", "PADRAO DE ENERGIA", "PADRAO ENERGIA", "ABRIGO" }),
    Tuple.Create("caixa de captação (mín. 1,5 m das laterais e da frente)", new[] { "CAPTACAO" }),
    Tuple.Create("lixeira", new[] { "LIXEIRA" }),
    Tuple.Create("piso tátil", new[] { "TATIL" }),
    Tuple.Create("rebaixo do meio-fio (profundidade 50 cm)", new[] { "REBAIXO", "MEIO-FIO", "MEIO FIO" }),
    Tuple.Create("casa de gás", new[] { "GAS" }) };
if (Existe(new[] { "PISCINA" })) itens.Add(Tuple.Create("ducha externa (há piscina)", new[] { "DUCHA" }));
foreach (var it in itens) if (!Existe(it.Item2)) checklist.Add("Não encontrado no modelo nem nos textos: " + it.Item1 + ".");
// implantação: norte, rua, asfalto, lotes vizinhos, recuos
var implant = new FilteredElementCollector(document).OfClass(typeof(ViewPlan)).Cast<ViewPlan>().Where(v => !v.IsTemplate && (SemAc(v.Name).Contains("IMPLANTA") || SemAc(v.Name).Contains("SITUACAO"))).ToList();
if (implant.Count > 0) {
    var ids = new HashSet<ElementId>(implant.Select(v => v.Id));
    var txImp = textos.Where(tx => ids.Contains(tx.V)).Select(tx => tx.T).ToList();
    var simbolos = implant.SelectMany(v => new FilteredElementCollector(document, v.Id).OfCategory(BuiltInCategory.OST_GenericAnnotation).WhereElementIsNotElementType().ToElements())
        .Select(e => { var tp = document.GetElement(e.GetTypeId()) as FamilySymbol; return tp == null ? "" : SemAc(tp.FamilyName + " " + tp.Name); }).ToList();
    if (!simbolos.Any(x => x.Contains("NORTE")) && !txImp.Any(x => x.Contains("NORTE"))) checklist.Add("Implantação/situação sem símbolo de norte.");
    if (!txImp.Any(x => x.Contains("RUA") || x.Contains("AV.") || x.Contains("AVENIDA") || x.Contains("ALAMEDA"))) checklist.Add("Implantação sem o nome da rua.");
    if (!txImp.Any(x => x.Contains("ASFALT") || x.Contains("SEM PAVIMENTA") || x.Contains("TERRA"))) checklist.Add("Implantação sem a anotação se a rua é asfaltada.");
    if (!txImp.Any(x => x.Contains("LARGURA") || x.Contains("CAIXA DA RUA"))) checklist.Add("Implantação sem a largura da rua (texto ou cota).");
    if (!txImp.Any(x => x.Contains("LOTE"))) checklist.Add("Implantação sem os números dos lotes vizinhos.");
} else checklist.Add("Nenhuma vista de implantação/situação encontrada.");
bool temRecuo = new FilteredElementCollector(document).OfClass(typeof(CurveElement)).Cast<CurveElement>().Any(ce => { try { return ce.LineStyle != null && SemAc(ce.LineStyle.Name).Contains("RECUO"); } catch { return false; } });
if (!temRecuo) checklist.Add("Nenhuma linha no estilo \"RECUO\" (linhas de recuo em azul tracejado na implantação e na planta executiva).");
// planta executiva: legenda na folha e paisagismo escondido
var execs = new FilteredElementCollector(document).OfClass(typeof(ViewPlan)).Cast<ViewPlan>().Where(v => !v.IsTemplate && v.Name.StartsWith(prefixo) && SemAc(v.Name).Contains("EXECUTIVO")).ToList();
foreach (var v in execs) {
    var vpE = new FilteredElementCollector(document).OfClass(typeof(Viewport)).Cast<Viewport>().FirstOrDefault(x => x.ViewId == v.Id);
    if (vpE != null) { bool temLeg = new FilteredElementCollector(document).OfClass(typeof(Viewport)).Cast<Viewport>().Any(x => x.SheetId == vpE.SheetId && (document.GetElement(x.ViewId) as View)?.ViewType == ViewType.Legend);
        if (!temLeg) checklist.Add("Folha de \"" + v.Name + "\" sem legenda da planta baixa executivo."); }
    foreach (var bc in new[] { BuiltInCategory.OST_Planting, BuiltInCategory.OST_Entourage }) {
        bool oculto = false; try { oculto = v.GetCategoryHidden(new ElementId(bc)); } catch { }
        if (!oculto && new FilteredElementCollector(document, v.Id).OfCategory(bc).WhereElementIsNotElementType().GetElementCount() > 0) { checklist.Add("Paisagismo visível em \"" + v.Name + "\" (deve ficar só na planta de layout)."); break; }
    }
}
// tabelas: colunas pedidas pelo checklist
foreach (var vs in new FilteredElementCollector(document).OfClass(typeof(ViewSchedule)).Cast<ViewSchedule>().Where(x => !x.IsTemplate && !x.IsTitleblockRevisionSchedule)) {
    var nmT = SemAc(vs.Name); string[] pedidas = null;
    if (nmT.Contains("PORTA") || nmT.Contains("JANELA")) pedidas = new[] { "ALTURA", "LARGURA", "AMBIENTE", "MATERIAL" };
    else if (nmT.Contains("LUMINOTEC") || nmT.Contains("LUMINARIA")) pedidas = new[] { "COR" };
    if (pedidas == null) continue;
    List<string> campos; try { var def = vs.Definition; campos = Enumerable.Range(0, def.GetFieldCount()).Select(i => SemAc(def.GetField(i).GetName() + " " + def.GetField(i).ColumnHeading)).ToList(); } catch { continue; }
    var faltam = pedidas.Where(pd => !campos.Any(c => c.Contains(pd))).ToList();
    if ((nmT.Contains("PORTA") || nmT.Contains("JANELA")) && !campos.Any(c => c.Contains("CONTAGEM") || c.Contains("QUANT") || c.Contains("COUNT"))) faltam.Add("QUANTIDADE");
    if (faltam.Count > 0) checklist.Add("Tabela \"" + vs.Name + "\" sem coluna(s): " + string.Join(", ", faltam).ToLower() + ".");
}

/* --- REGRAS DO ARQUITETO (respostas de 09/12/2026: 35 respostas + seções C, D e E) — só leitura
   Cada linha: estado (OK, FALTA, NÃO SE APLICA, CONFERIR À MÃO), onde, motivo e o item do menu que resolve.
   Motivos: [não rodada] a rotina não deixou nada no projeto; [não achou] a rotina precisa de família, tipo, vista ou dado
   que falta; [fora da regra] existe, mas com valor diferente do esperado; [não vale aqui] a regra não se aplica a este projeto. */
var regras = new List<string[]>();
const string OK = "OK", FALTA = "FALTA", NA = "NÃO SE APLICA", MAO = "CONFERIR À MÃO";
Action<string, string, string, string, string, string> R = (acao, item, estado, onde, motivo, resolve) => regras.Add(new[] { acao, item, estado, onde ?? "", motivo ?? "", resolve ?? "" });
Action<string, string, Exception> Erro = (acao, item, ex) => R(acao, item, MAO, "", "motivo não identificado, conferir à mão (a conferência deste item falhou: " + ex.Message + ")", "");
var cult = new System.Globalization.CultureInfo("pt-BR");
Func<double, string> M2 = pes => (pes * 0.3048).ToString("0.00", cult) + " m";
/* dados de fora do modelo: <projeto>.skill.json, só leitura */
string skillJson = "";
try { if (!string.IsNullOrEmpty(document.PathName)) { var fj = System.IO.Path.ChangeExtension(System.Text.RegularExpressions.Regex.Replace(document.PathName, @"\.\d{4}\.rvt$", ".rvt", System.Text.RegularExpressions.RegexOptions.IgnoreCase), ".skill.json"); if (System.IO.File.Exists(fj)) skillJson = System.IO.File.ReadAllText(fj); } } catch { }
Func<string, string> Campo = k => { var mm = System.Text.RegularExpressions.Regex.Match(skillJson, "\"" + k + "\"\\s*:\\s*\"([^\"]*)\""); return mm.Success ? mm.Groups[1].Value.Trim() : ""; };
/* vistas, folhas, níveis */
var todasPlantas = new FilteredElementCollector(document).OfClass(typeof(ViewPlan)).Cast<ViewPlan>().Where(v => !v.IsTemplate && v.GenLevel != null && !SemAc(v.Name).Contains("TRABALHO")).ToList();
Func<string, List<ViewPlan>> Plantas = k => todasPlantas.Where(v => SemAc(v.Name).Contains(k)).ToList();
var folhaDe = new Dictionary<ElementId, string>();
foreach (var vp in new FilteredElementCollector(document).OfClass(typeof(Viewport)).Cast<Viewport>()) { var sh = document.GetElement(vp.SheetId) as ViewSheet; if (sh != null && !folhaDe.ContainsKey(vp.ViewId)) folhaDe[vp.ViewId] = sh.SheetNumber; }
Func<View, string> Onde = v => "\"" + v.Name + "\"" + (folhaDe.ContainsKey(v.Id) ? " (folha " + folhaDe[v.Id] + ")" : " (fora de folha)");
var ambientes = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_Rooms).WhereElementIsNotElementType().Cast<Autodesk.Revit.DB.Architecture.Room>().Where(r => r.Area > 0).ToList();
Func<Autodesk.Revit.DB.Architecture.Room, string> NomeAmb = r => SemAc(r.get_Parameter(BuiltInParameter.ROOM_NAME)?.AsString());
var niveisCasa = ambientes.Where(r => r.Level != null && !SemAc(r.Level.Name).Contains("CALCADA") && !NomeAmb(r).Contains("CALCADA")).Select(r => r.Level).GroupBy(l => l.Id).Select(g => g.First()).OrderBy(l => l.Elevation).ToList();
var terreo = niveisCasa.FirstOrDefault();
var nCalcada = new FilteredElementCollector(document).OfClass(typeof(Level)).Cast<Level>().FirstOrDefault(l => SemAc(l.Name).Contains("CALCADA"));
Func<View, bool> DoTerreo = v => terreo != null && (v as ViewPlan)?.GenLevel?.Id == terreo.Id;
Func<View, List<string>> TextosV = v => textos.Where(tx => tx.V == v.Id).Select(tx => tx.T).ToList();
Func<View, BuiltInCategory, List<Element>> NaVista = (v, bc) => { try { return new FilteredElementCollector(document, v.Id).OfCategory(bc).WhereElementIsNotElementType().ToList(); } catch { return new List<Element>(); } };
Func<Element, string> NomeTipo = el => { var tp = document.GetElement(el.GetTypeId()) as ElementType; return SemAc(((tp as FamilySymbol)?.FamilyName ?? "") + " " + (tp?.Name ?? "")); };
Func<View, List<Dimension>> Cotas = v => { try { return new FilteredElementCollector(document, v.Id).OfClass(typeof(Dimension)).Cast<Dimension>().Where(d => !(d is SpotDimension)).ToList(); } catch { return new List<Dimension>(); } };
Func<View, int> NNiveis = v => { try { return new FilteredElementCollector(document, v.Id).OfClass(typeof(SpotDimension)).GetElementCount(); } catch { return 0; } };
/* todos os nomes do projeto (tipos, famílias, modelos de vista, materiais, estilos, padrões) */
var nomesDoc = new HashSet<string>();
foreach (var el in new FilteredElementCollector(document).WhereElementIsElementType().ToElements()) { nomesDoc.Add(SemAc(el.Name)); var fsy = el as FamilySymbol; if (fsy != null) nomesDoc.Add(SemAc(fsy.FamilyName)); }
foreach (var tcl in new[] { typeof(Material), typeof(GraphicsStyle), typeof(FillPatternElement), typeof(Family) }) foreach (var el in new FilteredElementCollector(document).OfClass(tcl).ToElements()) nomesDoc.Add(SemAc(el.Name));
foreach (var vt in new FilteredElementCollector(document).OfClass(typeof(View)).Cast<View>().Where(x => x.IsTemplate)) nomesDoc.Add(SemAc(vt.Name));
Func<string, string[], bool> TemNome = (chave, padrao) => NomesVZ(chave, padrao).Any(nm => nomesDoc.Contains(SemAc(nm)));
var roofs = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_Roofs).WhereElementIsNotElementType().ToElements();
var layouts = Plantas("LAYOUT").Where(v => !SemAc(v.Name).Contains("IMPLANTA")).ToList();
var executivas = Plantas("EXECUTIVO").Where(v => !SemAc(v.Name).Contains("IMPLANTA")).ToList();
var implantacoes = Plantas("IMPLANTA");
var coberturas = Plantas("COBERTURA");
if (terreo == null) R("—", "pavimentos", MAO, "", "motivo não identificado, conferir à mão: não há ambientes com área no projeto, então o térreo não foi achado", "modelar os ambientes");
if (niveisCasa.Count == 1) R("—", "pavimento superior", NA, "", "[não vale aqui] projeto térreo: não há pavimento superior — as regras do superior não se aplicam", "");

/* 1. escala das plantas (1:50 ou 1:75) */
try {
    foreach (var v in layouts.Concat(executivas)) {
        var ac = SemAc(v.Name).Contains("LAYOUT") ? "7.0" : "7.1";
        if (v.Scale == 50 || v.Scale == 75) R(ac, "escala da planta 1:50 ou 1:75", OK, Onde(v), "1:" + v.Scale, "");
        else R(ac, "escala da planta 1:50 ou 1:75", FALTA, Onde(v), "[fora da regra] escala 1:" + v.Scale + ", esperado 1:50 ou 1:75", "mudar a escala da vista e remontar a folha (" + ac + ")");
    }
    if (layouts.Count + executivas.Count == 0) R("7.1", "plantas de layout e executivas", FALTA, "", "[não rodada] não há planta com LAYOUT nem EXECUTIVO no nome", "7.1 FOLHA DO EXECUTIVO");
} catch (Exception ex) { Erro("7.1", "escala das plantas", ex); }

/* 2. lote cotado em todas as plantas (layout, executiva, implantação) */
try {
    var idsLote = new HashSet<ElementId>(new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_SiteProperty).WhereElementIsNotElementType().ToElementIds());
    if (idsLote.Count == 0) R("1.2", "lote cotado em todas as plantas", FALTA, "", "[não achou] o projeto não tem linha de propriedade do lote", "desenhar o lote (02_desenhar_lote) e rodar 1.2");
    else foreach (var v in layouts.Concat(executivas).Concat(implantacoes)) {
        int nl = Cotas(v).Count(d => { try { return d.References.Cast<Reference>().Any(rf => idsLote.Contains(rf.ElementId)); } catch { return false; } });
        if (nl >= 2) R("1.2", "lote cotado em todas as plantas", OK, Onde(v), nl + " cotas presas ao lote", "");
        else R("1.2", "lote cotado em todas as plantas", FALTA, Onde(v), nl == 0 ? "[não rodada] nenhuma cota presa à linha do lote nesta vista" : "[fora da regra] só 1 cota presa ao lote; esperado os lados do lote cotados", "1.2 COTAS EXTERNAS DO LOTE");
    }
} catch (Exception ex) { Erro("1.2", "lote cotado", ex); }

/* 3. norte (layout, implantação, executivo, cobertura) */
try {
    foreach (var grp in new[] { Tuple.Create("1.7", layouts), Tuple.Create("2.3", implantacoes), Tuple.Create("3.6", executivas), Tuple.Create("4.3", coberturas) })
        foreach (var v in grp.Item2) {
            bool tem = NaVista(v, BuiltInCategory.OST_GenericAnnotation).Any(e => NomeTipo(e).Contains("NORTE"));
            R(grp.Item1, "norte na planta", tem ? OK : FALTA, Onde(v), tem ? "" : (TemNome("norte", new[] { "VIZZE_NORTE" }) ? "[não rodada] símbolo de norte não colocado nesta vista" : "[não achou] família VIZZE_NORTE não carregada no projeto"), tem ? "" : grp.Item1 + " NORTE");
        }
} catch (Exception ex) { Erro("3.6", "norte", ex); }

/* 4. recuo: linha + cota + texto (resposta 19) */
try {
    foreach (var v in implantacoes.Concat(executivas.Where(DoTerreo))) {
        bool linha = new FilteredElementCollector(document, v.Id).OfClass(typeof(CurveElement)).Cast<CurveElement>().Any(ce => { try { return ce.LineStyle != null && SemAc(ce.LineStyle.Name).Contains("RECUO"); } catch { return false; } });
        bool texto = TextosV(v).Any(t => t.Contains("RECUO"));
        if (linha && texto) R("2.2", "recuo com linha, cota e texto", OK, Onde(v), "linha e texto achados (a cota do recuo: conferir na prancha)", "");
        else R("2.2", "recuo com linha, cota e texto", FALTA, Onde(v), "[não rodada] " + (linha ? "" : "sem linha no estilo RECUO; ") + (texto ? "" : "sem o texto \"RECUO\"") + (Campo("frente") == "" ? " — recuos não informados no menu" : ""), "2.2 NOME DA RUA, LOTES VIZINHOS, NÚMERO E RECUOS (e 1.5 para a linha)");
    }
} catch (Exception ex) { Erro("2.2", "recuos", ex); }

/* 5. nome da rua: implantação, executiva do térreo e layout (D4, E1) */
try {
    var rua = SemAc(Campo("rua_frente"));
    foreach (var v in implantacoes.Concat(executivas.Where(DoTerreo)).Concat(layouts.Where(DoTerreo))) {
        var tv = TextosV(v); bool tem = rua != "" ? tv.Any(t => t.Contains(rua)) : tv.Any(t => t.StartsWith("RUA ") || t.StartsWith("AV") || t.StartsWith("ALAMEDA"));
        var ac = SemAc(v.Name).Contains("LAYOUT") && !SemAc(v.Name).Contains("IMPLANTA") ? "1.8" : "2.2";
        if (tem) R(ac, "nome da rua", OK, Onde(v), "", "");
        else R(ac, "nome da rua", FALTA, Onde(v), rua == "" ? "[não achou] campo Rua vazio no menu e nenhum texto de rua na vista" : "[não rodada] o texto \"" + rua + "\" não está na vista", rua == "" ? "preencher o campo Rua e rodar " + ac : ac);
    }
} catch (Exception ex) { Erro("2.2", "nome da rua", ex); }

/* 6. hachuras de área (2.1) cotadas em todos os lados (2.4) */
try {
    foreach (var v in implantacoes) {
        int nReg = new FilteredElementCollector(document, v.Id).OfClass(typeof(FilledRegion)).GetElementCount(); int nCot = Cotas(v).Count;
        if (nReg == 0) R("2.1", "hachuras de área", FALTA, Onde(v), "[não rodada] nenhuma região preenchida na implantação", "2.1 HACHURAS E LEGENDA");
        else if (nCot >= nReg) R("2.4", "hachuras cotadas em todos os lados", MAO, Onde(v), nReg + " hachuras e " + nCot + " cotas: conferir à mão se cada lado está cotado", "");
        else R("2.4", "hachuras cotadas em todos os lados", FALTA, Onde(v), "[fora da regra] " + nReg + " hachuras e só " + nCot + " cotas", "2.4 COTAS DAS HACHURAS");
    }
} catch (Exception ex) { Erro("2.4", "hachuras", ex); }

/* 7. planta executiva: tipo de cota da escala, identificadores de esquadria, níveis */
try {
    foreach (var v in executivas) {
        var cs = Cotas(v); var esperado = "COTA EXECUTIVO 1-" + v.Scale;
        if (cs.Count == 0) R("3.1", "cotas da planta executiva", FALTA, Onde(v), "[não rodada] nenhuma cota na vista", "3.1 ANOTAÇÃO DA PLANTA e 1.1 COTAS INTERNAS");
        else {
            var tiposUs = cs.Select(d => SemAc(d.DimensionType.Name)).Distinct().ToList();
            var foraT = tiposUs.Where(t => !t.Contains(esperado) && !t.Contains("COTA INTERNA")).ToList();
            bool existe = nomesDoc.Any(n => n.Contains(esperado));
            if (foraT.Count == 0) R("3.1", "cotas no tipo da escala", OK, Onde(v), cs.Count + " cotas em " + string.Join(", ", tiposUs), "");
            else R("3.1", "cotas no tipo da escala", FALTA, Onde(v), "[fora da regra] tipos achados: " + string.Join(", ", foraT) + "; esperado VIZZE_" + esperado + (existe ? "" : " — o tipo VIZZE_" + esperado + " não existe no projeto"), existe ? "3.1 com \"refazer\"" : "carregar o tipo de cota do template e rodar 3.1");
        }
        var esq = NaVista(v, BuiltInCategory.OST_Doors).Concat(NaVista(v, BuiltInCategory.OST_Windows)).ToList();
        var tags = new HashSet<ElementId>(new FilteredElementCollector(document, v.Id).OfClass(typeof(IndependentTag)).Cast<IndependentTag>().SelectMany(t => { try { return (IEnumerable<ElementId>)t.GetTaggedLocalElementIds(); } catch { return new List<ElementId>(); } }));
        int semTag = esq.Count(e => !tags.Contains(e.Id));
        if (esq.Count == 0) R("3.1", "identificadores de esquadria", NA, Onde(v), "[não vale aqui] nenhuma porta ou janela visível", "");
        else R("3.1", "identificadores de esquadria", semTag == 0 ? OK : FALTA, Onde(v), semTag == 0 ? esq.Count + " esquadrias identificadas" : "[não rodada] " + semTag + " de " + esq.Count + " esquadrias sem identificador", semTag == 0 ? "" : "3.1 e 3.2 IDENTIFICADORES NO EIXO DA PAREDE");
        int nNiv = NNiveis(v);
        R("1.4", "níveis dos pisos", nNiv > 0 ? OK : FALTA, Onde(v), nNiv > 0 ? nNiv + " níveis" : "[não rodada] nenhum nível de piso na vista", nNiv > 0 ? "" : "3.1 (níveis)");
    }
} catch (Exception ex) { Erro("3.1", "planta executiva", ex); }

/* 8. meio-fio e rebaixo no nível CALÇADA (D1, resposta 35) */
try {
    var mf = new FilteredElementCollector(document).OfClass(typeof(FamilyInstance)).Cast<FamilyInstance>().Where(i => NomesVZ("meio_fio", new[] { "VIZZE_MEIO-FIO" }).Any(px => SemAc(i.Symbol.FamilyName).StartsWith(SemAc(px)))).ToList();
    if (mf.Count == 0) R("3.4", "meio-fio com rebaixo modelado", FALTA, "", Campo("rebaixo") == "" ? "[não achou] campo Rebaixo vazio no menu: sem o comprimento e a distância a rotina não modela o rebaixo" : "[não rodada] o campo Rebaixo está preenchido, mas não há VIZZE_MEIO-FIO no projeto", "3.4 MEIO-FIO, SARJETA E REBAIXO");
    else {
        var lv = document.GetElement(mf[0].LevelId) as Level;
        bool noCalc = lv != null && SemAc(lv.Name).Contains("CALCADA");
        R("3.4", "meio-fio no nível CALÇADA", noCalc ? OK : FALTA, "", noCalc ? "" : "[fora da regra] meio-fio no nível \"" + (lv == null ? "?" : lv.Name) + "\", esperado CALÇADA" + (nCalcada == null ? " (o projeto não tem nível CALÇADA)" : ""), noCalc ? "" : "3.4 com \"refazer\"");
    }
} catch (Exception ex) { Erro("3.4", "meio-fio", ex); }

/* 9. acessos de veículos e pedestres: executivo e layout do térreo (D2, D3) */
try {
    var acs = Campo("acessos");
    foreach (var v in executivas.Where(DoTerreo).Concat(layouts.Where(DoTerreo))) {
        var simb = NaVista(v, BuiltInCategory.OST_GenericAnnotation).Where(e => NomeTipo(e).Contains("ACESSO")).Select(NomeTipo).ToList();
        bool vei = simb.Any(s => s.Contains("VEICULO")), ped = simb.Any(s => s.Contains("PEDESTRE"));
        if (vei && ped) R("3.8", "símbolos de acesso na calçada", OK, Onde(v), "", "");
        else R("3.8", "símbolos de acesso na calçada", FALTA, Onde(v), (vei ? "" : "veículos ") + (ped ? "" : "pedestres ") + "sem símbolo — " + (acs == "" ? "[não achou] campo Acessos vazio: sem a distância a rotina não coloca o símbolo" : !TemNome("acesso_veiculos", new[] { "VIZZE_ACESSO VEÍCULOS" }) ? "[não achou] família VIZZE_ACESSO VEÍCULOS/PEDESTRES não carregada" : "[não rodada] campo Acessos = \"" + acs + "\", mas o símbolo não está nesta vista"), acs == "" ? "preencher Acessos (veiculos=m;pedestres=m do canto esquerdo da fachada frontal) e rodar 3.8" : "3.8");
    }
} catch (Exception ex) { Erro("3.8", "acessos", ex); }

/* 10. textos da executiva (D5, D6) e do layout (E1–E11) */
try {
    bool temGas = ambientes.Any(r => NomeAmb(r).Contains("GAS")) || nomesModelo.Any(n => n.Contains("CASA DE GAS") || n.Contains("ABRIGO DE GAS"));
    bool temCasc = nomesModelo.Any(n => n.Contains("CASCATA"));
    foreach (var grp in new[] { Tuple.Create("3.5", executivas.Where(DoTerreo).ToList()), Tuple.Create("1.8", layouts.Where(DoTerreo).ToList()) })
        foreach (var v in grp.Item2) {
            var tv = TextosV(v);
            bool beiral = tv.Any(t => t.Contains("PROJECAO BEIRAL")), gas = tv.Any(t => t.Contains("CASA DE GAS")), casc = tv.Any(t => t.Contains("CASCATA"));
            if (roofs.Count == 0) R(grp.Item1, "PROJEÇÃO BEIRAL", FALTA, Onde(v), "[não achou] o projeto não tem telhado modelado", "modelar a cobertura e rodar " + grp.Item1);
            else R(grp.Item1, "PROJEÇÃO BEIRAL", beiral ? OK : FALTA, Onde(v), beiral ? "" : "[não rodada] texto não está na vista", beiral ? "" : grp.Item1);
            if (!temGas) R(grp.Item1, "CASA DE GÁS", FALTA, Onde(v), "[não achou] não há família nem ambiente de casa de gás no projeto (o arquiteto diz que todo projeto tem)", "modelar a casa de gás (VIZZE_CASA DE GÁS) e rodar " + grp.Item1);
            else R(grp.Item1, "CASA DE GÁS", gas ? OK : FALTA, Onde(v), gas ? "" : "[não rodada] texto não está na vista", gas ? "" : grp.Item1);
            if (!temCasc) R(grp.Item1, "CASCATA", NA, Onde(v), "[não vale aqui] não há cascata no projeto", "");
            else R(grp.Item1, "CASCATA", casc ? OK : FALTA, Onde(v), casc ? "" : "[não rodada] texto não está na vista", casc ? "" : grp.Item1);
        }
    var frente = new[] {
        Tuple.Create("LOCAL P/ LIGACAO", "ligação de água e energia", new[] { "HIDROMETRO", "PADRAO DE ENERGIA", "ENTRADA DE ENERGIA", "MEDIDOR" }),
        Tuple.Create("NUMERACAO PREDIAL", "numeração predial", new[] { "NUMERACAO" }),
        Tuple.Create("CAIXA DE CAPTACAO", "caixa de captação", new[] { "CAPTACAO" }),
        Tuple.Create("ARVORE", "árvore", new[] { "ARVORE" }),
        Tuple.Create("LAJE TECNICA", "acesso externo / laje técnica", new[] { "LAJE TECNICA", "ACESSO TECNICO" }) };
    bool temArvore = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_Planting).WhereElementIsNotElementType().GetElementCount() > 0;
    foreach (var v in executivas.Where(DoTerreo)) {
        var tv = TextosV(v);
        foreach (var it in frente) {
            bool txt = tv.Any(t => t.Contains(it.Item1)); bool el = nomesModelo.Any(n => it.Item3.Any(k => n.Contains(k))) || (it.Item1 == "ARVORE" && temArvore);
            if (txt) R("3.5", "texto vermelho da frente: " + it.Item2, OK, Onde(v), "", "");
            else if (!el) R("3.5", "texto vermelho da frente: " + it.Item2, FALTA, Onde(v), "[não achou] o elemento não está modelado: a rotina só escreve o texto onde acha o elemento", "modelar o elemento e rodar 3.5");
            else R("3.5", "texto vermelho da frente: " + it.Item2, FALTA, Onde(v), "[não rodada] o elemento existe, o texto não", "3.5 TEXTOS DA PLANTA EXECUTIVA");
        }
    }
    foreach (var v in layouts) {
        var tv = TextosV(v);
        bool muro = new FilteredElementCollector(document, v.Id).OfClass(typeof(Wall)).Cast<Wall>().Any(w => SemAc(w.WallType.Name).Contains("MURO"));
        bool hm = tv.Any(t => t.StartsWith("MURO H="));
        if (muro) R("1.8", "altura do muro (pelo nível da calçada)", hm ? OK : FALTA, Onde(v), hm ? (nCalcada == null ? "sem nível CALÇADA: a altura saiu pelo nível da vista — conferir" : "") : "[não rodada] sem texto \"MURO H=\"", hm ? "" : "1.8 TEXTOS DO LAYOUT");
        foreach (var proib in new[] { "CM DE ALTURA", "M DE ALTURA", "GRADE", "PORTAO ELEVA", "ARMARIO COM CHAVE", "BRACO ARTICULADO" })
            if (tv.Any(t => t.Contains(proib))) R("1.8", "textos que o layout NÃO leva (E6, E8, E9, E11)", FALTA, Onde(v), "[fora da regra] há texto com \"" + proib + "\" (altura de bancada, rótulo de elemento ou nota de mobiliário não vão no layout)", "apagar o texto à mão");
    }
} catch (Exception ex) { Erro("3.5", "textos da executiva e do layout", ex); }

/* 11. ralos: região 10 × 10 cm + "ponto do ralo" em todo banheiro, só no layout (E10) */
try {
    var chBan = new[] { "BANHEIRO", "WC", "BWC", "BANHO", "LAVABO" };
    foreach (var v in layouts) {
        var lv = v.GenLevel;
        var bans = ambientes.Where(r => r.LevelId == lv.Id && chBan.Any(k => System.Text.RegularExpressions.Regex.IsMatch(NomeAmb(r), @"\b" + k + @"\b"))).ToList();
        if (bans.Count == 0) { R("1.8", "ralos nos banheiros", NA, Onde(v), "[não vale aqui] não há banheiro neste pavimento", ""); continue; }
        var regs = new FilteredElementCollector(document, v.Id).OfClass(typeof(FilledRegion)).ToElements().Where(e => (e.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString() ?? "") == "SKILL RALO").ToList();
        int esperado = bans.Count * 2;
        if (regs.Count >= esperado) R("1.8", "ralos nos banheiros (2 por banheiro)", OK, Onde(v), regs.Count + " ralos em " + bans.Count + " banheiro(s)", "");
        else R("1.8", "ralos nos banheiros (2 por banheiro)", FALTA, Onde(v), regs.Count == 0 ? (TemNome("regiao_ralo", new[] { "VIZZE_PREENCHIMENTO PRETO" }) ? "[não rodada] nenhuma região de ralo na vista" : "[não achou] tipo de região VIZZE_PREENCHIMENTO PRETO não existe no projeto") : "[não achou] " + regs.Count + " de " + esperado + " ralos: banheiro sem vaso ou box encontrado (o relatório da 1.8 diz qual)", "1.8 TEXTOS DO LAYOUT (vaso = peça hidrossanitária; box = piso rebaixado ou chuveiro)");
    }
} catch (Exception ex) { Erro("1.8", "ralos", ex); }

/* 12. cortes: terra 1,50 m abaixo do térreo, cotas, identificadores; fachadas: cotas, níveis, faixa cinza, materiais */
try {
    var secoes = new FilteredElementCollector(document).OfClass(typeof(ViewSection)).Cast<ViewSection>().Where(v => !v.IsTemplate).ToList();
    var cortes = secoes.Where(v => SemAc(v.Name).Contains("CORTE")).ToList(); var fachadas = secoes.Where(v => SemAc(v.Name).Contains("FACHADA")).ToList();
    if (cortes.Count == 0) R("5.1", "cortes", FALTA, "", "[não achou] não há vista com CORTE no nome", "criar os cortes");
    foreach (var v in cortes) {
        var terra = new FilteredElementCollector(document, v.Id).OfClass(typeof(FilledRegion)).ToElements().Where(e => NomeTipo(e).Contains("TERRA")).ToList();
        if (terra.Count == 0) R("5.1", "terra 1,50 m abaixo do térreo", FALTA, Onde(v), TemNome("regiao_terra", new[] { "VIZZE_TERRA" }) ? "[não rodada] sem região de terra no corte" : "[não achou] tipo de região VIZZE_TERRA não existe no projeto", "5.1 TERRA E NÍVEL DA CALÇADA");
        else if (terreo != null) {
            double zMin = terra.Select(e => e.get_BoundingBox(v)).Where(b => b != null).Select(b => b.Min.Z).DefaultIfEmpty(double.NaN).Min();
            double esp = terreo.Elevation - 1.50 / 0.3048;
            if (double.IsNaN(zMin)) R("5.1", "terra 1,50 m abaixo do térreo", MAO, Onde(v), "motivo não identificado, conferir à mão (a região não tem caixa na vista)", "");
            else if (Math.Abs(zMin - esp) <= 0.05 / 0.3048) R("5.1", "terra 1,50 m abaixo do térreo", OK, Onde(v), "", "");
            else R("5.1", "terra 1,50 m abaixo do térreo", FALTA, Onde(v), "[fora da regra] fundo da terra a " + M2(terreo.Elevation - zMin) + " abaixo do térreo, esperado 1,50 m", "5.1 com \"refazer\"");
        }
        int nc = Cotas(v).Count; int ni = new FilteredElementCollector(document, v.Id).OfClass(typeof(IndependentTag)).GetElementCount() + NaVista(v, BuiltInCategory.OST_MaterialTags).Count;
        R("5.2", "cadeias de cota do corte", nc > 0 ? MAO : FALTA, Onde(v), nc > 0 ? nc + " cotas: conferir à mão a sequência piso → forro → laje → cobertura" : "[não rodada] nenhuma cota no corte", nc > 0 ? "" : "5.2 COTAS VERTICAIS DOS CORTES");
        R("5.3", "identificadores nos cortes", ni > 0 ? OK : FALTA, Onde(v), ni > 0 ? ni + " identificadores" : "[não rodada] nenhum identificador no corte", ni > 0 ? "" : "5.3 e 5.5");
    }
    foreach (var v in fachadas) {
        int nc = Cotas(v).Count; int nn = NNiveis(v) + NaVista(v, BuiltInCategory.OST_Levels).Count;
        bool cinza = new FilteredElementCollector(document, v.Id).OfClass(typeof(FilledRegion)).ToElements().Any(e => (e.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString() ?? "") == "SKILL CINZA" || NomeTipo(e).Contains("CINZA"));
        R("5.6", "cotas e níveis da fachada", nc > 0 && nn > 0 ? MAO : FALTA, Onde(v), nc > 0 && nn > 0 ? nc + " cotas e " + nn + " níveis: conferir à mão piso → muro → pavimentos → platibanda" : "[não rodada] " + (nc == 0 ? "sem cotas " : "") + (nn == 0 ? "sem níveis" : ""), nc > 0 && nn > 0 ? "" : "5.6");
        R("5.1", "faixa cinza da calçada até NA − 1,50 m (C18)", cinza ? OK : FALTA, Onde(v), cinza ? "" : TemNome("regiao_cinza", new[] { "VIZZE_CINZA" }) ? "[não rodada] sem faixa cinza na fachada" : "[não achou] tipo de região VIZZE_CINZA não existe no projeto", cinza ? "" : "5.1 TERRA E NÍVEL DA CALÇADA");
        int nm = NaVista(v, BuiltInCategory.OST_MaterialTags).Count + textos.Count(tx => tx.V == v.Id);
        R("5.4", "identificação dos materiais", nm > 0 ? OK : FALTA, Onde(v), nm > 0 ? "" : "[não rodada] nenhuma identificação de material", nm > 0 ? "" : "5.4");
    }
} catch (Exception ex) { Erro("5.1", "cortes e fachadas", ex); }

/* 13. tomadas e iluminação: alturas 0,30 / 1,10 / 2,40, cotas, número do comando, Switch ID */
try {
    var tomadas = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_ElectricalFixtures).WhereElementIsNotElementType().ToElements();
    if (tomadas.Count == 0) R("6.1", "pontos de tomada", NA, "", "[não vale aqui] nenhum ponto de tomada modelado", "");
    else {
        var alturas = new[] { 0.30, 1.10, 2.40 };
        var fora = tomadas.Select(e => e.get_Parameter(BuiltInParameter.INSTANCE_ELEVATION_PARAM)).Where(p => p != null).Select(p => p.AsDouble() * 0.3048).Where(h => !alturas.Any(a => Math.Abs(a - h) < 0.005)).ToList();
        R("6.3", "alturas 0,30 / 1,10 / 2,40 m (outras = ponto especial com texto vermelho)", fora.Count == 0 ? OK : MAO, "", fora.Count == 0 ? tomadas.Count + " pontos" : fora.Count + " ponto(s) com outra altura (" + string.Join(", ", fora.Select(h => h.ToString("0.00", cult)).Distinct().Take(6)) + " m): conferir se têm o texto vermelho de ponto especial", "6.3 TEXTOS DE TOMADAS E ILUMINAÇÃO");
    }
    foreach (var v in Plantas("TOMADA").Concat(Plantas("ILUMINA")).Where(x => !SemAc(x.Name).Contains("EXTERNA"))) {
        int nc = Cotas(v).Count; var ac = SemAc(v.Name).Contains("TOMADA") ? "6.1" : "6.2";
        R(ac, "cadeias de cota dos pontos", nc > 0 ? MAO : FALTA, Onde(v), nc > 0 ? nc + " cotas: conferir à mão se cada ponto está cotado" : "[não rodada] nenhuma cota na vista", nc > 0 ? "" : ac);
    }
    var lums = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_LightingFixtures).WhereElementIsNotElementType().ToElements();
    int semNum = lums.Count(e => !System.Text.RegularExpressions.Regex.IsMatch(e.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString() ?? "", @"^\s*\d+\s*$"));
    if (lums.Count > 0) R("6.3b", "número do comando (Comentários) nas luminárias", semNum == 0 ? OK : FALTA, "", semNum == 0 ? "" : "[não achou] " + semNum + " de " + lums.Count + " luminárias sem número em Comentários", semNum == 0 ? "" : "preencher Comentários com o número do comando e rodar 6.3b");
    var inter = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_LightingDevices).WhereElementIsNotElementType().ToElements();
    int semId = inter.Count(e => string.IsNullOrWhiteSpace(e.get_Parameter(BuiltInParameter.RBS_ELEC_SWITCH_ID_PARAM)?.AsString()));
    if (inter.Count > 0) R("6.3b", "Switch ID dos interruptores", semId == 0 ? OK : MAO, "", semId == 0 ? "" : semId + " de " + inter.Count + " interruptores sem Switch ID: a rotina liga pelo mais próximo no ambiente — conferir", semId == 0 ? "" : "preencher Switch ID nos interruptores");
} catch (Exception ex) { Erro("6.3", "tomadas e iluminação", ex); }

/* 14. forro, paginação e soleiras, pintura */
try {
    foreach (var v in Plantas("FORRO")) {
        int nAmb = ambientes.Count(r => r.LevelId == v.GenLevel.Id); int nTx = TextosV(v).Count(t => t.Contains("FORRO="));
        bool okF = nAmb > 0 && nTx >= nAmb;
        R("6.4", "texto do forro em cada ambiente", okF ? OK : FALTA, Onde(v), okF ? nTx + " textos" : "[" + (nTx == 0 ? "não rodada" : "não achou") + "] " + nTx + " textos para " + nAmb + " ambientes (ambiente sem forro modelado fica sem texto)", okF ? "" : "6.4 TEXTOS DO FORRO");
    }
    bool temSol = new FilteredElementCollector(document).OfClass(typeof(Floor)).Cast<Floor>().Any(f => SemAc(f.Name).Contains("SOLEIRA"));
    foreach (var v in Plantas("PAGINA")) {
        int nSim = NaVista(v, BuiltInCategory.OST_GenericAnnotation).Count(e => NomeTipo(e).Contains("PAGINA")); bool sol = TextosV(v).Any(t => t.Contains("SOLEIRA"));
        R("6.5", "símbolo de paginação", nSim > 0 ? OK : FALTA, Onde(v), nSim > 0 ? nSim + " símbolos" : TemNome("simbolo_paginacao_piso", new[] { "VIZZE_SÍMBOLO PAGINAÇÃO PISO 2" }) ? "[não rodada] nenhum símbolo na vista" : "[não achou] família VIZZE_SÍMBOLO PAGINAÇÃO PISO 2 não carregada", nSim > 0 ? "" : "6.5 TEXTOS DA PAGINAÇÃO");
        if (!temSol) R("6.5", "soleiras", NA, Onde(v), "[não vale aqui] nenhum piso com SOLEIRA no tipo", "");
        else R("6.5", "soleiras", sol ? OK : FALTA, Onde(v), sol ? "" : "[não rodada] há soleira modelada e nenhum texto SOLEIRA", sol ? "" : "6.5");
    }
    var pint = Plantas("PINTURA");
    if (pint.Count == 0) R("6.5b", "caderno de pintura", FALTA, "", "[não achou] não há planta com PINTURA no nome", "criar a planta de pintura (nome com PINTURA) e rodar 6.5b");
    foreach (var v in pint) { bool lp = TextosV(v).Any(t => t.Contains("LEGENDA PINTURA")); R("6.5b", "legenda de pintura", lp ? OK : FALTA, Onde(v), lp ? "" : "[não rodada] sem \"LEGENDA PINTURA\"", lp ? "" : "6.5b"); }
} catch (Exception ex) { Erro("6.4", "forro, paginação e pintura", ex); }

/* 15. hidro e gás: planta, legenda e folha */
try {
    var hid = Plantas("HIDRO E GAS");
    if (hid.Count == 0) R("7.5", "planta de hidro e gás", FALTA, "", "[não rodada] não há planta HIDRO E GÁS", "7.5 FOLHA HIDRO E GÁS");
    foreach (var v in hid) R("7.5", "planta de hidro em folha", folhaDe.ContainsKey(v.Id) ? OK : FALTA, Onde(v), folhaDe.ContainsKey(v.Id) ? "" : "[não rodada] vista não está em nenhuma folha", folhaDe.ContainsKey(v.Id) ? "" : "7.5");
    var legH = new FilteredElementCollector(document).OfClass(typeof(View)).Cast<View>().FirstOrDefault(v => v.ViewType == ViewType.Legend && SemAc(v.Name) == "LEGENDA HIDRO E GAS");
    if (hid.Count > 0) { bool okL = legH != null && folhaDe.ContainsKey(legH.Id); R("6.6", "legenda da planta de hidro", okL ? OK : FALTA, legH != null ? Onde(legH) : "", okL ? "" : legH == null ? "[não rodada] não há \"LEGENDA HIDRO E GÁS\"" : "[não rodada] legenda fora de folha", okL ? "" : "6.6 LEGENDA DA PLANTA DE HIDRO E GÁS"); }
    if (!TemNome("ponto_esgoto", new[] { "VIZZE_PONTO ESGOTO" })) R("6.6", "símbolo de esgoto na legenda", MAO, "", "[não achou] o template não tem símbolo de esgoto: a linha da legenda sai só com o texto", "criar VIZZE_PONTO ESGOTO no template");
} catch (Exception ex) { Erro("6.6", "hidro", ex); }

/* 16. folhas: 2 cortes/fachadas + 2 perspectivas; folha 2 = cobertura + maquetes; bancadas em até 2 folhas */
try {
    foreach (var s in folhas) {
        var vs = s.GetAllPlacedViews().Select(id => document.GetElement(id) as View).Where(v => v != null).ToList();
        int nCF = vs.Count(v => v is ViewSection && (SemAc(v.Name).Contains("CORTE") || SemAc(v.Name).Contains("FACHADA"))); int n3d = vs.Count(v => v is View3D);
        bool okCF = nCF <= 2 && n3d == 2;
        if (nCF > 0) R(vs.Any(v => SemAc(v.Name).Contains("CORTE")) ? "7.2b" : "7.2c", "2 cortes/fachadas + 2 perspectivas por folha", okCF ? OK : FALTA, "folha " + s.SheetNumber, okCF ? "" : "[fora da regra] " + nCF + " cortes/fachadas e " + n3d + " perspectiva(s); esperado até 2 + 2" + (n3d == 0 ? " (sem vista 3D na folha)" : ""), okCF ? "" : "7.2b / 7.2c");
        if (vs.Any(v => v is ViewPlan && SemAc(v.Name).Contains("COBERTURA"))) { bool maq = vs.Any(v => v is View3D && SemAc(v.Name).Contains("MAQUETE"));
            R("7.2", "folha 2 = cobertura + maquetes eletrônicas", maq ? OK : FALTA, "folha " + s.SheetNumber, maq ? "a imagem da maquete (raster) vai à mão: conferir" : "[não achou] sem vista 3D com MAQUETE no nome na folha da cobertura", maq ? "" : "criar a vista 3D \"MAQUETE\" e rodar 7.2"); }
    }
    var fb = folhas.Where(s => s.GetAllPlacedViews().Select(id => document.GetElement(id) as View).Any(v => v != null && SemAc(v.Name).Contains("BANCADA"))).ToList();
    if (fb.Count == 0) R("9.1", "bancadas em até 2 folhas", NA, "", "[não vale aqui] nenhuma montagem de bancada em folha (se o projeto tem bancadas, a rotina não rodou)", "9.1 se houver bancadas");
    else R("9.1", "bancadas em até 2 folhas", fb.Count <= 2 ? OK : FALTA, string.Join(", ", fb.Select(s => s.SheetNumber)), fb.Count <= 2 ? "" : "[fora da regra] " + fb.Count + " folhas de bancada; esperado até 2 (a rotina reduz a escala até 1:100 e só então divide)", fb.Count <= 2 ? "" : "9.1");
} catch (Exception ex) { Erro("7.1", "folhas", ex); }

/* 17. áreas e parâmetros do carimbo (resposta 26 + C6) */
try {
    var tbx = folhas.Select(s => new FilteredElementCollector(document, s.Id).OfCategory(BuiltInCategory.OST_TitleBlocks).FirstElement()).FirstOrDefault(x => x != null);
    var fontes = new List<Element> { pi }; if (tbx != null) fontes.Add(tbx);
    foreach (var ch in new[] { "TAXA OCUPA", "TAXA PERMEA", "COEFICIENTE", "AREA CONSTRUIDA", "AREA PERMEAVEL", "AREA DO LOTE" }) {
        var ps = fontes.SelectMany(f => f.Parameters.Cast<Parameter>()).Where(p => p.Definition != null && SemAc(p.Definition.Name).Contains(ch)).ToList();
        if (ps.Count == 0) { R("2.1", "carimbo: " + ch.ToLower(), MAO, "", "motivo não identificado, conferir à mão: nenhum parâmetro com \"" + ch + "\" no carimbo nem nas Informações do projeto", ""); continue; }
        bool cheio = ps.Any(p => { var s = p.StorageType == StorageType.String ? p.AsString() : p.AsValueString(); return !string.IsNullOrWhiteSpace(s) && s.Trim() != "0" && !s.StartsWith("0,00") && !s.StartsWith("0.00"); });
        R("2.1", "carimbo: " + ch.ToLower(), cheio ? OK : FALTA, ps[0].Definition.Name, cheio ? "" : "[não rodada] parâmetro vazio", cheio ? "" : "2.1 HACHURAS E LEGENDA (preenche áreas e índices)");
    }
} catch (Exception ex) { Erro("2.1", "carimbo", ex); }

/* 18. nomes antigos ainda em uso (config\nomenclatura.json) */
try {
    if (__nomesVZ.Count == 0) R("—", "nomes do padrão VIZZE_", MAO, "", "motivo não identificado, conferir à mão: config\\nomenclatura.json não achado nesta máquina", "");
    foreach (var kv in __nomesVZ) {
        if (kv.Value.Length < 2 || kv.Key.EndsWith("_prefixo")) continue;
        bool novo = nomesDoc.Contains(SemAc(kv.Value[0])); var antigos = kv.Value.Skip(1).Where(a => nomesDoc.Contains(SemAc(a))).ToList();
        if (antigos.Count > 0) R("—", "nome antigo em uso: " + kv.Key, FALTA, "", "[fora da regra] achado \"" + string.Join("\", \"", antigos) + "\"" + (novo ? " junto com o novo" : ", sem o novo") + " \"" + kv.Value[0] + "\"", "renomear para o padrão VIZZE_ (00_padronizar_nomes)");
    }
} catch (Exception ex) { Erro("—", "nomes antigos", ex); }

/* 19. folhas e tabelas vazias (a lista está nos blocos BLOQUEIA e CORRIGIR) */
int fVazias = bloqueia.Count(x => x.Contains("está vazia")), tVazias = corrigir.Count(x => x.Contains("sem itens"));
R("7.7", "folhas vazias", fVazias == 0 ? OK : FALTA, "", fVazias == 0 ? "" : "[fora da regra] " + fVazias + " folha(s) sem vista nem tabela (lista em BLOQUEIA)", fVazias == 0 ? "" : "7.7 APAGAR FOLHAS VAZIAS");
R("3.7", "tabelas vazias", tVazias == 0 ? OK : FALTA, "", tVazias == 0 ? "" : "[não achou] " + tVazias + " tabela(s) sem itens (lista em CORRIGIR)", tVazias == 0 ? "" : "conferir o filtro da tabela ou apagá-la");

var sb = new System.Text.StringBuilder();
sb.AppendLine("CONFERÊNCIA FINAL — " + document.Title + (prefixo != "" ? " (folhas \"" + prefixo + "…\")" : ""));
sb.AppendLine(bloqueia.Count == 0 ? "Pronto para emitir" + (corrigir.Count > 0 ? ", com " + corrigir.Count + " item(ns) a corrigir." : ".") : "⛔ " + bloqueia.Count + " bloqueio(s): não emitir antes de resolver.");
if (bloqueia.Count > 0) { sb.AppendLine("\nBLOQUEIA"); foreach (var x in bloqueia) sb.AppendLine("  • " + x); }
if (corrigir.Count > 0) { sb.AppendLine("\nCORRIGIR"); foreach (var x in corrigir) sb.AppendLine("  • " + x); }
if (atencao.Count > 0) { sb.AppendLine("\nATENÇÃO"); foreach (var x in atencao) sb.AppendLine("  • " + x); }
if (checklist.Count > 0) { sb.AppendLine("\nATENÇÃO — CHECKLIST EXECUTIVO (procura por nome; confira na prancha)"); foreach (var x in checklist) sb.AppendLine("  • " + x); }
if (ok.Count > 0) { sb.AppendLine("\nOK"); foreach (var x in ok) sb.AppendLine("  • " + x); }
sb.AppendLine("\nREGRAS DO ARQUITETO (09/12/2026) — por ação do menu");
foreach (var g in regras.GroupBy(x => x[0]).OrderBy(g => g.Key == "—" ? "~" : g.Key)) {
    sb.AppendLine("\n[" + g.Key + "]");
    foreach (var x in g) sb.AppendLine("  " + x[2] + " · " + x[1] + (x[3] != "" ? " · " + x[3] : "") + (x[4] != "" ? " · " + x[4] : "") + (x[5] != "" ? " → resolve: " + x[5] : ""));
}
sb.AppendLine("\nRESUMO: " + string.Join(" · ", new[] { OK, FALTA, NA, MAO }.Select(e => e + " " + regras.Count(x => x[2] == e))));
var faltas = regras.Where(x => x[2] == FALTA || x[2] == MAO).ToList();
if (faltas.Count > 0) {
    sb.AppendLine("\nFALTAS AGRUPADAS POR MOTIVO (o que resolve mais coisas de uma vez)");
    Func<string, string> Grupo = m => { var mm = System.Text.RegularExpressions.Regex.Match(m, @"\[[^\]]+\]"); return mm.Success ? mm.Value : m.StartsWith("motivo não identificado") ? "[motivo não identificado]" : "[conferir à mão]"; };
    foreach (var g in faltas.GroupBy(x => Grupo(x[4])).OrderByDescending(g => g.Count())) {
        sb.AppendLine("  " + g.Key + " — " + g.Count() + " item(ns)");
        foreach (var r2 in g.GroupBy(x => x[5]).OrderByDescending(r2 => r2.Count())) sb.AppendLine("     " + r2.Count() + " × " + (r2.Key == "" ? "(sem rotina: conferir à mão)" : r2.Key) + " — " + string.Join("; ", r2.Select(x => x[1]).Distinct().Take(4)));
    }
}
if (log.Length > 0) sb.AppendLine("\n" + log.ToString().TrimEnd());
return sb.ToString();
