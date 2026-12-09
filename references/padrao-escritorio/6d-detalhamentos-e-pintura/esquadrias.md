# Detalhamento de esquadrias

Menu: grupo `esquadrias` (DETALHAMENTO DE ESQUADRIAS), ainda sem ações. A rotina existente é
`09_montagens.cs ["criar", "portas;janelas"]` + `09_montar_folhas_det.cs`.
Vistas do padrão: as vistas de montagem das portas P01…P17 (folha 1/5) e das janelas J01…J12 (folha 2/5).

## Regra confirmada pelo arquiteto (09/12/2026)
Resposta 22 e 29 do arquiteto. **Confirmado pelo arquiteto, 09/12/2026.**

- Cotas de largura × altura: **automáticas**, 2 cotas na elevação de cada montagem.
- Marca: **sempre com identificador** (nunca texto solto), alinhado em cima da linha da parede.

Respostas às dúvidas novas:
- "Em cima da linha da parede" vale também para a elevação, ou só para a planta?
  → Resposta: "na elevação ele fica centralizado na esquadria, a 150cm do piso referência do nível". **confirmado pelo arquiteto, 09/12/2026 (resposta C21)**.
  → Regra: Na planta, o identificador fica alinhado sobre a linha da parede; na elevação, centralizado na esquadria, a 1,50 m do piso de referência do nível.

## 3. Regras
- **R1. Uma montagem por marca.**
  QUANDO houver tipo de porta ou janela com marca
  → CRIAR montagem com o nome da marca (P01, J01…)
  → com 2 vistas a 1:50: "Elevação de topo" e a elevação que mostra a face da folha (frontal, direita, esquerda ou
  posterior, conforme o giro da família).
  - SE a janela for composta (J10, em L) → 6 vistas a 1:20.
- **R2. Largura e altura.**
  → COLOCAR `VIZZE_COTA 1-50` (no padrão: `COTA 1-50`), 2 cotas de 1 trecho por peça, na elevação: largura e altura.
  → REFERENCIADO A faces da própria porta ou janela (Portas 56 e Janelas 48 referências), a 4 a 5 mm da peça.
  - Exemplos: P01 0,80 × 2,10; P08 2,70 × 4,25; J 1,00 × 0,50.
- **R3. Marca no centro.**
  → COLOCAR `VIZZE_IDENTIFICADOR DE PORTA` ou `VIZZE_IDENTIFICADOR DE JANELA`, sem chamada:
    - porta: no centro da elevação (distância mediana 0,4 mm);
    - janela: 3,4 mm abaixo do centro.
  - No padrão, 5 marcas são texto solto em vez do identificador (P06, P07, P13, J10). É uma inconsistência.
- **R4. Folha.**
  → A folha de portas leva a TABELA DE PORTAS e a de janelas a TABELA DE JANELAS, junto das montagens.
  - Folhas: 1/5 e 2/5 do caderno de detalhamento.

## 6. Comparação
- **confirma** `09_montagens.cs`:12-13: uma montagem por marca, topo + elevação da face da folha, 1:50.
- **confirma** a folha 1/5 com portas + tabela e a 2/5 com janelas + tabela (`references/fases/09-caderno-det.md`:66-67).
- **acrescenta**:
  - as cotas L × H, que o 09-caderno-det.md:61 diz serem manuais;
  - a marca no centro, sem chamada.

## 7. Origem
Projeto padrão, 09/12/2026, check_detalhes/check1 (94 vistas, 3 revisões sem divergência). **Deduzido.**

## 8. Perguntas — respondidas em 09/12/2026
1. As cotas de largura × altura das esquadrias podem ser automáticas (duas cotas na elevação)?
2. A marca na elevação é sempre o identificador (e não texto)?
