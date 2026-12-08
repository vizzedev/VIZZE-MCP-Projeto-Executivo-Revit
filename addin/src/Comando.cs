using System;
using System.Windows.Interop;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace VZExecutivo
{
    /// <summary>Botão "Rotinas do executivo": abre a janela não-modal (ou traz de volta a que já está aberta/recolhida).</summary>
    [Transaction(TransactionMode.Manual)]
    public class Comando : IExternalCommand
    {
        public Result Execute(ExternalCommandData data, ref string mensagem, ElementSet elementos)
        {
            var uidoc = data.Application.ActiveUIDocument;
            if (uidoc == null || uidoc.Document.IsFamilyDocument)
            {
                TaskDialog.Show(App.Aba, "Abra um projeto (.rvt) antes de usar as rotinas.");
                return Result.Cancelled;
            }
            // a janela é não-modal: se já está aberta (ou recolhida no ícone), só traz de volta
            if (Janela.Aberta != null)
            {
                if (Janela.Aberta.DocumentoValido(uidoc.Document)) { Janela.Aberta.Expandir(); return Result.Succeeded; }
                Janela.Aberta.Close();   // outro projeto: abre de novo para o projeto ativo
            }
            try
            {
                var aviso = Atualizador.AtualizarRotinas(6);   // rotinas novas valem na hora (sem internet: usa a cópia local)
                var catalogo = Catalogo.Carregar(out var origem);
                var pedido = new Pedido();
                var evento = ExternalEvent.Create(pedido);     // as rotinas rodam por aqui (a janela não segura o Revit)
                var dono = data.Application.MainWindowHandle;
                var janela = new Janela(uidoc, catalogo, origem, evento, pedido, dono);
                if (aviso != null) janela.Loaded += (s, e) => janela.Avisar(aviso);
                new WindowInteropHelper(janela) { Owner = dono };
                janela.Show();
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                mensagem = ex.Message;
                TaskDialog.Show(App.Aba, "Não foi possível abrir as rotinas:\n" + ex.Message);
                return Result.Failed;
            }
        }
    }

    /// <summary>
    /// Ponto de entrada para o Claude (MCP): roda itens do menu pelo id, com os mesmos scripts e campos da janela.
    /// Uso via reflexão: VZExecutivo.Api.Executar(document, "2.1;3.2", "{\"cardeal\":\"N\"}", false)
    /// </summary>
    public static class Api
    {
        public static string Executar(Document doc, string ids, string camposJson, bool simular)
        {
            var catalogo = Catalogo.Carregar(out _);
            var campos = Dados.Ler(doc, catalogo);
            if (!string.IsNullOrWhiteSpace(camposJson))
            {
                var extra = System.Text.Json.JsonSerializer.Deserialize<System.Collections.Generic.Dictionary<string, string>>(camposJson);
                foreach (var kv in extra) campos[kv.Key] = kv.Value;
            }
            var itens = catalogo.ItensPorIds(ids);
            var faltam = catalogo.CamposFaltando(itens, campos);
            if (faltam.Count > 0) return "FALTAM DADOS: " + string.Join(", ", faltam);
            if (!simular) Dados.Gravar(doc, catalogo, campos);
            return Executor.Executar(doc, catalogo, itens, campos, simular, null);
        }
    }
}
