using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Autodesk.Revit.DB;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace VZExecutivo
{
    /// <summary>
    /// Compila e roda os scripts .cs da skill no MESMO formato do MCP do Revit:
    /// o arquivo é o corpo de  public static object Execute(Document document, object[] parameters).
    /// Tudo o que os itens escolhidos fazem fica num grupo de transações "Skill: rotinas do menu" (um Ctrl+Z desfaz tudo).
    /// </summary>
    public static class Executor
    {
        static readonly Dictionary<string, Tuple<DateTime, MethodInfo>> cache = new Dictionary<string, Tuple<DateTime, MethodInfo>>();

        const string Cabecalho = "using System;\nusing System.Linq;\nusing Autodesk.Revit.DB;\nusing Autodesk.Revit.UI;\nusing System.Collections.Generic;\n" +
                                 "namespace AIGeneratedCode { public class CodeExecutor { public static object Execute(Document document, object[] parameters) {\n";
        const string Rodape = "\n} } }";

        public static MethodInfo Compilar(string arquivo)
        {
            var quando = File.GetLastWriteTimeUtc(arquivo);
            if (cache.TryGetValue(arquivo, out var c) && c.Item1 == quando) return c.Item2;
            var codigo = Cabecalho + File.ReadAllText(arquivo) + Rodape;
            var arvore = CSharpSyntaxTree.ParseText(codigo, new CSharpParseOptions(LanguageVersion.Latest));
            var refs = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location))
                .GroupBy(a => a.GetName().Name).Select(g => g.First())
                .Select(a => (MetadataReference)MetadataReference.CreateFromFile(a.Location)).ToList();
            var comp = CSharpCompilation.Create("VZScript_" + Path.GetFileNameWithoutExtension(arquivo).Replace(" ", "_") + "_" + Guid.NewGuid().ToString("N").Substring(0, 8),
                new[] { arvore }, refs,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, optimizationLevel: OptimizationLevel.Release, allowUnsafe: true));
            using var ms = new MemoryStream();
            var r = comp.Emit(ms);
            if (!r.Success)
            {
                var erros = r.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Take(5)
                    .Select(d => "linha " + (d.Location.GetLineSpan().StartLinePosition.Line - 5) + ": " + d.GetMessage());
                throw new Exception("erro de compilação em " + Path.GetFileName(arquivo) + "\n  " + string.Join("\n  ", erros));
            }
            var asm = Assembly.Load(ms.ToArray());
            var m = asm.GetType("AIGeneratedCode.CodeExecutor").GetMethod("Execute");
            cache[arquivo] = Tuple.Create(quando, m);
            return m;
        }

        static string Sem(string s) => new string((s ?? "").Normalize(NormalizationForm.FormD)
            .Where(ch => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray()).ToUpperInvariant();

        /// <summary>Filtro de vistas: "A|B" qualquer um; "!C" exclui; "^D" começa com. Sem acento e sem diferença de caixa.</summary>
        public static List<string> Vistas(Document doc, string filtro)
        {
            var termos = filtro.Split('!');
            var incl = termos[0].Split('|').Select(Sem).Where(t => t != "").ToList();
            var excl = termos.Skip(1).Select(Sem).Where(t => t != "").ToList();
            Func<string, string, bool> Bate = (nome, t) => t.StartsWith("^") ? nome.StartsWith(t.Substring(1)) : nome.Contains(t);
            return new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>()
                .Where(v => !v.IsTemplate && v.ViewType != ViewType.Legend && v.ViewType != ViewType.Schedule && v.ViewType != ViewType.DrawingSheet
                            && v.ViewType != ViewType.ProjectBrowser && v.ViewType != ViewType.SystemBrowser && v.ViewType != ViewType.Internal)
                .Where(v => { var n = Sem(v.Name); return incl.Any(t => Bate(n, t)) && !excl.Any(t => Bate(n, t)); })
                .Select(v => v.Name).Distinct().OrderBy(n => n).ToList();
        }

        /// <summary>Troca os tokens; devolve null se um {vistas:…} não achar nenhuma vista (a execução é pulada).</summary>
        static string Expandir(Document doc, string p, Dictionary<string, string> campos, string vista)
        {
            if (p == null) return "";
            p = Regex.Replace(p, @"\{campo:([^}]+)\}", m => campos.TryGetValue(m.Groups[1].Value, out var v) ? (v ?? "").Trim() : "");
            if (vista != null) p = p.Replace("{vista}", vista);
            bool vazio = false;
            p = Regex.Replace(p, @"\{vistas:([^}]+)\}", m => { var l = Vistas(doc, m.Groups[1].Value); if (l.Count == 0) vazio = true; return string.Join(";", l); });
            return vazio ? null : p;
        }

        /// <summary>Marcador das referências do passo, só para o relatório visual (não entra no texto do log):
        /// "   ⌖ criados:1,2,3" ou "   ⌖ alterados:4,5". Os criados têm preferência; sem nenhum, vão os alterados.</summary>
        public const string Marcador = "   ⌖ ";
        static void Referencias(Action<string> progresso, List<ElementId> criados, List<ElementId> alterados)
        {
            if (progresso == null) return;
            var novos = new HashSet<ElementId>(criados);
            var lista = novos.Count > 0 ? novos.ToList() : alterados.Distinct().ToList();
            if (lista.Count == 0) return;
            progresso(Marcador + (novos.Count > 0 ? "criados:" : "alterados:") + string.Join(",", lista.Take(2000).Select(i => i.Value)));
        }

        public static string Executar(Document doc, Catalogo cat, List<Item> itens, Dictionary<string, string> campos, bool simular, Action<string> progresso)
        {
            var log = new StringBuilder();
            Action<string> L = s => { log.AppendLine(s); progresso?.Invoke(s); };
            EventHandler<Autodesk.Revit.DB.Events.FailuresProcessingEventArgs> avisos = (s, e) => e.GetFailuresAccessor().DeleteAllWarnings();
            doc.Application.FailuresProcessing += avisos;
            // o que cada script criou ou alterou: vai para o relatório (clicar leva a tela até o item)
            var criados = new List<ElementId>(); var alterados = new List<ElementId>();
            EventHandler<Autodesk.Revit.DB.Events.DocumentChangedEventArgs> mudou = (s, e) =>
            {
                try { if (!e.GetDocument().Equals(doc)) return; criados.AddRange(e.GetAddedElementIds()); alterados.AddRange(e.GetModifiedElementIds()); } catch { }
            };
            doc.Application.DocumentChanged += mudou;
            var tg = new TransactionGroup(doc, simular ? "Skill: simulação do menu" : "Skill: rotinas do menu");
            tg.Start();
            int ok = 0, falhas = 0;
            try
            {
                foreach (var item in itens)
                {
                    L("▶ " + item.id + " " + item.titulo);
                    foreach (var ex in item.execucoes)
                    {
                        var arq = cat.AcharScript(ex.script);
                        if (arq == null) { L("   ✗ script não encontrado: " + ex.script); falhas++; continue; }
                        MethodInfo m;
                        try { m = Compilar(arq); } catch (Exception e) { L("   ✗ " + e.Message); falhas++; continue; }
                        var alvos = string.IsNullOrEmpty(ex.porVista) ? new List<string> { null } : Vistas(doc, ex.porVista);
                        if (alvos.Count == 0) { L("   – nenhuma vista para \"" + ex.porVista + "\": pulado"); continue; }
                        foreach (var vista in alvos)
                        {
                            var pars = ex.parametros.Select(p => Expandir(doc, p, campos, vista)).ToList();
                            if (pars.Any(p => p == null)) { L("   – " + ex.script + ": nenhuma vista do filtro no projeto, pulado"); continue; }
                            criados.Clear(); alterados.Clear();
                            try
                            {
                                var res = m.Invoke(null, new object[] { doc, pars.Cast<object>().ToArray() });
                                var txt = (res?.ToString() ?? "").Trim();
                                L("   ✓ " + ex.script + (vista != null ? " [" + vista + "]" : ""));
                                foreach (var linha in txt.Split('\n').Where(x => x.Trim() != "").Take(25)) L("      " + linha.TrimEnd());
                                if (txt.StartsWith("ERRO")) falhas++; else ok++;
                            }
                            catch (TargetInvocationException tie) { L("   ✗ " + ex.script + (vista != null ? " [" + vista + "]" : "") + ": " + (tie.InnerException?.Message ?? tie.Message)); falhas++; }
                            catch (Exception e) { L("   ✗ " + ex.script + ": " + e.Message); falhas++; }
                            Referencias(progresso, criados, alterados);
                        }
                    }
                }
            }
            finally
            {
                if (simular) { if (tg.HasStarted()) tg.RollBack(); L("— SIMULAÇÃO: nada foi gravado."); }
                else if (tg.HasStarted()) tg.Assimilate();
                doc.Application.FailuresProcessing -= avisos;
                doc.Application.DocumentChanged -= mudou;
            }
            L("Concluído: " + ok + " execução(ões) ok, " + falhas + " com erro." + (simular ? "" : " Ctrl+Z desfaz tudo. O projeto não foi salvo."));
            return log.ToString();
        }
    }
}
