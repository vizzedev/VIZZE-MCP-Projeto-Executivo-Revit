using System;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Autodesk.Revit.UI;

namespace VZExecutivo
{
    /// <summary>Cria a aba "VZ Executivo" com o botão que abre a janela de rotinas.</summary>
    public class App : IExternalApplication
    {
        public const string Aba = "VZ Executivo";

        public Result OnStartup(UIControlledApplication app)
        {
            try { app.CreateRibbonTab(Aba); } catch { /* aba já existe */ }
            var painel = app.CreateRibbonPanel(Aba, "Projeto executivo");
            var dados = new PushButtonData("VZRotinas", "Rotinas\ndo executivo", Assembly.GetExecutingAssembly().Location, typeof(Comando).FullName)
            {
                ToolTip = "Abre o menu de rotinas do projeto executivo: escolha o que fazer, preencha os dados e aplique.",
                LargeImage = Icone(32),
                Image = Icone(16)
            };
            painel.AddItem(dados);
            Atualizador.IniciarEmSegundoPlano();   // usuários: confere rotinas e versão nova no GitHub sem atrasar o Revit
            return Result.Succeeded;
        }

        public Result OnShutdown(UIControlledApplication app) => Result.Succeeded;

        /// <summary>Ícone simples desenhado em código ("VZ" em branco sobre grafite).</summary>
        static BitmapSource Icone(int lado)
        {
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)), null, new Rect(0, 0, lado, lado), lado * 0.18, lado * 0.18);
                var ft = new FormattedText("VZ", System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    new Typeface(new FontFamily("Arial"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), lado * 0.5, Brushes.White, 1.0);
                dc.DrawText(ft, new Point((lado - ft.Width) / 2, (lado - ft.Height) / 2));
            }
            var bmp = new RenderTargetBitmap(lado, lado, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(dv);
            bmp.Freeze();
            return bmp;
        }
    }
}
