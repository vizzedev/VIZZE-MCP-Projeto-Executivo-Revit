# Fase 10 — Conferência final (antes de emitir)

Rotina: `scripts/10_conferencia_final.cs` — somente leitura. Parâmetro opcional: prefixo do número das folhas (teste).

| Nível | O que confere |
|---|---|
| **BLOQUEIA** | folha vazia; numeração i/N quebrada em algum caderno (falta folha, total errado, número repetido); carimbo sem cliente, endereço, autor, CAU, nome do projeto ou área do lote |
| **CORRIGIR** | tabela sem itens; vista fora da moldura ou sobre o carimbo; vistas sobrepostas (> 25 mm); CONTEÚDO DA PRANCHA vazio |
| **ATENÇÃO** | vistas do caderno que não estão em folha; RRT, ART, executor, CREA, desenhista ou etapa vazios; avisos do Revit |

Cadernos são separados pelo carimbo: PROPOSTA ("Proposta"), ARQ ("Executivo Arquitetônico"), DET ("Detalhamento").

## Como conduzir
1. Rode a conferência e mostre ao arquiteto: bloqueios primeiro.
2. Bloqueio → não emitir. Corrigir → resolver ou o arquiteto aceita explicitamente.
3. Exporte as folhas como imagem (como na fase 5) e mostre ao arquiteto antes de emitir.
4. Sem bloqueios e com o ok do arquiteto → fase 11.

Teste no projeto de referência: caderno ARQ 1/7 a 7/7 e proposta 1/1 sem bloqueios; apontou ETAPA DO PROJETO vazia
e uma vista de teste fora de folha.

## Lições do piloto
- Vistas de pavimentos sem ambientes (ex.: superior numa casa térrea) não entram no aviso de "vistas fora de folha".

## Checklist executivo (ATENÇÃO)
A conferência final procura no modelo (por nome de família/tipo e pelos textos) os itens do checklist e aponta o que faltar:
- campos do carimbo: tipo de construção, data, desenhista, ART/RRT, QR code, nomes e CPF dos clientes;
- implantação: norte, nome e largura da rua, asfalto, lotes vizinhos e linhas no estilo "RECUO";
- elementos: abrigo de medidores/padrão de energia, caixa de captação, lixeira, piso tátil, rebaixo do meio-fio, casa de gás
  e ducha externa quando há piscina;
- legenda na folha da planta executiva e paisagismo escondido nas plantas executivas;
- colunas das tabelas: esquadrias com altura, largura, quantidade, ambiente e material; luminárias com cor.

É uma busca por nome: um item com outro nome aparece como faltando. Confira na prancha antes de cobrar a equipe.

## Regras do arquiteto (09/12/2026) — por ação do menu
Depois dos blocos acima, o relatório confere as regras confirmadas pelo arquiteto (as 35 respostas e as seções C, D e E),
agrupadas pelo item do menu que as aplica. Cada linha:

`ESTADO · item · vista ou folha · motivo → resolve: item do menu ou o que preencher/modelar`

- **Estados:** OK; FALTA; NÃO SE APLICA; CONFERIR À MÃO (quando a conferência automática não é confiável — por exemplo a
  sequência das cadeias de cota ou se cada lado da hachura está cotado). Nunca um OK inventado.
- **Motivos** (todo item que não é OK diz por quê, o mais específico que o modelo permite):
  - `[não rodada]` a rotina não deixou nada no projeto (ex.: "nenhuma cota presa à linha do lote nesta vista");
  - `[não achou]` a rotina precisa de família, tipo, vista ou dado que falta (ex.: "campo Acessos vazio: sem a distância a
    rotina não coloca o símbolo"; "não há planta com PINTURA no nome"; "tipo de região VIZZE_TERRA não existe no projeto";
    "banheiro sem vaso ou box encontrado");
  - `[fora da regra]` existe, mas com o valor errado — diz o achado e o esperado (ex.: "escala 1:100, esperado 1:50 ou
    1:75"; "fundo da terra a 1,20 m abaixo do térreo, esperado 1,50 m");
  - `[não vale aqui]` a regra não se aplica (ex.: "projeto térreo: não há pavimento superior"; "não há cascata");
  - "motivo não identificado, conferir à mão" quando o modelo não diz.
- **Fontes, só leitura:** o modelo, os textos das vistas, a `config
omenclatura.json` (nomes VIZZE_ e antigos) e o
  `<projeto>.skill.json` (campos do menu: rua, recuos, rebaixo, acessos).
- **O que confere:** escala 1:50/1:75; lote cotado em todas as plantas; norte (layout, implantação, executivo, cobertura);
  recuo com linha, cota e texto; nome da rua (implantação, executiva do térreo, layout); hachuras e cotas das hachuras;
  cotas no tipo VIZZE_COTA EXECUTIVO da escala; identificadores de esquadria; níveis; meio-fio no nível CALÇADA; acessos
  de veículos e pedestres; textos da executiva (beiral, casa de gás, cascata, os cinco textos vermelhos da frente) e do
  layout (muro, textos que o layout não leva); ralos (2 por banheiro); terra 1,50 m abaixo do térreo e faixa cinza nas
  fachadas; cotas e identificadores dos cortes e fachadas; alturas 0,30/1,10/2,40 das tomadas; número do comando e
  Switch ID; forro; paginação e soleiras; pintura; planta e legenda de hidro (esgoto sem símbolo no template); folhas
  (2 cortes/fachadas + 2 perspectivas, cobertura + maquetes, bancadas em até 2); áreas e índices do carimbo; nomes antigos
  em uso; folhas e tabelas vazias.
- **Resumo:** contagem por estado e as faltas agrupadas por motivo e por item que resolve, para o arquiteto ver o que
  resolve mais coisas de uma vez.
