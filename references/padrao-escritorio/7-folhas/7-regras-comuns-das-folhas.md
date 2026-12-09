# 7 Regras comuns das folhas: carimbo, títulos, conteúdo e numeração

Vale para todas as ações do grupo 7. Folhas do padrão (18):
- PROPOSTA: 1/1 e 2/2;
- EXECUTIVO: 1/11 a 11/11;
- DETALHAMENTO: 1/5 a 5/5.

Coordenadas em mm a partir do canto inferior esquerdo do carimbo, centro da viewport.

## Regra confirmada pelo arquiteto (09/12/2026)
Resposta 16 do arquiteto. **Confirmado pelo arquiteto, 09/12/2026.**

- Folhas de instalações e acabamentos (tomadas, iluminação, forro, paginação, hidro) → carimbo `VIZZE_PRANCHA A1 DETALHES
  ARQUITETÔNICO`. Plantas, cortes e fachadas → `VIZZE_PRANCHA A1 EXECUTIVO ARQUITETÔNICO`.
- Conteúdo da prancha em texto, na coluna do carimbo.

## 3. Regras
- **R1. Carimbo por grupo.**
  - EXECUTIVO 1 a 6 (plantas, cortes, fachadas) → `VIZZE_PRANCHA A1 EXECUTIVO ARQUITETÔNICO`, 841 × 594.
  - EXECUTIVO 7 a 11 (tomadas, iluminação, forro, paginação) → `VIZZE_PRANCHA A1 DETALHES ARQUITETÔNICO`, 841 × 594.
  - PROPOSTA → `VIZZE_PRANCHA A1 PROPOSTA ARQUITETÔNICO`, 841 × 598.
  - DETALHAMENTO → `PRANCHA VIZZE EXECUTIVO A3 INTERIORES`, 420 × 297.
- **R2. Grupo e número.**
  - Parâmetro VISTAS = EXECUTIVO, DETALHAMENTO ou PROPOSTA.
  - Número "i/N" dentro do grupo (1/11 … 11/11; 1/5 … 5/5).
  - Nome da folha "PRANCHA 01"…, sem o conteúdo.
  - Na proposta o padrão numera 1/1 e 2/2 (a 2/2 está vazia). É uma inconsistência.
- **R3. Conteúdo da prancha em texto, na coluna do carimbo.**
  QUANDO montar a folha
  → COLOCAR uma nota de texto com o que a folha contém, em maiúsculas
  → EM a coluna do carimbo, canto superior esquerdo do texto em (≈660–690, ≈195–249):
    - folhas 1 a 6: `3.5mm Arial`, linha a y ≈ 234–249;
    - folhas 7 a 11: `ARIAL 4,5mm CINZA`, y ≈ 184–195.
  → Exemplos:
    - "PLANTA BAIXA / IMPLANTAÇÃO / QUADRO DE ESQUADRIAS";
    - "CORTE A, B, C / PERSPECTIVA CORTE D";
    - "PLANTA DE PONTOS ELÉTRICOS DE TOMADA";
    - "PAGINAÇÃO DE PISO: ÁREAS MOLHADAS".
- **R4. Título da vista.**
  - Plantas, cortes, fachadas, elevações e perspectivas de corte/fachada → viewport `Título com Número e Escala`.
  - Legendas, perspectivas das áreas molhadas e montagens de detalhe → `SEM TITULO` (tipos "SEM TITULO",
    "SEM TÍTULO" e "sem título" coexistem: inconsistência de nome).
- **R5. Carimbo sem preenchimento automático.**
  Os campos do carimbo ficam com o valor do template (Desenhadas por "Autor", Data de emissão "06/30/22"). O Escala da
  folha vem do Revit ("1 : 75", "Como indicado").
- **R6. Recorte oculto.** Todas as viewports com "Região de recorte visível" = Não.

## 6. Comparação
- **confirma**:
  - os grupos pelo parâmetro VISTAS e a numeração k/N (SKILL.md:284-291);
  - o recorte oculto (SKILL.md:292).
- **acrescenta**:
  - o carimbo DETALHES nas folhas 7 a 11;
  - o texto de conteúdo na coluna do carimbo (o 09-caderno-det.md:72 preenche um parâmetro CONTEÚDO DA PRANCHA; o padrão
    usa texto nas folhas A1).
- **corrige** o grupo DETALHAMENTO: no padrão é i/5 com caderno de pintura (o SKILL.md:285 diz i/4).

## 7. Origem
Projeto padrão, 09/12/2026, check_folhas/check1 (18 folhas, 3 revisões sem divergência). **Deduzido.**

## 8. Perguntas — respondidas em 09/12/2026
1. Folhas de tomadas, iluminação, forro e paginação usam o carimbo DETALHES, e as de planta, corte e fachada o EXECUTIVO?
2. O conteúdo da prancha é um texto na coluna do carimbo (o padrão) ou um parâmetro do carimbo?
3. Algum campo do carimbo (data, autor) deve ser preenchido pela skill?
