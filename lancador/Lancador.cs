using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Autodesk.Revit.UI;

namespace VZExecutivo.Lancador
{
    /// <summary>
    /// Carrega a versão mais nova do suplemento VZ Executivo que está no computador:
    ///   %LOCALAPPDATA%\VZExecutivo\versoes\&lt;versão&gt;\VZExecutivo.dll (o instalador põe a primeira; o suplemento baixa as novas).
    /// Se a mais nova falhar ao carregar, tenta a anterior. Registra o que aconteceu em %LOCALAPPDATA%\VZExecutivo\lancador.log.
    /// </summary>
    public class App : IExternalApplication
    {
        IExternalApplication nucleo;

        static string PastaLocal => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VZExecutivo");

        static void Log(string s)
        {
            try { Directory.CreateDirectory(PastaLocal); File.AppendAllText(Path.Combine(PastaLocal, "lancador.log"), DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss") + "  " + s + Environment.NewLine); } catch { }
        }

        public Result OnStartup(UIControlledApplication app)
        {
            var versoes = Path.Combine(PastaLocal, "versoes");
            var candidatas = Directory.Exists(versoes)
                ? Directory.GetDirectories(versoes)
                    .Select(d => new { d, v = Version.TryParse(Path.GetFileName(d), out var v) ? v : null })
                    .Where(x => x.v != null && File.Exists(Path.Combine(x.d, "VZExecutivo.dll")))
                    .OrderByDescending(x => x.v).ToList()
                : null;
            if (candidatas == null || candidatas.Count == 0)
            {
                Log("nenhuma versão do suplemento em " + versoes + " — reinstale o VZ Executivo");
                TaskDialog.Show("VZ Executivo", "O suplemento VZ Executivo não foi encontrado neste computador.\nRode o instalador de novo.");
                return Result.Failed;
            }
            foreach (var c in candidatas)
            {
                try
                {
                    var asm = Assembly.LoadFrom(Path.Combine(c.d, "VZExecutivo.dll"));
                    nucleo = (IExternalApplication)Activator.CreateInstance(asm.GetType("VZExecutivo.App", true));
                    var r = nucleo.OnStartup(app);
                    Log("carregada a versão " + c.v + " (" + r + ")");
                    return r;
                }
                catch (Exception ex) { Log("versão " + c.v + " falhou: " + ex.Message + " — tentando a anterior"); nucleo = null; }
            }
            return Result.Failed;
        }

        public Result OnShutdown(UIControlledApplication app) => nucleo != null ? nucleo.OnShutdown(app) : Result.Succeeded;
    }
}
