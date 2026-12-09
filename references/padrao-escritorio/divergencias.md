# Divergências: decididas e pendentes

As 35 perguntas da rodada anterior foram respondidas pelo arquiteto em 09/12/2026. A regra decidida está em cada arquivo
de ação (seção "Regra confirmada pelo arquiteto (09/12/2026)") e o roteiro de mudança dos scripts no
[README](README.md#o-que-muda-nos-scripts).

## Pendente

### Dúvidas novas abertas pelas respostas (em ordem de impacto)
1. **Circuito** (6.3): a rotina lê o número do circuito do circuito elétrico do Revit (sistema) ou de um parâmetro de texto na luminária e no interruptor?
2. **Cotas internas do executivo** (3.9): por onde passam as 2 cadeias de cada direção? Proposta: pelas duas faixas de ambientes com mais paredes.
3. **Folha 2** (7.2): cobertura + situação (o menu) ou cobertura + maquetes eletrônicas (o padrão)? A resposta 2 não tratou.
4. **Folha do forro** (7.3b): com ou sem as elevações de iluminação dos ambientes? A resposta 2 não tratou.
5. **Planta de hidro** (6.6): escala e posição da prancha (proposta: 1:50, logo depois de tomadas e iluminação)? Tem legenda própria, e com quais símbolos?
6. **Carimbo** (2.1): quais campos do carimbo recebem as áreas calculadas (terreno, construída, permeável, taxa de ocupação)?
7. **Fachada frontal sem muro** (7.2c): com "4 fachadas", ela deixa de existir ou vira perspectiva?
8. **Paginação** (6.5): o texto "PISO <acabamento>" no centro do ambiente continua junto com o símbolo?
9. **Forro** (6.4): o texto do forro continua com o nome do ambiente e a altura ("FORRO H: 2,70m"), além do tipo?
10. **Bancadas** (detalhamento): se não couber em 2 folhas nem a 1:50, tira vistas (só 3D + topo) ou reduz a escala?
11. **Cortes, nível** (5.5): o nível fica logo abaixo do perímetro (bloco único) ou com a origem no piso e o texto alinhado ao bloco?
12. **Fachadas, cota total** (5.6): a cota total (piso → ponto mais alto) continua como linha separada, ou a cadeia integral basta?
13. **Fachadas, materiais** (5.4): distância da cadeia de cota até a cabeça do identificador em cada lado (o SKILL.md usa 15 mm)?
14. **Equipamentos no corte** (5.3): "ficar melhor" no teste = sem sobreposição e com face para marcar? (proposta)
15. **Tomadas** (6.1): porta e pilar no meio da parede entram como ponto da cadeia?
16. **Cortes, externa** (5.2): a cadeia externa fica a 3,4 mm (o padrão) ou a 4 mm (SKILL.md:299) da face?
17. **Implantação** (2.4): a que distância da face do polígono fica a cota? Proposta: 4,3 mm, como a 1ª linha do executivo.
18. **Faixa cinza das fachadas** (5.7): mesma profundidade da terra dos cortes (1,50 m abaixo do piso)?
19. **Pontos especiais** (6.3): as notas seguem 1,0 mm, sem chamada (o padrão)?
20. **Caderno de pintura**: o número do símbolo vem de um parâmetro do material da parede?
21. **Esquadrias**: "identificador alinhado em cima da linha da parede" vale também na elevação, ou só na planta?

### Sem resposta da rodada anterior
22. **Sobras no arquivo padrão** (item 30; só a folha de proposta 2/2 foi respondida): 3 nortes e 5 regiões cinza fora do lote na setorização, PAVIMENTO SUPERIOR EXECUTIVO vazio, PAV. SUPERIOR LAYOUT sem anotação, IMPLANTAÇÃO ANTIGA, 10 linhas finas no layout, 5 "LINHA CINZA" na implantação de layout → podem ser ignoradas?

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
30. Folha de proposta 2/2: reservada ao pavimento superior, quando houver.
31. Nomes e grafias do template: corrigir.
32. Família de bancada com origem fora da peça: corrigir.
33. Hachura da grama: manter a identidade visual, num padrão de preenchimento do escritório.
34. Área com 3 casas decimais, perímetro com 2.
35. Meio-fio sempre no nível da calçada.
