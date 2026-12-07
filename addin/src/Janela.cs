using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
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
    /// <summary>Janela "Rotinas do executivo": navegação por etapas, rotinas em cartões por grupo, dados do projeto em seções,
    /// Simular e Aplicar. Visual em vidro (glassmorphism) cinza e preto (30/11/2026): no Windows 11 o fundo é o acrílico do
    /// sistema (o que está atrás aparece desfocado) com uma tinta fumê por cima; no Windows 10 o fundo é grafite sólido.
    /// Layout em três colunas (07/12/2026): etapas | rotinas | dados.</summary>
    public class Janela : Window
    {
        readonly Autodesk.Revit.UI.UIDocument uidoc;
        Catalogo cat;
        string origemMenu;
        readonly Dictionary<string, CheckBox> caixasItens = new Dictionary<string, CheckBox>();
        readonly Dictionary<string, TextBox> caixasCampos = new Dictionary<string, TextBox>();
        readonly Dictionary<string, TextBlock> rotulosCampos = new Dictionary<string, TextBlock>();
        readonly Dictionary<string, FrameworkElement> blocosCampos = new Dictionary<string, FrameworkElement>();
        readonly List<(TextBlock cab, List<string> chaves)> secoesCampos = new List<(TextBlock, List<string>)>();
        readonly List<Grupo> grupos = new List<Grupo>();
        StackPanel painelMenu, painelCampos, painelNav;
        ScrollViewer scMenu;
        TextBox log, busca;
        TextBlock contador, chipMenu, avisoCampos, semResultado;
        CheckBox soNecessarios;
        Grupo navAtivo;
        bool sincronizando;

        /// <summary>Um menu do menu.json na tela: cartão, caixa "Todas", contagem e botão da navegação lateral.</summary>
        class Grupo
        {
            public Menu menu;
            public Border cartao, nav, pilula;
            public CheckBox todas;
            public TextBlock contagem, contagemNav;
            public readonly List<LinhaRotina> linhas = new List<LinhaRotina>();
            public readonly List<(TextBlock cab, List<LinhaRotina> linhas)> secoes = new List<(TextBlock, List<LinhaRotina>)>();
        }
        class LinhaRotina { public Item item; public CheckBox cb; public string busca; }

        static Brush Cor(string h) { var b = (Brush)new BrushConverter().ConvertFromString(h); b.Freeze(); return b; }
        static readonly Brush Texto = Cor("#F4F4F5");
        static readonly Brush Texto2 = Cor("#A6A6A6");
        static readonly Brush Texto3 = Cor("#7C7C80");
        static readonly Brush Linha = Cor("#33FFFFFF");
        static readonly Brush Alerta = Cor("#FF6B6B");
        static readonly Brush NavHover = Cor("#12FFFFFF");
        static readonly Brush NavAtivo = Cor("#24FFFFFF");
        static readonly bool Vidro = Environment.OSVersion.Version.Build >= 22621;   // Windows 11 22H2+: fundo acrílico do sistema
        static readonly CultureInfo Br = new CultureInfo("pt-BR");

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
    <Setter Property='Padding' Value='6,4'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'>
      <Border x:Name='fundo' Background='Transparent' CornerRadius='9' Padding='{TemplateBinding Padding}'>
      <Grid><Grid.ColumnDefinitions><ColumnDefinition Width='Auto'/><ColumnDefinition Width='*'/></Grid.ColumnDefinitions>
        <Border x:Name='caixa' Width='17' Height='17' CornerRadius='5' BorderThickness='1' BorderBrush='#66FFFFFF' Background='#14FFFFFF' VerticalAlignment='Top' Margin='0,1,0,0'>
          <Grid>
            <Path x:Name='marca' Data='M 3.5 8.5 L 7 12 L 13.5 4.5' Stroke='#111111' StrokeThickness='2' StrokeStartLineCap='Round' StrokeEndLineCap='Round' Visibility='Collapsed'/>
            <Path x:Name='traco' Data='M 4 8 L 12 8' Stroke='#111111' StrokeThickness='2' StrokeStartLineCap='Round' StrokeEndLineCap='Round' Visibility='Collapsed'/>
          </Grid>
        </Border>
        <ContentPresenter Grid.Column='1' Margin='10,0,0,0' VerticalAlignment='Center'/>
      </Grid></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='fundo' Property='Background' Value='#12FFFFFF'/><Setter TargetName='caixa' Property='BorderBrush' Value='#99FFFFFF'/></Trigger>
        <Trigger Property='IsChecked' Value='True'>
          <Setter TargetName='marca' Property='Visibility' Value='Visible'/>
          <Setter TargetName='caixa' Property='BorderBrush' Value='#00000000'/>
          <Setter TargetName='fundo' Property='Background' Value='#0DFFFFFF'/>
          <Setter TargetName='caixa' Property='Background'><Setter.Value><LinearGradientBrush StartPoint='0,0' EndPoint='1,1'><GradientStop Color='#F5F5F5' Offset='0'/><GradientStop Color='#BDBDBD' Offset='1'/></LinearGradientBrush></Setter.Value></Setter>
        </Trigger>
        <Trigger Property='IsChecked' Value='{x:Null}'>
          <Setter TargetName='traco' Property='Visibility' Value='Visible'/>
          <Setter TargetName='caixa' Property='BorderBrush' Value='#00000000'/>
          <Setter TargetName='caixa' Property='Background' Value='#BDBDBD'/>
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
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='Background' Value='#26FFFFFF'/><Setter TargetName='b' Property='BorderBrush' Value='#80FFFFFF'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='TxLog' TargetType='TextBox'>
    <Setter Property='Foreground' Value='#D6D6D8'/><Setter Property='CaretBrush' Value='White'/><Setter Property='SelectionBrush' Value='#88FFFFFF'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'>
      <ScrollViewer x:Name='PART_ContentHost'/></ControlTemplate></Setter.Value></Setter>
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
  <Style x:Key='BtFant' TargetType='Button' BasedOn='{StaticResource Bt}'>
    <Setter Property='Foreground' Value='#A6A6A6'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Border x:Name='b' CornerRadius='18' Background='Transparent' BorderBrush='Transparent' BorderThickness='1' Padding='16,8'>
        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#14FFFFFF'/><Setter Property='Foreground' Value='#F4F4F5'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#66FFFFFF'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='BtP' TargetType='Button' BasedOn='{StaticResource Bt}'>
    <Setter Property='Foreground' Value='#111111'/><Setter Property='MinWidth' Value='120'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Border x:Name='b' CornerRadius='18' BorderThickness='1' BorderBrush='#66FFFFFF' Padding='22,8'>
        <Border.Background><LinearGradientBrush StartPoint='0,0' EndPoint='1,1'><GradientStop Color='#F2FFFFFF' Offset='0'/><GradientStop Color='#E0CFCFCF' Offset='1'/></LinearGradientBrush></Border.Background>
        <Border.Effect><DropShadowEffect Color='#FFFFFF' BlurRadius='16' ShadowDepth='0' Opacity='0.22'/></Border.Effect>
        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.9'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Lk' TargetType='Button'>
    <Setter Property='Foreground' Value='#A6A6A6'/><Setter Property='Cursor' Value='Hand'/><Setter Property='FontSize' Value='11.5'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Border x:Name='b' CornerRadius='8' Background='Transparent' Padding='8,3'><ContentPresenter VerticalAlignment='Center'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#14FFFFFF'/><Setter Property='Foreground' Value='#F4F4F5'/></Trigger>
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
            Title = "Rotinas do executivo";
            // cabe sempre na área útil da tela (telas de 768 px de altura, barra de tarefas)
            var area = SystemParameters.WorkArea;
            Width = Math.Min(1200, area.Width - 20); Height = Math.Min(780, area.Height - 10);
            MinWidth = Math.Min(960, area.Width - 20); MinHeight = Math.Min(520, area.Height - 10);
            MaxHeight = area.Height;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontSize = 12.5;
            AplicarVidro(this, 44);
            Montar();
            // Ctrl+F: buscar rotina
            PreviewKeyDown += (s, e) => { if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) { busca.Focus(); busca.SelectAll(); e.Handled = true; } };
        }

        void Montar()
        {
            var raiz = new Grid { Margin = new Thickness(18, 0, 18, 16) };
            raiz.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Vidro ? 44 : 10) });   // barra de título (no vidro ela é desenhada aqui)
            raiz.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });                   // cabeçalho
            raiz.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // etapas | rotinas | dados
            raiz.RowDefinitions.Add(new RowDefinition { Height = new GridLength(132) });               // relatório
            raiz.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });                   // rodapé

            // barra de título: marca + nome (os botões minimizar/maximizar/fechar são os do Windows)
            if (Vidro)
            {
                var barra = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                barra.Children.Add(Selo("V", 22, 12));
                barra.Children.Add(new TextBlock { Text = "VZ Executivo", Foreground = Texto2, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
                raiz.Children.Add(barra);
            }

            // cabeçalho: título + projeto | versões e recarregar
            var cab = new DockPanel { Margin = new Thickness(2, 4, 0, 16) };
            var direita = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            direita.Children.Add(Chip("suplemento " + typeof(Janela).Assembly.GetName().Version.ToString(3), out _));
            direita.Children.Add(Chip("", out chipMenu));
            var bRecarregar = Link("↻  Recarregar menu"); bRecarregar.Margin = new Thickness(6, 0, 0, 0); bRecarregar.Click += (s, e) => Recarregar();
            bRecarregar.ToolTip = "Baixa a versão mais nova das rotinas e do menu e monta a janela de novo";
            direita.Children.Add(bRecarregar);
            DockPanel.SetDock(direita, Dock.Right); cab.Children.Add(direita);
            var titulo = new StackPanel();
            titulo.Children.Add(new TextBlock { Text = "Rotinas do executivo", FontSize = 24, FontWeight = FontWeights.SemiBold, Foreground = Texto });
            titulo.Children.Add(new TextBlock { Text = uidoc.Document.Title, Foreground = Texto2, FontSize = 13, Margin = new Thickness(1, 2, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis });
            cab.Children.Add(titulo);
            Grid.SetRow(cab, 1); raiz.Children.Add(cab);

            // corpo: etapas | rotinas | dados
            var corpo = new Grid();
            corpo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(218) });
            corpo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            corpo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 380 });
            corpo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            corpo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(310) });

            // etapas (navegação)
            painelNav = new StackPanel();
            var etapas = Moldura("ETAPAS", new ScrollViewer { Content = painelNav, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }, null);
            Grid.SetColumn(etapas, 0); corpo.Children.Add(etapas);

            // rotinas: busca + cartões
            busca = new TextBox { ToolTip = "Filtra pelo nome, número ou script da rotina (Ctrl+F)" };
            var dica = new TextBlock { Text = "⌕   Buscar rotina…", Foreground = Texto3, IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
            busca.TextChanged += (s, e) => { dica.Visibility = busca.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; Filtrar(); };
            var caixaBusca = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            caixaBusca.Children.Add(busca); caixaBusca.Children.Add(dica);
            painelMenu = new StackPanel { Margin = new Thickness(0, 0, 8, 0) };
            semResultado = new TextBlock { Text = "Nenhuma rotina encontrada.", Foreground = Texto2, Margin = new Thickness(4, 12, 0, 0), Visibility = Visibility.Collapsed };
            var listaMenu = new StackPanel(); listaMenu.Children.Add(painelMenu); listaMenu.Children.Add(semResultado);
            scMenu = new ScrollViewer { Content = listaMenu, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            scMenu.ScrollChanged += (s, e) => AtualizarNavPelaRolagem();
            var rotinas = new DockPanel();
            DockPanel.SetDock(caixaBusca, Dock.Top); rotinas.Children.Add(caixaBusca); rotinas.Children.Add(scMenu);
            var bLimpar = Link("Limpar seleção"); bLimpar.Click += (s, e) => MarcarTodos(false);
            var mRotinas = Moldura("ROTINAS", rotinas, bLimpar);
            Grid.SetColumn(mRotinas, 2); corpo.Children.Add(mRotinas);

            // dados do projeto
            painelCampos = new StackPanel { Margin = new Thickness(0, 0, 8, 0) };
            avisoCampos = new TextBlock { Text = "Marque rotinas para ver aqui só os dados que elas pedem.", Foreground = Texto2, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, 4, 0, 0), Visibility = Visibility.Collapsed };
            var listaCampos = new StackPanel(); listaCampos.Children.Add(avisoCampos); listaCampos.Children.Add(painelCampos);
            soNecessarios = new CheckBox { Content = new TextBlock { Text = "Só os necessários", FontSize = 11.5, Foreground = Texto2 }, Padding = new Thickness(4, 2, 4, 2), ToolTip = "Mostra só os dados pedidos pelas rotinas marcadas" };
            soNecessarios.Checked += (s, e) => Atualizar(); soNecessarios.Unchecked += (s, e) => Atualizar();
            var mDados = Moldura("DADOS DO PROJETO", new ScrollViewer { Content = listaCampos, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }, soNecessarios);
            Grid.SetColumn(mDados, 4); corpo.Children.Add(mDados);
            Grid.SetRow(corpo, 2); raiz.Children.Add(corpo);

            // relatório
            log = new TextBox { IsReadOnly = true, Style = (Style)Recursos()["TxLog"], FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 11.5, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, TextWrapping = TextWrapping.NoWrap };
            var bLimparLog = Link("Limpar"); bLimparLog.Click += (s, e) => log.Clear();
            var mLog = Moldura("RELATÓRIO", log, bLimparLog); mLog.Margin = new Thickness(0, 14, 0, 0); mLog.Effect = null;
            Grid.SetRow(mLog, 3); raiz.Children.Add(mLog);

            // rodapé: resumo | Fechar  Simular  [Aplicar]
            var rod = new DockPanel { Margin = new Thickness(0, 14, 0, 0), LastChildFill = true };
            var bAplicar = Botao("Aplicar", "BtP"); bAplicar.Click += (s, e) => Rodar(false);
            bAplicar.ToolTip = "Roda as rotinas marcadas no modelo (um Ctrl+Z desfaz tudo)";
            var bSimular = Botao("Simular", "Bt"); bSimular.Click += (s, e) => Rodar(true);
            bSimular.ToolTip = "Mostra no relatório o que seria feito, sem alterar o modelo";
            var bFechar = Botao("Fechar", "BtFant"); bFechar.Click += (s, e) => Close();
            foreach (var b in new[] { bAplicar, bSimular, bFechar }) { DockPanel.SetDock(b, Dock.Right); rod.Children.Add(b); }
            contador = new TextBlock { Foreground = Texto2, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(4, 0, 0, 0) };
            rod.Children.Add(contador);
            Grid.SetRow(rod, 4); raiz.Children.Add(rod);

            Content = new Border { Background = Tinta(), Child = raiz };
            PreencherMenu();
            PreencherCampos();
            Atualizar();
        }

        // ---------- peças visuais ----------

        Border Moldura(string titulo, UIElement conteudo, UIElement acao)
        {
            var dp = new DockPanel();
            var topo = new DockPanel { Margin = new Thickness(4, 0, 0, 10), MinHeight = 22 };
            if (acao != null) { DockPanel.SetDock(acao, Dock.Right); topo.Children.Add(acao); }
            topo.Children.Add(new TextBlock { Text = titulo, FontWeight = FontWeights.SemiBold, Foreground = Texto2, FontSize = 11, VerticalAlignment = VerticalAlignment.Center });
            DockPanel.SetDock(topo, Dock.Top); dp.Children.Add(topo); dp.Children.Add(conteudo);
            return Cartao(dp, new Thickness(14, 12, 10, 12));
        }

        static Button Botao(string texto, string estilo) => new Button { Content = texto, Margin = new Thickness(10, 0, 0, 0), Style = (Style)Recursos()[estilo] };
        static Button Botao(string texto, bool principal) => Botao(texto, principal ? "BtP" : "Bt");
        static Button Link(string texto) => new Button { Content = texto, Style = (Style)Recursos()["Lk"], VerticalAlignment = VerticalAlignment.Center };

        /// <summary>Selo claro com texto escuro (marca da janela e números dos grupos).</summary>
        static Border Selo(string texto, double lado, double fonte) => new Border
        {
            Width = lado, Height = lado, CornerRadius = new CornerRadius(lado * 0.3),
            Background = new LinearGradientBrush(Color.FromRgb(0xF2, 0xF2, 0xF2), Color.FromRgb(0x8C, 0x8C, 0x8C), 45),
            Child = new TextBlock { Text = texto, Foreground = Cor("#111111"), FontWeight = FontWeights.Bold, FontSize = fonte, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
        };

        static Border Chip(string texto, out TextBlock tb)
        {
            tb = new TextBlock { Text = texto, FontSize = 11, Foreground = Texto2 };
            return new Border { CornerRadius = new CornerRadius(10), Background = Cor("#12FFFFFF"), BorderBrush = Linha, BorderThickness = new Thickness(1), Padding = new Thickness(9, 2, 9, 3), Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Child = tb };
        }

        /// <summary>"COTAS INTERNAS" → "Cotas internas" (títulos em maiúsculas do menu.json; títulos já com minúsculas ficam como estão).</summary>
        static string Frase(string s)
        {
            if (string.IsNullOrWhiteSpace(s) || s.Any(char.IsLower)) return s ?? "";
            var t = s.ToLower(Br);
            foreach (var sigla in new[] { "QR", "PDF", "DWG" }) t = Regex.Replace(t, @"\b" + sigla.ToLowerInvariant() + @"\b", sigla);
            int i = 0; while (i < t.Length && !char.IsLetter(t[i])) i++;
            return i < t.Length ? t.Substring(0, i) + char.ToUpper(t[i], Br) + t.Substring(i + 1) : t;
        }

        /// <summary>Separa "TÍTULO (DETALHE)" em título e detalhe.</summary>
        static void Dividir(string titulo, out string principal, out string detalhe)
        {
            titulo = (titulo ?? "").Trim();
            int i = titulo.IndexOf(" (", StringComparison.Ordinal);
            if (i > 0 && titulo.EndsWith(")")) { principal = titulo.Substring(0, i); detalhe = titulo.Substring(i + 2, titulo.Length - i - 3); }
            else { principal = titulo; detalhe = null; }
        }

        /// <summary>Sem acento e em minúsculas, para a busca.</summary>
        static string Normalizar(string s)
        {
            var d = (s ?? "").Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(d.Length);
            foreach (var ch in d) if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append(char.ToLowerInvariant(ch));
            return sb.ToString();
        }

        // ---------- rotinas ----------

        void PreencherMenu()
        {
            painelMenu.Children.Clear(); painelNav.Children.Clear(); caixasItens.Clear(); grupos.Clear(); navAtivo = null;
            chipMenu.Text = "menu " + (cat.versao ?? "?");
            ((FrameworkElement)chipMenu.Parent).ToolTip = "Menu lido de " + origemMenu;
            string faseAtual = null;
            foreach (var menu in cat.menus)
            {
                if (!string.IsNullOrWhiteSpace(menu.fase) && menu.fase != faseAtual)
                {
                    faseAtual = menu.fase;
                    painelNav.Children.Add(new TextBlock { Text = faseAtual.ToUpper(Br), FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = Texto3, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(8, painelNav.Children.Count == 0 ? 2 : 16, 0, 6) });
                }
                var g = new Grupo { menu = menu };
                MontarCartao(g);
                MontarNav(g);
                grupos.Add(g);
                Sincronizar(g);
            }
            if (grupos.Count > 0) AtivarNav(grupos[0]);
            if (busca != null && busca.Text.Length > 0) Filtrar();
        }

        void MontarCartao(Grupo g)
        {
            var menu = g.menu;
            var sp = new StackPanel();

            // cabeçalho do grupo: selo | título e descrição | contagem e "Todas"
            var cab = new Grid { Margin = new Thickness(2, 0, 0, 0) };
            cab.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            cab.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cab.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var selo = Selo(menu.id, 30, 13); selo.VerticalAlignment = VerticalAlignment.Top; cab.Children.Add(selo);
            var tit = new StackPanel { Margin = new Thickness(12, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
            tit.Children.Add(new TextBlock { Text = Frase(menu.titulo), FontSize = 15.5, FontWeight = FontWeights.SemiBold, Foreground = Texto, TextWrapping = TextWrapping.Wrap });
            if (!string.IsNullOrWhiteSpace(menu.descricao)) tit.Children.Add(new TextBlock { Text = menu.descricao, FontSize = 11.5, Foreground = Texto2, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 1, 0, 0) });
            Grid.SetColumn(tit, 1); cab.Children.Add(tit);
            var dir = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            g.contagem = new TextBlock { Foreground = Texto2, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
            g.todas = new CheckBox { Content = new TextBlock { Text = "Todas", FontSize = 11.5, Foreground = Texto2 }, Padding = new Thickness(6, 3, 8, 3), ToolTip = "Marca ou desmarca todas as rotinas deste grupo" };
            g.todas.Click += (s, e) => MarcarGrupo(g);
            dir.Children.Add(g.contagem); dir.Children.Add(g.todas);
            Grid.SetColumn(dir, 2); cab.Children.Add(dir);
            sp.Children.Add(cab);
            sp.Children.Add(new Border { Height = 1, Background = Linha, Margin = new Thickness(0, 12, 0, 6) });

            // rotinas (com subtítulos de seção quando houver)
            string secaoAtual = null; List<LinhaRotina> linhasSecao = null;
            foreach (var it in menu.itens)
            {
                if (!string.IsNullOrWhiteSpace(it.secao) && it.secao != secaoAtual)
                {
                    secaoAtual = it.secao;
                    var t = new TextBlock { Text = it.secao.ToUpper(Br), FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = Texto3, Margin = new Thickness(8, linhasSecao == null ? 4 : 12, 0, 4) };
                    linhasSecao = new List<LinhaRotina>();
                    g.secoes.Add((t, linhasSecao));
                    sp.Children.Add(t);
                }
                var l = MontarLinha(g, it);
                g.linhas.Add(l); linhasSecao?.Add(l);
                sp.Children.Add(l.cb);
            }

            g.cartao = Cartao(sp, new Thickness(16, 14, 12, 10));
            g.cartao.Margin = new Thickness(0, 0, 0, 12);
            g.cartao.Effect = null;   // a sombra fica na moldura; dentro dela os cartões são planos (mais leve e mais limpo)
            g.cartao.Background = Cor("#0FFFFFFF");
            painelMenu.Children.Add(g.cartao);
        }

        LinhaRotina MontarLinha(Grupo g, Item it)
        {
            Dividir(it.titulo, out var principal, out var detalhe);
            if (!string.IsNullOrWhiteSpace(it.descricao)) detalhe = it.descricao;
            var grade = new Grid();
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(38) });
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grade.Children.Add(new TextBlock { Text = it.id, Foreground = Texto3, FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 11, Margin = new Thickness(0, 1, 0, 0) });
            var textos = new StackPanel();
            textos.Children.Add(new TextBlock { Text = Frase(principal), Foreground = Texto, TextWrapping = TextWrapping.Wrap });
            if (!string.IsNullOrWhiteSpace(detalhe)) textos.Children.Add(new TextBlock { Text = Frase(detalhe), Foreground = Texto2, FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 1, 0, 0) });
            Grid.SetColumn(textos, 1); grade.Children.Add(textos);
            var etiquetas = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(8, 0, 0, 0) };
            if (it.emBreve) etiquetas.Children.Add(Chip("em breve", out _));
            var pedidos = (it.campos ?? new List<string>()).Select(k => cat.CampoPorChave(k)?.rotulo ?? k).ToList();
            if (pedidos.Count > 0)
            {
                var ch = Chip(pedidos.Count == 1 ? "1 dado" : pedidos.Count + " dados", out _);
                ch.ToolTip = "Pede:" + Environment.NewLine + string.Join(Environment.NewLine, pedidos.Select(p => "• " + p));
                etiquetas.Children.Add(ch);
            }
            Grid.SetColumn(etiquetas, 2); grade.Children.Add(etiquetas);

            var cb = new CheckBox { Content = grade, IsEnabled = !it.emBreve, Tag = it, Padding = new Thickness(8, 6, 8, 6), Margin = new Thickness(0, 1, 0, 1) };
            cb.Checked += (s, e) => { if (!sincronizando) { Sincronizar(g); Atualizar(); } };
            cb.Unchecked += (s, e) => { if (!sincronizando) { Sincronizar(g); Atualizar(); } };
            caixasItens[it.id] = cb;
            var scripts = string.Join(" ", (it.execucoes ?? new List<Execucao>()).Select(x => x.script));
            return new LinhaRotina { item = it, cb = cb, busca = Normalizar(it.id + " " + it.titulo + " " + it.descricao + " " + it.secao + " " + g.menu.titulo + " " + scripts) };
        }

        void MontarNav(Grupo g)
        {
            var grade = new Grid();
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grade.Children.Add(Selo(g.menu.id, 22, 11));
            var t = new TextBlock { Text = Frase(g.menu.titulo), Foreground = Texto, Margin = new Thickness(10, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
            Grid.SetColumn(t, 1); grade.Children.Add(t);
            g.contagemNav = new TextBlock { Foreground = Cor("#111111"), FontSize = 10.5, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
            g.pilula = new Border { CornerRadius = new CornerRadius(9), Background = Cor("#E6F4F4F5"), Padding = new Thickness(6, 1, 6, 1), MinWidth = 20, VerticalAlignment = VerticalAlignment.Center, Child = g.contagemNav, Visibility = Visibility.Collapsed };
            Grid.SetColumn(g.pilula, 2); grade.Children.Add(g.pilula);
            g.nav = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(8, 6, 8, 6), Margin = new Thickness(0, 1, 4, 1), Background = Brushes.Transparent, Cursor = Cursors.Hand, Child = grade, ToolTip = Frase(g.menu.titulo) };
            g.nav.MouseEnter += (s, e) => { if (navAtivo != g) g.nav.Background = NavHover; };
            g.nav.MouseLeave += (s, e) => { if (navAtivo != g) g.nav.Background = Brushes.Transparent; };
            g.nav.MouseLeftButtonUp += (s, e) => IrPara(g);
            painelNav.Children.Add(g.nav);
        }

        void IrPara(Grupo g)
        {
            if (g.cartao.Visibility != Visibility.Visible) return;
            try { scMenu.ScrollToVerticalOffset(g.cartao.TransformToAncestor(painelMenu).Transform(new Point(0, 0)).Y); } catch { g.cartao.BringIntoView(); }
            AtivarNav(g);
        }

        void AtivarNav(Grupo g)
        {
            if (navAtivo == g) return;
            if (navAtivo != null) navAtivo.nav.Background = Brushes.Transparent;
            navAtivo = g;
            if (g != null) g.nav.Background = NavAtivo;
        }

        /// <summary>Destaca na navegação o grupo que está no topo da lista de rotinas.</summary>
        void AtualizarNavPelaRolagem()
        {
            var visiveis = grupos.Where(x => x.cartao.Visibility == Visibility.Visible).ToList();
            if (visiveis.Count == 0) return;
            double topo = scMenu.VerticalOffset, fim = topo + scMenu.ViewportHeight;
            var pos = new Dictionary<Grupo, double>();
            foreach (var x in visiveis) { try { pos[x] = x.cartao.TransformToAncestor(painelMenu).Transform(new Point(0, 0)).Y; } catch { return; } }
            // no fim da rolagem o último cartão não chega ao topo: mantém o que foi clicado, se estiver à vista
            if (scMenu.VerticalOffset >= scMenu.ScrollableHeight - 1 && navAtivo != null && pos.TryGetValue(navAtivo, out var y) && y >= topo - 1 && y < fim) return;
            var g = visiveis.LastOrDefault(x => pos[x] <= topo + 24) ?? visiveis[0];
            AtivarNav(g);
        }

        void MarcarGrupo(Grupo g)
        {
            var alvo = g.linhas.Where(l => l.cb.IsEnabled && l.cb.Visibility == Visibility.Visible).ToList();
            bool marcar = !alvo.All(l => l.cb.IsChecked == true);
            sincronizando = true;
            foreach (var l in alvo) l.cb.IsChecked = marcar;
            sincronizando = false;
            Sincronizar(g); Atualizar();
        }

        void MarcarTodos(bool marcar)
        {
            sincronizando = true;
            foreach (var g in grupos) foreach (var l in g.linhas) if (l.cb.IsEnabled) l.cb.IsChecked = marcar;
            sincronizando = false;
            foreach (var g in grupos) Sincronizar(g);
            Atualizar();
        }

        /// <summary>Caixa "Todas" (marcada, parcial ou vazia), contagem do cartão e pílula da navegação.</summary>
        void Sincronizar(Grupo g)
        {
            var habil = g.linhas.Where(l => l.cb.IsEnabled).ToList();
            int n = habil.Count(l => l.cb.IsChecked == true);
            sincronizando = true;
            g.todas.IsChecked = n == 0 ? false : n == habil.Count ? true : (bool?)null;
            sincronizando = false;
            g.contagem.Text = n + " de " + habil.Count;
            g.contagem.Foreground = n > 0 ? Texto : Texto2;
            g.contagemNav.Text = n.ToString();
            g.pilula.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        void Filtrar()
        {
            var termos = Normalizar(busca.Text).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int total = 0;
            foreach (var g in grupos)
            {
                int vis = 0;
                foreach (var l in g.linhas)
                {
                    bool ok = termos.All(t => l.busca.Contains(t));
                    l.cb.Visibility = ok ? Visibility.Visible : Visibility.Collapsed;
                    if (ok) vis++;
                }
                foreach (var (cab, linhas) in g.secoes) cab.Visibility = linhas.Any(l => l.cb.Visibility == Visibility.Visible) ? Visibility.Visible : Visibility.Collapsed;
                g.cartao.Visibility = vis > 0 ? Visibility.Visible : Visibility.Collapsed;
                g.nav.Opacity = vis > 0 ? 1 : 0.35;
                total += vis;
            }
            semResultado.Visibility = total == 0 ? Visibility.Visible : Visibility.Collapsed;
            scMenu.ScrollToTop();
        }

        // ---------- dados do projeto ----------

        void PreencherCampos()
        {
            var valores = Dados.Ler(uidoc.Document, cat);
            painelCampos.Children.Clear(); caixasCampos.Clear(); rotulosCampos.Clear(); blocosCampos.Clear(); secoesCampos.Clear();
            // seções na ordem em que aparecem no menu.json; sem "grupo", o campo vai para "Outros"
            bool comGrupos = cat.campos.Any(c => !string.IsNullOrWhiteSpace(c.grupo));
            var secoes = cat.campos.Select((c, i) => (c, i))
                .GroupBy(x => comGrupos ? (string.IsNullOrWhiteSpace(x.c.grupo) ? "Outros" : x.c.grupo.Trim()) : "")
                .OrderBy(s => s.Key == "Outros" ? int.MaxValue : s.Min(x => x.i));
            foreach (var sec in secoes)
            {
                TextBlock cab = null;
                if (sec.Key.Length > 0)
                {
                    cab = new TextBlock { Text = sec.Key.ToUpper(Br), FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = Texto3, Margin = new Thickness(2, painelCampos.Children.Count == 0 ? 2 : 18, 0, 0) };
                    painelCampos.Children.Add(cab);
                }
                var chaves = new List<string>();
                foreach (var (c, _) in sec)
                {
                    var bloco = new StackPanel();
                    var r = new TextBlock { Text = c.rotulo, Margin = new Thickness(2, 10, 0, 4), Foreground = Texto2, TextWrapping = TextWrapping.Wrap };
                    var tb = new TextBox { Text = valores.TryGetValue(c.chave, out var v) ? v : "", ToolTip = "Exemplo: " + c.exemplo, BorderBrush = Linha };
                    tb.TextChanged += (s, e) => { tb.BorderBrush = Linha; Atualizar(); };
                    bloco.Children.Add(r); bloco.Children.Add(tb);
                    caixasCampos[c.chave] = tb; rotulosCampos[c.chave] = r; blocosCampos[c.chave] = bloco;
                    chaves.Add(c.chave);
                    painelCampos.Children.Add(bloco);
                }
                if (cab != null) secoesCampos.Add((cab, chaves));
            }
        }

        List<Item> Escolhidos() => cat.Todos().Where(i => caixasItens.TryGetValue(i.id, out var cb) && cb.IsChecked == true).ToList();
        Dictionary<string, string> Valores() => caixasCampos.ToDictionary(k => k.Key, k => k.Value.Text ?? "");

        void Atualizar()
        {
            if (contador == null || soNecessarios == null) return;
            var esc = Escolhidos();
            var obrig = new HashSet<string>(esc.SelectMany(i => i.campos ?? new List<string>()));
            bool filtrar = soNecessarios.IsChecked == true;
            int faltam = 0;
            foreach (var kv in rotulosCampos)
            {
                var c = cat.CampoPorChave(kv.Key);
                bool o = obrig.Contains(kv.Key);
                bool vazio = !caixasCampos.TryGetValue(kv.Key, out var tb) || string.IsNullOrWhiteSpace(tb.Text);
                if (o && vazio) faltam++;
                kv.Value.Text = (o ? "●  " : "") + c.rotulo;
                kv.Value.FontWeight = o ? FontWeights.SemiBold : FontWeights.Normal;
                kv.Value.Foreground = o ? Texto : Texto2;
                blocosCampos[kv.Key].Visibility = !filtrar || o ? Visibility.Visible : Visibility.Collapsed;
            }
            foreach (var (cab, chaves) in secoesCampos) cab.Visibility = chaves.Any(k => blocosCampos[k].Visibility == Visibility.Visible) ? Visibility.Visible : Visibility.Collapsed;
            avisoCampos.Visibility = filtrar && obrig.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            if (esc.Count == 0) contador.Text = "Nenhuma rotina marcada";
            else contador.Text = (esc.Count == 1 ? "1 rotina marcada" : esc.Count + " rotinas marcadas")
                + (obrig.Count == 0 ? "" : faltam == 0 ? "  ·  dados completos" : faltam == 1 ? "  ·  falta 1 dado" : "  ·  faltam " + faltam + " dados")
                + "  ·  roda na ordem do menu  ·  um Ctrl+Z desfaz tudo";
            contador.Foreground = faltam > 0 ? Texto : Texto2;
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
