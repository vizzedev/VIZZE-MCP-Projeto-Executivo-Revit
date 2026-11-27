// SKILL EXECUTIVO REVIT — Fase 5: apaga folhas VAZIAS fora dos grupos do Navegador (regra 27/11/2026)
// send_code_to_revit · transactionMode "none"
// Folha fora dos grupos = parâmetro VISTAS vazio (aparece em "???" no Navegador). Só apaga se não tiver nada além do
// carimbo, legendas e tabelas (que repetem em outras folhas): nenhuma vista própria, texto, linha ou imagem. As que têm conteúdo ficam e são listadas.
// Uma transação "Skill: limpar folhas soltas" (Ctrl+Z desfaz). Não salva.
var doc = document;
var log = new System.Text.StringBuilder();
var soltas = new FilteredElementCollector(doc).OfClass(typeof(ViewSheet)).Cast<ViewSheet>().Where(s => !s.IsPlaceholder && string.IsNullOrWhiteSpace(s.LookupParameter("VISTAS")?.AsString())).ToList();
if (soltas.Count == 0) return "nenhuma folha fora dos grupos";
// abas abertas no Revit (a vista ativa não pode ser apagada)
var abertas = new HashSet<ElementId>();
try { var uid = new Autodesk.Revit.UI.UIApplication(doc.Application).ActiveUIDocument; if (uid != null && uid.Document.Equals(doc)) foreach (var uv in uid.GetOpenUIViews()) abertas.Add(uv.ViewId); } catch { }
using (var t = new Transaction(doc, "Skill: limpar folhas soltas")) {
    t.Start();
    foreach (var s in soltas.OrderBy(x => x.SheetNumber)) {
        var conteudo = new FilteredElementCollector(doc, s.Id).WhereElementIsNotElementType()
            .Where(e => e.Category != null && e.Category.Id.Value != (long)BuiltInCategory.OST_TitleBlocks && e.Category.Id.Value != (long)BuiltInCategory.OST_Viewers).ToList();
        var vistasProprias = s.GetAllViewports().Select(id => document.GetElement(((Viewport)document.GetElement(id)).ViewId) as View).Count(v => v != null && v.ViewType != ViewType.Legend);
        conteudo = conteudo.Where(e => e.Category.Id.Value != (long)BuiltInCategory.OST_Viewports && !(e is ScheduleSheetInstance)).ToList();   // legendas e tabelas repetem em várias folhas
        if (vistasProprias == 0 && conteudo.Count == 0) { var rot = s.SheetNumber + " - " + s.Name;
            if (abertas.Contains(s.Id)) { log.AppendLine("⚠ vazia mas aberta numa aba (feche a aba e rode de novo): " + rot); continue; }
            try { doc.Delete(s.Id); log.AppendLine("apagada (vazia): " + rot); } catch (Exception ex) { log.AppendLine("⚠ vazia mas não apagada (" + ex.Message + "): " + rot); } }
        else log.AppendLine("⚠ mantida, tem conteúdo (" + (s.GetAllViewports().Count + conteudo.Count) + " elemento(s)): " + s.SheetNumber + " - " + s.Name + " — mova para um grupo (VISTAS) ou apague");
    }
    t.Commit();
}
return log.ToString();
