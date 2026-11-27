using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Autodesk.Revit.DB;

namespace VZExecutivo
{
    /// <summary>
    /// Dados da janela ↔ &lt;projeto&gt;.skill.json (o mesmo arquivo de estado que a skill usa).
    /// Cada campo do menu.json aponta para um caminho no JSON (ex.: "questionario.situacao.rua_frente").
    /// </summary>
    public static class Dados
    {
        public static string CaminhoJson(Document doc)
        {
            if (string.IsNullOrEmpty(doc.PathName)) return null;
            var rvt = Regex.Replace(doc.PathName, @"\.\d{4}\.rvt$", ".rvt", RegexOptions.IgnoreCase);   // backup .000N → principal
            return Path.ChangeExtension(rvt, ".skill.json");
        }

        static JsonNode Abrir(Document doc)
        {
            var f = CaminhoJson(doc);
            if (f == null || !File.Exists(f)) return new JsonObject();
            try { return JsonNode.Parse(File.ReadAllText(f)) ?? new JsonObject(); } catch { return new JsonObject(); }
        }

        static JsonNode No(JsonNode raiz, string caminho)
        {
            JsonNode n = raiz;
            foreach (var parte in caminho.Split('.')) { if (n is JsonObject o && o.TryGetPropertyValue(parte, out var f)) n = f; else return null; }
            return n;
        }

        public static Dictionary<string, string> Ler(Document doc, Catalogo cat)
        {
            var raiz = Abrir(doc);
            var r = new Dictionary<string, string>();
            foreach (var c in cat.campos)
            {
                var n = string.IsNullOrEmpty(c.json) ? null : No(raiz, c.json);
                string v = null;
                if (n is JsonValue jv) v = jv.TryGetValue<string>(out var s) ? s : jv.ToJsonString();
                if (v == null && c.chave.StartsWith("num_folha_") && !string.IsNullOrEmpty(c.exemplo)) v = c.exemplo;   // nº de folha: sugestão
                r[c.chave] = v ?? "";
            }
            return r;
        }

        public static string Gravar(Document doc, Catalogo cat, Dictionary<string, string> valores)
        {
            var f = CaminhoJson(doc);
            if (f == null) return "projeto ainda não salvo: dados não gravados";
            var raiz = Abrir(doc) as JsonObject ?? new JsonObject();
            foreach (var c in cat.campos)
            {
                if (string.IsNullOrEmpty(c.json) || !valores.TryGetValue(c.chave, out var v) || string.IsNullOrWhiteSpace(v)) continue;
                var partes = c.json.Split('.');
                JsonObject o = raiz;
                for (int i = 0; i < partes.Length - 1; i++)
                {
                    if (!(o[partes[i]] is JsonObject filho)) { filho = new JsonObject(); o[partes[i]] = filho; }
                    o = filho;
                }
                var chave = partes[partes.Length - 1];
                bool eraNumero = o[chave] is JsonValue jv && jv.GetValueKind() == JsonValueKind.Number;
                if (eraNumero && double.TryParse(v.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) o[chave] = d;
                else o[chave] = v.Trim();
            }
            File.WriteAllText(f, raiz.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
            return "dados gravados em " + Path.GetFileName(f);
        }
    }
}
