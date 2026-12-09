# Detalhamento de bancadas

Menu: grupo `bancadas` (DETALHAMENTO DE BANCADAS), ainda sem ações. Rotinas existentes:
`09_montagens.cs ["criar", "bancadas"]` + `09_montar_folhas_det.cs`; textos em `06_textos.cs ["BANCADAS", "bancada"]`.
Vistas do padrão: montagens B01…B10 (folha 3/5 - DETALHAMENTO DE BANCADAS) e uma "Ortogonal 3D" por bancada.

## Regra confirmada pelo arquiteto (09/12/2026)
Resposta 15 e 22 do arquiteto. **Confirmado pelo arquiteto, 09/12/2026.**

- **No máximo duas folhas A3** para todas as bancadas. A rotina testa a escala e o arranjo (1:50 do padrão primeiro; 1:25 só se
  couber em duas folhas) e escolhe o que cabe.
- Cotas da pedra: **automáticas** (espessura, profundidade, frontão, altura do piso).

Respostas às dúvidas novas:
- Se não couber em duas folhas nem a 1:50, tira vistas (fica só 3D + topo) ou reduz a escala?
  → Resposta: "reduz escala e divide em folhas". **confirmado pelo arquiteto, 09/12/2026 (resposta C10)**.
  → Regra: Se não couber, a rotina reduz a escala e divide em mais folhas.

## 3. Regras
- **R1. Vistas.**
  QUANDO houver bancada (componente de gabinete com marca)
  → CRIAR montagem B01, B02… com "Elevação de topo" + 2 elevações (frontal, posterior ou laterais) + "Ortogonal 3D",
  todas a **1:50**.
  - B07 tem 4 vistas.
  - Há também um "Detalhe do corte B".
- **R2. Cotas da pedra.**
  → COLOCAR `VIZZE_COTA 1-50` (no padrão: `COTA 1-50`), de 1 trecho (máximo 6), nas elevações e na 3D
  → REFERENCIADO A faces da bancada (Componentes de gabinete 278), à cuba (Modelos genéricos 51) e ao piso (14):
    - espessura da pedra: 0,02 aparece 66 vezes;
    - profundidade (0,53 / 0,55);
    - frontão (0,10 / 0,15);
    - altura do piso (0,78 / 0,80).
  - A distância da cota à peça varia: 4 a 5 mm nas elevações e 9 a 20 mm na 3D.
- **R3. Especificação na 3D.**
  → COLOCAR `VIZZE_TEXTO ARIAL 1,5 VERMELHO`, sem chamada. Exemplos:
    - "BANCADA Granito São Gabriel";
    - "BANCADA Inox";
    - "Cuba de embutir quadrada DocolFlow 40x40cm Branco";
    - "PRATELEIRA Granito São Gabriel";
    - "Encaixe bancada B06";
    - "Quinas arredondadas".
  → e `VIZZE_IDENTIFICADOR DE COMPONENTE DE GABINETE` (no padrão: `VIZZE_COMPONENTE DE GABINETE`), 10, fora da peça.
- **R4. Folha.**
  → A folha 3/5 leva a TABELA DE BANCADAS.

## 6. Comparação
- **contradiz** a escala: `09_montagens.cs`:16 e 09-caderno-det.md:14 dizem 1:25; no padrão as bancadas estão a 1:50.
- **contradiz** a vista: o script faz topo + frontal + 3D; o padrão usa 2 elevações além do topo.
- **confirma** a especificação de cuba e pedra em texto (`06_textos.cs`:25-26). Mas o padrão não tem a nota "Medidas
  livres, não considerado 2cm embutimento.", o texto é 1,5 mm sem chamada, e fica na 3D, e não na elevação.
- **acrescenta** as cotas da pedra, que o 09-caderno-det.md:61 diz serem manuais.

## 7. Origem
Projeto padrão, 09/12/2026, check_detalhes/check1 e check_perspectivas/check2. **Deduzido.**

## 8. Perguntas — respondidas em 09/12/2026
1. Qual é a escala das bancadas: 1:50 (o padrão) ou 1:25 (o script)?
2. A especificação (pedra, cuba, quinas) vai na 3D, em texto vermelho de 1,5 mm sem chamada?
3. A nota "Medidas livres, não considerado 2cm embutimento" continua?
