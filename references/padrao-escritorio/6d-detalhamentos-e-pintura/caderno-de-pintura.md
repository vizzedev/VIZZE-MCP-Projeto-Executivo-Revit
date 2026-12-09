# Caderno de pintura

Sem grupo no menu. Vistas do padrão:
- folha 4/5 - CADERNO DE PINTURAS: VISTA FRONTAL e VISTA POSTERIOR CADERNO DE PINTURA (3D, 1:150);
- folha 5/5: PAVIMENTO TERREO CADERNO DE PINTURA PAREDES (planta 1:100, modelo `VIZZE_PLANTA BAIXA CADERNO DE PINTURAS`;
  no padrão: `CADERNO DE PINTURAS`) e LEGENDA PINTURA (1:25).

## Regra confirmada pelo arquiteto (09/12/2026)
Resposta 17 do arquiteto. **Confirmado pelo arquiteto, 09/12/2026.**

- O caderno de pintura **entra no detalhamento** (folhas A3 do grupo DETALHAMENTO, depois de esquadrias e bancadas).

Respostas às dúvidas novas:
- De onde vem o número do símbolo: um parâmetro do material da parede?
  → Resposta: "pode ser anotação de texto enumerado do 01 até 'infinito'". **confirmado pelo arquiteto, 09/12/2026 (resposta C20)**.
  → Regra: O número é uma nota de texto numerada em sequência (01, 02, 03, …), um por tinta/acabamento.

## 3. Regras
- **R1. Símbolo numerado em cada parede pintada.**
  QUANDO a face da parede tiver pintura ou papel de parede
  → COLOCAR `VIZZE_SÍMBOLO PINTURA` (no padrão: `VZ-Símbolo Caderno de Pintura`; 34) com o parâmetro Número = código da
  legenda (01 a 05)
  → EM junto da face, do lado do ambiente, com a seta para a face (parâmetros Acima/Abaixo: um ou outro ligado)
  → um por face ou trecho de face.
  - Contagem: 01 em 19 faces, 02 em 5, 03 em 3, 04 em 6, 05 em 1.
  - SE for papel de parede → `VIZZE_SÍMBOLO CADERNO DE PINTURA AZULRFA` (no padrão: `VZ-Símbolo Caderno de Pintura
    Azulrfa`; 5).
- **R2. Nota de ambiente igual.**
  SE todas as paredes do ambiente forem iguais
  → COLOCAR `VIZZE_TEXTO ARIAL 1,0 VERMELHO` "ACABAMENTO IGUAL EM TODAS PAREDES" (1 no padrão).
- **R3. Legenda.**
  → LEGENDA PINTURA com as colunas SÍMBOLO e MATERIAL e o texto "PINTURA - <cor> <fabricante>". Exemplos:
    - "PINTURA - PAPEL PICADO SUVINIL";
    - "PINTURA - BRANCO NEVE SUVINIL (FORRAÇÃO PARA MARCENARIA)";
    - "PINTURA - CIMENTO QUEIMADO DIA DE CHUVA SUVINIL";
    - "PINTURA - OURO BRANCO SUVINIL";
    - "PINTURA - EFEITO PEDRA COR CAFÉ BAHIA CIACOLLOR";
    - "PAPEL DE PAREDE EM LINHO".
- **R4. Vistas 3D.**
  → Frente e fundo da casa em 3D a 1:150, sem anotação, para mostrar as cores externas.

## 6. Comparação
- **acrescenta**:
  - nenhuma rotina nem documento da skill trata do caderno de pintura;
  - a legenda usa o mesmo formato "cor + fabricante" da Descrição dos materiais de fachada (5.4).

## 7. Origem
Projeto padrão, 09/12/2026, check_perspectivas/check2 e check_legendas/check1. **Deduzido.**

## 8. Perguntas — respondidas em 09/12/2026
1. O caderno de pintura entra no executivo padrão (folhas 4/5 e 5/5 do detalhamento)?
2. O número do símbolo vem de um parâmetro do material da parede, ou é escolhido à mão na legenda?
