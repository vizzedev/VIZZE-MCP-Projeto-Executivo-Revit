// SKILL EXECUTIVO REVIT — Estudo do projeto padrão: imagens das vistas e das folhas (SOMENTE LEITURA, sem transação)
// send_code_to_revit · transactionMode "none"  (no suplemento: menu "Estudo do projeto padrão")
// Camada 2 da "Regra de análise do projeto padrão": PNG de cada vista em tamanho real de papel (1 px = 1/dpi pol.; a 300 dpi,
// 11,81 px por mm) e PNG + PDF de cada folha, para a conferência cruzada com o JSON de 00_ler_padrao.cs.
// parameters[0] = pasta de saída (vazio = "<pasta do .rvt>\padrao_<nome do arquivo>", a mesma do 00_ler_padrao)
// parameters[1] = o que exportar, separado por ";": vistas | folhas | tudo   (vazio = tudo)
// parameters[2] = filtro de nomes (mesma regra do 00_ler_padrao: termos com "|", "!TERMO" exclui; vazio = todas)
// parameters[3] = resolução em dpi: 150 | 300 | 600 (vazio = 300)
// Não muda nada no modelo. Exportar muitas folhas pode passar de 80 s pelo MCP: rode por partes com o filtro.
var t0 = DateTime.Now;
Func<int, string> P = i => parameters != null && parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
var pasta = P(0); var oQue = P(1).ToLowerInvariant(); var filtro = P(2); var dpiTxt = P(3);
if (oQue == "" || oQue.Contains("tudo")) oQue = "vistas;folhas";
if (pasta == "") {
    var baseDir = string.IsNullOrEmpty(document.PathName) ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) : System.IO.Path.GetDirectoryName(document.PathName);
    pasta = System.IO.Path.Combine(baseDir, "padrao_" + System.IO.Path.GetFileNameWithoutExtension(document.Title));
}
var res = dpiTxt == "150" ? ImageResolution.DPI_150 : dpiTxt == "600" ? ImageResolution.DPI_600 : ImageResolution.DPI_300;

Func<string, string> SemAcento = s => {
    if (s == null) return "";
    var n = s.Normalize(System.Text.NormalizationForm.FormD); var sb = new System.Text.StringBuilder();
    foreach (var c in n) if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(c);
    return sb.ToString().ToUpperInvariant();
};
Func<string[], bool> PassaFiltro = nomes => {
    if (filtro == "") return true;
    var alvo = string.Join(" ", nomes.Select(SemAcento));
    var termos = filtro.Split('|').Select(x => x.Trim()).Where(x => x != "").ToList();
    var inc = termos.Where(x => !x.StartsWith("!")).Select(SemAcento).ToList();
    var exc = termos.Where(x => x.StartsWith("!")).Select(x => SemAcento(x.Substring(1))).ToList();
    if (exc.Any(x => alvo.Contains(x))) return false;
    return inc.Count == 0 || inc.Any(x => alvo.Contains(x));
};
Func<string, string> Arquivo = s => { foreach (var c in System.IO.Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s.Length > 90 ? s.Substring(0, 90) : s; };

var relatorio = new List<string>(); int ok = 0, falhas = 0;
Action<View, string, string> Png = (v, sub, nome) => {
    var dir = System.IO.Path.Combine(pasta, "imagens", sub); System.IO.Directory.CreateDirectory(dir);
    var alvo = System.IO.Path.Combine(dir, nome);
    var antes = new HashSet<string>(System.IO.Directory.GetFiles(dir));
    try {
        var op = new ImageExportOptions {
            ExportRange = ExportRange.SetOfViews, FilePath = alvo, ZoomType = ZoomFitType.Zoom, Zoom = 100, ImageResolution = res,
            HLRandWFViewsFileType = ImageFileType.PNG, ShadowViewsFileType = ImageFileType.PNG, FitDirection = FitDirectionType.Horizontal
        };
        op.SetViewsAndSheets(new List<ElementId> { v.Id });
        document.ExportImage(op);
        /* o Revit acrescenta " - <tipo> - <nome>" ao arquivo: renomeia para o nome pedido */
        var novo = System.IO.Directory.GetFiles(dir).FirstOrDefault(f => !antes.Contains(f)) ?? System.IO.Directory.GetFiles(dir).FirstOrDefault(f => f.StartsWith(alvo + " - "));
        if (novo != null && novo != alvo + ".png") { if (System.IO.File.Exists(alvo + ".png")) System.IO.File.Delete(alvo + ".png"); System.IO.File.Move(novo, alvo + ".png"); }
        ok++;
    } catch (Exception ex) { falhas++; relatorio.Add("  falhou: " + v.Name + " — " + ex.Message); }
};

int nV = 0, nF = 0, nPdf = 0;
if (oQue.Contains("vistas")) {
    var vistas = new FilteredElementCollector(document).OfClass(typeof(View)).Cast<View>()
        .Where(v => !v.IsTemplate && !(v is ViewSheet) && !(v is ViewSchedule) && v.CanBePrinted
               && v.ViewType != ViewType.ProjectBrowser && v.ViewType != ViewType.SystemBrowser && v.ViewType != ViewType.Internal && v.ViewType != ViewType.Undefined)
        .Where(v => PassaFiltro(new[] { v.Name })).OrderBy(v => v.Name).ToList();
    foreach (var v in vistas) { Png(v, "vistas", Arquivo(v.Id.Value + " " + v.Name)); nV++; }
}
if (oQue.Contains("folhas")) {
    var folhas = new FilteredElementCollector(document).OfClass(typeof(ViewSheet)).Cast<ViewSheet>()
        .Where(s => !s.IsPlaceholder && PassaFiltro(new[] { s.SheetNumber, s.Name })).OrderBy(s => s.SheetNumber).ToList();
    var dirPdf = System.IO.Path.Combine(pasta, "imagens", "folhas_pdf"); System.IO.Directory.CreateDirectory(dirPdf);
    foreach (var s in folhas) {
        var nome = Arquivo(s.SheetNumber + " " + s.Name);
        Png(s, "folhas", nome); nF++;
        try {
            var op = new PDFExportOptions { Combine = true, FileName = nome, PaperFormat = ExportPaperFormat.Default, ColorDepth = ColorDepthType.Color,
                ZoomType = ZoomType.Zoom, ZoomPercentage = 100, HideCropBoundaries = true, HideScopeBoxes = true, HideReferencePlane = true, HideUnreferencedViewTags = false };
            if (document.Export(dirPdf, new List<ElementId> { s.Id }, op)) nPdf++; else relatorio.Add("  PDF não gerado: " + s.SheetNumber);
        } catch (Exception ex) { relatorio.Add("  PDF falhou: " + s.SheetNumber + " — " + ex.Message); }
    }
}
var cab = new List<string> {
    "IMAGENS: " + nV + " vistas e " + nF + " folhas em PNG (" + ok + " ok, " + falhas + " com erro), " + nPdf + " folhas em PDF.",
    "Pasta: " + System.IO.Path.Combine(pasta, "imagens") + " | resolução " + res + " (tamanho real do papel: zoom 100%).",
    "Tempo: " + (DateTime.Now - t0).TotalSeconds.ToString("0") + " s. Nada foi alterado no modelo."
};
return string.Join("\n", cab.Concat(relatorio));
