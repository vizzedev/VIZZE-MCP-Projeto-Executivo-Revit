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
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Shell;
using System.Windows.Threading;

namespace VZExecutivo
{
    /// <summary>Janela "Rotinas do executivo" (07/12/2026): fundo cinza-claro com painéis brancos bem arredondados.
    /// Esquerda: etapas com ícones de traço fino, a ativa em pílula preta e as seções dela em árvore com linha-guia.
    /// Centro: rotinas da etapa (título + subtítulo cinza), busca e relatório recolhível. Direita: dados do projeto em seções
    /// com contadores. No Windows 11 o fundo é o acrílico claro do sistema; no Windows 10, um degradê cinza sólido.</summary>
    public partial class Janela : Window
    {
        readonly Autodesk.Revit.UI.UIDocument uidoc;
        readonly Autodesk.Revit.UI.ExternalEvent evento;
        readonly Pedido pedido;
        readonly IntPtr donoRevit;
        Bolha bolha;
        bool rodando;
        /// <summary>A janela aberta (é não-modal: o botão da faixa traz de volta a mesma em vez de abrir outra).</summary>
        public static Janela Aberta { get; private set; }
        Catalogo cat;
        string origemMenu;
        readonly Dictionary<string, CheckBox> caixasItens = new Dictionary<string, CheckBox>();
        readonly Dictionary<string, TextBox> caixasCampos = new Dictionary<string, TextBox>();
        readonly Dictionary<string, TextBlock> rotulosCampos = new Dictionary<string, TextBlock>();
        readonly Dictionary<string, FrameworkElement> blocosCampos = new Dictionary<string, FrameworkElement>();
        readonly List<SecaoCampos> secoesCampos = new List<SecaoCampos>();
        readonly List<Grupo> grupos = new List<Grupo>();
        StackPanel painelMenu, painelCampos, painelNav;
        ScrollViewer scMenu;
        TextBox log, busca;
        Border caixaLog;
        Path setaLog;
        TextBlock contador, versoes, avisoCampos, semResultado;
        CheckBox soNecessarios;
        Grupo ativo;
        bool sincronizando;
        // menu lateral retrátil (só ícones) e gaveta "Dados do projeto"
        static bool mini;   // lembra enquanto o Revit estiver aberto
        ColumnDefinition colNav, colEsp2, colDados;
        Border cartaoDados, navDados, badgeDados;
        TextBlock navDadosTexto, badgeDadosTexto;
        Path iconeDados, iconeRetrair;
        bool dadosAbertos;
        readonly List<FrameworkElement> soComMenuAberto = new List<FrameworkElement>();
        Button bRecolherJanela;
        Border navCartao;
        // personagem do ícone flutuante
        string resumoExecucao;
        int faltamDados, marcadas;
        EsquadroVivo esquadro;
        TextBlock fala;
        DispatcherTimer falaTempo;
        string falaRodando;

        /// <summary>Uma etapa (menu do menu.json): item da navegação, bloco de rotinas no centro, caixa "Todas" e contagens.</summary>
        class Grupo
        {
            public Menu menu;
            public Border nav, badge;
            public Path icone;
            public TextBlock navTexto, badgeTexto, contagem;
            public StackPanel arvore, bloco;
            public CheckBox todas;
            public readonly List<LinhaRotina> linhas = new List<LinhaRotina>();
            public readonly List<SecaoRotinas> secoes = new List<SecaoRotinas>();
        }
        class LinhaRotina { public Item item; public CheckBox cb; public string busca; }
        class SecaoRotinas { public string nome; public TextBlock cab; public readonly List<LinhaRotina> linhas = new List<LinhaRotina>(); }
        class SecaoCampos { public TextBlock contagem; public Border pendentes; public TextBlock pendentesTexto; public FrameworkElement cab; public readonly List<string> chaves = new List<string>(); }

        static Brush Cor(string h) { var b = (Brush)new BrushConverter().ConvertFromString(h); b.Freeze(); return b; }
        static readonly Brush Texto = Cor("#16171A");     // tinta
        static readonly Brush Texto2 = Cor("#6B6F78");    // subtítulos
        static readonly Brush Texto3 = Cor("#9A9EA6");    // rótulos de seção, números
        static readonly Brush Linha = Cor("#E3E4E8");
        static readonly Brush Branco = Cor("#FFFFFF");
        static readonly Brush Alerta = Cor("#E5484D");
        static readonly Brush NavHover = Cor("#E9EAED");
        static readonly bool Vidro = Environment.OSVersion.Version.Build >= 22621;   // Windows 11 22H2+: fundo acrílico do sistema
        static readonly CultureInfo Br = new CultureInfo("pt-BR");

        // ---------- ícones de traço fino (caixa de 24 × 24) ----------
        static readonly Dictionary<string, string> Icones = new Dictionary<string, string>
        {
            ["planta"] = "M3.5 3.5h17v17h-17z M3.5 12h7 M10.5 3.5v5 M14.5 12v8.5 M14.5 16h6",
            ["implantacao"] = "M12 3l8.5 4.5v9L12 21l-8.5-4.5v-9z M3.5 7.5L12 12l8.5-4.5 M12 12v9",
            ["executivo"] = "M6 3.5h8.5l4 4v13H6z M14.5 3.5v4h4 M9 12h6.5 M9 15.5h4.5",
            ["cobertura"] = "M2.5 12L12 5l9.5 7 M5.5 10v9.5h13V10 M10 19.5v-5h4v5",
            ["corte"] = "M4 20.5h16 M6 20.5V9l6-4.5L18 9v11.5 M3 13.5h18",
            ["eletrica"] = "M13 2.5L5 13.5h6l-1 8 8-11h-6z",
            ["folhas"] = "M8 3.5h11.5v14H8z M5 6.5v14h11.5 M11 8h5.5 M11 11h5.5 M11 14h3",
            ["conferencia"] = "M3 12a9 9 0 1 0 18 0a9 9 0 1 0 -18 0z M8 12.2l2.8 2.8 5.2-6",
            ["busca"] = "M4 10.5a6.5 6.5 0 1 0 13 0a6.5 6.5 0 1 0 -13 0z M15.5 15.5L20 20",
            ["recarregar"] = "M19.5 12a7.5 7.5 0 1 1 -2.2 -5.3 M19.5 4.5v4h-4",
            ["seta"] = "M6 9l6 6 6-6",
            ["recolher"] = "M4 14h6v6 M10 14l-6.5 6.5 M20 10h-6V4 M14 10l6.5-6.5",
            ["fachada"] = "M3 20.5h18 M5 20.5V8h14v12.5 M8 11h3v3H8z M13 11h3v3h-3z M10 20.5v-4h4v4",
            ["forro"] = "M3 5.5h18 M6 5.5v13 M18 5.5v13 M6 10h12 M6 14.5h12 M12 5.5v13",
            ["bancada"] = "M3 10h18v3H3z M5 13v7.5 M19 13v7.5 M8 6.5h3",
            ["esquadria"] = "M5 3.5h14v17H5z M12 3.5v17 M5 12h14",
            ["paginacao"] = "M3.5 3.5h17v17h-17z M3.5 9.5h17 M3.5 15h17 M9.5 3.5v6 M14.5 9.5v5.5 M9.5 15v5.5",
            ["dados"] = "M8 3.5h8v3H8z M8 5H5.5v15.5h13V5H16 M8.5 11h7 M8.5 14.5h7 M8.5 18h4",
            ["retrair"] = "M3.5 4.5h17v15h-17z M9 4.5v15 M15.5 9.5L13 12l2.5 2.5",
            ["expandir"] = "M3.5 4.5h17v15h-17z M9 4.5v15 M13 9.5l2.5 2.5L13 14.5",
            ["fechar"] = "M6 6l12 12 M18 6L6 18",
            ["padrao"] = "M4.5 4.5h15v15h-15z",
        };
        static readonly string[] IconesPorOrdem = { "planta", "implantacao", "executivo", "cobertura", "corte", "eletrica", "folhas", "conferencia" };
        const string Estrela = "M12 2C12.8 8 16 11.2 22 12C16 12.8 12.8 16 12 22C11.2 16 8 12.8 2 12C8 11.2 11.2 8 12 2z";

        /// <summary>Ícone de traço: px = lado na tela, traco = espessura do traço na tela.</summary>
        static FrameworkElement Icone(string nome, double px, Brush cor, double traco, out Path p)
        {
            p = new Path { Data = Geometry.Parse(Icones.TryGetValue(nome ?? "", out var d) ? d : Icones["padrao"]), Stroke = cor, StrokeThickness = traco * 24 / px, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
            var c = new Canvas { Width = 24, Height = 24 }; c.Children.Add(p);
            return new Viewbox { Width = px, Height = px, Child = c, VerticalAlignment = VerticalAlignment.Center };
        }
        static FrameworkElement Icone(string nome, double px, Brush cor, double traco = 1.5) => Icone(nome, px, cor, traco, out _);

        static FrameworkElement Marca(double px)
        {
            var c = new Canvas { Width = 24, Height = 24 };
            c.Children.Add(new Path { Data = Geometry.Parse(Estrela), Fill = Texto });
            return new Viewbox { Width = px, Height = px, Child = c, VerticalAlignment = VerticalAlignment.Center };
        }

        // ---------- estilos (claro, cantos bem arredondados) ----------
        const string Estilos = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <SolidColorBrush x:Key='Txt' Color='#16171A'/>
  <SolidColorBrush x:Key='Txt2' Color='#6B6F78'/>
  <Style TargetType='ScrollBar'>
    <Setter Property='Width' Value='6'/><Setter Property='MinWidth' Value='6'/><Setter Property='Height' Value='6'/><Setter Property='MinHeight' Value='6'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
      <Track x:Name='PART_Track' IsDirectionReversed='True'>
        <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border CornerRadius='3' Background='#2E000000'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
      </Track></ControlTemplate></Setter.Value></Setter>
    <Style.Triggers>
      <Trigger Property='Orientation' Value='Horizontal'>
        <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
          <Track x:Name='PART_Track'>
            <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border CornerRadius='3' Background='#2E000000'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
          </Track></ControlTemplate></Setter.Value></Setter>
      </Trigger>
    </Style.Triggers>
  </Style>
  <Style TargetType='CheckBox'>
    <Setter Property='Foreground' Value='{StaticResource Txt}'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Padding' Value='6,4'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'>
      <Border x:Name='fundo' Background='Transparent' CornerRadius='16' Padding='{TemplateBinding Padding}'>
      <Grid><Grid.ColumnDefinitions><ColumnDefinition Width='Auto'/><ColumnDefinition Width='*'/></Grid.ColumnDefinitions>
        <Border x:Name='caixa' Width='18' Height='18' CornerRadius='6' BorderThickness='1.5' BorderBrush='#C4C7CE' Background='#FFFFFF' VerticalAlignment='Top' Margin='0,1,0,0'>
          <Grid>
            <Path x:Name='marca' Data='M 4 9 L 7.5 12.5 L 14 5.5' Stroke='#FFFFFF' StrokeThickness='1.8' StrokeStartLineCap='Round' StrokeEndLineCap='Round' StrokeLineJoin='Round' Visibility='Collapsed'/>
            <Path x:Name='traco' Data='M 4.5 9 L 13.5 9' Stroke='#FFFFFF' StrokeThickness='1.8' StrokeStartLineCap='Round' StrokeEndLineCap='Round' Visibility='Collapsed'/>
          </Grid>
        </Border>
        <ContentPresenter Grid.Column='1' Margin='12,0,0,0' VerticalAlignment='Center'/>
      </Grid></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='fundo' Property='Background' Value='#EBECEF'/><Setter TargetName='caixa' Property='BorderBrush' Value='#16171A'/></Trigger>
        <Trigger Property='IsChecked' Value='True'>
          <Setter TargetName='marca' Property='Visibility' Value='Visible'/>
          <Setter TargetName='caixa' Property='BorderBrush' Value='#16171A'/>
          <Setter TargetName='caixa' Property='Background' Value='#16171A'/>
          <Setter TargetName='fundo' Property='Background' Value='#FFFFFF'/>
        </Trigger>
        <Trigger Property='IsChecked' Value='{x:Null}'>
          <Setter TargetName='traco' Property='Visibility' Value='Visible'/>
          <Setter TargetName='caixa' Property='BorderBrush' Value='#16171A'/>
          <Setter TargetName='caixa' Property='Background' Value='#16171A'/>
        </Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.45'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='TextBox'>
    <Setter Property='Foreground' Value='{StaticResource Txt}'/><Setter Property='CaretBrush' Value='#16171A'/><Setter Property='SelectionBrush' Value='#5A16171A'/>
    <Setter Property='BorderBrush' Value='#E3E4E8'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'>
      <Border x:Name='b' CornerRadius='12' Background='#FFFFFF' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' Padding='10,7'>
        <ScrollViewer x:Name='PART_ContentHost'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#C4C7CE'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#16171A'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='TxBusca' TargetType='TextBox'>
    <Setter Property='Foreground' Value='{StaticResource Txt}'/><Setter Property='CaretBrush' Value='#16171A'/><Setter Property='SelectionBrush' Value='#5A16171A'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'>
      <Border x:Name='b' CornerRadius='18' Background='#E9EAED' BorderBrush='Transparent' BorderThickness='1' Padding='38,9,12,9'>
        <ScrollViewer x:Name='PART_ContentHost'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='Background' Value='#FFFFFF'/><Setter TargetName='b' Property='BorderBrush' Value='#16171A'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='TxLog' TargetType='TextBox'>
    <Setter Property='Foreground' Value='#3A3D44'/><Setter Property='CaretBrush' Value='#16171A'/><Setter Property='SelectionBrush' Value='#5A16171A'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'>
      <ScrollViewer x:Name='PART_ContentHost'/></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Bt' TargetType='Button'>
    <Setter Property='Foreground' Value='{StaticResource Txt}'/><Setter Property='Cursor' Value='Hand'/><Setter Property='FontWeight' Value='SemiBold'/><Setter Property='MinWidth' Value='96'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Border x:Name='b' CornerRadius='20' Background='#FFFFFF' BorderBrush='#D9DBE0' BorderThickness='1' Padding='22,9'>
        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#16171A'/></Trigger>
        <Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Background' Value='#F1F2F4'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#16171A'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='BtFant' TargetType='Button' BasedOn='{StaticResource Bt}'>
    <Setter Property='Foreground' Value='#6B6F78'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Border x:Name='b' CornerRadius='20' Background='Transparent' BorderBrush='Transparent' BorderThickness='1' Padding='18,9'>
        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#E4E5E9'/><Setter Property='Foreground' Value='#16171A'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#16171A'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='BtP' TargetType='Button' BasedOn='{StaticResource Bt}'>
    <Setter Property='Foreground' Value='#FFFFFF'/><Setter Property='MinWidth' Value='128'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Border x:Name='b' CornerRadius='20' Background='#16171A' BorderBrush='#16171A' BorderThickness='1' Padding='24,9'>
        <Border.Effect><DropShadowEffect Color='#000000' BlurRadius='14' ShadowDepth='3' Opacity='0.18'/></Border.Effect>
        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#2C2E33'/></Trigger>
        <Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Background' Value='#000000'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Lk' TargetType='Button'>
    <Setter Property='Foreground' Value='#6B6F78'/><Setter Property='Cursor' Value='Hand'/><Setter Property='FontSize' Value='12'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Border x:Name='b' CornerRadius='12' Background='Transparent' Padding='10,5'><ContentPresenter VerticalAlignment='Center'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#E4E5E9'/><Setter Property='Foreground' Value='#16171A'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
</ResourceDictionary>";
        static ResourceDictionary estilos;
        static ResourceDictionary Recursos() => estilos ?? (estilos = (ResourceDictionary)XamlReader.Parse(Estilos));

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        /// <summary>Fundo claro: acrílico do sistema (Windows 11) ou degradê cinza sólido (Windows 10).</summary>
        static void AplicarVidro(Window w, double alturaTitulo)
        {
            w.Resources.MergedDictionaries.Add(Recursos());
            w.Foreground = Texto;
            w.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
            if (!Vidro) { w.Background = new LinearGradientBrush(Color.FromRgb(0xE6, 0xE7, 0xEB), Color.FromRgb(0xD5, 0xD7, 0xDC), 60); w.SourceInitialized += (s, e) => Dwm(w, 20, 0); return; }
            w.Background = Brushes.Transparent;
            WindowChrome.SetWindowChrome(w, new WindowChrome { GlassFrameThickness = new Thickness(-1), CaptionHeight = alturaTitulo, ResizeBorderThickness = new Thickness(6), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = true });
            w.SourceInitialized += (s, e) =>
            {
                var h = new WindowInteropHelper(w).Handle;
                HwndSource.FromHwnd(h).CompositionTarget.BackgroundColor = Colors.Transparent;
                Dwm(w, 20, 0);   // modo claro
                Dwm(w, 33, 2);   // cantos arredondados
                Dwm(w, 38, 3);   // fundo acrílico
            };
        }
        static void Dwm(Window w, int attr, int v) { try { DwmSetWindowAttribute(new WindowInteropHelper(w).Handle, attr, ref v, 4); } catch { } }

        /// <summary>Tinta cinza-clara sobre o acrílico.</summary>
        static Brush Tinta() => Vidro
            ? new LinearGradientBrush(new GradientStopCollection { new GradientStop(Color.FromArgb(0xD9, 0xEC, 0xED, 0xF0), 0), new GradientStop(Color.FromArgb(0xE0, 0xDA, 0xDC, 0xE1), 1) }, 60)
            : (Brush)Brushes.Transparent;

        /// <summary>Painel branco-gelo com borda branca, cantos de 28 px e sombra suave.</summary>
        static Border Cartao(UIElement filho, Thickness padding) => new Border
        {
            Background = Cor(Vidro ? "#F2F6F7F9" : "#F6F7F9"), BorderBrush = Branco, BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(28), Padding = padding,
            Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 30, ShadowDepth = 6, Opacity = 0.08 }, Child = filho
        };

        /// <summary>Janela não-modal: o Revit continua livre com ela aberta ou recolhida. As rotinas rodam por um ExternalEvent
        /// (o único jeito de alterar o modelo fora de um comando); a janela só monta o pedido e mostra o relatório.</summary>
        public Janela(Autodesk.Revit.UI.UIDocument uidoc, Catalogo cat, string origemMenu, Autodesk.Revit.UI.ExternalEvent evento, Pedido pedido, IntPtr donoRevit)
        {
            this.uidoc = uidoc; this.cat = cat; this.origemMenu = origemMenu;
            this.evento = evento; this.pedido = pedido; this.donoRevit = donoRevit;
            Aberta = this;
            ShowInTaskbar = false;
            Title = "VZ Executivo · Rotinas do executivo";
            // cabe sempre na área útil da tela (telas de 768 px de altura, barra de tarefas)
            var area = SystemParameters.WorkArea;
            Width = Math.Min(1260, area.Width - 20); Height = Math.Min(820, area.Height - 10);
            MinWidth = Math.Min(1000, area.Width - 20); MinHeight = Math.Min(540, area.Height - 10);
            MaxHeight = area.Height;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontSize = 13;
            AplicarVidro(this, 40);
            // o botão minimizar do Windows também recolhe para o ícone flutuante
            StateChanged += (s, e) => { if (WindowState == WindowState.Minimized) Dispatcher.BeginInvoke(new Action(() => { WindowState = WindowState.Normal; Recolher(); })); };
            Closed += (s, e) => { if (Aberta == this) Aberta = null; bolha?.Close(); try { evento?.Dispose(); } catch { } };
            Montar();
            PreviewKeyDown += (s, e) => { if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) { busca.Focus(); busca.SelectAll(); e.Handled = true; } };
        }

        void Montar()
        {
            var raiz = new Grid { Margin = new Thickness(18, 0, 18, 18) };
            raiz.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Vidro ? 40 : 14) });   // faixa dos botões do Windows
            raiz.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            raiz.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var corpo = new Grid();
            colNav = new ColumnDefinition { Width = new GridLength(262) };
            colEsp2 = new ColumnDefinition { Width = new GridLength(0) };
            colDados = new ColumnDefinition { Width = new GridLength(0) };
            corpo.ColumnDefinitions.Add(colNav);
            corpo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            corpo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 400 });
            corpo.ColumnDefinitions.Add(colEsp2);
            corpo.ColumnDefinitions.Add(colDados);
            var pNav = MontarNavegacao(); Grid.SetColumn(pNav, 0); corpo.Children.Add(pNav);
            var pRot = MontarRotinas(); Grid.SetColumn(pRot, 2); corpo.Children.Add(pRot);
            cartaoDados = MontarDados(); cartaoDados.Visibility = Visibility.Collapsed; Grid.SetColumn(cartaoDados, 4); corpo.Children.Add(cartaoDados);
            Grid.SetRow(corpo, 1); raiz.Children.Add(corpo);

            // rodapé: resumo | Fechar  Simular  [Aplicar]
            var rod = new DockPanel { Margin = new Thickness(6, 16, 0, 0) };
            var bAplicar = Botao("Aplicar", "BtP"); bAplicar.Click += (s, e) => Rodar(false);
            bAplicar.ToolTip = "Roda as rotinas marcadas no modelo (um Ctrl+Z desfaz tudo)";
            var bSimular = Botao("Simular", "Bt"); bSimular.Click += (s, e) => Rodar(true);
            bSimular.ToolTip = "Mostra no relatório o que seria feito, sem alterar o modelo";
            var bFechar = Botao("Fechar", "BtFant"); bFechar.Click += (s, e) => Close();
            foreach (var b in new[] { bAplicar, bSimular, bFechar }) { DockPanel.SetDock(b, Dock.Right); rod.Children.Add(b); }
            rod.Children.Add(MontarEsquadro());
            Grid.SetRow(rod, 2); raiz.Children.Add(rod);

            Content = new Border { Background = Tinta(), Child = raiz };
            PreencherMenu();
            PreencherCampos();
            Atualizar();
            AplicarMini();
        }

        // ---------- painéis ----------

        Border MontarNavegacao()
        {
            var dp = new DockPanel();
            // marca
            var marca = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 4, 0, 0) };
            marca.Children.Add(Marca(22));
            var nomeMarca = new TextBlock { Text = "VZ Executivo", FontSize = 18, FontWeight = FontWeights.Bold, Foreground = Texto, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            marca.Children.Add(nomeMarca); soComMenuAberto.Add(nomeMarca);
            var bRecolher = new Button { Style = (Style)Recursos()["Lk"], Content = Icone("recolher", 16, Texto2), Padding = new Thickness(0), ToolTip = "Recolher para um ícone flutuante (clique no ícone para abrir de novo)", HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            bRecolher.Click += (s, e) => Recolher();
            bRecolherJanela = bRecolher; soComMenuAberto.Add(bRecolher);
            var linhaMarca = new DockPanel();
            DockPanel.SetDock(bRecolher, Dock.Right); linhaMarca.Children.Add(bRecolher); linhaMarca.Children.Add(marca);
            // clicar na estrela ou em "VZ Executivo" retrai/expande o menu lateral
            marca.Background = Brushes.Transparent; marca.Cursor = Cursors.Hand;
            marca.ToolTip = "Retrair ou expandir o menu lateral";
            marca.MouseLeftButtonUp += (s, e) => { mini = !mini; AplicarMini(); Comentar(mini ? "Menu retraído. Passe o mouse nos ícones para ver os nomes." : "Menu aberto de novo.", 6, 1); };
            var topo = new StackPanel();
            topo.Children.Add(linhaMarca);
            var nomeDoc = new TextBlock { Text = uidoc.Document.Title, Foreground = Texto2, FontSize = 12, Margin = new Thickness(8, 6, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = uidoc.Document.PathName };
            topo.Children.Add(nomeDoc); soComMenuAberto.Add(nomeDoc);
            topo.Children.Add(Divisoria(new Thickness(0, 18, 0, 8)));
            DockPanel.SetDock(topo, Dock.Top); dp.Children.Add(topo);
            // versões + recarregar
            var base_ = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
            base_.Children.Add(Divisoria(new Thickness(0, 0, 0, 8)));
            var bRec = new Button { Style = (Style)Recursos()["Lk"], HorizontalAlignment = HorizontalAlignment.Left, ToolTip = "Procura no GitHub a versão mais nova do suplemento, das rotinas e do menu. Rotinas e menu valem na hora; o suplemento novo, quando o Revit for reaberto." };
            var conteudoRec = new StackPanel { Orientation = Orientation.Horizontal };
            conteudoRec.Children.Add(Icone("recarregar", 16, Texto2));
            var tRec = new TextBlock { Text = "Atualizar", Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            conteudoRec.Children.Add(tRec); soComMenuAberto.Add(tRec);
            bRec.Content = conteudoRec; bRec.Click += (s, e) => Recarregar();
            // retrair o menu lateral: fica só a coluna de ícones
            var bRetrair = new Button { Style = (Style)Recursos()["Lk"], HorizontalAlignment = HorizontalAlignment.Left };
            var conteudoRet = new StackPanel { Orientation = Orientation.Horizontal };
            conteudoRet.Children.Add(Icone("retrair", 16, Texto2, 1.5, out iconeRetrair));
            var tRet = new TextBlock { Text = "Retrair menu", Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            conteudoRet.Children.Add(tRet); soComMenuAberto.Add(tRet);
            bRetrair.Content = conteudoRet; bRetrair.Click += (s, e) => { mini = !mini; AplicarMini(); Comentar(mini ? "Menu retraído. Passe o mouse nos ícones para ver os nomes." : "Menu aberto de novo.", 6, 1); };
            base_.Children.Add(bRetrair);
            base_.Children.Add(bRec);
            versoes = new TextBlock { Foreground = Texto3, FontSize = 11, Margin = new Thickness(10, 4, 0, 2) };
            base_.Children.Add(versoes); soComMenuAberto.Add(versoes);
            DockPanel.SetDock(base_, Dock.Bottom); dp.Children.Add(base_);
            painelNav = new StackPanel { Margin = new Thickness(0, 0, 6, 0) };
            dp.Children.Add(new ScrollViewer { Content = painelNav, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            navCartao = Cartao(dp, new Thickness(14, 22, 10, 16));
            return navCartao;
        }

        Border MontarRotinas()
        {
            var dp = new DockPanel();
            // busca + limpar
            var barra = new DockPanel { Margin = new Thickness(0, 0, 0, 18) };
            var bLimpar = Link("Limpar seleção"); bLimpar.Margin = new Thickness(10, 0, 0, 0); bLimpar.Click += (s, e) => MarcarTodos(false);
            DockPanel.SetDock(bLimpar, Dock.Right); barra.Children.Add(bLimpar);
            busca = new TextBox { Style = (Style)Recursos()["TxBusca"], ToolTip = "Procura em todas as etapas pelo nome, número ou script da rotina (Ctrl+F)" };
            var dica = new TextBlock { Text = "Buscar rotina em todas as etapas…", Foreground = Texto3, IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(40, 0, 0, 0) };
            var lupa = Icone("busca", 16, Texto2); lupa.HorizontalAlignment = HorizontalAlignment.Left; lupa.Margin = new Thickness(14, 0, 0, 0); lupa.IsHitTestVisible = false;
            busca.TextChanged += (s, e) => { dica.Visibility = busca.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; Filtrar(); ComentarBusca(); };
            var caixaBusca = new Grid(); caixaBusca.Children.Add(busca); caixaBusca.Children.Add(lupa); caixaBusca.Children.Add(dica);
            barra.Children.Add(caixaBusca);
            DockPanel.SetDock(barra, Dock.Top); dp.Children.Add(barra); barraBusca = barra;

            // relatório recolhível
            var rel = new StackPanel();
            rel.Children.Add(Divisoria(new Thickness(0, 6, 0, 6)));
            var cabRel = new DockPanel();
            var bLimparLog = Link("Limpar"); bLimparLog.Click += (s, e) => log.Clear();
            DockPanel.SetDock(bLimparLog, Dock.Right); cabRel.Children.Add(bLimparLog);
            var bAbrir = new Button { Style = (Style)Recursos()["Lk"], HorizontalAlignment = HorizontalAlignment.Left };
            var abrir = new StackPanel { Orientation = Orientation.Horizontal };
            var seta = Icone("seta", 14, Texto2, 1.6, out setaLog);
            seta.RenderTransformOrigin = new Point(0.5, 0.5); seta.RenderTransform = new RotateTransform(-90);
            abrir.Children.Add(seta);
            abrir.Children.Add(new TextBlock { Text = "Relatório", FontWeight = FontWeights.SemiBold, Margin = new Thickness(8, 0, 0, 0) });
            bAbrir.Content = abrir; bAbrir.Click += (s, e) => { if (resultado != null && !ResultadoVisivel) MostrarResultado(true); else MostrarLog(caixaLog.Visibility != Visibility.Visible); };
            cabRel.Children.Add(bAbrir);
            rel.Children.Add(cabRel);
            log = new TextBox { IsReadOnly = true, Style = (Style)Recursos()["TxLog"], FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 11.5, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, TextWrapping = TextWrapping.NoWrap };
            caixaLog = new Border { Height = 140, CornerRadius = new CornerRadius(16), Background = Branco, BorderBrush = Linha, BorderThickness = new Thickness(1), Padding = new Thickness(12, 8, 8, 8), Margin = new Thickness(0, 6, 0, 0), Child = log, Visibility = Visibility.Collapsed };
            rel.Children.Add(caixaLog);
            DockPanel.SetDock(rel, Dock.Bottom); dp.Children.Add(rel);

            painelMenu = new StackPanel { Margin = new Thickness(0, 0, 10, 0) };
            semResultado = new TextBlock { Text = "Nenhuma rotina encontrada.", Foreground = Texto2, Margin = new Thickness(6, 12, 0, 0), Visibility = Visibility.Collapsed };
            var lista = new StackPanel(); lista.Children.Add(painelMenu); lista.Children.Add(semResultado);
            scMenu = new ScrollViewer { Content = lista, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            dp.Children.Add(MontarCentro(scMenu));
            return Cartao(dp, new Thickness(24, 22, 14, 14));
        }

        Border MontarDados()
        {
            var dp = new DockPanel();
            var cab = new DockPanel { Margin = new Thickness(6, 4, 0, 4) };
            soNecessarios = new CheckBox { Content = new TextBlock { Text = "Só os necessários", FontSize = 12, Foreground = Texto2 }, Padding = new Thickness(6, 4, 8, 4), ToolTip = "Mostra só os dados pedidos pelas rotinas marcadas", VerticalAlignment = VerticalAlignment.Center };
            soNecessarios.Checked += (s, e) => Atualizar(); soNecessarios.Unchecked += (s, e) => Atualizar();
            var bFecharDados = new Button { Style = (Style)Recursos()["Lk"], Content = Icone("fechar", 14, Texto2), Padding = new Thickness(0), ToolTip = "Recolher os dados do projeto", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) };
            bFecharDados.Click += (s, e) => MostrarDados(false);
            DockPanel.SetDock(bFecharDados, Dock.Right); cab.Children.Add(bFecharDados);
            DockPanel.SetDock(soNecessarios, Dock.Right); cab.Children.Add(soNecessarios);
            cab.Children.Add(new TextBlock { Text = "Dados do projeto", FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Texto, VerticalAlignment = VerticalAlignment.Center });
            DockPanel.SetDock(cab, Dock.Top); dp.Children.Add(cab);
            painelCampos = new StackPanel { Margin = new Thickness(0, 0, 10, 0) };
            avisoCampos = new TextBlock { Text = "Marque rotinas para ver aqui só os dados que elas pedem.", Foreground = Texto2, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(6, 14, 0, 0), Visibility = Visibility.Collapsed };
            var lista = new StackPanel(); lista.Children.Add(avisoCampos); lista.Children.Add(painelCampos);
            dp.Children.Add(new ScrollViewer { Content = lista, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            return Cartao(dp, new Thickness(18, 22, 8, 14));
        }

        /// <summary>Rodapé: o Esquadro com o balão de comentários (a fala em cima, o resumo da seleção embaixo).</summary>
        FrameworkElement MontarEsquadro()
        {
            esquadro = new EsquadroVivo(44) { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(20, 0, 0, 2), Cursor = Cursors.Hand, ToolTip = "Esquadro, seu ajudante nas rotinas" };
            esquadro.MouseLeftButtonUp += (s, e) => { esquadro.Pular(); Comentar(Dica(), 7, -1); };
            fala = new TextBlock { Foreground = Texto, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, MaxHeight = 58 };
            contador = new TextBlock { Foreground = Texto2, FontSize = 12, Margin = new Thickness(0, 2, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            var textos = new StackPanel(); textos.Children.Add(fala); textos.Children.Add(contador); textos.Children.Add(MontarChat());
            var balao = new Border { Background = Branco, BorderBrush = Texto, BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(14), Padding = new Thickness(14, 7, 14, 8), Child = textos, VerticalAlignment = VerticalAlignment.Center };
            // biquinho do balão apontando para o Esquadro
            var bico = new Path { Data = Geometry.Parse("M9 0 L0 7 L9 14"), Fill = Branco, Stroke = Texto, StrokeThickness = 1.5, StrokeLineJoin = PenLineJoin.Round, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, -1.5, 0) };
            var g = new Grid { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 12, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.Children.Add(esquadro);
            var bicoBox = new Grid { Margin = new Thickness(8, 0, 0, 0) }; bicoBox.Children.Add(bico); Grid.SetColumn(bicoBox, 1); g.Children.Add(bicoBox);
            Grid.SetColumn(balao, 2); g.Children.Add(balao);
            Panel.SetZIndex(bicoBox, 1);
            falaTempo = new DispatcherTimer { Interval = TimeSpan.FromSeconds(7) };
            falaTempo.Tick += (s, e) => { falaTempo.Stop(); fala.Text = FalaPadrao(); };
            fala.Text = "Tudo no esquadro! Escolha uma disciplina que eu ajudo.";
            falaTempo.Start();
            PrepararFala();
            return g;
        }

        /// <summary>O que o Esquadro diz quando não há nada acontecendo.</summary>
        string FalaPadrao()
        {
            if (rodando && falaRodando != null) return falaRodando;
            if (marcadas == 0) return "Tudo no esquadro! Escolha uma disciplina e marque o que eu faço.";
            if (faltamDados > 0) return faltamDados == 1 ? "Falta 1 dado do projeto. Está em Dados do projeto, na lateral." : "Faltam " + faltamDados + " dados do projeto. Estão em Dados do projeto, na lateral.";
            return "Tudo pronto para " + (marcadas == 1 ? "1 rotina" : marcadas + " rotinas") + ". Simule ou aplique quando quiser.";
        }

        /// <summary>Dica ao clicar no Esquadro.</summary>
        string Dica()
        {
            var dicas = new[]
            {
                "Ctrl+F procura rotina em todas as disciplinas.",
                "Simular mostra o que eu faria, sem mexer no modelo.",
                "Tudo que eu aplico vira uma ação só: um Ctrl+Z desfaz.",
                "Dá para me recolher num ícone e seguir desenhando no Revit.",
                "Retraia o menu lateral para ganhar espaço na tela.",
            };
            return dicas[(int)(DateTime.Now.Ticks / TimeSpan.TicksPerSecond) % dicas.Length];
        }

        /// <summary>Comentário do Esquadro: no balão do rodapé com a janela aberta, ou no balão do ícone flutuante com ela recolhida.</summary>
        /// <param name="nivel">0 = importante (cala no modo silencioso), 1 = só no modo "comentar tudo", -1 = sempre (respostas do chat).</param>
        void Comentar(string texto, int segundos = 7, int nivel = 0)
        {
            if (string.IsNullOrWhiteSpace(texto)) return;
            if (nivel == 1 && ModoFala != "tudo") return;
            if (nivel == 0 && ModoFala == "silencioso") return;
            if (IsVisible && fala != null)
            {
                fala.Text = texto;
                esquadro.Pular();
                falaTempo.Stop(); falaTempo.Interval = TimeSpan.FromSeconds(segundos); falaTempo.Start();
            }
            else bolha?.Falar(texto);
        }

        /// <summary>Muda o humor do Esquadro nos dois lugares (rodapé e ícone flutuante).</summary>
        void Humor(string estado, bool temporario = false)
        {
            esquadro?.Estado(estado, temporario);
            bolha?.Estado(estado, temporario);
        }

        // ---------- peças ----------

        static Border Divisoria(Thickness m) => new Border
        {
            Height = 1, Margin = m,
            Background = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0), GradientStops = { new GradientStop(Color.FromArgb(0x00, 0xD0, 0xD2, 0xD8), 0), new GradientStop(Color.FromArgb(0xFF, 0xD0, 0xD2, 0xD8), 0.5), new GradientStop(Color.FromArgb(0x00, 0xD0, 0xD2, 0xD8), 1) } }
        };
        static Button Botao(string texto, string estilo) => new Button { Content = texto, Margin = new Thickness(10, 0, 0, 0), Style = (Style)Recursos()[estilo] };
        static Button Botao(string texto, bool principal) => Botao(texto, principal ? "BtP" : "Bt");
        static Button Link(string texto) => new Button { Content = texto, Style = (Style)Recursos()["Lk"], VerticalAlignment = VerticalAlignment.Center };

        /// <summary>Contador redondo preto (ou branco, dentro da pílula preta).</summary>
        static Border Badge(out TextBlock tb)
        {
            tb = new TextBlock { Foreground = Branco, FontSize = 11, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            return new Border { CornerRadius = new CornerRadius(11), Background = Texto, MinWidth = 22, Height = 22, Padding = new Thickness(6, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center, Child = tb, Visibility = Visibility.Collapsed };
        }

        static Border Etiqueta(string texto) => new Border
        {
            CornerRadius = new CornerRadius(10), Background = Cor("#ECEDF0"), Padding = new Thickness(9, 2, 9, 3), Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock { Text = texto, FontSize = 11, Foreground = Texto2 }
        };

        static TextBlock RotuloSecao(string texto, Thickness m) => new TextBlock { Text = texto.ToUpper(Br), FontSize = 10.5, FontWeight = FontWeights.SemiBold, Foreground = Texto3, Margin = m };

        string IconeDo(Menu m)
        {
            if (!string.IsNullOrWhiteSpace(m.icone)) return m.icone;
            int i = cat.menus.IndexOf(m);
            return i >= 0 && i < IconesPorOrdem.Length ? IconesPorOrdem[i] : "padrao";
        }

        /// <summary>"COTAS INTERNAS" → "Cotas internas" (títulos já com minúsculas ficam como estão).</summary>
        static string Frase(string s)
        {
            if (string.IsNullOrWhiteSpace(s) || s.Any(char.IsLower)) return s ?? "";
            var t = s.ToLower(Br);
            foreach (var sigla in new[] { "QR", "PDF", "DWG" }) t = Regex.Replace(t, @"\b" + sigla.ToLowerInvariant() + @"\b", sigla);
            int i = 0; while (i < t.Length && !char.IsLetterOrDigit(t[i])) i++;   // pula aspas e parênteses; "2 por folha" fica assim
            return i < t.Length && char.IsLetter(t[i]) ? t.Substring(0, i) + char.ToUpper(t[i], Br) + t.Substring(i + 1) : t;
        }

        /// <summary>Separa "TÍTULO (DETALHE)" em título e detalhe.</summary>
        static void Dividir(string titulo, out string principal, out string detalhe)
        {
            titulo = (titulo ?? "").Trim();
            int i = titulo.IndexOf(" (", StringComparison.Ordinal);
            if (i > 0 && titulo.EndsWith(")")) { principal = titulo.Substring(0, i); detalhe = titulo.Substring(i + 2, titulo.Length - i - 3); }
            else { principal = titulo; detalhe = null; }
        }

        static string Normalizar(string s)
        {
            var d = (s ?? "").Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(d.Length);
            foreach (var ch in d) if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append(char.ToLowerInvariant(ch));
            return sb.ToString();
        }

        // ---------- etapas e rotinas ----------

        void PreencherMenu()
        {
            painelMenu.Children.Clear(); painelNav.Children.Clear(); caixasItens.Clear(); grupos.Clear(); ativo = null;
            MostrarVersoes();
            string faseAtual = null;
            foreach (var menu in cat.menus)
            {
                if (!string.IsNullOrWhiteSpace(menu.fase) && menu.fase != faseAtual)
                {
                    faseAtual = menu.fase;
                    painelNav.Children.Add(RotuloSecao(faseAtual, new Thickness(12, painelNav.Children.Count == 0 ? 6 : 20, 0, 8)));
                }
                var g = new Grupo { menu = menu };
                MontarBloco(g);
                MontarNav(g);
                grupos.Add(g);
                Sincronizar(g);
            }
            painelNav.Children.Add(RotuloSecao("Projeto", new Thickness(12, 20, 0, 8)));
            MontarNavDados();
            Ativar(grupos.FirstOrDefault());
            AplicarMini();
            Filtrar();
        }

        void MontarNav(Grupo g)
        {
            var grade = new Grid();
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grade.Children.Add(Icone(IconeDo(g.menu), 20, Texto, 1.5, out g.icone));
            g.navTexto = new TextBlock { Text = Frase(g.menu.titulo), Foreground = Texto, FontSize = 13.5, Margin = new Thickness(14, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
            Grid.SetColumn(g.navTexto, 1); grade.Children.Add(g.navTexto);
            g.badge = Badge(out g.badgeTexto);
            Grid.SetColumn(g.badge, 2); grade.Children.Add(g.badge);
            g.nav = new Border { CornerRadius = new CornerRadius(22), Padding = new Thickness(16, 11, 12, 11), Margin = new Thickness(0, 2, 0, 2), Background = Brushes.Transparent, Cursor = Cursors.Hand, Child = grade };
            g.nav.MouseEnter += (s, e) => { if (ativo != g) g.nav.Background = NavHover; };
            g.nav.MouseLeave += (s, e) => { if (ativo != g) g.nav.Background = Brushes.Transparent; };
            g.nav.MouseLeftButtonUp += (s, e) =>
            {
                if (busca.Text.Length > 0) busca.Text = "";
                MostrarResultado(false);
                Ativar(g);
                int n = g.linhas.Count(l => l.cb.IsEnabled);
                Comentar(n == 0 ? Frase(g.menu.titulo) + " ainda não tem rotinas. Estão chegando!"
                    : Frase(g.menu.titulo) + ": " + (n == 1 ? "1 rotina" : n + " rotinas") + ". Marque as que quiser ou use Todas.");
            };
            painelNav.Children.Add(g.nav);

            // seções da etapa em árvore, com linha-guia (aparecem quando a etapa está ativa)
            g.arvore = new StackPanel();
            foreach (var sec in g.secoes)
            {
                var t = new TextBlock { Text = sec.nome, Foreground = Texto2, VerticalAlignment = VerticalAlignment.Center };
                var item = new Border { CornerRadius = new CornerRadius(16), Padding = new Thickness(14, 8, 10, 8), Margin = new Thickness(10, 1, 0, 1), Background = Brushes.Transparent, Cursor = Cursors.Hand, Child = t };
                item.MouseEnter += (s, e) => { item.Background = Branco; t.Foreground = Texto; };
                item.MouseLeave += (s, e) => { item.Background = Brushes.Transparent; t.Foreground = Texto2; };
                var alvo = sec;
                item.MouseLeftButtonUp += (s, e) => RolarAte(alvo.cab);
                g.arvore.Children.Add(item);
            }
            var guia = new Border { BorderBrush = Cor("#C4C7CE"), BorderThickness = new Thickness(1.5, 0, 0, 0), Margin = new Thickness(26, 4, 0, 6), Child = g.arvore, Visibility = Visibility.Collapsed };
            g.arvore.Tag = guia;
            painelNav.Children.Add(guia);
        }

        void MontarBloco(Grupo g)
        {
            var menu = g.menu;
            g.bloco = new StackPanel { Margin = new Thickness(0, 0, 0, 26) };

            // cabeçalho: ícone em ladrilho | título e subtítulo | contagem e "Todas"
            var cab = new Grid { Margin = new Thickness(4, 0, 0, 0) };
            cab.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            cab.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cab.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var ladrilho = new Border { Width = 52, Height = 52, CornerRadius = new CornerRadius(16), Background = Branco, BorderBrush = Linha, BorderThickness = new Thickness(1), Child = Icone(IconeDo(menu), 28, Texto, 1.4), VerticalAlignment = VerticalAlignment.Top };
            cab.Children.Add(ladrilho);
            var tit = new StackPanel { Margin = new Thickness(16, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
            tit.Children.Add(new TextBlock { Text = Frase(menu.titulo), FontSize = 21, FontWeight = FontWeights.SemiBold, Foreground = Texto, TextWrapping = TextWrapping.Wrap });
            if (!string.IsNullOrWhiteSpace(menu.descricao)) tit.Children.Add(new TextBlock { Text = menu.descricao, FontSize = 13, Foreground = Texto2, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) });
            Grid.SetColumn(tit, 1); cab.Children.Add(tit);
            var dir = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            g.contagem = new TextBlock { Foreground = Texto2, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) };
            g.todas = new CheckBox { Content = new TextBlock { Text = "Todas", FontSize = 12, Foreground = Texto2 }, Padding = new Thickness(10, 6, 12, 6), ToolTip = "Marca ou desmarca todas as rotinas desta etapa" };
            g.todas.Click += (s, e) => MarcarGrupo(g);
            dir.Children.Add(g.contagem); dir.Children.Add(g.todas);
            Grid.SetColumn(dir, 2); cab.Children.Add(dir);
            g.bloco.Children.Add(cab);
            g.bloco.Children.Add(new Border { Height = 18 });

            SecaoRotinas sec = null;
            foreach (var it in menu.itens)
            {
                if (!string.IsNullOrWhiteSpace(it.secao) && (sec == null || it.secao != sec.nome))
                {
                    sec = new SecaoRotinas { nome = it.secao };
                    sec.cab = RotuloSecao(it.secao, new Thickness(16, g.secoes.Count == 0 ? 0 : 18, 0, 6));
                    g.secoes.Add(sec);
                    g.bloco.Children.Add(sec.cab);
                }
                var l = MontarLinha(g, it);
                g.linhas.Add(l); sec?.linhas.Add(l);
                g.bloco.Children.Add(l.cb);
            }
            if (menu.itens.Count == 0)
            {
                dir.Visibility = Visibility.Collapsed;
                g.bloco.Children.Add(new Border
                {
                    CornerRadius = new CornerRadius(18), Background = Branco, BorderBrush = Linha, BorderThickness = new Thickness(1), Padding = new Thickness(20, 18, 20, 18), Margin = new Thickness(4, 0, 0, 0),
                    Child = new TextBlock { Text = "Ainda não há rotinas nesta disciplina. As ações dela aparecem aqui assim que entrarem no menu.", Foreground = Texto2, TextWrapping = TextWrapping.Wrap }
                });
            }
            painelMenu.Children.Add(g.bloco);
        }

        LinhaRotina MontarLinha(Grupo g, Item it)
        {
            Dividir(it.titulo, out var principal, out var detalhe);
            if (!string.IsNullOrWhiteSpace(it.descricao)) detalhe = it.descricao;
            var grade = new Grid();
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var textos = new StackPanel();
            textos.Children.Add(new TextBlock { Text = Frase(principal), Foreground = Texto, FontSize = 14, FontWeight = FontWeights.Medium, TextWrapping = TextWrapping.Wrap });
            if (!string.IsNullOrWhiteSpace(detalhe)) textos.Children.Add(new TextBlock { Text = Frase(detalhe), Foreground = Texto2, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
            grade.Children.Add(textos);
            var dir = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(10, 1, 0, 0) };
            if (it.emBreve) dir.Children.Add(Etiqueta("em breve"));
            var pedidos = (it.campos ?? new List<string>()).Select(k => cat.CampoPorChave(k)?.rotulo ?? k).ToList();
            if (pedidos.Count > 0)
            {
                var e = Etiqueta(pedidos.Count == 1 ? "1 dado" : pedidos.Count + " dados");
                e.ToolTip = "Pede:" + Environment.NewLine + string.Join(Environment.NewLine, pedidos.Select(p => "• " + p));
                dir.Children.Add(e);
            }
            dir.Children.Add(new TextBlock { Text = it.id, Foreground = Texto3, FontSize = 11.5, MinWidth = 30, TextAlignment = TextAlignment.Right, Margin = new Thickness(10, 1, 0, 0) });
            Grid.SetColumn(dir, 1); grade.Children.Add(dir);

            var cb = new CheckBox { Content = grade, IsEnabled = !it.emBreve, Tag = it, Padding = new Thickness(16, 11, 14, 11), Margin = new Thickness(0, 1, 0, 1) };
            cb.Checked += (s, e) => { if (!sincronizando) { Sincronizar(g); Atualizar(); ComentarMarcacao(it, true); } };
            cb.Unchecked += (s, e) => { if (!sincronizando) { Sincronizar(g); Atualizar(); ComentarMarcacao(it, false); } };
            caixasItens[it.id] = cb;
            var scripts = string.Join(" ", (it.execucoes ?? new List<Execucao>()).Select(x => x.script));
            return new LinhaRotina { item = it, cb = cb, busca = Normalizar(it.id + " " + it.titulo + " " + it.descricao + " " + it.secao + " " + g.menu.titulo + " " + scripts) };
        }

        /// <summary>Etapa ativa: pílula preta na navegação, seções abertas em árvore e só as rotinas dela no centro.</summary>
        void Ativar(Grupo g)
        {
            if (g == null) return;
            ativo = g;
            foreach (var x in grupos)
            {
                bool a = x == g;
                x.nav.Background = a ? Texto : Brushes.Transparent;
                x.navTexto.Foreground = a ? Branco : Texto;
                x.navTexto.FontWeight = a ? FontWeights.SemiBold : FontWeights.Normal;
                x.icone.Stroke = a ? Branco : Texto;
                x.badge.Background = a ? Branco : Texto;
                x.badgeTexto.Foreground = a ? Texto : Branco;
                ((Border)x.arvore.Tag).Visibility = a && !mini && x.secoes.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            Filtrar();
        }

        void RolarAte(FrameworkElement alvo)
        {
            try { scMenu.ScrollToVerticalOffset(Math.Max(0, alvo.TransformToAncestor(painelMenu).Transform(new Point(0, 0)).Y - 8)); } catch { alvo.BringIntoView(); }
        }

        void MarcarGrupo(Grupo g)
        {
            var alvo = g.linhas.Where(l => l.cb.IsEnabled && l.cb.Visibility == Visibility.Visible).ToList();
            bool marcar = !alvo.All(l => l.cb.IsChecked == true);
            sincronizando = true;
            foreach (var l in alvo) l.cb.IsChecked = marcar;
            sincronizando = false;
            Sincronizar(g); Atualizar();
            if (alvo.Count > 0) Comentar((marcar ? "Marquei " + (alvo.Count == 1 ? "a única" : "as " + alvo.Count) + " de " : "Desmarquei ") + Frase(g.menu.titulo) + ". " + Qtd(marcadas, "rotina marcada", "rotinas marcadas") + " no total.", 8, 1);
        }

        void MarcarTodos(bool marcar)
        {
            sincronizando = true;
            foreach (var g in grupos) foreach (var l in g.linhas) if (l.cb.IsEnabled) l.cb.IsChecked = marcar;
            sincronizando = false;
            foreach (var g in grupos) Sincronizar(g);
            Atualizar();
        }

        void Sincronizar(Grupo g)
        {
            var habil = g.linhas.Where(l => l.cb.IsEnabled).ToList();
            int n = habil.Count(l => l.cb.IsChecked == true);
            sincronizando = true;
            g.todas.IsChecked = n == 0 ? false : n == habil.Count ? true : (bool?)null;
            sincronizando = false;
            g.contagem.Text = n + " de " + habil.Count;
            g.contagem.Foreground = n > 0 ? Texto : Texto2;
            g.badgeTexto.Text = n.ToString();
            g.badge.Visibility = n > 0 && !mini ? Visibility.Visible : Visibility.Collapsed;
            g.nav.ToolTip = mini ? Frase(g.menu.titulo) + (n > 0 ? "  (" + n + " marcada" + (n > 1 ? "s" : "") + ")" : "") : null;
        }

        /// <summary>Sem busca: só a etapa ativa. Com busca: as rotinas que batem, de todas as etapas.</summary>
        void Filtrar()
        {
            if (busca == null || ativo == null) return;
            var termos = Normalizar(busca.Text).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            bool buscando = termos.Length > 0;
            int total = 0;
            foreach (var g in grupos)
            {
                int vis = 0;
                foreach (var l in g.linhas)
                {
                    bool ok = !buscando || termos.All(t => l.busca.Contains(t));
                    l.cb.Visibility = ok ? Visibility.Visible : Visibility.Collapsed;
                    if (ok) vis++;
                }
                foreach (var sec in g.secoes) sec.cab.Visibility = sec.linhas.Any(l => l.cb.Visibility == Visibility.Visible) ? Visibility.Visible : Visibility.Collapsed;
                bool mostrar = buscando ? vis > 0 : g == ativo;
                g.bloco.Visibility = mostrar ? Visibility.Visible : Visibility.Collapsed;
                g.nav.Opacity = !buscando || vis > 0 ? 1 : 0.35;
                if (mostrar) total += vis;
            }
            semResultado.Visibility = total == 0 ? Visibility.Visible : Visibility.Collapsed;
            scMenu.ScrollToTop();
        }

        // ---------- dados do projeto ----------

        void PreencherCampos()
        {
            var valores = Dados.Ler(uidoc.Document, cat);
            painelCampos.Children.Clear(); caixasCampos.Clear(); rotulosCampos.Clear(); blocosCampos.Clear(); secoesCampos.Clear();
            bool comGrupos = cat.campos.Any(c => !string.IsNullOrWhiteSpace(c.grupo));
            var secoes = cat.campos.Select((c, i) => (c, i))
                .GroupBy(x => comGrupos ? (string.IsNullOrWhiteSpace(x.c.grupo) ? "Outros" : x.c.grupo.Trim()) : "Campos")
                .OrderBy(s => s.Key == "Outros" ? int.MaxValue : s.Min(x => x.i));
            foreach (var grp in secoes)
            {
                var sec = new SecaoCampos();
                // cabeçalho "Recuos (4)" com contador preto de pendentes à direita
                var cab = new DockPanel { Margin = new Thickness(6, secoesCampos.Count == 0 ? 14 : 4, 6, 2) };
                sec.pendentes = Badge(out sec.pendentesTexto); sec.pendentes.ToolTip = "Dados obrigatórios ainda vazios";
                DockPanel.SetDock(sec.pendentes, Dock.Right); cab.Children.Add(sec.pendentes);
                var titulo = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
                titulo.Inlines.Add(new System.Windows.Documents.Run(grp.Key) { Foreground = Texto, FontWeight = FontWeights.SemiBold });
                sec.contagem = new TextBlock { Foreground = Texto3, Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                var tt = new StackPanel { Orientation = Orientation.Horizontal }; tt.Children.Add(titulo); tt.Children.Add(sec.contagem);
                cab.Children.Add(tt);
                var bloco = new StackPanel();
                if (secoesCampos.Count > 0) bloco.Children.Add(Divisoria(new Thickness(0, 18, 0, 14)));
                bloco.Children.Add(cab);
                sec.cab = bloco;
                painelCampos.Children.Add(bloco);
                foreach (var (c, _) in grp)
                {
                    var b = new StackPanel { Margin = new Thickness(4, 0, 4, 0) };
                    var r = new TextBlock { Text = c.rotulo, Margin = new Thickness(2, 12, 0, 5), Foreground = Texto2, FontSize = 12, TextWrapping = TextWrapping.Wrap };
                    var tb = new TextBox { Text = valores.TryGetValue(c.chave, out var v) ? v : "", ToolTip = "Exemplo: " + c.exemplo, BorderBrush = Linha };
                    tb.TextChanged += (s, e) => { tb.BorderBrush = Linha; Atualizar(); };
                    string antes = null; var campo = c;
                    tb.GotKeyboardFocus += (s, e) => antes = tb.Text;
                    tb.LostKeyboardFocus += (s, e) => { if (antes != null && tb.Text != antes) ComentarDado(campo, tb.Text); antes = null; };
                    b.Children.Add(r); b.Children.Add(tb);
                    caixasCampos[c.chave] = tb; rotulosCampos[c.chave] = r; blocosCampos[c.chave] = b;
                    sec.chaves.Add(c.chave);
                    painelCampos.Children.Add(b);
                }
                secoesCampos.Add(sec);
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
            var vazios = new HashSet<string>();
            foreach (var kv in rotulosCampos)
            {
                var c = cat.CampoPorChave(kv.Key);
                bool o = obrig.Contains(kv.Key);
                bool vazio = !caixasCampos.TryGetValue(kv.Key, out var tb) || string.IsNullOrWhiteSpace(tb.Text);
                if (o && vazio) { faltam++; vazios.Add(kv.Key); }
                kv.Value.Text = (o ? "●  " : "") + c.rotulo;
                kv.Value.FontWeight = o ? FontWeights.SemiBold : FontWeights.Normal;
                kv.Value.Foreground = o ? Texto : Texto2;
                blocosCampos[kv.Key].Visibility = !filtrar || o ? Visibility.Visible : Visibility.Collapsed;
            }
            bool primeira = true;
            foreach (var sec in secoesCampos)
            {
                int vis = sec.chaves.Count(k => blocosCampos[k].Visibility == Visibility.Visible);
                int pend = sec.chaves.Count(vazios.Contains);
                sec.cab.Visibility = vis > 0 ? Visibility.Visible : Visibility.Collapsed;
                sec.contagem.Text = "(" + sec.chaves.Count + ")";
                sec.pendentesTexto.Text = pend.ToString();
                sec.pendentes.Visibility = pend > 0 ? Visibility.Visible : Visibility.Collapsed;
                // a primeira seção visível não leva divisória
                if (vis > 0 && sec.cab is StackPanel sp && sp.Children.Count > 1) { sp.Children[0].Visibility = primeira ? Visibility.Collapsed : Visibility.Visible; }
                if (vis > 0) primeira = false;
            }
            avisoCampos.Visibility = filtrar && obrig.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            if (esc.Count == 0) contador.Text = "Nenhuma rotina marcada";
            else contador.Text = (esc.Count == 1 ? "1 rotina marcada" : esc.Count + " rotinas marcadas")
                + (obrig.Count == 0 ? "" : faltam == 0 ? "   ·   dados completos" : faltam == 1 ? "   ·   falta 1 dado" : "   ·   faltam " + faltam + " dados")
                + "   ·   roda na ordem do menu   ·   um Ctrl+Z desfaz tudo";
            contador.Foreground = faltam > 0 ? Texto : Texto2;
            faltamDados = faltam; marcadas = esc.Count;
            if (badgeDados != null)
            {
                badgeDadosTexto.Text = faltam.ToString();
                badgeDados.Visibility = faltam > 0 && !mini ? Visibility.Visible : Visibility.Collapsed;
                badgeDados.ToolTip = faltam == 1 ? "Falta 1 dado pedido pelas rotinas marcadas" : "Faltam " + faltam + " dados pedidos pelas rotinas marcadas";
                navDados.ToolTip = mini ? "Dados do projeto" + (faltam > 0 ? "  (faltam " + faltam + ")" : "") : null;
            }
            bolha?.Contar(esc.Count);
            esquadro?.Base(faltam > 0 ? "faltando" : "ocioso");
            bolha?.Base(faltam > 0 ? "faltando" : "ocioso");
            if (fala != null && !falaTempo.IsEnabled) fala.Text = FalaPadrao();
        }

        // ---------- menu retrátil e gaveta de dados ----------

        void MontarNavDados()
        {
            var grade = new Grid();
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grade.Children.Add(Icone("dados", 20, Texto, 1.5, out iconeDados));
            navDadosTexto = new TextBlock { Text = "Dados do projeto", Foreground = Texto, FontSize = 13.5, Margin = new Thickness(14, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(navDadosTexto, 1); grade.Children.Add(navDadosTexto);
            badgeDados = Badge(out badgeDadosTexto); badgeDados.Background = Alerta;
            Grid.SetColumn(badgeDados, 2); grade.Children.Add(badgeDados);
            navDados = new Border { CornerRadius = new CornerRadius(22), Padding = new Thickness(16, 11, 12, 11), Margin = new Thickness(0, 2, 0, 2), Background = Brushes.Transparent, Cursor = Cursors.Hand, Child = grade };
            navDados.MouseEnter += (s, e) => { if (!dadosAbertos) navDados.Background = NavHover; };
            navDados.MouseLeave += (s, e) => { if (!dadosAbertos) navDados.Background = Brushes.Transparent; };
            navDados.MouseLeftButtonUp += (s, e) => { MostrarDados(!dadosAbertos); if (dadosAbertos) Comentar("Aqui ficam os dados do projeto. Os marcados com ● são pedidos pelas rotinas marcadas.", 8, 1); };
            painelNav.Children.Add(navDados);
            MostrarDados(dadosAbertos);
        }

        /// <summary>Abre ou recolhe a coluna "Dados do projeto" à direita (fica recolhida até ser preciso).</summary>
        void MostrarDados(bool abrir)
        {
            dadosAbertos = abrir;
            if (colDados != null)
            {
                colDados.Width = new GridLength(abrir ? 318 : 0);
                colEsp2.Width = new GridLength(abrir ? 16 : 0);
                cartaoDados.Visibility = abrir ? Visibility.Visible : Visibility.Collapsed;
            }
            if (navDados == null) return;
            navDados.Background = abrir ? Cor("#DFE1E5") : Brushes.Transparent;
            navDadosTexto.FontWeight = abrir ? FontWeights.SemiBold : FontWeights.Normal;
        }

        /// <summary>Menu lateral aberto (ícone + nome) ou retraído (só os ícones, nome na dica).</summary>
        void AplicarMini()
        {
            if (colNav == null || painelNav == null) return;
            var vis = mini ? Visibility.Collapsed : Visibility.Visible;
            colNav.Width = new GridLength(mini ? 80 : 262);
            navCartao.Padding = mini ? new Thickness(10, 22, 10, 16) : new Thickness(14, 22, 10, 16);
            foreach (var e in soComMenuAberto) e.Visibility = vis;
            foreach (var r in painelNav.Children.OfType<TextBlock>()) r.Visibility = vis;   // rótulos de seção
            var pad = mini ? new Thickness(14, 11, 14, 11) : new Thickness(16, 11, 12, 11);
            foreach (var g in grupos) { g.navTexto.Visibility = vis; g.nav.Padding = pad; Sincronizar(g); }
            if (navDados != null) { navDadosTexto.Visibility = vis; navDados.Padding = pad; }
            iconeRetrair.Data = Geometry.Parse(Icones[mini ? "expandir" : "retrair"]);
            ((FrameworkElement)((Canvas)iconeRetrair.Parent).Parent).ToolTip = mini ? "Abrir o menu lateral" : "Retrair o menu lateral (só ícones)";
            if (ativo != null) Ativar(ativo);
            Atualizar();
        }

        /// <summary>A janela é deste projeto e ele continua aberto?</summary>
        public bool DocumentoValido(Autodesk.Revit.DB.Document doc) => uidoc.Document.IsValidObject && uidoc.Document.Equals(doc);

        /// <summary>Esconde a janela e mostra o ícone flutuante sobre o Revit.</summary>
        public void Recolher()
        {
            if (bolha == null) { bolha = new Bolha(this, donoRevit); bolha.Contar(Escolhidos().Count); bolha.Base(faltamDados > 0 ? "faltando" : "ocioso"); if (rodando) bolha.Estado("rodando"); }
            bolha.Mostrar(this);
            Hide();
            if (!rodando && faltamDados > 0) Comentar(faltamDados == 1 ? "Opa! Falta 1 dado do projeto para as rotinas marcadas." : "Opa! Faltam " + faltamDados + " dados do projeto para as rotinas marcadas.");
        }

        /// <summary>Volta a janela (clique no ícone flutuante ou no botão da faixa).</summary>
        public void Expandir()
        {
            bolha?.Hide();
            if (!IsVisible) Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
        }

        void MostrarLog(bool abrir)
        {
            caixaLog.Visibility = abrir ? Visibility.Visible : Visibility.Collapsed;
            ((FrameworkElement)((Canvas)setaLog.Parent).Parent).RenderTransform = new RotateTransform(abrir ? 0 : -90);
        }

        void MostrarVersoes()
        {
            var pronta = Atualizador.VersaoPronta;
            versoes.Text = "suplemento " + Atualizador.VersaoAtual.ToString(3) + "  ·  menu " + (cat.versao ?? "?")
                + (pronta != null ? "\n" + pronta.ToString(3) + " baixada: reabra o Revit" : "");
            versoes.ToolTip = "Menu lido de " + origemMenu + "\nSuplemento em " + Catalogo.PastaDll
                + (Atualizador.InstaladoPeloLancador ? "" : "\n(cópia manual: não se atualiza sozinho; rode o instalador)")
                + "\nRegistro das atualizações: " + System.IO.Path.Combine(Atualizador.PastaLocal, "atualizacao.log");
        }

        bool atualizando;

        /// <summary>Botão Atualizar: rotinas e menu (valem na hora) e suplemento (baixado em segundo plano; vale ao reabrir o Revit).</summary>
        void Recarregar()
        {
            if (atualizando) return;
            atualizando = true;
            try { var av = Atualizador.AtualizarRotinas(8, false, true); if (av != null) Escrever(av); cat = Catalogo.Carregar(out origemMenu); PreencherMenu(); PreencherCampos(); Atualizar(); Escrever("Menu recarregado de " + origemMenu); }
            catch (Exception ex) { Escrever("✗ " + ex.Message); }
            Escrever("Procurando versão nova do suplemento…");
            System.Threading.Tasks.Task.Run(() => Atualizador.AtualizarNucleo(true)).ContinueWith(t =>
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    atualizando = false;
                    Escrever(t.IsFaulted ? "✗ " + t.Exception?.GetBaseException().Message : t.Result ?? "Nada novo no suplemento.");
                    MostrarVersoes();
                })));
        }

        public void Avisar(string s) => Escrever(s);

        void Escrever(string s)
        {
            if (s != null && s.StartsWith(Executor.Marcador)) { Anotar(s); return; }   // referências do passo: só para o relatório
            if (s != null && (s.StartsWith("Concluído:") || s.StartsWith("✗"))) resumoExecucao = s;
            Anotar(s);
            if (s != null) ComentarProgresso(s);
            if (!anotando && caixaLog.Visibility != Visibility.Visible) MostrarLog(true);
            log.AppendText(s + Environment.NewLine); log.ScrollToEnd();
            Dispatcher.Invoke(DispatcherPriority.Background, new Action(() => { }));   // deixa a janela redesenhar durante a execução
        }

        void Rodar(bool simular)
        {
            if (rodando) { Escrever("Aguarde: as rotinas anteriores ainda estão na fila do Revit."); return; }
            if (!uidoc.Document.IsValidObject) { Dialogo("O projeto desta janela foi fechado.", new string[0], "Feche a janela e abra as rotinas de novo no projeto desejado.", "OK", null); return; }
            var esc = Escolhidos();
            if (esc.Count == 0) { Dialogo("Marque pelo menos uma rotina.", new string[0], null, "OK", null); return; }
            var valores = Valores();
            // pergunta SEMPRE antes de aplicar se faltar dado
            var faltam = esc.SelectMany(i => i.campos ?? new List<string>()).Distinct().Where(k => string.IsNullOrWhiteSpace(valores.TryGetValue(k, out var v) ? v : "")).ToList();
            if (faltam.Count > 0)
            {
                MostrarDados(true);
                Humor("faltando", true);
                Comentar(faltam.Count == 1 ? "Opa! Falta 1 dado do projeto. Já abri o painel." : "Opa! Faltam " + faltam.Count + " dados do projeto. Já abri o painel.");
                foreach (var k in faltam) if (caixasCampos.TryGetValue(k, out var tb)) tb.BorderBrush = Alerta;
                Dialogo("Preencha antes de " + (simular ? "simular" : "aplicar") + ":", faltam.Select(k => "• " + (cat.CampoPorChave(k)?.rotulo ?? k)),
                    "Os campos que faltam estão marcados em vermelho.", "OK", null);
                if (caixasCampos.TryGetValue(faltam[0], out var primeiro)) primeiro.Focus();
                return;
            }
            if (!simular && !Dialogo("Aplicar " + esc.Count + " rotina(s) em " + uidoc.Document.Title + "?", esc.Select(i => i.id + "   " + i.titulo),
                    "Tudo fica numa única ação \"Skill: rotinas do menu\" (Ctrl+Z desfaz). O projeto não é salvo.", "Aplicar", "Cancelar")) return;
            log.Clear(); MostrarLog(false);
            IniciarRelatorio(simular);
            indiceExec = 0; totalExec = esc.Count;
            rodando = true;
            Escrever(simular ? "Simulando… (aguardando o Revit ficar livre)" : "Aplicando… (aguardando o Revit ficar livre)");
            var doc = uidoc.Document;
            pedido.Acao = app =>
            {
                Mouse.OverrideCursor = Cursors.Wait;
                try
                {
                    if (!doc.IsValidObject) { Escrever("✗ O projeto desta janela foi fechado. Feche a janela e abra as rotinas de novo."); return; }
                    if (!simular) Escrever(Dados.Gravar(doc, cat, valores));
                    Executor.Executar(doc, cat, esc, valores, simular, Escrever);
                }
                catch (Exception ex) { Escrever("✗ " + ex.Message); }
                finally { Mouse.OverrideCursor = null; rodando = false; TerminarRelatorio(); Reagir(esc.Count, simular); }
            };
            var r = evento.Raise();
            if (r != Autodesk.Revit.UI.ExternalEventRequest.Accepted) { rodando = false; pedido.Acao = null; Escrever("✗ O Revit não aceitou o pedido (" + r + "). Saia do comando em andamento no Revit e tente de novo."); TerminarRelatorio(); }
            else
            {
                resumoExecucao = null;
                Humor("rodando");
                falaRodando = (simular ? "Simulando " : "Desenhando ") + (esc.Count == 1 ? "1 rotina" : esc.Count + " rotinas") + "... pode seguir no Revit!";
                Comentar(falaRodando);
            }
        }

        /// <summary>Fim da execução: o Esquadro comemora ou avisa do erro (no rodapé ou no ícone flutuante).</summary>
        void Reagir(int n, bool simular)
        {
            falaRodando = null;
            var m = Regex.Match(resumoExecucao ?? "", @"Concluído: (\d+) .*?, (\d+) com erro");
            int erros = m.Success ? int.Parse(m.Groups[2].Value) : (resumoExecucao ?? "").StartsWith("✗") ? 1 : 0;
            Humor(erros > 0 ? "erro" : "concluido", true);
            var qual = RotinaComErro();
            if (erros > 0) Comentar(qual == null ? (erros == 1 ? "Ih! Deu um erro. Olha o relatório." : "Ih! Deram " + erros + " erros. Olha o relatório.")
                : erros == 1 ? "Ih! " + qual + " deu erro. Deixei aberto no relatório." : "Ih! " + erros + " erros. Começa pela " + qual + ", está aberta no relatório.");
            else if (simular) Comentar("Simulação pronta! Nada mudou no modelo. Veja o relatório.");
            else Comentar("Feito! " + (n == 1 ? "1 rotina" : n + " rotinas") + " no modelo. Ctrl+Z desfaz tudo.");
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

    /// <summary>Pedido para o Revit: roda a ação da janela quando o Revit estiver livre (contexto válido da API).</summary>
    public class Pedido : Autodesk.Revit.UI.IExternalEventHandler
    {
        public Action<Autodesk.Revit.UI.UIApplication> Acao;
        public void Execute(Autodesk.Revit.UI.UIApplication app) { var a = Acao; Acao = null; a?.Invoke(app); }
        public string GetName() => "VZ Executivo: rotinas do menu";
    }

    /// <summary>Ícone flutuante da janela recolhida: o Esquadro (personagem em pixel art de 16 bits) num círculo branco,
    /// arrastável, com o número de rotinas marcadas. Reage ao que acontece (ocioso, faltando dado, rodando, concluído, erro)
    /// e fala pouco: um balão curto só nos eventos importantes. Fica sobre o Revit (dono = janela principal do Revit)
    /// e lembra a posição; um clique expande a janela.</summary>
    public class Bolha : Window
    {
        static double? posX, posY;   // última posição (vale enquanto o Revit estiver aberto)
        readonly Janela janela;
        readonly Border badge, circulo;
        readonly TextBlock badgeTexto;
        readonly EsquadroVivo figura = new EsquadroVivo(40) { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 2) };   // centra o desenho (o sprite ocupa x 0–28, y 4–29)
        readonly ScaleTransform escala = new ScaleTransform(1, 1);
        Balao balao;

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
        struct RECT { public int Left, Top, Right, Bottom; }

        static readonly Dictionary<string, string> Dicas = new Dictionary<string, string>
        {
            ["ocioso"] = "Esquadro: clique para abrir as rotinas, arraste para mudar de lugar",
            ["faltando"] = "Esquadro: faltam dados do projeto para as rotinas marcadas (clique para abrir)",
            ["rodando"] = "Esquadro: rodando as rotinas… clique para ver o relatório",
            ["concluido"] = "Esquadro: rotinas concluídas (clique para ver o relatório)",
            ["erro"] = "Esquadro: uma rotina deu erro (clique para ver o relatório)",
        };

        public Bolha(Janela janela, IntPtr dono)
        {
            this.janela = janela;
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false; ShowActivated = false; Width = 84; Height = 84; Title = "VZ Executivo";
            ToolTip = Dicas["ocioso"];
            if (dono != IntPtr.Zero) new System.Windows.Interop.WindowInteropHelper(this) { Owner = dono };

            figura.HumorMudou += e => ToolTip = Dicas.TryGetValue(e, out var d) ? d : Dicas["ocioso"];
            circulo = new Border
            {
                Width = 66, Height = 66, CornerRadius = new CornerRadius(33), Background = new SolidColorBrush(Color.FromRgb(0xEC, 0xEE, 0xF1)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x16, 0x17, 0x1A)), BorderThickness = new Thickness(2), Cursor = Cursors.Hand,
                Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, BlurRadius = 18, ShadowDepth = 4, Opacity = 0.30 },
                // o Esquadro fica dentro do círculo, com respiro, e nunca passa da borda quando pula ou balança
                Child = new Grid { Width = 62, Height = 62, ClipToBounds = true, Clip = new EllipseGeometry(new Point(31, 31), 31, 31), Children = { figura } }, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = escala
            };
            badgeTexto = new TextBlock { FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            badge = new Border { MinWidth = 22, Height = 22, CornerRadius = new CornerRadius(11), Background = new SolidColorBrush(Color.FromRgb(0x16, 0x17, 0x1A)), BorderBrush = Brushes.White, BorderThickness = new Thickness(1.5), Padding = new Thickness(5, 0, 5, 0), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 3, 3, 0), Child = badgeTexto, Visibility = Visibility.Collapsed, IsHitTestVisible = false };
            var g = new Grid(); g.Children.Add(circulo); g.Children.Add(badge);
            Content = g;

            circulo.MouseEnter += (s, e) => { escala.ScaleX = escala.ScaleY = 1.06; };
            circulo.MouseLeave += (s, e) => { escala.ScaleX = escala.ScaleY = 1; };
            circulo.MouseLeftButtonDown += (s, e) =>
            {
                double x = Left, y = Top;
                try { DragMove(); } catch { }
                posX = Left; posY = Top;
                balao?.Posicionar(this);
                if (Math.Abs(Left - x) < 4 && Math.Abs(Top - y) < 4) { balao?.Hide(); janela.Expandir(); }   // não arrastou: foi um clique
            };

            IsVisibleChanged += (s, e) => { if (!IsVisible) balao?.Hide(); };
            Closed += (s, e) => balao?.Close();
        }

        /// <summary>Na primeira vez, no canto superior direito da área de desenho do Revit; depois, onde o usuário deixou.</summary>
        public void Mostrar(Window origem)
        {
            if (posX == null)
            {
                var area = SystemParameters.WorkArea;
                double x = area.Right - Width - 40, y = area.Top + 150;
                var dono = new System.Windows.Interop.WindowInteropHelper(this).Owner;
                if (dono != IntPtr.Zero && GetWindowRect(dono, out var r))
                {
                    var src = PresentationSource.FromVisual(origem);
                    double k = src?.CompositionTarget?.TransformFromDevice.M11 ?? 1.0;   // pixels → unidades do WPF (escala do Windows)
                    x = r.Right * k - Width - 40; y = r.Top * k + 150;
                }
                posX = x; posY = y;
            }
            Left = posX.Value; Top = posY.Value;
            Show();
        }

        public void Contar(int n)
        {
            badgeTexto.Text = n.ToString();
            badge.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        public void Base(string e) => figura.Base(e);
        public void Estado(string e, bool temporario = false) => figura.Estado(e, temporario);

        /// <summary>Balão curto ao lado do ícone, some sozinho em 5 s (só quando o ícone está na tela).</summary>
        public void Falar(string texto)
        {
            if (!IsVisible || string.IsNullOrWhiteSpace(texto)) return;
            if (balao == null) { balao = new Balao(); var h = new System.Windows.Interop.WindowInteropHelper(this).Owner; if (h != IntPtr.Zero) new System.Windows.Interop.WindowInteropHelper(balao) { Owner = h }; }
            balao.Dizer(texto, this);
            figura.Pular();
        }
    }

    /// <summary>Balão de fala do Esquadro: branco, cantos arredondados, à esquerda do ícone flutuante.</summary>
    public class Balao : Window
    {
        readonly TextBlock texto;
        readonly DispatcherTimer some = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };

        public Balao()
        {
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false; ShowActivated = false; SizeToContent = SizeToContent.WidthAndHeight; Topmost = false; Title = "Esquadro";
            texto = new TextBlock { FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"), FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0x16, 0x17, 0x1A)), TextWrapping = TextWrapping.Wrap, MaxWidth = 230 };
            Content = new Border
            {
                Margin = new Thickness(10), Padding = new Thickness(14, 10, 14, 11), CornerRadius = new CornerRadius(16), Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x16, 0x17, 0x1A)), BorderThickness = new Thickness(2), Cursor = Cursors.Hand,
                Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, BlurRadius = 14, ShadowDepth = 3, Opacity = 0.22 },
                Child = texto
            };
            MouseLeftButtonUp += (s, e) => Hide();
            some.Tick += (s, e) => { some.Stop(); Hide(); };
        }

        public void Dizer(string s, Window icone)
        {
            texto.Text = s;
            some.Stop();
            Show();
            UpdateLayout();
            Posicionar(icone);
            some.Start();
        }

        /// <summary>À esquerda do ícone; se não couber, à direita.</summary>
        public void Posicionar(Window icone)
        {
            if (!IsVisible) return;
            var area = SystemParameters.WorkArea;
            double x = icone.Left - ActualWidth + 4;
            if (x < area.Left) x = icone.Left + icone.Width - 4;
            Left = x;
            Top = Math.Max(area.Top, icone.Top + (icone.Height - ActualHeight) / 2);
        }
    }
}
