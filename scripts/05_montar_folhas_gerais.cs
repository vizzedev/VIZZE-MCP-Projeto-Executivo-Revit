// SKILL EXECUTIVO REVIT — Fase 5.5: montagem das folhas gerais do caderno ARQ (1/7, 2/7, 5/7, ar, hidro, ilumext)
// send_code_to_revit · transactionMode "none"
// parameters[0] = folha: "1/7" (planta executiva + implantação + tabelas de esquadrias),
//                 "2/7" (cobertura + maquetes eletrônicas — resposta C3 do arquiteto, 09/12/2026; antes cobertura + situação), "5/7" (iluminação e tomadas + tabela luminotécnica) ou as complementares do
//                 checklist: "ar" (ar-condicionado), "hidro" (pontos de hidráulica e gás), "ilumext" (iluminação externa)
// parameters[1] = "auto:<chave>" (menu: folha do grupo EXECUTIVO pela ordem do caderno, 05_folha_destino.cs) ou número da folha a criar/usar (ex.: "1/7"; em teste "SKILL 1/7")
// parameters[2] = prefixo das vistas criadas pela skill ("" no uso real; "SKILL " em teste)
// parameters[3] = pavimento(s) das plantas, separados por ";" (padrão "TERREO"; ex.: "TERREO;SUPERIOR" tenta os dois na mesma folha)
// parameters[4] = "empilhar" para não usar o layout em duas colunas nem o lado a lado dos pavimentos
// parameters[5] = "testar": monta, confere se coube e DESFAZ tudo — devolve "COUBE" ou "NAO_COUBE" na 1ª linha
//                 (usado para decidir se dois pavimentos dividem a folha ou se cada um vai numa folha)
//
// Vários pavimentos (regra do escritório): em geral um pavimento por folha; se couber, dois na mesma folha.
// A implantação, a situação e as tabelas só entram na folha que tem o pavimento mais baixo (não se repetem).
// O número da folha é livre (o plano do caderno numera i/N pela quantidade final de folhas); o nome vira "PRANCHA <i>".
//
// Regra (extraída do projeto de referência): blocos empilhados de cima para baixo; cada bloco = planta + legendas à direita
// (se não couberem à direita, descem para baixo da planta, à esquerda); tabelas numa linha na base, da esquerda para a direita.
// A planta que passa por cima do carimbo sobe até a base dela ficar acima dele. Legendas e tabelas podem repetir em várias folhas.
// Relatório: o que faltou, tabelas sem itens (modelo ainda sem portas/janelas/luminárias) e conferência de área útil.
Func<int, string> P = i => parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
var gab = P(0); var numero = P(1); var prefixo = parameters.Length > 2 ? ((parameters[2] as string) ?? "") : "";
string __destino = "";
if ((numero ?? "").StartsWith("auto:")) {   // regra 27/11/2026: folha do grupo EXECUTIVO (05_folha_destino.cs), nunca folha solta
    // rotina 05_folha_destino.cs: pelo suplemento (Catalogo.ArquivoScript); suplemento antigo → pasta-base do config.json
    var __asm = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "VZExecutivo");
    if (__asm == null) return "ERRO: o número automático da folha precisa do suplemento VZ Executivo";
    var __arq = __asm.GetType("VZExecutivo.Catalogo")?.GetMethod("ArquivoScript")?.Invoke(null, new object[] { "05_folha_destino.cs" }) as string;
    if (__arq == null) { try { var __cfg = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SkillExecutivoRevit", "config.json"); var __m = System.Text.RegularExpressions.Regex.Match(System.IO.File.ReadAllText(__cfg), "\"pastaBase\"\\s*:\\s*\"([^\"]*)\""); if (__m.Success) { var __c = System.IO.Path.Combine(__m.Groups[1].Value.Replace("\\\\", "\\"), "skill", "scripts", "05_folha_destino.cs"); if (System.IO.File.Exists(__c)) __arq = __c; } } catch { } }
    if (__arq == null) return "ERRO: rotina 05_folha_destino.cs não encontrada — clique em Recarregar menu";
    var __mi = (System.Reflection.MethodInfo)__asm.GetType("VZExecutivo.Executor").GetMethod("Compilar").Invoke(null, new object[] { __arq });
    var __r = (__mi.Invoke(null, new object[] { document, new object[] { numero.Substring(5) } }) ?? "").ToString().Split(new[] { '|' }, 2);
    __destino = __r.Length > 1 ? __r[1] : "";
    if (__r[0].Trim() == "") return "Folha não montada: " + __destino;
    numero = __r[0].Trim();
}

// pavimentos na folha: aceita "TERREO;SUPERIOR" ou "Térreo, Superior" (sem acento, ; ou ,)
var pavsFolha = (P(3) != "" ? new string(P(3).Normalize(System.Text.NormalizationForm.FormD).Where(ch => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray()).ToUpper() : "TERREO").Split(new[] { ';', ',' }).Select(x => x.Trim()).Where(x => x != "").ToList();
bool testar = P(5).ToLower() == "testar";
// pavimentos do modelo (níveis "PAV. X N.A" com ambientes), do mais baixo para o mais alto
var roomsP = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_Rooms).WhereElementIsNotElementType().Cast<Autodesk.Revit.DB.Architecture.Room>().Where(r => r.Area > 0).ToList();
var pavsModelo = new FilteredElementCollector(document).OfClass(typeof(Level)).Cast<Level>().Where(l => l.Name.ToUpper().StartsWith("PAV.") && l.Name.ToUpper().Contains("N.A") && roomsP.Any(r => r.LevelId == l.Id))
    .OrderBy(l => l.Elevation).Select(l => l.Name.Substring(4).Replace("N.A", "").Trim().ToUpper()).ToList();
bool temMaisBaixo = pavsModelo.Count == 0 || pavsFolha.Contains(pavsModelo[0]);
bool variosPav = pavsModelo.Count > 1;
string sufixoPav = variosPav ? " - PAVIMENTO " + string.Join(" E ", pavsFolha) : "";
var mNum = System.Text.RegularExpressions.Regex.Match(numero, @"(\d+)\s*/");
Func<double, double> MM = v => v / 304.8; Func<double, double> ToMM = v => v * 304.8;
var log = new System.Text.StringBuilder();
// blocos: (vista principal, legendas); tabelas; conteúdo do carimbo; nome da folha
var blocos = new List<Tuple<string, string[]>>(); var tabelas = new string[0]; string conteudo, nomeFolha;
if (gab == "1/7") {
    for (int ip = 0; ip < pavsFolha.Count; ip++) blocos.Add(Tuple.Create("PAVIMENTO " + pavsFolha[ip] + " EXECUTIVO", ip == 0 ? new[] { "PLANTA BAIXA EXECUTIVO" } : new string[0]));
    if (temMaisBaixo) { blocos.Add(Tuple.Create("IMPLANTAÇÃO", new[] { "IMPLANTAÇÃO" })); tabelas = new[] { "TABELA DE JANELAS", "TABELA DE PORTAS" }; }
    conteudo = temMaisBaixo ? "PLANTA BAIXA EXECUTIVO" + sufixoPav + ", IMPLANTAÇÃO E TABELAS DE ESQUADRIAS" : "PLANTA BAIXA EXECUTIVO" + sufixoPav; nomeFolha = "PRANCHA 01";
} else if (gab == "2/7") {
    blocos.Add(Tuple.Create("COBERTURA EXECUTIVO", new[] { "PLANTA DE COBERTURA EXECUTIVO" }));
    /* maquetes eletrônicas (resposta C3): vistas 3D com "MAQUETE" no nome; a imagem renderizada (raster) é posta à mão, embaixo à esquerda */
    foreach (var vm in new FilteredElementCollector(document).OfClass(typeof(View3D)).Cast<View3D>().Where(v => !v.IsTemplate && v.Name.ToUpper().Contains("MAQUETE")).OrderBy(v => v.Name)) blocos.Add(Tuple.Create(vm.Name, new string[0]));
    if (blocos.Count == 1) log.AppendLine("  ⚠ sem vista 3D \"MAQUETE …\": insira a imagem das maquetes eletrônicas embaixo, à esquerda (Inserir › Imagem)");
    conteudo = "PLANTA DE COBERTURA E MAQUETES ELETRÔNICAS"; nomeFolha = "PRANCHA 02";
} else if (gab == "5/7") {
    for (int ip = 0; ip < pavsFolha.Count; ip++) {
        blocos.Add(Tuple.Create("PAVIMENTO " + pavsFolha[ip] + " ILUMINAÇÃO E INTERRUPTORES", ip == 0 ? new[] { "LEGENDA LUMINOTÉCNICO", "LEGENDA DE TOMADAS" } : new string[0]));
        blocos.Add(Tuple.Create("PAVIMENTO " + pavsFolha[ip] + " PONTOS DE TOMADA", new string[0]));
    }
    if (temMaisBaixo) tabelas = new[] { "TABELA LUMINOTÉCNICO" };
    conteudo = "PLANTA DE ILUMINAÇÃO, INTERRUPTORES E PONTOS DE TOMADA" + sufixoPav; nomeFolha = "PRANCHA 05";
} else if (gab == "ar" || gab == "hidro" || gab == "ilumext") {
    // folhas complementares (checklist): uma planta por pavimento listado; sem legendas/tabelas fixas
    string sufV = gab == "ar" ? " AR CONDICIONADO" : gab == "hidro" ? " HIDRO E GÁS" : " ILUMINAÇÃO EXTERNA";
    foreach (var pv in pavsFolha) blocos.Add(Tuple.Create("PAVIMENTO " + pv + sufV, new string[0]));
    conteudo = (gab == "ar" ? "PLANTA DE AR-CONDICIONADO" : gab == "hidro" ? "PLANTA DE PONTOS DE HIDRÁULICA E GÁS" : "PLANTA DE ILUMINAÇÃO EXTERNA") + sufixoPav;
    nomeFolha = "PRANCHA";
} else return "Folha não suportada: " + gab + " (1/7, 2/7, 5/7, ar, hidro, ilumext)";
if (mNum.Success) nomeFolha = "PRANCHA " + mNum.Groups[1].Value.PadLeft(2, '0');
bool naoCoube = false;

var vistas = new FilteredElementCollector(document).OfClass(typeof(View)).Cast<View>().Where(v => !v.IsTemplate).ToList();
Func<string, View> Vista = n => vistas.FirstOrDefault(v => !(v is ViewSchedule) && v.Name == prefixo + n) ?? vistas.FirstOrDefault(v => !(v is ViewSchedule) && v.Name == n);
var emFolha = new HashSet<ElementId>(new FilteredElementCollector(document).OfClass(typeof(Viewport)).Cast<Viewport>().Select(vp => vp.ViewId));
var tiposVp = new FilteredElementCollector(document).OfClass(typeof(ElementType)).Cast<ElementType>().Where(t => t.get_Parameter(BuiltInParameter.VIEWPORT_ATTR_SHOW_LABEL) != null).ToList();
var comTitulo = tiposVp.FirstOrDefault(t => t.Name == "Title w Line"); var semTitulo = tiposVp.FirstOrDefault(t => t.Name == "SEM TITULO");
var carimbo = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_TitleBlocks).OfClass(typeof(FamilySymbol)).Cast<FamilySymbol>().FirstOrDefault(f => f.FamilyName.ToUpper().Contains("EXECUTIVO ARQUITETÔNICO"));
if (carimbo == null) return "ERRO: carimbo Executivo Arquitetônico não encontrado";

using (var t = new Transaction(document, "Skill: montar folha " + numero)) {
    t.Start();
    var folha = new FilteredElementCollector(document).OfClass(typeof(ViewSheet)).Cast<ViewSheet>().FirstOrDefault(s => s.SheetNumber == numero);
    if (folha == null) { folha = ViewSheet.Create(document, carimbo.Id); folha.SheetNumber = numero; folha.Name = nomeFolha; log.AppendLine("Folha criada: " + numero); }
    else log.AppendLine("Folha existente usada: " + numero);
    var pc = folha.LookupParameter("CONTEÚDO DA PRANCHA"); if (pc != null && !pc.IsReadOnly && string.IsNullOrEmpty(pc.AsString())) pc.Set(conteudo);
    var tb = new FilteredElementCollector(document, folha.Id).OfCategory(BuiltInCategory.OST_TitleBlocks).FirstElement() as FamilyInstance;
    var o = tb != null ? tb.GetTransform().Origin : XYZ.Zero;
    var colocados = new List<Viewport>();
    Func<View, ElementType, Viewport> Colocar = (v, tipo) => {
        if (v == null) return null;
        if (v.ViewType != ViewType.Legend && emFolha.Contains(v.Id)) {   /* regra 27/11/2026: a vista vai para a folha que está sendo montada */
            var ant = new FilteredElementCollector(document).OfClass(typeof(Viewport)).Cast<Viewport>().FirstOrDefault(x => x.ViewId == v.Id);
            if (ant != null && ant.SheetId == folha.Id) { colocados.Add(ant); return ant; }
            if (ant != null) { log.AppendLine("  movida da folha " + ((ViewSheet)document.GetElement(ant.SheetId)).SheetNumber + " para esta: " + v.Name); document.Delete(ant.Id); }
        }
        if (v.ViewType == ViewType.Legend) {   /* legenda só pode estar uma vez em cada folha: reaproveita a que já está nela */
            var jaNaFolha = new FilteredElementCollector(document, folha.Id).OfClass(typeof(Viewport)).Cast<Viewport>().FirstOrDefault(x => x.ViewId == v.Id);
            if (jaNaFolha != null) { if (colocados.Contains(jaNaFolha)) return null; colocados.Add(jaNaFolha); return jaNaFolha; }
        }
        var vp = Viewport.Create(document, folha.Id, v.Id, o); if (tipo != null) vp.ChangeTypeId(tipo.Id); colocados.Add(vp); return vp;
    };
    Func<Viewport, double> H = vp => { var b = vp.GetBoxOutline(); return ToMM(b.MaximumPoint.Y - b.MinimumPoint.Y); };
    Func<Viewport, double> W = vp => { var b = vp.GetBoxOutline(); return ToMM(b.MaximumPoint.X - b.MinimumPoint.X); };
    Action<Viewport, double, double> PosCantoSup = (vp, xEsq, yTopo) => vp.SetBoxCenter(new XYZ(o.X + MM(xEsq + W(vp) / 2), o.Y + MM(yTopo - H(vp) / 2), 0));

    // 1) coloca tudo e mede
    var itens = new List<Tuple<Viewport, List<Viewport>>>();
    foreach (var bl in blocos) {
        var vp = Colocar(Vista(bl.Item1), comTitulo);
        if (vp == null) { if (Vista(bl.Item1) == null) log.AppendLine("  ⚠ FALTA a vista: " + prefixo + bl.Item1 + " (rode 05_plantas.cs / 05_situacao.cs)"); continue; }
        var legs = bl.Item2.Select(n => { var lv = vistas.FirstOrDefault(v => v.ViewType == ViewType.Legend && v.Name == n); if (lv == null) log.AppendLine("  ⚠ FALTA a legenda: " + n); return Colocar(lv, semTitulo); }).Where(x => x != null).ToList();
        itens.Add(Tuple.Create(vp, legs));
    }
    var tabs = new List<Tuple<ScheduleSheetInstance, ViewSchedule, int>>();
    foreach (var n in tabelas) {
        var vs = new FilteredElementCollector(document).OfClass(typeof(ViewSchedule)).Cast<ViewSchedule>().FirstOrDefault(s => s.Name == prefixo + n) ?? new FilteredElementCollector(document).OfClass(typeof(ViewSchedule)).Cast<ViewSchedule>().FirstOrDefault(s => s.Name == n);
        if (vs == null) { log.AppendLine("  ⚠ FALTA a tabela: " + n); continue; }
        int qtd = new FilteredElementCollector(document, vs.Id).WhereElementIsNotElementType().GetElementCount();
        tabs.Add(Tuple.Create(ScheduleSheetInstance.Create(document, folha.Id, vs.Id, o), vs, qtd));
    }
    document.Regenerate();
    Func<ScheduleSheetInstance, BoundingBoxXYZ> BB = si => si.get_BoundingBox(folha);
    double hTab = tabs.Count > 0 ? tabs.Max(x => ToMM(BB(x.Item1).Max.Y - BB(x.Item1).Min.Y)) : 0;
    double baseLivre = tabs.Count > 0 ? 10 + hTab : 10;      // os blocos descem até aqui (tabelas ancoradas na base)

    // 1b) casa pequena: dois blocos lado a lado (cada coluna = vista + legendas embaixo) quando cabem na largura
    //     e a altura de cada coluna cabe acima das tabelas; a coluna da direita não pode descer à faixa do carimbo.
    // LADO A LADO (23/11/2026): dois ou mais pavimentos na folha → plantas no topo, alinhadas pelo topo, legenda das plantas
    // à direita; implantação (e o que mais houver) com a legenda ao lado, logo abaixo; tabelas na base. Só se não couber
    // cai no empilhamento (no teste de 23/11 o empilhamento acusava NAO_COUBE com metade da folha vazia).
    if (pavsFolha.Count >= 2 && P(4).ToLower() != "empilhar") {
        var pavIt = itens.Where(it => { var nm = ((View)document.GetElement(it.Item1.ViewId)).Name.ToUpper(); return pavsFolha.Any(pv => nm.Contains(pv)); }).ToList();
        if (pavIt.Count >= 2) {
            var resto = itens.Where(it => !pavIt.Contains(it)).ToList();
            var legsPav = pavIt.SelectMany(it => it.Item2).ToList();
            double somaW = pavIt.Sum(it => W(it.Item1)) + 10 * (pavIt.Count - 1), hPav = pavIt.Max(it => H(it.Item1));
            double xLegP = 25 + somaW + 10, wLegP = legsPav.Count > 0 ? legsPav.Max(W) : 0, hLegP = legsPav.Sum(H) + 8 * Math.Max(0, legsPav.Count - 1);
            bool legPDireita = legsPav.Count == 0 || (xLegP + wLegP <= 832 && (xLegP + wLegP <= 652 || 579 - hLegP >= 302));
            double topoR = 584 - hPav - 24 - (legPDireita ? 0 : hLegP + 22);
            // cada bloco do resto: vista + legendas à direita (se couber antes do carimbo) ou abaixo
            var blocosR = new List<Tuple<Tuple<Viewport, List<Viewport>>, bool, double>>();   // (bloco, legenda à direita?, altura)
            foreach (var it in resto) {
                double wl = it.Item2.Sum(W) + 8 * Math.Max(0, it.Item2.Count - 1), hl = it.Item2.Count > 0 ? it.Item2.Max(H) : 0;
                bool dir = it.Item2.Count == 0 || 25 + W(it.Item1) + 20 + wl <= 652;
                blocosR.Add(Tuple.Create(it, dir, dir ? Math.Max(H(it.Item1), hl) : H(it.Item1) + 22 + hl));
            }
            double fundo = topoR - blocosR.Sum(b => b.Item3) - 24 * Math.Max(0, blocosR.Count - 1);
            bool cabe = 25 + somaW <= 832 && fundo >= baseLivre + 6 && (25 + somaW <= 652 || 584 - hPav >= 302);
            if (cabe) {
                double xc = 25; foreach (var it in pavIt) { PosCantoSup(it.Item1, xc, 584); xc += W(it.Item1) + 10; }
                double yl = legPDireita ? 579 : 584 - hPav - 22, xl = legPDireita ? xLegP : 35;
                foreach (var lg in legsPav) { PosCantoSup(lg, xl, yl); if (legPDireita) yl -= H(lg) + 8; else xl += W(lg) + 8; }
                double y = topoR;
                foreach (var b in blocosR) {
                    var it = b.Item1; PosCantoSup(it.Item1, 25, y);
                    double xr = b.Item2 ? 25 + W(it.Item1) + 20 : 35, yr = b.Item2 ? y - 5 : y - H(it.Item1) - 22;
                    foreach (var lg in it.Item2) { PosCantoSup(lg, xr, yr); xr += W(lg) + 8; }
                    y -= b.Item3 + 24;
                }
                log.AppendLine("  layout lado a lado: " + pavIt.Count + " pavimentos no topo" + (blocosR.Count > 0 ? ", implantação abaixo" : ""));
                itens.Clear();
            } else log.AppendLine("  lado a lado não coube (largura " + Math.Round(25 + somaW) + " mm, fundo " + Math.Round(fundo) + " mm) — tentando empilhar");
        }
    }
    if (itens.Count == 2 && P(4).ToLower() != "empilhar") {
        double w0 = W(itens[0].Item1), w1 = W(itens[1].Item1);
        Func<Tuple<Viewport, List<Viewport>>, double> HCol = it => H(it.Item1) + (it.Item2.Count > 0 ? 22 + it.Item2.Max(H) : 0);   // 22 mm: espaço do título da vista
        Func<Tuple<Viewport, List<Viewport>>, double> WCol = it => Math.Max(W(it.Item1), it.Item2.Count > 0 ? 10 + it.Item2.Sum(W) + 8 * (it.Item2.Count - 1) : 0);
        double x1c = 25 + WCol(itens[0]) + 30, topoC = 584, h0c = HCol(itens[0]), h1c = HCol(itens[1]);
        bool cabeLargura = x1c + WCol(itens[1]) <= 832;
        bool cabeAltura = topoC - Math.Max(h0c, h1c) >= baseLivre + 6;
        bool livreCarimbo = x1c + WCol(itens[1]) <= 652 || topoC - h1c >= 302;
        bool empilhadoApertado = h0c + h1c + 22 > topoC - baseLivre;
        bool sobraLargura = Math.Max(w0, w1) < 420;   // vistas estreitas: empilhar deixa metade da folha vazia
        if (cabeLargura && cabeAltura && livreCarimbo && (empilhadoApertado || sobraLargura)) {
            double xc = 25;
            foreach (var it in itens) {
                PosCantoSup(it.Item1, xc, topoC);
                double xl = xc + 10; foreach (var lg in it.Item2) { PosCantoSup(lg, xl, topoC - H(it.Item1) - 22); xl += W(lg) + 8; }
                xc += WCol(it) + 30;
            }
            log.AppendLine("  layout em duas colunas (vistas pequenas; use parameters[4] = \"empilhar\" para forçar o empilhado)");
            itens.Clear();   // posicionados: pula o empilhamento abaixo
        }
    }
    // 2) decide legendas à direita (pode entrar até 20 mm na margem vazia da planta; não invade o carimbo) ou embaixo
    var alturas = new List<double>(); var aDireita = new List<bool>(); var xLegs = new List<double>();
    for (int kk = 0; kk < itens.Count; kk++) { var it = itens[kk];
        double w = W(it.Item1), h = H(it.Item1), somaL = it.Item2.Sum(W) + 8 * Math.Max(0, it.Item2.Count - 1);
        double hL = it.Item2.Count > 0 ? it.Item2.Max(H) : 0;
        double xL = 25 + w + 10;
        // limite: 832 acima do carimbo; 652 se a legenda puder descer à faixa do carimbo (y < 297) — decidido de forma conservadora
        double lim = 832; if (xL + somaL > lim) xL = lim - somaL;
        bool dir = it.Item2.Count == 0 || ((25 + w) - xL <= 20 && (kk == 0 || xL + somaL <= 652));   // abaixo do 1º bloco, legenda à direita só se não chegar ao carimbo
        aDireita.Add(dir); xLegs.Add(xL);
        alturas.Add(dir ? Math.Max(h, hL + 8) : h + 22 + hL);
    }
    // 3) topo inicial (sobe a 1ª planta se ela passar por cima do carimbo) e espaço entre blocos
    double topo = 584;
    if (itens.Count > 0) { double w0 = W(itens[0].Item1), h0 = H(itens[0].Item1); if (25 + w0 > 656 && topo - h0 < 302) topo = Math.Min(610, 302 + h0); }
    int vaos = itens.Count - 1 + (tabs.Count > 0 ? 1 : 0);
    double livre = topo - baseLivre - alturas.Sum(), vao = vaos > 0 ? Math.Min(22, livre / vaos) : 22;
    if (vao < 6) { naoCoube = true; log.AppendLine("  ⚠ O conteúdo não cabe na altura da folha (faltam " + Math.Round(6 * vaos - livre) + " mm) — reduza a escala de uma planta ou divida a folha."); vao = 6; }
    else if (vao < 22) log.AppendLine("  espaço entre blocos reduzido para " + Math.Round(vao) + " mm para caber (como no projeto de referência, os títulos ficam na margem vazia das vistas)");
    for (int k = 0; k < itens.Count; k++) {
        var it = itens[k]; double h = H(it.Item1);
        PosCantoSup(it.Item1, 25, topo);
        if (it.Item2.Count > 0) {
            if (aDireita[k]) {
                double xL = xLegs[k], topoL = Math.Min(topo - 8, 579);
                // se a legenda cair na faixa do carimbo, encosta à esquerda dele
                double somaL = it.Item2.Sum(W) + 8 * Math.Max(0, it.Item2.Count - 1);
                if (topoL - it.Item2.Max(H) < 302 && xL + somaL > 652) xL = Math.Max(25 + W(it.Item1) - 20, 652 - somaL);
                foreach (var lg in it.Item2) { PosCantoSup(lg, xL, topoL); xL += W(lg) + 8; }
            } else { double x = 35; foreach (var lg in it.Item2) { PosCantoSup(lg, x, topo - h - 22); x += W(lg) + 8; } }
        }
        topo -= alturas[k] + vao;
    }
    // GRADE DE PLANTAS (27/11/2026): se empilhadas não cabem (ex.: iluminação + tomadas de dois pavimentos a 1:50), plantas em
    // 2 colunas (uma linha por pavimento); legendas na coluna acima do carimbo (x 666–832, y 302–584) e, se não couberem lá,
    // na faixa entre a grade e o carimbo. As tabelas continuam na base.
    if (naoCoube && itens.Count >= 3) {
        var plantasG = itens.Select(x => x.Item1).ToList();
        var legsG = itens.SelectMany(x => x.Item2).Distinct().ToList();
        double colW = plantasG.Max(W), rowH = plantasG.Max(H), gapX = 10, gapY = 10; int linhasG = (plantasG.Count + 1) / 2;
        double hTot = linhasG * rowH + (linhasG - 1) * gapY;
        if (2 * colW + gapX <= 627 && hTot <= 584 - baseLivre) {
            for (int k = 0; k < plantasG.Count; k++) PosCantoSup(plantasG[k], 25 + (k % 2) * (colW + gapX), 584 - (k / 2) * (rowH + gapY));
            double tR = 584, xF = 25 + 2 * colW + gapX + 8, tF = 584;
            foreach (var lg in legsG) {
                if (W(lg) <= 832 - 666 && tR - H(lg) >= 302) { PosCantoSup(lg, 666, tR); tR -= H(lg) + 8; }
                else if (xF + W(lg) <= 652 && tF - H(lg) >= baseLivre) { PosCantoSup(lg, xF, tF); tF -= H(lg) + 8; }
                else log.AppendLine("  ⚠ legenda sem espaço na grade: " + ((View)document.GetElement(lg.ViewId)).Name);
            }
            naoCoube = false;
            log.AppendLine("  plantas em grade de 2 colunas (empilhadas não cabem): " + plantasG.Count + " plantas, " + linhasG + " linha(s)");
        } else log.AppendLine("  ⚠ nem em grade de 2 colunas cabe (" + Math.Round(2 * colW + gapX) + " × " + Math.Round(hTot) + " mm) — divida a folha por pavimento");
    }
    // 4) tabelas na base, da esquerda para a direita, alinhadas pelo topo
    double xt = 35, topoT = baseLivre;
    foreach (var tt in tabs) {
        var bb = BB(tt.Item1); double wT = ToMM(bb.Max.X - bb.Min.X), hT = ToMM(bb.Max.Y - bb.Min.Y);
        ElementTransformUtils.MoveElement(document, tt.Item1.Id, new XYZ(o.X + MM(xt) - bb.Min.X, o.Y + MM(topoT) - bb.Max.Y, 0));
        log.AppendLine((tt.Item3 == 0 ? "  ⚠ " : "  ") + "tabela " + tt.Item2.Name + ": " + tt.Item3 + " itens" + (tt.Item3 == 0 ? " → VAZIA: modelar antes de emitir" : "") + " | " + Math.Round(wT) + " × " + Math.Round(hT) + " mm, x " + Math.Round(xt) + ".." + Math.Round(xt + wT) + " y " + Math.Round(topoT - hT) + ".." + Math.Round(topoT) + (xt + wT > 652 ? "  ⚠ INVADE O CARIMBO" : ""));
        xt += wT + 12;
    }
    document.Regenerate();
    var caixas = colocados.Select(vp => { var b = vp.GetBoxOutline(); var v = (View)document.GetElement(vp.ViewId);
        return new { v.Name, x0 = ToMM(b.MinimumPoint.X - o.X), y0 = ToMM(b.MinimumPoint.Y - o.Y), x1 = ToMM(b.MaximumPoint.X - o.X), y1 = ToMM(b.MaximumPoint.Y - o.Y) }; }).ToList();
    foreach (var c in caixas) {
        var aviso = (c.x0 < 20 || c.x1 > 837 || c.y0 < 5 || c.y1 > 612 || (c.x1 > 661 && c.y0 < 297)) ? "  ⚠ FORA DA ÁREA ÚTIL" : "";
        if (aviso != "") naoCoube = true;
        log.AppendLine("  " + c.Name + " → " + Math.Round(c.x1 - c.x0) + " × " + Math.Round(c.y1 - c.y0) + " mm, x " + Math.Round(c.x0) + ".." + Math.Round(c.x1) + " y " + Math.Round(c.y0) + ".." + Math.Round(c.y1) + aviso);
    }
    for (int i = 0; i < caixas.Count; i++) for (int j = i + 1; j < caixas.Count; j++) {
        var a = caixas[i]; var b = caixas[j];
        double sx = Math.Min(a.x1, b.x1) - Math.Max(a.x0, b.x0), sy = Math.Min(a.y1, b.y1) - Math.Max(a.y0, b.y0);
        if (sx > 15 && sy > 15) naoCoube = true;
        if (sx > 15 && sy > 15) log.AppendLine("  ⚠ SOBREPOSIÇÃO: " + a.Name + " × " + b.Name + " (" + Math.Round(sx) + " × " + Math.Round(sy) + " mm)");
    }
    if (testar) { t.RollBack(); return (naoCoube ? "NAO_COUBE" : "COUBE") + " — teste de " + gab + " com " + string.Join(" + ", pavsFolha) + " (nada foi gravado)\n" + log.ToString(); }
    t.Commit();
}
return __destino + log.ToString();
