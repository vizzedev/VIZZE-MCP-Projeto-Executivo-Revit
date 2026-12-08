using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace VZExecutivo
{
    public class Campo
    {
        public string chave { get; set; }
        public string rotulo { get; set; }
        public string json { get; set; }
        public string exemplo { get; set; }
        /// <summary>Opcional: seção da coluna "Dados do projeto" (ex.: "Recuos"). Sem grupo, o campo fica em "Outros".</summary>
        public string grupo { get; set; }
    }

    public class Execucao
    {
        public string script { get; set; }
        public string porVista { get; set; }
        public List<string> parametros { get; set; } = new List<string>();
    }

    public class Item
    {
        public string id { get; set; }
        public string titulo { get; set; }
        public bool emBreve { get; set; }
        /// <summary>Opcional: subtítulo dentro do grupo (ex.: "Folhas gerais"). Só muda o visual, não a ordem de execução.</summary>
        public string secao { get; set; }
        /// <summary>Opcional: linha de detalhe abaixo do título. Sem ela, o texto entre parênteses no fim do título vira o detalhe.</summary>
        public string descricao { get; set; }
        public List<string> campos { get; set; } = new List<string>();
        public List<Execucao> execucoes { get; set; } = new List<Execucao>();
    }

    public class Menu
    {
        public string id { get; set; }
        public string titulo { get; set; }
        /// <summary>Opcional: etapa maior que agrupa menus na navegação lateral (ex.: "Anotação das plantas").</summary>
        public string fase { get; set; }
        /// <summary>Opcional: ícone da etapa (planta, implantacao, executivo, cobertura, corte, eletrica, folhas, conferencia).</summary>
        public string icone { get; set; }
        /// <summary>Opcional: frase curta abaixo do título do grupo.</summary>
        public string descricao { get; set; }
        public List<Item> itens { get; set; } = new List<Item>();
    }

    /// <summary>menu.json: itens do menu ligados aos scripts da skill, e os campos de dados da janela.</summary>
    public class Catalogo
    {
        public string versao { get; set; }
        public List<Campo> campos { get; set; } = new List<Campo>();
        public List<Menu> menus { get; set; } = new List<Menu>();

        /// <summary>Pastas onde procurar os scripts: skill\scripts da pasta-base e scripts\ ao lado da DLL.</summary>
        public List<string> PastasScripts { get; } = new List<string>();

        public static string PastaDll => Path.GetDirectoryName(typeof(Catalogo).Assembly.Location);

        public static string PastaBase()
        {
            try
            {
                var cfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SkillExecutivoRevit", "config.json");
                if (!File.Exists(cfg)) return null;
                using var j = JsonDocument.Parse(File.ReadAllText(cfg));
                if (j.RootElement.TryGetProperty("pastaBase", out var p)) { var s = p.GetString(); return Directory.Exists(s) ? s : null; }
            }
            catch { }
            return null;
        }

        /// <summary>Lê o menu.json da pasta-base (addin\menu.json) ou, se não houver, o que vem com a DLL.</summary>
        public static Catalogo Carregar(out string origem)
        {
            var baseDir = Atualizador.Desenvolvimento ? PastaBase() : null;   // instalado pelo instalador: rotinas do GitHub
            var candidatos = new List<string>();
            if (baseDir != null) candidatos.Add(Path.Combine(baseDir, "addin", "menu.json"));   // computador de desenvolvimento
            candidatos.Add(Path.Combine(Atualizador.PastaRotinas, "menu.json"));                // usuários: rotinas baixadas do GitHub
            candidatos.Add(Path.Combine(PastaDll, "menu.json"));                                // cópia que vem com o suplemento
            origem = candidatos.FirstOrDefault(File.Exists);
            if (origem == null) throw new FileNotFoundException("menu.json não encontrado (pasta-base\\addin ou pasta do suplemento).");
            var opc = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
            var cat = JsonSerializer.Deserialize<Catalogo>(File.ReadAllText(origem), opc);
            cat.PastasScripts.AddRange(PastasDeScripts());
            return cat;
        }

        /// <summary>Onde ficam os scripts, em ordem: pasta-base (desenvolvimento), rotinas baixadas, pasta do suplemento.</summary>
        public static List<string> PastasDeScripts()
        {
            var l = new List<string>();
            var baseDir = Atualizador.Desenvolvimento ? PastaBase() : null;   // instalado pelo instalador: rotinas do GitHub
            if (baseDir != null) l.Add(Path.Combine(baseDir, "skill", "scripts"));
            l.Add(Path.Combine(Atualizador.PastaRotinas, "scripts"));
            l.Add(Path.Combine(PastaDll, "scripts"));
            return l;
        }

        /// <summary>Caminho de um script pelo nome — usado pelos scripts que chamam outros scripts (via reflexão).</summary>
        public static string ArquivoScript(string nome) => PastasDeScripts().Select(p => Path.Combine(p, nome)).FirstOrDefault(File.Exists);

        public string AcharScript(string nome)
        {
            foreach (var p in PastasScripts) { var f = Path.Combine(p, nome); if (File.Exists(f)) return f; }
            return null;
        }

        /// <summary>Itens na ordem do catálogo (a ordem de execução é sempre a do menu, não a dos cliques).</summary>
        public List<Item> Todos() => menus.SelectMany(m => m.itens).ToList();

        public List<Item> ItensPorIds(string ids)
        {
            var set = new HashSet<string>((ids ?? "").Split(new[] { ';', ',', ' ' }, StringSplitOptions.RemoveEmptyEntries));
            var porMenu = new HashSet<Item>(menus.Where(m => set.Contains(m.id)).SelectMany(m => m.itens));   // aceita também o id da disciplina (ex.: "cortes")
            return Todos().Where(i => set.Contains(i.id) || set.Contains(i.id.Split('.')[0]) || porMenu.Contains(i)).Where(i => !i.emBreve).ToList();
        }

        public Campo CampoPorChave(string chave) => campos.FirstOrDefault(c => c.chave == chave);

        /// <summary>Campos obrigatórios dos itens escolhidos que estão vazios (rótulos).</summary>
        public List<string> CamposFaltando(IEnumerable<Item> itens, Dictionary<string, string> valores)
        {
            return itens.SelectMany(i => i.campos ?? new List<string>()).Distinct()
                .Where(k => !valores.TryGetValue(k, out var v) || string.IsNullOrWhiteSpace(v))
                .Select(k => CampoPorChave(k)?.rotulo ?? k).ToList();
        }
    }
}
