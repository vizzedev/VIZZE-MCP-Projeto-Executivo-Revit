# Padrão do escritório por ação

Regras deduzidas do projeto padrão do escritório (cliente). As fontes são a leitura direta do modelo (vistas, famílias,
tipos, textos e posições), feita em 09/12/2026, e um check de 3 revisões por tipo de vista, todos sem divergência no
fechamento. Cada arquivo corresponde a **uma ação** da vista, numerada como no menu (`addin/menu.json`). As propostas
de ação nova têm código provisório e `PROPOSTA` no nome.

**Confirmado pelo arquiteto em 09/12/2026:**
- 1.1: cota interna de parede a parede, folga de 1,5 mm, junto às paredes de baixo e da direita;
- 1.4 e 3.1: nível na área seca e no box, e nos demais só fora de 0,00;
- 1.7, 2.3, 3.6 e 4.3: norte no canto superior direito.

O script dessas regras está no PR #10 (`claude/regras-layout-vizze`).

**Situação do resto:** é *deduzido* e precisa de aprovação do arquiteto. O SKILL.md e os scripts **não foram
alterados**. Cada arquivo marca o que **confirma**, **corrige**, **acrescenta** ou **contradiz** o SKILL.md ou o
script atual, cita a linha e lista as perguntas para o arquiteto.

Formato da regra: `QUANDO [gatilho] → COLOCAR [família : tipo] → EM [posição: mm no papel e m no modelo] → REFERENCIADO A
[elemento/face] → DEPOIS DE [dependência]; SE [variação] → [ajuste]`.

## Nomes de tipo (resolvido pelo PR #11)
O achado anterior era: os scripts procuravam tipos **VZ-…**, o template do escritório usava **VIZZE_…**, e, sem achar
o nome, o script pegava o primeiro tipo da categoria sem avisar.

O PR #11 (`claude/nomenclatura`) resolve isso:
- define um nome canônico para cada tipo, família, material, filtro e modelo de vista
  (`config/nomenclatura.json`, `references/nomenclatura.md`);
- renomeia o template base para esses nomes;
- atualiza os scripts para procurar o nome canônico.

Nestes arquivos o nome vem sempre no canônico, com o nome que o projeto padrão usa entre parênteses quando é
diferente. Exemplo: `VIZZE_COTA EXECUTIVO 1-50` (no padrão: `VIZZE_Cota Executivo`).

**Decidido pelo arquiteto em 09/12/2026:**
- **Prefixo único `VIZZE_`** em todos os nomes, o mesmo dos outros elementos do template.
- **Grama e terra unificados**: `VIZZE_GRAMA` e `VIZZE_TERRA` substituem GRAMA, VERDE GRAMA, VIZZE_GRAMA VERDE, TERRA,
  EARTH e VZ-Terra.
- **Os filtros com código de disciplina** (ARQ__, ELE__, …) ficam como estão.
- **O projeto padrão não é alterado.** Só o template base muda. O projeto padrão é lido, nunca salvo.

## Índice

### 1. Layout
| Ação | Arquivo | Situação frente ao SKILL.md / script |
|---|---|---|
| 1.1 Cotas internas | [1-layout/1.1-cotas-internas.md](1-layout/1.1-cotas-internas.md) | contradiz (0,05 m × 0,20 m; os dois lados), corrige (tipo), acrescenta (cotas de posição VIZZE_COTA EXECUTIVO 1-50) | **CONFIRMADO 09/12** —
| 1.2 Cotas externas do lote | [1-layout/1.2-cotas-externas-lote.md](1-layout/1.2-cotas-externas-lote.md) | contradiz (planta de layout sem cota do lote), corrige (0,61 m na implantação; tipo) |
| 1.3 Identificação de ambientes | [1-layout/1.3-identificacao-ambientes.md](1-layout/1.3-identificacao-ambientes.md) | confirma (tipo com perímetro), acrescenta (desviar de móveis; externos sem identificador) |
| 1.4 Níveis dos pisos | [1-layout/1.4-niveis-dos-pisos.md](1-layout/1.4-niveis-dos-pisos.md) | confirma (1,4 mm abaixo do identificador), contradiz (só onde o piso ≠ 0,00; dois nos WCs), corrige (tipo) | **CONFIRMADO 09/12** —
| 1.5 Linha de recuo | [1-layout/1.5-linha-de-recuo.md](1-layout/1.5-linha-de-recuo.md) | sem ocorrência no padrão |
| 1.6 Linhas de projeção | [1-layout/1.6-linhas-de-projecao.md](1-layout/1.6-linhas-de-projecao.md) | confirma (tracejado, ARIAL 1,8), corrige (estilo do beiral; tipo), contradiz (texto girado) |
| 1.7 Norte | [1-layout/1.7-norte-layout.md](1-layout/1.7-norte-layout.md) | confirma (dentro da vista, ~18 mm), contradiz (quina dos fundos, não a da rua), corrige (família) | **CONFIRMADO 09/12** —
| 1.8 Textos do layout (proposta) | [1-layout/1.8-textos-layout-PROPOSTA.md](1-layout/1.8-textos-layout-PROPOSTA.md) | acrescenta |
| 1.9 Acesso no layout (proposta) | [1-layout/1.9-acesso-layout-PROPOSTA.md](1-layout/1.9-acesso-layout-PROPOSTA.md) | acrescenta; contradiz (na rua, não na calçada) |

### 2. Implantação
| Ação | Arquivo | Situação frente ao SKILL.md / script |
|---|---|---|
| 2.1 Hachuras e legenda | [2-implantacao/2.1-hachuras-e-legenda.md](2-implantacao/2.1-hachuras-e-legenda.md) | confirma (ordem, legenda, fórmulas da caixa de captação, permeável = grama), corrige (nomes dos tipos), acrescenta (bloco da caixa de captação) |
| 2.2 Rua, vizinhos, número e recuos | [2-implantacao/2.2-rua-vizinhos-numero-recuos.md](2-implantacao/2.2-rua-vizinhos-numero-recuos.md) | contradiz (rua só no layout; recuos como cotas azuis, não linhas), corrige (2,06 m além da guia; texto dos vizinhos) |
| 2.3 Norte | [2-implantacao/2.3-norte-implantacao.md](2-implantacao/2.3-norte-implantacao.md) | contradiz (quina dos fundos), corrige (8–12 mm além das cotas) | **CONFIRMADO 09/12** —
| 2.4 Cotas das hachuras | [2-implantacao/2.4-cotas-das-hachuras.md](2-implantacao/2.4-cotas-das-hachuras.md) | contradiz (layout: por fora, a 0,43 m; executiva: cadeias de divisa a divisa), corrige (tipos) |
| 2.5 Árvores (proposta) | [2-implantacao/2.5-arvores-implantacao-PROPOSTA.md](2-implantacao/2.5-arvores-implantacao-PROPOSTA.md) | acrescenta |

### 3. Plantas de pavimento (executivo)
| Ação | Arquivo | Situação |
|---|---|---|
| 3.1 Anotação da planta | [3-pavimento/3.1-anotacao-da-planta.md](3-pavimento/3.1-anotacao-da-planta.md) | confirma (3 linhas externas), corrige (4,3/10/15,6 mm; tipos), contradiz (cotas internas existem; todos os ambientes com nível) | **CONFIRMADO 09/12** —
| 3.2 Identificadores no eixo | [3-pavimento/3.2-identificadores-no-eixo.md](3-pavimento/3.2-identificadores-no-eixo.md) | confirma |
| 3.3 Projeções | [3-pavimento/3.3-projecoes-tracejadas.md](3-pavimento/3.3-projecoes-tracejadas.md) | corrige (estilos), acrescenta (projeção azul de enterrados) |
| 3.4 Meio-fio | [3-pavimento/3.4-meio-fio-sarjeta-rebaixo.md](3-pavimento/3.4-meio-fio-sarjeta-rebaixo.md) | contradiz (meio-fio simples, sem rebaixo modelado) |
| 3.5 Textos | [3-pavimento/3.5-textos-planta-executiva.md](3-pavimento/3.5-textos-planta-executiva.md) | corrige (rua 2,5 mm a ~1,9 m da guia), acrescenta (pontos de ligação com chamada) |
| 3.6 Norte | [3-pavimento/3.6-norte-executivo.md](3-pavimento/3.6-norte-executivo.md) | contradiz (quina dos fundos), corrige (3–5 mm além das cotas) | **CONFIRMADO 09/12** —
| 3.7 Tabelas | [3-pavimento/3.7-tabelas-de-esquadrias.md](3-pavimento/3.7-tabelas-de-esquadrias.md) | confirma (campos e posição), corrige (larguras de coluna) |
| 3.8 Acessos | [3-pavimento/3.8-simbolos-de-acesso.md](3-pavimento/3.8-simbolos-de-acesso.md) | confirma (na calçada), corrige (ponta na divisa, centrado no portão) |
| 3.9 Cotas internas do executivo (proposta) | [3-pavimento/3.9-cotas-internas-executivo-PROPOSTA.md](3-pavimento/3.9-cotas-internas-executivo-PROPOSTA.md) | contradiz o script (que as apaga) |
| 3.10 Identificador de bancadas (proposta) | [3-pavimento/3.10-identificador-bancadas-PROPOSTA.md](3-pavimento/3.10-identificador-bancadas-PROPOSTA.md) | acrescenta |
| 3.11 Caimento de piso (proposta) | [3-pavimento/3.11-caimento-de-piso-PROPOSTA.md](3-pavimento/3.11-caimento-de-piso-PROPOSTA.md) | acrescenta |

### 4. Cobertura
| Ação | Arquivo | Situação |
|---|---|---|
| 4.1 Cotas | [4-cobertura/4.1-cotas-da-cobertura.md](4-cobertura/4.1-cotas-da-cobertura.md) | contradiz (cadeias por dentro, não nas 4 faces) |
| 4.2 Textos das águas | [4-cobertura/4.2-textos-das-aguas.md](4-cobertura/4.2-textos-das-aguas.md) | contradiz (texto Effra, não identificador de telhado) |
| 4.3 Norte | [4-cobertura/4.3-norte-cobertura.md](4-cobertura/4.3-norte-cobertura.md) | contradiz (quina dos fundos) | **CONFIRMADO 09/12** —
| 4.4 Calhas | [4-cobertura/4.4-calhas.md](4-cobertura/4.4-calhas.md) | contradiz (só texto, sem identificador nem faixa) |
| 4.5 Inclinação | [4-cobertura/4.5-inclinacao-e-tipo-de-telhado.md](4-cobertura/4.5-inclinacao-e-tipo-de-telhado.md) | confirma (30 % cerâmica, 8–10 % metálica), corrige (família) |
| 4.6 Projeções na cobertura (proposta) | [4-cobertura/4.6-projecoes-cobertura-PROPOSTA.md](4-cobertura/4.6-projecoes-cobertura-PROPOSTA.md) | acrescenta |

### 5. Cortes e fachadas
Escalas do padrão: cortes longos e fachadas a **1:75**, cortes curtos a 1:50. O SKILL.md:340 diz que cortes e
fachadas são sempre 1:50 (ver [divergencias.md](divergencias.md)).

| Ação | Arquivo | Situação |
|---|---|---|
| 5.1 Terra e nível da calçada | [5-cortes-fachadas/5.1-terra-e-nivel-da-calcada.md](5-cortes-fachadas/5.1-terra-e-nivel-da-calcada.md) | contradiz (base 1,75 m abaixo do osso, não na calçada), confirma (topo no N.O) |
| 5.2 Cotas verticais dos cortes | [5-cortes-fachadas/5.2-cotas-verticais-dos-cortes.md](5-cortes-fachadas/5.2-cotas-verticais-dos-cortes.md) | contradiz (cadeias por ambiente, não integrais), corrige (3,4 mm; tipo) |
| 5.3 Identificação nos cortes | [5-cortes-fachadas/5.3-identificacao-nos-cortes.md](5-cortes-fachadas/5.3-identificacao-nos-cortes.md) | confirma (Descrição do material), contradiz (calha e caixa d'água em texto vermelho), corrige (família) |
| 5.4 Materiais nas fachadas | [5-cortes-fachadas/5.4-materiais-nas-fachadas.md](5-cortes-fachadas/5.4-materiais-nas-fachadas.md) | contradiz (coluna à esquerda na frontal), confirma (um por material, sem esquadrias) |
| 5.5 Ambientes e níveis nos cortes | [5-cortes-fachadas/5.5-ambientes-e-niveis-nos-cortes.md](5-cortes-fachadas/5.5-ambientes-e-niveis-nos-cortes.md) | contradiz (nível com chamada à direita, identificadores numa linha a ~13 mm), corrige (famílias) |
| 5.6 Níveis e cotas das fachadas | [5-cortes-fachadas/5.6-niveis-e-cotas-das-fachadas.md](5-cortes-fachadas/5.6-niveis-e-cotas-das-fachadas.md) | contradiz (não há cotas dos dois lados; total dentro), confirma (sequência e níveis) |
| 5.7 Hachura cinza (proposta) | [5-cortes-fachadas/5.7-hachura-cinza-cortes-fachadas-PROPOSTA.md](5-cortes-fachadas/5.7-hachura-cinza-cortes-fachadas-PROPOSTA.md) | acrescenta |

### 6. Elétrica, iluminação, forro e paginação
Todas as plantas a 1:50; legendas a 1:25 (tomadas, paginação) e 1:50 (forro).

| Ação | Arquivo | Situação |
|---|---|---|
| 6.1 Cotas das tomadas | [6-eletrica-forro-paginacao/6.1-cotas-das-tomadas.md](6-eletrica-forro-paginacao/6.1-cotas-das-tomadas.md) | contradiz (um trecho até a referência mais próxima, não cadeia de parede a parede), corrige (tipo) |
| 6.2 Cotas da iluminação | [6-eletrica-forro-paginacao/6.2-cotas-da-iluminacao.md](6-eletrica-forro-paginacao/6.2-cotas-da-iluminacao.md) | confirma (parede → luminária → parede pela fileira), acrescenta (marcenaria como limite) |
| 6.3 Textos de tomadas e iluminação | [6-eletrica-forro-paginacao/6.3-textos-de-tomadas-e-iluminacao.md](6-eletrica-forro-paginacao/6.3-textos-de-tomadas-e-iluminacao.md) | acrescenta (número de comando luminária ↔ tecla), contradiz (1,0 mm sem chamada, h em cm) |
| 6.4 Textos do forro | [6-eletrica-forro-paginacao/6.4-textos-do-forro.md](6-eletrica-forro-paginacao/6.4-textos-do-forro.md) | corrige ("NOME / FORRO H: 2,70m" com fundo, sem identificador) |
| 6.4b Cotas do forro (proposta) | [6-eletrica-forro-paginacao/6.4b-cotas-do-forro-PROPOSTA.md](6-eletrica-forro-paginacao/6.4b-cotas-do-forro-PROPOSTA.md) | acrescenta |
| 6.5 Paginação | [6-eletrica-forro-paginacao/6.5-paginacao.md](6-eletrica-forro-paginacao/6.5-paginacao.md) | contradiz (símbolos + legenda + seta, não texto "PISO …"), confirma (ampliações das áreas molhadas) |
| 6.5b Cotas e níveis da paginação (proposta) | [6-eletrica-forro-paginacao/6.5b-cotas-e-niveis-da-paginacao-PROPOSTA.md](6-eletrica-forro-paginacao/6.5b-cotas-e-niveis-da-paginacao-PROPOSTA.md) | acrescenta |
| 6.6 Pontos de água e gás na planta de tomadas (proposta) | [6-eletrica-forro-paginacao/6.6-pontos-hidraulicos-na-planta-eletrica-PROPOSTA.md](6-eletrica-forro-paginacao/6.6-pontos-hidraulicos-na-planta-eletrica-PROPOSTA.md) | acrescenta |

### Detalhamentos e caderno de pintura (folhas 1/5 a 5/5 do detalhamento)

| Ação | Arquivo | Situação |
|---|---|---|
| Detalhamento de esquadrias (proposta) | [6d-detalhamentos-e-pintura/esquadrias-PROPOSTA.md](6d-detalhamentos-e-pintura/esquadrias-PROPOSTA.md) | confirma (montagem por marca, topo + face, 1:50), acrescenta (cotas L × H, marca no centro) |
| Detalhamento de bancadas (proposta) | [6d-detalhamentos-e-pintura/bancadas-PROPOSTA.md](6d-detalhamentos-e-pintura/bancadas-PROPOSTA.md) | contradiz (1:50, não 1:25; 2 elevações), acrescenta (cotas da pedra) |
| Caderno de pintura (proposta) | [6d-detalhamentos-e-pintura/caderno-de-pintura-PROPOSTA.md](6d-detalhamentos-e-pintura/caderno-de-pintura-PROPOSTA.md) | acrescenta (símbolo numerado por face + legenda cor/fabricante) |

### 7. Folhas (gabarito de montagem)
Coordenadas em mm a partir do canto inferior esquerdo do carimbo. Substitui, onde diverge, o [gabarito-folhas.md](../gabarito-folhas.md) do projeto de referência anterior.

| Ação | Arquivo | Situação |
|---|---|---|
| Regras comuns (carimbo, títulos, conteúdo, numeração) | [7-folhas/7-regras-comuns-das-folhas.md](7-folhas/7-regras-comuns-das-folhas.md) | confirma (VISTAS e i/N), acrescenta (carimbo DETALHES 7–11; conteúdo em texto), corrige (DETALHAMENTO i/5) |
| 7.0 Folha da proposta | [7-folhas/7.0-folha-da-proposta.md](7-folhas/7.0-folha-da-proposta.md) | confirma, acrescenta (implantação de layout) |
| 7.1 Folha do executivo | [7-folhas/7.1-folha-do-executivo.md](7-folhas/7.1-folha-do-executivo.md) | confirma (arranjo), corrige (posições das legendas e tabelas) |
| 7.2 Folha da cobertura | [7-folhas/7.2-folha-cobertura.md](7-folhas/7.2-folha-cobertura.md) | contradiz (1:50 e maquetes, sem situação) |
| 7.2b Folhas dos cortes | [7-folhas/7.2b-folhas-dos-cortes.md](7-folhas/7.2b-folhas-dos-cortes.md) | contradiz (3 cortes a 1:75 numa folha; 2 a 1:50 na outra) |
| 7.2c Folhas das fachadas | [7-folhas/7.2c-folhas-das-fachadas.md](7-folhas/7.2c-folhas-das-fachadas.md) | contradiz (3 fachadas na 1ª; perspectiva embaixo), acrescenta (frontal sem muro) |
| 7.3 Folhas de tomadas e iluminação | [7-folhas/7.3-folhas-de-tomadas-e-iluminacao.md](7-folhas/7.3-folhas-de-tomadas-e-iluminacao.md) | contradiz (uma folha para cada, 1:50) |
| 7.3b Folha do forro | [7-folhas/7.3b-folha-do-forro.md](7-folhas/7.3b-folha-do-forro.md) | contradiz (sem elevações de iluminação) |
| 7.3d Folhas da paginação | [7-folhas/7.3d-folhas-da-paginacao.md](7-folhas/7.3d-folhas-da-paginacao.md) | confirma (linha por ambiente molhado), corrige (até 6 elevações; 1:50; folha própria) |
| 7.6 QR code / 7.7 folhas vazias | [7-folhas/7.6-qr-code-e-7.7-folhas-vazias.md](7-folhas/7.6-qr-code-e-7.7-folhas-vazias.md) | sem dado no padrão |
| 7.8 Folhas do detalhamento A3 | [7-folhas/7.8-folhas-do-detalhamento-A3.md](7-folhas/7.8-folhas-do-detalhamento-A3.md) | confirma (portas, janelas, bancadas + tabelas), acrescenta (caderno de pintura) |

Todas as divergências, em ordem de impacto e com uma pergunta objetiva cada, estão em [divergencias.md](divergencias.md).
