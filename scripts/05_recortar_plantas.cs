// SKILL EXECUTIVO REVIT — Fase 5: recorte das plantas de folha pelo lote (regra 27/11/2026)
// send_code_to_revit · transactionMode "none"
// Plantas sem recorte mostram tudo o que existe no modelo; um elemento distante (marcador, linha, objeto perdido) faz a
// vista ficar com 40–60 m e não caber na folha (ex.: iluminação do superior com 660 mm a 1:50).
// Liga o recorte das plantas gerais de folha que estão SEM recorte, na caixa do lote (linha de propriedade sem "RECUO")
// + margem, com recorte de anotação a 10 mm de papel. Planta que o arquiteto já recortou fica como está.
// Plantas tratadas: ILUMINAÇÃO E INTERRUPTORES, PONTOS DE TOMADA, FORRO, PAGINAÇÃO DE PISO (geral do pavimento, não as
//   ampliadas por ambiente), ILUMINAÇÃO EXTERNA, AR CONDICIONADO, HIDRO E GÁS.
// parameters[0] = margem em m além do lote (padrão 1,0)
// parameters[1] = "refazer" recorta também as que já têm recorte (volta para o lote + margem)
// Uma transação "Skill: recortar plantas". Não salva.
Func<int, string> P = i => parameters != null && parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
var doc = document;
Func<string, string> Sem = s => new string((s ?? "").Normalize(System.Text.NormalizationForm.FormD).Where(ch => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray()).ToUpper();
double margem = (P(0) != "" ? double.Parse(P(0).Replace(",", "."), System.Globalization.CultureInfo.InvariantCulture) : 1.0) / 0.3048;
bool refazer = P(1).ToLower() == "refazer";
var log = new System.Text.StringBuilder();
var caixas = new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_SiteProperty).WhereElementIsNotElementType()
    .Where(e => !Sem(e.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.AsString()).Contains("RECUO")).Select(e => e.get_BoundingBox(null)).Where(b => b != null).ToList();
if (caixas.Count == 0) caixas = new FilteredElementCollector(doc).OfClass(typeof(Wall)).Select(e => e.get_BoundingBox(null)).Where(b => b != null).ToList();
if (caixas.Count == 0) return "ERRO: sem linha de propriedade nem paredes para recortar";
double x0 = caixas.Min(b => b.Min.X) - margem, x1 = caixas.Max(b => b.Max.X) + margem, y0 = caixas.Min(b => b.Min.Y) - margem, y1 = caixas.Max(b => b.Max.Y) + margem;
var trechos = new[] { "ILUMINACAO E INTERRUPTORES", "PONTOS DE TOMADA", "FORRO", "PAGINACAO DE PISO", "ILUMINACAO EXTERNA", "AR CONDICIONADO", "HIDRO E GAS" };
var plantas = new FilteredElementCollector(doc).OfClass(typeof(ViewPlan)).Cast<ViewPlan>().Where(v => !v.IsTemplate && (Sem(v.Name).StartsWith("PAV") || Sem(v.Name).StartsWith("PAVIMENTO")) && trechos.Any(t => Sem(v.Name).Contains(t))).ToList();
using (var t = new Transaction(doc, "Skill: recortar plantas")) {
    t.Start();
    foreach (var v in plantas.OrderBy(x => x.Name)) {
        if (v.CropBoxActive && !refazer) { log.AppendLine("mantida (já recortada): " + v.Name); continue; }
        try {
            var cb = v.CropBox; var tr = cb.Transform; var inv = tr.Inverse;
            var pts = new[] { new XYZ(x0, y0, 0), new XYZ(x1, y0, 0), new XYZ(x0, y1, 0), new XYZ(x1, y1, 0) }.Select(p => inv.OfPoint(p)).ToList();
            var nova = new BoundingBoxXYZ { Transform = tr, Min = new XYZ(pts.Min(p => p.X), pts.Min(p => p.Y), cb.Min.Z), Max = new XYZ(pts.Max(p => p.X), pts.Max(p => p.Y), cb.Max.Z) };
            v.CropBox = nova; v.CropBoxActive = true; v.CropBoxVisible = false;
            var pa = v.get_Parameter(BuiltInParameter.VIEWER_ANNOTATION_CROP_ACTIVE); if (pa != null && !pa.IsReadOnly) pa.Set(1);
            try { var sh = v.GetCropRegionShapeManager(); var o = 10 / 304.8; sh.TopAnnotationCropOffset = o; sh.BottomAnnotationCropOffset = o; sh.LeftAnnotationCropOffset = o; sh.RightAnnotationCropOffset = o; } catch { }   // 10 mm de papel
            log.AppendLine("recortada no lote + " + (margem * 0.3048).ToString("0.0") + " m: " + v.Name);
        } catch (Exception ex) { log.AppendLine("⚠ não recortada (" + ex.Message + "): " + v.Name); }
    }
    t.Commit();
}
return log.ToString();
