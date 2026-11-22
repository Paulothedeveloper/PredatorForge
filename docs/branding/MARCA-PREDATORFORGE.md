# Marca PredatorForge

Status: **decidido pelo diretor de marca, sem revisor separado nem OK do dono.** Fase 1 da matriz.
Dono da fase: `ecc:brand-discovery`, usada como roteiro de módulos (propósito, posicionamento,
público, arquétipo, voz, narrativa), **sem entrevista**: o dono está ausente. Toda resposta abaixo é
**derivada** (do brief do dono, do Estado do projeto, de `REFERENCIAS-GAMER.md` e de
`PESQUISA-CONCORRENTES.md`), não elicitada. O que só o dono pode responder está em
`MARCAS-DECISOES.md`.

Limites herdados da rubrica e que esta marca respeita: paleta (carvão, papel, cinza quente,
Brasa), Chakra Petch e a marca da porca com ventoinha são **travados** (B1 a B3). Se algo abaixo
sugere mexer neles, vira pergunta, não decisão.

## 1. Veredito franco sobre a identidade atual: ela vende o produto?

**Metade.** Separando o que é padrão do gênero do que é próprio:

| Elemento | Próprio ou padrão do gênero | Evidência | Efeito na venda |
|---|---|---|---|
| Chanfro em dois cantos, hachura, hexágono | **Padrão do gênero.** O próprio PredatorSense usa painel com canto cortado, hachura na borda, botão chanfrado e rádio hexagonal; o Armoury Crate usa cabeçalho hachurado com canto cortado | `REFERENCIAS-GAMER.md` seções 1 e 2 (visto) | Diz "pele de Predator", não "marca própria". Não diferencia sozinho |
| Fundo escuro com uma cor forte | **Padrão do gênero** (Synapse e FanControl) | `REFERENCIAS-GAMER.md` seções 6 e 8 (visto) | Neutro |
| Carvão quente e papel `#ECE6DA` em vez de preto frio e branco | **Próprio** na paisagem vista (o gênero usa preto neutro, cinzas frios, RGB) | Seções 1 a 8, nenhuma usa papel quente | Dá tom de instrumento, não de vitrine |
| Chakra Petch | Fonte livre (OFL): qualquer produto pode usá-la. Não é própria; vira própria pelo uso (números tabulares grandes, escala, caixa alta só em título de tela) | `fonts/ChakraPetch-OFL.txt` | Neutro; a identidade vem do uso |
| Porca hexagonal com ventoinha de três pás | **Própria e funcional** (a pá gira com o rpm real) | `assets/marca-predatorforge-aprovada.svg` | Forte, mas só lê como "ventoinha" quando gira ou em tamanho grande |
| Brasa `#F2542D` | Cor forte de uma família (laranja) que a SteelSeries também usa em ícones (inferido) | PESQUISA, tabela A | Risco baixo se a Brasa nunca for fundo grande |
| Chave física I/O | **Própria** (o gênero usa pílula ou grade de ícones: Synapse, Fan Control, Armoury Crate) | Seções 1, 6 e 8 | Forte: é o que o dono pediu |
| Zona de perigo hachurada no gráfico, ponto ao vivo na curva | **Própria**: a coleta registra que nenhum produto visto desenha zona de perigo no gráfico | `REFERENCIAS-GAMER.md` Lacunas | Forte |
| Promessa, voz, nome, história | **Não existem.** A identidade atual é uma pele de interface | `BRIEF-GERAL.md` e `DESIGN-SYSTEM.md` só tratam de forma | **É aqui que ela não vende** |

Conclusão: a pele é sólida e mais sóbria que a do gênero. O que falta para "vender" não é mais
chanfro nem mais cor: é **uma ideia dita em voz alta** (o que o produto promete), **uma voz** e
**duas ou três coisas próprias que o produto faz diante do usuário** (a ventoinha que gira, a
prévia animada de cada mudança, a recusa honesta). Isso é o que esta página define.

## 2. Concorrentes que mais pesaram e a brecha

Peso maior: **PredatorSense** (o que o usuário já tem e o que está sendo substituído; criticado
como "confuso, enrolado e sobrecarregado" e por esconder a troca de GPU), **Armoury Crate**
(central que virou loja, com cerca de 4 GB contra cerca de 5 MB do G-Helper segundo o Notebookcheck),
**FanControl** e **G-Helper** (provam que há público que troca a central do fabricante por
leveza e controle: "Lean. Bloat-free. Deeply customizable."), **iCUE e SteelSeries GG** (o oposto
que queremos evitar: RGB como produto, voz de torcida).

**Brecha:** os alternativos têm honestidade e leveza, mas parecem utilitários; os do fabricante
têm presença, mas são vitrine. Ninguém une **honestidade de instrumento** com **presença de
produto gamer**. É esse o lugar do PredatorForge.

## 3. Estratégia (derivada, não elicitada)

- **Propósito.** Devolver ao dono do notebook o comando sobre o calor, o ruído e a luz da máquina,
  com a certeza de que o firmware aceitou.
- **Público.** Dono de notebook Acer Predator ou Nitro (nasceu no PHN16-72), que joga e edita
  vídeo, abre o programa de madrugada, com as ventoinhas audíveis, para segurar a temperatura ou
  mudar a luz e fechar. Conhece o PredatorSense e se cansou dele. Não é overclocker de bancada.
- **Posicionamento (modelo "Obviously Awesome").** Para quem tem um notebook Acer Predator ou
  Nitro e quer controlar ventoinha, calor e luz sem uma central de loja e pontos, o PredatorForge
  é o **painel de instrumentos da máquina**: mostra o que ela está fazendo, só afirma o que
  mediu e diz quando o firmware recusa. Diferente da central do fabricante, não vende nada.
  Diferente de FanControl e G-Helper, é feito para este aparelho e tem presença.
- **Arquétipo.** **Herói** (domínio sob pressão) como primário, **Sábio** (precisão, prova)
  como secundário. Em linguagem de oficina: o **mecânico de pista**, que fala pouco, lê o
  instrumento e acerta. Não é o torcedor (SteelSeries) nem o mago de luzes (iCUE).
- **Promessa.** "Você manda no calor da sua máquina. Ela mostra o que faz e só diz o que mediu."
- **Prova da promessa (já existe no produto, sem inventar):** leitura de volta do firmware antes de
  assentar a chave (estado AGUARDANDO), recusa com motivo, proteção térmica desenhada no gráfico,
  "sem medição" quando não há leitura, modo monitor quando falta firmware.
- **Não prometer o que ainda não foi medido:** leveza, "menos ruído" e "mais FPS" ficam fora da
  comunicação até haver medição (ver pergunta 7 em `MARCAS-DECISOES.md`).

## 4. Nome, descritor e slogan

- **Nome:** PredatorForge. **Atenção:** contém a marca "Predator" da Acer. Enquanto o programa for
  de uso pessoal e gratuito, mantém-se; antes de qualquer distribuição pública é preciso decidir
  (pergunta 1). Não é parecer jurídico.
- **Casa:** "Forge" é o sobrenome da família (PredatorForge, FrameForge). Ver seção 9.
- **Descritor:** "Controle de ventoinha, luz e teclado para notebook Acer Predator." Descreve sem
  adjetivo.
- **Slogan escolhido:** **"Calor sob comando."** Curto, diz o benefício, combina com a Brasa e o
  verbo é de comando. Alternativas descartadas: "Sua ventoinha, suas regras" (soa a
  personalização, não a precisão); "Segura o calor. Segura o jogo." (promete resultado em jogo,
  não medido).

## 5. Voz

**Princípios:** frase curta; número primeiro; verbo no imperativo ou na voz do instrumento
("Lendo o firmware."); diz o limite antes de ser perguntado; nunca comemora.

**Frases-modelo** (nenhuma carrega número de desempenho; os limites 25 % e 90 °C são as regras de
segurança já definidas na rubrica):

| Situação | Texto |
|---|---|
| Título de tela | VENTOINHAS |
| Botão principal | Aplicar perfil |
| Esperando o firmware | Conferindo com o firmware. |
| Perfil sem leitura | Sem medição neste perfil. |
| Zona bloqueada no gráfico | Abaixo de 25 % a ventoinha não obedece. Zona bloqueada por segurança. |
| Proteção térmica | A 90 °C a proteção leva as ventoinhas ao máximo. |
| Recusa do firmware | O firmware recusou a mudança. O perfil continua Equilibrado. |
| Sem firmware | Firmware não encontrado. O programa abre em modo monitor: só leitura. |
| Item só de leitura | Só leitura neste modelo. |
| Prévia (ver seção 8) | Prévia. Nada foi enviado ao teclado. |
| Depois de aplicar luz | Enviado. O firmware não informa o efeito ativo; esta tela mostra o que você pediu. |
| Entrada | Lendo o firmware. |
| Loja, nota, promoção | (não existe; ver seção 6) |

**Proibido na voz:** exclamação; "épico", "insano", "turbine", "desbloqueie o poder"; promessa
de ganho sem leitura; "gamer" como adjetivo de si mesmo; travessão; emoji.

## 6. O que o PredatorForge NUNCA é

1. Loja, vitrine de jogos, programa de pontos, rede social ou clipador (é o que o Armoury Crate e
   o SteelSeries GG viraram).
2. Espetáculo de RGB: a luz é um controle com prévia, não o produto.
3. "Booster" mágico: não promete FPS, não "turbina" nada.
4. Painel administrativo de cartões iguais (A3, C2).
5. Neon, glitch, linhas de varredura, som alto de entrada (a crítica ao PredatorSense cita som
   alto na inicialização).
6. Um programa que afirma o que não leu: sem medição escreve "sem medição".
7. Um programa que esconde ajuste de hardware atrás de link de texto.
8. Um programa com conta, login, anúncio ou telemetria de marketing.

## 7. Linha estética escolhida

**Industrial de instrumento: agressivo pela precisão, não pelo neon.** Painel de cabine: carvão,
papel, uma só cor de comando, números grandes tabulares, régua e escala, chave física, zona de
perigo. É o que o design v2 já faz; esta marca **confirma a direção e a escora no mercado**,
em vez de trocá-la.

| Linha | Veredito | Motivo (com fonte) |
|---|---|---|
| Agressivo (neon, falha, linhas de varredura) | **Rejeitada** | É o território dos fabricantes (PredatorSense, Armoury Crate, iCUE, SteelSeries), onde o produto perde por escala de marca; já proibida em C15; o público do PredatorForge quer sair desse território |
| Minimalista | **Rejeitada como linha principal** | É o território de FanControl e G-Helper (honestos, mas "utilitário"); o dono pediu "marcante" e "mais agressiva e mais gamer". Fica só como regra de contenção: pouca cor, muito espaço entre zonas |
| Pixel | **Rejeitada** | Sem ligação com controle térmico; infantiliza uma ferramenta que mexe em ventoinha; a coleta de tendência (Parte C da pesquisa) não traz base para ela |
| Industrial de instrumento | **Escolhida** | Une presença (escala, números, mostrador, chave) com a honestidade dos alternativos (leitura, recusa, "sem medição"). Ocupa a brecha da seção 2 |
| Estilo próprio (sem referência) | Não aplicável | A regra do Manual é nunca criar do gosto próprio; o "próprio" aqui nasce da combinação: ventoinha viva + chave I/O + zona de perigo + prévia + voz |

**Como a agressividade aparece sem neon** (e é a única parte que pode mudar o design):
escala (número-herói e mostrador dominantes), ângulo (chanfro de dois cantos, e a peça **ativa
muda de forma**, não só de cor), movimento rígido e rápido (metal, sem quique), contraste alto
em papel sobre carvão e **uma régua de calor em degraus** (proposta: os segmentos do mostrador
passam, em degraus e sem degradê, por `--info`, `--warn`, `--accent`, `--danger` conforme a
temperatura; reaproveita tokens existentes, ver `ADEQUACAO-DESIGN.md`).

## 8. Regras de marca derivadas (entram na linguagem do produto)

1. **O produto mostra o que faz (prévia animada).** Toda mudança de configuração tem prévia
   animada antes de aplicar: luz do teclado ao vivo, ventoinha e curva com rpm. Honestidade
   exigida: (a) a prévia é **desenhada pelo aplicativo**, rotulada "Prévia"; (b) tem equivalente
   estático (`?mov=0`, reduzir movimento); (c) depois de aplicar, o texto muda para o que o
   firmware **leu de volta** (ventoinha, rpm) ou diz que o firmware não informa (efeito do
   teclado); (d) a prévia ocorre **antes** do clique que leva ao estado AGUARDANDO do
   interruptor aprovado, nunca no lugar dele.
2. **Controles.** Só **interruptor (chave física I/O)** e **seletor desenhado** (lista própria).
   **Proibido** caixa de marcar e botão de marcar/desmarcar, inclusive estrela de favorito e
   chip-filtro com visto. Leitura desta marca: blocos de perfil, segmentado Automático / Máximo /
   Personalizado e abas são **seleção exclusiva desenhada** (grupo de rádio, `role="radiogroup"`),
   contam como seletor desenhado e **não mudam**; o selecionado é marcado por forma e preenchimento,
   nunca por visto. Pergunta 4 confirma com o dono.
3. **Honestidade antes de estética.** "Sem medição", "só leitura", recusa com motivo e proteção
   térmica desenhada são parte da marca, não mensagem de erro.
4. **Entrada curta, silenciosa, desligável**, construída sobre a marca aprovada: a ventoinha
   assenta na posição da marca; sem som.
5. **Cor forte (Brasa) só para estado ativo, chave ligada, valor vivo e alerta.** Nunca fundo
   grande, para não virar o laranja de outra marca.

## 9. Parte da casa Forge

Mesma casa que o FrameForge: carvão quente, papel, cinza quente, Chakra Petch, chanfro em dois
cantos, números tabulares, interruptor I/O, hachura de bloqueio, movimento rígido, voz de
instrumento. **O que separa os dois:** PredatorForge é o **calor** (Brasa), denso, com um
instrumento dominante que gira e uma voz de comando; o FrameForge é a **medida** (Latão), calmo,
com a comparação antes e depois como protagonista e uma voz de laudo. Ver `MARCA-FRAMEFORGE.md`.

## 10. Lacunas desta página

- Nada foi medido sobre peso e consumo do PredatorForge; por isso nenhuma frase de leveza.
- Pesquisa de tendência sem base primária (Grok indisponível); linha escolhida pela brecha de
  posicionamento, não por moda.
- Arquétipo, promessa e slogan são proposta do diretor; o dono não foi entrevistado.
