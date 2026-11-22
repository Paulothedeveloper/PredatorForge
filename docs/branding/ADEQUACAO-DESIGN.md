# Adequação do design v2 à marca decidida

Para o agente de design (dono de `docs/ui-codex/`). O diretor de marca escreve só em
`docs/branding/`; **nada em `docs/ui-codex/` foi tocado**. Base: `MARCAS-DECISOES.md`,
`MARCA-PREDATORFORGE.md`, `MARCA-FRAMEFORGE.md`. Status das decisões: decididas pelo diretor,
sem revisor separado nem OK do dono; as perguntas 1, 2, 4, 6 e 7 de `MARCAS-DECISOES.md` seguem
com o padrão adotado.

## 0. Resumo executivo

1. **A forma não muda.** Paleta, Chakra Petch, marca da porca, chanfro, interruptor aprovado,
   ícone e entrada do PredatorForge **ficam como estão**. Nenhuma peça aprovada reabre.
2. **A marca muda o conteúdo e o comportamento**, em quatro frentes:
   a. **Voz dos textos** (tabelas de frases em cada `MARCA-*.md`).
   b. **Prévia animada** de toda alteração de configuração (regra do dono), rotulada "Prévia".
   c. **Controles**: só interruptor e seletor desenhado; sem caixa de marcar nem botão
      marcar/desmarcar (regra do dono).
   d. **FrameForge ganha identidade de comportamento própria**: calmo, comparativo, com selo de
      reversibilidade e "Previsto" separado de "Medido".
3. **Dois pedidos de token e um risco** (seção 2).
4. **O FrameForge real ainda está na identidade antiga** (Play Red, Poppins, migalha
   "FrameForge / diagnóstico"): ver seção 5.

O interruptor e o seletor **não mudam de forma** em nenhum dos dois produtos: a linha estética
escolhida (industrial de instrumento no PF; minimalismo de laudo no FF) usa os mesmos componentes
com densidade diferente.

## 1. Por arquivo de `docs/ui-codex/v2/`

Legenda: **Mantém** = nada a fazer. **Muda** = ação. **Doc** = só texto de especificação.

### Documentos

| Arquivo | Mantém | Muda |
|---|---|---|
| `BRIEF-GERAL.md` | Cena, regras de arquivo 1 a 4 e 6 a 10, superfícies, chanfro, cantoneira, telemetria, mostrador, zona bloqueada, tipografia, movimento base | **Doc.** (a) Abrir com uma seção "Marca": promessa, slogan e voz de cada produto (copiar a tabela de frases). (b) Regra 5: acrescentar `?estado=previa` e a convenção "Prévia" (rótulo) para toda peça que altera configuração. (c) Nova regra de controles: só interruptor e seletor desenhado; proibidos caixa de marcar e botão marcar/desmarcar, inclusive estrela de favorito e chip-filtro com visto. (d) "Linguagem visual" passa a ter duas colunas: PredatorForge (denso, instrumento dominante que gira, voz de comando) e FrameForge (calmo: mais respiro entre zonas, números de antes e depois grandes, voz de laudo). Hoje o brief trata os dois como iguais salvo a cor |
| `DESIGN-SYSTEM.md` | Seções 1 a 4 (brief, tokens, forma, tipografia) e 7 | **Doc.** §3 Forma: acrescentar a régua de calor (degraus, sem degradê) e o selo de reversibilidade do FF (hachura = "Sem volta"). §5 Movimento: nova linha **Prévia** (ver seção 3 abaixo). §6 Proibido: acrescentar 16 "caixa de marcar ou botão marcar/desmarcar em qualquer forma (estrela, chip com visto)"; 17 "ganho, melhora ou percentual afirmados sem leitura" ; 18 "selecionado marcado só por visto". Corrigir o item 5 para citar os dois proibidos juntos |
| `RUBRICA-APROVACAO.md` | A1 a A5, B, C, E | **Doc., para o revisor.** Acrescentar: **A6 [OBRIGATÓRIO, peças que alteram configuração]** prévia animada rotulada "Prévia", com equivalente estático em `?mov=0`, anterior ao clique do interruptor e sem substituí-lo. **A7 [OBRIGATÓRIO]** controles: só interruptor e seletor desenhado; seleção exclusiva (bloco de perfil, segmentado, aba) marcada por forma e preenchimento, nunca por visto. **A8 [OBRIGATÓRIO]** nenhum texto afirma ganho sem leitura; usar "sem medição". **C16** estrela ou chip-filtro com visto. **D, FrameForge:** itens "Antes e depois" e "Sem volta" visíveis antes de aplicar. **B1:** nota de que o Latão e `--warn` são o mesmo valor no FF (ver 2.3) |
| `HANDOFF-PREDATORFORGE.md` | Tabela de status e o contrato do interruptor | **Doc.** No contrato do interruptor, acrescentar: "A prévia (se houver) ocorre **antes** do clique; o clique leva a AGUARDANDO; a prévia nunca vira estado do interruptor". Na linha Perfis de ventoinha: prévia da curva com rpm. Na Iluminação: prévia no teclado desenhado. Acrescentar a régua de calor ao mostrador |
| `HANDOFF-FRAMEFORGE.md` | Tabela de status | **Doc.** Em "Modulos": selo "Desfaz" ou "Sem volta" hachurado, prévia antes/depois. Em "Execucao" e "Historico": rótulos "Previsto" e "Medido". Em "Entrada": descritor atualizado |

### Tokens e ativos

| Arquivo | Mantém | Muda |
|---|---|---|
| `tokens.css` | **Tudo.** Nenhuma cor nova | Dois pedidos (seção 2). Nenhum token existente muda |
| `assets/marca-predatorforge-aprovada.svg`, `pf-icone-*.svg` | **Tudo** (B3, F5) | Nada |
| `assets/ff-icone-*.svg` | Quadro chanfrado com o F em Latão | Nada. Fica registrado que o "F com rastros de velocidade" da identidade antiga **é abandonado** (promete velocidade) |
| `fonts/`, `gerar-icones.mjs` | Tudo | Nada |
| `aprovacoes/`, `capturas/` | Histórico | Nada. As capturas de peças que receberem prévia devem ser refeitas na rodada em que a mudança entrar |

### Rascunhos (`rascunhos/`)

| Arquivo | Status hoje | Mantém | Muda |
|---|---|---|---|
| `interruptor.html`, `interruptor-variantes.html` | APROVADA | Forma, estados, medidas, movimento | **Nada na forma.** Se a folha tiver a lista de seis linhas de ajustes, conferir que os textos seguem a voz (frases curtas, "Só leitura neste modelo"). Não reabrir a aprovação por texto de exemplo |
| `pf-icone.html`, `pf-entrada.html` | APROVADAS | Marca, ícone, etapas por `aoEvento` | **Nada.** Opcional na próxima rodada (pergunta 3): linha pequena "da casa Forge" na entrada. Sem slogan e sem som na entrada |
| `pf-ventoinhas.html` | em revisão (rodada 3) | Perfis com identidade própria, modos, curva, zona de 25 %, linha de 90 C, seletores com marcador (a rodada 2 já pediu marcador nos três modos, o que está alinhado com A7) | **Depois de fechar a rodada atual**, sem acrescentar escopo a ela: (1) prévia da curva enquanto os pontos são arrastados, com a ventoinha da marca girando ao rpm simulado e rótulo "Prévia"; ao Aplicar, o texto passa a "o firmware leu `<rpm>`". (2) régua de calor no mostrador, em degraus (ver 2.1). (3) textos conforme a tabela de voz: "Sem medição neste perfil.", "Abaixo de 25 % a ventoinha não obedece. Zona bloqueada por segurança.", "O firmware recusou a mudança. O perfil continua Equilibrado." (4) confirmar que nenhum perfil salvo tem estrela ou visto |
| `c-botao.html`, `c-campo.html`, `c-janela.html`, `c-slider.html` | em desenho | Estados e medidas | Nada de marca. `c-janela`: título da barra pode trazer o nome e o descritor |
| `c-seletor.html` | em desenho | Lista própria | **Confirmar três variantes de seleção exclusiva, todas sem visto:** lista suspensa desenhada, segmentado e bloco de perfil; o selecionado se distingue por forma, preenchimento e `aria-checked` ou `aria-selected`. Esta folha é o lugar onde A7 é provada |
| `c-mostrador.html` | em desenho | Arco segmentado com folga de 2° e marca de limite | Acrescentar a variante **régua de calor** (2.1) e o estado "sem medição" (traço "--", sem degrau aceso) |
| `c-aviso.html` | em desenho | Avisos sem barra colorida à esquerda | Conferir a voz: aviso de recusa, de proteção térmica e de "só leitura" com os textos das tabelas de voz |
| `ff-inicio.html` | em desenho | Leitura da máquina, título sem migalha | Texto "Lendo a máquina. Nada será alterado nesta etapa." Calma: mais respiro entre zonas que no PF; sem instrumento girando |
| `ff-modulos.html` | em desenho | Interruptor por módulo, "pulado nesta máquina" com motivo, diálogo | (1) **Selo de reversibilidade** em todo módulo, visível **antes** de ligar: "Desfaz" ou, hachurado, "Sem volta". (2) **Prévia antes/depois** animada por módulo: o valor atual caminha para o novo, rótulo "Prévia", texto "Nada foi alterado", com `?mov=0`. (3) Garantir que nenhuma caixa de marcar exista (hoje só há `role="switch"`, o que está certo) |
| `ff-execucao.html` | em desenho | Progresso por item | Cada item termina em "Medido" (com valor, unidade e data) ou em "Sem medição". Nunca em ganho presumido |
| `ff-historico.html` | em desenho | Desfazer por item, itens sem volta marcados | Mostrar **antes e depois lado a lado** por item; "Sem volta" com a hachura do selo, igual ao de Módulos |
| `ff-entrada.html` | em desenho | Etapas reais por evento, aviso sem administrador | Descritor passa a "Otimizador de Windows para edição de vídeo e transmissão". Frase de entrada "Lendo a máquina." |
| `ff-icone.html` | em desenho | Ícone Latão | Nada |
| `componentes/`, `telas/` | pastas vazias hoje | n/a | Nada |

## 2. Pedidos de token e riscos

### 2.1 Régua de calor (PredatorForge), sem cor nova

Proposta: aliases em `tokens.css`, usando só valores que já existem:
`--heat-1: var(--info)`, `--heat-2: var(--warn)`, `--heat-3: var(--accent)`, `--heat-4: var(--danger)`.
Cada segmento do mostrador usa o degrau da faixa de temperatura **dele** (degraus fixos, sem
degradê). Os limites de faixa vêm do dado, não são inventados pela marca: a linha de 90 °C já
é regra da rubrica; as faixas intermediárias ficam como parâmetro do app. Sem leitura, nenhum
segmento aceso. Respeita B1 (nenhuma cor nova) e a regra "estado só com palavra ou forma
junto": o número e a marca de limite continuam ao lado do arco.

### 2.2 Movimento da prévia

Reaproveitar `--d-data` (400 ms) e `--e-std` para o valor caminhando, e `--d-sim` (1200 ms) como
período do laço da prévia. Se o designer preferir um token próprio, pedir `--d-previa`. Sem
nenhum token de cor.

### 2.3 Risco: Latão igual a `--warn` no FrameForge

`--latao` e `--warn` valem `#E8B931`. No FF, a chave **ligada** (face em `--accent`) e a chave
**aguardando** (face em `--warn`) ficam da mesma cor. Hoje se distinguem por forma e pelo texto
"conferindo" (E7, aprovado em rodada), então **não reprova**, mas é frágil. Padrão adotado:
manter. Se o revisor reprovar, redefinir `--warn` apenas em `[data-produto="frameforge"]`; isso
é mudança de paleta e depende do dono (pergunta 6). Não aplicar sem esse OK.

## 3. Prévia animada: especificação única (vale para os dois produtos)

| Aspecto | Regra |
|---|---|
| Rótulo | A palavra **Prévia** visível junto ao elemento animado; não pode depender de cor |
| Origem | Desenhada pelo aplicativo, nunca apresentada como leitura do hardware |
| Equivalente estático | `?mov=0` e `prefers-reduced-motion`: mostra o estado final da prévia congelado, com o mesmo rótulo e os mesmos números |
| Quando ocorre | Enquanto o usuário escolhe ou arrasta, **antes** do clique no interruptor ou em Aplicar. O clique leva a AGUARDANDO (aprovado). A prévia não substitui nem "acelera" a espera |
| Depois de aplicar | PF ventoinha: o texto passa a "o firmware leu `<rpm>`" (leitura real). PF teclado: "Enviado. O firmware não informa o efeito ativo; esta tela mostra o que você pediu." (limite conhecido do firmware). FF: "Medido" só com leitura feita na máquina |
| Laço | Período `--d-sim`; some ao sair do foco; para quando a janela não está visível |
| Teclado | Prévia no teclado **desenhado** tecla a tecla, nas quatro zonas; sem brilho extra (o único brilho é `--glow-live`) |
| Ventoinha | Marca girando com período `--fan-k / rpm`, limites `--spin-min` e `--spin-max`; linear (única exceção à regra de curvas) |
| FF antes/depois | Valor atual e valor novo lado a lado, com unidade; a seta caminha em `--d-data`; sem barra de "melhora" |

## 4. Controles: leitura adotada

- **Interruptor** (chave I/O aprovada): todo liga/desliga. Em módulos com várias opções, um
  interruptor por opção.
- **Seletor desenhado**: lista suspensa própria **e** seleção exclusiva desenhada (bloco de
  perfil, segmentado Automático / Máximo / Personalizado, abas). Marcação por forma e
  preenchimento, nunca por visto.
- **Proibido**: caixa de marcar, botão que marca/desmarca, estrela de favorito, chip-filtro com
  visto. Efeitos favoritos do teclado: usar interruptor "Favorito" ou ação de menu.
- **Nenhuma peça aprovada muda.** Se o dono responder que blocos de perfil e segmentado **não**
  contam como seletor (pergunta 4), `pf-ventoinhas.html` precisará de lista suspensa para o modo
  e para o perfil; ficaria para uma rodada nova.

## 5. Fora de `docs/ui-codex/` (implementação)

- **FrameForge real** (`%LOCALAPPDATA%\FrameForge`): `index.html`, `BRAND.md`, `DESIGN.md`,
  `README.md` ainda estão na identidade antiga. Mudanças: cor Play Red e Cinema Dark para carvão
  e Latão; Poppins e Open Sans (carregadas da rede) para Chakra Petch local; remover
  `eyebrow` "FrameForge / diagnóstico" e "FrameForge / plano" etc.; remover `backdrop-filter`;
  README: trocar "Forge maximum performance" pela promessa de `MARCA-FRAMEFORGE.md`; `BRAND.md` e
  `DESIGN.md` passam a apontar para esta pasta (ficam obsoletos).
- **PredatorForge WPF**: mapeamento de chaves já descrito em `DESIGN-SYSTEM.md` (A.Bg, A.Fg...);
  acrescentar `A.Heat1` a `A.Heat4`. Textos da interface seguem a tabela de voz.
- **Lojas e vitrine**: fora do escopo desta fase.

## 6. O que a marca NÃO pede que o design mude

Interruptor, ícone, entrada, tokens existentes, paleta, fonte, chanfro, cantoneira, hachura,
movimento rígido, mostrador segmentado, zona de 25 %, linha de 90 °C. Tudo isso continua válido
e já é a expressão da linha escolhida.
