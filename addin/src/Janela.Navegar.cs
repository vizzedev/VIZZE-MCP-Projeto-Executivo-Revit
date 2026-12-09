using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace VZExecutivo
{
    /// <summary>Clique no relatório leva a tela do Revit até o item: abre a vista ou a folha e enquadra e seleciona os elementos.
    /// As referências vêm de dois lugares: o que o script criou/alterou (o Executor manda no marcador "⌖") e os ids que o
    /// próprio script escreve no texto entre colchetes, como "Porta P1 [123456]". Linhas sem referência continuam como antes.</summary>
    public partial class Janela
    {
        class Alvo
        {
            public List<long> ids = new List<long>();
            public string vista;
            public bool criados;
            public string Rotulo => ids.Count == 0 ? "Abrir vista"
                : "Ver " + (criados ? Qtd(ids.Count, "item criado", "itens criados") : Qtd(ids.Count, "item", "itens"));
        }

        static readonly Regex IdNoTexto = new Regex(@"\[(\d{3,})\]");

        static List<long> IdsDoTexto(string t) => t == null ? new List<long>()
            : IdNoTexto.Matches(t).Cast<Match>().Select(m => long.TryParse(m.Groups[1].Value, out var v) ? v : 0).Where(v => v > 0).Distinct().ToList();

        /// <summary>Para onde vai um passo: o que ele criou/alterou; sem isso, os ids da mensagem de erro; sem nada, a vista dele.</summary>
        static Alvo AlvoPasso(RPasso p)
        {
            var a = new Alvo { vista = p.vista, criados = p.criados, ids = p.ids.ToList() };
            if (a.ids.Count == 0) { a.ids = IdsDoTexto(p.msg); a.criados = false; }
            return a.ids.Count == 0 && a.vista == null ? null : a;
        }

        /// <summary>Para onde vai a rotina inteira: o primeiro passo com erro que tenha alvo; senão, tudo o que ela fez.</summary>
        static Alvo AlvoRotina(RRotina r)
        {
            var erro = r.passos.Where(p => p.st == "er").Select(AlvoPasso).FirstOrDefault(a => a != null);
            if (erro != null) return erro;
            var feitos = r.passos.Where(p => p.st == "ok").ToList();
            var a = new Alvo
            {
                criados = feitos.Any(p => p.criados),
                ids = feitos.Where(p => p.criados || !feitos.Any(x => x.criados)).SelectMany(p => p.ids).Distinct().Take(2000).ToList()
            };
            var vistas = feitos.Select(p => p.vista).Where(v => v != null).Distinct().ToList();
            if (vistas.Count == 1 || (a.ids.Count == 0 && vistas.Count > 0)) a.vista = vistas[0];
            return a.ids.Count == 0 && a.vista == null ? null : a;
        }

        Button BotaoIr(string texto, Alvo a)
        {
            var b = Link(texto + " ›");
            b.ToolTip = a.ids.Count > 0 ? "Abre a vista no Revit e seleciona " + (a.ids.Count == 1 ? "o item" : "os itens") : "Abre a vista " + a.vista + " no Revit";
            b.Click += (s, e) => { e.Handled = true; IrPara(a); };
            return b;
        }

        /// <summary>Texto que o script devolveu, linha a linha; a linha que cita ids entre colchetes vira clicável.</summary>
        FrameworkElement Detalhes(RPasso p)
        {
            var sp = new StackPanel { Margin = new Thickness(0, 3, 0, 0) };
            foreach (var linha in p.det.ToString().Split('\n'))
            {
                var ids = IdsDoTexto(linha);
                var t = new TextBlock { Text = linha, FontSize = 12, Foreground = Texto2, TextWrapping = TextWrapping.Wrap };
                if (ids.Count > 0)
                {
                    var a = new Alvo { ids = ids, vista = p.vista };
                    t.Cursor = Cursors.Hand;
                    t.ToolTip = "Clique para ver no Revit";
                    t.MouseEnter += (s, e) => { t.TextDecorations = TextDecorations.Underline; t.Foreground = Texto; };
                    t.MouseLeave += (s, e) => { t.TextDecorations = null; t.Foreground = Texto2; };
                    t.MouseLeftButtonUp += (s, e) => { e.Handled = true; IrPara(a); };
                }
                sp.Children.Add(t);
            }
            return sp;
        }

        /// <summary>Pede ao Revit (pelo mesmo ExternalEvent das rotinas) para ir até o alvo.</summary>
        void IrPara(Alvo a)
        {
            if (rodando) { Comentar("Espere as rotinas terminarem que eu te levo até lá.", 5, -1); return; }
            if (!uidoc.Document.IsValidObject) { Comentar("O projeto desta janela foi fechado.", 5, -1); return; }
            var ud = uidoc;
            bool simulou = resultado?.simular == true;
            pedido.Acao = app =>
            {
                string msg;
                try { msg = Navegar(ud, a, simulou); }
                catch (Exception ex) { msg = "Não consegui ir até o item: " + ex.Message; }
                if (msg != null) Comentar(msg, 7, -1);
            };
            var r = evento.Raise();
            if (r != ExternalEventRequest.Accepted) { pedido.Acao = null; Comentar("O Revit está ocupado. Saia do comando em andamento e clique de novo.", 6, -1); }
        }

        static bool Mostravel(View v) => v != null && !v.IsTemplate && v.ViewType != ViewType.Internal && v.ViewType != ViewType.ProjectBrowser
                                         && v.ViewType != ViewType.SystemBrowser && v.ViewType != ViewType.Undefined;

        static void Abrir(UIDocument ud, View v) { if (ud.ActiveView == null || ud.ActiveView.Id != v.Id) ud.ActiveView = v; }

        /// <summary>Roda no Revit. Devolve uma frase para o Esquadro quando não deu para ir direto (null = foi).</summary>
        static string Navegar(UIDocument ud, Alvo a, bool simulou)
        {
            var doc = ud.Document;
            var els = a.ids.Select(i => doc.GetElement(new ElementId(i))).Where(e => e != null && e.IsValidObject).ToList();
            var vistaNome = a.vista == null ? null : new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>().FirstOrDefault(v => Mostravel(v) && v.Name == a.vista);

            if (els.Count == 0)
            {
                string porque = a.ids.Count == 0 ? null
                    : simulou ? "Na simulação nada fica no modelo: aplique para eu te levar até os itens."
                    : "Esses itens não existem mais no modelo (foram apagados ou desfeitos).";
                if (vistaNome != null) { Abrir(ud, vistaNome); return porque == null ? null : porque + " Abri a vista " + vistaNome.Name + "."; }
                return porque ?? "Não achei a vista " + a.vista + " no projeto.";
            }

            // elementos que aparecem na tela (nada de tipos, vistas ou coisas internas)
            var graf = els.Where(e => !(e is View) && !(e is ElementType) && e.Category != null && e.Category.CategoryType != CategoryType.Internal).ToList();
            if (graf.Count > 0)
            {
                var ids = graf.Select(e => e.Id).ToList();
                View alvo = null;
                if (vistaNome != null)
                {
                    var naVista = new HashSet<ElementId>(new FilteredElementCollector(doc, vistaNome.Id).WhereElementIsNotElementType().ToElementIds());
                    var vis = ids.Where(naVista.Contains).ToList();
                    if (vis.Count > 0) { alvo = vistaNome; ids = vis; }
                }
                if (alvo == null)
                {
                    // anotação, cota, vista na folha: vai para a vista (ou folha) dona da maioria
                    var dono = graf.Where(e => e.OwnerViewId != ElementId.InvalidElementId).GroupBy(e => e.OwnerViewId).OrderByDescending(g => g.Count()).FirstOrDefault();
                    if (dono != null && doc.GetElement(dono.Key) is View dv && Mostravel(dv)) { alvo = dv; ids = dono.Select(e => e.Id).ToList(); }
                }
                if (alvo != null) Abrir(ud, alvo);
                try { ud.ShowElements(ids); }   // sem vista definida, o próprio Revit escolhe uma que mostre os itens
                catch
                {
                    ud.Selection.SetElementIds(ids);
                    return alvo != null ? null : "Não achei uma vista que mostre esses itens. Deixei selecionados no modelo.";
                }
                ud.Selection.SetElementIds(ids);
                return null;
            }

            // a rotina criou folhas ou vistas: abre a primeira (folha antes)
            var criada = (View)els.OfType<ViewSheet>().FirstOrDefault() ?? els.OfType<View>().FirstOrDefault(Mostravel);
            if (criada != null) { Abrir(ud, criada); return null; }
            if (vistaNome != null) { Abrir(ud, vistaNome); return null; }
            return "Esses itens não aparecem na tela (são tipos ou configurações do projeto).";
        }
    }
}
