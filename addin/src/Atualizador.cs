using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace VZExecutivo
{
    /// <summary>
    /// Atualização pelo GitHub para os computadores dos usuários (sem Claude, sem MCP).
    ///  • Rotinas (menu.json + scripts): conferidas ao abrir o Revit e ao abrir o menu; se o último commit do repositório mudou,
    ///    baixa o pacote e troca a pasta %LOCALAPPDATA%\VZExecutivo\rotinas. Vale na hora.
    ///  • Suplemento (núcleo): conferido ao abrir o Revit; versão nova do release é baixada para
    ///    %LOCALAPPDATA%\VZExecutivo\versoes\&lt;versão&gt; e o lançador carrega na próxima abertura do Revit.
    /// Consultas sem novidade usam ETag (resposta 304 não conta no limite de 60 consultas/hora do GitHub).
    /// No computador de desenvolvimento (config.json com pastaBase) nada é baixado: menu e scripts vêm da pasta-base.
    /// </summary>
    public static class Atualizador
    {
        /// <summary>Repositório de onde vêm as atualizações: repositorio.txt ao lado da DLL (o GitHub Actions grava o nome do
        /// repositório que compilou o release), senão o padrão abaixo.</summary>
        public static string Repo
        {
            get
            {
                try { var f = Path.Combine(Catalogo.PastaDll, "repositorio.txt"); if (File.Exists(f)) { var r = File.ReadAllText(f).Trim(); if (r.Contains("/")) return r; } } catch { }
                return "vizzedev/MCP_projeto_executivo_Revit";
            }
        }
        public const string Ramo = "main";

        public static string PastaLocal => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VZExecutivo");
        public static string PastaRotinas => Path.Combine(PastaLocal, "rotinas");
        public static string PastaVersoes => Path.Combine(PastaLocal, "versoes");
        static string ArquivoEstado => Path.Combine(PastaLocal, "estado.json");
        static string ArquivoLog => Path.Combine(PastaLocal, "atualizacao.log");

        public static bool Desenvolvimento => Catalogo.PastaBase() != null;

        static readonly object trava = new object();
        static DateTime ultimaRotinas = DateTime.MinValue;

        class Estado
        {
            public string shaRotinas { get; set; }
            public string etagCommit { get; set; }
            public string etagRelease { get; set; }
            public string versaoBaixada { get; set; }
        }

        static Estado Ler() { try { return File.Exists(ArquivoEstado) ? JsonSerializer.Deserialize<Estado>(File.ReadAllText(ArquivoEstado)) ?? new Estado() : new Estado(); } catch { return new Estado(); } }
        static void Gravar(Estado e) { try { Directory.CreateDirectory(PastaLocal); File.WriteAllText(ArquivoEstado, JsonSerializer.Serialize(e, new JsonSerializerOptions { WriteIndented = true })); } catch { } }
        public static void Log(string s) { try { Directory.CreateDirectory(PastaLocal); File.AppendAllText(ArquivoLog, DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss") + "  " + s + Environment.NewLine); } catch { } }

        static HttpClient Cliente(int segundos)
        {
            var c = new HttpClient { Timeout = TimeSpan.FromSeconds(segundos) };
            c.DefaultRequestHeaders.UserAgent.ParseAdd("VZExecutivo/" + typeof(Atualizador).Assembly.GetName().Version);
            c.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            return c;
        }

        /// <summary>Confere e baixa as rotinas se o repositório mudou. Retorna uma linha para o relatório (ou null).</summary>
        public static string AtualizarRotinas(int segundos = 8, bool forcar = false, bool semIntervalo = false)
        {
            if (Desenvolvimento) return null;
            lock (trava)
            {
                if (!forcar && !semIntervalo && (DateTime.Now - ultimaRotinas).TotalSeconds < 60 && Directory.Exists(PastaRotinas)) return null;
                ultimaRotinas = DateTime.Now;
                var est = Ler();
                try
                {
                    using var c = Cliente(segundos);
                    var req = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/repos/" + Repo + "/commits/" + Ramo);
                    if (!forcar && !string.IsNullOrEmpty(est.etagCommit) && Directory.Exists(PastaRotinas)) req.Headers.TryAddWithoutValidation("If-None-Match", est.etagCommit);
                    var resp = c.SendAsync(req).GetAwaiter().GetResult();
                    if (resp.StatusCode == System.Net.HttpStatusCode.NotModified) return null;
                    if (!resp.IsSuccessStatusCode) { Log("rotinas: GitHub respondeu " + (int)resp.StatusCode); return null; }
                    using var j = JsonDocument.Parse(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                    var sha = j.RootElement.GetProperty("sha").GetString();
                    est.etagCommit = resp.Headers.ETag?.ToString();
                    if (!forcar && sha == est.shaRotinas && Directory.Exists(PastaRotinas)) { Gravar(est); return null; }
                    // pacote do commit: só addin/menu.json e as rotinas (skill/scripts/*.cs ou scripts/*.cs)
                    var zip = c.GetByteArrayAsync("https://codeload.github.com/" + Repo + "/zip/" + sha).GetAwaiter().GetResult();
                    var tmp = PastaRotinas + ".novo";
                    if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
                    Directory.CreateDirectory(Path.Combine(tmp, "scripts"));
                    int n = 0;
                    using (var z = new ZipArchive(new MemoryStream(zip)))
                        foreach (var e in z.Entries)
                        {
                            var partes = e.FullName.Split('/');
                            if (partes.Length < 2 || e.Name == "") continue;
                            var rel = string.Join("/", partes.Skip(1));            // tira a pasta-raiz do zip
                            if (rel == "addin/menu.json") e.ExtractToFile(Path.Combine(tmp, "menu.json"), true);
                            else if (rel.EndsWith(".cs") && ((rel.StartsWith("skill/scripts/") && partes.Length == 4) || (rel.StartsWith("scripts/") && partes.Length == 3)))
                            { e.ExtractToFile(Path.Combine(tmp, "scripts", e.Name), true); n++; }   // rotinas em skill/scripts/ ou scripts/
                        }
                    if (!File.Exists(Path.Combine(tmp, "menu.json")) || n == 0) { Log("rotinas: pacote sem menu.json ou scripts (" + sha + ")"); return null; }
                    var velho = PastaRotinas + ".velho";
                    if (Directory.Exists(velho)) Directory.Delete(velho, true);
                    if (Directory.Exists(PastaRotinas)) Directory.Move(PastaRotinas, velho);
                    Directory.Move(tmp, PastaRotinas);
                    try { Directory.Delete(velho, true); } catch { }
                    est.shaRotinas = sha; Gravar(est);
                    Log("rotinas atualizadas: " + sha.Substring(0, 7) + " (" + n + " scripts)");
                    return "Rotinas atualizadas pelo GitHub (" + sha.Substring(0, 7) + ", " + n + " scripts).";
                }
                catch (Exception ex) { Log("rotinas: " + ex.Message); return null; }   // sem internet: segue com a cópia local
            }
        }

        /// <summary>Baixa a versão nova do suplemento (release mais recente) para a próxima abertura do Revit.</summary>
        public static void AtualizarNucleo()
        {
            if (Desenvolvimento) return;
            try
            {
                var atual = typeof(Atualizador).Assembly.GetName().Version;
                var est = Ler();
                using var c = Cliente(20);
                var req = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/repos/" + Repo + "/releases/latest");
                if (!string.IsNullOrEmpty(est.etagRelease)) req.Headers.TryAddWithoutValidation("If-None-Match", est.etagRelease);
                var resp = c.SendAsync(req).GetAwaiter().GetResult();
                if (resp.StatusCode == System.Net.HttpStatusCode.NotModified) return;
                if (!resp.IsSuccessStatusCode) { Log("núcleo: GitHub respondeu " + (int)resp.StatusCode); return; }
                using var j = JsonDocument.Parse(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                est.etagRelease = resp.Headers.ETag?.ToString();
                var tag = (j.RootElement.GetProperty("tag_name").GetString() ?? "").TrimStart('v', 'V');
                if (!Version.TryParse(tag, out var nova) || nova <= Normalizar(atual)) { Gravar(est); return; }
                var destino = Path.Combine(PastaVersoes, nova.ToString());
                if (File.Exists(Path.Combine(destino, "VZExecutivo.dll"))) { Gravar(est); return; }
                var asset = j.RootElement.GetProperty("assets").EnumerateArray()
                    .FirstOrDefault(a => (a.GetProperty("name").GetString() ?? "").StartsWith("VZExecutivo-nucleo") && a.GetProperty("name").GetString().EndsWith(".zip"));
                if (asset.ValueKind == JsonValueKind.Undefined) { Log("núcleo " + nova + ": release sem VZExecutivo-nucleo*.zip"); return; }
                var zip = c.GetByteArrayAsync(asset.GetProperty("browser_download_url").GetString()).GetAwaiter().GetResult();
                var tmp = destino + ".baixando";
                if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
                Directory.CreateDirectory(tmp);
                using (var z = new ZipArchive(new MemoryStream(zip))) z.ExtractToDirectory(tmp, true);
                if (!File.Exists(Path.Combine(tmp, "VZExecutivo.dll"))) { Log("núcleo " + nova + ": zip sem VZExecutivo.dll"); return; }
                Directory.Move(tmp, destino);
                est.versaoBaixada = nova.ToString(); Gravar(est);
                Log("núcleo " + nova + " baixado (atual " + atual + "); entra na próxima abertura do Revit");
                // mantém só a versão em uso e a nova
                var emUso = Path.GetDirectoryName(typeof(Atualizador).Assembly.Location);
                foreach (var d in Directory.GetDirectories(PastaVersoes))
                    if (!string.Equals(d, destino, StringComparison.OrdinalIgnoreCase) && !string.Equals(d, emUso, StringComparison.OrdinalIgnoreCase))
                        try { Directory.Delete(d, true); } catch { }
            }
            catch (Exception ex) { Log("núcleo: " + ex.Message); }
        }

        static Version Normalizar(Version v) => new Version(v.Major, v.Minor, Math.Max(0, v.Build));

        /// <summary>Ao abrir o Revit: confere núcleo e rotinas em segundo plano (não atrasa a abertura).</summary>
        public static void IniciarEmSegundoPlano()
        {
            if (Desenvolvimento) return;
            Task.Run(() => { AtualizarRotinas(15); AtualizarNucleo(); });
        }
    }
}
