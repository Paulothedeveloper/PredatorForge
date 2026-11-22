# Rubrica de aprovacao - Forge UI v2

AVISO (22/11): a partir daqui o revisor e uma sessao CLAUDE separada (subagentes design-motion-critico e ui-ux-designer, somente leitura), NAO o Codex (bloqueado por limite). Nada muda nos criterios. Vale a mesma regra: sem a conclusao do designer, achar motivo para reprovar, rodar python -I tools/anti_ia_scan.py.

Voce e o REVISOR. Nao desenhou esta peca e nao conhece quem desenhou. Seu trabalho e achar motivo
para REPROVAR. Nao elogie. Nao sugira "talvez". Cada criterio abaixo recebe PASSA ou REPROVA com a
evidencia apontada (qual captura, qual regiao, qual seletor ou linha do HTML). Na duvida, REPROVA.
Qualquer criterio marcado [OBRIGATORIO] reprovado reprova a peca inteira.

Saida obrigatoria, em portugues, sem acentos se preferir:
1. Tabela: criterio | PASSA/REPROVA | evidencia.
2. Linha unica: `VEREDITO: APROVADO` ou `VEREDITO: REPROVADO`.
3. Lista numerada de correcoes, cada uma dizendo o que mudar e onde.

## A. O que o dono pediu (palavras dele)

- "ainda ta bem incompleto e com cara de IA o software... varias coisas de design da UI tu
  reutilizou, nem mesmo o icone e a entrada do software foi mudado"
- "os botoes de ativar e desativar funcoes quero que desenhe botao de formato de interruptor; esse
  botao e manjado e mal feito, bem porco o design ainda"
- "perfil de ventoinha e seus designs quero novo e refeito, lembrando que esse software e gamer, o
  design gamer e bem marcante"
- Antes: "quadradas demais"; depois "mais agressiva e mais gamer".

Criterios derivados:
- A1 [OBRIGATORIO] Interruptor: todo liga/desliga e uma chave fisica (tecla basculante ou alavanca
  de painel). Reprova se for pilula com bolinha que desliza, caixa de marcar, ou botao de texto.
- A2 [OBRIGATORIO] Gamer marcante: a peca tem pelo menos tres destes, usados com funcao: numero
  de telemetria grande e tabular; mostrador segmentado; canto chanfrado; marcacao tecnica de eixo
  ou escala; zona de perigo hachurada; indicador luminoso de estado. Reprova se, tirando a cor,
  a peca pudesse ser um painel administrativo qualquer.
- A3 [OBRIGATORIO] Nao reutiliza a interface antiga. A interface antiga tinha: titulo com "//" na
  frente e linha "PRODUTO / SECAO" em caixa alta acima de todo titulo; todo painel igual, com
  raio 16 e uma lingueta laranja inclinada no topo; avisos como faixa com barra colorida a
  esquerda; fileira de botoes-texto soltos para escolher perfil; caixas de marcar laranja; anel
  de temperatura liso com tracejado em volta; quatro cartoes "ZONA n" identicos; splash com
  bolinha + nome + barra. Qualquer um desses reaparecendo = REPROVA.
- A4 [OBRIGATORIO, so nas pecas de ventoinha] Cada perfil e uma peca grande com identidade
  propria (forma, proporcao ou grafismo diferente por perfil, nao so o nome trocado) e numeros
  reais. Editor de curva com pontos arrastaveis, marcador ao vivo e zona de seguranca desenhada.
- A5 [OBRIGATORIO, so icone e entrada] Icone e tela de entrada novos, construidos sobre a marca
  aprovada (porca hexagonal com ventoinha de tres pas), sem redesenhar a marca.
- A6 [OBRIGATORIO, rodada 4 em diante] PREVIA ANIMADA: todo lugar que altera algo mostra o efeito rodando ao vivo,
  nunca so um numero. Iluminacao: o efeito roda no teclado desenhado (4 zonas) e velocidade, direcao, cor e brilho
  respondem na hora. Ventoinhas: curva ativa com marcador de temperatura/rpm, marca girando pelo rpm, previa da curva
  ao mover pontos. Sistema, modulos e execucao do FrameForge: o efeito ou o antes/depois animado. Toda previa respeita
  `?mov=0` e prefers-reduced-motion (quadro estatico equivalente) e usa curvas de Motion (nunca linear, exceto o giro
  continuo da ventoinha). Peca sem previa onde ha alteracao = REPROVA.
- A7 [OBRIGATORIO, rodada 4 em diante] SEM CHECKBOX NEM MARCAR/DESMARCAR: liga/desliga so com o interruptor aprovado
  (chave fisica); escolha entre opcoes so com seletor/dropdown proprio (lista desenhada, nunca nativa). Caixa de marcar,
  radio, botao-texto de alternar ou chip marcavel = REPROVA. Excecao: botoes de modo mutuamente exclusivos que
  funcionam como segmentos (Automatico/Maximo/Personalizado, abas) com marca geometrica de selecao.

- A8 [OBRIGATORIO, rodada 5 em diante] SEM VICIOS DE IA (catalogo `docs/branding/ANTI-IA-VICIOS.md`; scan sem achados).
  1. Antes de julgar, o designer roda `python -I tools/anti_ia_scan.py` e cola a saida na peca. Saida com qualquer achado = REPROVA (o revisor confere rodando, nao confia no texto colado).
  2. Vale o EQUIVALENTE FUNCIONAL: o que produz o mesmo efeito visual de um vicio proibido tambem reprova (quadradinho com contorno = caixa de marcar; barra de 3 px em pseudo-elemento = barra lateral; `calc` que anula ou fraciona token = valor solto; dingbat = emoji).
  3. Contornar um vicio proibido por rotacao, tamanho ou cor de 1 elemento (por exemplo, cartoes de mesmo tamanho com topos inclinados diferentes) NAO descaracteriza o vicio.
  4. O revisor responde P1 a P14 abaixo olhando a captura. Qualquer "SIM" nas perguntas P1 a P11 reprova; P12 a P14 reprovam se a resposta for "NAO".
  5. Nao se aceita a justificativa "a rubrica nao cita": o catalogo e parte da rubrica.

### Perguntas P1 a P14 (A8)

Responda cada uma olhando a captura (1280 de largura) e o scan colado.

1. P1. Ha tres ou mais blocos lado a lado com o mesmo tamanho e a mesma estrutura (titulo, texto, rodape), mesmo que o topo, a cor ou o icone varie? (LAY-01)
2. P2. Algum bloco, linha ou item tem uma barra colorida de 2 a 4 px so em um lado, inclusive o item ativo do menu? (LAY-07)
3. P3. Algum controle parece caixa de marcar ou radio: quadradinho ou circulinho com contorno ao lado de texto, ou marca preenchida/vazia que alterna? (A7, NAT-03)
4. P4. Os icones da barra de navegacao ou de acoes (casa, grafico, sol, bateria, lapis, lixeira, seta, engrenagem) poderiam ter sido tirados de uma biblioteca de icones? (ICO-02)
5. P5. Ha emoji, dingbat (triangulo, rombo, seta, visto, estrela) ou simbolo Unicode fazendo papel de icone? (ICO-01, ICO-05)
6. P6. Algum numero tem so zeros e cincos, e todos os valores da tela terminam em 0 ou 5 (4.200, 3.850, 100, 50), ou aparece percentual, ganho, nota, pontuacao ou contagem de "problemas" sem escrever que e leitura? (DAD-01, DAD-03, OTI-04)
7. P7. Ha indicador de progresso, trilho de blocos ou medidor desenhado sem valor associado (blocos cinza vazios, "sem medicao" dentro de barra)? (GRA-03)
8. P8. Ha brilho, halo, sombra difusa, vidro fosco ou degrade em algo que nao e um LED ligado, e ha mais de um brilho por controle? (COR-02, COR-03, COR-05)
9. P9. Tirando a cor forte e o logotipo, a tela poderia ser um painel administrativo qualquer (barra lateral + cabecalho + cartoes)? (LAY-11, A2)
10. P10. Mais de 70 % dos textos estao centralizados, ou a peca e um bloco central sobre fundo vazio (splash, hero)? (LAY-03)
11. P11. O mesmo enfeite (cantoneira, chanfro, hachura, filete) aparece em mais de cinco elementos da mesma tela, sem que cada um tenha funcao distinta? (LAY-10, GAM-03)
12. P12. Existe um elemento dominante (maior que os demais em pelo menos 2x de area ou de corpo de fonte) e e ele a leitura principal da tarefa? (LAY-05)
13. P13. Cada texto de alerta ou erro diz o motivo medido e o proximo passo em tom seco, sem palavras de medo (ameaca, risco critico, instavel como titulo, escudo)? (OTI-05, TXT-03)
14. P14. Cada estado vivo mostrado (lendo, recusado, bloqueado, indisponivel, vazio) aparece na captura ou em captura anexa com texto proprio, e a legenda de exemplo ("Peca de especificacao...") esta fora da janela? (EST-01, F7)

Formato da linha A8 na tabela do revisor: Linha na tabela: `A8 | PASSA/REPROVA | scan: N achados (IDs) ; P1..P14: respostas SIM/NAO com regiao`. Se REPROVA, a lista de correcoes cita o ID do catalogo (por exemplo LAY-07) e o arquivo:linha dado pelo scan.

## B. Aprovado e nao muda

- B1 [OBRIGATORIO] Paleta: carvao #121110, papel #ECE6DA, cinza quente #9C9588, Brasa #F2542D
  (PredatorForge), Latao #E8B931 (FrameForge). Uma cor forte por produto. Cores de estado
  (--ok, --warn, --danger, --info de tokens.css) so em estado. Nenhuma outra cor inventada;
  excecao: amostras de cor do teclado RGB, que sao dado.
- B2 [OBRIGATORIO] Fonte: Chakra Petch local (pasta fonts/), em tudo. Nenhuma fonte de rede,
  nenhum CDN, nenhuma fonte do sistema visivel.
- B3 [OBRIGATORIO] Marca: a porca hexagonal com ventoinha, com a geometria do arquivo
  assets/marca-predatorforge-aprovada.svg.
- B4 Cantos chanfrados (corte a 45 graus, superior esquerdo e inferior direito) sao a assinatura
  de forma. Raios pequenos nos outros cantos.
- B5 [OBRIGATORIO] Todo valor de cor, espaco, raio, chanfro, traco e tempo vem de tokens.css.
  Valor solto no HTML = REPROVA (excecao: coordenadas de SVG e amostras RGB).

## C. Vicios proibidos (qualquer um = REPROVA) [OBRIGATORIO]

- C1 Emoji ou dingbat como icone.
- C2 Cartoes identicos em grade uniforme (mesmo tamanho, mesma estrutura, repetidos).
- C3 Pilula deslizante estilo iOS em qualquer lugar.
- C4 Degrade roxo/azul; degrade decorativo de qualquer cor em fundo, botao ou texto.
- C5 Vidro fosco (backdrop-filter), transparencia decorativa.
- C6 Icone generico de biblioteca (Lucide, Feather, Heroicons, Material) ou icone em quadradinho
  tingido.
- C7 Sombra difusa em repouso. Permitido: --shadow-float so em menu/tooltip/dialogo; --glow-live
  so em indicador de coisa viva e ligada (no maximo um por controle).
- C8 Texto de preenchimento, texto de marketing, numero inventado. Numero sem medicao real aparece
  como "sem medicao" ou "--".
- C9 Tudo centralizado. Tela de trabalho alinha a esquerda com hierarquia assimetrica.
- C10 Controle nativo do navegador ou do Windows visivel: select, checkbox, radio, range, barra
  de rolagem, tooltip por atributo title, anel de foco azul, alert/confirm.
- C11 Rotulo minusculo em caixa alta espacada acima de TODO bloco. Maximo: um rotulo tecnico por
  painel, e so quando rotula um valor.
- C12 Barra colorida grossa so no lado esquerdo de aviso, cartao ou linha.
- C13 Travessao longo no texto. Aspas, acentos e cedilha errados ou faltando; "?" no lugar de
  letra.
- C14 Todo painel com o mesmo enfeite.
- C15 Brilho neon generalizado, linhas de varredura, efeito de falha (glitch).

## D. Requisitos funcionais por peca [OBRIGATORIO onde a peca se aplica]

Interruptor: estados desligado, ligado, sob o cursor, foco, pressionado, desabilitado, aguardando
confirmacao, recusado com motivo, bloqueado com motivo. Ligado e desligado distinguiveis numa
captura em tons de cinza (posicao/relevo + marca I/O ou palavra), nao so por cor. Mostrado tambem
em tamanho real dentro de uma lista de seis linhas de ajustes.

Demais componentes: botao, slider, seletor (lista propria), abas/navegacao, campo, tooltip, barra
de titulo propria (minimizar, maximizar, fechar desenhados), barra de rolagem propria,
mostrador, aviso/erro, estado vazio. Cada um com repouso, cursor, foco, pressionado, desabilitado e,
quando faz sentido, erro e carregando. Tabela de medidas em px ao lado.

Perfis de ventoinha (PredatorForge): perfis Silencioso, Equilibrado, Performance, Turbo, Eco (so
na bateria) e Personalizado; ativo evidente; numeros reais (Performance mediu 100 C, Equilibrado
85 C neste notebook; os outros "sem medicao"). Modo da ventoinha Automatico / Maximo /
Personalizado. Editor de curva com CPU e GPU, eixo de temperatura (C) e de rotacao (%), pontos
arrastaveis, marcador ao vivo de temperatura e rpm, zona abaixo de 25 % hachurada e bloqueada com
a explicacao, linha de 90 C de protecao termica. Telemetria com a ventoinha da marca girando
conforme o rpm. Perfis salvos do usuario (salvar, renomear, apagar, aplicar). Estados: lendo,
indisponivel (firmware ausente, modo monitor), recusado pelo firmware, protecao termica ativa.

Painel: temperatura e carga de CPU e GPU, rpm das duas ventoinhas, perfil ativo, historico.
Iluminacao: teclado de 4 zonas desenhado como teclado, ao vivo; cor por zona; efeitos do teclado
(fixo, respirar, neon, onda, shifting, zoom) e efeitos do aplicativo em grupos (Animados,
Natureza, Musica, Digitacao, Seus); brilho, velocidade, direcao, segunda cor, cor automatica.
Sistema: ajustes liga/desliga com o interruptor, cada um com o estado lido; itens so de leitura
(modo de GPU, logo de boot) visiveis e bloqueados com motivo.
Entrada: marca, nome, modelo detectado, progresso real das etapas de inicializacao.
Icone: SVG mestre + como fica em 16, 32, 48 e 256 px; em 16 px a silhueta continua legivel.

FrameForge: Inicio/perfil da maquina; Modulos com o interruptor e "pulado nesta maquina" com
motivo; Execucao com progresso por item; Historico com desfazer por item e itens sem volta
marcados; Desempenho; perfil por aplicativo; entrada; icone/favicon. Mesma familia visual do
PredatorForge, cor forte Latao.

## E. Acessibilidade e layout [OBRIGATORIO]

- E1 Contraste AA: texto 4.5:1; texto grande e contorno de controle 3:1.
- E2 Foco visivel em todo controle (anel duplo de tokens.css).
- E3 Alvo de clique minimo 24x24 px.
- E4 prefers-reduced-motion: nada gira nem desliza; estado continua legivel.
- E5 Sem sobreposicao, corte ou rolagem horizontal em 1024, 1280 e 1440 de largura, inclusive
  com texto longo. Olhe as capturas das tres larguras e a de texto longo.
- E6 Texto em portugues do Brasil, frases curtas, acentuacao correta.
- E7 Estado nunca comunicado so por cor.

## F. Esclarecimentos da direcao (rodada 2, 22/11; valem para todas as pecas, nao afrouxam criterio)

- F1 Tokens: o diretor acrescentou a `tokens.css` os valores que as pecas estavam pedindo:
  `--d-wait` (900 ms), `--d-sim` (1200 ms), `--spin-min`/`--spin-max` (250/2000 ms), `--w-mark`,
  `--w-hatch`, `--stage` (#000), `--proof-mid` (#2B2B2B), `--proof-light` (#F3F3F3). Os tres
  ultimos so podem aparecer em palco de captura e fundo de prova de icone. Valor solto fora disso
  continua reprovando em B5.
- F2 Peca estatica nao prova hardware: "modelo detectado" e "progresso real" de uma tela de
  entrada se atendem quando (a) todo dado de exemplo vem de UM objeto `DADOS_EXEMPLO` no topo do
  script, rotulado como exemplo, (b) cada etapa e movida por uma funcao `aoEvento(etapa, resultado)`
  documentada como o ponto onde o aplicativo injeta o evento real, e (c) nenhum temporizador conclui
  etapa sozinho no uso normal. A URL `?estado=` e so ferramenta de captura. Nao reprovar por o HTML
  nao ler o hardware.
- F3 A2 (gamer marcante) em componente avalia o componente: chanfro, marca tecnica I/O, indicador
  luminoso e hachura de bloqueio contam, desde que visiveis em tamanho real.
- F4 Estados de simulacao: texto de demonstracao deve ser plausivel (nomes e descricoes longas
  reais de ajustes), nunca "teste", "lorem" ou repeticao; confirmacao simulada deve dizer "simulado".
- F5 Marca: a geometria aprovada vale em TODOS os tamanhos, escalada de forma uniforme. Nao ha
  "corte pequeno" redesenhado; legibilidade em 16 px se resolve com margem, fundo e contraste.
- F6 Componentes em tela: o criterio D de componente (todos os estados, tabela de medidas) e provado
  na FOLHA do componente (`rascunhos/c-*.html`, `rascunhos/interruptor.html`). Numa tela, revise so a
  APLICACAO do componente (uso correto, estados que a tela precisa mostrar, foco sem recorte). Nao
  reprovar uma tela por faltar tabela de medidas ou folha de estados de componente.
- F7 Dados de exemplo: a peca pode ter leituras de exemplo e oscilacao simulada, desde que fiquem num
  objeto `DADOS_EXEMPLO` e que haja, FORA da janela do programa, uma linha de especificacao dizendo
  "Peca de especificacao: leituras de exemplo; o aplicativo injeta as leituras reais." Isso atende C8.
- F8 Lamina de perfil: a inclinacao do topo e a posicao do grafismo podem variar entre perfis (e o
  que da identidade); todas mantem os dois chanfros de assinatura (superior esquerdo e inferior direito).
- F9 Contraste de controle desabilitado: nao e exigido 3:1 em controle desabilitado (WCAG isenta),
  mas o texto precisa continuar legivel (4.5:1 se carregar informacao, ex. o motivo do bloqueio).
- F10 (rodada 5, direcao) Laminas de perfil: as seis laminas sao a apresentacao dos perfis (identidade, medicao, grafismo) e funcionam como segmentos mutuamente exclusivos com marca geometrica de selecao, como Automatico/Maximo/Personalizado; para cumprir A7 a escolha TAMBEM existe no seletor proprio (lista desenhada, role=listbox) sincronizado com as laminas. Nao reprovar por as laminas serem clicaveis.
- F11 (rodada 5, direcao) Peca de especificacao: o revisor avalia desenho, estados e a logica de demonstracao que o desenho precisa provar. Nao exigir implementacao de firmware; mas a demonstracao nao pode se contradizer (motivo x tentativa, estado x leitura).
- A6b (adequacao de marca, ADEQUACAO-DESIGN.md) Previa: rotulo "Previa" visivel (nao so cor), desenhada pelo app e nunca apresentada como leitura do hardware, ocorre ANTES do clique que leva o interruptor a AGUARDANDO e nunca o substitui; depois de aplicar vira "o firmware leu <rpm>" (ventoinha) ou "o firmware nao informa o efeito ativo" (teclado). Equivalente estatico em ?mov=0.
- A9 Nenhum texto afirma ganho, melhora ou percentual sem leitura; use "sem medicao".
- C16 Estrela de favorito ou chip-filtro com visto = REPROVA (A7).
- D FrameForge: selo "Desfaz" ou "Sem volta" (hachurado) visivel antes de aplicar em Modulos; "Previsto" separado de "Medido" em Execucao e Historico; antes e depois lado a lado no Historico. Nota B1: no FrameForge --latao e --warn tem o mesmo hex; chave ligada e aguardando se distinguem por forma e texto (E7); nao mudar a paleta sem OK do dono.
- A10 [OBRIGATORIO, rodada 6 em diante] ANIMACAO SEM SALTO SECO: tudo que muda de valor, estado ou visibilidade (interruptor com curso e retorno, dropdown abrindo e FECHANDO, abas e troca de tela com entrada e saida, sliders, curva morfando entre perfis, marca girando com aceleracao e desaceleracao, numeros que rolam, barras e mostradores, listas, toasts, entrada/splash, estados lendo/aplicando/ok/erro) usa o motor de movimento do HANDOFF (curvas e duracoes de tokens, entrada E saida). Salto seco = REPROVA. ?mov=0 e prefers-reduced-motion = equivalente estatico legivel.
- A11 [OBRIGATORIO, rodada 6 em diante] SEM ESTOURO EM 6 IDIOMAS: a peca e demonstrada com ?texto=longo e ?lang=pt|en|es|fr|de|zh (alemao/frances ate 40 % mais longos; chines com fonte CJK de fallback so para zh) em 1024/1280/1440 sem corte, sobreposicao nem rolagem horizontal. Fonte CJK: --font-cjk (Noto Sans SC OFL, empacotada; nao fonte de sistema); Chakra Petch continua nos demais idiomas.
- F12 Seletor de modelo/layout de teclado e seletor de idioma sao dropdowns desenhados (c-dropdown.html), nunca nativos.
