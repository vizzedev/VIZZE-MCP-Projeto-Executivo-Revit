using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace VZExecutivo
{
    /// <summary>Conversa com o Esquadrinho no rodapé: ordens ("marcar cortes", "simular", "rua = Rua das Flores") e
    /// dúvidas ("o que faz a 1.5?", "o que falta?"). Entende as ordens aqui mesmo, sem internet; o que não entender
    /// vai para o Cerebro (IA), quando houver um configurado.</summary>
    public partial class Janela
    {
        TextBox entrada;
        Popup popConversa;
        StackPanel listaConversa;
        TextBlock linkConversa;
        readonly List<(bool eu, string texto)> conversa = new List<(bool, string)>();

        /// <summary>Opcional: responde o que as ordens locais não entendem (ex.: IA). Recebe a frase e o contexto da janela.</summary>
        public static Func<string, string, System.Threading.Tasks.Task<string>> Cerebro;

        FrameworkElement MontarChat()
        {
            var linha = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            linha.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            linha.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            linha.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            entrada = new TextBox { Style = (Style)Recursos()["TxBusca"], MinWidth = 260, ToolTip = "Ex.: marcar cortes · simular · rua = Rua das Flores · o que faz a 1.5? · ajuda" };
            entrada.Padding = new Thickness(0);
            var dica = new TextBlock { Text = "Fale com o Esquadrinho: dê uma ordem ou tire uma dúvida…", Foreground = Texto3, IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(40, 0, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            var balaoIc = new Path { Data = Geometry.Parse("M4 5.5h16v10H9l-4 3.5v-3.5H4z"), Stroke = Texto2, StrokeThickness = 1.5, StrokeLineJoin = PenLineJoin.Round, Width = 24, Height = 24, IsHitTestVisible = false };
            var ic = new Viewbox { Width = 16, Height = 16, Child = new Canvas { Width = 24, Height = 24, Children = { balaoIc } }, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(14, 0, 0, 0), IsHitTestVisible = false };
            entrada.TextChanged += (s, e) => dica.Visibility = entrada.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            entrada.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) { Enviar(); e.Handled = true; }
                else if (e.Key == Key.Up && entrada.Text.Length == 0) { var ult = conversa.LastOrDefault(c => c.eu); if (ult.texto != null) { entrada.Text = ult.texto; entrada.CaretIndex = entrada.Text.Length; } }
            };
            var caixa = new Grid(); caixa.Children.Add(entrada); caixa.Children.Add(ic); caixa.Children.Add(dica);
            linha.Children.Add(caixa);
            var bEnviar = new Button { Style = (Style)Recursos()["BtP"], Content = "Enviar", MinWidth = 0, Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(0), ToolTip = "Enviar (Enter)" };
            bEnviar.Click += (s, e) => Enviar();
            Grid.SetColumn(bEnviar, 1); linha.Children.Add(bEnviar);
            linkConversa = new TextBlock { Text = "Conversa", Foreground = Texto2, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
            var bHist = new Button { Style = (Style)Recursos()["Lk"], Content = linkConversa, Margin = new Thickness(4, 0, 0, 0), ToolTip = "Mostra a conversa com o Esquadrinho" };
            bHist.Click += (s, e) => { if (conversa.Count > 0) popConversa.IsOpen = !popConversa.IsOpen; };
            Grid.SetColumn(bHist, 2); linha.Children.Add(bHist);

            // histórico: abre acima do balão
            listaConversa = new StackPanel();
            var sv = new ScrollViewer { Content = listaConversa, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = 280 };
            popConversa = new Popup
            {
                PlacementTarget = linha, Placement = PlacementMode.Top, AllowsTransparency = true, StaysOpen = false, VerticalOffset = -70,
                Child = new Border
                {
                    Width = 460, Background = Branco, BorderBrush = Texto, BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(16), Padding = new Thickness(12, 10, 8, 10), Margin = new Thickness(6),
                    Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, BlurRadius = 18, ShadowDepth = 4, Opacity = 0.18 }, Child = sv
                }
            };
            popConversa.Opened += (s, e) => sv.ScrollToEnd();
            return linha;
        }

        void Registrar(bool eu, string texto)
        {
            conversa.Add((eu, texto));
            var t = new TextBlock { Text = texto, TextWrapping = TextWrapping.Wrap, Foreground = eu ? Branco : Texto, FontSize = 12.5 };
            listaConversa.Children.Add(new Border
            {
                Background = eu ? Texto : Cor("#F1F2F4"), CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 6, 10, 7), Margin = new Thickness(eu ? 60 : 0, 3, eu ? 0 : 60, 3),
                HorizontalAlignment = eu ? HorizontalAlignment.Right : HorizontalAlignment.Left, Child = t
            });
            linkConversa.Text = "Conversa (" + conversa.Count(c => c.eu) + ")";
            if (popConversa.IsOpen && popConversa.Child is Border b && b.Child is ScrollViewer sv) sv.ScrollToEnd();
        }

        void Responder(string texto)
        {
            Registrar(false, texto);
            Comentar(texto, 20, -1);
        }

        async void Enviar()
        {
            var frase = (entrada.Text ?? "").Trim();
            if (frase.Length == 0) return;
            entrada.Text = "";
            Registrar(true, frase);
            string r;
            try { r = Entender(frase); }
            catch (Exception ex) { r = "Ih! Deu erro ao fazer isso: " + ex.Message; }
            if (r != null) { Responder(r); return; }
            if (Cerebro == null) { Responder("Ainda não entendi essa. Tente \"ajuda\" para ver o que eu sei fazer."); return; }
            Comentar("Hmm, deixa eu pensar…", 30, -1);
            esquadro.Estado("rodando");
            try { Responder(await Cerebro(frase, Contexto()) ?? "Não consegui uma resposta agora."); }
            catch (Exception ex) { Responder("Não consegui pensar nisso agora (" + ex.Message + ")."); }
            finally { esquadro.Estado(faltamDados > 0 ? "faltando" : "ocioso"); }
        }

        /// <summary>Resumo da janela para quem responde (disciplinas, rotinas marcadas, dados que faltam).</summary>
        string Contexto()
        {
            var esc = Escolhidos();
            var vals = Valores();
            var falt = esc.SelectMany(i => i.campos ?? new List<string>()).Distinct().Where(k => string.IsNullOrWhiteSpace(vals.TryGetValue(k, out var v) ? v : "")).ToList();
            return "Projeto: " + uidoc.Document.Title + "\nDisciplina aberta: " + (ativo != null ? Frase(ativo.menu.titulo) : "-")
                + "\nRotinas marcadas: " + (esc.Count == 0 ? "nenhuma" : string.Join("; ", esc.Select(i => i.id + " " + i.titulo)))
                + "\nDados que faltam: " + (falt.Count == 0 ? "nenhum" : string.Join("; ", falt.Select(k => cat.CampoPorChave(k)?.rotulo ?? k)))
                + "\nMenu:\n" + string.Join("\n", cat.menus.Select(m => "- " + Frase(m.titulo) + " (" + m.id + "): " + string.Join("; ", m.itens.Select(i => i.id + " " + i.titulo))));
        }

        // ---------- ordens e dúvidas que o Esquadrinho entende sozinho ----------

        static bool Tem(string m, params string[] radicais) => radicais.Any(r => Regex.IsMatch(m, @"(^|[^a-z0-9])" + Regex.Escape(r)));

        /// <summary>Disciplina citada na frase (pelo id ou por palavras do nome: "cortes", "elétrica", "paginação"…).</summary>
        Grupo DisciplinaCitada(string m)
        {
            Grupo melhor = null; int pontos = 0;
            foreach (var g in grupos)
            {
                int p = Tem(m, Normalizar(g.menu.id)) ? 3 : 0;
                foreach (var w in Normalizar(g.menu.titulo).Split(new[] { ' ', '(', ')', ',', '-' }, StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length >= 4))
                    if (Tem(m, w.Length > 6 ? w.Substring(0, 6) : w.Substring(0, Math.Min(w.Length, 5)))) p++;
                if (p > pontos) { pontos = p; melhor = g; }
            }
            return melhor;
        }

        List<LinhaRotina> RotinasCitadas(string m) =>
            Regex.Matches(m, @"\b\d+\.\d+\b").Cast<Match>().Select(x => x.Value).Distinct()
                .SelectMany(id => grupos.SelectMany(g => g.linhas).Where(l => l.item.id == id)).ToList();

        void Marcar(IEnumerable<LinhaRotina> linhas, bool marcar)
        {
            sincronizando = true;
            foreach (var l in linhas) if (l.cb.IsEnabled) l.cb.IsChecked = marcar;
            sincronizando = false;
            foreach (var g in grupos) Sincronizar(g);
            Atualizar();
        }

        static string Contar(int n, string um, string varios) => n == 1 ? "1 " + um : n + " " + varios;

        string Ajuda() => "Eu sei: marcar ou desmarcar (\"marcar cortes\", \"marcar 1.3 e 1.5\", \"limpar\"), abrir uma disciplina (\"abrir fachadas\"), "
            + "preencher dado (\"rua = Rua das Flores\"), \"o que falta?\", \"simular\", \"aplicar\", \"buscar recuo\", \"o que faz a 1.5?\", \"o que deu errado?\", \"retrair menu\", \"recolher\" e \"comentar tudo\" / \"só o importante\" / \"silencioso\".";

        /// <summary>Entende a frase e faz o que foi pedido. Devolve a resposta, ou null se não entendeu.</summary>
        string Entender(string frase)
        {
            var m = Normalizar(frase).Trim().TrimEnd('?', '!', '.');
            var rotinas = RotinasCitadas(m);
            var disc = DisciplinaCitada(m);

            if (Regex.IsMatch(m, @"^(oi|ola|bom dia|boa tarde|boa noite|e ai|opa)\b")) return "Oi! Pode mandar uma ordem ou uma dúvida. Se quiser, diga \"ajuda\".";
            if (Tem(m, "comentar tudo", "comenta tudo", "comente tudo", "fala mais", "fale mais", "falar mais", "narra tudo")) return TrocarModoFala("tudo");
            if (Tem(m, "so o importante", "so importante", "fala menos", "fale menos", "falar menos", "modo normal")) return TrocarModoFala("importante");
            if (Tem(m, "silencio", "silencioso", "fica quieto", "fique quieto", "cala a boca", "nao fala", "nao comenta")) return TrocarModoFala("silencioso");
            if (Tem(m, "modo de fala", "quanto voce fala", "como voce fala")) return "Agora estou no modo \"" + NomeModo(ModoFala) + "\". Diga \"comentar tudo\", \"só o importante\" ou \"silencioso\" (ou clique em mim com o botão direito).";
            if (Tem(m, "ajuda", "comandos", "o que voce faz", "o que voce sabe", "como funciona")) return Ajuda();
            if (Tem(m, "obrigad", "valeu")) return "Por nada! Tô no esquadro aqui.";

            // preencher dado: "rua = Rua X", "número: 123", "preencher lote com 12"
            var pm = Regex.Match(frase, @"^\s*(?:preench\w*\s+(?:o\s+|a\s+)?)?(.+?)\s*(?:=|:|\scom\s)\s*(.+)$", RegexOptions.IgnoreCase);
            if (pm.Success)
            {
                var campo = CampoCitado(Normalizar(pm.Groups[1].Value));
                if (campo != null && caixasCampos.TryGetValue(campo.chave, out var tb))
                {
                    tb.Text = pm.Groups[2].Value.Trim();
                    MostrarDados(true);
                    return "Anotei: " + campo.rotulo + " = " + tb.Text + "." + (faltamDados > 0 ? " Ainda " + (faltamDados == 1 ? "falta 1 dado." : "faltam " + faltamDados + " dados.") : "");
                }
            }

            if (Tem(m, "desfaz", "ctrl+z", "ctrl z", "voltar atras")) return "Tudo que eu aplico vira uma ação só no Revit (\"Skill: rotinas do menu\"): um Ctrl+Z desfaz tudo. Eu não salvo o projeto.";
            if (Tem(m, "o que falta", "falta algum", "faltam", "falta o que", "esta faltando"))
            {
                var vals = Valores();
                var falt = Escolhidos().SelectMany(i => i.campos ?? new List<string>()).Distinct().Where(k => string.IsNullOrWhiteSpace(vals.TryGetValue(k, out var v) ? v : "")).ToList();
                if (Escolhidos().Count == 0) return "Nenhuma rotina marcada ainda. Marque algumas e eu digo o que falta.";
                if (falt.Count == 0) return "Nada falta! Os dados das rotinas marcadas estão completos.";
                MostrarDados(true);
                return "Falta" + (falt.Count > 1 ? "m" : "") + ": " + string.Join(", ", falt.Select(k => cat.CampoPorChave(k)?.rotulo ?? k)) + ". Abri o painel de dados.";
            }

            // dúvidas sobre rotina ou disciplina
            if (Tem(m, "o que faz", "o que e", "para que serve", "pra que serve", "explica", "como e"))
            {
                if (rotinas.Count > 0)
                    return string.Join(" ", rotinas.Select(l =>
                    {
                        Dividir(l.item.titulo, out var p, out var d);
                        var pede = (l.item.campos ?? new List<string>()).Select(k => cat.CampoPorChave(k)?.rotulo ?? k).ToList();
                        return l.item.id + " " + Frase(p) + ": " + (l.item.descricao ?? (d != null ? Frase(d) : "ainda não tenho a descrição detalhada dela")) + "." + (pede.Count > 0 ? " Pede: " + string.Join(", ", pede) + "." : "") + (l.item.emBreve ? " (em breve)" : "");
                    }));
                if (Tem(m, "simul")) return "Simular mostra no relatório o que eu faria, sem mexer no modelo. Aplicar faz de verdade, numa ação só (Ctrl+Z desfaz).";
                if (disc != null) { Ativar(disc); return Frase(disc.menu.titulo) + ": " + (disc.menu.descricao ?? "") + " " + (disc.linhas.Count == 0 ? "Ainda não tem rotinas." : "Tem " + Contar(disc.linhas.Count, "rotina", "rotinas") + "."); }
            }

            if (Tem(m, "limpar", "desmarcar tudo", "desmarca tudo", "desmarcar todas", "zerar")) { MarcarTodos(false); return "Desmarquei tudo."; }
            if (Tem(m, "desmarc", "tirar", "tira"))
            {
                var alvo = rotinas.Count > 0 ? rotinas : disc?.linhas;
                if (alvo == null) return "Desmarco o quê? Diga a disciplina ou o número, ex.: \"desmarcar 1.3\".";
                Marcar(alvo, false);
                return "Desmarquei " + (rotinas.Count > 0 ? string.Join(", ", rotinas.Select(l => l.item.id)) : Frase(disc.menu.titulo)) + ". " + Contar(marcadas, "rotina marcada", "rotinas marcadas") + " no total.";
            }
            if (Tem(m, "marc", "selecion", "escolh", "inclu", "quero", "adiciona"))
            {
                if (Tem(m, "tudo", "todas") && disc == null && rotinas.Count == 0) { MarcarTodos(true); return "Marquei todas as rotinas disponíveis (" + marcadas + ")."; }
                var alvo = rotinas.Count > 0 ? rotinas : disc?.linhas;
                if (alvo == null) return "Marco o quê? Diga a disciplina ou o número, ex.: \"marcar cortes\" ou \"marcar 1.3\".";
                if (alvo.Count == 0) return Frase(disc.menu.titulo) + " ainda não tem rotinas para marcar.";
                Marcar(alvo, true);
                if (rotinas.Count == 0) Ativar(disc); else Ativar(grupos.First(g => g.linhas.Contains(rotinas[0])));
                return "Marquei " + (rotinas.Count > 0 ? string.Join(", ", rotinas.Select(l => l.item.id)) : Contar(alvo.Count(l => l.cb.IsEnabled), "rotina", "rotinas") + " de " + Frase(disc.menu.titulo)) + ". "
                    + Contar(marcadas, "rotina marcada", "rotinas marcadas") + (faltamDados > 0 ? ", " + (faltamDados == 1 ? "falta 1 dado." : "faltam " + faltamDados + " dados.") : ", dados completos.");
            }
            if (Tem(m, "simul")) { Dispatcher.BeginInvoke(new Action(() => Rodar(true))); return marcadas == 0 ? "Marque pelo menos uma rotina que eu simulo." : "Simulando " + Contar(marcadas, "rotina", "rotinas") + "…"; }
            if (Tem(m, "aplic", "rodar", "roda ", "executa", "manda ver", "pode fazer")) { Dispatcher.BeginInvoke(new Action(() => Rodar(false))); return marcadas == 0 ? "Marque pelo menos uma rotina que eu aplico." : "Vou aplicar " + Contar(marcadas, "rotina", "rotinas") + ". Confirma na janelinha?"; }
            var bm = Regex.Match(m, @"^(?:buscar|busca|procurar|procura|achar|acha)\s+(.+)$");
            if (bm.Success) { busca.Text = bm.Groups[1].Value; return "Procurei \"" + bm.Groups[1].Value + "\" em todas as disciplinas."; }
            if (Tem(m, "retrair", "encolher menu", "fechar menu", "so icones")) { mini = true; AplicarMini(); return "Menu lateral retraído. Diga \"abrir menu\" para voltar."; }
            if (Tem(m, "abrir menu", "expandir menu", "mostrar menu")) { mini = false; AplicarMini(); return "Menu lateral aberto."; }
            if (Tem(m, "fechar dados", "esconder dados")) { MostrarDados(false); return "Recolhi os dados do projeto."; }
            if (Tem(m, "dados")) { MostrarDados(true); return "Abri os dados do projeto." + (faltamDados > 0 ? " " + (faltamDados == 1 ? "Falta 1." : "Faltam " + faltamDados + ".") : ""); }
            if (Tem(m, "recolh", "minimiz", "esconde")) { Dispatcher.BeginInvoke(new Action(Recolher)); return "Vou para o cantinho. Clique em mim para voltar."; }
            if (Tem(m, "deu errado", "falhou", "qual erro", "que erro", "por que erro", "deu erro"))
            {
                if (resultado == null) return "Ainda não rodei nada nesta janela.";
                var comErro = resultado.itens.Where(i => i.St == "er").ToList();
                MostrarResultado(true);
                if (comErro.Count == 0 && resultado.falhaGeral == null) return "Nada deu errado na última vez. Tudo no esquadro!";
                if (resultado.falhaGeral != null) return "Deu erro antes das rotinas: " + resultado.falhaGeral;
                var p0 = comErro[0].passos.First(x => x.st == "er");
                return comErro[0].id + " " + comErro[0].titulo + ": " + p0.msg + (p0.fazer != null ? " " + p0.fazer : "") + (comErro.Count > 1 ? " (e mais " + (comErro.Count - 1) + " com erro no relatório)" : "");
            }
            if (Tem(m, "relatorio", "log")) { if (resultado != null) { MostrarResultado(true); return "Abri o relatório da última execução."; } MostrarLog(true); return "Abri o relatório."; }
            if (disc != null && (Tem(m, "abr", "mostr", "ver", "ir", "vai") || Normalizar(disc.menu.titulo).StartsWith(m) || m.Split(' ').Length <= 3))
            {
                Ativar(disc);
                return Frase(disc.menu.titulo) + (disc.linhas.Count == 0 ? " ainda não tem rotinas." : ": " + Contar(disc.linhas.Count, "rotina", "rotinas") + ". Diga \"marcar " + Normalizar(disc.menu.titulo).Split(' ')[0] + "\" para marcar todas.");
            }
            return null;
        }

        /// <summary>Campo dos dados do projeto citado ("rua", "número", "recuo frontal"…), pelo rótulo ou pela chave.</summary>
        Campo CampoCitado(string m)
        {
            m = Regex.Replace(m.Trim(), @"\bfrontal\b", "frente");
            if (m.Length < 2) return null;
            var palavras = m.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length >= 3).ToList();
            Campo melhor = null; double nota = 0;
            foreach (var c in cat.campos)
            {
                var r = Normalizar(c.rotulo); var k = Normalizar(c.chave).Replace('_', ' ');
                double n = r == m || k == m ? 10 : r.StartsWith(m) ? 6 : 0;
                n += palavras.Count(w => Tem(r, w) || Tem(k, w));
                n -= r.Split(' ').Length * 0.05;   // empate: o rótulo mais curto
                if (n > nota) { nota = n; melhor = c; }
            }
            return nota >= 0.9 ? melhor : null;
        }
    }
}
