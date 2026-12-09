# Nomenclatura única do escritório

Convenção: **prefixo `VIZZE_`**, sem ponto na frente, MAIÚSCULAS com acento, descrição pela função e escala no fim
quando houver (`VIZZE_COTA EXECUTIVO 1-50`). Textos: `VIZZE_TEXTO <FONTE> <tamanho> <COR>` (+ `NEGRITO`, `COM FUNDO` quando opaco).
Estilos de legenda (`VIZZE_LEGENDA …`) mantêm o nome pela função.

Fontes: cópia local do template master (só leitura), projeto padrão (só leitura) e `grep` dos nomes nos scripts.
Gerado por `skills_analise/nomenclatura.py`. A tabela que o script de renomear lê é `config/nomenclatura_tabela.tsv`;
as chaves por função para os scripts estão em `config/nomenclatura.json`.

**Fica como está** (de terceiros ou do sistema): estilos de cota e tipos do Revit ("Estilo de cota linear", "Sloped",
"Horizontal"), estilos de linha entre `< >`, famílias `M_…`, padrões de preenchimento e de linha do Revit, filtros por
disciplina `ACB__`, `ARQ__`, `ELE__`… (já seguem um código próprio), organizações do navegador (os scripts
05_folha_destino, 05_limpar_folhas e 09_montar_folhas_det procuram "GRUPO VIZZE" e "VISTAS"), família "TITULO VIEWPORT :
CASTRO_…" (de terceiro). Materiais e tipos de parede, piso, forro e telhado do escritório também entram (pedido do Vizze, 09/12).

## Resultado no template (09/12/2026)

Rodei `scripts/00_padronizar_nomes.cs` na **cópia local** do template master (o master da rede não foi tocado):
simulação com 673 nomes a mudar e 0 conflitos; aplicado e salvo como `TEMPLATE_MASTER_v2.rte` na pasta local
(8 tipos de cota, 3 cotas de ponto, 13 tipos de texto, 298 famílias, 233 tipos de família, 21 regiões, 16 estilos de
linha, 9 padrões de preenchimento, 1 padrão de linha, 49 modelos de vista, 19 filtros, 3 tipos de vista).
Conferido depois de salvar: nenhuma família, tipo de anotação, região, estilo ou modelo de vista com `VZ-` ou ponto na
frente. Na segunda passada (resto do modelo) entraram materiais e tipos de parede, piso, forro e telhado. Nenhuma borda de região preenchida
usava os estilos de linha recriados. Os scripts já aceitam os nomes novos (ver Scripts).

**Segunda passada (resto do modelo):** +130 no v2 — 97 materiais, 8 tipos de parede, 22 de piso, 3 de forro. Ficaram com o
nome antigo 7 pares de materiais duplicados (mesmo material com `.ACABAMENTO_…`/`.SUBSTRATO_…` e `VZ-Acabamento …`/
`VZ-Substrato …`, e `VIZZE_Vidro`/`VZ-Vidro`): é preciso escolher qual fica antes de unificar (ver Conflitos).

## Scripts

Os scripts já leem a nomenclatura nova (09/12/2026): cada rotina procura primeiro o nome `VIZZE_` e depois os antigos,
na ordem de `config/nomenclatura.json`; quando só acha um nome antigo, usa e avisa no relatório ("nome antigo em uso").
Sem o json por perto (usuários que recebem as rotinas pelo suplemento), vale a mesma lista escrita dentro do script.
Modelos de vista são comparados sem o prefixo (`VZ-PLANTA BAIXA EXECUTIVO`, `.VIZZE_PLANTA BAIXA_Executivo` e
`VIZZE_PLANTA BAIXA EXECUTIVO` são o mesmo modelo). Carimbos são procurados sem diferenciar maiúsculas. O que as rotinas
criam (região do lote, hachura, estilo de recuo, família do meio-fio) já nasce com o nome novo. O v2 vale só na
máquina do arquiteto; a troca do master da rede fica para o final das demais rotinas (decisão de 09/12/2026).

## Resumo da tabela

| Classe | Nomes que mudam |
|---|---|
| Tipo de cota | 13 |
| Cota de ponto | 5 |
| Tipo de texto | 48 |
| Família | 384 |
| Tipo de família | 321 |
| Região preenchida | 53 |
| Estilo de linha | 23 |
| Padrão de preenchimento | 9 |
| Padrão de linha | 1 |
| Modelo de vista | 86 |
| Filtro | 31 |
| Tipo de vista | 11 |
| Material | 176 |
| Tipo de parede | 21 |
| Tipo de piso | 49 |
| Tipo de forro | 3 |
| Tipo de telhado | 6 |
| Esquema de área | 4 |
| **Total** | **1244** |

## Conflitos (decidir antes de renomear no projeto)

| Classe | Antigo | Novo | Onde |
|---|---|---|---|
| Tipo de cota | COTA 1-50 Azul | VIZZE_COTA AZUL 1-50 | CONFLITO no projeto padrão com: COTA 1-50 Azul 2 |
| Tipo de cota | COTA 1-50 Azul 2 | VIZZE_COTA AZUL 1-50 | CONFLITO no projeto padrão com: COTA 1-50 Azul |
| Tipo de texto | 1.5m Arial 2 | VIZZE_TEXTO ARIAL 1,0 VERMELHO | Arial 1.0 mm 132,0,0; CONFLITO no projeto padrão com: ARIAL 1,0mm VERMELHA |
| Tipo de texto | ARIAL 1,0mm VERMELHA | VIZZE_TEXTO ARIAL 1,0 VERMELHO | Arial 1.0 mm 175,0,0; CONFLITO no projeto padrão com: 1.5m Arial 2 |
| Tipo de texto | 1.5mm Arial | VIZZE_TEXTO ARIAL 1,5 PRETO | Arial 1.5 mm 0,0,0; CONFLITO no projeto padrão com: ARIAL 1,5mm PRETO |
| Tipo de texto | ARIAL 1,5mm PRETO | VIZZE_TEXTO ARIAL 1,5 PRETO | Arial 1.5 mm 0,0,0; CONFLITO no projeto padrão com: 1.5mm Arial |
| Tipo de texto | 2mm Montserrat_Cinza | VIZZE_TEXTO MONTSERRAT 2,0 CINZA | Montserrat 2.0 mm 40,40,40; CONFLITO no projeto padrão com: ARIAL 2mm CINZA |
| Tipo de texto | ARIAL 2mm CINZA | VIZZE_TEXTO MONTSERRAT 2,0 CINZA | Montserrat 2.0 mm 51,51,51; CONFLITO no projeto padrão com: 2mm Montserrat_Cinza |
| Família | CABEÇA DE NÍVEL | VIZZE_CABEÇA DE NÍVEL | CONFLITO no projeto padrão: "VIZZE_CABEÇA DE NÍVEL" já existe |
| Família | ELEVAÇÃO DE FACHADAS | VIZZE_ELEVAÇÃO DE FACHADAS | CONFLITO no projeto padrão: "VIZZE_ELEVAÇÃO DE FACHADAS" já existe |
| Família | Extremidade de Corte superior | VIZZE_EXTREMIDADE DE CORTE SUPERIOR | CONFLITO no projeto padrão com: VZ-Extremidade de Corte Superior; CONFLITO no projeto padrão: "VIZZE_EXTREMIDADE DE CORTE SUPERIOR" já existe |
| Família | VZ-Extremidade de Corte Superior | VIZZE_EXTREMIDADE DE CORTE SUPERIOR | CONFLITO no projeto padrão com: Extremidade de Corte superior; CONFLITO no projeto padrão: "VIZZE_EXTREMIDADE DE CORTE SUPERIOR" já existe |
| Família | VIZZE_PAGINAÇÃO DE PISO | VIZZE_SETA PAGINAÇÃO DE PISO | CONFLITO no projeto padrão com: VIZZE_Paginação de piso1 |
| Família | VIZZE_Paginação de piso1 | VIZZE_SETA PAGINAÇÃO DE PISO | CONFLITO no projeto padrão com: VIZZE_PAGINAÇÃO DE PISO |
| Família | VIZZE_SIMBOLO PINTURA | VIZZE_SÍMBOLO PINTURA | CONFLITO no projeto padrão com: VZ-Símbolo Caderno de Pintura |
| Família | VZ-Símbolo Caderno de Pintura | VIZZE_SÍMBOLO PINTURA | CONFLITO no projeto padrão com: VIZZE_SIMBOLO PINTURA |
| Região preenchida | CINZA | VIZZE_CINZA | CONFLITO no projeto padrão: "VIZZE_CINZA" já existe |
| Região preenchida | INTERTRAVADO DE CONCRETO | VIZZE_INTERTRAVADO DE CONCRETO | CONFLITO no projeto padrão com: PISO INTERTRAVADO |
| Região preenchida | PISO INTERTRAVADO | VIZZE_INTERTRAVADO DE CONCRETO | CONFLITO no projeto padrão com: INTERTRAVADO DE CONCRETO |
| Região preenchida | PRETO | VIZZE_PREENCHIMENTO PRETO | CONFLITO no projeto padrão com: VIZZE_PRETO |
| Região preenchida | VIZZE_PRETO | VIZZE_PREENCHIMENTO PRETO | CONFLITO no projeto padrão com: PRETO |
| Modelo de vista | .VIZZE_PLANTA BAIXA_Layout | VIZZE_PLANTA BAIXA LAYOUT | CONFLITO no projeto padrão: "VIZZE_PLANTA BAIXA LAYOUT" já existe |
| Modelo de vista | .VIZZE_PLANTA DE FORRO | VIZZE_PLANTA DE FORRO | CONFLITO no projeto padrão: "VIZZE_PLANTA DE FORRO" já existe |
| Filtro | VZ-FORRO LAMBRIL | VIZZE_FORRO LAMBRIL | CONFLITO no projeto padrão: "VIZZE_FORRO LAMBRIL" já existe |

## Decidido pelo arquiteto (09/12/2026)

- Regiões de grama e terra padronizadas para **VIZZE_GRAMA** e **VIZZE_TERRA**. Onde um documento tiver mais de um
  nome do par (ex.: GRAMA e VERDE GRAMA), `00_padronizar_nomes.cs` passa as regiões para um só tipo e apaga o duplicado
  (no modo simular, só lista).
- O projeto padrão **não é alterado**: só o template base recebe a nomenclatura. Os modelos de vista
  sem padrão "1,5", "A" e "v" continuam nele (nenhuma vista os usa).
- Materiais duplicados do template (".ACABAMENTO_…"/".SUBSTRATO_…" × "VZ-…", e VIZZE_Vidro × VZ-Vidro): "começa sempre
  com o mesmo prefixo". No v2 ficou, em cada par, o material mais usado, com o nome VIZZE_; os usos do outro (camadas e
  parâmetros de material) passaram para ele e o duplicado foi apagado. Nenhum ficou como DUPLICADO.
- Prefixo único também nos nomes do escritório que estavam sem prefixo (materiais, tipos de vista, telhados, parede
  cortina, famílias elétricas, filtros sem código de disciplina, esquemas de área), só no v2 local. Onde o nome novo
  já existia, ficou um só (o mais usado). Os filtros com código de disciplina (ARQ__, ELE__, MOB__…) ficam como estão
  (decidido pelo arquiteto, 09/12/2026). O que é do Revit ou de biblioteca de terceiros não muda.

| Classe | Antigo | Novo | Onde | Decisão |
|---|---|---|---|---|
| Região preenchida | GRAMA | VIZZE_GRAMA | projeto padrão | unificar |
| Região preenchida | VERDE GRAMA | VIZZE_GRAMA | projeto padrão | unificar |
| Região preenchida | VIZZE_GRAMA VERDE | VIZZE_GRAMA | template (v2) | unificar |
| Região preenchida | VZ-Grama Verde | VIZZE_GRAMA | template | unificar |
| Região preenchida | EARTH | VIZZE_TERRA | projeto padrão | unificar |
| Região preenchida | TERRA | VIZZE_TERRA | projeto padrão | unificar |
| Filtro | PRAINHA | VIZZE_PRAINHA | template (v2) | unificado no template |
| Filtro | VZ-PRAINHA | VIZZE_PRAINHA | template + projeto padrão | unificado no template |
| Material | .ACABAMENTO_Massa de Assentamento | VIZZE_ACABAMENTO MASSA DE ASSENTAMENTO | template + projeto padrão | unificado no template |
| Material | VZ-Acabamento Massa de Assentamento | VIZZE_ACABAMENTO MASSA DE ASSENTAMENTO | template + projeto padrão | unificado no template |
| Material | .ACABAMENTO_Massa de Regularização | VIZZE_ACABAMENTO MASSA DE REGULARIZAÇÃO | template + projeto padrão | unificado no template |
| Material | VZ-Acabamento Massa de Regularização | VIZZE_ACABAMENTO MASSA DE REGULARIZAÇÃO | template + projeto padrão | unificado no template |
| Material | .ACABAMENTO_Porcelanato 90x90 cm | VIZZE_ACABAMENTO PORCELANATO 90X90 CM | template + projeto padrão | unificado no template |
| Material | VZ-Acabamento Porcelanato 90x90 cm | VIZZE_ACABAMENTO PORCELANATO 90X90 CM | template + projeto padrão | unificado no template |
| Material | .ACABAMENTO_Reboco | VIZZE_ACABAMENTO REBOCO | template + projeto padrão | unificado no template |
| Material | VZ-Acabamento Reboco | VIZZE_ACABAMENTO REBOCO | template + projeto padrão | unificado no template |
| Material | VZ-Amarelo Estacionamento | VIZZE_AMARELO ESTACIONAMENTO | template | unificado no template |
| Material | amarelo estacionamento | VIZZE_AMARELO ESTACIONAMENTO | template (v2) | unificado no template |
| Material | Branco | VIZZE_BRANCO | template (v2) | unificado no template |
| Material | VZ-Branco | VIZZE_BRANCO | template + projeto padrão | unificado no template |
| Material | CONCREGRAMA | VIZZE_CONCREGRAMA | template (v2) | unificado no template |
| Material | VZ-Concregrama | VIZZE_CONCREGRAMA | template | unificado no template |
| Material | Podotátil Amarelo | VIZZE_PODOTÁTIL AMARELO | template (v2) | unificado no template |
| Material | VZ-Podotátil Amarelo | VIZZE_PODOTÁTIL AMARELO | template | unificado no template |
| Material | Podotátil Vermelho | VIZZE_PODOTÁTIL VERMELHO | template (v2) | unificado no template |
| Material | VZ-Podotátil Vermelho | VIZZE_PODOTÁTIL VERMELHO | template | unificado no template |
| Material | Preto | VIZZE_PRETO | template (v2) | unificado no template |
| Material | VZ-Preto | VIZZE_PRETO | template + projeto padrão | unificado no template |
| Material | .SUBSTRATO_Chapisco | VIZZE_SUBSTRATO CHAPISCO | template + projeto padrão | unificado no template |
| Material | VZ-Substrato Chapisco | VIZZE_SUBSTRATO CHAPISCO | template + projeto padrão | unificado no template |
| Material | .SUBSTRATO_Emboço | VIZZE_SUBSTRATO EMBOÇO | template + projeto padrão | unificado no template |
| Material | VZ-Substrato Emboço | VIZZE_SUBSTRATO EMBOÇO | template + projeto padrão | unificado no template |
| Material | Terra | VIZZE_TERRA | template (v2) | unificado no template |
| Material | VZ-Terra | VIZZE_TERRA | template | unificado no template |
| Material | .Vidro | VIZZE_VIDRO | projeto padrão | unificado no template |
| Material | VIZZE_Vidro | VIZZE_VIDRO | template + projeto padrão | unificado no template |
| Material | VZ-Vidro | VIZZE_VIDRO | template + projeto padrão | unificado no template |
| Material | Vidro | VIZZE_VIDRO | template (v2) | unificado no template |

## Chaves usadas pelos scripts (`config/nomenclatura.json`)

| Chave | Nome canônico | Antigos |
|---|---|---|
| `cota_interna` | VIZZE_COTA INTERNA | VZ-Cota Interna |
| `cota_1_50` | VIZZE_COTA 1-50 | COTA 1-50, VZ-Cota 1-50 |
| `cota_azul_1_50` | VIZZE_COTA AZUL 1-50 | COTA 1-50 Azul, COTA 1-50 Azul 2, VZ-Cota Azul 1-50 |
| `cota_escala_prefixo` | VIZZE_COTA 1- | VZ-Cota 1- |
| `cota_executivo_1_50` | VIZZE_COTA EXECUTIVO 1-50 | VIZZE_Cota Executivo, VZ-Cota Executivo 1-50 |
| `cota_executivo_1_100` | VIZZE_COTA EXECUTIVO 1-100 | VIZZE_Cota Executivo_100, VZ-Cota Executivo 1-100 |
| `nivel_planta` | VIZZE_NÍVEL PLANTA | VIZZE_NIVEL PLANTA (PROJETO), VZ-Nível Planta |
| `nivel_corte` | VIZZE_NÍVEL CORTE | VIZZE_NÍVEL CORTE (PROJETO), VZ-Nível Corte |
| `texto_arial_2_0_preto` | VIZZE_TEXTO ARIAL 2,0 PRETO | 2.0mm Arial 3, VZ-Arial Preta 2.00mm |
| `texto_arial_2_5_preto` | VIZZE_TEXTO ARIAL 2,5 PRETO | ARIAL 2,5 mm PRETO, VZ-Arial Preta 2.50mm |
| `texto_arial_1_5_preto` | VIZZE_TEXTO ARIAL 1,5 PRETO | 1.5mm Arial, ARIAL 1,5mm PRETO, VZ-Arial Preta 1.50mm |
| `texto_legenda_cinza` | VIZZE_LEGENDA (H) CINZA |  |
| `norte` | VIZZE_NORTE | VZ-Norte |
| `acesso_veiculos` | VIZZE_ACESSO VEÍCULOS | VZ-Acesso Veículos |
| `acesso_pedestres` | VIZZE_ACESSO PEDESTRES | VZ-Acesso Pedestres |
| `inclinacao_telhado_1_50` | VIZZE_INCLINAÇÃO DE TELHADO 1-50 | VIZZE_INCLINAÇÃO DE TELHADO, VZ-INCLINACAO TELHADO, VZ-Inclinação Telhado ESC 1/50 |
| `inclinacao_telhado_1_100` | VIZZE_INCLINAÇÃO DE TELHADO 1-100 | VIZZE_INCLINAÇÃO DE TELHADO ESC.MENOR, VZ-Inclinação Telhado ESC 1/100 |
| `anotacao_telhado` | VIZZE_ANOTAÇÃO TELHADO | VZ-Anotação Telhado |
| `anotacao_calha` | VIZZE_ANOTAÇÃO CALHA | VZ-Anotação Calha |
| `identificador_ambiente` | VIZZE_IDENTIFICADOR DE AMBIENTE | VZ-Identificador de Ambiente |
| `identificador_ambiente_corte` | VIZZE_IDENTIFICADOR DE AMBIENTE CORTE | VZ-Identificador de Ambiente Corte |
| `identificador_material_corte` | VIZZE_IDENTIFICADOR DE MATERIAL CORTE | VZ-Identificador de Material Corte |
| `identificador_porta` | VIZZE_IDENTIFICADOR DE PORTA | VZ-Identificador de Porta |
| `identificador_janela` | VIZZE_IDENTIFICADOR DE JANELA | VZ-Identificador de Janela |
| `identificador_componente_gabinete` | VIZZE_IDENTIFICADOR DE COMPONENTE DE GABINETE | VIZZE_COMPONENTE DE GABINETE, VZ-Identificador Componente de Gabinete |
| `titulo_da_vista` | VIZZE_TÍTULO DA VISTA | VZ-Título da Vista |
| `prancha_a1_proposta` | VIZZE_PRANCHA A1 PROPOSTA ARQUITETÔNICO | VZ-Prancha A1 Proposta Layout |
| `prancha_a1_executivo` | VIZZE_PRANCHA A1 EXECUTIVO ARQUITETÔNICO | VZ-Prancha A1 Executivo Arquitetônico |
| `prancha_a1_detalhes` | VIZZE_PRANCHA A1 DETALHES ARQUITETÔNICO | VZ-Prancha A1 Detalhes Arquitetônico |
| `prancha_a3_interiores` | VIZZE_PRANCHA A3 EXECUTIVO INTERIORES | VZ-Prancha A3 Executivo Interiores/Detalhamento |
| `meio_fio` | VIZZE_MEIO-FIO | VZ-MEIO-FIO, VZ-Meio-Fio com Rebaixo |
| `regiao_terra` | VIZZE_TERRA | EARTH, TERRA, VZ-Terra |
| `regiao_calha_metalica` | VIZZE_CALHA METÁLICA | CALHA, VZ-Calha Metálica |
| `regiao_lote` | VIZZE_LOTE DO PROJETO | VZ-Lote do Projeto |
| `regiao_area_permeavel` | VIZZE_ÁREA PERMEÁVEL | VIZZE_ÁREA PERMEÁVEL, VZ-Área Permeável |
| `regiao_grama` | VIZZE_GRAMA | GRAMA, VERDE GRAMA, VIZZE_GRAMA VERDE, VZ-Grama Verde |
| `padrao_hachura_lote` | VIZZE_HACHURA CRUZADA 45 | VZ-Hachura Cruzada 45 |
| `material_calcada` | VIZZE_CALÇADA | VZ-Calçada |
| `material_meio_fio` | VIZZE_CONCRETO MEIO FIO | CONCRETO MEIO FIO |
| `linha_recuo` | VIZZE_PROJEÇÃO RECUO | VZ-Projeção Recúo, VZ-RECUO |
| `linha_projecao_prefixo` | VIZZE_PROJEÇÃO | VZ-PROJEÇÃO, VZ-Projeção |
| `linha_projecao_preta` | VIZZE_PROJEÇÃO PRETA | VZ-PROJEÇÃO PRETA, VZ-Projeção Preta |
| `linha_projecao_pavimento` | VIZZE_PROJEÇÃO PAV. SUPERIOR/INFERIOR | VZ-Projeção Pav. Superior/Inferior |
| `linha_projecao_azul` | VIZZE_PROJEÇÃO AZUL | VZ-Projeção Azul |
| `modelo_corte_executivo` | VIZZE_CORTE EXECUTIVO | .VIZZE_CORTE_Executivo, VZ-CORTE EXECUTIVO |
| `modelo_elevacao_fachada` | VIZZE_ELEVAÇÃO FACHADA | .VIZZE_FACHADA, VZ-ELEVAÇÃO FACHADA |
| `modelo_modelagem_fachada` | VIZZE_MODELAGEM FACHADA | VZ-MODELAGEM FACHADA |
| `modelo_planta_layout` | VIZZE_PLANTA BAIXA LAYOUT | .VIZZE_PLANTA BAIXA_Layout, VZ-PLANTA BAIXA LAYOUT |
| `modelo_planta_executivo` | VIZZE_PLANTA BAIXA EXECUTIVO | .VIZZE_PLANTA BAIXA_Executivo, VZ-PLANTA BAIXA EXECUTIVO |
| `modelo_planta_cobertura` | VIZZE_PLANTA BAIXA COBERTURA | .VIZZE_PLANTA BAIXA_Cobertura, VZ-PLANTA BAIXA COBERTURA |
| `modelo_planta_implantacao` | VIZZE_PLANTA BAIXA IMPLANTAÇÃO | .VIZZE_PLANTA BAIXA_Implantação, VZ-PLANTA BAIXA IMPLANTAÇÃO |

## Tipo de cota

| Antigo | Novo | Onde | Nota |
|---|---|---|---|
| COTA 1-50 | VIZZE_COTA 1-50 | projeto padrão |  |
| VZ-Cota 1-50 | VIZZE_COTA 1-50 | template |  |
| VZ-Cota Angular | VIZZE_COTA ANGULAR | template |  |
| COTA 1-50 Azul | VIZZE_COTA AZUL 1-50 | projeto padrão | CONFLITO no projeto padrão com: COTA 1-50 Azul 2 |
| COTA 1-50 Azul 2 | VIZZE_COTA AZUL 1-50 | projeto padrão | CONFLITO no projeto padrão com: COTA 1-50 Azul |
| VZ-Cota Azul 1-50 | VIZZE_COTA AZUL 1-50 | template |  |
| VZ-Cota Diâmetro | VIZZE_COTA DIÂMETRO | template |  |
| VIZZE_Cota Executivo_100 | VIZZE_COTA EXECUTIVO 1-100 | projeto padrão |  |
| VZ-Cota Executivo 1-100 | VIZZE_COTA EXECUTIVO 1-100 | template |  |
| VIZZE_Cota Executivo | VIZZE_COTA EXECUTIVO 1-50 | projeto padrão |  |
| VZ-Cota Executivo 1-50 | VIZZE_COTA EXECUTIVO 1-50 | template |  |
| VZ-Cota Interna | VIZZE_COTA INTERNA | template |  |
| VZ-Cota Radial | VIZZE_COTA RADIAL | template |  |

## Cota de ponto

| Antigo | Novo | Onde | Nota |
|---|---|---|---|
| VZ-Coordenada de Ponto | VIZZE_COORDENADA DE PONTO | template |  |
| VIZZE_NÍVEL CORTE (PROJETO) | VIZZE_NÍVEL CORTE | projeto padrão |  |
| VZ-Nível Corte | VIZZE_NÍVEL CORTE | template |  |
| VIZZE_NIVEL PLANTA (PROJETO) | VIZZE_NÍVEL PLANTA | projeto padrão |  |
| VZ-Nível Planta | VIZZE_NÍVEL PLANTA | template |  |

## Tipo de texto

| Antigo | Novo | Onde | Nota |
|---|---|---|---|
| VIZZE_LEGENDA CINZA 2mm | VIZZE_LEGENDA CINZA 1,6 | projeto padrão | Effra 1.6 mm 120,120,120 |
| 0.8mm_Arial 3 | VIZZE_TEXTO ARIAL 0,5 VERMELHO | projeto padrão | Arial 0.5 mm 175,0,0 |
| VZ-Arial Vermelha 0.50mm | VIZZE_TEXTO ARIAL 0,5 VERMELHO | template | Arial 0.5 mm 175,0,0 |
| 1.5m Arial 2 | VIZZE_TEXTO ARIAL 1,0 VERMELHO | projeto padrão | Arial 1.0 mm 132,0,0; CONFLITO no projeto padrão com: ARIAL 1,0mm VERMELHA |
| ARIAL 1,0mm VERMELHA | VIZZE_TEXTO ARIAL 1,0 VERMELHO | projeto padrão | Arial 1.0 mm 175,0,0; CONFLITO no projeto padrão com: 1.5m Arial 2 |
| ARIAL 1,5mm AZUL | VIZZE_TEXTO ARIAL 1,5 AZUL | projeto padrão | Arial 1.5 mm 0,0,255 |
| ARIAL 1,5mm BRANCO | VIZZE_TEXTO ARIAL 1,5 BRANCO | projeto padrão | Arial 1.5 mm 255,255,254 |
| ARIAL 1,5mm CINZA | VIZZE_TEXTO ARIAL 1,5 CINZA | projeto padrão | Arial 1.5 mm 51,51,51 |
| ARIAL 1,5mm Majenta | VIZZE_TEXTO ARIAL 1,5 MAGENTA | projeto padrão | Arial 1.5 mm 255,0,255 |
| 1.5mm Arial | VIZZE_TEXTO ARIAL 1,5 PRETO | projeto padrão | Arial 1.5 mm 0,0,0; CONFLITO no projeto padrão com: ARIAL 1,5mm PRETO |
| ARIAL 1,5mm PRETO | VIZZE_TEXTO ARIAL 1,5 PRETO | projeto padrão | Arial 1.5 mm 0,0,0; CONFLITO no projeto padrão com: 1.5mm Arial |
| VZ-Arial Preta 1.50mm | VIZZE_TEXTO ARIAL 1,5 PRETO | template | Arial 1.5 mm 0,0,0 |
| ARIAL 1,5mm VERMELHA | VIZZE_TEXTO ARIAL 1,5 VERMELHO | projeto padrão | Arial 1.5 mm 175,0,0 |
| ARIAL 1,6 PRETO | VIZZE_TEXTO ARIAL 1,6 PRETO | template | Arial 1.6 mm 0,0,0 |
| VIZZE_VERDANA 1,6 PRETO | VIZZE_TEXTO ARIAL 1,6 VERMELHO | projeto padrão | Arial 1.6 mm 217,0,0 |
| ARIAL 1,8mm PRETO | VIZZE_TEXTO ARIAL 1,8 CINZA | template + projeto padrão | Arial 1.8 mm 51,51,51 |
| ARIAL 1,8mm VERMELHA | VIZZE_TEXTO ARIAL 1,8 VERMELHO | projeto padrão | Arial 1.8 mm 175,0,0 |
| ARIAL 1,8mm VERMELHA com fundo | VIZZE_TEXTO ARIAL 1,8 VERMELHO COM FUNDO | projeto padrão | Arial 1.8 mm 175,0,0 |
| ARIAL 1,8 mm VERMELHO | VIZZE_TEXTO ARIAL 1,8 VERMELHO NEGRITO | template + projeto padrão | Arial 1.8 mm 175,0,0 negrito |
| ARIAL 2mm PRETO | VIZZE_TEXTO ARIAL 2,0 CINZA | projeto padrão | Arial 2.0 mm 35,35,35 |
| ARIAL 2mm CINZA NEGRITO | VIZZE_TEXTO ARIAL 2,0 CINZA NEGRITO | projeto padrão | Arial 2.0 mm 51,51,51 negrito |
| 2.0mm Arial 3 | VIZZE_TEXTO ARIAL 2,0 PRETO | projeto padrão | Arial 2.0 mm 0,0,0 |
| VZ-Arial Preta 2.00mm | VIZZE_TEXTO ARIAL 2,0 PRETO | template | Arial 2.0 mm 0,0,0 |
| ARIAL 2mm VERMELHA | VIZZE_TEXTO ARIAL 2,0 VERMELHO NEGRITO | projeto padrão | Arial 2.0 mm 217,0,0 negrito |
| ARIAL 2,5mm CINZA | VIZZE_TEXTO ARIAL 2,5 CINZA | projeto padrão | Arial 2.5 mm 51,51,51 |
| ARIAL 2,5 mm PRETO | VIZZE_TEXTO ARIAL 2,5 PRETO | projeto padrão | Arial 2.5 mm 0,0,0 |
| VZ-Arial Preta 2.50mm | VIZZE_TEXTO ARIAL 2,5 PRETO | template | Arial 2.5 mm 0,0,0 |
| ARIAL 2,5mm PRETO | VIZZE_TEXTO ARIAL 2,5 PRETO NEGRITO | template + projeto padrão | Arial 2.5 mm 0,0,0 negrito |
| ARIAL 2,5mm VERMELHO | VIZZE_TEXTO ARIAL 2,5 VERMELHO | projeto padrão | Arial 2.5 mm 217,0,0 |
| 3.0mm Arial 2 | VIZZE_TEXTO ARIAL 3,0 PRETO | template + projeto padrão | Arial 3.0 mm 0,0,0 |
| ARIAL 3,5mm CINZA | VIZZE_TEXTO ARIAL 3,5 CINZA | template + projeto padrão | Arial 3.5 mm 51,51,51 |
| 3.5mm Arial | VIZZE_TEXTO ARIAL 3,5 PRETO | template + projeto padrão | Arial 3.5 mm 0,0,0 |
| ARIAL 4,5mm CINZA | VIZZE_TEXTO ARIAL 4,5 CINZA | template + projeto padrão | Arial 4.5 mm 51,51,51 |
| ARIAL 4,5mm CINZA NEGRITO | VIZZE_TEXTO ARIAL 4,5 CINZA NEGRITO | template + projeto padrão | Arial 4.5 mm 51,51,51 negrito |
| ARIAL 5mm VERMELHO | VIZZE_TEXTO ARIAL 5,0 VERMELHO | projeto padrão | Arial 5.0 mm 204,51,51 |
| ARIAL 5mm VERMELHO NEGRITO | VIZZE_TEXTO ARIAL 5,0 VERMELHO NEGRITO | projeto padrão | Arial 5.0 mm 217,0,0 negrito |
| ARIAL 5mm VERMELHO 2 | VIZZE_TEXTO BAHNSCHRIFT LIGHT 5,0 VERMELHO | projeto padrão | Bahnschrift Light 5.0 mm 204,51,51 |
| 20mm EFFRA | VIZZE_TEXTO EFFRA 2,0 CINZA | projeto padrão | Effra 2.0 mm 35,35,35 |
| 20mm effra_cinza Bold | VIZZE_TEXTO EFFRA 2,0 CINZA NEGRITO | projeto padrão | Effra 2.0 mm 150,150,150 negrito |
| 2.5mm effra_Branco 2 | VIZZE_TEXTO EFFRA LIGHT 2,5 CINZA | projeto padrão | Effra Light 2.5 mm 51,51,51 |
| 2mm Montserrat_Cinza | VIZZE_TEXTO MONTSERRAT 2,0 CINZA | projeto padrão | Montserrat 2.0 mm 40,40,40; CONFLITO no projeto padrão com: ARIAL 2mm CINZA |
| ARIAL 2mm CINZA | VIZZE_TEXTO MONTSERRAT 2,0 CINZA | projeto padrão | Montserrat 2.0 mm 51,51,51; CONFLITO no projeto padrão com: 2mm Montserrat_Cinza |
| 2mm Montserrat_Vermelho | VIZZE_TEXTO MONTSERRAT 2,0 VERMELHO | projeto padrão | Montserrat 2.0 mm 175,0,0 |
| 2.5mm Montserrat_Cinza | VIZZE_TEXTO MONTSERRAT 2,5 CINZA | projeto padrão | Montserrat 2.5 mm 40,40,40 |
| ARIAL 2,5mm VERMELHA | VIZZE_TEXTO MONTSERRAT 2,5 VERMELHO | projeto padrão | Montserrat 2.5 mm 204,51,51 |
| 2.5mm Montserrat_Branco | VIZZE_TEXTO MONTSERRAT LIGHT 2,5 BRANCO | projeto padrão | Montserrat Light 2.5 mm 247,247,247 |
| VERDANA 1,6 PRETO | VIZZE_TEXTO VERDANA 1,6 PRETO | projeto padrão | Verdana 1.6 mm 0,0,0 |
| VERDANA 5,0 PRETO | VIZZE_TEXTO VERDANA 5,0 PRETO | projeto padrão | Verdana 5.0 mm 0,0,0 |

## Família

| Antigo | Novo | Onde | Nota |
|---|---|---|---|
| VZ-ABRIGO DE MEDIDORES | VIZZE_ABRIGO DE MEDIDORES | projeto padrão |  |
| VZ-Abrigo de Medidores | VIZZE_ABRIGO DE MEDIDORES | template |  |
| VZ-Acesso Pedestres | VIZZE_ACESSO PEDESTRES | template |  |
| VZ-Acesso Veículos | VIZZE_ACESSO VEÍCULOS | template |  |
| VZ-Anotação Calha | VIZZE_ANOTAÇÃO CALHA | template |  |
| VZ-Anotação Componente de Gabinete | VIZZE_ANOTAÇÃO COMPONENTE DE GABINETE | template |  |
| VZ-Anotação Componente Elétrico | VIZZE_ANOTAÇÃO COMPONENTE ELÉTRICO | template |  |
| VZ-Anotação Equipamento Especial | VIZZE_ANOTAÇÃO EQUIPAMENTO ESPECIAL | template |  |
| VZ-Anotação Escada | VIZZE_ANOTAÇÃO ESCADA | template |  |
| VZ-Anotação Genérica | VIZZE_ANOTAÇÃO GENÉRICA | template |  |
| VZ-Anotação Grupo de Modelos | VIZZE_ANOTAÇÃO GRUPO DE MODELOS | template |  |
| VZ-Anotação Guarda Corpo | VIZZE_ANOTAÇÃO GUARDA CORPO | template |  |
| VZ-Anotação Material | VIZZE_ANOTAÇÃO MATERIAL | template |  |
| VZ-Anotação Mobiliário | VIZZE_ANOTAÇÃO MOBILIÁRIO | template |  |
| VZ-Anotação Modelo Genérico | VIZZE_ANOTAÇÃO MODELO GENÉRICO | template |  |
| VZ-Anotação Montagem | VIZZE_ANOTAÇÃO MONTAGEM | template |  |
| VZ-Anotação Montante Parede Cortina | VIZZE_ANOTAÇÃO MONTANTE PAREDE CORTINA | template |  |
| VZ-Anotação Nicho | VIZZE_ANOTAÇÃO NICHO | template |  |
| VZ-Anotação Parede | VIZZE_ANOTAÇÃO PAREDE | template |  |
| VZ-Anotação Perfil | VIZZE_ANOTAÇÃO PERFIL | template |  |
| VZ-Anotação Peça Hidrossanitária | VIZZE_ANOTAÇÃO PEÇA HIDROSSANITÁRIA | template |  |
| VZ-Anotação Pilar Estrutural | VIZZE_ANOTAÇÃO PILAR ESTRUTURAL | template |  |
| VZ-Anotação Piso | VIZZE_ANOTAÇÃO PISO | template |  |
| VZ-Anotação Telhado | VIZZE_ANOTAÇÃO TELHADO | template |  |
| VZ-Aparador | VIZZE_APARADOR | template + projeto padrão |  |
| VZ-AR CONDICIONADO | VIZZE_AR CONDICIONADO | projeto padrão |  |
| VZ_Ar Condicionado - 1 Via | VIZZE_AR CONDICIONADO - 1 VIA | template |  |
| VZ_Ar Condicionado - Cassete | VIZZE_AR CONDICIONADO - CASSETE | template |  |
| VZ_Ar Condicionado - Split | VIZZE_AR CONDICIONADO - SPLIT | template |  |
| VZ-Ar Condicionado Paramétrico | VIZZE_AR CONDICIONADO PARAMÉTRICO | template |  |
| VZ-Ar Condicionado Pramétrico | VIZZE_AR CONDICIONADO PRAMÉTRICO | projeto padrão |  |
| VZ-Arandela | VIZZE_ARANDELA | template |  |
| VZ-Arandela articulada | VIZZE_ARANDELA ARTICULADA | template + projeto padrão |  |
| VZ-Arandela Tartaruga | VIZZE_ARANDELA TARTARUGA | template |  |
| VZ-Arbusto | VIZZE_ARBUSTO | template |  |
| VZ-Armário | VIZZE_ARMÁRIO | template + projeto padrão |  |
| VZ-Armário Aéreo | VIZZE_ARMÁRIO AÉREO | template + projeto padrão |  |
| VZ-Armário Inferior Cozinha | VIZZE_ARMÁRIO INFERIOR COZINHA | template + projeto padrão |  |
| VZ-Assento | VIZZE_ASSENTO | template |  |
| VZ-Bacia Sanitária | VIZZE_BACIA SANITÁRIA | template + projeto padrão |  |
| VZ-Bacia Sanitária com Caixa Acoplada | VIZZE_BACIA SANITÁRIA COM CAIXA ACOPLADA | template |  |
| VZ-Balaústre | VIZZE_BALAÚSTRE | template |  |
| VZ-Bancada de Ilha Lisa | VIZZE_BANCADA DE ILHA LISA | template |  |
| VZ-BANCADA L | VIZZE_BANCADA L | projeto padrão |  |
| VZ-Bancada L | VIZZE_BANCADA L | template |  |
| VZ-BANCADA LISA | VIZZE_BANCADA LISA | projeto padrão |  |
| VZ-Bancada Lisa | VIZZE_BANCADA LISA | template |  |
| VZ-Bancada MDF | VIZZE_BANCADA MDF | template + projeto padrão |  |
| VZ-Banheira com Hidro 2 Pessoas | VIZZE_BANHEIRA COM HIDRO 2 PESSOAS | template |  |
| VZ-Banheira com Hidro 4 Pessoas | VIZZE_BANHEIRA COM HIDRO 4 PESSOAS | template |  |
| VZ-Banheira Riolax Diana | VIZZE_BANHEIRA RIOLAX DIANA | template |  |
| VZ-Banheira Solta | VIZZE_BANHEIRA SOLTA | template |  |
| VZ-Banqueta | VIZZE_BANQUETA | template + projeto padrão |  |
| VZ-Base Torre | VIZZE_BASE TORRE | template |  |
| VZ-BOILER | VIZZE_BOILER | projeto padrão |  |
| VZ-Boiler | VIZZE_BOILER | template |  |
| VZ-Botão | VIZZE_BOTÃO | template |  |
| VZ-Box Paramétrico | VIZZE_BOX PARAMÉTRICO | template + projeto padrão |  |
| VZ-Buxinho | VIZZE_BUXINHO | template |  |
| CABEÇA DE NÍVEL | VIZZE_CABEÇA DE NÍVEL | projeto padrão | CONFLITO no projeto padrão: "VIZZE_CABEÇA DE NÍVEL" já existe |
| VZ-Cabeça de Nível | VIZZE_CABEÇA DE NÍVEL | template |  |
| VZ-Cabide Clean-Deca | VIZZE_CABIDE CLEAN-DECA | template + projeto padrão |  |
| VZ-Cadeira | VIZZE_CADEIRA | template + projeto padrão |  |
| VZ-Cadeira Escritório | VIZZE_CADEIRA ESCRITÓRIO | template + projeto padrão |  |
| VZ-Caibro (50x60) mm | VIZZE_CAIBRO (50X60) MM | template |  |
| VZ-Identificador Caimento de Laje | VIZZE_CAIMENTO DE LAJE | template |  |
| VZ-CAIXA D'AGUA DE POLIETILENO - FORTLEV | VIZZE_CAIXA D'ÁGUA DE POLIETILENO - FORTLEV | projeto padrão |  |
| VZ-Caixa D'Água de Polietileno - Fortlev | VIZZE_CAIXA D'ÁGUA DE POLIETILENO - FORTLEV | template |  |
| VZ-Cama Paramétrica | VIZZE_CAMA PARAMÉTRICA | template + projeto padrão |  |
| VZ-Carro | VIZZE_CARRO | template |  |
| VZ-Casa de Gás | VIZZE_CASA DE GÁS | template |  |
| VZ-Cervejeira | VIZZE_CERVEJEIRA | template |  |
| VZ-Churrasqueira | VIZZE_CHURRASQUEIRA | template + projeto padrão |  |
| VZ-Churrasqueira a Gás | VIZZE_CHURRASQUEIRA A GÁS | template + projeto padrão |  |
| VZ-Chuveiro Acqua Plus-Deca | VIZZE_CHUVEIRO ACQUA PLUS-DECA | template + projeto padrão |  |
| VZ-Chuveiro de Piso Externo | VIZZE_CHUVEIRO DE PISO EXTERNO | template |  |
| VZ-Chuveiro de Teto | VIZZE_CHUVEIRO DE TETO | template |  |
| VZ-Chuveiro TecnoShower-Docol | VIZZE_CHUVEIRO TECNOSHOWER-DOCOL | template |  |
| VZ-Claraboia | VIZZE_CLARABOIA | template |  |
| VZ-Coifa de Embutir | VIZZE_COIFA DE EMBUTIR | template + projeto padrão |  |
| VZ-Coifa de Ilha | VIZZE_COIFA DE ILHA | template + projeto padrão |  |
| VZ-Coifa de Ilha Redonda | VIZZE_COIFA DE ILHA REDONDA | template + projeto padrão |  |
| VZ-Coifa de Parede | VIZZE_COIFA DE PAREDE | template + projeto padrão |  |
| VZ-Colchão | VIZZE_COLCHÃO | template |  |
| VZ-Coluna Lavatório | VIZZE_COLUNA LAVATÓRIO | template |  |
| VZ-Computador de Mesa | VIZZE_COMPUTADOR DE MESA | template + projeto padrão |  |
| VZ-Condensadora | VIZZE_CONDENSADORA | template |  |
| VZ-CookTop 1 Boca | VIZZE_COOKTOP 1 BOCA | template + projeto padrão |  |
| VZ-CookTop 2 Bocas | VIZZE_COOKTOP 2 BOCAS | template + projeto padrão |  |
| VZ-CookTop 4 Bocas | VIZZE_COOKTOP 4 BOCAS | template |  |
| VZ-CookTop 5 Bocas | VIZZE_COOKTOP 5 BOCAS | template + projeto padrão |  |
| VZ-CookTop Indução 2  Bocas | VIZZE_COOKTOP INDUÇÃO 2 BOCAS | projeto padrão |  |
| VZ-CookTop Indução 2 Bocas | VIZZE_COOKTOP INDUÇÃO 2 BOCAS | template |  |
| VZ-CookTop Indução 4  Bocas | VIZZE_COOKTOP INDUÇÃO 4 BOCAS | projeto padrão |  |
| VZ-CookTop Indução 4 Bocas | VIZZE_COOKTOP INDUÇÃO 4 BOCAS | template |  |
| VZ-CookTop Indução 5 Bocas | VIZZE_COOKTOP INDUÇÃO 5 BOCAS | template + projeto padrão |  |
| VZ-Corte Retangular | VIZZE_CORTE RETANGULAR | template + projeto padrão |  |
| VZ-Corte Retangular Arredondado | VIZZE_CORTE RETANGULAR ARREDONDADO | template |  |
| VZ-Cortina | VIZZE_CORTINA | template + projeto padrão |  |
| VZ-Costela de Adão | VIZZE_COSTELA DE ADÃO | template |  |
| VZ-Cota de Nível PNT | VIZZE_COTA DE NÍVEL PNT | template |  |
| VZ-CUBA COZINHA PARAMÉTRICA | VIZZE_CUBA COZINHA PARAMÉTRICA | projeto padrão |  |
| VZ-Cuba Cozinha Paramétrica | VIZZE_CUBA COZINHA PARAMÉTRICA | template |  |
| VZ- Cuba de Sobrepor Quadrada | VIZZE_CUBA DE SOBREPOR QUADRADA | template |  |
| VZ-Cuba de Sobrepor Retangular | VIZZE_CUBA DE SOBREPOR RETANGULAR | template |  |
| VZ-Cuba Redonda Slim-Deca | VIZZE_CUBA REDONDA SLIM-DECA | template + projeto padrão |  |
| VZ-Cuba Retangular de Sobrepor-Deca | VIZZE_CUBA RETANGULAR DE SOBREPOR-DECA | template + projeto padrão |  |
| VZ-Cuba Retangular Slim-Deca | VIZZE_CUBA RETANGULAR SLIM-DECA | template + projeto padrão |  |
| VZ-Cuba Semi Encaixe 40x40-Docol | VIZZE_CUBA SEMI ENCAIXE 40X40-DOCOL | template |  |
| VZ- Cuba Semiencaixe | VIZZE_CUBA SEMIENCAIXE | template |  |
| DETALHAMENTO PERFIL DE LED EM JUNTA PAULISTA | VIZZE_DETALHAMENTO PERFIL DE LED EM JUNTA PAULISTA | projeto padrão |  |
| VZ-Detalhamento Perfil de LED em Junta Paulista | VIZZE_DETALHAMENTO PERFIL DE LED EM JUNTA PAULISTA | template |  |
| DETALHAMENTO PONTO DE TV | VIZZE_DETALHAMENTO PONTO DE TV | projeto padrão |  |
| VZ-Detalhamento Ponto de TV | VIZZE_DETALHAMENTO PONTO DE TV | template |  |
| VZ-Ducha Higiênica Level-Lift | VIZZE_DUCHA HIGIÊNICA LEVEL-LIFT | template |  |
| ELEVAÇÃO DE FACHADAS | VIZZE_ELEVAÇÃO DE FACHADAS | projeto padrão | CONFLITO no projeto padrão: "VIZZE_ELEVAÇÃO DE FACHADAS" já existe |
| VZ-Elevação de Fachadas | VIZZE_ELEVAÇÃO DE FACHADAS | template |  |
| VZ-Elevação de Fachadas - Bloco | VIZZE_ELEVAÇÃO DE FACHADAS - BLOCO | template |  |
| VIZZE-Elétrica-4x2-1 Posição | VIZZE_ELÉTRICA-4X2-1 POSIÇÃO | projeto padrão |  |
| VIZZE-Elétrica-4x2-1 Posição_Horizontal | VIZZE_ELÉTRICA-4X2-1 POSIÇÃO HORIZONTAL | projeto padrão |  |
| VIZZE-Elétrica-4x2-2 Posições | VIZZE_ELÉTRICA-4X2-2 POSIÇÕES | projeto padrão |  |
| VIZZE-Elétrica-4x2-2 Posições_Horizontal | VIZZE_ELÉTRICA-4X2-2 POSIÇÕES HORIZONTAL | projeto padrão |  |
| VIZZE-Elétrica-4x2-3 Posições | VIZZE_ELÉTRICA-4X2-3 POSIÇÕES | projeto padrão |  |
| VIZZE-Elétrica-4x2-3 Posições_Horizontal | VIZZE_ELÉTRICA-4X2-3 POSIÇÕES HORIZONTAL | projeto padrão |  |
| VIZZE-Elétrica-4x2-Placa Cega | VIZZE_ELÉTRICA-4X2-PLACA CEGA | projeto padrão |  |
| VIZZE-Elétrica-4x2-Placa Cega_Horizontal | VIZZE_ELÉTRICA-4X2-PLACA CEGA HORIZONTAL | projeto padrão |  |
| VIZZE-Elétrica-4x4-4 Posições | VIZZE_ELÉTRICA-4X4-4 POSIÇÕES | projeto padrão |  |
| VIZZE-Elétrica-4x4-6 Posições | VIZZE_ELÉTRICA-4X4-6 POSIÇÕES | projeto padrão |  |
| VZ-Espelho de Apoio | VIZZE_ESPELHO DE APOIO | template |  |
| VZ-Espeto de Jardim | VIZZE_ESPETO DE JARDIM | template |  |
| VZ-ESQUADRIA DE CORRER | VIZZE_ESQUADRIA DE CORRER | projeto padrão |  |
| VZ-Esquadria de Correr | VIZZE_ESQUADRIA DE CORRER | template |  |
| VZ-Esquadria de Correr com Painel | VIZZE_ESQUADRIA DE CORRER COM PAINEL | template |  |
| VZ-Esquadria de Correr em L | VIZZE_ESQUADRIA DE CORRER EM L | template |  |
| VZ-Esquadria de Correr em MDF | VIZZE_ESQUADRIA DE CORRER EM MDF | template |  |
| VZ-ESQUADRIA DE CORRER L | VIZZE_ESQUADRIA DE CORRER L | projeto padrão |  |
| VZ-Estante | VIZZE_ESTANTE | template + projeto padrão |  |
| Extremidade de Corte superior | VIZZE_EXTREMIDADE DE CORTE SUPERIOR | projeto padrão | CONFLITO no projeto padrão com: VZ-Extremidade de Corte Superior; CONFLITO no projeto padrão: "VIZZE_EXTREMIDADE DE CORTE SUPERIOR" já existe |
| VZ-Extremidade de Corte Superior | VIZZE_EXTREMIDADE DE CORTE SUPERIOR | template + projeto padrão | CONFLITO no projeto padrão com: Extremidade de Corte superior; CONFLITO no projeto padrão: "VIZZE_EXTREMIDADE DE CORTE SUPERIOR" já existe |
| VZ-Fogão de embutir | VIZZE_FOGÃO DE EMBUTIR | template |  |
| VZ-Forno e Micro de embutir | VIZZE_FORNO E MICRO DE EMBUTIR | template + projeto padrão |  |
| VZ-Geladeira | VIZZE_GELADEIRA | template + projeto padrão |  |
| VZ-Geladeira Side by Side | VIZZE_GELADEIRA SIDE BY SIDE | template + projeto padrão |  |
| VZ-Guarda Corpo Botão | VIZZE_GUARDA CORPO BOTÃO | template |  |
| VZ-Gás | VIZZE_GÁS | template |  |
| VZ-Identificador Cabeça de Nível | VIZZE_IDENTIFICADOR CABEÇA DE NÍVEL | template |  |
| VZ-Identificador Corte Horizontal | VIZZE_IDENTIFICADOR CORTE HORIZONTAL | template |  |
| VZ-Identificador de Ambiente | VIZZE_IDENTIFICADOR DE AMBIENTE | template |  |
| VZ-Identificador de Ambiente Corte | VIZZE_IDENTIFICADOR DE AMBIENTE CORTE | template |  |
| VIZZE_COMPONENTE DE GABINETE | VIZZE_IDENTIFICADOR DE COMPONENTE DE GABINETE | projeto padrão |  |
| VZ-Identificador Componente de Gabinete | VIZZE_IDENTIFICADOR DE COMPONENTE DE GABINETE | template |  |
| VZ-Anotação Forro | VIZZE_IDENTIFICADOR DE FORRO | template |  |
| VZ-Identificador Genérico Corte | VIZZE_IDENTIFICADOR DE GENÉRICO CORTE | template |  |
| VZ-Identificador de Janela | VIZZE_IDENTIFICADOR DE JANELA | template |  |
| VZ-Anotação Janela Corte | VIZZE_IDENTIFICADOR DE JANELA CORTE | template |  |
| VZ-Identificador de Material | VIZZE_IDENTIFICADOR DE MATERIAL | template |  |
| VZ-Identificador de Material Corte | VIZZE_IDENTIFICADOR DE MATERIAL CORTE | template |  |
| VZ-Identificador de Nicho | VIZZE_IDENTIFICADOR DE NICHO | template |  |
| VZ-Identificador de Porta | VIZZE_IDENTIFICADOR DE PORTA | template |  |
| VZ-Anotação Porta Corte | VIZZE_IDENTIFICADOR DE PORTA CORTE | template |  |
| VZ-Identificador de Reservatório | VIZZE_IDENTIFICADOR DE RESERVATÓRIO | template |  |
| VZ-Identificador Elevação em Corte | VIZZE_IDENTIFICADOR ELEVAÇÃO EM CORTE | template |  |
| VZ-Identificador Elevação em Planta | VIZZE_IDENTIFICADOR ELEVAÇÃO EM PLANTA | template |  |
| VZ-Identificador Escrito Janela 1-100 | VIZZE_IDENTIFICADOR ESCRITO JANELA 1-100 | template |  |
| VZ-Identificador Escrito Janela 1-50 | VIZZE_IDENTIFICADOR ESCRITO JANELA 1-50 | template |  |
| VZ-Identificador Escrito Porta 1-100 | VIZZE_IDENTIFICADOR ESCRITO PORTA 1-100 | template |  |
| VZ-Identificador Escrito Porta 1-50 | VIZZE_IDENTIFICADOR ESCRITO PORTA 1-50 | template |  |
| VIZZE_INCLINAÇÃO DE TELHADO ESC.MENOR | VIZZE_INCLINAÇÃO DE TELHADO 1-100 | projeto padrão |  |
| VZ-Inclinação Telhado ESC 1/100 | VIZZE_INCLINAÇÃO DE TELHADO 1-100 | template |  |
| VIZZE_INCLINAÇÃO DE TELHADO | VIZZE_INCLINAÇÃO DE TELHADO 1-50 | projeto padrão |  |
| VZ-Inclinação Telhado ESC 1/50 | VIZZE_INCLINAÇÃO DE TELHADO 1-50 | template |  |
| VZ-INT-Corpo do nível | VIZZE_INT-CORPO DO NÍVEL | template |  |
| INTERNET | VIZZE_INTERNET | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| VZ-Interruptor | VIZZE_INTERRUPTOR | template + projeto padrão |  |
| INTERRUPTOR INTERMEDIÁRIO | VIZZE_INTERRUPTOR INTERMEDIÁRIO | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| INTERRUPTOR PARALELO | VIZZE_INTERRUPTOR PARALELO | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| INTERRUPTOR SIMPLES | VIZZE_INTERRUPTOR SIMPLES | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| VZ-Inversor fotovoltáico | VIZZE_INVERSOR FOTOVOLTAICO | template + projeto padrão |  |
| VZ-JANELA EM L | VIZZE_JANELA EM L | projeto padrão |  |
| VZ-Janela em L | VIZZE_JANELA EM L | template |  |
| VZ-Janela em L1 | VIZZE_JANELA EM L1 | projeto padrão |  |
| VZ-JANELA FIXA | VIZZE_JANELA FIXA | projeto padrão |  |
| VZ-Janela Fixa | VIZZE_JANELA FIXA | template |  |
| VZ-Janela Fixa com Painel | VIZZE_JANELA FIXA COM PAINEL | template |  |
| VZ-JANELA MAXIM-AR | VIZZE_JANELA MAXIM-AR | projeto padrão |  |
| VZ-Janela Maxim-ar | VIZZE_JANELA MAXIM-AR | template |  |
| VZ-Janela Maxim-ar Com Painel | VIZZE_JANELA MAXIM-AR COM PAINEL | template |  |
| VZ-JANELA PADRÃO | VIZZE_JANELA PADRÃO | projeto padrão |  |
| VZ-Janela Padrão | VIZZE_JANELA PADRÃO | template |  |
| VZ-Janela Padrão com Painel | VIZZE_JANELA PADRÃO COM PAINEL | template |  |
| VZ-JANELA VIDRO FIXO INFERIOR | VIZZE_JANELA VIDRO FIXO INFERIOR | projeto padrão |  |
| VZ-Janela Vidro Fixo Inferior | VIZZE_JANELA VIDRO FIXO INFERIOR | template |  |
| VZ-Lava e seca | VIZZE_LAVA E SECA | template + projeto padrão |  |
| VZ-Lava Louças | VIZZE_LAVA LOUÇAS | template + projeto padrão |  |
| VZ-Lavatório com Coluna | VIZZE_LAVATÓRIO COM COLUNA | template |  |
| VZ-Luminaria High Bay | VIZZE_LUMINARIA HIGH BAY | template |  |
| VZ-Mesa de Cabeceira | VIZZE_MESA DE CABECEIRA | template + projeto padrão |  |
| VZ-Mesa de Jantar Orgânica | VIZZE_MESA DE JANTAR ORGÂNICA | template + projeto padrão |  |
| VZ-Mesa de Jantar Oval | VIZZE_MESA DE JANTAR OVAL | template |  |
| VZ-Mesa de Jantar Redonda | VIZZE_MESA DE JANTAR REDONDA | template + projeto padrão |  |
| VZ-Mesa de Jantar Retângular | VIZZE_MESA DE JANTAR RETANGULAR | template + projeto padrão |  |
| VZ-Mesa lateral | VIZZE_MESA LATERAL | template + projeto padrão |  |
| VZ-Misturador de Parede Cubo-Deca | VIZZE_MISTURADOR DE PAREDE CUBO-DECA | template + projeto padrão |  |
| VZ-Monocomando Chuveiro Level-Deca | VIZZE_MONOCOMANDO CHUVEIRO LEVEL-DECA | template + projeto padrão |  |
| VZ-Monocomando Chuveiro Level-Lift | VIZZE_MONOCOMANDO CHUVEIRO LEVEL-LIFT | template |  |
| VZ-Monocomando Level Bica Alta-Deca | VIZZE_MONOCOMANDO LEVEL BICA ALTA-DECA | template + projeto padrão |  |
| VZ-Monocomando Level Bica Baixa-Deca | VIZZE_MONOCOMANDO LEVEL BICA BAIXA-DECA | template + projeto padrão |  |
| VZ-Monocomando Level Bica Média-Deca | VIZZE_MONOCOMANDO LEVEL BICA MÉDIA-DECA | template + projeto padrão |  |
| VZ-Máquina de lavar | VIZZE_MÁQUINA DE LAVAR | template |  |
| VZ-Máquina de Lavar Abertura Superior | VIZZE_MÁQUINA DE LAVAR ABERTURA SUPERIOR | template |  |
| VZ-NICHO | VIZZE_NICHO | projeto padrão |  |
| VZ-Nicho | VIZZE_NICHO | template |  |
| VZ-Nicho Geladeira | VIZZE_NICHO GELADEIRA | template + projeto padrão |  |
| VZ-Norte | VIZZE_NORTE | template |  |
| VZ-Nível | VIZZE_NÍVEL | template |  |
| VZ-Nível Corte | VIZZE_NÍVEL CORTE | template |  |
| VZ-Palmeira | VIZZE_PALMEIRA | template |  |
| VZ-Pendente | VIZZE_PENDENTE | template |  |
| VZ-Pendente Ilha | VIZZE_PENDENTE ILHA | template + projeto padrão |  |
| VZ-Perfil de LED - Embutir | VIZZE_PERFIL DE LED - EMBUTIR | template |  |
| VZ-Perfil de LED - Marcenaria | VIZZE_PERFIL DE LED - MARCENARIA | template |  |
| VZ-Perfil de LED - Sobrepor | VIZZE_PERFIL DE LED - SOBREPOR | template |  |
| VZ-PERFIL INFINITY | VIZZE_PERFIL INFINITY | projeto padrão |  |
| VZ-Perfil Infinity | VIZZE_PERFIL INFINITY | template |  |
| VZ-PERFIL SUPERIOR GUARDA CORPO | VIZZE_PERFIL SUPERIOR GUARDA CORPO | projeto padrão |  |
| VZ-Perfil Superior Guarda Corpo | VIZZE_PERFIL SUPERIOR GUARDA CORPO | template |  |
| VZ-Perfil Vidro | VIZZE_PERFIL VIDRO | template |  |
| VZ-Pilar Retangular | VIZZE_PILAR RETANGULAR | template |  |
| VZ-Placa 1 tecla | VIZZE_PLACA 1 TECLA | template |  |
| VZ-Placa 2 Teclas | VIZZE_PLACA 2 TECLAS | template + projeto padrão |  |
| VZ-Placa 3 Teclas | VIZZE_PLACA 3 TECLAS | template + projeto padrão |  |
| VZ-Placa 4 Teclas | VIZZE_PLACA 4 TECLAS | template + projeto padrão |  |
| VIZZE_Placa 4x2-1 Posição | VIZZE_PLACA 4X2-1 POSIÇÃO | projeto padrão |  |
| VIZZE_Placa 4x2-2 Posições | VIZZE_PLACA 4X2-2 POSIÇÕES | projeto padrão |  |
| VIZZE_Placa 4x2-3 Posições | VIZZE_PLACA 4X2-3 POSIÇÕES | projeto padrão |  |
| VIZZE_Placa 4x2-Cega | VIZZE_PLACA 4X2-CEGA | projeto padrão |  |
| VIZZE_Placa 4x4-4 Posições | VIZZE_PLACA 4X4-4 POSIÇÕES | projeto padrão |  |
| VIZZE_Placa 4x4-6 Posições | VIZZE_PLACA 4X4-6 POSIÇÕES | projeto padrão |  |
| VZ-Placa 6 Teclas | VIZZE_PLACA 6 TECLAS | template |  |
| VZ-Placa cega | VIZZE_PLACA CEGA | template |  |
| VZ-Placa Cega Horizontal | VIZZE_PLACA CEGA HORIZONTAL | template |  |
| VZ-Placa Cega Vertical | VIZZE_PLACA CEGA VERTICAL | template |  |
| VZ-Placa cega1 | VIZZE_PLACA CEGA1 | projeto padrão |  |
| VZ-Placa de Piso Dupla | VIZZE_PLACA DE PISO DUPLA | template + projeto padrão |  |
| VZ-Placa Horizontal 1 Tecla | VIZZE_PLACA HORIZONTAL 1 TECLA | template |  |
| VZ-Placa Horizontal 2 Teclas | VIZZE_PLACA HORIZONTAL 2 TECLAS | template |  |
| VZ-Placa horizontal duas teclas | VIZZE_PLACA HORIZONTAL DUAS TECLAS | template |  |
| VZ-Placa Solares | VIZZE_PLACA SOLARES | template |  |
| VZ-Placa uma tecla | VIZZE_PLACA UMA TECLA | projeto padrão |  |
| VZ-PLACAS SOLARES | VIZZE_PLACAS SOLARES | projeto padrão |  |
| VZ-Plafon Quadrado | VIZZE_PLAFON QUADRADO | template |  |
| VZ-Plafon Redondo | VIZZE_PLAFON REDONDO | template + projeto padrão |  |
| VZ-Poltrona | VIZZE_POLTRONA | template + projeto padrão |  |
| VZ-Ponto Gás | VIZZE_PONTO GÁS | template + projeto padrão |  |
| VZ-Ponto internet | VIZZE_PONTO INTERNET | template + projeto padrão |  |
| VZ-Ponto tv | VIZZE_PONTO TV | template + projeto padrão |  |
| VZ-Pontos Hidraúlicos | VIZZE_PONTOS HIDRÁULICOS | template |  |
| VIZZE_Porta Correr 2 Folhas - Veneziana | VIZZE_PORTA CORRER 2 FOLHAS - VENEZIANA | projeto padrão |  |
| VZ-PORTA DE CORRER 1 FOLHA | VIZZE_PORTA DE CORRER 1 FOLHA | projeto padrão |  |
| VZ-Porta de Correr 1 Folha | VIZZE_PORTA DE CORRER 1 FOLHA | template |  |
| VZ-PORTA DE CORRER 1 FOLHA EMBUTIR | VIZZE_PORTA DE CORRER 1 FOLHA EMBUTIR | projeto padrão |  |
| VZ-Porta de Correr Embutida 1 Folha | VIZZE_PORTA DE CORRER EMBUTIDA 1 FOLHA | template |  |
| VZ-Porta de Giro | VIZZE_PORTA DE GIRO | template |  |
| VZ-Porta de Giro com Vidro | VIZZE_PORTA DE GIRO COM VIDRO | template |  |
| VZ-Porta de Giro Mimetizada | VIZZE_PORTA DE GIRO MIMETIZADA | template |  |
| VZ-Porta de Vidro | VIZZE_PORTA DE VIDRO | template + projeto padrão |  |
| VZ-Porta de Vidro Parede Cortina 1 Folha | VIZZE_PORTA DE VIDRO PAREDE CORTINA 1 FOLHA | template |  |
| VZ-Porta de Vidro Parede Cortina 2 Folhas | VIZZE_PORTA DE VIDRO PAREDE CORTINA 2 FOLHAS | template |  |
| VZ-PORTA DUAS CORES | VIZZE_PORTA DUAS CORES | projeto padrão |  |
| VZ-Porta Duas Cores | VIZZE_PORTA DUAS CORES | template |  |
| VZ-Porta dupla mexicana | VIZZE_PORTA DUPLA MEXICANA | template |  |
| VZ-Porta Elevador | VIZZE_PORTA ELEVADOR | template |  |
| VZ-PORTA MIMETIZADA | VIZZE_PORTA MIMETIZADA | projeto padrão |  |
| VZ-PORTA PADRÃO | VIZZE_PORTA PADRÃO | projeto padrão |  |
| VZ-PORTA PIVOTANTE | VIZZE_PORTA PIVOTANTE | projeto padrão |  |
| VZ-Porta Pivotante | VIZZE_PORTA PIVOTANTE | template |  |
| VZ-PORTA RIPADA | VIZZE_PORTA RIPADA | projeto padrão |  |
| VZ-Porta Ripada | VIZZE_PORTA RIPADA | template |  |
| VZ-Porta Toalha Barra Clean-Deca | VIZZE_PORTA TOALHA BARRA CLEAN-DECA | template + projeto padrão |  |
| VZ-PORTA VAZADA | VIZZE_PORTA VAZADA | projeto padrão |  |
| VZ-Porta Vazada | VIZZE_PORTA VAZADA | template |  |
| VZ-PORTA VENEZIANA COM VIDRO | VIZZE_PORTA VENEZIANA COM VIDRO | projeto padrão |  |
| VZ-Porta Veneziana com Vidro | VIZZE_PORTA VENEZIANA COM VIDRO | template |  |
| VZ-PORTA VENEZIANA SEM VIDRO | VIZZE_PORTA VENEZIANA SEM VIDRO | projeto padrão |  |
| VZ-Porta Veneziana sem Vidro | VIZZE_PORTA VENEZIANA SEM VIDRO | template |  |
| VZ-Portinhola Veneziana - Caixa D'Água | VIZZE_PORTINHOLA VENEZIANA - CAIXA D'ÁGUA | template |  |
| VIZZE_PORTINHOLA VENEZIANA_GIRO | VIZZE_PORTINHOLA VENEZIANA GIRO | projeto padrão |  |
| VZ-Portão Barracão | VIZZE_PORTÃO BARRACÃO | template |  |
| VZ-PORTÃO DE CORRER | VIZZE_PORTÃO DE CORRER | projeto padrão |  |
| VZ-Portão de Correr | VIZZE_PORTÃO DE CORRER | template |  |
| VZ-Portão de Correr 2 Folhas | VIZZE_PORTÃO DE CORRER 2 FOLHAS | template |  |
| VZ-PORTÃO DE CORRER VAZADO | VIZZE_PORTÃO DE CORRER VAZADO | projeto padrão |  |
| VZ-Portão de Correr Vazado | VIZZE_PORTÃO DE CORRER VAZADO | template |  |
| VZ-PORTÃO DE ELEVAÇÃO | VIZZE_PORTÃO DE ELEVAÇÃO | projeto padrão |  |
| VZ-Portão de Elevação | VIZZE_PORTÃO DE ELEVAÇÃO | template |  |
| VZ-Portão de Pedestre | VIZZE_PORTÃO DE PEDESTRE | template + projeto padrão |  |
| VZ-Portão de Vazado | VIZZE_PORTÃO DE VAZADO | template + projeto padrão |  |
| VZ-Prancha A1 Detalhes Arquitetônico | VIZZE_PRANCHA A1 DETALHES ARQUITETÔNICO | template |  |
| VZ-Prancha A1 Executivo Arquitetônico | VIZZE_PRANCHA A1 EXECUTIVO ARQUITETÔNICO | template |  |
| VZ-Prancha A1 Proposta Layout | VIZZE_PRANCHA A1 PROPOSTA ARQUITETÔNICO | template |  |
| VZ-Prancha A3 Executivo Interiores/Detalhamento | VIZZE_PRANCHA A3 EXECUTIVO INTERIORES | template |  |
| VZ-Puff | VIZZE_PUFF | template + projeto padrão |  |
| VZ-Purificador de Água | VIZZE_PURIFICADOR DE ÁGUA | template |  |
| VZ-Purificador de água | VIZZE_PURIFICADOR DE ÁGUA MOBILIÁRIO | template + projeto padrão |  |
| VZ-Quadro de Distribuição | VIZZE_QUADRO DE DISTRIBUIÇÃO | template |  |
| VZ-Rack | VIZZE_RACK | template + projeto padrão |  |
| VZ-Ralo Linear 10x10 | VIZZE_RALO LINEAR 10X10 | template + projeto padrão |  |
| VZ-Ralo Linear 110cm | VIZZE_RALO LINEAR 110CM | template |  |
| VZ-Recamier | VIZZE_RECAMIER | template + projeto padrão |  |
| VZ-Refletor | VIZZE_REFLETOR | template + projeto padrão |  |
| VZ-Refrigerador | VIZZE_REFRIGERADOR | template + projeto padrão |  |
| VZ-Registro de Gaveta Level-Lift | VIZZE_REGISTRO DE GAVETA LEVEL-LIFT | template |  |
| VZ-RESERVATÓRIO ÁGUA PLUVIAL | VIZZE_RESERVATÓRIO ÁGUA PLUVIAL | projeto padrão |  |
| VZ-Reservatório Água Pluvial | VIZZE_RESERVATÓRIO ÁGUA PLUVIAL | template |  |
| VZ-Ripa (15x50) mm | VIZZE_RIPA (15X50) MM | template |  |
| VZ-Rodameio Santa Luzia Linha | VIZZE_RODAMEIO SANTA LUZIA LINHA | template |  |
| VZ-Rodameio Santa Luzia Retângulo | VIZZE_RODAMEIO SANTA LUZIA RETÂNGULO | template |  |
| VZ-Rodapé porcelanato | VIZZE_RODAPÉ PORCELANATO | template |  |
| VZ-Roupeiro | VIZZE_ROUPEIRO | template + projeto padrão |  |
| VZ-Seta de Elevação | VIZZE_SETA DE ELEVAÇÃO | template |  |
| VIZZE_PAGINAÇÃO DE PISO | VIZZE_SETA PAGINAÇÃO DE PISO | projeto padrão | CONFLITO no projeto padrão com: VIZZE_Paginação de piso1 |
| VIZZE_Paginação de piso1 | VIZZE_SETA PAGINAÇÃO DE PISO | projeto padrão | CONFLITO no projeto padrão com: VIZZE_PAGINAÇÃO DE PISO |
| VZ-Seta Paginação de Piso | VIZZE_SETA PAGINAÇÃO DE PISO | template |  |
| VIZZE_DEMOLIR | VIZZE_SETORIZAÇÃO | projeto padrão |  |
| VZ-Setorização | VIZZE_SETORIZAÇÃO | template |  |
| VZ-Sofá Modular | VIZZE_SOFÁ MODULAR | template + projeto padrão |  |
| VZ-Spot de Embutir Duplo - Quadrado | VIZZE_SPOT DE EMBUTIR DUPLO - QUADRADO | template |  |
| VZ-Spot de Embutir Quadrado | VIZZE_SPOT DE EMBUTIR QUADRADO | template |  |
| VZ-Spot de Embutir Redondo | VIZZE_SPOT DE EMBUTIR REDONDO | template |  |
| VZ-Spot de Sobrepor - Quadrado | VIZZE_SPOT DE SOBREPOR - QUADRADO | template |  |
| VZ-Spot de Sobrepor - Redondo | VIZZE_SPOT DE SOBREPOR - REDONDO | template |  |
| VZ-Spot Direcionável | VIZZE_SPOT DIRECIONÁVEL | template |  |
| VZ-Spot infinity | VIZZE_SPOT INFINITY | template |  |
| VZ-Símbolo Caderno de Pintura Azulrfa | VIZZE_SÍMBOLO CADERNO DE PINTURA AZULRFA | projeto padrão |  |
| VZ-Símbolo Elevação | VIZZE_SÍMBOLO ELEVAÇÃO | template |  |
| VZ-Símbolo Genérico Portas e Janelas | VIZZE_SÍMBOLO GENÉRICO PORTAS E JANELAS | template |  |
| VZ-Símbolo Materiais | VIZZE_SÍMBOLO MATERIAIS | template |  |
| VIZZE_SIMBOLO PAGINAÇÃO PAREDE | VIZZE_SÍMBOLO PAGINAÇÃO PAREDE | projeto padrão |  |
| VZ-Símbolo Paginação Parede | VIZZE_SÍMBOLO PAGINAÇÃO PAREDE | template |  |
| VIZZE_SIMBOLO PAGINAÇÃO PISO | VIZZE_SÍMBOLO PAGINAÇÃO PISO | projeto padrão |  |
| VZ-Símbolo Paginação Piso | VIZZE_SÍMBOLO PAGINAÇÃO PISO | template |  |
| VIZZE_SIMBOLO PAGINAÇÃO RODAPÉ | VIZZE_SÍMBOLO PAGINAÇÃO RODAPÉ | projeto padrão |  |
| VZ-Símbolo Paginação Rodapé | VIZZE_SÍMBOLO PAGINAÇÃO RODAPÉ | template |  |
| VIZZE_SIMBOLO PAPEL DE PAREDE | VIZZE_SÍMBOLO PAPEL DE PAREDE | projeto padrão |  |
| VIZZE_SIMBOLO PINTURA | VIZZE_SÍMBOLO PINTURA | projeto padrão | CONFLITO no projeto padrão com: VZ-Símbolo Caderno de Pintura |
| VZ-Símbolo Caderno de Pintura | VIZZE_SÍMBOLO PINTURA | template + projeto padrão | CONFLITO no projeto padrão com: VIZZE_SIMBOLO PINTURA |
| VZ-Tanque de Encaixe | VIZZE_TANQUE DE ENCAIXE | template |  |
| VZ-TANQUE LAVANDERIA | VIZZE_TANQUE LAVANDERIA | projeto padrão |  |
| VZ-Tanque Lavanderia - Cerâmica | VIZZE_TANQUE LAVANDERIA - CERÂMICA | template |  |
| VZ-TAPETE REDONDO | VIZZE_TAPETE REDONDO | projeto padrão |  |
| VZ-Tapete Redondo | VIZZE_TAPETE REDONDO | template |  |
| VZ-TAPETE RETANGULAR | VIZZE_TAPETE RETANGULAR | projeto padrão |  |
| VZ-Tapete Retangular | VIZZE_TAPETE RETANGULAR | template |  |
| VZ-Tapete Retangular1 | VIZZE_TAPETE RETANGULAR1 | projeto padrão |  |
| VZ-Televisão | VIZZE_TELEVISÃO | template + projeto padrão |  |
| VZ-Terça (60x120) mm | VIZZE_TERÇA (60X120) MM | template |  |
| VZ-Tomada | VIZZE_TOMADA | template + projeto padrão |  |
| VZ-Tomada de Piso | VIZZE_TOMADA DE PISO | template |  |
| TOMADA | VIZZE_TOMADA DISPOSITIVO DE ILUMINAÇÃO | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| TOMADA USB | VIZZE_TOMADA USB | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| VZ-Torneira Banheira | VIZZE_TORNEIRA BANHEIRA | template |  |
| VZ-Torneira de Jardim | VIZZE_TORNEIRA DE JARDIM | template + projeto padrão |  |
| VZ-Torneira Spin-Deca | VIZZE_TORNEIRA SPIN-DECA | template + projeto padrão |  |
| VZ-Torneira Tanque | VIZZE_TORNEIRA TANQUE | template |  |
| VZ-Torneira Tube Bica Alta-Deca | VIZZE_TORNEIRA TUBE BICA ALTA-DECA | template + projeto padrão |  |
| VZ-Torneira Tube Bica Baixa-Deca | VIZZE_TORNEIRA TUBE BICA BAIXA-DECA | template + projeto padrão |  |
| VZ-TORRE | VIZZE_TORRE | projeto padrão |  |
| VZ-Torre Quente | VIZZE_TORRE QUENTE | template + projeto padrão |  |
| VZ-Tubular 120cm | VIZZE_TUBULAR 120CM | template |  |
| VZ-Tubular 60cm | VIZZE_TUBULAR 60CM | template |  |
| VZ-Tubulares | VIZZE_TUBULARES | template |  |
| VZ-Título da Vista | VIZZE_TÍTULO DA VISTA | template |  |
| VZ-Vaga | VIZZE_VAGA | template |  |
| VZ-Vaga Idoso | VIZZE_VAGA IDOSO | template |  |
| VZ-Vaga Moto | VIZZE_VAGA MOTO | template |  |
| VZ-Vaga PNE | VIZZE_VAGA PNE | template |  |
| VZ-Veneziana de Correr 2 Folhas | VIZZE_VENEZIANA DE CORRER 2 FOLHAS | template |  |
| VIZZE_VENEZIANA DE CORRER 2 FOLHAS - Veneziana | VIZZE_VENEZIANA DE CORRER 2 FOLHAS - VENEZIANA | projeto padrão |  |
| VZ-VIDRO GUARDA CORPO | VIZZE_VIDRO GUARDA CORPO | projeto padrão |  |
| VZ-Vidro Guarda Corpo | VIZZE_VIDRO GUARDA CORPO | template |  |
| VZ-Vidro Torre | VIZZE_VIDRO TORRE | template |  |
| VZ-Viga Metálica | VIZZE_VIGA METÁLICA | template |  |
| VZ-Viga Retangular Concreto | VIZZE_VIGA RETANGULAR CONCRETO | template |  |
| VZ-Árvore | VIZZE_ÁRVORE | template |  |

## Tipo de família

| Família (antiga) | Tipo antigo | Tipo novo | Onde | Nota |
|---|---|---|---|---|
| CABEÇA DE NÍVEL | CABEÇA DE NÍVEL | VIZZE_CABEÇA DE NÍVEL | projeto padrão |  |
| DETALHAMENTO PERFIL DE LED EM JUNTA PAULISTA | DETALHAMENTO PERFIL DE LED EM JUNTA PAULISTA | VIZZE_DETALHAMENTO PERFIL DE LED EM JUNTA PAULISTA | projeto padrão |  |
| DETALHAMENTO PONTO DE TV | DETALHAMENTO PONTO DE TV | VIZZE_DETALHAMENTO PONTO DE TV | projeto padrão |  |
| VIZZE_IDENTIFICADOR DE AMBIENTE | VIZZE_Nome + Área + Perímetro | VIZZE_NOME + ÁREA + PERÍMETRO | projeto padrão |  |
| VIZZE_SIMBOLO PAGINAÇÃO PAREDE | VIZZE_SIMBOLO PAGINAÇÃO PAREDE 2 | VIZZE_SÍMBOLO PAGINAÇÃO PAREDE 2 | projeto padrão |  |
| VIZZE_SIMBOLO PAGINAÇÃO PISO | VIZZE_SIMBOLO paginação piso 2 | VIZZE_SÍMBOLO PAGINAÇÃO PISO 2 | projeto padrão |  |
| VIZZE_SIMBOLO PAGINAÇÃO RODAPÉ | VIZZE_SIMBOLO PAGINAÇÃO RODAPÉ 2 | VIZZE_SÍMBOLO PAGINAÇÃO RODAPÉ 2 | projeto padrão |  |
| VIZZE_SIMBOLO PAPEL DE PAREDE | VIZZE_SIMBOLO PAGINAÇÃO PAREDE 2 | VIZZE_SÍMBOLO PAGINAÇÃO PAREDE 2 | projeto padrão |  |
| VIZZE_SIMBOLO PINTURA | VIZZE_SIMBOLO PAGINAÇÃO PAREDE 2 | VIZZE_SÍMBOLO PAGINAÇÃO PAREDE 2 | projeto padrão |  |
| VIZZE_SÍMBOLO RODAPÉ | SÍMBOLO RODAPÉ | VIZZE_SÍMBOLO RODAPÉ | projeto padrão |  |
| VIZZE_TÍTULO DA VISTA | Título da Vista | VIZZE_TÍTULO DA VISTA | projeto padrão |  |
| VZ-Abrigo de Medidores | Abrigo de Medidores | VIZZE_ABRIGO DE MEDIDORES | template |  |
| VZ-Acesso Pedestres | Acesso Pedestres | VIZZE_ACESSO PEDESTRES | template |  |
| VZ-Acesso Veículos | Acesso Veículos | VIZZE_ACESSO VEÍCULOS | template |  |
| VZ-Anotação Calha | VZ-Anotação Calha | VIZZE_ANOTAÇÃO CALHA | template |  |
| VZ-Anotação Componente Elétrico | VZ-Anotação Componente Elétrico | VIZZE_ANOTAÇÃO COMPONENTE ELÉTRICO | template |  |
| VZ-Anotação Componente de Gabinete | VZ-Anotação Componente de Gabinete | VIZZE_ANOTAÇÃO COMPONENTE DE GABINETE | template |  |
| VZ-Anotação Equipamento Especial | VZ-Anotação Equipamento Especial | VIZZE_ANOTAÇÃO EQUIPAMENTO ESPECIAL | template |  |
| VZ-Anotação Escada | VZ-Anotação Escada | VIZZE_ANOTAÇÃO ESCADA | template |  |
| VZ-Anotação Forro | VZ-Anotação Forro | VIZZE_IDENTIFICADOR DE FORRO | template |  |
| VZ-Anotação Genérica | Anotação Genérica | VIZZE_ANOTAÇÃO GENÉRICA | template |  |
| VZ-Anotação Grupo de Modelos | VZ-Anotação Grupo de Modelos | VIZZE_ANOTAÇÃO GRUPO DE MODELOS | template |  |
| VZ-Anotação Guarda Corpo | VZ-Anotação Guarda Corpo | VIZZE_ANOTAÇÃO GUARDA CORPO | template |  |
| VZ-Anotação Janela Corte | VZ-Anotação Janela Corte | VIZZE_IDENTIFICADOR DE JANELA CORTE | template |  |
| VZ-Anotação Material | VZ-Anotação Material | VIZZE_ANOTAÇÃO MATERIAL | template |  |
| VZ-Anotação Mobiliário | VZ-Anotação Mobiliário | VIZZE_ANOTAÇÃO MOBILIÁRIO | template |  |
| VZ-Anotação Modelo Genérico | VZ-Anotação Modelo Genérico | VIZZE_ANOTAÇÃO MODELO GENÉRICO | template |  |
| VZ-Anotação Montagem | VZ-Anotação Montagem | VIZZE_ANOTAÇÃO MONTAGEM | template |  |
| VZ-Anotação Montante Parede Cortina | VZ-Anotação Montante Parede Cortina | VIZZE_ANOTAÇÃO MONTANTE PAREDE CORTINA | template |  |
| VZ-Anotação Nicho | VZ-Anotação Nicho | VIZZE_ANOTAÇÃO NICHO | template |  |
| VZ-Anotação Parede | VZ-Anotação Parede | VIZZE_ANOTAÇÃO PAREDE | template |  |
| VZ-Anotação Perfil | VZ-Anotação Perfil | VIZZE_ANOTAÇÃO PERFIL | template |  |
| VZ-Anotação Peça Hidrossanitária | VZ-Anotação Peça Hidrossanitária | VIZZE_ANOTAÇÃO PEÇA HIDROSSANITÁRIA | template |  |
| VZ-Anotação Pilar Estrutural | VZ-Anotação Pilar Estrutural | VIZZE_ANOTAÇÃO PILAR ESTRUTURAL | template |  |
| VZ-Anotação Piso | VZ-Anotação Piso | VIZZE_ANOTAÇÃO PISO | template |  |
| VZ-Anotação Porta Corte | VZ-Anotação Porta Corte | VIZZE_IDENTIFICADOR DE PORTA CORTE | template |  |
| VZ-Anotação Telhado | VZ-Anotação Telhado | VIZZE_ANOTAÇÃO TELHADO | template |  |
| VZ-Aparador | Aparador | VIZZE_APARADOR | template |  |
| VZ-Aparador | VZ-Aparador | VIZZE_APARADOR | projeto padrão |  |
| VZ-Ar Condicionado Paramétrico | Ar Condicionado Paramétrico | VIZZE_AR CONDICIONADO PARAMÉTRICO | template |  |
| VZ-Ar Condicionado Pramétrico | VZ-Ar Condicionado Pramétrico | VIZZE_AR CONDICIONADO PRAMÉTRICO | projeto padrão |  |
| VZ-Arandela Tartaruga | Arandela Tartaruga | VIZZE_ARANDELA TARTARUGA | template |  |
| VZ-Arandela articulada | VZ-Arandela articulada | VIZZE_ARANDELA ARTICULADA | template + projeto padrão |  |
| VZ-Arbusto | Arbusto | VIZZE_ARBUSTO | template |  |
| VZ-Armário | Armário | VIZZE_ARMÁRIO | template |  |
| VZ-Armário | VZ-Armário | VIZZE_ARMÁRIO | projeto padrão |  |
| VZ-Armário Aéreo | Armário Aéreo | VIZZE_ARMÁRIO AÉREO | template |  |
| VZ-Armário Aéreo | VZ-Armário Aéreo | VIZZE_ARMÁRIO AÉREO | projeto padrão |  |
| VZ-Armário Inferior Cozinha | Armário Inferior Cozinha | VIZZE_ARMÁRIO INFERIOR COZINHA | template |  |
| VZ-Armário Inferior Cozinha | VZ-Armário Inferior Cozinha | VIZZE_ARMÁRIO INFERIOR COZINHA | projeto padrão |  |
| VZ-BANCADA L | VZ-BANCADA L | VIZZE_BANCADA L | projeto padrão |  |
| VZ-BANCADA LISA | VZ-BANCADA LISA | VIZZE_BANCADA LISA | projeto padrão |  |
| VZ-Balaústre | Balaústre | VIZZE_BALAÚSTRE | template |  |
| VZ-Bancada L | VZ-Bancada L | VIZZE_BANCADA L | template |  |
| VZ-Bancada Lisa | Bancada Lisa | VIZZE_BANCADA LISA | template |  |
| VZ-Bancada MDF | Bancada MDF | VIZZE_BANCADA MDF | template |  |
| VZ-Bancada MDF | VZ-Bancada MDF | VIZZE_BANCADA MDF | projeto padrão |  |
| VZ-Banheira Riolax Diana | Banheira Riolax Diana | VIZZE_BANHEIRA RIOLAX DIANA | template |  |
| VZ-Banheira Solta | Banheira Solta | VIZZE_BANHEIRA SOLTA | template |  |
| VZ-Banheira com Hidro 4 Pessoas | Banheira com Hidro 4 Pessoas | VIZZE_BANHEIRA COM HIDRO 4 PESSOAS | template |  |
| VZ-Banqueta | Banqueta | VIZZE_BANQUETA | template |  |
| VZ-Banqueta | VZ-Banqueta | VIZZE_BANQUETA | projeto padrão |  |
| VZ-Boiler | Boiler | VIZZE_BOILER | template |  |
| VZ-Botão | BOTÃO | VIZZE_BOTÃO | template |  |
| VZ-Box Paramétrico | Box Paramétrico | VIZZE_BOX PARAMÉTRICO | template |  |
| VZ-Box Paramétrico | VZ-Box Paramétrico | VIZZE_BOX PARAMÉTRICO | projeto padrão |  |
| VZ-Buxinho | Buxinho | VIZZE_BUXINHO | template |  |
| VZ-CUBA COZINHA PARAMÉTRICA | Cuba cozinha paramétrica | VIZZE_CUBA COZINHA PARAMÉTRICA | projeto padrão |  |
| VZ-Cabeça de Nível | Cabeça de Nível | VIZZE_CABEÇA DE NÍVEL | template |  |
| VZ-Cabide Clean-Deca | VZ-Cabide-Deca Clean | VIZZE_CABIDE-DECA CLEAN | projeto padrão |  |
| VZ-Cadeira | Cadeira | VIZZE_CADEIRA | template |  |
| VZ-Cadeira | VZ-Cadeira | VIZZE_CADEIRA | projeto padrão |  |
| VZ-Cadeira Escritório | Cadeira Escritório | VIZZE_CADEIRA ESCRITÓRIO | template |  |
| VZ-Cadeira Escritório | VZ-Cadeira Escritório | VIZZE_CADEIRA ESCRITÓRIO | projeto padrão |  |
| VZ-Caibro (50x60) mm | Caibro (50x60) mm | VIZZE_CAIBRO (50X60) MM | template |  |
| VZ-Carro | Carro | VIZZE_CARRO | template |  |
| VZ-Casa de Gás | Casa de Gás | VIZZE_CASA DE GÁS | template |  |
| VZ-Cervejeira | Cervejeira | VIZZE_CERVEJEIRA | template |  |
| VZ-Churrasqueira | Churrasqueira | VIZZE_CHURRASQUEIRA | template |  |
| VZ-Churrasqueira | VZ-Churrasqueira | VIZZE_CHURRASQUEIRA | projeto padrão |  |
| VZ-Churrasqueira a Gás | Churrasqueira a Gás | VIZZE_CHURRASQUEIRA A GÁS | template |  |
| VZ-Churrasqueira a Gás | VZ-Churrasqueira a Gás | VIZZE_CHURRASQUEIRA A GÁS | projeto padrão |  |
| VZ-Chuveiro Acqua Plus-Deca | Chuveiro Acqua Plus-Deca | VIZZE_CHUVEIRO ACQUA PLUS-DECA | template |  |
| VZ-Chuveiro Acqua Plus-Deca | VZ-Chuveiro Acqua Plus-Deca | VIZZE_CHUVEIRO ACQUA PLUS-DECA | projeto padrão |  |
| VZ-Chuveiro TecnoShower-Docol | Chuveiro TecnoShower-Docol | VIZZE_CHUVEIRO TECNOSHOWER-DOCOL | template |  |
| VZ-Chuveiro de Piso Externo | Chuveiro de Piso Externo | VIZZE_CHUVEIRO DE PISO EXTERNO | template |  |
| VZ-Chuveiro de Teto | Chuveiro de Teto | VIZZE_CHUVEIRO DE TETO | template |  |
| VZ-Claraboia | Claraboia | VIZZE_CLARABOIA | template |  |
| VZ-Coifa de Embutir | Coifa de Embutir | VIZZE_COIFA DE EMBUTIR | template |  |
| VZ-Coifa de Embutir | VZ-Coifa de Embutir | VIZZE_COIFA DE EMBUTIR | projeto padrão |  |
| VZ-Coifa de Ilha | Coifa de Ilha | VIZZE_COIFA DE ILHA | template |  |
| VZ-Coifa de Ilha | VZ-Coifa de Ilha | VIZZE_COIFA DE ILHA | projeto padrão |  |
| VZ-Coifa de Ilha Redonda | Coifa de Ilha Redonda | VIZZE_COIFA DE ILHA REDONDA | template |  |
| VZ-Coifa de Ilha Redonda | VZ-Coifa de Ilha Redonda | VIZZE_COIFA DE ILHA REDONDA | projeto padrão |  |
| VZ-Coifa de Parede | Coifa de Parede | VIZZE_COIFA DE PAREDE | template |  |
| VZ-Coifa de Parede | VZ-Coifa de Parede | VIZZE_COIFA DE PAREDE | projeto padrão |  |
| VZ-Colchão | Colchão | VIZZE_COLCHÃO | template |  |
| VZ-Computador de Mesa | Computador de Mesa | VIZZE_COMPUTADOR DE MESA | template |  |
| VZ-Computador de Mesa | VZ-Computador de Mesa | VIZZE_COMPUTADOR DE MESA | projeto padrão |  |
| VZ-Condensadora | Condensadora | VIZZE_CONDENSADORA | template |  |
| VZ-CookTop 1 Boca | VZ-CookTop | VIZZE_COOKTOP | projeto padrão |  |
| VZ-CookTop 1 Boca | CookTop 1 Boca | VIZZE_COOKTOP 1 BOCA | template |  |
| VZ-CookTop 2 Bocas | CookTop 2 Bocas | VIZZE_COOKTOP 2 BOCAS | template |  |
| VZ-CookTop 4 Bocas | CookTop 4 Bocas | VIZZE_COOKTOP 4 BOCAS | template |  |
| VZ-CookTop 5 Bocas | VZ-CookTop | VIZZE_COOKTOP | projeto padrão |  |
| VZ-CookTop 5 Bocas | CookTop 5 Bocas | VIZZE_COOKTOP 5 BOCAS | template |  |
| VZ-CookTop Indução 2  Bocas | VZ-CookTop | VIZZE_COOKTOP | projeto padrão |  |
| VZ-CookTop Indução 2 Bocas | CookTop Indução 2 Bocas | VIZZE_COOKTOP INDUÇÃO 2 BOCAS | template |  |
| VZ-CookTop Indução 4  Bocas | VZ-CookTop | VIZZE_COOKTOP | projeto padrão |  |
| VZ-CookTop Indução 4 Bocas | CookTop Indução 4 Bocas | VIZZE_COOKTOP INDUÇÃO 4 BOCAS | template |  |
| VZ-CookTop Indução 5 Bocas | VZ-CookTop | VIZZE_COOKTOP | projeto padrão |  |
| VZ-CookTop Indução 5 Bocas | CookTop Indução 5 Bocas | VIZZE_COOKTOP INDUÇÃO 5 BOCAS | template |  |
| VZ-Corte Retangular | Corte Retangular | VIZZE_CORTE RETANGULAR | template + projeto padrão |  |
| VZ-Corte Retangular Arredondado | Corte Retangular Arredondado | VIZZE_CORTE RETANGULAR ARREDONDADO | template |  |
| VZ-Cortina | Cortina | VIZZE_CORTINA | template |  |
| VZ-Cortina | VZ-Puff | VIZZE_PUFF | projeto padrão |  |
| VZ-Costela de Adão | Costela de Adão | VIZZE_COSTELA DE ADÃO | template |  |
| VZ-Cota de Nível PNT | Cota de Nível PNT | VIZZE_COTA DE NÍVEL PNT | template |  |
| VZ-Cuba Cozinha Paramétrica | Cuba cozinha paramétrica | VIZZE_CUBA COZINHA PARAMÉTRICA | template |  |
| VZ-Cuba de Sobrepor Retangular | Cuba de Sobrepor Retangular | VIZZE_CUBA DE SOBREPOR RETANGULAR | template |  |
| VZ-Detalhamento Perfil de LED em Junta Paulista | Detalhamento Perfil de LED em Junta Paulista | VIZZE_DETALHAMENTO PERFIL DE LED EM JUNTA PAULISTA | template |  |
| VZ-Detalhamento Ponto de TV | Detalhamento Ponto de TV | VIZZE_DETALHAMENTO PONTO DE TV | template |  |
| VZ-Ducha Higiênica Level-Lift | Ducha Higiênica Level-Lift | VIZZE_DUCHA HIGIÊNICA LEVEL-LIFT | template |  |
| VZ-ESQUADRIA DE CORRER | VZ-ESQUADRIA DE CORRER | VIZZE_ESQUADRIA DE CORRER | projeto padrão |  |
| VZ-ESQUADRIA DE CORRER L | VZ-ESQUADRIA DE CORRER L | VIZZE_ESQUADRIA DE CORRER L | projeto padrão |  |
| VZ-Elevação de Fachadas | Elevação de Fachadas | VIZZE_ELEVAÇÃO DE FACHADAS | template |  |
| VZ-Elevação de Fachadas - Bloco | Elevação de Fachadas - Bloco | VIZZE_ELEVAÇÃO DE FACHADAS - BLOCO | template |  |
| VZ-Espelho de Apoio | Espelho de apoio | VIZZE_ESPELHO DE APOIO | template |  |
| VZ-Espeto de Jardim | Espeto de Jardim | VIZZE_ESPETO DE JARDIM | template |  |
| VZ-Esquadria de Correr | Esquadria de Correr | VIZZE_ESQUADRIA DE CORRER | template |  |
| VZ-Esquadria de Correr com Painel | Esquadria de Correr com Painel | VIZZE_ESQUADRIA DE CORRER COM PAINEL | template |  |
| VZ-Esquadria de Correr em L | Esquadria de Correr em L | VIZZE_ESQUADRIA DE CORRER EM L | template |  |
| VZ-Esquadria de Correr em MDF | Esquadria de Correr em MDF | VIZZE_ESQUADRIA DE CORRER EM MDF | template |  |
| VZ-Estante | Estante | VIZZE_ESTANTE | template |  |
| VZ-Estante | VZ-Estante | VIZZE_ESTANTE | projeto padrão |  |
| VZ-Extremidade de Corte Superior | Extremidade de Corte Superior | VIZZE_EXTREMIDADE DE CORTE SUPERIOR | template + projeto padrão |  |
| VZ-Fogão de embutir | Fogão de embutir | VIZZE_FOGÃO DE EMBUTIR | template |  |
| VZ-Forno e Micro de embutir | Forno e Micro de embutir | VIZZE_FORNO E MICRO DE EMBUTIR | template |  |
| VZ-Geladeira | Geladeira | VIZZE_GELADEIRA | template |  |
| VZ-Geladeira | VZ-Geladeira | VIZZE_GELADEIRA | projeto padrão |  |
| VZ-Geladeira Side by Side | Geladeira Side by Side | VIZZE_GELADEIRA SIDE BY SIDE | template |  |
| VZ-Geladeira Side by Side | VZ-Geladeira Side by Side | VIZZE_GELADEIRA SIDE BY SIDE | projeto padrão |  |
| VZ-Gás | Gás | VIZZE_GÁS | template |  |
| VZ-Identificador Cabeça de Nível | Identificador Cabeça de Nível | VIZZE_IDENTIFICADOR CABEÇA DE NÍVEL | template |  |
| VZ-Identificador Caimento de Laje | Identificador Caimento de Laje | VIZZE_CAIMENTO DE LAJE | template |  |
| VZ-Identificador Componente de Gabinete | Identificador Componente de Gabinete | VIZZE_IDENTIFICADOR DE COMPONENTE DE GABINETE | template |  |
| VZ-Identificador Corte Horizontal | Identificador Corte Horizontal | VIZZE_IDENTIFICADOR CORTE HORIZONTAL | template |  |
| VZ-Identificador Elevação em Corte | Identificador Elevação em Corte | VIZZE_IDENTIFICADOR ELEVAÇÃO EM CORTE | template |  |
| VZ-Identificador Elevação em Planta | Identificador Elevação em Planta | VIZZE_IDENTIFICADOR ELEVAÇÃO EM PLANTA | template |  |
| VZ-Identificador Escrito Janela 1-100 | VZ-Identificador Escritro Janela 1-100 | VIZZE_IDENTIFICADOR ESCRITO JANELA 1-100 | template |  |
| VZ-Identificador Escrito Janela 1-50 | VZ-Identificador Escritro Janela 1-50 | VIZZE_IDENTIFICADOR ESCRITO JANELA 1-50 | template |  |
| VZ-Identificador Escrito Porta 1-100 | VZ-Identificador Escritro Porta 1-100 | VIZZE_IDENTIFICADOR ESCRITO PORTA 1-100 | template |  |
| VZ-Identificador Escrito Porta 1-50 | VZ-Identificador Escritro Porta 1-50 | VIZZE_IDENTIFICADOR ESCRITO PORTA 1-50 | template |  |
| VZ-Identificador de Ambiente | Identificador de Ambiente | VIZZE_IDENTIFICADOR DE AMBIENTE | template |  |
| VZ-Identificador de Ambiente Corte | Identificador de Ambiente Corte | VIZZE_IDENTIFICADOR DE AMBIENTE CORTE | template |  |
| VZ-Identificador de Janela | Identificador de Janela | VIZZE_IDENTIFICADOR DE JANELA | template |  |
| VZ-Identificador de Material | Identificador de Material | VIZZE_IDENTIFICADOR DE MATERIAL | template |  |
| VZ-Identificador de Material Corte | Identificador de Material Corte | VIZZE_IDENTIFICADOR DE MATERIAL CORTE | template |  |
| VZ-Identificador de Nicho | Identificador de Nicho | VIZZE_IDENTIFICADOR DE NICHO | template |  |
| VZ-Inversor fotovoltáico | Inversor fotovoltáico | VIZZE_INVERSOR FOTOVOLTAICO | template + projeto padrão |  |
| VZ-JANELA FIXA | VZ-JANELA FIXA | VIZZE_JANELA FIXA | projeto padrão |  |
| VZ-JANELA FIXA | VZ-JANELA FIXA 2 | VIZZE_JANELA FIXA 2 | projeto padrão |  |
| VZ-JANELA MAXIM-AR | VZ-JANELA MAXIM-AR | VIZZE_JANELA MAXIM-AR | projeto padrão |  |
| VZ-JANELA PADRÃO | VZ-JANELA PADRÃO | VIZZE_JANELA PADRÃO | projeto padrão |  |
| VZ-JANELA VIDRO FIXO INFERIOR | VZ-JANELA VIDRO FIXO INFERIOR | VIZZE_JANELA VIDRO FIXO INFERIOR | projeto padrão |  |
| VZ-Janela Fixa | Janela Fixa | VIZZE_JANELA FIXA | template |  |
| VZ-Janela Fixa com Painel | Janela Fixa com Painel | VIZZE_JANELA FIXA COM PAINEL | template |  |
| VZ-Janela Maxim-ar | Janela Maxim-ar | VIZZE_JANELA MAXIM-AR | template |  |
| VZ-Janela Maxim-ar Com Painel | Janela Maxim-ar Com Painel | VIZZE_JANELA MAXIM-AR COM PAINEL | template |  |
| VZ-Janela Padrão | Janela Padrão | VIZZE_JANELA PADRÃO | template |  |
| VZ-Janela Padrão com Painel | Janela Padrão com Painel | VIZZE_JANELA PADRÃO COM PAINEL | template |  |
| VZ-Janela Vidro Fixo Inferior | Janela Vidro Fixo Inferior | VIZZE_JANELA VIDRO FIXO INFERIOR | template |  |
| VZ-Janela em L | Janela em L | VIZZE_JANELA EM L | template |  |
| VZ-Lava Louças | Lava Louças | VIZZE_LAVA LOUÇAS | template |  |
| VZ-Lava Louças | VZ-Lava Louças | VIZZE_LAVA LOUÇAS | projeto padrão |  |
| VZ-Lava e seca | VZ-Máquina de lavar | VIZZE_MÁQUINA DE LAVAR | projeto padrão |  |
| VZ-Lavatório com Coluna | Lavatório com Coluna | VIZZE_LAVATÓRIO COM COLUNA | template |  |
| VZ-Luminaria High Bay | VZ-Luminaria High Bay | VIZZE_LUMINARIA HIGH BAY | template |  |
| VZ-Mesa de Cabeceira | Mesa de Cabeceira | VIZZE_MESA DE CABECEIRA | template |  |
| VZ-Mesa de Cabeceira | VZ-Mesa de Cabeceira | VIZZE_MESA DE CABECEIRA | projeto padrão |  |
| VZ-Mesa de Jantar Orgânica | Mesa de Jantar Orgânica | VIZZE_MESA DE JANTAR ORGÂNICA | template |  |
| VZ-Mesa de Jantar Orgânica | VZ-Mesa de Jantar Orgânica | VIZZE_MESA DE JANTAR ORGÂNICA | projeto padrão |  |
| VZ-Mesa de Jantar Oval | Mesa de Jantar Oval | VIZZE_MESA DE JANTAR OVAL | template |  |
| VZ-Mesa de Jantar Redonda | Mesa de Jantar Redonda | VIZZE_MESA DE JANTAR REDONDA | template |  |
| VZ-Mesa de Jantar Redonda | VZ-Mesa de Jantar Redonda | VIZZE_MESA DE JANTAR REDONDA | projeto padrão |  |
| VZ-Mesa de Jantar Retângular | Mesa de Jantar Retângular | VIZZE_MESA DE JANTAR RETANGULAR | template |  |
| VZ-Mesa de Jantar Retângular | VZ-Mesa de Jantar Retângular | VIZZE_MESA DE JANTAR RETANGULAR | projeto padrão |  |
| VZ-Mesa lateral | Mesa lateral | VIZZE_MESA LATERAL | template + projeto padrão |  |
| VZ-Misturador de Parede Cubo-Deca | Misturador de Parede Cubo-Deca | VIZZE_MISTURADOR DE PAREDE CUBO-DECA | template |  |
| VZ-Misturador de Parede Cubo-Deca | VZ-Misturador de Parede Cubo-Deca | VIZZE_MISTURADOR DE PAREDE CUBO-DECA | projeto padrão |  |
| VZ-Monocomando Chuveiro Level-Deca | Monocomando Chuveiro Level-Deca | VIZZE_MONOCOMANDO CHUVEIRO LEVEL-DECA | template |  |
| VZ-Monocomando Chuveiro Level-Deca | VZ-Monocomando Chuveiro Level-Deca | VIZZE_MONOCOMANDO CHUVEIRO LEVEL-DECA | projeto padrão |  |
| VZ-Monocomando Level Bica Alta-Deca | Monocomando Level Bica Alta-Deca | VIZZE_MONOCOMANDO LEVEL BICA ALTA-DECA | template |  |
| VZ-Monocomando Level Bica Alta-Deca | VZ-Monocomando Level Bica Alta-Deca | VIZZE_MONOCOMANDO LEVEL BICA ALTA-DECA | projeto padrão |  |
| VZ-Monocomando Level Bica Baixa-Deca | Monocomando Level Bica Baixa-Deca | VIZZE_MONOCOMANDO LEVEL BICA BAIXA-DECA | template |  |
| VZ-Monocomando Level Bica Baixa-Deca | VZ-Monocomando Level Bica Baixa-Deca | VIZZE_MONOCOMANDO LEVEL BICA BAIXA-DECA | projeto padrão |  |
| VZ-Monocomando Level Bica Média-Deca | Monocomando Level Bica Média-Deca | VIZZE_MONOCOMANDO LEVEL BICA MÉDIA-DECA | template |  |
| VZ-Monocomando Level Bica Média-Deca | VZ-Monocomando Level Bica Média-Deca | VIZZE_MONOCOMANDO LEVEL BICA MÉDIA-DECA | projeto padrão |  |
| VZ-Máquina de lavar | Máquina de lavar | VIZZE_MÁQUINA DE LAVAR | template |  |
| VZ-NICHO | Nicho | VIZZE_NICHO | projeto padrão |  |
| VZ-Nicho | Nicho | VIZZE_NICHO | template |  |
| VZ-Nicho Geladeira | VZ-Nicho Geladeira | VIZZE_NICHO GELADEIRA | template + projeto padrão |  |
| VZ-Norte | Norte | VIZZE_NORTE | template |  |
| VZ-Nível | Nível | VIZZE_NÍVEL | template |  |
| VZ-Nível Corte | Nível Corte | VIZZE_NÍVEL CORTE | template |  |
| VZ-PORTA DE CORRER 1 FOLHA | VZ-PORTA DE CORRER 1 FOLHA | VIZZE_PORTA DE CORRER 1 FOLHA | projeto padrão |  |
| VZ-PORTA DE CORRER 1 FOLHA EMBUTIR | VZ-PORTA DE CORRER 1 FOLHA EMBUTIR | VIZZE_PORTA DE CORRER 1 FOLHA EMBUTIR | projeto padrão |  |
| VZ-PORTA DE CORRER 1 FOLHA EMBUTIR | VZ-PORTA DE CORRER 1 FOLHA EMBUTIR 80M | VIZZE_PORTA DE CORRER 1 FOLHA EMBUTIR 80M | projeto padrão |  |
| VZ-PORTA PIVOTANTE | VZ-PORTA PIVOTANTE | VIZZE_PORTA PIVOTANTE | projeto padrão |  |
| VZ-PORTÃO DE CORRER | VZ-PORTÃO DE CORRER | VIZZE_PORTÃO DE CORRER | projeto padrão |  |
| VZ-PORTÃO DE CORRER VAZADO | VZ-PORTÃO DE CORRER VAZADO | VIZZE_PORTÃO DE CORRER VAZADO | projeto padrão |  |
| VZ-PORTÃO DE ELEVAÇÃO | VZ-PORTÃO DE ELEVAÇÃO | VIZZE_PORTÃO DE ELEVAÇÃO | projeto padrão |  |
| VZ-Palmeira | Palmeira | VIZZE_PALMEIRA | template |  |
| VZ-Pendente | Pendente | VIZZE_PENDENTE | template |  |
| VZ-Pendente Ilha | Pendente Ilha | VIZZE_PENDENTE ILHA | template |  |
| VZ-Perfil de LED - Marcenaria | Perfil de LED - Marcenaria | VIZZE_PERFIL DE LED - MARCENARIA | template |  |
| VZ-Pilar Retangular | Pilar Retangular | VIZZE_PILAR RETANGULAR | template |  |
| VZ-Placa 1 tecla | VZ-Placa uma tecla | VIZZE_PLACA UMA TECLA | template |  |
| VZ-Placa 2 Teclas | Placa 2 Teclas | VIZZE_PLACA 2 TECLAS | template + projeto padrão |  |
| VZ-Placa 3 Teclas | Placa 3 Teclas | VIZZE_PLACA 3 TECLAS | template + projeto padrão |  |
| VZ-Placa 4 Teclas | Placa 4 Teclas | VIZZE_PLACA 4 TECLAS | template + projeto padrão |  |
| VZ-Placa 6 Teclas | Placa 6 Teclas | VIZZE_PLACA 6 TECLAS | template |  |
| VZ-Placa Horizontal 1 Tecla | Placa Horizontal 1 Tecla | VIZZE_PLACA HORIZONTAL 1 TECLA | template |  |
| VZ-Placa Horizontal 1 Tecla | VZ-Placa horizontal uma tecla | VIZZE_PLACA HORIZONTAL UMA TECLA | template |  |
| VZ-Placa Horizontal 2 Teclas | Placa Horizontal 2 Teclas | VIZZE_PLACA HORIZONTAL 2 TECLAS | template |  |
| VZ-Placa cega | Placa Cega | VIZZE_PLACA CEGA | template |  |
| VZ-Placa de Piso Dupla | Placa de Piso Dupla | VIZZE_PLACA DE PISO DUPLA | template + projeto padrão |  |
| VZ-Placa horizontal duas teclas | VZ-Placa horizontal duas teclas | VIZZE_PLACA HORIZONTAL DUAS TECLAS | template |  |
| VZ-Placa uma tecla | VZ-Placa uma tecla | VIZZE_PLACA UMA TECLA | projeto padrão |  |
| VZ-Plafon Quadrado | Plafon Quadrado | VIZZE_PLAFON QUADRADO | template |  |
| VZ-Plafon Redondo | Plafon Redondo | VIZZE_PLAFON REDONDO | template + projeto padrão |  |
| VZ-Poltrona | Poltrona | VIZZE_POLTRONA | template |  |
| VZ-Poltrona | VZ-Poltrona | VIZZE_POLTRONA | projeto padrão |  |
| VZ-Porta Duas Cores | Porta Duas Cores | VIZZE_PORTA DUAS CORES | template |  |
| VZ-Porta Elevador | VZ-Porta Elevador | VIZZE_PORTA ELEVADOR | template |  |
| VZ-Porta Pivotante | Porta Pivotante | VIZZE_PORTA PIVOTANTE | template |  |
| VZ-Porta Ripada | Porta Ripada | VIZZE_PORTA RIPADA | template |  |
| VZ-Porta Toalha Barra Clean-Deca | VZ-Porta Toalha Barra-Deca Clean | VIZZE_PORTA TOALHA BARRA-DECA CLEAN | projeto padrão |  |
| VZ-Porta Vazada | Porta Vazada | VIZZE_PORTA VAZADA | template |  |
| VZ-Porta Veneziana com Vidro | Porta Veneziana com Vidro | VIZZE_PORTA VENEZIANA COM VIDRO | template |  |
| VZ-Porta Veneziana sem Vidro | Porta Veneziana sem Vidro | VIZZE_PORTA VENEZIANA SEM VIDRO | template |  |
| VZ-Porta de Correr 1 Folha | Porta de Correr 1 Folha | VIZZE_PORTA DE CORRER 1 FOLHA | template |  |
| VZ-Porta de Correr Embutida 1 Folha | Porta de Correr Embutida 1 Folha | VIZZE_PORTA DE CORRER EMBUTIDA 1 FOLHA | template |  |
| VZ-Porta de Giro | Porta de Giro | VIZZE_PORTA DE GIRO | template |  |
| VZ-Porta de Giro Mimetizada | Porta de Giro Mimetizada | VIZZE_PORTA DE GIRO MIMETIZADA | template |  |
| VZ-Porta de Giro com Vidro | Porta de Giro com Vidro | VIZZE_PORTA DE GIRO COM VIDRO | template |  |
| VZ-Porta de Vidro | VZ-Porta de Vidro | VIZZE_PORTA DE VIDRO | template |  |
| VZ-Porta de Vidro | VZ-Porta de Vidro 70 | VIZZE_PORTA DE VIDRO 70 | projeto padrão |  |
| VZ-Porta de Vidro | VZ-Porta de Vidro 80 | VIZZE_PORTA DE VIDRO 80 | projeto padrão |  |
| VZ-Porta de Vidro Parede Cortina 1 Folha | VZ-Porta de Vidro Parede Cortina 1 Folha | VIZZE_PORTA DE VIDRO PAREDE CORTINA 1 FOLHA | template |  |
| VZ-Porta de Vidro Parede Cortina 2 Folhas | VZ-Porta de Vidro Parede Cortina 2 Folhas | VIZZE_PORTA DE VIDRO PAREDE CORTINA 2 FOLHAS | template |  |
| VZ-Portão Barracão | Portão Barracão | VIZZE_PORTÃO BARRACÃO | template |  |
| VZ-Portão de Correr | Portão de Correr | VIZZE_PORTÃO DE CORRER | template |  |
| VZ-Portão de Correr 2 Folhas | Portão de Correr 2 Folhas | VIZZE_PORTÃO DE CORRER 2 FOLHAS | template |  |
| VZ-Portão de Correr Vazado | Portão de Correr Vazado | VIZZE_PORTÃO DE CORRER VAZADO | template |  |
| VZ-Portão de Elevação | Portão de Elevação | VIZZE_PORTÃO DE ELEVAÇÃO | template |  |
| VZ-Portão de Pedestre | Portão de Pedestre | VIZZE_PORTÃO DE PEDESTRE | template + projeto padrão |  |
| VZ-Portão de Vazado | Portão de Vazado | VIZZE_PORTÃO DE VAZADO | template + projeto padrão |  |
| VZ-Prancha A1 Detalhes Arquitetônico | Prancha A1 Detalhes Arquitetônico | VIZZE_PRANCHA A1 DETALHES ARQUITETÔNICO | template |  |
| VZ-Prancha A1 Executivo Arquitetônico | Prancha A1 Executivo Arquitetônico | VIZZE_PRANCHA A1 EXECUTIVO ARQUITETÔNICO | template |  |
| VZ-Prancha A1 Proposta Layout | Prancha A1 Proposta Layout | VIZZE_PRANCHA A1 PROPOSTA ARQUITETÔNICO | template |  |
| VZ-Prancha A3 Executivo Interiores/Detalhamento | Prancha A3 Executivo Interiores/Detalhamento | VIZZE_PRANCHA A3 EXECUTIVO INTERIORES | template |  |
| VZ-Puff | Puff | VIZZE_PUFF | template |  |
| VZ-Puff | VZ-Puff | VIZZE_PUFF | projeto padrão |  |
| VZ-Purificador de Água | Purificador de Água | VIZZE_PURIFICADOR DE ÁGUA | template |  |
| VZ-Purificador de água | Purificador de água | VIZZE_PURIFICADOR DE ÁGUA MOBILIÁRIO | template |  |
| VZ-Rack | Rack | VIZZE_RACK | template |  |
| VZ-Rack | VZ-Rack | VIZZE_RACK | projeto padrão |  |
| VZ-Recamier | Recamier | VIZZE_RECAMIER | template |  |
| VZ-Recamier | VZ-Recamier | VIZZE_RECAMIER | projeto padrão |  |
| VZ-Refletor | Refletor | VIZZE_REFLETOR | template + projeto padrão |  |
| VZ-Refrigerador | Refrigerador | VIZZE_REFRIGERADOR | template |  |
| VZ-Refrigerador | VZ-Refrigerador | VIZZE_REFRIGERADOR | projeto padrão |  |
| VZ-Registro de Gaveta Level-Lift | Registro de Gaveta Level-Lift | VIZZE_REGISTRO DE GAVETA LEVEL-LIFT | template |  |
| VZ-Ripa (15x50) mm | Ripa (15x50) mm | VIZZE_RIPA (15X50) MM | template |  |
| VZ-Rodameio Santa Luzia Linha | Rodameio Santa Luzia Linha | VIZZE_RODAMEIO SANTA LUZIA LINHA | template |  |
| VZ-Rodameio Santa Luzia Retângulo | Rodameio Santa Luzia Retângulo | VIZZE_RODAMEIO SANTA LUZIA RETÂNGULO | template |  |
| VZ-Roupeiro | Roupeiro | VIZZE_ROUPEIRO | template |  |
| VZ-Roupeiro | VZ-Roupeiro | VIZZE_ROUPEIRO | projeto padrão |  |
| VZ-Seta de Elevação | Seta de Elevação | VIZZE_SETA DE ELEVAÇÃO | template |  |
| VZ-Setorização | Setorização | VIZZE_SETORIZAÇÃO | template |  |
| VZ-Sofá Modular | VZ-Sofá Modular | VIZZE_SOFÁ MODULAR | template + projeto padrão |  |
| VZ-Sofá Modular | Sofá Modular | VIZZE_SOFÁ MODULAR 2 | template |  |
| VZ-Spot Direcionável | VZ-Spot Direcionável | VIZZE_SPOT DIRECIONÁVEL | template |  |
| VZ-Spot infinity | VZ-Spot Preto | VIZZE_SPOT PRETO | template |  |
| VZ-Símbolo Elevação | Símbolo Elevação | VIZZE_SÍMBOLO ELEVAÇÃO | template |  |
| VZ-Símbolo Genérico Portas e Janelas | Símbolo Genérico Portas e Janelas | VIZZE_SÍMBOLO GENÉRICO PORTAS E JANELAS | template |  |
| VZ-Símbolo Materiais | Símbolo Materiais | VIZZE_SÍMBOLO MATERIAIS | template |  |
| VZ-TAPETE REDONDO | VZ-TAPETE REDONDO | VIZZE_TAPETE REDONDO | projeto padrão |  |
| VZ-TAPETE RETANGULAR | VZ-TAPETE RETANGULAR | VIZZE_TAPETE RETANGULAR | projeto padrão |  |
| VZ-TORRE | TORRE | VIZZE_TORRE | projeto padrão |  |
| VZ-Tapete Redondo | Tapete Redondo | VIZZE_TAPETE REDONDO | template |  |
| VZ-Tapete Retangular | Tapete Retangular | VIZZE_TAPETE RETANGULAR | template |  |
| VZ-Televisão | Televisão | VIZZE_TELEVISÃO | template |  |
| VZ-Televisão | VZ-Televisão | VIZZE_TELEVISÃO | projeto padrão |  |
| VZ-Televisão | VZ-Televisão 2 | VIZZE_TELEVISÃO 2 | projeto padrão |  |
| VZ-Televisão | VZ-Televisão 3 | VIZZE_TELEVISÃO 3 | projeto padrão |  |
| VZ-Terça (60x120) mm | Terça (60x120) mm | VIZZE_TERÇA (60X120) MM | template |  |
| VZ-Tomada de Piso | Tomada de Piso | VIZZE_TOMADA DE PISO | template |  |
| VZ-Torneira Spin-Deca | Torneira Spin-Deca | VIZZE_TORNEIRA SPIN-DECA | template |  |
| VZ-Torneira Spin-Deca | VZ-Torneira Spin-Deca | VIZZE_TORNEIRA SPIN-DECA | projeto padrão |  |
| VZ-Torneira Tanque | Torneira Tanque | VIZZE_TORNEIRA TANQUE | template |  |
| VZ-Torneira Tube Bica Alta-Deca | Torneira Tube Bica Alta-Deca | VIZZE_TORNEIRA TUBE BICA ALTA-DECA | template |  |
| VZ-Torneira Tube Bica Alta-Deca | VZ-Torneira Tube Bica Alta-Deca | VIZZE_TORNEIRA TUBE BICA ALTA-DECA | projeto padrão |  |
| VZ-Torneira Tube Bica Baixa-Deca | Torneira Tube Bica Baixa-Deca | VIZZE_TORNEIRA TUBE BICA BAIXA-DECA | template |  |
| VZ-Torneira Tube Bica Baixa-Deca | VZ-Torneira Tube Bica Baixa-Deca | VIZZE_TORNEIRA TUBE BICA BAIXA-DECA | projeto padrão |  |
| VZ-Torneira de Jardim | Torneira de Jardim | VIZZE_TORNEIRA DE JARDIM | template + projeto padrão |  |
| VZ-Torre Quente | Torre Quente | VIZZE_TORRE QUENTE | template |  |
| VZ-Torre Quente | VZ-Torre Quente | VIZZE_TORRE QUENTE | projeto padrão |  |
| VZ-Tubular 60cm | Tubular 60cm | VIZZE_TUBULAR 60CM | template |  |
| VZ-Título da Vista | Título da Vista | VIZZE_TÍTULO DA VISTA | template |  |
| VZ-Vaga | Vaga | VIZZE_VAGA | template |  |
| VZ-Vaga Idoso | Vaga Idoso | VIZZE_VAGA IDOSO | template |  |
| VZ-Vaga Moto | Vaga Moto | VIZZE_VAGA MOTO | template |  |
| VZ-Vaga PNE | Vaga PNE | VIZZE_VAGA PNE | template |  |
| VZ-Veneziana de Correr 2 Folhas | Veneziana de Correr 2 Folhas | VIZZE_VENEZIANA DE CORRER 2 FOLHAS | template |  |
| VZ-Viga Retangular Concreto | Viga Retangular Concreto | VIZZE_VIGA RETANGULAR CONCRETO | template |  |
| VZ-Árvore | Árvore | VIZZE_ÁRVORE | template |  |
| VZ_Ar Condicionado - 1 Via | Ar Condicionado - 1 Via | VIZZE_AR CONDICIONADO - 1 VIA | template |  |
| VZ_Ar Condicionado - Cassete | Ar Condicionado - Cassete | VIZZE_AR CONDICIONADO - CASSETE | template |  |
| VZ_Ar Condicionado - Split | Ar Condicionado - Split | VIZZE_AR CONDICIONADO - SPLIT | template |  |

## Região preenchida

| Antigo | Novo | Onde | Nota |
|---|---|---|---|
| AZUL | VIZZE_AZUL | projeto padrão |  |
| VZ-Branco | VIZZE_BRANCO | template |  |
| CALHA | VIZZE_CALHA METÁLICA | projeto padrão |  |
| VZ-Calha Metálica | VIZZE_CALHA METÁLICA | template |  |
| CINZA | VIZZE_CINZA | projeto padrão | CONFLITO no projeto padrão: "VIZZE_CINZA" já existe |
| .SÓLIDO_CINZA TRANSPARENTE | VIZZE_CINZA TRANSPARENTE | projeto padrão |  |
| VZ-Cinza Transparente | VIZZE_CINZA TRANSPARENTE | template |  |
| CORTINEIRO ILUMINADO | VIZZE_CORTINEIRO ILUMINADO | projeto padrão |  |
| VZ-Cortineiro Iluminado | VIZZE_CORTINEIRO ILUMINADO | template |  |
| FORRO DE GESSO JUNTA PAULISTA | VIZZE_FORRO DE GESSO COM JUNTA PAULISTA | projeto padrão |  |
| VZ-Forro de Gesso com Junta Paulista | VIZZE_FORRO DE GESSO COM JUNTA PAULISTA | template |  |
| VZ-Forro de Lambril de Madeira | VIZZE_FORRO DE LAMBRIL DE MADEIRA | template |  |
| GRAMA | VIZZE_GRAMA | projeto padrão | UNIFICAR (decidido pelo arquiteto, 09/12/2026): se o documento tiver mais de um, os elementos passam para um só e o duplicado é apagado |
| VERDE GRAMA | VIZZE_GRAMA | projeto padrão | UNIFICAR (decidido pelo arquiteto, 09/12/2026): se o documento tiver mais de um, os elementos passam para um só e o duplicado é apagado |
| VIZZE_GRAMA VERDE | VIZZE_GRAMA | template (v2) | UNIFICAR (decidido pelo arquiteto, 09/12/2026): se o documento tiver mais de um, os elementos passam para um só e o duplicado é apagado |
| VZ-Grama Verde | VIZZE_GRAMA | template | UNIFICAR (decidido pelo arquiteto, 09/12/2026): se o documento tiver mais de um, os elementos passam para um só e o duplicado é apagado |
| INTERTRAVADO DE CONCRETO | VIZZE_INTERTRAVADO DE CONCRETO | projeto padrão | CONFLITO no projeto padrão com: PISO INTERTRAVADO |
| PISO INTERTRAVADO | VIZZE_INTERTRAVADO DE CONCRETO | projeto padrão | CONFLITO no projeto padrão com: INTERTRAVADO DE CONCRETO |
| VZ-Intertravado de Concreto | VIZZE_INTERTRAVADO DE CONCRETO | template |  |
| LARANJA SHAFT | VIZZE_LARANJA SHAFT | projeto padrão |  |
| VZ-Laranja Shaft | VIZZE_LARANJA SHAFT | template |  |
| LEGENDA | VIZZE_LEGENDA | projeto padrão |  |
| PAGINAÇÃO | VIZZE_PAGINAÇÃO DE PISO | projeto padrão |  |
| VZ-Paginação de Piso | VIZZE_PAGINAÇÃO DE PISO | template |  |
| PEDRA VISTA | VIZZE_PEDRA VISTA | projeto padrão |  |
| PINGADEIRA | VIZZE_PINGADEIRA METÁLICA | projeto padrão |  |
| VZ-Pingadeira Metálica | VIZZE_PINGADEIRA METÁLICA | template |  |
| SÓLIDO CINZA | VIZZE_PREENCHIMENTO CINZA | projeto padrão |  |
| VZ-Preenchimento Cinza | VIZZE_PREENCHIMENTO CINZA | template |  |
| VZ-Preenchimento Concreto | VIZZE_PREENCHIMENTO CONCRETO | template |  |
| PRETO | VIZZE_PREENCHIMENTO PRETO | projeto padrão | CONFLITO no projeto padrão com: VIZZE_PRETO |
| VIZZE_PRETO | VIZZE_PREENCHIMENTO PRETO | projeto padrão | CONFLITO no projeto padrão com: PRETO |
| VZ-Preenchimento Preto | VIZZE_PREENCHIMENTO PRETO | template |  |
| VZ-Preenchimento Água | VIZZE_PREENCHIMENTO ÁGUA | template |  |
| ÁGUA | VIZZE_PREENCHIMENTO ÁGUA | projeto padrão |  |
| RASGO ILUMINADO NO GESSO | VIZZE_RASGO ILUMINADO NO GESSO | projeto padrão |  |
| SANCA ILUMINADA REBAIXO DE 12CM | VIZZE_SANCA ILUMINADA REBAIXO DE 12CM | projeto padrão |  |
| SANCA INVERTIDA ILUMINADO | VIZZE_SANCA INVERTIDA ILUMINADO | projeto padrão |  |
| VZ-Sombra | VIZZE_SOMBRA | template |  |
| EARTH | VIZZE_TERRA | projeto padrão | UNIFICAR (decidido pelo arquiteto, 09/12/2026): se o documento tiver mais de um, os elementos passam para um só e o duplicado é apagado |
| TERRA | VIZZE_TERRA | projeto padrão | UNIFICAR (decidido pelo arquiteto, 09/12/2026): se o documento tiver mais de um, os elementos passam para um só e o duplicado é apagado |
| VZ-Terra | VIZZE_TERRA | template |  |
| TUBULAÇÃO | VIZZE_TUBULAÇÃO | projeto padrão |  |
| VERDE | VIZZE_VERDE | projeto padrão |  |
| VERMELHO | VIZZE_VERMELHO | projeto padrão |  |
| VERMELHO 2 | VIZZE_VERMELHO 2 | projeto padrão |  |
| .ÁREA CONSTRUÍDA PAVIMENTO SUPERIOR | VIZZE_ÁREA CONSTRUÍDA PAVIMENTO SUPERIOR | projeto padrão |  |
| VZ-Área Construída Pavimento Superior | VIZZE_ÁREA CONSTRUÍDA PAVIMENTO SUPERIOR | template |  |
| .ÁREA CONSTRUÍDA PAVIMENTO TÉRREO | VIZZE_ÁREA CONSTRUÍDA PAVIMENTO TÉRREO | projeto padrão |  |
| VZ-Área Construída Pavimento Térreo | VIZZE_ÁREA CONSTRUÍDA PAVIMENTO TÉRREO | template |  |
| VZ_Área da Piscina | VIZZE_ÁREA DA PISCINA | template |  |
| VIZZE_ÁREA PERMEÁVEL | VIZZE_ÁREA PERMEÁVEL | projeto padrão |  |
| VZ-Área Permeável | VIZZE_ÁREA PERMEÁVEL | template |  |

## Estilo de linha

| Antigo | Novo | Onde | Nota |
|---|---|---|---|
| Direção de abertura - Portas | VIZZE_DIREÇÃO DE ABERTURA PORTAS | projeto padrão |  |
| VZ-Direção de abertura - Portas | VIZZE_DIREÇÃO DE ABERTURA PORTAS | template |  |
| VZ-Linha Azul | VIZZE_LINHA AZUL | template |  |
| LINHA CINZA | VIZZE_LINHA CINZA | projeto padrão |  |
| VZ-Linha Cinza | VIZZE_LINHA CINZA | template |  |
| Linha Fina | VIZZE_LINHA FINA | projeto padrão |  |
| Fina Laranja | VIZZE_LINHA LARANJA | projeto padrão |  |
| VZ-Linha Laranja | VIZZE_LINHA LARANJA | template |  |
| VZ-Projeção Azul | VIZZE_PROJEÇÃO AZUL | template |  |
| VZ-Projeção Boiler | VIZZE_PROJEÇÃO BOILER | template |  |
| VIZZE_PROJEÇÃO CAIXA DAGUA | VIZZE_PROJEÇÃO CAIXA D'ÁGUA | projeto padrão |  |
| VZ-Projeção Caixa D'Água | VIZZE_PROJEÇÃO CAIXA D'ÁGUA | template |  |
| VZ-Projeção Casa de Máquinas | VIZZE_PROJEÇÃO CASA DE MÁQUINAS | template |  |
| VZ-Projeção Magenta | VIZZE_PROJEÇÃO MAGENTA | template |  |
| VZ-Projeção Pav. Superior/Inferior | VIZZE_PROJEÇÃO PAV. SUPERIOR/INFERIOR | template |  |
| VZ-Projeção Preta | VIZZE_PROJEÇÃO PRETA | template |  |
| VZ-Projeção Pé Direito Duplo | VIZZE_PROJEÇÃO PÉ DIREITO DUPLO | template |  |
| VZ-Projeção Recúo | VIZZE_PROJEÇÃO RECUO | template |  |
| VIZZE_PROJEÇAO TOPOGRAFIA | VIZZE_PROJEÇÃO TOPOGRAFIA | projeto padrão |  |
| VZ-Projeção Tracejada Vermelha | VIZZE_PROJEÇÃO TRACEJADA VERMELHA | template |  |
| VZ-Projeção Vazio | VIZZE_PROJEÇÃO VAZIO | template |  |
| ARVORE | VIZZE_PROJEÇÃO ÁRVORE | projeto padrão |  |
| VZ-Projeção Árvore | VIZZE_PROJEÇÃO ÁRVORE | template |  |

## Padrão de preenchimento

| Antigo | Novo | Onde | Nota |
|---|---|---|---|
| VIZZE_Concreto | VIZZE_CONCRETO | template + projeto padrão |  |
| VIZZE_Impermeabilização | VIZZE_IMPERMEABILIZAÇÃO | template + projeto padrão |  |
| VZ-INT-MDF | VIZZE_INT-MDF | template |  |
| VIZZE_Madeira | VIZZE_MADEIRA | template + projeto padrão |  |
| VIZZE_Pedra | VIZZE_PEDRA | template |  |
| VIZZE_Porcelanato 20X20 | VIZZE_PORCELANATO 20X20 | template + projeto padrão |  |
| VIZZE_Porcelanato 80x80 | VIZZE_PORCELANATO 80X80 | template + projeto padrão |  |
| VIZZE_Vidro | VIZZE_VIDRO | template + projeto padrão |  |
| Vizze_Vidro1 | VIZZE_VIDRO1 | template + projeto padrão |  |

## Padrão de linha

| Antigo | Novo | Onde | Nota |
|---|---|---|---|
| .LINHA EIXO_MAC | VIZZE_LINHA EIXO MAC | template + projeto padrão |  |

## Modelo de vista

| Antigo | Novo | Onde | Nota |
|---|---|---|---|
| 1,5 | 1,5 | projeto padrão | sem padrão; nenhuma vista usa. Fica como está: o projeto padrão não é alterado (decisão do arquiteto, 09/12/2026) |
| A | A | projeto padrão | sem padrão; nenhuma vista usa. Fica como está: o projeto padrão não é alterado (decisão do arquiteto, 09/12/2026) |
| VZ-3D | VIZZE_3D | template |  |
| .VIZZE_3D_Fundo Cinza Claro | VIZZE_3D FUNDO CINZA CLARO | projeto padrão |  |
| VZ-3D FUNDO CINZA CLARO | VIZZE_3D FUNDO CINZA CLARO | template |  |
| .VIZZE_3D_Fundo Cinza Escuro #4E4E4E | VIZZE_3D FUNDO CINZA ESCURO | projeto padrão |  |
| VZ-3D FUNDO CINZA ESCURO | VIZZE_3D FUNDO CINZA ESCURO | template |  |
| .VIZZE_3D_Fundo RGB 78,78,78 | VIZZE_3D FUNDO RGB 78,78,78 | projeto padrão |  |
| VZ-3D FUNDO RGB 78,78,78 | VIZZE_3D FUNDO RGB 78,78,78 | template |  |
| VZ-3D MARCENARIA | VIZZE_3D MARCENARIA | template |  |
| .VIZZE_3D_ REFORMA | VIZZE_3D REFORMA | projeto padrão |  |
| VZ-3D REFORMA | VIZZE_3D REFORMA | template |  |
| .VIZZE_3D_Sem Fundo | VIZZE_3D SEM FUNDO | projeto padrão |  |
| VZ-3D SEM FUNDO | VIZZE_3D SEM FUNDO | template |  |
| .VIZZE_CORTE_Executivo | VIZZE_CORTE EXECUTIVO | projeto padrão |  |
| VZ-CORTE EXECUTIVO | VIZZE_CORTE EXECUTIVO | template |  |
| VZ-CORTE MARCENARIA | VIZZE_CORTE MARCENARIA | template |  |
| .VIZZE_CORTE_Trabalho | VIZZE_CORTE TRABALHO | projeto padrão |  |
| VZ-CORTE TRABALHO | VIZZE_CORTE TRABALHO | template |  |
| .VIZZE_FACHADA | VIZZE_ELEVAÇÃO FACHADA | projeto padrão |  |
| VZ-ELEVAÇÃO FACHADA | VIZZE_ELEVAÇÃO FACHADA | template |  |
| VZ-ELEVAÇÃO ILUMINAÇÃO | VIZZE_ELEVAÇÃO ILUMINAÇÃO | template |  |
| VZ-ELEVAÇÃO MARCENARIA | VIZZE_ELEVAÇÃO MARCENARIA | template |  |
| VZ-ELEVAÇÃO PAGINAÇÃO | VIZZE_ELEVAÇÃO PAGINAÇÃO | template |  |
| VZ-ELEVAÇÃO VISTAS | VIZZE_ELEVAÇÃO VISTAS | template |  |
| .VIZZE_EXPORTAÇÃO_ESTRUTURAL | VIZZE_EXPORTAÇÃO ESTRUTURAL | projeto padrão |  |
| VZ-EXPORTAÇÃO ESTRUTURAL | VIZZE_EXPORTAÇÃO ESTRUTURAL | template |  |
| .VIZZE_EXPORTAÇÃO_INSTALAÇÕES | VIZZE_EXPORTAÇÃO INSTALAÇÕES | projeto padrão |  |
| VZ-EXPORTAÇÃO INSTALAÇÕES | VIZZE_EXPORTAÇÃO INSTALAÇÕES | template |  |
| .VIZZE_Implantação Layout | VIZZE_IMPLANTAÇÃO LAYOUT | projeto padrão |  |
| VZ-IMPLANTAÇÃO LAYOUT | VIZZE_IMPLANTAÇÃO LAYOUT | template |  |
| VZ-MODELAGEM FACHADA | VIZZE_MODELAGEM FACHADA | template |  |
| .VIZZE_MONTAGEM_3D Sem Fundo | VIZZE_MONTAGEM 3D SEM FUNDO | projeto padrão |  |
| VZ-MONTAGEM 3D SEM FUNDO | VIZZE_MONTAGEM 3D SEM FUNDO | template |  |
| .VIZZE_MONTAGEM_Vistas Mobiliários | VIZZE_MONTAGEM VISTAS MOBILIÁRIOS | projeto padrão |  |
| VZ-MONTAGEM VISTAS MOBILIÁRIOS | VIZZE_MONTAGEM VISTAS MOBILIÁRIOS | template |  |
| PAGINAÇÃO | VIZZE_PAGINAÇÃO | projeto padrão |  |
| VZ-PAGINAÇÃO | VIZZE_PAGINAÇÃO | template |  |
| CADERNO DE PINTURAS | VIZZE_PLANTA BAIXA CADERNO DE PINTURAS | projeto padrão |  |
| VZ-PLANTA BAIXA CADERNO DE PINTURAS | VIZZE_PLANTA BAIXA CADERNO DE PINTURAS | template |  |
| .VIZZE_PLANTA BAIXA_Cobertura | VIZZE_PLANTA BAIXA COBERTURA | projeto padrão |  |
| VZ-PLANTA BAIXA COBERTURA | VIZZE_PLANTA BAIXA COBERTURA | template |  |
| .VIZZE_PLANTA BAIXA_Executivo | VIZZE_PLANTA BAIXA EXECUTIVO | projeto padrão |  |
| VZ-PLANTA BAIXA EXECUTIVO | VIZZE_PLANTA BAIXA EXECUTIVO | template |  |
| VZ-PLANTA BAIXA HIDROSSANITARIO | VIZZE_PLANTA BAIXA HIDROSSANITARIO | template |  |
| .VIZZE_PLANTA BAIXA_Iluminação | VIZZE_PLANTA BAIXA ILUMINAÇÃO | projeto padrão |  |
| VZ-PLANTA BAIXA ILUMINAÇÃO | VIZZE_PLANTA BAIXA ILUMINAÇÃO | template |  |
| .VIZZE_PLANTA BAIXA_Implantação | VIZZE_PLANTA BAIXA IMPLANTAÇÃO | projeto padrão |  |
| VZ-PLANTA BAIXA IMPLANTAÇÃO | VIZZE_PLANTA BAIXA IMPLANTAÇÃO | template |  |
| .VIZZE_PLANTA BAIXA_Layout | VIZZE_PLANTA BAIXA LAYOUT | projeto padrão | CONFLITO no projeto padrão: "VIZZE_PLANTA BAIXA LAYOUT" já existe |
| VZ-PLANTA BAIXA LAYOUT | VIZZE_PLANTA BAIXA LAYOUT | template |  |
| .VIZZE_PLANTA BAIXA_Luminotécnico | VIZZE_PLANTA BAIXA LUMINOTÉCNICO | projeto padrão |  |
| VZ-PLANTA BAIXA LUMINOTÉCNICO | VIZZE_PLANTA BAIXA LUMINOTÉCNICO | template |  |
| VZ-PLANTA BAIXA MARCENARIA | VIZZE_PLANTA BAIXA MARCENARIA | template |  |
| .VIZZE_PLANTA BAIXA_Paginação de Piso | VIZZE_PLANTA BAIXA PAGINAÇÃO DE PISO | projeto padrão |  |
| VZ-PLANTA BAIXA PAGINAÇÃO DE PISO | VIZZE_PLANTA BAIXA PAGINAÇÃO DE PISO | template |  |
| .VIZZE_PLANTA BAIXA_Planialtimétrico | VIZZE_PLANTA BAIXA PLANIALTIMÉTRICO | projeto padrão |  |
| VZ-PLANTA BAIXA PLANIALTIMÉTRICO | VIZZE_PLANTA BAIXA PLANIALTIMÉTRICO | template |  |
| .VIZZE_PLANTA BAIXA_Pontos Elétricos | VIZZE_PLANTA BAIXA PONTOS ELÉTRICOS | projeto padrão |  |
| VZ-PLANTA BAIXA PONTOS ELÉTRICOS | VIZZE_PLANTA BAIXA PONTOS ELÉTRICOS | template |  |
| .VIZZE_PLANTA BAIXA_Trabalho | VIZZE_PLANTA BAIXA TRABALHO | projeto padrão |  |
| VZ-PLANTA BAIXA TRABALHO | VIZZE_PLANTA BAIXA TRABALHO | template |  |
| .VIZZE_PLANTA BAIXA_Trabalho No Terreno | VIZZE_PLANTA BAIXA TRABALHO NO TERRENO | projeto padrão |  |
| VZ-PLANTA BAIXA TRABALHO NO TERRENO | VIZZE_PLANTA BAIXA TRABALHO NO TERRENO | template |  |
| .VIZZE_PLANTA BAIXA_Técnica Reforma | VIZZE_PLANTA BAIXA TÉCNICA REFORMA | projeto padrão |  |
| VZ-PLANTA BAIXA TÉCNICA REFORMA | VIZZE_PLANTA BAIXA TÉCNICA REFORMA | template |  |
| .VIZZE_PLANTA DE FORRO | VIZZE_PLANTA DE FORRO | projeto padrão | CONFLITO no projeto padrão: "VIZZE_PLANTA DE FORRO" já existe |
| VZ-PLANTA DE FORRO | VIZZE_PLANTA DE FORRO | template |  |
| VZ-PLANTA DE FORRO LUMINOTÉCNICO | VIZZE_PLANTA DE FORRO LUMINOTÉCNICO | template |  |
| .VIZZE_PLANTA DE ÁREA_Construída | VIZZE_PLANTA DE ÁREA CONSTRUÍDA | projeto padrão |  |
| VZ-PLANTA DE ÁREA CONSTRUÍDA | VIZZE_PLANTA DE ÁREA CONSTRUÍDA | template |  |
| .VIZZE_PLANTA DE ÁREA_Ocupada | VIZZE_PLANTA DE ÁREA OCUPADA | projeto padrão |  |
| VZ-PLANTA DE ÁREA OCUPADA | VIZZE_PLANTA DE ÁREA OCUPADA | template |  |
| .VIZZE_PLANTA DE ÁREA_Permeável | VIZZE_PLANTA DE ÁREA PERMEÁVEL | projeto padrão |  |
| VZ-PLANTA DE ÁREA PERMEÁVEL | VIZZE_PLANTA DE ÁREA PERMEÁVEL | template |  |
| PLANTA DEMOLIR E CONSTRUIR | VIZZE_PLANTA DEMOLIR E CONSTRUIR | projeto padrão |  |
| VZ-PLANTA DEMOLIR E CONSTRUIR | VIZZE_PLANTA DEMOLIR E CONSTRUIR | template |  |
| PLANTA EXECUTIVO | VIZZE_PLANTA EXECUTIVO | projeto padrão |  |
| VZ-PLANTA EXECUTIVO | VIZZE_PLANTA EXECUTIVO | template |  |
| PLANTA LAYOUT S/ ELEVAÇÃO | VIZZE_PLANTA LAYOUT S/ ELEVAÇÃO | projeto padrão |  |
| VZ-PLANTA LAYOUT S/ ELEVAÇÃO | VIZZE_PLANTA LAYOUT S/ ELEVAÇÃO | template |  |
| VZ-PONTOS ELÉTRICOS | VIZZE_PONTOS ELÉTRICOS | template |  |
| VIZZE_TABELA_ARIAL 2.5mm | VIZZE_TABELA ARIAL 2,5 | projeto padrão |  |
| VZ-TABELA PADRÃO ARIAL 2.50mm | VIZZE_TABELA ARIAL 2,5 | template |  |
| VZ-TABELA PADRÃO BRANCO ARIAL 2.50mm | VIZZE_TABELA ARIAL 2,5 BRANCO | template |  |
| .VIZZE_TABELA_Título 2.5mm Branco_Corpo 2mm | VIZZE_TABELA TÍTULO 2,5 BRANCO CORPO 2,0 | projeto padrão |  |
| .VIZZE_VOLUMETRIA | VIZZE_VOLUMETRIA | projeto padrão |  |
| VZ-VOLUMETRIA | VIZZE_VOLUMETRIA | template |  |
| v | v | projeto padrão | sem padrão; nenhuma vista usa. Fica como está: o projeto padrão não é alterado (decisão do arquiteto, 09/12/2026) |

## Filtro

| Antigo | Novo | Onde | Nota |
|---|---|---|---|
| VZ-AR CONDICIONADO SPLIT | VIZZE_AR CONDICIONADO SPLIT | template |  |
| .CADERNO Ambientes | VIZZE_CADERNO AMBIENTES | template + projeto padrão |  |
| .CADERNO Arquitetônico | VIZZE_CADERNO ARQUITETÔNICO | template + projeto padrão |  |
| .CADERNO Mobiliário | VIZZE_CADERNO MOBILIÁRIO | template + projeto padrão |  |
| .Detalhamento Planejados Isolar | VIZZE_DETALHAMENTO PLANEJADOS ISOLAR | template + projeto padrão |  |
| .Detalhamento Planejados Ocultar | VIZZE_DETALHAMENTO PLANEJADOS OCULTAR | template + projeto padrão |  |
| Esquadrias - Alumínio | VIZZE_ESQUADRIAS ALUMÍNIO | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| Esquadrias - Madeira | VIZZE_ESQUADRIAS MADEIRA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| VZ-FORRO DE GESSO | VIZZE_FORRO DE GESSO | template + projeto padrão |  |
| VZ-FORRO LAMBRIL | VIZZE_FORRO LAMBRIL | template + projeto padrão | CONFLITO no projeto padrão: "VIZZE_FORRO LAMBRIL" já existe |
| GRAMA | VIZZE_GRAMA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| VIZZE_Grama | VIZZE_GRAMA | projeto padrão |  |
| VZ-GRAMA PREENCHIDA | VIZZE_GRAMA PREENCHIDA | template |  |
| .Gráfico_Luzes | VIZZE_GRÁFICO LUZES | template + projeto padrão |  |
| VZ-INTERTRAVADO | VIZZE_INTERTRAVADO | template |  |
| Janela - Alumínio | VIZZE_JANELA ALUMÍNIO | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| NÍVEIS_NÍVEL OSSO | VIZZE_NÍVEIS NÍVEL OSSO | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| VIZZE_Painéis Cortina | VIZZE_PAINÉIS CORTINA | template + projeto padrão |  |
| VZ-PINGADEIRA METÁLICA | VIZZE_PINGADEIRA METÁLICA | template |  |
| VZ-PISCINA | VIZZE_PISCINA | template |  |
| VZ-PISO ACABAMENTO | VIZZE_PISO ACABAMENTO | template |  |
| PISO TELHADO VERDE | VIZZE_PISO TELHADO VERDE | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| PISOS_ARGILA EXPANDIDA | VIZZE_PISOS ARGILA EXPANDIDA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| PISOS_GRAMA | VIZZE_PISOS GRAMA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| PISOS_PISOGRAMA | VIZZE_PISOS PISOGRAMA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| VZ-PISOS PRAINHA | VIZZE_PISOS PRAINHA | template |  |
| PRAINHA | VIZZE_PRAINHA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026); DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VZ-PRAINHA | VIZZE_PRAINHA | template + projeto padrão | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VZ-REVESTIMENTO EM PEDRA | VIZZE_REVESTIMENTO EM PEDRA | template |  |
| VZ-TELHADO VERDE | VIZZE_TELHADO VERDE | template |  |
| TELHADOS_CALHA | VIZZE_TELHADOS CALHA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |

## Tipo de vista

| Antigo | Novo | Onde | Nota |
|---|---|---|---|
| 3D APRESENTAÇÃO | VIZZE_3D APRESENTAÇÃO | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| 3D REFORMA | VIZZE_3D REFORMA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| VIZZE_ELEVAÇÃO-FACHADA | VIZZE_ELEVAÇÃO FACHADA | template |  |
| VIZZE_ELEVAÇÃO-Fachada | VIZZE_ELEVAÇÃO FACHADA | projeto padrão |  |
| VIZZE_ELEVAÇÃO- PAGINAÇÃO | VIZZE_ELEVAÇÃO PAGINAÇÃO | template + projeto padrão |  |
| VIZZE_Forro | VIZZE_FORRO | template + projeto padrão |  |
| LOGO VIZZE | VIZZE_LOGO | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| TRABALHO BANCADAS | VIZZE_TRABALHO BANCADAS | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| Área construída | VIZZE_ÁREA CONSTRUÍDA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| Área Ocupada | VIZZE_ÁREA OCUPADA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| Área Permeável | VIZZE_ÁREA PERMEÁVEL | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |

## Material

| Antigo | Novo | Onde | Nota |
|---|---|---|---|
| VZ-Acabamento Alumínio | VIZZE_ACABAMENTO ALUMÍNIO | template |  |
| VZ-Acabamento Aço inox | VIZZE_ACABAMENTO AÇO INOX | template |  |
| .ACABAMENTO_Blocos de Concreto | VIZZE_ACABAMENTO BLOCOS DE CONCRETO | template |  |
| .ACABAMENTO_Borda Atérmica | VIZZE_ACABAMENTO BORDA ATÉRMICA | projeto padrão |  |
| VZ-Acabamento Borracha Preta | VIZZE_ACABAMENTO BORRACHA PRETA | template |  |
| VZ-Acabamento Branco | VIZZE_ACABAMENTO BRANCO | template + projeto padrão |  |
| .ACABAMENTO_Dourado_M2013 Leclerc | VIZZE_ACABAMENTO DOURADO M2013 LECLERC | projeto padrão |  |
| VZ-Acabamento Estofado | VIZZE_ACABAMENTO ESTOFADO | template |  |
| .ACABAMENTO_Externo Amadeirado | VIZZE_ACABAMENTO EXTERNO AMADEIRADO | projeto padrão |  |
| .ACABAMENTO_Fullget | VIZZE_ACABAMENTO FULLGET | projeto padrão |  |
| .ACABAMENTO_Granito Bianco Artico | VIZZE_ACABAMENTO GRANITO BIANCO ARTICO | projeto padrão |  |
| VZ-Acabamento Granito Bianco Artico | VIZZE_ACABAMENTO GRANITO BIANCO ARTICO | template |  |
| VZ-Acabamento Granito Branco | VIZZE_ACABAMENTO GRANITO BRANCO | template |  |
| VZ-Acabamento Granito Branco Pitaya | VIZZE_ACABAMENTO GRANITO BRANCO PITAYA | template |  |
| .ACABAMENTO_Granito Cinza Andorinha | VIZZE_ACABAMENTO GRANITO CINZA ANDORINHA | projeto padrão |  |
| VZ-Acabamento Granito Cinza Andorinha | VIZZE_ACABAMENTO GRANITO CINZA ANDORINHA | template |  |
| VZ-Acabamento Granito Itaúnas | VIZZE_ACABAMENTO GRANITO ITAÚNAS | template |  |
| .ACABAMENTO_Granito São Gabriel | VIZZE_ACABAMENTO GRANITO SÃO GABRIEL | projeto padrão |  |
| VZ-Acabamento Granito São Gabriel | VIZZE_ACABAMENTO GRANITO SÃO GABRIEL | template |  |
| .ACABAMENTO_Laminado Legno Crema | VIZZE_ACABAMENTO LAMINADO LEGNO CREMA | projeto padrão |  |
| VZ-Acabamento Laminado Legno Crema | VIZZE_ACABAMENTO LAMINADO LEGNO CREMA | template |  |
| .ACABAMENTO_Massa Corrida | VIZZE_ACABAMENTO MASSA CORRIDA | projeto padrão |  |
| VZ-Acabamento Massa Corrida | VIZZE_ACABAMENTO MASSA CORRIDA | template |  |
| .ACABAMENTO_Massa de Assentamento | VIZZE_ACABAMENTO MASSA DE ASSENTAMENTO | template + projeto padrão | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VZ-Acabamento Massa de Assentamento | VIZZE_ACABAMENTO MASSA DE ASSENTAMENTO | template + projeto padrão | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| .ACABAMENTO_Massa de Regularização | VIZZE_ACABAMENTO MASSA DE REGULARIZAÇÃO | template + projeto padrão | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VZ-Acabamento Massa de Regularização | VIZZE_ACABAMENTO MASSA DE REGULARIZAÇÃO | template + projeto padrão | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VZ-Acabamento Metal Preto | VIZZE_ACABAMENTO METAL PRETO | template |  |
| .ACABAMENTO PEDRA GOIANA | VIZZE_ACABAMENTO PEDRA GOIANA | projeto padrão |  |
| VZ-Acabamento Pedra Quartzo Cinza | VIZZE_ACABAMENTO PEDRA QUARTZO CINZA | template |  |
| VZ-Acabamento Pedra São Tomé | VIZZE_ACABAMENTO PEDRA SÃO TOMÉ | template |  |
| VZ-Acabamento Pedra Taj Mahal | VIZZE_ACABAMENTO PEDRA TAJ MAHAL | template |  |
| .ACABAMENTO_Pintura Amarelo | VIZZE_ACABAMENTO PINTURA AMARELO | template |  |
| .ACABAMENTO_Pintura Vermelho | VIZZE_ACABAMENTO PINTURA VERMELHO | template |  |
| .ACABAMENTO_Placa de gesso comum (RU) | VIZZE_ACABAMENTO PLACA DE GESSO COMUM (RU) | projeto padrão |  |
| VZ-Acabamento Placa de gesso comum (RU) | VIZZE_ACABAMENTO PLACA DE GESSO COMUM (RU) | template |  |
| VZ-Acabamento Placa de gesso comum (ST) | VIZZE_ACABAMENTO PLACA DE GESSO COMUM (ST) | template |  |
| .ACABAMENTO_Plastico Branco | VIZZE_ACABAMENTO PLASTICO BRANCO | projeto padrão |  |
| VZ-Acabamento Plastico Branco | VIZZE_ACABAMENTO PLASTICO BRANCO | template |  |
| VZ-Acabamento Porcelanato 100x100cm | VIZZE_ACABAMENTO PORCELANATO 100X100CM | template |  |
| .ACABAMENTO_Porcelanato 120x120cm | VIZZE_ACABAMENTO PORCELANATO 120X120CM | template |  |
| .ACABAMENTO_Porcelanato 300x100 cm | VIZZE_ACABAMENTO PORCELANATO 300X100 CM | projeto padrão |  |
| .ACABAMENTO_Porcelanato 60x60 cm | VIZZE_ACABAMENTO PORCELANATO 60X60 CM | projeto padrão |  |
| .ACABAMENTO_Porcelanato 90x90 cm | VIZZE_ACABAMENTO PORCELANATO 90X90 CM | template + projeto padrão | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VZ-Acabamento Porcelanato 90x90 cm | VIZZE_ACABAMENTO PORCELANATO 90X90 CM | template + projeto padrão | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VZ-Acabamento Preto | VIZZE_ACABAMENTO PRETO | template |  |
| .ACABAMENTO_PVC Amarelo | VIZZE_ACABAMENTO PVC AMARELO | projeto padrão |  |
| VZ-Acabamento Quartzo Cinza | VIZZE_ACABAMENTO QUARTZO CINZA | template |  |
| .ACABAMENTO_Reboco | VIZZE_ACABAMENTO REBOCO | template + projeto padrão | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VZ-Acabamento Reboco | VIZZE_ACABAMENTO REBOCO | template + projeto padrão | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| .ACABAMENTO_Seixo Rolado Cinza | VIZZE_ACABAMENTO SEIXO ROLADO CINZA | projeto padrão |  |
| VZ-Acabamento Seixo Rolado Cinza | VIZZE_ACABAMENTO SEIXO ROLADO CINZA | template |  |
| .ACABAMENTO_Tijolo Refratario 5 cm | VIZZE_ACABAMENTO TIJOLO REFRATARIO 5 CM | projeto padrão |  |
| VZ-Acabamento Tijolo Refratario 5 cm | VIZZE_ACABAMENTO TIJOLO REFRATARIO 5 CM | template |  |
| .ACABAMENTO_Tijolo Refratário 2,5 cm | VIZZE_ACABAMENTO TIJOLO REFRATÁRIO 2,5 CM | projeto padrão |  |
| VZ-Acabamento Tijolo Refratário 2,5 cm | VIZZE_ACABAMENTO TIJOLO REFRATÁRIO 2,5 CM | template |  |
| .ACABAMENTO_WEG_Amarelo | VIZZE_ACABAMENTO WEG AMARELO | projeto padrão |  |
| .ACABAMENTO_WEG_Azul | VIZZE_ACABAMENTO WEG AZUL | projeto padrão |  |
| .ACABAMENTO_WEG_Branco | VIZZE_ACABAMENTO WEG BRANCO | template + projeto padrão |  |
| .ACABAMENTO_WEG_Cinza | VIZZE_ACABAMENTO WEG CINZA | projeto padrão |  |
| .ACABAMENTO_WEG_Marfim | VIZZE_ACABAMENTO WEG MARFIM | projeto padrão |  |
| .ACABAMENTO_WEG_Marrom | VIZZE_ACABAMENTO WEG MARROM | projeto padrão |  |
| .ACABAMENTO_WEG_Preto | VIZZE_ACABAMENTO WEG PRETO | template + projeto padrão |  |
| .ACABAMENTO_WEG_Rosa | VIZZE_ACABAMENTO WEG ROSA | projeto padrão |  |
| .ACABAMENTO_WEG_Verde | VIZZE_ACABAMENTO WEG VERDE | projeto padrão |  |
| .ACABAMENTO_WEG_Vermelho | VIZZE_ACABAMENTO WEG VERMELHO | template + projeto padrão |  |
| VIZZE_Alumínio | VIZZE_ALUMÍNIO | projeto padrão |  |
| VZ-Alumínio com Pintura Eletrostática Branca | VIZZE_ALUMÍNIO COM PINTURA ELETROSTÁTICA BRANCA | template |  |
| VZ-Alumínio com Pintura Eletrostática Preta | VIZZE_ALUMÍNIO COM PINTURA ELETROSTÁTICA PRETA | template |  |
| VZ-Amarelo Estacionamento | VIZZE_AMARELO ESTACIONAMENTO | template | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| amarelo estacionamento | VIZZE_AMARELO ESTACIONAMENTO | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026); DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VZ-Arbusto Verde Claro | VIZZE_ARBUSTO VERDE CLARO | template |  |
| VZ-Asfalto | VIZZE_ASFALTO | template |  |
| VZ-Aço Cromado | VIZZE_AÇO CROMADO | template |  |
| VZ-Aço Escovado | VIZZE_AÇO ESCOVADO | template |  |
| .Aço inox | VIZZE_AÇO INOX | projeto padrão |  |
| Branco | VIZZE_BRANCO | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026); DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VZ-Branco | VIZZE_BRANCO | template + projeto padrão | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VZ-Buxinho Verde | VIZZE_BUXINHO VERDE | template |  |
| Caibro | VIZZE_CAIBRO | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| CAIXA D'ÁGUA | VIZZE_CAIXA D'ÁGUA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| CALHA METÁLICA | VIZZE_CALHA METÁLICA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| VZ-Chapisco | VIZZE_CHAPISCO | template + projeto padrão |  |
| CONCREGRAMA | VIZZE_CONCREGRAMA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026); DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VZ-Concregrama | VIZZE_CONCREGRAMA | template | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VZ-Concreto Laje | VIZZE_CONCRETO LAJE | template |  |
| CONCRETO MEIO FIO | VIZZE_CONCRETO MEIO FIO | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| VZ-Emboço | VIZZE_EMBOÇO | template + projeto padrão |  |
| VZ-Emissivo 3000K | VIZZE_EMISSIVO 3000K | template + projeto padrão |  |
| VZ-Espelho | VIZZE_ESPELHO | template |  |
| .estofado | VIZZE_ESTOFADO | projeto padrão |  |
| .ESTRUTURA_Aço Galvanizado + Lã de Vidro | VIZZE_ESTRUTURA AÇO GALVANIZADO + LÃ DE VIDRO | projeto padrão |  |
| VZ-Estrutura Aço Galvanizado + Lã de Vidro | VIZZE_ESTRUTURA AÇO GALVANIZADO + LÃ DE VIDRO | template |  |
| VZ-Estrutura Concreto Moldado no Local | VIZZE_ESTRUTURA CONCRETO MOLDADO NO LOCAL | template |  |
| .ESTRUTURA_Concreto, Moldado no Local | VIZZE_ESTRUTURA CONCRETO, MOLDADO NO LOCAL | template + projeto padrão |  |
| VZ-Estrutura Tijolo Comum | VIZZE_ESTRUTURA TIJOLO COMUM | template + projeto padrão |  |
| .ESTRUTURA_Tijolo, Comum | VIZZE_ESTRUTURA TIJOLO, COMUM | template + projeto padrão |  |
| VZ-Fase Demolir | VIZZE_FASE DEMOLIR | template + projeto padrão |  |
| FORRO DE GESSO COM JUNTA PAULISTA | VIZZE_FORRO DE GESSO COM JUNTA PAULISTA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| FORRO DE LAMBIL DE MADEIRA | VIZZE_FORRO DE LAMBRIL DE MADEIRA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| VZ-Grama | VIZZE_GRAMA | template + projeto padrão |  |
| VIZZE_Grama2 | VIZZE_GRAMA2 | projeto padrão |  |
| VIZZE_Impermeabilização | VIZZE_IMPERMEABILIZAÇÃO | projeto padrão |  |
| VZ-Impermeabilização | VIZZE_IMPERMEABILIZAÇÃO | template |  |
| VZ-INT-MDF-Nogueira Pecan | VIZZE_INT-MDF-NOGUEIRA PECAN | template |  |
| VZ-INT-METAL-Preto fosco | VIZZE_INT-METAL-PRETO FOSCO | template |  |
| VZ-INT-Piso Tribeca Grey Satin | VIZZE_INT-PISO TRIBECA GREY SATIN | template |  |
| VZ-Intertravado de concreto | VIZZE_INTERTRAVADO DE CONCRETO | template |  |
| VZ-Jardim | VIZZE_JARDIM | template + projeto padrão |  |
| VZ-Layout Branco | VIZZE_LAYOUT BRANCO | template + projeto padrão |  |
| VZ-Layout Nude | VIZZE_LAYOUT NUDE | template + projeto padrão |  |
| .madeira | VIZZE_MADEIRA | projeto padrão |  |
| VZ-Madeira | VIZZE_MADEIRA | template |  |
| VZ-MDF Nogueira | VIZZE_MDF NOGUEIRA | template |  |
| .MEMBRANA_Manta de Polietileno Expandido | VIZZE_MEMBRANA MANTA DE POLIETILENO EXPANDIDO | projeto padrão |  |
| METAL BRANCO | VIZZE_METAL BRANCO | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| VZ-Metal Cromado | VIZZE_METAL CROMADO | template |  |
| VZ-Metal Dourado | VIZZE_METAL DOURADO | template + projeto padrão |  |
| VZ-Metal Preto | VIZZE_METAL PRETO | template + projeto padrão |  |
| VZ-Metal Preto Fosco | VIZZE_METAL PRETO FOSCO | template + projeto padrão |  |
| VZ-Pedra Madeira Amarela | VIZZE_PEDRA MADEIRA AMARELA | template |  |
| VIZZE_Pedras | VIZZE_PEDRAS | projeto padrão |  |
| VZ-Pedras | VIZZE_PEDRAS | template |  |
| PINGADEIRA METÁLICA | VIZZE_PINGADEIRA METÁLICA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| PINTURA EM GRANELLI NA COR BANHO DE PLATINA - SUVINIL | VIZZE_PINTURA GRANELLI SUVINIL BANHO DE PLATINA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| PINTURA EM GRANELLI NA COR CINZA GEADA - SUVINIL | VIZZE_PINTURA GRANELLI SUVINIL CINZA GEADA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| PINTURA EM GRANELLI NA COR CINZA URBANO - SUVINIL | VIZZE_PINTURA GRANELLI SUVINIL CINZA URBANO | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| PINTURA EM GRANELLI NA COR PAPEL PICADO - SUVINIL | VIZZE_PINTURA GRANELLI SUVINIL PAPEL PICADO | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| PINTURA EM GRANELLI NA COR PATATIVA - SUVINIL | VIZZE_PINTURA GRANELLI SUVINIL PATATIVA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| PINTURA EM GRANELLI NA COR ROCK'N ROLL - SUVINIL | VIZZE_PINTURA GRANELLI SUVINIL ROCK'N ROLL | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| VZ- Pintura na Cor Ouro Branco - Suvinil | VIZZE_PINTURA NA COR OURO BRANCO - SUVINIL | template |  |
| VIZZE_Piscina | VIZZE_PISCINA | projeto padrão |  |
| VZ-Piscina | VIZZE_PISCINA | template |  |
| VZ-Piso Vinilico | VIZZE_PISO VINILICO | template + projeto padrão |  |
| VZ-Piso Vinílico Madeleine 18,4x122,0cm | VIZZE_PISO VINÍLICO MADELEINE 18,4X122,0CM | template |  |
| Podotátil Amarelo | VIZZE_PODOTÁTIL AMARELO | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026); DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VZ-Podotátil Amarelo | VIZZE_PODOTÁTIL AMARELO | template | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| Podotátil Vermelho | VIZZE_PODOTÁTIL VERMELHO | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026); DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VZ-Podotátil Vermelho | VIZZE_PODOTÁTIL VERMELHO | template | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| PORCELANATO VERONA BE NAT 90x90 | VIZZE_PORCELANATO VERONA BE NAT 90X90 | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| VIZZE_Prainha | VIZZE_PRAINHA | projeto padrão |  |
| VZ-Prainha | VIZZE_PRAINHA | template |  |
| Preto | VIZZE_PRETO | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026); DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VZ-Preto | VIZZE_PRETO | template + projeto padrão | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VZ-Reboco | VIZZE_REBOCO | template + projeto padrão |  |
| Ripa | VIZZE_RIPA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| VZ-Spot Branco | VIZZE_SPOT BRANCO | template + projeto padrão |  |
| VZ-Spot Preto | VIZZE_SPOT PRETO | template + projeto padrão |  |
| .SUBSTRATO_Chapisco | VIZZE_SUBSTRATO CHAPISCO | template + projeto padrão | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VZ-Substrato Chapisco | VIZZE_SUBSTRATO CHAPISCO | template + projeto padrão | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| .SUBSTRATO_Emboço | VIZZE_SUBSTRATO EMBOÇO | template + projeto padrão | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VZ-Substrato Emboço | VIZZE_SUBSTRATO EMBOÇO | template + projeto padrão | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VZ-Tecido cinza | VIZZE_TECIDO CINZA | template |  |
| VZ-Tecido cortina rolo | VIZZE_TECIDO CORTINA ROLO | template |  |
| VZ-Tecido marrom | VIZZE_TECIDO MARROM | template |  |
| VZ-Tecido verde | VIZZE_TECIDO VERDE | template |  |
| VZ-Telha Cerâmica | VIZZE_TELHA CERÂMICA | template |  |
| TELHA METÁLICA | VIZZE_TELHA METÁLICA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| Terra | VIZZE_TERRA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026); DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VIZZE_Terra | VIZZE_TERRA | projeto padrão |  |
| VZ-Terra | VIZZE_TERRA | template | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| Terça | VIZZE_TERÇA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| VZ-Textura Madeira | VIZZE_TEXTURA MADEIRA | template |  |
| VZ-Tijolo | VIZZE_TIJOLO | template + projeto padrão |  |
| VZ-Tijolo Refratário | VIZZE_TIJOLO REFRATÁRIO | template + projeto padrão |  |
| VZ-Tramontina Cromado | VIZZE_TRAMONTINA CROMADO | template |  |
| VZ-Tramontina Inox | VIZZE_TRAMONTINA INOX | template |  |
| VIZZE_Veneziana | VIZZE_VENEZIANA | projeto padrão |  |
| VZ-Veneziana | VIZZE_VENEZIANA | template |  |
| VZ-Verde | VIZZE_VERDE | template |  |
| .Vidro | VIZZE_VIDRO | projeto padrão | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VIZZE_Vidro | VIZZE_VIDRO | template + projeto padrão | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VZ-Vidro | VIZZE_VIDRO | template + projeto padrão | DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| Vidro | VIZZE_VIDRO | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026); DECIDIDO pelo arquiteto, 09/12/2026: unificado no template v2 (ficou o mais usado, com o nome VIZZE_; o duplicado foi apagado). Em projeto já começado, unificar à mão |
| VZ-Vidro Canelado | VIZZE_VIDRO CANELADO | template |  |
| VZ-Árvore Verde Escuro | VIZZE_ÁRVORE VERDE ESCURO | template |  |

## Tipo de parede

| Antigo | Novo | Onde | Nota |
|---|---|---|---|
| VZ-Alvenaria (10cm) | VIZZE_ALVENARIA (10CM) | template |  |
| VZ-Alvenaria (15cm) | VIZZE_ALVENARIA (15CM) | template + projeto padrão |  |
| VZ-Alvenaria (20cm) | VIZZE_ALVENARIA (20CM) | template |  |
| VZ-Alvenaria (25cm) | VIZZE_ALVENARIA (25CM) | template |  |
| .ALVENARIA_10cm | VIZZE_ALVENARIA 10CM | projeto padrão |  |
| .ALVENARIA_15cm | VIZZE_ALVENARIA 15CM | projeto padrão |  |
| .ALVENARIA_20CM | VIZZE_ALVENARIA 20CM | projeto padrão |  |
| .ALVENARIA_25CM | VIZZE_ALVENARIA 25CM | projeto padrão |  |
| .ALVENARIA_EMPILHADA | VIZZE_ALVENARIA EMPILHADA | projeto padrão |  |
| VZ-Alvenaria Empilhada | VIZZE_ALVENARIA EMPILHADA | template |  |
| .ALVENARIA PISCINA (25CM) | VIZZE_ALVENARIA PISCINA (25CM) | projeto padrão |  |
| VZ-Alvenaria Piscina (25cm) | VIZZE_ALVENARIA PISCINA (25CM) | template |  |
| VZ-Alvenaria-15cm | VIZZE_ALVENARIA-15CM | projeto padrão |  |
| .GESSO_1.2cm | VIZZE_GESSO 1.2CM | projeto padrão |  |
| .GESSO_10cm | VIZZE_GESSO 10CM | projeto padrão |  |
| .GESSO ACARTONADO 10CM | VIZZE_GESSO ACARTONADO 10CM | projeto padrão |  |
| VZ-Gesso(1.2cm) | VIZZE_GESSO(1.2CM) | template |  |
| VZ-Gesso(10cm) | VIZZE_GESSO(10CM) | template |  |
| Parede Cortina Exterior - Divisórias | VIZZE_PAREDE CORTINA EXTERIOR DIVISÓRIAS | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| Parede Cortina Lisa | VIZZE_PAREDE CORTINA LISA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| .REVESTIMENTO_30 mm | VIZZE_REVESTIMENTO 30 MM | projeto padrão |  |

## Tipo de piso

| Antigo | Novo | Onde | Nota |
|---|---|---|---|
| VZ-Acabamento Asfalto | VIZZE_ACABAMENTO ASFALTO | template |  |
| .ACABAMENTO_Borda de Piscina Atérmica | VIZZE_ACABAMENTO BORDA DE PISCINA ATÉRMICA | projeto padrão |  |
| .ACABAMENTO_Cedrinho | VIZZE_ACABAMENTO CEDRINHO | projeto padrão |  |
| VZ-Acabamento Cedrinho | VIZZE_ACABAMENTO CEDRINHO | template |  |
| VZ-Acabamento Concregrama | VIZZE_ACABAMENTO CONCREGRAMA | template |  |
| .ACABAMENTO_Floreira | VIZZE_ACABAMENTO FLOREIRA | projeto padrão |  |
| VZ-Acabamento Floreira | VIZZE_ACABAMENTO FLOREIRA | template |  |
| .ACABAMENTO_Fullget | VIZZE_ACABAMENTO FULLGET | projeto padrão |  |
| VZ-Acabamento Grama | VIZZE_ACABAMENTO GRAMA | template |  |
| .ACABAMENTO_Granito Bianco Artico | VIZZE_ACABAMENTO GRANITO BIANCO ARTICO | projeto padrão |  |
| VZ-Acabamento Granito Bianco Artico | VIZZE_ACABAMENTO GRANITO BIANCO ARTICO | template |  |
| .ACABAMENTO_Granito São Gabriel | VIZZE_ACABAMENTO GRANITO SÃO GABRIEL | projeto padrão |  |
| VZ-Acabamento Granito São Gabriel | VIZZE_ACABAMENTO GRANITO SÃO GABRIEL | template |  |
| .ACABAMENTO_Intertravado de concreto | VIZZE_ACABAMENTO INTERTRAVADO DE CONCRETO | projeto padrão |  |
| VZ-Acabamento Intertravado de Concreto | VIZZE_ACABAMENTO INTERTRAVADO DE CONCRETO | template |  |
| VZ-Acabamento Laje Pav Superior-14cm | VIZZE_ACABAMENTO LAJE PAV SUPERIOR-14CM | template |  |
| VZ-Acabamento Laje Pav Superior-20cm | VIZZE_ACABAMENTO LAJE PAV SUPERIOR-20CM | template |  |
| VZ-Acabamento Laje Pav Térreo-10cm | VIZZE_ACABAMENTO LAJE PAV TÉRREO-10CM | template |  |
| .ACABAMENTO_Laminado-29,2x135,7 cm | VIZZE_ACABAMENTO LAMINADO-29,2X135,7 CM | projeto padrão |  |
| VZ-Acabamento Laminado-29,2x135,7cm | VIZZE_ACABAMENTO LAMINADO-29,2X135,7CM | template |  |
| .ACABAMENTO_Pedra Cinza Andorinha | VIZZE_ACABAMENTO PEDRA CINZA ANDORINHA | projeto padrão |  |
| VZ-Acabamento Pedra Cinza Andorinha | VIZZE_ACABAMENTO PEDRA CINZA ANDORINHA | template |  |
| .ACABAMENTO_Pedra Goiana | VIZZE_ACABAMENTO PEDRA GOIANA | projeto padrão |  |
| VZ-Acabamento Pedra Goiana | VIZZE_ACABAMENTO PEDRA GOIANA | template |  |
| .ACABAMENTO_Pingadeira | VIZZE_ACABAMENTO PINGADEIRA | projeto padrão |  |
| VZ-Acabamento Pingadeira | VIZZE_ACABAMENTO PINGADEIRA | template |  |
| .ACABAMENTO_Piscina-12cm | VIZZE_ACABAMENTO PISCINA-12CM | projeto padrão |  |
| VZ-Acabamento Piscina-12cm | VIZZE_ACABAMENTO PISCINA-12CM | template |  |
| VZ-Acabamento Porcelanato 100x100cm | VIZZE_ACABAMENTO PORCELANATO 100X100CM | template |  |
| .ACABAMENTO_Porcelanato 300x100 cm | VIZZE_ACABAMENTO PORCELANATO 300X100 CM | projeto padrão |  |
| .ACABAMENTO_Porcelanato 90x90 cm | VIZZE_ACABAMENTO PORCELANATO 90X90 CM | projeto padrão |  |
| VZ-Acabamento Porcelanato 90x90cm | VIZZE_ACABAMENTO PORCELANATO 90X90CM | template + projeto padrão |  |
| VZ-Acabamento Prainha 12cm | VIZZE_ACABAMENTO PRAINHA 12CM | template |  |
| .ACABAMENTO_Prainha-12 cm | VIZZE_ACABAMENTO PRAINHA-12 CM | projeto padrão |  |
| .ACABAMENTO_Seixo Rolado Cinza | VIZZE_ACABAMENTO SEIXO ROLADO CINZA | projeto padrão |  |
| VZ-Acabamento Seixo Rolado Cinza | VIZZE_ACABAMENTO SEIXO ROLADO CINZA | template |  |
| .ACABAMENTO_Soleira | VIZZE_ACABAMENTO SOLEIRA | projeto padrão |  |
| VZ-Acabamento Soleira | VIZZE_ACABAMENTO SOLEIRA | template |  |
| VZ-Acabamento Vinílico 18,4x122,00cm (Intertravado) | VIZZE_ACABAMENTO VINÍLICO 18,4X122,00CM (INTERTRAVADO) | template |  |
| VZ-Acabamento Vinílico 18,4x122,00cm (Intertravado) 2 | VIZZE_ACABAMENTO VINÍLICO 18,4X122,00CM (INTERTRAVADO) 2 | projeto padrão |  |
| .ACABAMENTO_VINÍLICO MADELEINE 18,4 X 122,00 CM (INTERTRAVADO) | VIZZE_ACABAMENTO VINÍLICO MADELEINE 18,4 X 122,00 CM (INTERTRAVADO) | projeto padrão |  |
| .ESTRUTURA_Laje base móveis -15CM | VIZZE_ESTRUTURA LAJE BASE MÓVEIS -15CM | projeto padrão |  |
| .ESTRUTURA_Laje base móveis -7cm | VIZZE_ESTRUTURA LAJE BASE MÓVEIS -7CM | projeto padrão |  |
| .ESTRUTURA_Laje Pav Superior-14cm | VIZZE_ESTRUTURA LAJE PAV SUPERIOR-14CM | projeto padrão |  |
| .ESTRUTURA_Laje Pav Térreo-10cm | VIZZE_ESTRUTURA LAJE PAV TÉRREO-10CM | projeto padrão |  |
| .EXTERNO_Asfalto | VIZZE_EXTERNO ASFALTO | projeto padrão |  |
| .EXTERNO_Grama | VIZZE_EXTERNO GRAMA | projeto padrão |  |
| .EXTERNO_Grama Preenchida | VIZZE_EXTERNO GRAMA PREENCHIDA | projeto padrão |  |
| .EXTERNO_Pisograma-10cm | VIZZE_EXTERNO PISOGRAMA-10CM | projeto padrão |  |

## Tipo de forro

| Antigo | Novo | Onde | Nota |
|---|---|---|---|
| VZ-Forro de Gesso com Junta Paulista | VIZZE_FORRO DE GESSO COM JUNTA PAULISTA | template |  |
| VZ-Forro Genérico | VIZZE_FORRO GENÉRICO | template |  |
| VZ-Lambril de Madeira | VIZZE_LAMBRIL DE MADEIRA | template |  |

## Tipo de telhado

| Antigo | Novo | Onde | Nota |
|---|---|---|---|
| Estrutura - Caibros | VIZZE_ESTRUTURA CAIBROS | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| Estrutura - Ripas | VIZZE_ESTRUTURA RIPAS | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| Estrutura - Terças | VIZZE_ESTRUTURA TERÇAS | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| Telha Cerâmica | VIZZE_TELHA CERÂMICA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| Telha Metálica | VIZZE_TELHA METÁLICA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |
| Vidros Inclinados | VIZZE_VIDROS INCLINADOS | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026) |

## Esquema de área

| Antigo | Novo | Onde | Nota |
|---|---|---|---|
| Área construída | VIZZE_ÁREA CONSTRUÍDA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026); o tipo de vista de planta de área segue este nome |
| Área da Piscina | VIZZE_ÁREA DA PISCINA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026); o tipo de vista de planta de área segue este nome |
| Área Ocupada | VIZZE_ÁREA OCUPADA | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026); o tipo de vista de planta de área segue este nome |
| Área Permeável | VIZZE_ÁREA PERMEÁVEL | template (v2) | prefixo único (decidido pelo arquiteto, 09/12/2026); o tipo de vista de planta de área segue este nome |
