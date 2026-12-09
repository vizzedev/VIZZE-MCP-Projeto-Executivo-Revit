# Divergências: decididas e pendentes

As 35 perguntas da rodada anterior foram respondidas pelo arquiteto em 09/12/2026. A regra decidida está em cada arquivo
de ação (seção "Regra confirmada pelo arquiteto (09/12/2026)") e o roteiro de mudança dos scripts no
[README](README.md#o-que-muda-nos-scripts).

## Pendente
1. **Legenda da planta de hidro** (6.6): a resposta C5 deu escala e posição, mas não a legenda. **Proposta:** legenda própria com os símbolos que existem no template: `VIZZE_PONTOS HIDRÁULICOS` (água fria; água quente + fria), `VIZZE_PONTO GÁS`, `VIZZE_GÁS`, `VIZZE_RALO LINEAR 10X10` e `VIZZE_RALO LINEAR 110CM`. Não há símbolo de ponto de esgoto no template. → Aprova essa legenda? Entra um símbolo de esgoto (qual família)?
2. **Região do ralo** (1.8, resposta E10): o arquiteto pediu a região preenchida de ralo em todo banheiro, mas não o
   tamanho nem o tipo. **Proposta:** 10 × 10 cm, tipo `VIZZE_PREENCHIMENTO PRETO` (existe no template; o padrão não tem
   região de ralo). → Aprova? Em que plantas ela aparece além do layout (executivo, paginação, hidro)?

## Decidido em 09/12/2026
1. Escala de cortes e fachadas: 1:50; 1:75 quando a 1:50 não couber na folha.
2. Folhas: não adotar as 11 do padrão; 2 cortes + 2 perspectivas por folha; 4 fachadas, 2 + 2 perspectivas por folha; tomadas e iluminação podem dividir a prancha.
3. Cortes: cota interna integral; externa do piso até o ponto mais alto da cobertura.
4. Paginação: símbolo + legenda e texto; soleira com linha de projeção magenta e chamada de texto.
5. Número na iluminação = circuito; liga interruptor e lâmpada (N lâmpadas por interruptor, N por circuito, lâmpada com vários interruptores).
6. Executivo: 2 cadeias internas na horizontal e 2 na vertical, mantendo as externas.
7. Tomadas: cadeia integral e contínua parede → tomada → tomada → parede.
8. Cobertura: cotada por fora, nas 4 faces.
9. Cortes: nome, área, perímetro e nível alinhados no meio do ambiente, a 13 mm do piso.
10. Terra: do piso térreo até 1,5 m abaixo.
11. Equipamentos no corte: testar identificador e texto vermelho; se um falhar, usar o outro.
12. Fachadas: 2 cadeias integrais (esquerda e direita) cotando os materiais até o ponto mais alto; identificadores por fora das cotas.
13. Forro: texto com o tipo do forro, com fundo.
14. Alturas padrão dos pontos: 0,30 / 1,10 / 2,40; as demais recebem texto.
15. Bancadas: no máximo duas folhas; analisar, testar e criar a regra.
16. Carimbo DETALHES nas folhas de instalações e acabamentos; conteúdo em texto.
17. Caderno de pintura entra no detalhamento.
18. Linhas de cota externas do executivo: 4,3 / 10 / 15,6 mm.
19. Recuos: linha + cota + texto informando a linha.
20. Implantação: volumes cotados por fora, junto às faces de cada polígono, + cotas externas do terreno.
21. O lote é cotado em todas as plantas.
22. Cotas L × H das esquadrias e da pedra das bancadas: automáticas.
23. Planta de hidro e gás separada, com regra e prancha.
24. Faixa cinza do solo e baldrames: aparecem.
25. Tipos de cota: layout = cota interna; executivo = vermelha (elementos e paredes); azul só para bancadas.
26. Áreas: rotina de cálculo pelas hachuras, preenchendo legendas e carimbo.
27. Norte: sempre para o mesmo lado e na mesma posição da vista.
28. Telha: identificar pela que estiver no projeto.
29. Marcas de esquadria: sempre com identificador, alinhado em cima da linha da parede.
30. Folha de proposta 2/2: reservada ao pavimento superior, quando houver. As outras sobras do arquivo padrão (nortes e regiões fora do lote na setorização, superior executivo e layout vazios, implantação antiga, linhas finas e "LINHA CINZA") são ignoradas e não viram regra (confirmado pelo arquiteto, 09/12/2026).
31. Nomes e grafias do template: corrigir.
32. Família de bancada com origem fora da peça: corrigir.
33. Hachura da grama: manter a identidade visual, num padrão de preenchimento do escritório.
34. Área com 3 casas decimais, perímetro com 2.
35. Meio-fio sempre no nível da calçada.

## Decidido em 09/12/2026 (dúvidas novas, seção C)
- C1. Número do comando: parâmetro Comentários da luminária; o número aparece no interruptor que a liga.
- C2. Cadeias internas do executivo: pelas duas faixas de ambientes com mais paredes (a proposta).
- C3. Folha 2: cobertura + maquete.
- C4. Folha do forro: sem as elevações de iluminação.
- C5. Planta de hidro: mesma escala da de tomadas; prancha depois de iluminação e tomadas (a legenda segue pendente).
- C6. Carimbo: todos os parâmetros de área e de cálculo urbanístico.
- C7. Fachada frontal sem muro: continua existindo.
- C8. Paginação: o texto "PISO <acabamento>" continua junto com o símbolo.
- C9. Forro: nome, altura e tipo do forro.
- C10. Bancadas que não cabem: reduz a escala e divide em folhas.
- C11. Cortes: o nível com a origem no piso acabado.
- C12. Fachadas: a cadeia integral basta (sem linha total).
- C13. Identificador de material: 15 mm da cadeia de cotas.
- C14. Equipamentos no corte: identificador primeiro.
- C15. Tomadas: só tomadas e parede (porta e pilar não).
- C16. Cota externa dos cortes: 4 mm.
- C17. Cotas das hachuras: 4 mm da face do polígono.
- C18. Faixa cinza das fachadas: 1,50 m abaixo do piso.
- C19. Pontos especiais: como no padrão (1,0 mm, sem chamada).
- C20. Caderno de pintura: nota de texto numerada de 01 em diante.
- C21. Identificador de esquadria na elevação: centralizado na esquadria, a 1,50 m do piso de referência do nível.

## Decidido em 09/12/2026 (seção D — símbolos e textos de anotação)
- D1. Rebaixo do meio-fio: modelado (família do template; se não houver, família paramétrica).
- D2. Acessos no executivo: na calçada; posição = distância do eixo do símbolo ao canto esquerdo da fachada frontal, perguntada.
- D3. Acesso no layout: na calçada.
- D4. Nome da rua: na planta executiva e na implantação, alinhado com o canto da planta.
- D5. Os cinco textos vermelhos com chamada da frente: padrão em todo projeto.
- D6. Rótulos: quando existir no desenho; casa de gás e beiral sempre; cascata não.
- D8. Outros símbolos de anotação: só os de acesso.

## Decidido em 09/12/2026 (seção E — textos do layout, ação 1.8)
- Escreve: nome da rua (E1), PROJEÇÃO BEIRAL (E2), CASA DE GÁS (E3), CASA DE MÁQUINAS com a altura (E4), CASCATA só se
  houver (E5), altura do muro calculada pelo nível da calçada (E7), "ponto do ralo" com chamada + região de ralo em todo
  banheiro, ao lado do vaso e dentro do box (E10).
- Não escreve: altura de bancada (E6), rótulos de elemento (E8), notas de mobiliário (E9), especificação de porta (E11).
