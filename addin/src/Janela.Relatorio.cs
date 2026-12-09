using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace VZExecutivo
{
    /// <summary>Relatório visual da última execução, no lugar da lista de rotinas: selo com o resultado, três números
    /// (passos feitos, com erro, pulados), filtros e um cartão por rotina com os passos, a mensagem de erro e "O que fazer".
    /// É montado lendo as linhas que o Executor escreve; o texto completo continua no Relatório de baixo.</summary>
    public partial class Janela
    {
        class RPasso { public string st = "ok", script, vista, msg, fazer; public readonly StringBuilder det = new StringBuilder(); public List<long> ids = new List<long>(); public bool criados; }
        class RRotina { public string id, titulo; public readonly List<RPasso> passos = new List<RPasso>(); public string St => passos.Any(p => p.st == "er") ? "er" : passos.Count > 0 && passos.All(p => p.st == "pu") ? "pu" : "ok"; }
        class Resultado { public bool simular, terminou; public DateTime quando = DateTime.Now; public string falhaGeral; public readonly List<RRotina> itens = new List<RRotina>(); }

        Resultado resultado;
        bool anotando;
        string filtroRes = "todas";
        ScrollViewer svRes;
        StackPanel painelRes;
        FrameworkElement barraBusca;

        static readonly Brush Verde = Cor("#2F9E5B");
        static readonly Brush Cinza = Cor("#C4C7CE");

        /// <summary>Área central: lista de rotinas ou relatório da execução (um por vez).</summary>
        FrameworkElement MontarCentro(ScrollViewer lista)
        {
            painelRes = new StackPanel { Margin = new Thickness(0, 0, 10, 0) };
            svRes = new ScrollViewer { Content = painelRes, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Visibility = Visibility.Collapsed };
            var g = new Grid(); g.Children.Add(lista); g.Children.Add(svRes);
            return g;
        }

        bool ResultadoVisivel => svRes != null && svRes.Visibility == Visibility.Visible;

        void MostrarResultado(bool sim)
        {
            if (sim && resultado == null) return;
            svRes.Visibility = sim ? Visibility.Visible : Visibility.Collapsed;
            scMenu.Visibility = sim ? Visibility.Collapsed : Visibility.Visible;
            if (barraBusca != null) barraBusca.Visibility = scMenu.Visibility;
            if (sim) DesenharResultado();
        }

        void IniciarRelatorio(bool simular)
        {
            resultado = new Resultado { simular = simular };
            filtroRes = "todas";
            anotando = true;
            MostrarResultado(true);
        }

        void TerminarRelatorio()
        {
            if (resultado == null) return;
            anotando = false;
            resultado.terminou = true;
            if (ResultadoVisivel) DesenharResultado();
        }

        /// <summary>Lê uma linha do Executor e monta a rotina/passo correspondente.</summary>
        void Anotar(string s)
        {
            if (!anotando || resultado == null || s == null) return;
            var r = resultado.itens.LastOrDefault();
            var p = r?.passos.LastOrDefault();
            Match m;
            if (s.StartsWith(Executor.Marcador))
            {
                if (p == null) return;
                var t = s.Substring(Executor.Marcador.Length); int i = t.IndexOf(':');
                p.criados = t.StartsWith("criados");
                p.ids = t.Substring(i + 1).Split(',').Select(x => long.TryParse(x, out var v) ? v : 0).Where(v => v > 0).ToList();
            }
            else if (s.StartsWith("▶ "))
            {
                var t = s.Substring(2).Trim(); int i = t.IndexOf(' ');
                var item = cat.Todos().FirstOrDefault(x => x.id == (i > 0 ? t.Substring(0, i) : t));
                string principal = i > 0 ? t.Substring(i + 1) : t;
                if (item != null) Dividir(item.titulo, out principal, out _);
                resultado.itens.Add(new RRotina { id = i > 0 ? t.Substring(0, i) : t, titulo = Frase(principal) });
            }
            else if (r != null && (m = Regex.Match(s, @"^   ✓ (\S+)(?: \[(.+)\])?\s*$")).Success)
                r.passos.Add(new RPasso { script = m.Groups[1].Value, vista = m.Groups[2].Success ? m.Groups[2].Value : null });
            else if (r != null && s.StartsWith("   ✗ "))
            {
                var t = s.Substring(5);
                var np = new RPasso { st = "er" };
                if ((m = Regex.Match(t, @"^script não encontrado: (.+)$")).Success) { np.script = m.Groups[1].Value; np.msg = "O script da rotina não foi encontrado."; }
                else if ((m = Regex.Match(t, @"^(\S+\.cs)(?: \[(.+?)\])?: (.+)$")).Success) { np.script = m.Groups[1].Value; np.vista = m.Groups[2].Success ? m.Groups[2].Value : null; np.msg = m.Groups[3].Value; }
                else { np.script = "rotina"; np.msg = t; }
                np.fazer = OQueFazer(t);
                r.passos.Add(np);
            }
            else if (r != null && s.StartsWith("   – "))
            {
                var t = s.Substring(5);
                m = Regex.Match(t, @"^(\S+\.cs): (.+)$");
                r.passos.Add(new RPasso { st = "pu", script = m.Success ? m.Groups[1].Value : "rotina", msg = Frase(m.Success ? m.Groups[2].Value : t) });
            }
            else if (p != null && s.StartsWith("      "))
            {
                var t = s.Trim();
                if (p.st == "ok" && p.det.Length == 0 && t.StartsWith("ERRO")) { p.st = "er"; p.msg = t.TrimStart('E', 'R', 'O', ':', ' '); p.fazer = OQueFazer(t); }
                else { if (p.det.Length > 0) p.det.Append('\n'); p.det.Append(t); }
            }
            else if (s.StartsWith("✗ ")) resultado.falhaGeral = s.Substring(2);
        }

        /// <summary>Dica para os erros mais comuns (o resto mostra só a mensagem).</summary>
        static string OQueFazer(string t)
        {
            var n = Normalizar(t);
            if (n.Contains("script nao encontrado")) return "Clique em Atualizar, na lateral, para baixar as rotinas de novo. Se continuar, copie o texto e mande ao suporte.";
            if (n.Contains("error cs") || n.Contains("compil")) return "O script desta rotina tem um erro. Copie o texto e mande ao suporte.";
            if (n.Contains("vista") && (n.Contains("nenhuma") || n.Contains("nao encontr") || n.Contains("nao existe"))) return "Confira se a vista existe com o nome do padrão do escritório e rode de novo só esta rotina.";
            if (n.Contains("familia") || n.Contains("tipo")) return "Confira se a família ou o tipo do padrão do escritório está carregado no projeto.";
            if (n.Contains("nivel")) return "Confira os nomes dos níveis do projeto.";
            if (n.Contains("dado") || n.Contains("campo") || n.Contains("vazio")) return "Confira os Dados do projeto na lateral.";
            if (n.Contains("fechado")) return "Feche a janela e abra as rotinas de novo no projeto desejado.";
            if (n.Contains("nao aceitou")) return "Saia do comando em andamento no Revit e tente de novo.";
            return null;
        }

        static string Qtd(int n, string um, string varios) => n == 1 ? "1 " + um : n + " " + varios;

        void DesenharResultado()
        {
            var R = resultado; if (R == null) return;
            painelRes.Children.Clear();
            var passos = R.itens.SelectMany(i => i.passos).ToList();
            int ok = passos.Count(p => p.st == "ok"), er = passos.Count(p => p.st == "er") + (R.falhaGeral != null ? 1 : 0), pu = passos.Count(p => p.st == "pu");

            // cabeçalho: selo, título e subtítulo, Voltar
            var topo = new DockPanel { Margin = new Thickness(4, 0, 0, 0) };
            var bVoltar = Botao("Voltar às rotinas", "BtFant"); bVoltar.VerticalAlignment = VerticalAlignment.Top;
            bVoltar.Click += (s, e) => MostrarResultado(false);
            DockPanel.SetDock(bVoltar, Dock.Right); topo.Children.Add(bVoltar);
            string simbolo = !R.terminou ? "…" : er > 0 ? "!" : "✓";
            var selo = new Border { Width = 52, Height = 52, CornerRadius = new CornerRadius(16), Background = !R.terminou ? Texto : er > 0 ? Alerta : R.simular ? Texto : Verde, VerticalAlignment = VerticalAlignment.Top, Child = new TextBlock { Text = simbolo, Foreground = Branco, FontSize = 24, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            DockPanel.SetDock(selo, Dock.Left); topo.Children.Add(selo);
            string tit = !R.terminou ? (R.simular ? "Simulando…" : "Aplicando…")
                : er > 0 ? (R.simular ? "Simulação com " : "Aplicado com ") + Qtd(er, "erro", "erros")
                : R.simular ? "Simulação pronta" : "Tudo certo!";
            string sub = !R.terminou ? "Aguardando o Revit e rodando as rotinas"
                : (R.simular ? "Nada foi gravado no modelo" : "Um Ctrl+Z desfaz tudo · o projeto não foi salvo") + " · " + Qtd(R.itens.Count, "rotina", "rotinas") + " · " + R.quando.ToString("HH:mm");
            var tt = new StackPanel { Margin = new Thickness(16, 2, 12, 0) };
            tt.Children.Add(new TextBlock { Text = tit, FontSize = 21, FontWeight = FontWeights.SemiBold, Foreground = Texto });
            tt.Children.Add(new TextBlock { Text = sub, FontSize = 13, Foreground = Texto2, Margin = new Thickness(0, 3, 0, 0), TextWrapping = TextWrapping.Wrap });
            topo.Children.Add(tt);
            painelRes.Children.Add(topo);
            if (!R.terminou && R.itens.Count == 0) return;

            // três números
            var nums = new UniformGrid3(); nums.Margin = new Thickness(0, 18, 0, 14);
            nums.Add(Numero(ok, "passos feitos", Verde)); nums.Add(Numero(er, "com erro", er > 0 ? Alerta : Texto)); nums.Add(Numero(pu, "pulados (sem vista)", Texto));
            painelRes.Children.Add(nums.Painel);

            if (R.falhaGeral != null) painelRes.Children.Add(CaixaErro(R.falhaGeral, OQueFazer(R.falhaGeral), new Thickness(0, 0, 0, 10)));

            // filtros
            int nEr = R.itens.Count(i => i.St == "er");
            var filt = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            foreach (var (chave, rotulo) in new[] { ("todas", "Todas (" + R.itens.Count + ")"), ("er", "Com erro (" + nEr + ")"), ("ok", "Feitas") })
            {
                bool on = filtroRes == chave;
                var f = new Border { CornerRadius = new CornerRadius(14), Background = on ? Texto : Cor("#E9EAED"), Padding = new Thickness(12, 5, 12, 6), Margin = new Thickness(0, 0, 6, 0), Cursor = System.Windows.Input.Cursors.Hand, Child = new TextBlock { Text = rotulo, FontSize = 12, Foreground = on ? Branco : Texto2 } };
                var c = chave; f.MouseLeftButtonUp += (s, e) => { filtroRes = c; DesenharResultado(); };
                filt.Children.Add(f);
            }
            painelRes.Children.Add(filt);

            var lista = R.itens.Where(i => filtroRes == "todas" || i.St == filtroRes).ToList();
            if (lista.Count == 0) painelRes.Children.Add(new TextBlock { Text = "Nada nesse filtro.", Foreground = Texto2, Margin = new Thickness(4, 10, 0, 0) });
            foreach (var i in lista) painelRes.Children.Add(CartaoRotina(i));

            // texto completo
            var pe = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 4) };
            var bCopiar = Botao("Copiar texto", "Bt"); bCopiar.Margin = new Thickness(0);
            bCopiar.Click += (s, e) => { try { Clipboard.SetText(log.Text ?? ""); bCopiar.Content = "Copiado!"; } catch { } };
            var bVer = Link("Ver texto completo"); bVer.Margin = new Thickness(8, 0, 0, 0);
            bVer.Click += (s, e) => MostrarLog(caixaLog.Visibility != Visibility.Visible);
            pe.Children.Add(bCopiar); pe.Children.Add(bVer);
            painelRes.Children.Add(pe);
        }

        /// <summary>Três quadros lado a lado com o mesmo tamanho.</summary>
        class UniformGrid3
        {
            public readonly Grid Painel = new Grid();
            public Thickness Margin { set => Painel.Margin = value; }
            public void Add(UIElement e)
            {
                int n = Painel.Children.Count;
                if (n > 0) Painel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
                Painel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                Grid.SetColumn(e, Painel.ColumnDefinitions.Count - 1); Painel.Children.Add(e);
            }
        }

        static Border Numero(int n, string rotulo, Brush cor)
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = n.ToString(), FontSize = 22, FontWeight = FontWeights.SemiBold, Foreground = cor });
            sp.Children.Add(new TextBlock { Text = rotulo, FontSize = 12, Foreground = Texto2 });
            return new Border { Background = Branco, BorderBrush = Linha, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Padding = new Thickness(14, 10, 14, 10), Child = sp };
        }

        static FrameworkElement CaixaErro(string msg, string fazer, Thickness m)
        {
            var sp = new StackPanel { Margin = m };
            sp.Children.Add(new Border { Background = Cor("#FFF1F1"), CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 6, 10, 7), Margin = new Thickness(0, 5, 0, 0), Child = new TextBlock { Text = msg, Foreground = Cor("#B42318"), FontSize = 12, TextWrapping = TextWrapping.Wrap } });
            if (fazer != null)
            {
                var t = new TextBlock { FontSize = 12, Foreground = Texto, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
                t.Inlines.Add(new System.Windows.Documents.Run("O que fazer: ") { FontWeight = FontWeights.SemiBold });
                t.Inlines.Add(new System.Windows.Documents.Run(fazer));
                sp.Children.Add(t);
            }
            return sp;
        }

        FrameworkElement CartaoRotina(RRotina i)
        {
            var st = i.St;
            int pe = i.passos.Count(p => p.st == "er"), po = i.passos.Count(p => p.st == "ok");
            var vistas = i.passos.Where(p => p.vista != null).Select(p => p.vista).Distinct().Count();

            var cab = new DockPanel { Background = Brushes.Transparent, Cursor = System.Windows.Input.Cursors.Hand };
            var q = new TextBlock
            {
                Text = st == "er" ? "erro em " + pe + " de " + i.passos.Count : st == "pu" ? "pulada" : vistas > 0 ? Qtd(vistas, "vista", "vistas") : Qtd(po, "passo", "passos"),
                FontSize = 12, Foreground = st == "er" ? Alerta : Texto2, FontWeight = st == "er" ? FontWeights.SemiBold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(q, Dock.Right);
            var irRot = AlvoRotina(i);
            if (irRot != null)
            {
                var bIr = BotaoIr("Ver no Revit", irRot); bIr.Margin = new Thickness(0, 0, 10, 0);
                DockPanel.SetDock(bIr, Dock.Right); cab.Children.Add(bIr);
            }
            cab.Children.Add(q);
            var bola = new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(11), Background = st == "er" ? Alerta : st == "pu" ? Cinza : Verde, VerticalAlignment = VerticalAlignment.Center, Child = new TextBlock { Text = st == "er" ? "!" : st == "pu" ? "–" : "✓", Foreground = Branco, FontSize = 12, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            DockPanel.SetDock(bola, Dock.Left); cab.Children.Add(bola);
            var id = new TextBlock { Text = i.id, Foreground = Texto3, FontSize = 11.5, Width = 34, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(id, Dock.Left); cab.Children.Add(id);
            cab.Children.Add(new TextBlock { Text = i.titulo, FontSize = 14, FontWeight = FontWeights.Medium, Foreground = Texto, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 10, 0) });

            var passos = new StackPanel { Margin = new Thickness(46, 4, 0, 0), Visibility = st == "er" ? Visibility.Visible : Visibility.Collapsed };
            bool primeiro = true;
            foreach (var p in i.passos)
            {
                var b = new StackPanel { Margin = new Thickness(0, primeiro ? 0 : 4, 0, 4) };
                if (!primeiro) passos.Children.Add(new Border { Height = 1, Background = Cor("#F0F1F3") });
                primeiro = false;
                var l = new TextBlock { FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
                l.Inlines.Add(new System.Windows.Documents.Run(p.st == "ok" ? "Feito  " : p.st == "er" ? "Erro  " : "Pulado  ") { FontWeight = FontWeights.SemiBold, Foreground = p.st == "ok" ? Verde : p.st == "er" ? Alerta : Texto3 });
                l.Inlines.Add(new System.Windows.Documents.Run(p.script) { Foreground = Texto });
                if (p.vista != null) l.Inlines.Add(new System.Windows.Documents.Run("  ·  " + p.vista) { Foreground = Texto2 });
                var irPasso = AlvoPasso(p);
                if (irPasso != null)
                {
                    var linhaPasso = new DockPanel();
                    var bIr = BotaoIr(irPasso.Rotulo, irPasso); bIr.VerticalAlignment = VerticalAlignment.Top; bIr.Margin = new Thickness(8, 2, 0, 0);
                    DockPanel.SetDock(bIr, Dock.Right); linhaPasso.Children.Add(bIr); linhaPasso.Children.Add(l);
                    b.Children.Add(linhaPasso);
                }
                else b.Children.Add(l);
                if (p.det.Length > 0) b.Children.Add(Detalhes(p));
                if (p.st == "er") b.Children.Add(CaixaErro(p.msg, p.fazer, new Thickness(0)));
                else if (p.msg != null) b.Children.Add(new TextBlock { Text = p.msg, FontSize = 12, Foreground = Texto2, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) });
                passos.Children.Add(b);
            }
            if (i.passos.Count == 0) passos.Children.Add(new TextBlock { Text = "Nenhum passo registrado.", FontSize = 12, Foreground = Texto2 });
            cab.MouseLeftButtonUp += (s, e) => passos.Visibility = passos.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;

            var sp = new StackPanel(); sp.Children.Add(cab); sp.Children.Add(passos);
            return new Border { Background = Branco, BorderBrush = st == "er" ? Cor("#F3B7B9") : Linha, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Padding = new Thickness(14, 11, 14, 11), Margin = new Thickness(0, 3, 0, 3), Child = sp };
        }

        /// <summary>Primeira rotina com erro (para o Esquadrinho dizer o nome).</summary>
        string RotinaComErro() => resultado?.itens.FirstOrDefault(i => i.St == "er") is RRotina r ? r.id + " " + r.titulo : null;
    }
}
