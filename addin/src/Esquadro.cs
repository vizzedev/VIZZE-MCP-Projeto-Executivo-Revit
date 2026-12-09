using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace VZExecutivo
{
    /// <summary>O Esquadro vivo: sprite de 32 × 32 (EsquadroSprites) com movimento contínuo no passo dos jogos de 16 bits
    /// (deslocamentos inteiros de "pixel" do sprite, sem suavizar). Respira, pisca, olha para os lados e dá pulinhos quando
    /// está à toa; balança quando falta dado; anda acelerado enquanto as rotinas rodam; pula ao concluir; treme no erro.
    /// Usado no rodapé da janela e no ícone flutuante.</summary>
    public class EsquadroVivo : Border
    {
        static readonly Dictionary<string, BitmapSource[]> Quadros = EsquadroSprites.Quadros.ToDictionary(kv => kv.Key, kv => kv.Value.Select(Desenhar).ToArray());
        static readonly Random Sorte = new Random();

        readonly Image figura;
        readonly TranslateTransform passo = new TranslateTransform();
        readonly ScaleTransform espelho = new ScaleTransform(1, 1);
        readonly DispatcherTimer relogio = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
        readonly DispatcherTimer volta = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
        readonly double px;   // um "pixel" do sprite na tela
        string estado = "ocioso", estadoBase = "ocioso";
        int tique, proximoPulo, proximaOlhada, proximaPiscada, pulo = -1, olhando, tremendo;

        static readonly int[] Respirar = { 0, 0, 0, -1, -1, -1, 0, 0, 0, 1, 1, 1 };
        static readonly int[] Pulo = { 1, -2, -4, -5, -5, -4, -2, 0, 1, 0 };
        static readonly int[] Corrida = { 0, -1, -2, -1 };

        /// <summary>Estado atual (ocioso, faltando, rodando, concluido, erro).</summary>
        public string Humor => estado;
        public event Action<string> HumorMudou;

        public EsquadroVivo(double lado)
        {
            px = lado / 36.0;   // o bitmap cobre 32 + 2 × 2 pixels do sprite (folga do contorno)
            figura = new Image { Width = lado, Height = lado, Source = Quadros["ocioso"][0], Stretch = Stretch.Uniform, RenderTransformOrigin = new Point(0.5, 0.5) };
            RenderOptions.SetBitmapScalingMode(figura, BitmapScalingMode.HighQuality);   // estilo adesivo: contorno branco arredondado
            figura.Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, BlurRadius = Math.Max(4, lado / 9), ShadowDepth = Math.Max(1.5, lado / 30), Direction = 270, Opacity = 0.28 };
            var tg = new TransformGroup(); tg.Children.Add(espelho); tg.Children.Add(passo);
            figura.RenderTransform = tg;
            Child = figura;
            Width = lado; Height = lado; ClipToBounds = false;
            Sortear();
            relogio.Tick += (s, e) => Passo();
            volta.Tick += (s, e) => { volta.Stop(); Estado(estadoBase); };
            IsVisibleChanged += (s, e) => { if (IsVisible) relogio.Start(); else relogio.Stop(); };
            Unloaded += (s, e) => relogio.Stop();
            Loaded += (s, e) => { if (IsVisible) relogio.Start(); };
        }

        void Sortear()
        {
            proximoPulo = tique + 45 + Sorte.Next(40);      // a cada 5 a 10 s
            proximaOlhada = tique + 30 + Sorte.Next(50);
            proximaPiscada = tique + 18 + Sorte.Next(25);
        }

        /// <summary>Humor de repouso (ocioso ou faltando): vale quando não há execução nem reação em curso.</summary>
        public void Base(string e)
        {
            estadoBase = Quadros.ContainsKey(e) ? e : "ocioso";
            if (!volta.IsEnabled && estado != "rodando") Estado(estadoBase);
        }

        /// <summary>Troca o estado; temporario = volta ao humor de repouso depois de 8 s.</summary>
        public void Estado(string e, bool temporario = false)
        {
            if (!Quadros.ContainsKey(e)) e = "ocioso";
            volta.Stop();
            if (e != estado)
            {
                estado = e; tique = 0; pulo = -1; olhando = 0; espelho.ScaleX = 1; Sortear();
                if (e == "erro") tremendo = 8;
                if (e == "concluido") pulo = 0;
                figura.Source = Quadros[e][0];
                HumorMudou?.Invoke(e);
            }
            if (temporario) volta.Start();
        }

        /// <summary>Um pulinho agora (ao clicar, ao falar).</summary>
        public void Pular() { if (pulo < 0) pulo = 0; }

        void Passo()
        {
            tique++;
            var q = Quadros[estado];
            double x = 0, y;
            switch (estado)
            {
                case "rodando":
                    figura.Source = q[(tique / 2) % q.Length];
                    y = Corrida[tique % Corrida.Length];
                    x = (tique / 4) % 2 == 0 ? 0 : 1;
                    break;
                case "faltando":
                    figura.Source = q[(tique / 3) % q.Length];
                    y = Respirar[tique % Respirar.Length];
                    x = new[] { 0, -1, -1, 0, 1, 1 }[(tique / 2) % 6];   // balança de um lado para o outro
                    break;
                case "concluido":
                    figura.Source = q[0];
                    if (pulo < 0 && tique % 14 == 0) pulo = 0;   // comemora pulando
                    y = Respirar[tique % Respirar.Length];
                    break;
                case "erro":
                    figura.Source = q[0];
                    if (tremendo > 0) { x = tremendo % 2 == 0 ? 2 : -2; tremendo--; }
                    else if (tique % 30 == 0) tremendo = 4;
                    y = 0;
                    break;
                default:   // ocioso: respira, pisca, olha para os lados e dá pulinhos de vez em quando
                    bool piscando = tique >= proximaPiscada && tique < proximaPiscada + 2;
                    if (tique >= proximaPiscada + 2) proximaPiscada = tique + 18 + Sorte.Next(25);
                    figura.Source = piscando && q.Length > 3 ? q[3] : q[0];
                    y = Respirar[tique % Respirar.Length];
                    if (olhando > 0) { olhando--; if (olhando == 0) espelho.ScaleX = 1; }
                    else if (tique >= proximaOlhada) { espelho.ScaleX = -1; olhando = 10 + Sorte.Next(10); proximaOlhada = tique + 40 + Sorte.Next(60); }
                    if (tique >= proximoPulo && pulo < 0) { pulo = 0; proximoPulo = tique + 45 + Sorte.Next(40); }
                    break;
            }
            if (pulo >= 0) { y = Pulo[pulo]; pulo++; if (pulo >= Pulo.Length) pulo = -1; }
            passo.X = Math.Round(x * px);
            passo.Y = Math.Round(y * px);
        }

        const int Escala = 6, Folga = 2;   // pixels do bitmap por pixel do sprite; folga (em pixels do sprite) para o contorno

        /// <summary>Um quadro do sprite (32 × 32, uma letra da paleta por pixel) no estilo adesivo: contorno branco grosso e
        /// arredondado em volta do desenho (a sombra vem do efeito da imagem).</summary>
        static BitmapSource Desenhar(string[] linhas)
        {
            int n = 32 + 2 * Folga, lado = n * Escala;
            var pinceis = new Dictionary<char, Brush>();
            Brush Pincel(char ch)
            {
                if (!pinceis.TryGetValue(ch, out var b))
                {
                    var c = EsquadroSprites.Paleta[ch];
                    b = new SolidColorBrush(Color.FromArgb((byte)(c >> 24), (byte)(c >> 16), (byte)(c >> 8), (byte)c)); b.Freeze();
                    pinceis[ch] = b;
                }
                return b;
            }
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                double r = 1.6 * Escala;
                for (int y = 0; y < linhas.Length; y++)
                    for (int x = 0; x < linhas[y].Length; x++)
                        if (linhas[y][x] != '.') dc.DrawEllipse(Brushes.White, null, new Point((x + Folga + 0.5) * Escala, (y + Folga + 0.5) * Escala), r, r);
                for (int y = 0; y < linhas.Length; y++)
                    for (int x = 0; x < linhas[y].Length; x++)
                    {
                        var ch = linhas[y][x];
                        if (ch == '.' || !EsquadroSprites.Paleta.ContainsKey(ch)) continue;
                        dc.DrawRectangle(Pincel(ch), null, new Rect((x + Folga) * Escala, (y + Folga) * Escala, Escala, Escala));
                    }
            }
            var bmp = new RenderTargetBitmap(lado, lado, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(dv);
            bmp.Freeze();
            return bmp;
        }
    }
}
