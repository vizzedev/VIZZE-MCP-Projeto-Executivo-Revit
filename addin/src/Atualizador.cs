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
    /// Só o computador de desenvolvimento (suplemento compilado e copiado à mão, fora de versoes\, e config.json com pastaBase)
    /// não baixa nada: menu e scripts vêm da pasta-base. Instalado pelo instalador (lançador + versoes\) sempre se atualiza,
    /// mesmo com o config.json da skill no computador.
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

        /// <summary>O suplemento em uso foi instalado pelo instalador (roda de %LOCALAPPDATA%\VZExecutivo\versoes\&lt;versão&gt;, via lançador).</summary>
        public static bool InstaladoPeloLancador
        {
            get
            {
                try
                {
                    var dll = Path.GetFullPath(Catalogo.PastaDll).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
                    var vers = Path.GetFullPath(PastaVersoes).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
                    return dll.StartsWith(vers, StringComparison.OrdinalIgnoreCase);
                }
                catch { return false; }
            }
        }

        /// <summary>Computador de desenvolvimento: suplemento copiado à mão (COMPILAR_E_INSTALAR) e pasta-base configurada.
        /// Antes bastava o config.json da skill para desligar toda atualização — e ele existe em todo computador com a skill.</summary>
        public static bool Desenvolvimento => !InstaladoPeloLancador && Catalogo.PastaBase() != null;

        public static Version VersaoAtual => Normalizar(typeof(Atualizador).Assembly.GetName().Version);

        /// <summary>Versão mais nova já baixada e ainda não carregada (entra quando o Revit for reaberto), ou null.</summary>
        public static Version VersaoPronta
        {
            get
            {
                try
                {
                    if (!Directory.Exists(PastaVersoes)) return null;
                    var atual = VersaoAtual;
                    return Directory.GetDirectories(PastaVersoes)
                        .Select(d => Version.TryParse(Path.GetFileName(d), out var v) && File.Exists(Path.Combine(d, "VZExecutivo.dll")) ? v : null)
                        .Where(v => v != null && Normalizar(v) > atual).OrderByDescending(v => v).FirstOrDefault();
                }
                catch { return null; }
            }
        }

        static string AvisoPronta(Version v) => "Versão " + v.ToString(3) + " do suplemento já está baixada: feche e abra o Revit para usar (em uso: " + VersaoAtual.ToString(3) + ").";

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

        /// <summary>Baixa a versão nova do suplemento (release mais recente) para a próxima abertura do Revit.
        /// Retorna uma linha para o usuário (ou null quando não há novidade e não foi pedido). forcar: ignora o ETag (botão Atualizar).</summary>
        public static string AtualizarNucleo(bool forcar = false)
        {
            if (!InstaladoPeloLancador)
            {
                Log("núcleo: não confere versão nova — suplemento em " + Catalogo.PastaDll + " não foi instalado pelo instalador (rode VZExecutivo-Instalador)");
                return forcar ? "O suplemento deste computador foi copiado à mão e não se atualiza sozinho. Rode o instalador VZExecutivo-Instalador mais novo (Revit fechado)." : null;
            }
            lock (travaNucleo)
            try
            {
                var atual = VersaoAtual;
                var est = Ler();
                using var c = Cliente(forcar ? 60 : 30);
                var req = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/repos/" + Repo + "/releases/latest");
                if (!forcar && !string.IsNullOrEmpty(est.etagRelease)) req.Headers.TryAddWithoutValidation("If-None-Match", est.etagRelease);
                var resp = c.SendAsync(req).GetAwaiter().GetResult();
                if (resp.StatusCode == System.Net.HttpStatusCode.NotModified) { var p = VersaoPronta; return p != null ? AvisoPronta(p) : null; }
                if (!resp.IsSuccessStatusCode)
                {
                    Log("núcleo: GitHub respondeu " + (int)resp.StatusCode);
                    return forcar ? "Não consegui consultar a versão nova no GitHub (resposta " + (int)resp.StatusCode + "). Tente de novo mais tarde." : null;
                }
                using var j = JsonDocument.Parse(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                var etag = resp.Headers.ETag?.ToString();
                var tag = (j.RootElement.GetProperty("tag_name").GetString() ?? "").TrimStart('v', 'V');
                if (!Version.TryParse(tag, out var nova) || Normalizar(nova) <= atual)
                {
                    est.etagRelease = etag; Gravar(est);
                    return forcar ? "O suplemento já está na versão mais nova (" + atual.ToString(3) + ")." : null;
                }
                var destino = Path.Combine(PastaVersoes, nova.ToString());
                if (File.Exists(Path.Combine(destino, "VZExecutivo.dll"))) { est.etagRelease = etag; Gravar(est); return AvisoPronta(nova); }
                var asset = j.RootElement.GetProperty("assets").EnumerateArray()
                    .FirstOrDefault(a => (a.GetProperty("name").GetString() ?? "").StartsWith("VZExecutivo-nucleo") && a.GetProperty("name").GetString().EndsWith(".zip"));
                if (asset.ValueKind == JsonValueKind.Undefined) { Log("núcleo " + nova + ": release sem VZExecutivo-nucleo*.zip"); return forcar ? "A versão " + nova + " ainda não tem o pacote do suplemento no GitHub." : null; }
                var zip = c.GetByteArrayAsync(asset.GetProperty("browser_download_url").GetString()).GetAwaiter().GetResult();
                var tmp = destino + ".baixando";
                if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
                Directory.CreateDirectory(tmp);
                using (var z = new ZipArchive(new MemoryStream(zip))) z.ExtractToDirectory(tmp, true);
                if (!File.Exists(Path.Combine(tmp, "VZExecutivo.dll"))) { Log("núcleo " + nova + ": zip sem VZExecutivo.dll"); return forcar ? "O pacote da versão " + nova + " veio incompleto." : null; }
                if (Directory.Exists(destino)) Directory.Delete(destino, true);   // sobra de download interrompido
                Directory.Move(tmp, destino);
                // o ETag só é gravado depois do download: se o Revit fechar no meio, a próxima abertura tenta de novo
                est.etagRelease = etag; est.versaoBaixada = nova.ToString(); Gravar(est);
                Log("núcleo " + nova + " baixado (atual " + atual + "); entra na próxima abertura do Revit");
                // mantém só a versão em uso e a nova
                var emUso = Path.GetDirectoryName(typeof(Atualizador).Assembly.Location);
                foreach (var d in Directory.GetDirectories(PastaVersoes))
                    if (!string.Equals(d, destino, StringComparison.OrdinalIgnoreCase) && !string.Equals(d, emUso, StringComparison.OrdinalIgnoreCase))
                        try { Directory.Delete(d, true); } catch { }
                return AvisoPronta(nova);
            }
            catch (Exception ex)
            {
                Log("núcleo: " + ex.Message);
                return forcar ? "Não consegui baixar a versão nova do suplemento: " + ex.Message : null;
            }
        }

        static readonly object travaNucleo = new object();

        static Version Normalizar(Version v) => new Version(v.Major, v.Minor, Math.Max(0, v.Build));

        /// <summary>Ao abrir o Revit: confere núcleo e rotinas em segundo plano (não atrasa a abertura).</summary>
        public static void IniciarEmSegundoPlano()
        {
            Log("início: suplemento " + VersaoAtual.ToString(3) + " em " + Catalogo.PastaDll + (InstaladoPeloLancador ? " (instalador)" : " (cópia manual)")
                + (Desenvolvimento ? ", desenvolvimento: menu e scripts da pasta-base" : "") + ", repositório " + Repo);
            Task.Run(() => { AtualizarNucleo(); if (!Desenvolvimento) AtualizarRotinas(15); });   // núcleo primeiro: é o que o usuário espera ver mudar
        }
    }
}
