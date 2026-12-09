# Divergências, em ordem de impacto

Esta é uma lista só. No topo estão as divergências que mudam mais folhas ou mais rotinas, e embaixo os problemas do
próprio arquivo padrão. Cada item traz:
- onde aparece;
- o que o padrão faz e o que a skill faz hoje;
- **uma pergunta objetiva** para o arquiteto.

O detalhe e as medidas estão no arquivo da ação.

Já decidido e fora da lista:
- nomes de tipo, resolvido pelo PR #11, com prefixo único `VIZZE_`;
- grama e terra unificados;
- filtros de disciplina mantidos;
- norte no canto superior direito;
- cota interna do layout (1.1);
- níveis 1.4 e 3.1.

## A. Divergências com a skill (mudam o que as rotinas geram)

1. **Escala de cortes e fachadas** (5.x, 7.2b, 7.2c).
   - Padrão: cortes longos e todas as fachadas a 1:75; cortes curtos a 1:50.
   - Skill: SKILL.md:340 impõe 1:50.
   → Cortes e fachadas a 1:75 quando o desenho for longo e a 1:50 quando couber, ou sempre 1:50?

2. **Composição das folhas do executivo** (7.x). O padrão tem 11 folhas:
   1. executivo + implantação;
   2. cobertura 1:50 + maquetes, sem situação;
   3. três cortes a 1:75;
   4. dois cortes a 1:50;
   5. três fachadas (frontal, frontal sem muro, posterior);
   6. as laterais;
   7. tomadas;
   8. iluminação;
   9. forro, sem elevações de iluminação;
   10. paginação geral + cozinha;
   11. áreas molhadas.

   O menu junta tomadas e iluminação, põe situação com a cobertura, forro com iluminação, e cortes/fachadas 2 por folha.
   → Adotar a sequência de 11 folhas do padrão como gabarito da montagem?

3. **Cotas verticais dos cortes** (5.2).
   - Padrão: uma cadeia curta por ambiente (piso → forro → laje → telhado; mediana de 2 trechos).
   - Skill: SKILL.md:297 e o script pedem cadeia integral do térreo à cobertura.
   → Por ambiente ou integral?

4. **Paginação** (6.5).
   - Padrão: símbolos (piso, parede, rodapé) ligados à legenda, seta Duas Setas no início e textos só para soleira e
     rodabase.
   - Skill: `06_textos.cs`:21 escreve "PISO <acabamento>" e "INÍCIO DA PAGINAÇÃO".
   → Símbolos + legenda (o padrão) ou texto (o script)?

5. **Número de comando na iluminação** (6.3).
   - Padrão: 220 números "01" a "55" ligam cada luminária à tecla que a acende. Nenhuma rotina faz isso.
   → A numeração luminária ↔ tecla é regra? O número vem do circuito ou da ordem por ambiente?

6. **Cotas internas no executivo** (3.9).
   - Padrão: cadeias de divisa a divisa atravessando a casa.
   - Skill: o script apaga cotas internas, e no projeto teste foi pedido tudo por fora.
   → O executivo leva cadeias internas atravessando a casa?

7. **Cotas das tomadas** (6.1).
   - Padrão: uma cota de 1 trecho da tomada à referência mais próxima (parede, porta, pilar).
   - Skill: `06_cotar_pranchas.cs`:6 faz uma cadeia de parede a parede.
   → Um trecho até a referência mais próxima, ou cadeia?

8. **Cotas da cobertura** (4.1).
   - Padrão: cadeias por dentro do telhado.
   - Skill: por fora, nas 4 faces.
   → Por dentro ou por fora?

9. **Ambientes e níveis nos cortes** (5.5).
   - Padrão: identificador com nome + área + perímetro, todos numa linha a ~13 mm do térreo; o nível sai do piso com
     chamada 5,5 mm à direita, um por piso diferente.
   - Skill: SKILL.md:302 quer nome e nível centralizados, um sob o outro, a 6 mm.
   → Seguir o padrão?

10. **Terra nos cortes** (5.1).
    - Padrão: base 1,75 m abaixo do osso.
    - Skill: SKILL.md:108 e `05_terra_cortes.cs` param no nível da calçada.
    → Profundidade fixa de 1,75 m ou até a calçada?

11. **Equipamentos nos cortes** (5.3).
    - Padrão: calha, caixa d'água, condensadora e laje técnica em texto vermelho (1,5 mm a 1:75 e 1,0 mm a 1:50),
      sem identificador.
    - Skill: SKILL.md:305 usa identificador de calha e de material.
    → Texto vermelho ou identificador?

12. **Materiais e cotas das fachadas** (5.4, 5.6).
    - Padrão:
      - coluna de materiais à esquerda na frontal e à direita nas outras;
      - cadeias só onde a altura muda, a 4–6 mm;
      - total dentro do desenho, só nas laterais.
    - Skill: coluna sempre à direita, cotas dos dois lados a 4 mm e total à esquerda.
    → Seguir o padrão?

13. **Texto do forro** (6.4).
    - Padrão: "NOME / FORRO H: 2,70m", vermelho com fundo, sem identificador de ambiente.
    - Skill: `06_textos.cs`:11 escreve "FORRO= 2,80m" sob o identificador.
    → Texto único com fundo (o padrão)?

14. **Notas dos pontos elétricos especiais** (6.3).
    - Padrão: 1,0 mm, sem chamada, minúsculas, "h=240cm"; a legenda só tem as alturas 0,30 e 1,10.
    - Skill: texto ~1,8 mm com chamada, e alturas padrão 0,30 / 0,70 / 1,10 / 1,40 / 2,20.
    → Formato e alturas do padrão?

15. **Escala e vistas das bancadas** (detalhamento).
    - Padrão: topo + 2 elevações + 3D a 1:50; especificação na 3D.
    - Skill: `09_montagens.cs`:16 faz topo + frontal + 3D a 1:25.
    → 1:50 ou 1:25?

16. **Carimbo e conteúdo da prancha** (7, regras comuns).
    - Padrão: carimbo `VIZZE_PRANCHA A1 DETALHES ARQUITETÔNICO` nas folhas 7 a 11; conteúdo em texto na coluna do
      carimbo; DETALHAMENTO numerado i/5.
    - Skill: SKILL.md:285 diz i/4.
    → Carimbo DETALHES nas folhas de instalações e acabamentos, e conteúdo em texto?

17. **Caderno de pintura** (proposta). O padrão tem 2 folhas A3 (3D frente e fundo; planta com símbolo numerado por
    face + legenda "PINTURA - cor fabricante"). A skill não tem nada.
    → O caderno de pintura entra no executivo padrão?

18. **Afastamento das linhas de cota externas do executivo** (3.1).
    - Padrão: 4,3 / 10 / 15,6 mm.
    - Script: 5 / 11,5 / 18 mm.
    → Quais distâncias?

19. **Recuos na implantação** (2.2).
    - Padrão: cotas azuis.
    - Script: linha azul tracejada.
    → Cota ou linha?

20. **Cotas das hachuras da implantação** (2.4).
    - Padrão: na executiva, cadeias de divisa a divisa; no layout, cotas soltas por lado, por fora, a 0,43 m.
    → É regra, ou foram desenhistas diferentes?

21. **Cotas do layout** (1.1, 1.2).
    - Padrão: cotas de posição de portas e móveis (`VIZZE_COTA EXECUTIVO 1-50`); não há cota total do lote na planta,
      só na implantação de layout, a 0,60 m da divisa.
    - Script: 0,50 m.
    → As cotas de posição são padrão do escritório? A cota do lote fica só na implantação?

22. **Cotas L × H das esquadrias e cotas da pedra das bancadas** (detalhamento). Estão no padrão; o 09-caderno-det.md:61
    diz que são manuais.
    → Podem ser automáticas?

23. **Pontos de água e gás na planta de tomadas** (6.6). Sem planta de hidro própria, o padrão mostra os pontos na planta
    de tomadas.
    → É a regra quando não há projeto de hidro?

24. **Faixa cinza do solo nas fachadas e baldrames nos cortes** (5.7).
    → Entram sempre?

## B. Problemas do arquivo padrão (não viram regra)

25. **Tipos de cota misturados.** Exemplos:
    - nas fachadas, 5 de 20 cotas são `VIZZE_COTA 1-50`;
    - na planta de tomadas, `VIZZE_COTA AZUL 1-50` (8), `VIZZE_COTA 1-50` (4) e `VIZZE_COTA EXECUTIVO 1-100` (1);
    - no layout, 1 `VIZZE_COTA AZUL 1-50`.
    → A regra é um tipo só por vista (`VIZZE_COTA EXECUTIVO 1-50`)?

26. **Área construída e área permeável.**
    - A construída tem 213,22 m² no layout e 208,65 m² na executiva.
    - A permeável das regiões tem 14,87 / 17,42 m²; a legenda diz 20,97 m² (5,83 %), contra 25 % exigidos (compensados
      pela caixa de captação).
    - A piscina está deslocada 0,25 m entre as vistas.
    → Qual valor vale?

27. **Norte com vetores opostos.** Na executiva o vetor aponta para cima (+12°); no layout aponta para baixo (−14°).
    → Qual está certo?

28. **Telha.** O tipo de telhado se chama "Telha Metálica" e o material diz "TELHA CERÂMICA" (o texto dos cortes sai do
    material).
    → A telha é cerâmica ou metálica?

29. **Marcas de esquadria em texto solto.** P06, P07, P13 e J10 estão em texto, e não no identificador.
    → Trocar pelo identificador?

30. **Sobras no arquivo:**
    - 3 nortes e 5 regiões cinza fora do lote na setorização;
    - PAVIMENTO SUPERIOR EXECUTIVO vazio;
    - PAV. SUPERIOR LAYOUT sem anotação;
    - IMPLANTAÇÃO ANTIGA;
    - folha PROPOSTA 2/2 vazia;
    - 10 linhas finas no layout;
    - 5 "LINHA CINZA" na implantação de layout.
    → Podem ser ignoradas ou apagadas no template?

31. **Nomes e grafias:**
    - "PÁVIMENTO" nas legendas;
    - tipos de título "SEM TITULO", "SEM TÍTULO" e "sem título";
    - identificador de janela e de componente de gabinete com o tipo "Identificador da porta".
    → Corrigir no template?

32. **Família de bancada com a origem fora da peça.** Nos identificadores B06–B10, o ponto de inserção fica a 237–337 mm
    da peça.
    → Corrigir a família?

33. **Hachura GRAMA com padrão importado de DWG de outro projeto.**
    → Trocar por um padrão do escritório?

34. **Área com 3 casas decimais e perímetro com 4** no identificador de ambiente (13,600 m²; 16,4000 m).
    → Devem ser 2 casas?

35. **Meio-fio entre −0,60 e −0,40 m.**
    → Confere com o nível da calçada (−0,40)?
