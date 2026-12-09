// SKILL EXECUTIVO REVIT — Fase 5: cria as vistas que FALTAM para uma folha, antes de montá-la (regra 27/11/2026:
//   "ao criar as folhas, as vistas que não existirem devem ser criadas"). Só cria o que não existe — nunca duplica nem
//   refaz vista existente (a situação, por exemplo, seria apagada e redesenhada pelo 05_situacao.cs).
// send_code_to_revit · transactionMode "none" · precisa do suplemento VZ Executivo carregado (usa o compilador dele) e da
//   rotinas achadas pelo suplemento (pasta-base no PC de desenvolvimento; rotinas baixadas do GitHub nos PCs dos usuários).
// parameters[0] = folha: executivo | cobertura | cortes | fachadas | forro | paginacao | iluminacao | ar | hidro
// parameters[1] = dados "chave=valor" separados por ";" (vazios são ignorados):
//   lote, quadra, rua, dist_esquina, rua_esquina, lado_esquina (D/E), viz_esq, viz_dir (listas com ","), cardeal, largura_rua
//   amb_ilum  = ambientes com vista de iluminação  ("COZINHA,SALA DE ESTAR=SALAS")   — folha forro
//   amb_pag   = ambientes com paginação ampliada   ("BANHEIRO SOCIAL,COZINHA")       — folha paginacao
//   pavimento = TERREO | SUPERIOR … (forro e paginação: vistas só daquele pavimento — informativo)
// O que cada folha garante:
//   executivo/iluminacao/ar/hidro/forro/paginacao/cobertura → 05_plantas.cs (cria só as plantas que faltam);
//   iluminacao/forro/paginacao/ar/hidro → + 05_recortar_plantas.cs (recorte no lote + 1 m nas que estão sem recorte)
//   cobertura → + PLANTA DE SITUAÇÃO (05_situacao.cs) se não existir e se houver lote, quadra, rua e esquina
//   cortes    → 05_propor_cortes.cs se não houver nenhum CORTE; 05_perspectivas.cs (pula as existentes); 05_terra_cortes.cs
//   fachadas  → 05_criar_fachadas.cs para as fachadas do escritório que faltam (e a planta que hospeda os marcadores); 05_perspectivas.cs
//   forro     → nada além da planta (resposta C4 do arquiteto, 09/12/2026: folha do forro sem elevações de iluminação)
//   paginacao → 05_vistas_ambientes.cs "paginacao" só para os ambientes de amb_pag sem "PAGINAÇÃO DE PISO <nome>"
// No fim: região de recorte oculta em todas as vistas (o recorte continua valendo).
// Cada script chamado tem a sua transação (Ctrl+Z desfaz; no menu tudo vira uma ação só). Não salva.
Func<int, string> P = i => parameters != null && parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
var doc = document;
var folha = P(0).ToLower();
var dados = P(1).Split(';').Select(x => x.Split(new[] { '=' }, 2)).Where(x => x.Length == 2 && x[1].Trim() != "").ToDictionary(x => x[0].Trim().ToLower(), x => x[1].Trim());
Func<string, string> D = k => dados.TryGetValue(k, out var v) ? v : "";
Func<string, string> Sem = s => new string((s ?? "").Normalize(System.Text.NormalizationForm.FormD).Where(ch => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray()).ToUpper();
var log = new System.Text.StringBuilder();
// onde está cada rotina: pelo suplemento (VZExecutivo.Catalogo.ArquivoScript — pasta-base no PC de desenvolvimento, rotinas
// baixadas do GitHub nos PCs dos usuários); suplemento antigo, sem esse método → pasta-base do config.json
var asm = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "VZExecutivo");
if (asm == null) return "ERRO: suplemento VZ Executivo não carregado no Revit.";
var compilar = asm.GetType("VZExecutivo.Executor").GetMethod("Compilar");
var arqScript = asm.GetType("VZExecutivo.Catalogo")?.GetMethod("ArquivoScript");
string pastaCfg = null;
try {
    var cfg = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SkillExecutivoRevit", "config.json");
    if (System.IO.File.Exists(cfg)) { var m = System.Text.RegularExpressions.Regex.Match(System.IO.File.ReadAllText(cfg), "\"pastaBase\"\\s*:\\s*\"([^\"]*)\""); if (m.Success) pastaCfg = System.IO.Path.Combine(m.Groups[1].Value.Replace("\\\\", "\\"), "skill", "scripts"); }
} catch { }
Func<string, string> Arq = nome => {
    var achado = arqScript != null ? arqScript.Invoke(null, new object[] { nome }) as string : null;
    if (achado == null && pastaCfg != null && System.IO.File.Exists(System.IO.Path.Combine(pastaCfg, nome))) achado = System.IO.Path.Combine(pastaCfg, nome);
    return achado;
};
if (Arq("05_plantas.cs") == null) return "ERRO: rotinas não encontradas — reinstale o VZ Executivo ou clique em Recarregar menu.";
Func<string, string[], string> Rodar = (script, pars) => {
    var arq = Arq(script);
    if (arq == null) { log.AppendLine("⚠ rotina não encontrada: " + script); return ""; }
    var mi = (System.Reflection.MethodInfo)compilar.Invoke(null, new object[] { arq });
    var r = mi.Invoke(null, new object[] { doc, pars.Cast<object>().ToArray() });
    var txt = (r?.ToString() ?? "").Trim();
    log.AppendLine("▸ " + script + ": " + string.Join(" | ", txt.Split('\n').Select(l => l.Trim()).Where(l => l != "").Take(14)));
    return txt;
};
Func<IEnumerable<View>> Vistas = () => new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>().Where(v => !v.IsTemplate);
Func<string, bool> Existe = nome => Vistas().Any(v => Sem(v.Name) == Sem(nome));
Func<string, int> Comeca = pre => Vistas().Count(v => Sem(v.Name).StartsWith(Sem(pre)) && v.ViewType != ViewType.Legend && v.ViewType != ViewType.Schedule);
var pavBase = new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>().Where(l => Sem(l.Name).StartsWith("PAV.") && Sem(l.Name).EndsWith("N.A")).OrderBy(l => l.Elevation).FirstOrDefault();

var plantas = new[] { "executivo", "iluminacao", "ar", "hidro", "forro", "paginacao", "cobertura" };
if (plantas.Contains(folha)) Rodar("05_plantas.cs", new[] { "", "VIZZE_" });
// plantas sem recorte não cabem na folha: recorta no lote + 1 m (só as que estão sem recorte)
if (new[] { "iluminacao", "forro", "paginacao", "ar", "hidro" }.Contains(folha)) Rodar("05_recortar_plantas.cs", new[] { "", "" });

if (folha == "cobertura") {
    if (Existe("PLANTA DE SITUAÇÃO")) log.AppendLine("PLANTA DE SITUAÇÃO: já existe (mantida)");
    else if (D("lote") == "" || D("rua") == "" || D("dist_esquina") == "" || D("rua_esquina") == "") log.AppendLine("⚠ PLANTA DE SITUAÇÃO não existe e faltam dados (lote, rua, distância e rua da esquina) — preencha e rode de novo");
    else Rodar("05_situacao.cs", new[] { "PLANTA DE SITUAÇÃO", D("lote"), D("quadra"), D("rua"), D("dist_esquina"), D("rua_esquina"), D("lado_esquina") == "" ? "D" : D("lado_esquina"),
        D("viz_esq").Replace(",", ";"), D("viz_dir").Replace(",", ";"), D("cardeal"), D("largura_rua") == "" ? "12" : D("largura_rua"), "" });
}
if (folha == "cortes") {
    var nCortes = Vistas().Count(v => v.ViewType == ViewType.Section && (Sem(v.Name).StartsWith("CORTE ") || System.Text.RegularExpressions.Regex.IsMatch(v.Name.Trim(), "^[A-Z]$")));   // cortes "A".."D" ou "CORTE A"
    if (nCortes > 0) log.AppendLine("cortes: " + nCortes + " já existem (mantidos)");
    else Rodar("05_propor_cortes.cs", new[] { "", "VIZZE_CORTE EXECUTIVO", "", "50", "" });
    if (Comeca("FACHADA") > 0) Rodar("05_perspectivas.cs", new[] { "", "auto", "", "" });
    else log.AppendLine("perspectivas: precisam das fachadas — crie a folha das fachadas e rode de novo");
    Rodar("05_terra_cortes.cs", new[] { "", "", "refazer" });
}
if (folha == "fachadas") {
    // as 4 do escritório; se o projeto já tem só algumas delas, cria as que faltam (as existentes ficam como estão). Se usa
    // outros nomes de fachada ("FACHADA LESTE"…), não mexe. 05_criar_fachadas.cs cria a planta do térreo se ela não existir.
    var padrao = new[] { "FACHADA FRONTAL", "FACHADA POSTERIOR", "FACHADA LATERAL DIREITA", "FACHADA LATERAL ESQUERDA" };
    var existentes = Vistas().Where(v => v.ViewType == ViewType.Elevation && Sem(v.Name).StartsWith("FACHADA")).Select(v => Sem(v.Name).Trim()).ToList();
    var faltam = padrao.Where(n => !existentes.Contains(Sem(n))).ToList();
    var outros = existentes.Any(n => !padrao.Any(pd => n == Sem(pd) || n.StartsWith(Sem(pd) + " ")));
    if (faltam.Count == 0) log.AppendLine("fachadas: as 4 já existem (mantidas)");
    else if (existentes.Count > 0 && outros) log.AppendLine("fachadas: " + existentes.Count + " já existem com nomes do projeto (mantidas)");
    else {
        if (existentes.Count > 0) log.AppendLine("fachadas: faltavam " + string.Join(", ", faltam) + " — criando");
        Rodar("05_criar_fachadas.cs", new[] { "", "VIZZE_ELEVAÇÃO FACHADA", pavBase != null ? pavBase.Name : "", "50", "" });
    }
    Rodar("05_perspectivas.cs", new[] { "", "auto", "", "" });   // laterais (precisam só da FACHADA FRONTAL); as dos cortes, se houver cortes
}
Func<string, List<string>> Lista = s => s.Split(',').Select(x => x.Trim()).Where(x => x != "").ToList();
Func<string, string> Exib = item => item.Contains("=") ? item.Split('=')[1].Trim() : item.Trim();
if (folha == "forro" && false) {
    var faltam = Lista(D("amb_ilum")).Where(a => !Existe(Exib(a))).ToList();
    if (D("amb_ilum") == "") log.AppendLine("vistas de iluminação: nenhum ambiente informado (campo \"Ambientes com vista de iluminação\")");
    else if (faltam.Count == 0) log.AppendLine("vistas de iluminação: todas já existem");
    else Rodar("05_vistas_ambientes.cs", new[] { "iluminacao", "", string.Join(";", faltam), "", "", "VIZZE_" });
}
if (folha == "paginacao") {
    var faltam = Lista(D("amb_pag")).Where(a => !Existe("PAGINAÇÃO DE PISO " + Exib(a))).ToList();
    if (D("amb_pag") == "") log.AppendLine("paginação ampliada: nenhum ambiente informado (campo \"Ambientes com paginação ampliada\")");
    else if (faltam.Count == 0) log.AppendLine("paginação ampliada: todas já existem");
    else Rodar("05_vistas_ambientes.cs", new[] { "paginacao", "", string.Join(";", faltam), "", "", "VIZZE_" });
}
if (!plantas.Contains(folha) && folha != "cortes" && folha != "fachadas") return "ERRO: folha desconhecida: " + folha;
// região de recorte sempre OCULTA em todas as vistas (regra do arquiteto, 30/11/2026) — o recorte continua valendo; o Revit
// cria cortes e elevações com a região visível
int nRec = 0;
using (var tRec = new Transaction(doc, "Skill: região de recorte oculta")) { tRec.Start();
    foreach (var vr in new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>()) {
        if (vr.ViewType == ViewType.DrawingSheet || vr.ViewType == ViewType.Schedule || vr.ViewType == ViewType.Legend || vr.ViewType == ViewType.ProjectBrowser || vr.ViewType == ViewType.SystemBrowser || vr.ViewType == ViewType.Internal) continue;
        var pr = vr.get_Parameter(BuiltInParameter.VIEWER_CROP_REGION_VISIBLE); if (pr == null || pr.IsReadOnly || pr.AsInteger() == 0) continue;
        try { pr.Set(0); nRec++; } catch { }
    }
    tRec.Commit(); }
if (nRec > 0) log.AppendLine("região de recorte ocultada em " + nRec + " vista(s)");
return log.ToString();
