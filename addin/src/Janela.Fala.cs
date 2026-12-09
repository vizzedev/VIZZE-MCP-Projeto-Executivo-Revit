using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace VZExecutivo
{
    /// <summary>Quanto o Esquadrinho fala: "importante" (padrão: dado faltando, início, fim e erro), "tudo" (também comenta
    /// cada marcação, dado anotado, busca, o progresso rotina a rotina e dá dicas de tempos em tempos) ou "silencioso"
    /// (só expressões; responde no chat quando perguntado). A escolha fica gravada no computador.</summary>
    public partial class Janela
    {
        static string modoFala;
        static string ArquivoFala => Path.Combine(Atualizador.PastaLocal, "esquadrinho.txt");
        static readonly string[] Modos = { "importante", "tudo", "silencioso" };

        public static string ModoFala
        {
            get
            {
                if (modoFala == null) { try { modoFala = File.ReadAllText(ArquivoFala).Trim(); } catch { } if (!Modos.Contains(modoFala)) modoFala = "importante"; }
                return modoFala;
            }
            set
            {
                modoFala = Modos.Contains(value) ? value : "importante";
                try { Directory.CreateDirectory(Atualizador.PastaLocal); File.WriteAllText(ArquivoFala, modoFala); } catch { }
            }
        }

        static string NomeModo(string m) => m == "tudo" ? "Comentar tudo" : m == "silencioso" ? "Silencioso" : "Só o importante";

        DispatcherTimer dicaTempo, buscaTempo;
        int indiceExec, totalExec;

        /// <summary>Menu do botão direito no Esquadrinho para escolher quanto ele fala; e os relógios do modo "comentar tudo".</summary>
        void PrepararFala()
        {
            var menu = new ContextMenu();
            foreach (var m in Modos)
            {
                var mi = new MenuItem { Header = NomeModo(m), IsCheckable = true, Tag = m };
                mi.Click += (s, e) => TrocarModoFala((string)((MenuItem)s).Tag);
                menu.Items.Add(mi);
            }
            menu.Opened += (s, e) => { foreach (MenuItem mi in menu.Items) mi.IsChecked = (string)mi.Tag == ModoFala; };
            esquadro.ContextMenu = menu;
            esquadro.ToolTip = "Esquadrinho: clique para uma dica; botão direito para escolher quanto ele fala";

            dicaTempo = new DispatcherTimer { Interval = TimeSpan.FromSeconds(75) };
            dicaTempo.Tick += (s, e) => { if (IsVisible && !rodando && !falaTempo.IsEnabled && ModoFala == "tudo") Comentar(Dica(), 10, 1); };
            dicaTempo.Start();
            buscaTempo = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
            buscaTempo.Tick += (s, e) =>
            {
                buscaTempo.Stop();
                var t = (busca.Text ?? "").Trim(); if (t.Length < 2) return;
                int n = grupos.Sum(g => g.linhas.Count(l => l.cb.Visibility == Visibility.Visible));
                Comentar(n == 0 ? "Não achei nada com \"" + t + "\"." : "Achei " + Qtd(n, "rotina", "rotinas") + " com \"" + t + "\".", 7, 1);
            };
            Closed += (s, e) => { dicaTempo.Stop(); buscaTempo.Stop(); };
        }

        string TrocarModoFala(string m)
        {
            ModoFala = m;
            var r = m == "tudo" ? "Combinado: vou comentar tudo, até cada rotina enquanto rodo."
                : m == "silencioso" ? "Tá bom, fico quietinho. Só respondo quando você me chamar aqui."
                : "Certo: só falo o importante (dado faltando, início, fim e erro).";
            Comentar(r, 10, -1);
            return r;
        }

        // ---------- comentários do modo "comentar tudo" ----------

        void ComentarMarcacao(Item it, bool marcou)
        {
            if (ModoFala != "tudo") return;
            Dividir(it.titulo, out var principal, out _);
            var pede = (it.campos ?? new System.Collections.Generic.List<string>()).Select(k => cat.CampoPorChave(k)?.rotulo ?? k).ToList();
            Comentar(marcou ? "Marquei " + it.id + " " + Frase(principal) + "." + (pede.Count > 0 ? " Ela pede: " + string.Join(", ", pede) + "." : "")
                : "Tirei a " + it.id + ". " + Qtd(marcadas, "rotina marcada", "rotinas marcadas") + ".", 8, 1);
        }

        void ComentarDado(Campo c, string valor)
        {
            if (ModoFala != "tudo" || string.IsNullOrWhiteSpace(valor)) return;
            Comentar("Anotei " + c.rotulo + ": " + valor.Trim() + "." + (marcadas == 0 ? "" : faltamDados > 0 ? " " + (faltamDados == 1 ? "Falta 1 dado." : "Faltam " + faltamDados + " dados.") : " Dados completos!"), 8, 1);
        }

        void ComentarBusca() { if (ModoFala == "tudo" && buscaTempo != null) { buscaTempo.Stop(); buscaTempo.Start(); } }

        /// <summary>Durante a execução, no modo "comentar tudo", narra cada rotina.</summary>
        void ComentarProgresso(string linha)
        {
            if (!rodando || ModoFala != "tudo" || !linha.StartsWith("▶ ")) return;
            indiceExec++;
            Comentar("Agora: " + linha.Substring(2).Trim() + " (" + indiceExec + " de " + totalExec + ")", 30, 1);
        }
    }
}
