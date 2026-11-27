using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace VZExecutivo
{
    /// <summary>Janela "Rotinas Revit executivo": menu com caixas de seleção, campos de dados, Simular e Aplicar.</summary>
    public class Janela : Window
    {
        readonly Autodesk.Revit.UI.UIDocument uidoc;
        Catalogo cat;
        string origemMenu;
        readonly Dictionary<string, CheckBox> caixasItens = new Dictionary<string, CheckBox>();
        readonly Dictionary<string, TextBox> caixasCampos = new Dictionary<string, TextBox>();
        readonly Dictionary<string, TextBlock> rotulosCampos = new Dictionary<string, TextBlock>();
        StackPanel painelMenu, painelCampos;
        TextBox log;
        TextBlock contador;

        static readonly Brush Grafite = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33));
        static readonly Brush Cinza = new SolidColorBrush(Color.FromRgb(0x88, 0x88, 0x88));
        static readonly Brush Linha = new SolidColorBrush(Color.FromRgb(0xDD, 0xDD, 0xDD));
        static readonly Brush Alerta = new SolidColorBrush(Color.FromRgb(0xC0, 0x39, 0x2B));

        public Janela(Autodesk.Revit.UI.UIDocument uidoc, Catalogo cat, string origemMenu)
        {
            this.uidoc = uidoc; this.cat = cat; this.origemMenu = origemMenu;
            Title = "Rotinas Revit executivo";
            // cabe sempre na área útil da tela (telas de 768 px de altura, barra de tarefas)
            var area = SystemParameters.WorkArea;
            Width = Math.Min(980, area.Width - 20); Height = Math.Min(720, area.Height - 10);
            MinWidth = Math.Min(820, area.Width - 20); MinHeight = Math.Min(480, area.Height - 10);
            MaxHeight = area.Height;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = new FontFamily("Segoe UI"); FontSize = 12.5;
            Montar();
        }

        void Montar()
        {
            var raiz = new Grid { Margin = new Thickness(14) };
            raiz.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            raiz.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            raiz.RowDefinitions.Add(new RowDefinition { Height = new GridLength(150) });
            raiz.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // cabeçalho
            var cab = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            cab.Children.Add(new TextBlock { Text = "ROTINAS REVIT EXECUTIVO", FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Grafite });
            cab.Children.Add(new TextBlock { Text = uidoc.Document.Title + "   ·   suplemento " + typeof(Janela).Assembly.GetName().Version.ToString(3) + "   ·   menu " + (cat.versao ?? "?") + " (" + origemMenu + ")", Foreground = Cinza, TextTrimming = TextTrimming.CharacterEllipsis });
            Grid.SetRow(cab, 0); raiz.Children.Add(cab);

            // corpo: menu | campos
            var corpo = new Grid();
            corpo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.35, GridUnitType.Star) });
            corpo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            corpo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            painelMenu = new StackPanel();
            var scMenu = new ScrollViewer { Content = painelMenu, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            corpo.Children.Add(Moldura("MENU", scMenu, 0));
            painelCampos = new StackPanel();
            var scCampos = new ScrollViewer { Content = painelCampos, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            corpo.Children.Add(Moldura("DADOS DO PROJETO  (* obrigatório para o que está marcado)", scCampos, 2));
            Grid.SetRow(corpo, 1); raiz.Children.Add(corpo);

            // relatório
            log = new TextBox { IsReadOnly = true, FontFamily = new FontFamily("Consolas"), FontSize = 11.5, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, TextWrapping = TextWrapping.NoWrap, Margin = new Thickness(0, 10, 0, 0), BorderBrush = Linha };
            Grid.SetRow(log, 2); raiz.Children.Add(log);

            // rodapé
            var rod = new DockPanel { Margin = new Thickness(0, 10, 0, 0), LastChildFill = false };
            contador = new TextBlock { Foreground = Cinza, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(contador, Dock.Left); rod.Children.Add(contador);
            var bFechar = Botao("Fechar", false); bFechar.Click += (s, e) => Close();
            var bAplicar = Botao("Aplicar", true); bAplicar.Click += (s, e) => Rodar(false);
            var bSimular = Botao("Simular", false); bSimular.Click += (s, e) => Rodar(true);
            var bRecarregar = Botao("Recarregar menu", false); bRecarregar.Click += (s, e) => Recarregar();
            foreach (var b in new[] { bFechar, bAplicar, bSimular, bRecarregar }) { DockPanel.SetDock(b, Dock.Right); rod.Children.Add(b); }
            Grid.SetRow(rod, 3); raiz.Children.Add(rod);

            Content = raiz;
            PreencherMenu();
            PreencherCampos();
            Atualizar();
        }

        Border Moldura(string titulo, UIElement conteudo, int coluna)
        {
            var sp = new DockPanel();
            var t = new TextBlock { Text = titulo, FontWeight = FontWeights.SemiBold, Foreground = Cinza, FontSize = 11, Margin = new Thickness(0, 0, 0, 6) };
            DockPanel.SetDock(t, Dock.Top); sp.Children.Add(t); sp.Children.Add(conteudo);
            var b = new Border { BorderBrush = Linha, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(10), Child = sp };
            Grid.SetColumn(b, coluna);
            return b;
        }

        Button Botao(string texto, bool principal)
        {
            var b = new Button { Content = texto, Padding = new Thickness(16, 6, 16, 6), Margin = new Thickness(8, 0, 0, 0), MinWidth = 90 };
            if (principal) { b.Background = Grafite; b.Foreground = Brushes.White; b.BorderBrush = Grafite; b.FontWeight = FontWeights.SemiBold; }
            return b;
        }

        void PreencherMenu()
        {
            painelMenu.Children.Clear(); caixasItens.Clear();
            foreach (var menu in cat.menus)
            {
                var filhos = new StackPanel { Margin = new Thickness(22, 2, 0, 6) };
                var grupo = new CheckBox { Content = menu.id + "  " + menu.titulo, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 2), IsThreeState = false };
                foreach (var it in menu.itens)
                {
                    var cb = new CheckBox { Content = it.id + "  " + it.titulo + (it.emBreve ? "   (em breve)" : ""), Margin = new Thickness(0, 2, 0, 2), IsEnabled = !it.emBreve, Tag = it };
                    if (it.emBreve) cb.Foreground = Cinza;
                    cb.Checked += (s, e) => Atualizar(); cb.Unchecked += (s, e) => Atualizar();
                    caixasItens[it.id] = cb; filhos.Children.Add(cb);
                }
                grupo.Checked += (s, e) => { foreach (CheckBox c in filhos.Children) if (c.IsEnabled) c.IsChecked = true; };
                grupo.Unchecked += (s, e) => { foreach (CheckBox c in filhos.Children) c.IsChecked = false; };
                painelMenu.Children.Add(grupo); painelMenu.Children.Add(filhos);
            }
        }

        void PreencherCampos()
        {
            var valores = Dados.Ler(uidoc.Document, cat);
            painelCampos.Children.Clear(); caixasCampos.Clear(); rotulosCampos.Clear();
            foreach (var c in cat.campos)
            {
                var r = new TextBlock { Text = c.rotulo, Margin = new Thickness(0, 6, 0, 2), Foreground = Grafite };
                var tb = new TextBox { Text = valores.TryGetValue(c.chave, out var v) ? v : "", Padding = new Thickness(4, 3, 4, 3), ToolTip = "Exemplo: " + c.exemplo, BorderBrush = Linha };
                tb.TextChanged += (s, e) => { tb.BorderBrush = Linha; };
                caixasCampos[c.chave] = tb; rotulosCampos[c.chave] = r;
                painelCampos.Children.Add(r); painelCampos.Children.Add(tb);
            }
        }

        List<Item> Escolhidos() => cat.Todos().Where(i => caixasItens.TryGetValue(i.id, out var cb) && cb.IsChecked == true).ToList();
        Dictionary<string, string> Valores() => caixasCampos.ToDictionary(k => k.Key, k => k.Value.Text ?? "");

        void Atualizar()
        {
            var esc = Escolhidos();
            var obrig = new HashSet<string>(esc.SelectMany(i => i.campos ?? new List<string>()));
            foreach (var kv in rotulosCampos)
            {
                var c = cat.CampoPorChave(kv.Key);
                kv.Value.Text = c.rotulo + (obrig.Contains(kv.Key) ? "  *" : "");
                kv.Value.FontWeight = obrig.Contains(kv.Key) ? FontWeights.SemiBold : FontWeights.Normal;
            }
            contador.Text = esc.Count + " rotina(s) marcada(s) · todas as vistas de cada rotina · ordem automática · um Ctrl+Z desfaz tudo";
        }

        void Recarregar()
        {
            try { var av = Atualizador.AtualizarRotinas(8, false, true); if (av != null) Escrever(av); cat = Catalogo.Carregar(out origemMenu); PreencherMenu(); PreencherCampos(); Atualizar(); Escrever("Menu recarregado de " + origemMenu); }
            catch (Exception ex) { Escrever("✗ " + ex.Message); }
        }

        public void Avisar(string s) => Escrever(s);

        void Escrever(string s)
        {
            log.AppendText(s + Environment.NewLine); log.ScrollToEnd();
            Dispatcher.Invoke(DispatcherPriority.Background, new Action(() => { }));   // deixa a janela redesenhar durante a execução
        }

        void Rodar(bool simular)
        {
            var esc = Escolhidos();
            if (esc.Count == 0) { MessageBox.Show(this, "Marque pelo menos uma rotina.", Title, MessageBoxButton.OK, MessageBoxImage.Information); return; }
            var valores = Valores();
            // pergunta SEMPRE antes de aplicar se faltar dado
            var faltam = esc.SelectMany(i => i.campos ?? new List<string>()).Distinct().Where(k => string.IsNullOrWhiteSpace(valores.TryGetValue(k, out var v) ? v : "")).ToList();
            if (faltam.Count > 0)
            {
                foreach (var k in faltam) if (caixasCampos.TryGetValue(k, out var tb)) tb.BorderBrush = Alerta;
                Dialogo("Preencha antes de " + (simular ? "simular" : "aplicar") + ":", faltam.Select(k => "• " + (cat.CampoPorChave(k)?.rotulo ?? k)),
                    "Os campos que faltam estão marcados em vermelho.", "OK", null);
                if (caixasCampos.TryGetValue(faltam[0], out var primeiro)) primeiro.Focus();
                return;
            }
            if (!simular && !Dialogo("Aplicar " + esc.Count + " rotina(s) em " + uidoc.Document.Title + "?", esc.Select(i => i.id + "   " + i.titulo),
                    "Tudo fica numa única ação \"Skill: rotinas do menu\" (Ctrl+Z desfaz). O projeto não é salvo.", "Aplicar", "Cancelar")) return;
            log.Clear();
            Mouse.OverrideCursor = Cursors.Wait;
            try
            {
                if (!simular) Escrever(Dados.Gravar(uidoc.Document, cat, valores));
                Executor.Executar(uidoc.Document, cat, esc, valores, simular, Escrever);
            }
            catch (Exception ex) { Escrever("✗ " + ex.Message); }
            finally { Mouse.OverrideCursor = null; }
        }

        // caixa de diálogo do suplemento: lista com rolagem e botões sempre visíveis (a MessageBox do Windows cresce
        // com a lista e, com muitas rotinas marcadas, os botões saíam da tela)
        bool Dialogo(string pergunta, IEnumerable<string> linhas, string rodape, string ok, string cancelar)
        {
            var area = SystemParameters.WorkArea;
            var d = new Window { Title = Title, Owner = this, Width = Math.Min(620, area.Width - 40), SizeToContent = SizeToContent.Height,
                MaxHeight = area.Height * 0.85, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ShowInTaskbar = false, FontFamily = FontFamily, FontSize = FontSize };
            var g = new Grid { Margin = new Thickness(16) };
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var t = new TextBlock { Text = pergunta, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = Grafite, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) };
            Grid.SetRow(t, 0); g.Children.Add(t);
            var lista = new TextBlock { Text = string.Join(Environment.NewLine, linhas), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(8, 6, 8, 6) };
            var sc = new ScrollViewer { Content = lista, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, BorderBrush = Brushes.LightGray, BorderThickness = new Thickness(1) };
            var borda = new Border { Child = sc, BorderBrush = Brushes.Gainsboro, BorderThickness = new Thickness(1) };
            Grid.SetRow(borda, 1); g.Children.Add(borda);
            if (!string.IsNullOrEmpty(rodape)) { var r = new TextBlock { Text = rodape, TextWrapping = TextWrapping.Wrap, Foreground = Brushes.DimGray, Margin = new Thickness(0, 10, 0, 0) }; Grid.SetRow(r, 2); g.Children.Add(r); }
            var bt = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
            bool resp = false;
            var bOk = new Button { Content = ok, Padding = new Thickness(16, 6, 16, 6), MinWidth = 90, IsDefault = true };
            bOk.Click += (s, e) => { resp = true; d.Close(); };
            bt.Children.Add(bOk);
            if (cancelar != null) { var bC = new Button { Content = cancelar, Padding = new Thickness(16, 6, 16, 6), MinWidth = 90, Margin = new Thickness(8, 0, 0, 0), IsCancel = true }; bC.Click += (s, e) => d.Close(); bt.Children.Add(bC); }
            Grid.SetRow(bt, 3); g.Children.Add(bt);
            d.Content = g;
            d.ShowDialog();
            return resp;
        }
    }
}
