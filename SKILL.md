---
name: executivo-revit
description: Faz o detalhamento técnico executivo de um projeto de arquitetura já modelado no Revit (vistas, cotas, textos, identificadores, tabelas, carimbo, pranchas ARQ e DET e emissão), no padrão do escritório, usando o MCP do Revit. Vale para casas de um ou mais pavimentos. Use quando o usuário quiser detalhar, retomar ou emitir o executivo de um projeto modelado.
---

# Projeto executivo de arquitetura no Revit

Você conduz o detalhamento em **fases**. Em cada fase: executa a parte automática pelo MCP do Revit, mostra o resultado e **para no ponto de aprovação** do arquiteto antes de seguir. Nunca pule a aprovação.

## Escopo: a equipe modela, a skill faz o executivo inteiro
- **A equipe entrega o modelo pronto:** paredes, portas, janelas, pisos, forros, cobertura, ambientes e o layout
  (mobiliário). Concepção e layout são da equipe.
- **A skill faz todo o projeto executivo a partir desse modelo:** vistas, cotas, identificadores, textos, implantação
  (rua, lotes, numeração, norte, recuos), plantas complementares, tabelas, carimbo (com QR code), pranchas ARQ e DET,
  conferência e emissão. O checklist do escritório está ligado item a item em `references/checklist-executivo.md`.
- **Elementos físicos do executivo** (abrigo de medidores, caixa de captação, lixeira, piso tátil, rebaixo de meio-fio,
  ducha, casa de gás): a skill **propõe** — insere as famílias numa posição calculada (`06_elementos_externos.cs`),
  mostra a implantação e só segue com a aprovação do arquiteto ("aprovar", ajuste no Revit ou "desfazer").
- **Regras de projeto do checklist** (peitoril, larguras de portas, bancadas): a fase 3 lista o que foge do padrão; a skill
  **corrige** no modelo o que o arquiteto aprovar (`03_corrigir_modelo.cs` `peitoril`, `portas_largura`, `bancadas`).
  Antes do `peitoril`, confira se a janela cabe: peitoril + altura da janela ≤ altura da parede (no piloto, janela de 2,50 m
  com peitoril 1,00 passava do topo da parede de 3,45 m — voltou para 0,80 e foi para o relatório).
  O que é decisão de projeto (mover parede, mudar ambiente, porta pivotante) fica no relatório para a equipe.
- **Área do lote sai da linha de divisa do modelo** (bloco 2 do questionário, antes de gravar "Área do lote"):
  - o lote é a **linha de propriedade** (categoria "Linhas de divisa", preta tracejada); a linha **azul é recuo** e não conta;
  - leia a área pelo parâmetro do Revit e confira pela geometria (polígono dos segmentos); se houver mais de uma linha de
    propriedade, liste todas (medidas, área, posição) e peça ao projetista para **selecionar a do lote** — leia a seleção;
  - se o projetista informou outra área, mostre as duas e grave a que ele confirmar; registre no `<projeto>.skill.json`
    o Id da linha usada.
- **TO é calculada pela projeção da cobertura somada à face externa das alvenarias que contornam o telhado**, nunca só
  pela telha nem pela caixa envolvente das paredes (ela superestima). Prévia na abertura: projete no plano os sólidos de
  paredes e coberturas (`ExtrusionAnalyzer`), una tudo (`BooleanOperationsUtils` Union), use o contorno externo de cada
  mancha e divida pela área do lote; informe também quanto fica fora do lote. O valor oficial continua vindo da região
  "Área Ocupada" na fase 8, que deve seguir a mesma regra.
- **Linha de recuo (linha de divisa azul) confere com os recuos informados.** Logo depois do bloco 2c do questionário:
  - a linha de recuo é a linha de propriedade **azul**; o lote é a **preta tracejada**. Se não der para distinguir pela
    cor/subcategoria, peça ao projetista para selecionar a de recuo e leia a seleção;
  - a frente é o lado do lote voltado para a rua (piso de asfalto / calçada); esquerda, direita e fundos olhando da rua;
  - meça cada lado da linha de recuo até o lado correspondente do lote e compare com os recuos do questionário
    (tolerância 1 cm). Recuo 0 / "recuos livres" = a linha de recuo coincide com o lote naquele lado. A linha de recuo
    nunca pode sair do lote;
  - **se não bater:** mostre a tabela lado × recuo informado × recuo desenhado × diferença e **pergunte sempre:
    "Ajustar a linha de recúo aos valores informados?"**
    - **sim** → ajuste em uma transação nomeada ("Skill: linha de recuo conforme recuos informados"). A API não tem
      `PropertyLine.Create` no Revit 2025 nem edita o esboço: copie a linha do lote (`ElementTransformUtils.CopyElement`,
      deslocamento zero) quando todos os recuos forem 0, copie as sobreposições de cor da linha antiga por vista, apague a
      antiga e grave em Comentários "LINHA DE RECUO". Com recuos diferentes de 0 que o script não consiga desenhar, oriente
      o projetista a editar o esboço (lados e distâncias) e releia. Depois confira a cor azul na vista e registre o Id novo
      no `<projeto>.skill.json`;
    - **não** → pergunte se os valores do questionário estão errados (corrija-os) ou registre a divergência no
      `<projeto>.skill.json` para a conferência final.
- **Dados de fora do modelo** (rua, largura, asfalto, lotes vizinhos, numeração, recuos, CPF, ART/RRT, tipo de construção,
  link do QR code) vêm do questionário de abertura (`references/questionario-abertura.md`).

## Ordem de trabalho: folha por folha
Feche uma folha antes de abrir a próxima: vistas da folha → anotação completa (cotas, identificadores, níveis, textos,
linhas e projeções) → conferência por imagem → montagem da folha → aprovação do arquiteto. Ordem: executivo(s) (+ implantação
e tabelas) → cobertura e situação → cortes → fachadas → tomadas e iluminação → forro(s) → paginação(ões). Não crie cortes,
fachadas ou perspectivas antes da planta executiva estar anotada e aprovada.
- Executivo: `06_anotar_planta.cs` liga o recorte e o ajusta às cotas; quando muro e divisa estão a menos de 1 cm, vale a
  divisa. Linhas de corte com as cabeças fora das cotas. Cotas externas (refinadas 18/11/2026):
  - do lado da rua as linhas ficam **depois do meio-fio e da sarjeta**; a 1ª linha é a do **rebaixo** (divisa → aba → pleno →
    aba → divisa), pelos planos MF_U do meio-fio gerado;
  - nas faces perpendiculares à rua a linha de ambientes segue até a face externa da guia: **largura da calçada** (2,00);
  - borda de piso dentro da espessura de uma parede não vira referência (nada de 0,13 | 0,13 numa parede de 0,25);
  - texto de trecho curto sai ao longo da linha para o lado livre (para fora nas pontas da cadeia).
  - Família gerada pela skill: cote pelos **planos de referência nomeados** (`GetReferenceByName`/`GetReferences`), nunca pelas
    faces da geometria — o Revit descarta ou mede errado.
- Projeções no executivo (`06_projecoes.cs` [planta; "refazer"]): paredes do pavimento de cima e borda da laje de cima
  ("VIZZE_PROJEÇÃO PAV. SUPERIOR/INFERIOR", texto PROJEÇÃO PAV. SUPERIOR) e contorno externo da cobertura (estilo de cobertura,
  senão "VIZZE_PROJEÇÃO PRETA"; PROJEÇÃO COBERTURA / (MARQUISE) quando passa da laje), tudo tracejado e sem os trechos sobre
  paredes. Paredes de cima desalinhadas poucos cm das de baixo geram linha solta: pergunte se alinha.
- **Nível CALÇADA = topo da laje da calçada modelada.** Confira antes do meio-fio: no piloto de 19/11/2026 o nível estava em
  −1,45 m e a laje em 0,00 — o meio-fio saiu enterrado e a laje não foi achada. `06_meio_fio.cs` agora para com erro nesse caso.
- Meio-fio e rebaixo (`06_meio_fio.cs` ["<início>:<pleno>"; opções]): pergunte o comprimento do rebaixo de veículos (mínimo
  3,00 m de trecho pleno) e a distância da divisa esquerda (olhando da rua). A skill gera a família "VIZZE_MEIO-FIO COM REBAIXO"
  (guia 10 cm, espelho 15 cm, sarjeta 30 cm, rampa 1,00 m na calçada em TRAPÉZIO com abas triangulares de 0,456 m na guia,
  material da calçada sem hachura e branco 255,255,254), refaz a laje da calçada com o recorte em trapézio, recria a cota de
  nível da calçada e põe o asfalto 15 cm abaixo. A família do template "Calçada, Meio-Fio, Rua" não acompanha os parâmetros: não use. O rebaixo é sempre
  modelado, no nível CALÇADA (respostas D1 e nº 35 do arquiteto, 09/12/2026).
- Acesso: símbolo "VIZZE_ACESSO VEÍCULOS"/"VIZZE_ACESSO PEDESTRES" na calçada apontando para o lote — `06_acessos.cs`
  [vistas; "veiculos=<m>;pedestres=<m>"] — na planta EXECUTIVO **e no LAYOUT**, sempre na calçada (respostas D2 e D3,
  09/12/2026); cada distância vai do EIXO do símbolo ao CANTO ESQUERDO DA FACHADA FRONTAL (olhando da rua) e é perguntada no
  menu: sem ela a rotina não coloca o símbolo e avisa. A seta da família aponta para +Y: o script
  gira para dentro do lote, centra a 0,45 m da divisa (fora da rampa) e tira o identificador da CALÇADA de cima da rampa.
  Sem "veiculos", usa o centro do rebaixo do meio-fio da skill.
- Linha de propriedade como referência de cota: a geometria dela vem como `GeometryInstance`; use as linhas de
  `GetSymbolGeometry()` (referência válida) com a posição transformada. Sem isso as cadeias não chegam à divisa (o total
  saía 9,63 em vez de 30,00). A linha com "RECUO" nos Comentários nunca entra como divisa.
- Norte em todas as plantas (layout, executivo de cada pavimento, implantação, cobertura): **dentro da vista**,
  `06_norte_vistas.cs` — ver a regra do norte na seção "Planta de layout".
- **Identificadores de portas e janelas sobre a linha da parede** (regra do arquiteto, 23/11/2026): cabeça no **eixo da
  parede**, no ponto de inserção do vão, sem linha de chamada — `06_identificadores_eixo.cs` [vistas]. Nunca só "perto".
  Na **elevação** (resposta C21, 09/12/2026): centralizado na esquadria, a 1,50 m do piso de referência do nível — a mesma
  rotina; o `06_anotar_planta.cs` já cria o identificador sobre a linha da parede (resposta nº 29).
- Recorte das plantas executivas justo ao que está cotado (cotas + 0,35 m). Depois de mudar recortes, **teste de novo** se os
  pavimentos cabem na mesma folha (`05_montar_folhas_gerais.cs` "testar" com as folhas esvaziadas — vista que já está em
  folha é pulada e o teste não vale): no piloto, com o lote certo, térreo e superior passaram a caber na 1/N.
- Cota de nível em **todas** as plantas (layout e executivo) entre o nome do ambiente e a área: 1,4 mm no papel abaixo do
  ponto do identificador, alinhada a ele.
- Grama colorida também no executivo: o filtro "VIZZE_GRAMA PREENCHIDA" pega todo tipo de piso com "Grama" no nome (menos
  pisograma/concregrama). Se a grama sair branca, confira a regra do filtro.
- Ambientes abertos (varanda, sacada, garagem): crie o ambiente (pergunte o nome) — as portas para eles contam como vão externo.
- Conferência do modelo (fase 3): face externa dos muros na divisa e paredes da casa sem sobrepor os muros. Se a casa não
  couber entre os muros, pergunte: recuar as paredes da casa, casa na divisa sem muro ali, ou muro mais fino.

## Vários pavimentos (frequente)
Toda rotina vale para casas de um ou mais pavimentos ("PAV. X N.A" com ambientes):
- Plantas por pavimento (executivo, layout, tomadas, iluminação, forro, paginação) — `05_plantas.cs` já cria uma de cada.
- Cotas externas em todos os pavimentos, pela regra do escritório: 3 linhas por fora dos muros do lote, de divisa a divisa, a 4,3 / 10 / 15,6 mm do desenho (resposta nº 18 do arquiteto, 09/12/2026).
  **Cadeias internas** (resposta nº 6 + C2, 09/12/2026): 2 na horizontal e 2 na vertical, pelas duas faixas de ambientes
  com mais paredes, cotando as faces das paredes internas (`06_anotar_planta.cs` "cotas_internas"; nas plantas EXECUTIVO
  rodam junto com as externas).
  O lote vem do térreo; no superior, as divisas precisam aparecer na vista (linhas de propriedade ou subposição do térreo).
- Cortes: cadeia vertical por ambiente, até a laje acima dele; à esquerda, piso acabado de cada pavimento + topo.
- **Terra nos cortes** (resposta nº 10 do arquiteto, 09/12/2026): todo corte leva região "VIZZE_TERRA" do piso do térreo
  até **1,50 m abaixo** dele, na largura do lote (de divisa a divisa; topo no TERREO N.O se existir). O nível CALÇADA continua
  como linha de nível. `05_terra_cortes.cs` [vistas; cota da calçada; "refazer"; profundidade]: com a cota (ex.: −0,30 m) move
  o nível CALÇADA e passa calçada e asfalto para ele; ajusta o recorte inferior à base da terra. Rode de novo ("refazer")
  sempre que criar ou mover um corte.
  **Faixa cinza das fachadas** (resposta nº 24 + C18, 09/12/2026): a mesma rotina põe "VIZZE_CINZA" em toda elevação
  FACHADA, na largura do lote, da calçada até 1,50 m abaixo do piso do térreo (5º parâmetro "sem_fachadas" desliga).
- Pranchas: em geral **um pavimento por folha**; se couber, dois na mesma folha. Decida com o modo `"testar"` de
  `05_montar_folhas_gerais.cs` (ver `references/gabarito-folhas.md`) e numere `i/N` pela quantidade final de folhas.
- Áreas: construída por pavimento + total (`calcular_areas_indices.cs`).
- **Escada não é detalhada** pela skill (aparece nas vistas como modelada, sem cotas nem detalhe próprio).
- **Plantas do pavimento superior com o térreo em meio-tom** (pedido do escritório): subposição com base PAV. TERREO N.A e
  topo PAV. SUPERIOR N.O (topo vazio traz o telhado), em todas as plantas do superior. **Não** mude a faixa de vista nem crie
  cópias "- SUPERIOR" dos modelos de vista — testado em 19/11/2026 e rejeitado pelo arquiteto ("não ficou bom"). Com a faixa
  inferior "Ilimitado" do template o térreo ainda aparece com traço normal: **pendente** definir com o escritório o que deve
  ficar em meio-tom (só paredes? sem mobiliário?) antes de automatizar.
- Elemento do térreo que aparece escuro na planta do superior (ex.: janela alta): oculte só nessa vista (`HideElements`).

## Planta de layout / folha de proposta (fase 2) — regras do escritório
Valem por cima do que `02_proposta.cs` e `06_cotar_pranchas.cs` (modo `layout`) fazem hoje; confira na imagem exportada.
- **Rotina:** `02_proposta.cs` (uma folha por pavimento) → anotação → `02_proposta_folha_unica.cs` ("testar" e depois sem
  parâmetro) → `06_norte_vistas.cs`. As posições na folha são sempre a partir da **origem do carimbo** (`tb.GetTransform().Origin`):
  no piloto o carimbo de proposta estava em x = 367 mm e tudo saiu deslocado quando se usou a origem da folha. O título da
  implantação de layout vem do template com deslocamento de −189 mm e cai em cima da planta: use o do térreo.
- **Pavimentos na mesma folha quando couber:** se as plantas de layout de todos os pavimentos couberem juntas na área útil
  do carimbo de proposta (x 25–832, y 58–584 mm), coloque-as **na mesma folha, uma abaixo da outra, alinhadas** (mesmo
  centro em X; térreo em cima), com a implantação de layout e a legenda na coluna livre ao lado. Só abra uma folha por
  pavimento se não couber. Apague a folha que sobrar e renumere `i/N` pela quantidade final (ex.: `1/1`); ajuste
  CONTEÚDO DA PRANCHA ("PROPOSTA DE LAYOUT - PAV. TÉRREO, PAV. SUPERIOR E IMPLANTAÇÃO").
- **Ordem das cotas no layout:** `06_cotar_pranchas.cs` modo `layout` com "refazer" apagava todas as cotas lineares da vista,
  inclusive as do lote. Corrigido (19/11/2026): "refazer" só apaga as cotas do tipo da rotina. Mesmo assim, rode
  `02_cotas_lote.cs` por último e confira as quatro cotas do lote na imagem.
- **Identificador com nível** também no layout: `06_anotar_planta.cs` [planta; "ambientes;niveis"].
- **Cotas internas justas às paredes:** largura e comprimento de cada ambiente (tipo "VIZZE_COTA INTERNA") com a linha de cota
  a **0,20 m** da face de uma das paredes (horizontal junto à parede de cima, vertical junto à da esquerda), correndo ao
  longo dela — nunca no meio do ambiente nem do lote. Assim o topo do número fica justo à parede. "VIZZE_COTA INTERNA" é
  cota **ordenada**: o Revit não deixa mover o texto (`TextPosition` falha) e ele fica na ponta, junto à parede lateral;
  "Deslocamento do texto" do tipo deve ficar em 0 (valores maiores empurram o número para dentro da parede). Para afastar o
  número da parede lateral é preciso mudar o tipo de cota — decisão do escritório, não da skill.
- **Tipo de cota por uso** (resposta nº 25 do arquiteto, 09/12/2026): no **layout**, "VIZZE_COTA INTERNA" (também as cotas
  do lote no layout); no **executivo** (plantas, cortes, fachadas, implantação, instalações), a vermelha "VIZZE_COTA
  EXECUTIVO 1-<escala>" para elementos e paredes; a azul "VIZZE_COTA AZUL 1-50" **só em bancadas**. Rotinas:
  `06_cotar_pranchas.cs`, `06_anotar_cortes.cs`, `06_anotar_fachadas.cs`, `02_cotas_lote.cs`, `06_implantacao.cs`.
- **Cotas das tomadas** (resposta nº 7 + C15, 09/12/2026): uma cadeia contínua por parede com tomada, parede → tomada →
  tomada → parede; só tomadas e parede (porta, pilar e interruptor não entram) — `06_cotar_pranchas.cs` modo `tomadas`.
- **Texto do forro** (resposta nº 13 + C9, 09/12/2026): no meio de cada ambiente, com fundo opaco, nome + "FORRO= h" +
  tipo do forro — `06_textos.cs` modo `forro`.
- **Paginação** (resposta nº 4 + C8, 09/12/2026): símbolo "VIZZE_SÍMBOLO PAGINAÇÃO PISO 2" (ligado à LEGENDA PAGINAÇÃO)
  + texto "PISO <acabamento>"; seta "VIZZE_SETA PAGINAÇÃO DE PISO" no início; soleira com contorno "VIZZE_PROJEÇÃO MAGENTA" e
  chamada "SOLEIRA DE PEDRA / <material>" — `06_textos.cs` modo `paginacao`. O tipo do símbolo na legenda é escolhido à mão.
- **Pontos especiais** (tomadas e iluminação fora do padrão ou com Comentários; resposta C19, 09/12/2026): como no padrão,
  "VIZZE_TEXTO ARIAL 1,0 VERMELHO" junto do ponto, sem linha de chamada — `06_textos.cs` modos `tomadas`/`iluminacao`.
- **Número do comando** (resposta C1, 09/12/2026): o número vem do Comentários da luminária; `06_circuitos.cs` (menu 6.3b)
  escreve-o junto da luminária e do interruptor que a liga (ID do interruptor igual; sem ID, o mais próximo no ambiente,
  com aviso), em "VIZZE_TEXTO ARIAL 1,0 VERMELHO". O `06_textos.cs` não repete esse número como nota.
- **Caderno de pintura** (resposta nº 17 + C20, 09/12/2026): `06_pintura.cs` (menu 6.5b) numera cada tinta/acabamento com nota
  de texto 01, 02, 03… na face da parede, do lado do ambiente; ambiente todo igual = um número + "ACABAMENTO IGUAL EM
  TODAS PAREDES"; lista "LEGENDA PINTURA" ao lado. Precisa de uma planta com "PINTURA" no nome; entra no detalhamento,
  depois de esquadrias e bancadas.
- **Cota do lote por fora, próxima dos muros, em TODOS os lados** (frente, laterais e fundos) — rotina
  `scripts/02_cotas_lote.cs` (`[vistas]`, `"refazer"`; padrão: TODAS as plantas — resposta nº 21 do arquiteto, 09/12/2026 —, menos as EXECUTIVO, que já têm o total do
  terreno na 3ª linha do `06_anotar_planta.cs`, e as ampliações). Uma cota
  por lado, por fora da linha de divisa e **próxima dos muros**: **0,40 m** da divisa nas plantas 1:50 e **0,50 m** na implantação 1:100 (≈ 8 e 5 mm no
  papel), com o tipo de cota da escala da vista (ex.: "VIZZE_COTA 1-50"). Recorte das
  plantas só o necessário para caber a cota (~0,9 m além da divisa) e o mesmo recorte em todos os pavimentos, para
  continuarem alinhados na folha.
- **Símbolo de norte DENTRO DAS VISTAS, nunca na folha** (regra do arquiteto, 23/11/2026): a família de anotação
  "VIZZE_NORTE" vai **em todas as plantas** — implantação, layout, executivo, cobertura, iluminação, tomadas, forro,
  paginação, ar e hidro (ampliações ficam de fora). Aponta **sempre para o mesmo lado** e fica **sempre na mesma posição**
  da vista (resposta nº 27 do arquiteto, 09/12/2026): canto superior direito do desenho, 12 mm de papel além do que estiver
  mais à direita, topo alinhado ao topo do desenho. Rotina: `06_norte_vistas.cs` [vistas; cardeal da frente; "refazer"]:
  gira pelo cardeal (o mesmo em todas as vistas), avisa se alguma planta tem orientação diferente, amplia o recorte para
  conter o norte, repõe as vistas na folha pelo canto superior esquerdo e apaga nortes soltos nas folhas. `06_norte.cs`
  (norte nas folhas) está **obsoleto**.
- **Nível do piso em cada ambiente:** cota de nível (tipo "VIZZE_NÍVEL PLANTA") na face superior do piso do ambiente,
  posicionada **entre o nome do ambiente e os valores de área** do identificador.
- **Implantação e implantação de layout recebem o mesmo** (regra do arquiteto, 16/12/2026): tudo o que a seção 2 do menu
  aplica na IMPLANTAÇÃO (hachuras e legenda, rua, lotes vizinhos, número, recuos, norte, cotas das hachuras) vai também na
  IMPLANTAÇÃO LAYOUT. As rotinas pegam toda planta com "IMPLANTA" no nome quando a vista não é informada. E o que a seção 2 gera fica **só** nas
  implantações: rua e recuos da planta executiva do térreo saem do 3.5.
- **Nome da rua na implantação** (padrão Família Agra, `PROJETO_REFERENCIA/FAMILIA AGRA - ARQ.pdf`, folha 1/7): o nome da
  rua da frente em texto grande (~4,5–5 mm no papel), **paralelo à testada**, **justo à calçada** (logo depois do
  meio-fio: borda do piso de asfalto/rua, ~0,15 m) e **alinhado pela esquerda na face do muro de divisa do lado esquerdo**
  (olhando o lote da rua) — sempre; logo depois, para fora, em texto de 2,5 mm, "RUA POSSUI PAV. ASFÁLTICA" quando o
  questionário disser que é asfaltada, com o mesmo alinhamento. Identifique os textos pelo conteúdo (TextNote não grava
  Comentários). Abra o recorte da implantação para o lado da rua o bastante para o texto caber e
  marque os textos com o comentário "SKILL RUA". Vale para a implantação de layout (fase 2) e para a implantação
  executiva (`06_implantacao.cs`, fase 6). Depois de abrir o recorte, reposicione a implantação, o norte e a legenda
  e confira na imagem que nada se sobrepõe. **Rotina:** `06_implantacao_hachuras.cs` [vistas; rua; "sim" se asfaltada] —
  rua sem nome no questionário: **pergunte**; só use "RUA XXX" se o projetista não puder informar, e avise.
- **Cotas das hachuras da implantação (layout e executiva): todos os lados de cada polígono, POR FORA** (resposta nº 20 do
  arquiteto, 09/12/2026), junto da face que medem (térreo, permeável e piscina a 4 mm de papel — resposta C17; pavimentos de cima a
  10 mm, porque as hachuras se sobrepõem); lado sobre a divisa é cotado por dentro, porque por fora ficam as cotas externas
  do terreno (`02_cotas_lote.cs`, nos 4 lados). Lado igual em duas hachuras leva uma cota só. Referências = arestas da
  própria região preenchida. Rotina: `06_implantacao_hachuras.cs`.
- **Bloco "caixa de captação" das legendas** (PLANTA BAIXA EXECUTIVO e IMPLANTAÇÃO) vem com números de outro projeto:
  recalcule com as fórmulas do próprio bloco (30% permeável; 1 m³ a cada 125 m² de lote; manilha Ø1,20×0,50 = 0,565 m³)
  e avise que a taxa da zona e a regra do condomínio precisam ser confirmadas.

## Área construída, área ocupada e hachuras da implantação — regras do escritório
Valem para a implantação de layout (fase 2), para as regiões de área (fase 8) e para a prévia de TO na abertura.
- **Área construída de cada pavimento** = contorno pela **face externa das alvenarias do corpo principal** daquele
  pavimento (área bruta, paredes inclusas — não a área útil dos ambientes) **+ áreas cobertas fora das paredes que
  avancem mais de 1,5 m** da alvenaria do corpo principal (varanda, garagem, sacada, área sob sacada/beiral — o tipo de
  piso não importa; "coberta" = telhado **ou laje** acima). Se avança mais de 1,5 m, **entra tudo**; até 1,5 m não entra.
  Descoberto não entra (jardim, quintal, sacada sem cobertura, piscina, calçada fora do lote).
  - Térreo: candidata = o próprio lote; pavimentos de cima: candidata = o piso modelado daquele pavimento.
  - Cobertura = telhados e pisos/lajes de níveis acima do pavimento. Confira na planta de cobertura.
  - **O avanço é medido de cada cobertura a partir do corpo de onde ELA sai** (o pavimento logo abaixo dela), nunca da
    parede do pavimento que está sendo medido: o telhado/marquise sai do corpo do último pavimento; a laje do superior
    sai do corpo do térreo. Ex.: marquise de 1,49 m na frente do quarto do superior fica fora — mesmo estando a 3,8 m da
    parede do térreo. Nunca junte numa mancha só coberturas que saem de corpos diferentes.
  - **Regras de 16/12/2026** (references/padrao-escritorio/2-implantacao/2.1-hachuras-e-legenda.md): paredes do
    pavimento = as do N.O e do N.A dele; parede só conta no trecho coberto (laje, telhado, corpo de cima ou platibanda);
    vão de escada do superior NÃO entra (escada conta só no pavimento de baixo; decisão de 16/12/2026); sacada descoberta do superior não entra nele, mas cobre o térreo (regra de 1,5 m);
    platibanda entra na ocupada; permeável = grama no lote − ocupada − pisos impermeáveis por cima; parede empilhada
    se lê pelas paredes que a compõem.
  - **Muros de divisa não são corpo principal:** exclua paredes baixas (até ~2,6 m) que correm junto à divisa.
  - Método: projetar sólidos no plano (`ExtrusionAnalyzer`), unir/subtrair/intersectar (`BooleanOperationsUtils`),
    para cada cobertura, pegue as peças fora do corpo de onde ela sai e teste o avanço com uma **faixa de 1,5 m em volta
    desse corpo** (`CurveLoop.CreateViaOffset` do contorno externo): a peça entra inteira só se sobrar área além da faixa.
    **Não use a caixa envolvente** (menor dimensão do bbox): peças em L somam lados rasos e parecem avançar muito. Descarte
    retalhos < 0,5 m². Mostre ao arquiteto, por peça, a área, de onde sai, quanto passa de 1,5 m e se entra.
- **Beiral e marquise:** só entram na área ocupada e na construída se avançarem **mais de 1,5 m** da alvenaria do corpo
  principal — e aí entram inteiros.
- **Área ocupada** = projeção da edificação = união das áreas construídas dos pavimentos (com a mesma regra dos 1,5 m);
  TO = ocupada ÷ área do lote.
- **Implantação de layout:** mostra as áreas construídas de **cada pavimento**, cada uma com a sua hachura
  ("VIZZE_ÁREA CONSTRUÍDA PAVIMENTO TÉRREO", "VIZZE_ÁREA CONSTRUÍDA PAVIMENTO SUPERIOR"), sobrepostas; sem contorno grosso de
  projeção. A legenda "IMPLANTAÇÃO LAYOUT" vem do template com valores de outro projeto: atualize área de cada pavimento,
  área do terreno, área ocupada (m² e %) e área total construída; confira se a amostra de cada pavimento usa a hachura
  certa (no template a do superior vem com a do térreo) e corrija "PÁVIMENTO" → "PAVIMENTO".
- **Rotina automática `scripts/02_areas_legenda.cs`** (fase 2, de novo na fase 8 e sempre que o modelo mudar): calcula as
  áreas pelas regras acima, redesenha as hachuras da implantação de layout e **atualiza a legenda sozinha** com os valores
  já determinados (textos achados pelo conteúdo, não por Id); grava **todos os parâmetros de área e de cálculo urbanístico do carimbo** (resposta nº 26 + C6,
  09/12/2026): área do lote (se vazia), de cada pavimento, construída, ocupada, permeável, piscina, taxas de ocupação e de
  permeabilidade e coeficiente de aproveitamento, nas Informações do projeto e no carimbo das folhas; o que não reconhece
  vai para o relatório. Parâmetros: `[vista]`, `[legenda]`, `"simular"`. Não edite a
  legenda à mão.
  - **Área permeável = piso de grama** (pisos com "GRAMA" no nome) dentro do lote, hachura "VIZZE_ÁREA PERMEÁVEL"; na
    legenda: "ÁREA PERMEÁVEL" / "A = x M²" / "y%" (o mínimo exigido só entra se o questionário trouxer a TP da zona).
  - **Sem piscina no projeto** (nenhum piso "PISCINA" no lote): a amostra e os textos da piscina **não aparecem** na
    legenda (ocultos na vista; voltam sozinhos se a piscina for modelada).
  - **Contorno sem "dentes":** pontas de parede da casa que entram nos muros deixam saliências de 10–25 cm; a rotina tira
    dos vértices toda saliência retangular com lados ≤ 0,16 m e largura ≤ 0,32 m e os vértices colineares (o
    desloca-e-devolve com `CreateViaOffset` falha calado nesses contornos). As áreas da legenda saem das regiões finais.
  - **Ordem de desenho:** regiões criadas de baixo para cima — permeável, piscina, térreo, superior — porque a última
    fica por cima e o fundo dela esconde a hachura de baixo.
  - Scripts novos só chegam aos outros computadores depois de refazer o pacote da skill (`installer/REFAZER_ZIP_SKILL.cmd`).

## Suplemento VZ Executivo (menu de rotinas) — use primeiro (27/11/2026)
O escritório tem um suplemento do Revit 2025, **VZ Executivo** (aba "VZ Executivo" → "Rotinas do executivo"), com o menu de
rotinas desta skill: a equipe marca o que quer, preenche os dados na própria janela e clica em **Simular** ou **Aplicar**.
- **Mesmos scripts:** cada item roda os `.cs` desta pasta `scripts/` (lidos da pasta-base, compilados na hora pelo Roslyn do
  Revit). O mapa item → script → parâmetros → campos obrigatórios fica em `<pasta-base>\addin\menu.json` — para incluir uma
  rotina nova, crie o script e uma linha no menu.json (sem recompilar; botão "Recarregar menu"). Fontes do suplemento em
  `<pasta-base>\addin\` (`COMPILAR_E_INSTALAR.cmd`); pacote para os outros PCs em `addin\distribuicao\INSTALAR_SUPLEMENTO.cmd`.
- **Você (Claude) chama os mesmos itens** em vez de colar scripts: com o suplemento carregado no Revit, rode por reflexão
  ```
  var asm = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "VZExecutivo");
  return asm.GetType("VZExecutivo.Api").GetMethod("Executar").Invoke(null, new object[] { document, "2.1;3.2", "{\"cardeal\":\"N\"}", true });
  ```
  (ids do menu separados por ";", campos em JSON — o resto vem do `<projeto>.skill.json` —, `true` = simular). Para um script
  avulso com parâmetros próprios: `VZExecutivo.Executor.Compilar(caminho)` devolve o método `Execute(document, object[])`.
  Sem o suplemento, use o carregador (regra 11).
- **Dados sempre antes de aplicar:** se faltar campo obrigatório, a janela marca e não aplica; você pergunta ao arquiteto.
- **Tudo num Ctrl+Z:** "Skill: rotinas do menu" (grupo de transações). Nada é salvo.
- Testar um script que monta folha: as vistas que já estão em folha são puladas — teste num grupo de transações que tira as
  vistas da folha, roda o "testar" e desfaz.

## Tabelas de esquadrias (folha do executivo) — regras do escritório (23/11/2026)
Rotina: `07_tabelas_esquadrias.cs` ["refazer" sobrescreve o que já estiver preenchido].
- **Nada vazio:** ABERTURA e MATERIAL são parâmetros de instância que o template não preenche. Preencha a partir do modelo,
  nunca inventando: abertura pelo nome da família (PIVOTANTE, DE GIRO, DE CORRER; janela com "NJ Abertura Central" =
  "DE CORRER - n FOLHAS MÓVEIS"); material pelos parâmetros de material do tipo (Material Porta/Janela/Vidro, maçaneta,
  fechadura), sem o prefixo do escritório ("VIZZE_" ou o antigo "VZ-"). O que não estiver no modelo vira pendência no relatório.
- **Sem quebra errada:** nenhum cabeçalho pode quebrar no meio da palavra ("LARG URA", "P0 2"). Larguras (mm): janelas
  ID 14 | LARGURA 29 | ALTURA 24 | PEITORIL 27 | QTD. 17 | ABERTURA 52 | MATERIAL 50 | AMBIENTE 60; portas ID 14 |
  LARGURA 29 | ALTURA 24 | QTD. 17 | ABERTURA 30 | MATERIAL 96 | AMBIENTE 85. Confira na imagem exportada.
- **Formato uniforme:** PEITORIL e AMBIENTE com o estilo da coluna ALTURA (`ScheduleField.GetStyle/SetStyle` e
  `HorizontalAlignment`); cabeçalho de AMBIENTE igual aos demais.
- Tabelas na base da folha, lado a lado, sem chegar ao carimbo (x < 652 mm).

## Planta de cobertura — regras e lições (23/11/2026)
- **Cotas nas 4 faces:** cadeia platibanda × telhado (faces externas das paredes da platibanda + faces laterais do telhado)
  e o total, a 10 e 18 mm de papel da face externa. Do lado da rua, as linhas ficam **depois da guia/sarjeta**, nunca entre
  a platibanda e a divisa. Tipo de cota da escala da vista.
- **Inclinação e tipo em cada água** (regra do arquiteto, 27/11/2026): `06_inclinacao_telhado.cs` [vistas; "refazer"]
  (menu 4.5; roda também na folha da cobertura). Em cada água (face de cima inclinada): símbolo **"VIZZE_INCLINAÇÃO DE TELHADO
  1-50"** (1-100 em vista 1:100) no ponto mais afastado das bordas, com a **ponta do triângulo no sentido do caimento**;
  o texto nunca fica de cabeça para baixo (gira até 90° e troca o lado da ponta com Acima/Abaixo). O valor é o tipo do símbolo
  ("5%", parâmetro de tipo Inclinação) — cria o tipo se faltar. **Sempre junto, logo abaixo e centralizado:** identificador
  de telhado "VIZZE_ANOTAÇÃO TELHADO : Descrição" (sem chamada), que mostra a **Descrição do tipo** do telhado (ex. "TELHA
  METÁLICA SANDUÍCHE") — tipo sem Descrição sai vazio: preencha. "CUMEEIRA" sobre a cumeeira.
  Anotações genéricas e identificadores não têm Comentários: "refazer" apaga todos os símbolos de inclinação e esses
  identificadores da vista (inclusive os colocados à mão).
  Recorte ligado (platibanda + cotas + norte), norte dentro da vista.
- **Confira telha × inclinação:** telha cerâmica precisa de ~30%; com 5–10% só telha metálica, fibrocimento ou
  termoacústica. Se não bater, aponte ao arquiteto antes de anotar (no teste, Telha Cerâmica a 5% → tipo "Telha Metálica").
- **Calhas:** `06_calhas.cs` [tipo; "refazer"; vistas]. Toda água que cai contra platibanda precisa de calha: uma calha do
  tipo do template ("Calha Metálica") por borda baixa do esboço (bordas que definem inclinação), na aresta **de cima** do
  beiral (a de baixo duplica); referências coletadas depois de qualquer troca de tipo do telhado. Calhas = categoria
  `OST_Gutter` (não use `OfClass(Gutter)`). Se a calha cair dentro da platibanda, `HorizontalFlip()` — fica encostada na
  face interna, sob a borda do telhado (confira num corte). Na planta: identificador "VIZZE_ANOTAÇÃO CALHA" e faixa
  "VIZZE_CALHA METÁLICA" (ciano), porque a calha fica sob o telhado. Condutores (descidas): pergunte ao arquiteto.

## Lições do projeto teste de 2 pavimentos (23 e 27/11/2026)
- **Ao criar uma folha, as vistas dela vão junto** (regra do arquiteto, 27/11/2026): `05_montar_folhas_gerais.cs`,
  `05_montar_folhas.cs` e `05_montar_folhas_ambientes.cs` colocam as vistas da folha mesmo que estejam em outra folha — a
  vista sai da folha antiga (o relatório diz de qual) e entra na nova; se já está na folha certa, só é reposicionada.
  Legendas podem repetir. Depois, a conferência final aponta folhas que ficaram vazias para apagar ou renumerar.
  No menu: item 7 com uma linha por folha (executivo, cobertura + maquetes, cortes, fachadas, forro e paginação de cada
  pavimento, iluminação, ar, hidro).
- **Folhas só nos grupos do Navegador** (regra do arquiteto, 27/11/2026): o template organiza as folhas pelo parâmetro de folha
  **VISTAS** = EXECUTIVO (i/N), DETALHAMENTO (i/4) ou PROPOSTA (1/1). Nunca crie folha solta (VISTAS vazio cai em "???").
  No menu, o número da folha é `auto:<chave>` e `05_folha_destino.cs` acha a folha do grupo EXECUTIVO pela ordem do caderno:
  1 executivo · 2 cobertura + maquetes eletrônicas (resposta C3, 09/12/2026) · cortes (2 por folha) · fachadas (2 por folha) · iluminação e tomadas · hidro (só com planta "HIDRO E GÁS", na escala da planta de tomadas; resposta C5) · forro de cada pavimento, sem elevações de iluminação (resposta C4) ·
  paginação de cada pavimento · ar (só com planta "AR CONDICIONADO") (as
  "HIDROSSANITÁRIO" do template não contam como hidro). N = total; o grupo é renumerado k/N; folha que falta é criada já no grupo
  (VISTAS, ETAPA DO PROJETO e carimbo copiados). Item 7.7 (`05_limpar_folhas.cs`) apaga as folhas fora dos grupos que
  ficaram vazias (legendas e tabelas não contam; folha aberta numa aba é pulada com aviso).
- **Região de recorte sempre oculta** em todas as vistas (regra do arquiteto, 30/11/2026); o recorte continua valendo. O Revit
  cria cortes e elevações com ela visível: `05_criar_vistas_folha.cs` oculta em todas antes de montar as folhas.
- **Caixa de corte invisível nas perspectivas** (30/11/2026): categoria "Caixas de corte" oculta no modelo de vista
  VIZZE_MODELAGEM FACHADA (ele controla V/G; a vista sozinha não aceita).
- **Cortes** (30/11/2026, `06_anotar_cortes.cs` — menu 5.2 cotas, 5.3 identificação, 5.5 ambientes e níveis):
  cotas internas INTEGRAIS (uma cadeia por alinhamento, do piso do térreo até a cobertura, sem quebrar por pavimento; sob
  telhado inclinado termina no nível COBERTURA); cotas externas piso → topo do muro → PONTO MAIS ALTO DA COBERTURA (resposta nº 3 do arquiteto, 09/12/2026; sem referência
  horizontal no telhado fica a alvenaria mais alta, com aviso),
  4 mm depois do muro/divisa e ANTES dos símbolos dos níveis (as pontas das linhas de nível da vista vão para fora o bastante
  para o texto do nível não cruzar as cotas); todos os níveis com símbolo do MESMO lado (nível desenhado ao contrário, como a
  CALÇADA, ficava do lado oposto); níveis a menos de 4 mm um do outro: só um mostra o nome (N.A > pavimento > demais);
  ambientes: bloco NOME + ÁREA + PERÍMETRO no meio do ambiente, alinhado ao centro, base 13 mm acima do piso, e o nível
  "VIZZE_NÍVEL CORTE" com a origem no piso acabado (resposta nº 9 + C11 do arquiteto, 09/12/2026); "PISO …"
  junto da parede esquerda; materiais com IDENTIFICADOR DE MATERIAL ("VIZZE_IDENTIFICADOR DE MATERIAL CORTE", mostra a
  Descrição do material — preencha a Descrição) — o Revit só resolve o texto na vista ABERTA e conforme onde o
  identificador nasce: a rotina abre cada corte e testa posições até o texto ser a Descrição esperada; calha usa o
  identificador de calha (ela é presa ao telhado); laje da calçada não entra. Equipamentos (caixa d'água, boiler, aquecedor,
  condensadora): identificador primeiro; se falhar, texto vermelho com linha de chamada (resposta nº 11 + C14, 09/12/2026). Muro = parede cortada que não delimita
  ambiente interno e tem até 3 m. Cortes podem se chamar só "A".."D".

- **Fachadas** (30/11/2026, `06_anotar_fachadas.cs` — menu 5.6 níveis e cotas, 5.4 identificação dos materiais): mesmas

  regras dos cortes. Níveis: se não aparecem na fachada, a extensão 3D não alcança o plano da elevação (no modelo do

  escritório os níveis vêm presos à caixa de escopo "Limite do Terreno"): a rotina solta o nível da caixa (só os níveis a

  usam), trava as pontas nos cortes onde já aparecia e estende a extensão 3D até as fachadas; nível que não aparece em corte

  nenhum (ex.: RESPALDO) fica fora. Linha do nível de ponta a ponta; símbolo e nome TODOS à esquerda; N.O sem símbolo;

  coincidentes só um (N.A > pavimento > demais). **Duas cadeias integrais e contínuas**, uma de cada lado
  (resposta nº 12 do arquiteto, 09/12/2026), 4 mm depois do desenho, do piso do térreo até o ponto mais alto, cotando as
  trocas de material daquele lado (muro, pavimentos N.A, topos de parede, faces de laje/beiral, topo do telhado); a cadeia
  integral faz o papel da linha total; depois dela, à esquerda, o símbolo do nível. Materiais: um "VIZZE_IDENTIFICADOR DE MATERIAL CORTE" por material VISÍVEL (raio a

  partir do plano da fachada: face escondida não conta) em paredes, muros, platibanda, telhado, borda de laje/beiral,

  pingadeira, rufo, guarda-corpo, caixa d'água/boiler; calha com o identificador de calha; **duas colunas**: cada material do lado mais
  próximo, 15 mm por fora da cadeia daquele lado (à esquerda, por fora também do símbolo do nível), na ordem da altura. Na ELEVAÇÃO o identificador lê o material no ponto onde nasce SÓ se nascer sem

  linha de chamada (com ela, o Revit lê em outro ponto e sai vazio ou o material errado): a rotina cria sem linha, confere

  o texto (ponto visível, depois grade 5 × 5 sobre o elemento) e só então põe a linha presa nesse ponto. Portas e janelas

  não (quadro de esquadrias). Contrapiso, grama e calçada não entram. Substitui as chamadas em texto do `06_textos.cs`

  modo fachada no menu.
- **Plantas de folha recortadas no lote** (27/11/2026): planta sem recorte mostra tudo o que há no modelo e um elemento
  distante a deixa com 40–60 m (iluminação do superior com 660 mm a 1:50). `05_recortar_plantas.cs` [margem; "refazer"]
  liga o recorte no lote + 1 m (recorte de anotação a 10 mm) nas plantas gerais de iluminação, tomadas, forro, paginação,
  ar e hidro que estão SEM recorte; as que o arquiteto recortou ficam. Roda sozinho antes de montar essas folhas.
- **Cortes e fachadas: 2 vistas + 2 perspectivas por folha** (resposta nº 2 do arquiteto, 09/12/2026;
  `05_folhas_cortes_fachadas.cs`, menu 7.2b/7.2c): folhas do EXECUTIVO cortes:1, cortes:2, fachadas:1, fachadas:2 (A+B, C+D;
  frontal+posterior, laterais); vistas empilhadas à esquerda, as 2 perspectivas da folha à direita acima do carimbo. As 11
  folhas do projeto padrão não são adotadas. A FACHADA FRONTAL - SEM MURO continua existindo (resposta C7): vai sozinha na
  3ª folha das fachadas (frontal + posterior; laterais; sem muro).
- **Quando não cabe empilhado, grade** (27/11/2026): vistas a 1:50 em grade 2 × 2 com as
  perspectivas na coluna acima do carimbo (x 666–832, y 302–584); folhas gerais com 3+ plantas (iluminação e tomadas de
  dois pavimentos) em 2 colunas, uma linha por pavimento, legendas na coluna acima do carimbo e na faixa ao lado.
- **Nomes que o projeto usa:** cortes podem se chamar só "A".."D" (sem "CORTE"); o campo de pavimentos aceita
  "Térreo, Superior" (vírgula e acento). A mesma legenda só pode estar uma vez em cada folha — a montagem reaproveita.
- **Criar folha cria as vistas que faltam** (regra do arquiteto, 27/11/2026): cada item de folha do menu roda antes
  `05_criar_vistas_folha.cs` [folha; dados] — só cria o que não existe, nunca refaz: plantas do pavimento (`05_plantas.cs`),
  situação (`05_situacao.cs`, se houver lote, rua e esquina), cortes A–D se não houver nenhum, 4 fachadas se não houver
  nenhuma, perspectivas (as laterais precisam só da FACHADA FRONTAL), terra nos cortes, elevações de iluminação e
  ampliações de paginação dos ambientes listados nos campos do menu. Depois a montagem posiciona tudo.
- **Vista que falta é criada, não vira erro** (pedido do Vizze, 09/12/2026): `05_criar_fachadas.cs` cria a planta do
  térreo para hospedar os marcadores quando ela não existe (nível vazio ou inexistente = pavimento mais baixo "PAV. … N.A")
  e só cria as fachadas que faltam; a folha das fachadas completa as 4 do escritório quando o projeto tem só algumas;
  `06_anotar_fachadas.cs` (5.4/5.6) cria as fachadas e `06_anotar_cortes.cs` / `05_terra_cortes.cs` (5.1–5.5) propõem os
  cortes quando não há nenhum, e seguem.
- **Escala de cortes e fachadas = 1:50; 1:75 só quando a 1:50 não couber na folha** (resposta nº 1 do arquiteto,
  09/12/2026). `05_folhas_cortes_fachadas.cs` mede a folha a 1:50 e passa as vistas para 1:75 se não couber; se o modelo de
  vista (VIZZE_CORTE EXECUTIVO, VIZZE_ELEVAÇÃO FACHADA) travar a escala, usa o modelo "<nome> 1-75" quando existir, senão
  avisa. Não altere o modelo de vista. A criação das vistas usa 1:50. Na folha 4/7, se as
  fachadas não cabem empilhadas, `05_montar_folhas.cs` usa **grade 2 × 2** (laterais em cima, frontal e posterior embaixo)
  e as perspectivas na coluna acima do carimbo; se nem assim couber, avisa para dividir em duas folhas.
- **Folha do executivo com 2 pavimentos:** `05_montar_folhas_gerais.cs` agora monta **lado a lado** (plantas no topo,
  legenda à direita, implantação + legenda abaixo, tabelas na base) e só empilha se não couber ("empilhar" força).
- **Implantação executiva:** o template traz hachuras "Área Construída" de outro lote. Rode `02_areas_legenda.cs` com
  `["IMPLANTAÇÃO", "IMPLANTAÇÃO", ""]` (vista e legenda executivas) **e** sem parâmetros (layout), para a proposta e o
  executivo mostrarem as mesmas áreas. Ligue o recorte da implantação e ajuste o `LabelOffset` do viewport para o título
  ficar junto do desenho.
- **Nome da rua:** `06_nome_rua.cs` [rua; asfalto; vistas; "refazer"] — 0,25 m além da borda da calçada, alinhado ao muro
  esquerdo (olhando da rua), "RUA POSSUI PAV. ASFÁLTICA" 7,7 mm de papel para fora; lê sempre da esquerda para a direita ou
  de baixo para cima. O `06_implantacao.cs` fica só para lotes vizinhos, número e recuos (rua vazia = não escreve a rua).
  Vai na implantação **e na planta executiva do térreo**, alinhado com o canto da planta (resposta D4, 09/12/2026); na
  executiva em 2,5 mm (asfalto em 1,5 mm).
- **Textos do layout** (respostas E1–E11, 09/12/2026; menu 1.8): `06_nome_rua.cs` nas plantas LAYOUT +
  `02_textos_layout.cs` [vistas; "refazer"; lado do ralo em m] — PROJEÇÃO BEIRAL, CASA DE GÁS, CASA DE MÁQUINAS h = x,xx m,
  CASCATA (só se houver), "MURO H= x,xx m" (topo do muro − nível CALÇADA) e, em todo banheiro, região de ralo + "ponto do
  ralo" com chamada ao lado do vaso e dentro do box (piso rebaixado, senão chuveiro). Não escreve altura de bancada,
  rótulos de elemento, notas de mobiliário nem especificação de porta. Região 10 × 10 cm `VIZZE_PREENCHIMENTO PRETO`, só no
  layout (aprovado pelo arquiteto, 09/12/2026).
- **Legenda da planta de hidro** (6.6, aprovada 09/12/2026): `06_legenda_hidro.cs` ["refazer"; folhas] duplica uma legenda
  do projeto e monta "LEGENDA HIDRO E GÁS" com água fria, água quente, esgoto e gás (símbolos VIZZE_ pela nomenclatura;
  o que não existir — hoje o esgoto — sai só com o texto e vai para o relatório) e põe nas folhas da planta HIDRO E GÁS. Vaso ou box não achado → relatório.
- **Textos da executiva** (respostas D5 e D6, 09/12/2026, `06_textos.cs` modo `executivo`): rótulos "CASA DE GÁS",
  "PROJEÇÃO BEIRAL" e "CASCATA" (só se existir) em "VIZZE_TEXTO ARIAL 1,8 CINZA", sem chamada; os cinco textos vermelhos
  com chamada da frente (ligação de água e energia, numeração predial, caixa de captação, árvore, acesso externo/laje
  técnica) só onde a rotina acha o elemento — o que faltar vai para o relatório.
- **Recuos: linha + cota + texto** (resposta nº 19 do arquiteto, 09/12/2026): `06_implantacao.cs` desenha cada linha de recuo,
  cota da divisa até ela (VIZZE_COTA EXECUTIVO da escala) e escreve ao longo dela "RECUO FRONTAL 4,00 m" (DE FUNDO, LATERAL
  ESQUERDO, LATERAL DIREITO).
- **Linha de recuo:** `01_linha_recuo.cs` ["frente;esquerda;direita;fundo"; "conferir"|"ajustar"] — tabela lado × informado
  × desenhado; com recuos 0 recria a linha sobre o lote; com recuos ≠ 0 diz quanto mover cada lado no esboço.
- O arquivo aberto pode ser o **backup** (`<projeto>.000N.rvt`): compare com o `.rvt` principal e o `.skill.json` antes de
  começar. O usuário pode trocar a janela ativa do Revit no meio do trabalho: localize sempre o documento pelo caminho.

## Checklist executivo do escritório
`references/checklist-executivo.md` liga cada item do checklist unificado do escritório à skill: o que ela **faz**, o que ela
**confere** (aponta no relatório das fases 3 e 10) e o que é da **equipe**. Use-o para responder "isso a skill faz?" e, ao fim de
cada fase, para lembrar a equipe dos itens manuais daquela etapa.

## Três camadas (não misture)
- **Método** (esta skill): fases, regras, scripts. Igual para todos os escritórios.
- **Perfil do escritório**: `config/escritorio.json`. Nome, prefixo, responsáveis, carimbos, caminhos. Nunca escreva dados de um escritório no código.
- **Dados do projeto**: Informações do projeto no .rvt + `<projeto>.skill.json` ao lado do arquivo (estado das fases).

## Regras que valem em todas as fases
1. **Teste a conexão com o Revit antes de cada fase** (`scripts/00_preflight.cs`). Se falhar, oriente: ligar o servidor do MCP na aba de suplementos, fechar caixas de diálogo abertas no Revit, aguardar carregamento. Não siga sem conexão.
2. **Nunca trabalhe no arquivo de um projeto em andamento de outra pessoa nem no template master.** Projetos novos nascem de uma cópia local do master.
3. **Servidor é lento:** não abra, crie nem salve arquivos .rvt/.rte grandes pela rede durante o trabalho. Use a cópia local do template (`01_preparar_template_local.cs`) e salve o projeto onde o perfil indicar.
4. **Nada é salvo sem confirmação** do usuário. Toda alteração em transação nomeada ("Skill: …"), reversível pelo Desfazer.
5. **Localize documentos pelo caminho exato**, nunca pelo "documento ativo", quando houver mais de um arquivo aberto no Revit.
6. Execute scripts com `send_code_to_revit`. Operações longas (salvar, copiar) podem passar de 80 s: espere e confirme o resultado com uma consulta curta antes de repetir qualquer coisa.
7. A API do Revit **não edita rótulos de famílias** (carimbos, identificadores). Se for preciso, peça ao usuário ou use o controle da tela com permissão.
8. **Avisos do Revit travam o MCP.** Um aviso (ex.: "inserções se sobrepõem") abre uma janela modal e a chamada fica sem resposta até alguém clicar. Envie todo script que cria ou altera elementos envolvido neste bloco, que apaga os avisos (erros continuam aparecendo):
   ```
   EventHandler<Autodesk.Revit.DB.Events.FailuresProcessingEventArgs> __avisos = (__s, __e) => { __e.GetFailuresAccessor().DeleteAllWarnings(); };
   document.Application.FailuresProcessing += __avisos;
   try {
     <código do script>
   } finally { document.Application.FailuresProcessing -= __avisos; }
   ```
   Se mesmo assim o Revit parar de responder, peça para olhar a tela (controle do computador) e confirme a janela com o usuário.
9. **Ambientes são sempre sugestão, nunca imposição.** Ao receber o modelo (fase 1) e na conferência (fase 3), confira os
   ambientes de cada pavimento. Se houver circuito fechado sem ambiente, ambiente sem nome, "A DEFINIR" ou nome fora do padrão
   (minúsculas, número colado no nome), **pergunte ao projetista: "Posso colocar/sugerir os nomes dos ambientes?"**. Com o sim,
   rode `03_criar_ambientes.cs` em modo `"propor"` (transação desfeita), mostre a lista numerada (circuito, pavimento, nome
   sugerido, área) e só rode `"aplicar"` com os nomes que o projetista aprovar ou corrigir. Sem o sim, registre a pendência e siga.
10. **Nunca desfaça montagens (assemblies) por script** — o Revit pede confirmação numa janela modal ("a exclusão desta montagem removerá todas as vistas associadas"). Apagar uma vista de montagem é seguro.
11. **Rode as rotinas pelo suplemento VZ Executivo quando ele estiver carregado** (seção "Suplemento VZ Executivo");
    senão, **pelo carregador, direto do disco** (`scripts/_carregador.cs`): `send_code_to_revit` com o código do
    carregador e `parameters = [caminho do .cs na pasta-base, parâmetros do script…]`. O Revit já tem o Roslyn carregado
    (o próprio MCP usa); o carregador compila o arquivo, roda e apaga os avisos (regra 8). Não cole scripts de 40 kB na
    chamada. Salvar pela rede passa de 80 s: espere ~60 s e confira com `document.IsModified` antes de repetir.
12. **O lote pode mudar no meio do trabalho** (a equipe redesenha a linha de divisa). No início de cada sessão e antes de
    cotar, releia as linhas de propriedade (medidas, área, Comentários) e compare com o `<projeto>.skill.json`; se mudou,
    atualize "Área do lote", hachuras, cotas, recortes e índices — e avise no relatório.
13. **Comentário `//` nunca no meio de uma linha com código depois** (ele engole o resto da linha e o script não compila ou
    perde lógica). Use `/* … */` ou ponha o comentário no fim da linha. Depois de editar um script, compile todos pelo
    carregador antes de levar ao pacote.

## Fases
| # | Fase | Referência | Status |
|---|---|---|---|
| 0 | Pré-voo | `references/fases/00-pre-voo.md` | pronta |
| 1 | Recebimento do projeto modelado (dados do carimbo, estado da skill) | `references/fases/01-abertura.md` | pronta |
| 2 | Planta de layout: anotação e folha de proposta (+ `02_desenhar_lote.cs` quando não há linhas de propriedade); cotas do lote nos 4 lados (`02_cotas_lote.cs`); hachuras de área e legenda automática (`02_areas_legenda.cs`); cotas de todos os lados das hachuras e rua (`06_implantacao_hachuras.cs`); folha única (`02_proposta_folha_unica.cs`); norte dentro das vistas (`06_norte_vistas.cs`); linha de recuo (`01_linha_recuo.cs`) | `references/fases/02-proposta.md` + seções "Planta de layout" e "Área construída" acima | pronta — testada na referência, no piloto e no projeto teste de 2 pavimentos (18/11/2026) |
| 3 | Conferência do modelo + regras de projeto do checklist (corrige o que o arquiteto aprovar) | `references/fases/03-conferencia.md` | pronta — testada no projeto de referência |
| 4 | Ambientes de portas e janelas, nomes de ambientes | `references/fases/04-ambientes.md` | pronta — testada no projeto de referência |
| 5 | Vistas e folhas do caderno ARQ (1/N a N/N; 7 folhas numa casa térrea); terra nos cortes e nível da calçada (`05_terra_cortes.cs`) | `references/fases/05-vistas.md` | pronta — testada no projeto de referência |
| 6 | Anotação: identificadores, níveis, cotas em 3 escalas, paisagismo oculto (`06_anotar_planta.cs`); cotas por prancha e eixos hidrossanitários (`06_cotar_pranchas.cs`); textos, paginação, ar e hidro (`06_textos.cs`); implantação e recuos (`06_implantacao.cs`); elementos externos em proposta (`06_elementos_externos.cs`); projeções tracejadas (`06_projecoes.cs`); meio-fio, sarjeta e rebaixo com família gerada (`06_meio_fio.cs`); acessos (`06_acessos.cs`); norte dentro das vistas (`06_norte_vistas.cs`); identificadores no eixo da parede (`06_identificadores_eixo.cs`); nome da rua (`06_nome_rua.cs`); calhas (`06_calhas.cs`) | `references/fases/06-anotacao.md` | pronta — testada no projeto de referência |
| 7 | Tabelas (vêm do template; dados das fases 3 e 4; ABERTURA/MATERIAL, larguras e formato: `07_tabelas_esquadrias.cs`) | `references/fases/07-tabelas.md` | pronta |
| 8 | Carimbo: dados, áreas e índices (`02_areas_legenda.cs` de novo, com o modelo final, + `08_regioes_areas.cs` + `calcular_areas_indices.cs`), QR code (`08_qrcode.cs`) | `references/fases/08-folhas-carimbo.md` | pronta — validada na referência e no piloto |
| 9 | Caderno DET (montagens + folhas A3; bancadas em até 2 A3, reduzindo a escala se precisar — resposta nº 15 + C10, menu 9.1; cotas L × H das esquadrias e da pedra automáticas — resposta nº 22, `09_cotas_detalhes.cs`, menu 9.2/9.3) | `references/fases/09-caderno-det.md` | pronta — testada no projeto de referência (telhado manual) |
| 10 | Conferência final (`10_conferencia_final.cs`, menu 8.1, só leitura): bloqueios, checklist e as regras do arquiteto de 09/12 por ação do menu, cada uma com OK/FALTA/NÃO SE APLICA/CONFERIR À MÃO, motivo e item que resolve | `references/fases/10-conferencia-final.md` | pronta — regras de 09/12 acrescentadas (ainda não testadas em projeto) |
| 11 | Emissão | `references/fases/11-emissao.md` | pronta — testada no projeto de referência |

## Como começar uma conversa
1. Leia `config/escritorio.json`. Se não existir ou estiver com marcadores `<<…>>`, faça primeiro o cadastro do escritório (ver `references/perfil-escritorio.md`).
2. Rode a fase 0.
3. Pergunte qual é o **projeto modelado** a detalhar (caminho do .rvt) e se é o **início do detalhamento** (fase 1) ou uma
   **retomada** (leia `<projeto>.skill.json` e continue da fase registrada). Pergunte também quantos pavimentos a casa tem.
4. Logo após receber o modelo, aplique a regra 9 (ambientes como sugestão) antes de seguir para a fase 2.
5. Ao fim de cada fase, grave o estado em `<projeto>.skill.json` e diga ao usuário qual é a próxima fase.

## Referências
- `references/questionario-abertura.md` — perguntas da abertura e onde cada resposta é gravada
- `references/perfil-escritorio.md` — campos do perfil do escritório
- `references/parametros.md` — parâmetros compartilhados da skill (GUIDs fixos)
- `references/receitas-pranchas.md` — conteúdo de cada prancha (do projeto de referência)
- `references/checklist-executivo.md` — checklist executivo do escritório × o que a skill faz, confere ou deixa com a equipe
- `references/relatorio-piloto.md` — piloto num projeto novo: o que foi corrigido e pendências do template master
- `scripts/` — rotinas C# para o MCP do Revit

**Manutenção do template:** `scripts/00_limpar_template.cs` (relatório; limpeza só numa cópia do master — ver `references/relatorio-piloto.md`).