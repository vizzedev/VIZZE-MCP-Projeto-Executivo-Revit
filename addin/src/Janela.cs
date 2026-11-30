using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shell;
using System.Windows.Threading;

namespace VZExecutivo
{
    /// <summary>Janela "Rotinas Revit executivo": menu com caixas de seleção, campos de dados, Simular e Aplicar.
    /// Visual em vidro (glassmorphism) cinza e preto (30/11/2026): no Windows 11 o fundo é o acrílico do sistema (o que está
    /// atrás aparece desfocado) com uma tinta fumê por cima; no Windows 10 o fundo é grafite sólido.</summary>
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

        static Brush Cor(string h) { var b = (Brush)new BrushConverter().ConvertFromString(h); b.Freeze(); return b; }
        static readonly Brush Texto = Cor("#F4F4F5");
        static readonly Brush Texto2 = Cor("#A6A6A6");
        static readonly Brush Linha = Cor("#33FFFFFF");
        static readonly Brush Alerta = Cor("#FF6B6B");
        static readonly bool Vidro = Environment.OSVersion.Version.Build >= 22621;   // Windows 11 22H2+: fundo acrílico do sistema

        // ---------- estilo (vidro cinza e preto) ----------
        const string Estilos = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <SolidColorBrush x:Key='Txt' Color='#F4F4F5'/>
  <SolidColorBrush x:Key='Txt2' Color='#A6A6A6'/>
  <Style TargetType='ScrollBar'>
    <Setter Property='Width' Value='6'/><Setter Property='MinWidth' Value='6'/><Setter Property='Height' Value='6'/><Setter Property='MinHeight' Value='6'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
      <Track x:Name='PART_Track' IsDirectionReversed='True'>
        <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border CornerRadius='3' Background='#55FFFFFF'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
      </Track></ControlTemplate></Setter.Value></Setter>
    <Style.Triggers>
      <Trigger Property='Orientation' Value='Horizontal'>
        <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
          <Track x:Name='PART_Track'>
            <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border CornerRadius='3' Background='#55FFFFFF'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
          </Track></ControlTemplate></Setter.Value></Setter>
      </Trigger>
    </Style.Triggers>
  </Style>
  <Style TargetType='CheckBox'>
    <Setter Property='Foreground' Value='{StaticResource Txt}'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'>
      <Border x:Name='fundo' Background='Transparent' CornerRadius='8' Padding='6,4'>
      <Grid><Grid.ColumnDefinitions><ColumnDefinition Width='Auto'/><ColumnDefinition Width='*'/></Grid.ColumnDefinitions>
        <Border x:Name='caixa' Width='17' Height='17' CornerRadius='5' BorderThickness='1' BorderBrush='#66FFFFFF' Background='#14FFFFFF' VerticalAlignment='Top' Margin='0,1,0,0'>
          <Path x:Name='marca' Data='M 3.5 8.5 L 7 12 L 13.5 4.5' Stroke='#111111' StrokeThickness='2' StrokeStartLineCap='Round' StrokeEndLineCap='Round' Visibility='Collapsed'/>
        </Border>
        <ContentPresenter Grid.Column='1' Margin='9,0,0,0' VerticalAlignment='Center'/>
      </Grid></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='fundo' Property='Background' Value='#14FFFFFF'/></Trigger>
        <Trigger Property='IsChecked' Value='True'>
          <Setter TargetName='marca' Property='Visibility' Value='Visible'/>
          <Setter TargetName='caixa' Property='BorderBrush' Value='#00000000'/>
          <Setter TargetName='caixa' Property='Background'><Setter.Value><LinearGradientBrush StartPoint='0,0' EndPoint='1,1'><GradientStop Color='#F5F5F5' Offset='0'/><GradientStop Color='#BDBDBD' Offset='1'/></LinearGradientBrush></Setter.Value></Setter>
        </Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.45'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='TextBox'>
    <Setter Property='Foreground' Value='{StaticResource Txt}'/><Setter Property='CaretBrush' Value='White'/><Setter Property='SelectionBrush' Value='#88FFFFFF'/>
    <Setter Property='BorderBrush' Value='#33FFFFFF'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'>
      <Border x:Name='b' CornerRadius='9' Background='#1AFFFFFF' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' Padding='8,5'>
        <ScrollViewer x:Name='PART_ContentHost'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='Background' Value='#26FFFFFF'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Bt' TargetType='Button'>
    <Setter Property='Foreground' Value='{StaticResource Txt}'/><Setter Property='Cursor' Value='Hand'/><Setter Property='FontWeight' Value='SemiBold'/><Setter Property='MinWidth' Value='90'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Border x:Name='b' CornerRadius='18' Background='#1FFFFFFF' BorderBrush='#40FFFFFF' BorderThickness='1' Padding='20,8'>
        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#33FFFFFF'/></Trigger>
        <Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Background' Value='#14FFFFFF'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#99FFFFFF'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='BtP' TargetType='Button' BasedOn='{StaticResource Bt}'>
    <Setter Property='Foreground' Value='#111111'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Border x:Name='b' CornerRadius='18' BorderThickness='1' BorderBrush='#66FFFFFF' Padding='22,8'>
        <Border.Background><LinearGradientBrush StartPoint='0,0' EndPoint='1,1'><GradientStop Color='#F2FFFFFF' Offset='0'/><GradientStop Color='#E0CFCFCF' Offset='1'/></LinearGradientBrush></Border.Background>
        <Border.Effect><DropShadowEffect Color='#FFFFFF' BlurRadius='16' ShadowDepth='0' Opacity='0.22'/></Border.Effect>
        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.9'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
</ResourceDictionary>";
        static ResourceDictionary estilos;
        static ResourceDictionary Recursos() => estilos ?? (estilos = (ResourceDictionary)XamlReader.Parse(Estilos));

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        /// <summary>Aplica o vidro (Windows 11) ou o fundo grafite sólido (Windows 10) a uma janela do suplemento.</summary>
        static void AplicarVidro(Window w, double alturaTitulo)
        {
            w.Resources.MergedDictionaries.Add(Recursos());
            w.Foreground = Texto;
            w.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
            if (!Vidro) { w.Background = Cor("#1E1E20"); w.SourceInitialized += (s, e) => Dwm(w, 20, 1); return; }
            w.Background = Brushes.Transparent;
            WindowChrome.SetWindowChrome(w, new WindowChrome { GlassFrameThickness = new Thickness(-1), CaptionHeight = alturaTitulo, ResizeBorderThickness = new Thickness(6), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = true });
            w.SourceInitialized += (s, e) =>
            {
                var h = new WindowInteropHelper(w).Handle;
                HwndSource.FromHwnd(h).CompositionTarget.BackgroundColor = Colors.Transparent;
                Dwm(w, 20, 1);   // barra de título escura
                Dwm(w, 33, 2);   // cantos arredondados
                Dwm(w, 38, 3);   // fundo acrílico
            };
        }
        static void Dwm(Window w, int attr, int v) { try { DwmSetWindowAttribute(new WindowInteropHelper(w).Handle, attr, ref v, 4); } catch { } }

        /// <summary>Tinta fumê sobre o vidro: preto que clareia para grafite.</summary>
        static Brush Tinta() => Vidro
            ? new LinearGradientBrush(new GradientStopCollection { new GradientStop(Color.FromArgb(0xA6, 0x0A, 0x0A, 0x0B), 0), new GradientStop(Color.FromArgb(0x94, 0x1A, 0x1A, 0x1C), 0.55), new GradientStop(Color.FromArgb(0x99, 0x2B, 0x2B, 0x2E), 1) }, 35)
            : (Brush)Brushes.Transparent;

        static Border Cartao(UIElement filho, Thickness padding) => new Border
        {
            Background = Cor("#14FFFFFF"), BorderBrush = Linha, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Padding = padding,
            Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 24, ShadowDepth = 4, Opacity = 0.25 }, Child = filho
        };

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
            FontSize = 12.5;
            AplicarVidro(this, 44);
            Montar();
        }

        void Montar()
        {
            var raiz = new Grid { Margin = new Thickness(18, 0, 18, 16) };
            raiz.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Vidro ? 44 : 10) });   // barra de título (no vidro ela é desenhada aqui)
            raiz.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            raiz.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            raiz.RowDefinitions.Add(new RowDefinition { Height = new GridLength(150) });
            raiz.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // barra de título: marca + nome (os botões minimizar/maximizar/fechar são os do Windows)
            if (Vidro)
            {
                var barra = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                barra.Children.Add(new Border
                {
                    Width = 22, Height = 22, CornerRadius = new CornerRadius(7),
                    Background = new LinearGradientBrush(Color.FromRgb(0xF2, 0xF2, 0xF2), Color.FromRgb(0x8C, 0x8C, 0x8C), 45),
                    Child = new TextBlock { Text = "V", Foreground = Cor("#111111"), FontWeight = FontWeights.Bold, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                });
                barra.Children.Add(new TextBlock { Text = "VZ Executivo", Foreground = Texto2, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
                raiz.Children.Add(barra);
            }

            // cabeçalho
            var cab = new StackPanel { Margin = new Thickness(2, 4, 0, 14) };
            cab.Children.Add(new TextBlock { Text = "Rotinas Revit executivo", FontSize = 22, FontWeight = FontWeights.SemiBold, Foreground = Texto });
            cab.Children.Add(new TextBlock { Text = uidoc.Document.Title + "   ·   suplemento " + typeof(Janela).Assembly.GetName().Version.ToString(3) + "   ·   menu " + (cat.versao ?? "?") + " (" + origemMenu + ")", Foreground = Texto2, Margin = new Thickness(0, 2, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis });
            Grid.SetRow(cab, 1); raiz.Children.Add(cab);

            // corpo: menu | campos
            var corpo = new Grid();
            corpo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.35, GridUnitType.Star) });
            corpo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            corpo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            painelMenu = new StackPanel();
            var scMenu = new ScrollViewer { Content = painelMenu, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            corpo.Children.Add(Moldura("MENU", scMenu, 0));
            painelCampos = new StackPanel { Margin = new Thickness(0, 0, 6, 0) };
            var scCampos = new ScrollViewer { Content = painelCampos, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            corpo.Children.Add(Moldura("DADOS DO PROJETO   (* obrigatório para o que está marcado)", scCampos, 2));
            Grid.SetRow(corpo, 2); raiz.Children.Add(corpo);

            // relatório
            log = new TextBox { IsReadOnly = true, FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 11.5, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, TextWrapping = TextWrapping.NoWrap, Margin = new Thickness(0, 14, 0, 0) };
            Grid.SetRow(log, 3); raiz.Children.Add(log);

            // rodapé
            var rod = new DockPanel { Margin = new Thickness(0, 14, 0, 0), LastChildFill = false };
            contador = new TextBlock { Foreground = Texto2, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            DockPanel.SetDock(contador, Dock.Left); rod.Children.Add(contador);
            var bFechar = Botao("Fechar", false); bFechar.Click += (s, e) => Close();
            var bAplicar = Botao("Aplicar", true); bAplicar.Click += (s, e) => Rodar(false);
            var bSimular = Botao("Simular", false); bSimular.Click += (s, e) => Rodar(true);
            var bRecarregar = Botao("Recarregar menu", false); bRecarregar.Click += (s, e) => Recarregar();
            foreach (var b in new[] { bFechar, bAplicar, bSimular, bRecarregar }) { DockPanel.SetDock(b, Dock.Right); rod.Children.Add(b); }
            Grid.SetRow(rod, 4); raiz.Children.Add(rod);

            Content = new Border { Background = Tinta(), Child = raiz };
            PreencherMenu();
            PreencherCampos();
            Atualizar();
        }

        Border Moldura(string titulo, UIElement conteudo, int coluna)
        {
            var sp = new DockPanel();
            var t = new TextBlock { Text = titulo, FontWeight = FontWeights.SemiBold, Foreground = Texto2, FontSize = 11, Margin = new Thickness(4, 0, 0, 8) };
            DockPanel.SetDock(t, Dock.Top); sp.Children.Add(t); sp.Children.Add(conteudo);
            var b = Cartao(sp, new Thickness(12));
            Grid.SetColumn(b, coluna);
            return b;
        }

        static Button Botao(string texto, bool principal) => new Button { Content = texto, Margin = new Thickness(10, 0, 0, 0), Style = (Style)Recursos()[principal ? "BtP" : "Bt"] };

        void PreencherMenu()
        {
            painelMenu.Children.Clear(); caixasItens.Clear();
            foreach (var menu in cat.menus)
            {
                var filhos = new StackPanel { Margin = new Thickness(22, 0, 0, 6) };
                var grupo = new CheckBox { Content = menu.id + "   " + menu.titulo, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 0, 0), IsThreeState = false };
                foreach (var it in menu.itens)
                {
                    var cb = new CheckBox { Content = new TextBlock { Text = it.id + "   " + it.titulo + (it.emBreve ? "   (em breve)" : ""), TextWrapping = TextWrapping.Wrap }, IsEnabled = !it.emBreve, Tag = it };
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
                var r = new TextBlock { Text = c.rotulo, Margin = new Thickness(2, 8, 0, 4), Foreground = Texto2 };
                var tb = new TextBox { Text = valores.TryGetValue(c.chave, out var v) ? v : "", ToolTip = "Exemplo: " + c.exemplo, BorderBrush = Linha };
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
                bool o = obrig.Contains(kv.Key);
                kv.Value.Text = c.rotulo + (o ? "  *" : "");
                kv.Value.FontWeight = o ? FontWeights.SemiBold : FontWeights.Normal;
                kv.Value.Foreground = o ? Texto : Texto2;
            }
            contador.Text = esc.Count + " rotina(s) marcada(s) · ordem automática · um Ctrl+Z desfaz tudo";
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
            if (esc.Count == 0) { Dialogo("Marque pelo menos uma rotina.", new string[0], null, "OK", null); return; }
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

        // caixa de diálogo do suplemento, no mesmo vidro: lista com rolagem e botões sempre visíveis (a MessageBox do Windows
        // cresce com a lista e, com muitas rotinas marcadas, os botões saíam da tela)
        bool Dialogo(string pergunta, IEnumerable<string> linhas, string rodape, string ok, string cancelar)
        {
            var area = SystemParameters.WorkArea;
            var d = new Window { Title = Title, Owner = this, Width = Math.Min(620, area.Width - 40), SizeToContent = SizeToContent.Height,
                MaxHeight = area.Height * 0.85, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ShowInTaskbar = false, FontSize = FontSize };
            AplicarVidro(d, 32);
            var g = new Grid { Margin = new Thickness(20, Vidro ? 34 : 18, 20, 18) };
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var t = new TextBlock { Text = pergunta, FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = Texto, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };
            Grid.SetRow(t, 0); g.Children.Add(t);
            var itens = linhas.ToList();
            if (itens.Count > 0)
            {
                var lista = new TextBlock { Text = string.Join(Environment.NewLine, itens), TextWrapping = TextWrapping.Wrap, Foreground = Texto, LineHeight = 20 };
                var sc = new ScrollViewer { Content = lista, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
                var borda = Cartao(sc, new Thickness(12, 8, 12, 8)); borda.Effect = null;
                Grid.SetRow(borda, 1); g.Children.Add(borda);
            }
            if (!string.IsNullOrEmpty(rodape)) { var r = new TextBlock { Text = rodape, TextWrapping = TextWrapping.Wrap, Foreground = Texto2, Margin = new Thickness(0, 12, 0, 0) }; Grid.SetRow(r, 2); g.Children.Add(r); }
            var bt = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
            bool resp = false;
            var bOk = Botao(ok, true); bOk.IsDefault = true;
            bOk.Click += (s, e) => { resp = true; d.Close(); };
            if (cancelar != null) { var bC = Botao(cancelar, false); bC.IsCancel = true; bC.Click += (s, e) => d.Close(); bt.Children.Add(bC); }
            bt.Children.Add(bOk);
            Grid.SetRow(bt, 3); g.Children.Add(bt);
            d.Content = new Border { Background = Tinta(), Child = g };
            d.ShowDialog();
            return resp;
        }
    }
}
