# Revisao: pf-ventoinhas, rodada 1

Revisor: sessao Codex separada, somente leitura. Arquivos: rascunhos/pf-ventoinhas.html
Capturas: pf-ventoinhas-1024.png pf-ventoinhas-1280.png pf-ventoinhas-1440.png pf-ventoinhas-1024-longo.png pf-ventoinhas-1440-longo.png pf-ventoinhas-1280-lendo.png pf-ventoinhas-1280-indisponivel.png pf-ventoinhas-1280-protecao.png pf-ventoinhas-1280-auto.png 

| criterio | PASSA/REPROVA | evidencia |
|---|---|---|
| A1 — Interruptor físico | PASSA | `pf-ventoinhas-1280.png`, acima do gráfico: “Ligar CPU e GPU” usa tecla de duas faces com marcas O/I. `.rocker`, HTML linha 6, alterna relevo conforme `aria-checked`. |
| A2 — Gamer marcante com função | PASSA | `pf-ventoinhas-1440.png`: rpm grandes, mostradores segmentados, perfis chanfrados, escala técnica, zona hachurada e indicador luminoso de firmware. |
| A3 — Não repetir a interface antiga | PASSA | Nas nove capturas não reaparecem título com `//`, cabeçalho “PRODUTO / SEÇÃO”, painéis arredondados com lingueta, checkbox laranja ou escolha de perfil por botões-texto soltos. |
| A4 — Cada perfil com identidade própria e números reais | REPROVA | `pf-ventoinhas-1440.png`, faixa superior: Silencioso, Equilibrado, Performance e Turbo reutilizam o mesmo grafismo de cinco barras; a identidade de Performance depende da expansão aplicada a **qualquer** perfil ativo. `.profile[aria-pressed=true]`, linha 6; `graphic()`, linha 23. Eco também não informa “sem medição”, exigido para os perfis sem dado. |
| A4 — Editor com pontos, marcador e segurança desenhada | REPROVA | `pf-ventoinhas-1280.png`, gráfico: o preenchimento laranja encobre quase toda a hachura abaixo de 25%. Em `chart()`, linha 26, o polígono é desenhado **depois** da zona hachurada. |
| A5 — Ícone e entrada | PASSA — não se aplica | A peça revisada é a tela de ventoinhas; não é a entrega de ícone ou inicialização. A marca presente é examinada em B3. |
| B1 — Paleta aprovada e cores semânticas | PASSA | Cores da peça referenciam variáveis de `tokens.css`; não há hex inventado no HTML. Amarelo aparece no limite de segurança e indisponibilidade; vermelho, na proteção térmica. |
| B2 — Chakra Petch local em tudo | PASSA | `tokens.css` declara quatro pesos locais em `fonts/`, e os quatro TTF existem. HTML linha 4 define `button,input{font:inherit}`; não há URL de fonte externa ou CDN. |
| B3 — Geometria da marca aprovada | PASSA | O caminho de `#brand`, linha 12, corresponde ao SVG aprovado. `blade`, linha 28, preserva os caminhos das três pás usados na telemetria. |
| B4 — Assinatura de forma | REPROVA | `.profile:nth-child(4)`, linha 6, usa topo inclinado e corte inferior esquerdo, em lugar do par superior esquerdo/inferior direito. Botões como “Descartar” permanecem retangulares; os demais cantos dos controles chanfrados não recebem os raios previstos. Visível em `pf-ventoinhas-1440.png`. |
| B5 — Medidas, traços e tempos exclusivamente em tokens | REPROVA | HTML linha 6: `1100px`, `1101px`, `128px 128px` e `stroke-dasharray:6 5`. Linhas 30 e 36: limites de período `250/2000` e intervalo `1200` fora dos tokens. Não são coordenadas de SVG isentas. |
| C1 — Sem emoji ou dingbat | PASSA | Ícones são caminhos SVG nas linhas 12, 20, 23 e 28–30; nenhum emoji/dingbat encontrado. |
| C2 — Sem grade uniforme de cartões idênticos | PASSA | Faixa de perfis tem alturas, proporções e contornos diferentes; telemetria e lista de salvos não constituem grade uniforme de cartões. Isso não resolve a identidade insuficiente apontada em A4. |
| C3 — Sem pílula iOS | PASSA | `.rocker`, linha 6, usa duas faces fixas; nenhuma pílula com bolinha deslizante. |
| C4 — Sem degradê decorativo | PASSA | O único gradiente da peça é `repeating-linear-gradient` para hachura de bloqueio no estado indisponível, linha 6; tem função de estado. |
| C5 — Sem vidro ou transparência decorativa | PASSA | Não há `backdrop-filter`. `fill:transparent` em `.hit` é área de interação invisível dos pontos, não decoração. |
| C6 — Sem ícone de biblioteca ou quadrado tingido | PASSA | Caminhos SVG estão definidos no próprio HTML; não há importação de biblioteca nem fundos tingidos envolvendo ícones. |
| C7 — Sem sombra difusa em repouso | PASSA | Controles usam `--bevel-up/down`; `--shadow-float` fica restrito a tooltip e diálogo, linhas 4 e 6. |
| C8 — Sem números inventados apresentados como medição | REPROVA | `temperature=72`, linha 21; `fan('CPU',4200...)` e `fan('GPU',3850...)`, linha 31; temperatura oscila artificialmente por `setInterval`, linha 36. Capturas normais apresentam isso como “AGORA” e “Firmware Acer respondendo”, sem identificação de simulação. |
| C9 — Hierarquia assimétrica e alinhamento à esquerda | PASSA | `pf-ventoinhas-1280.png` e `pf-ventoinhas-1440.png`: título, editor e lista alinhados à esquerda; telemetria ocupa coluna lateral. |
| C10 — Sem controles e feedback nativos visíveis | REPROVA | `#profilename`, linha 16, usa `required` com validação nativa habilitada. Não há `novalidate`, tratamento de `invalid` ou erro próprio; enviar nome vazio pode abrir mensagem nativa. Não foram encontrados atributo `title`, `alert/confirm`, checkbox, radio, range ou select nativos. Falta captura do diálogo para verificar o resultado visual. |
| C11 — Sem excesso de rótulos técnicos | PASSA | Capturas usam CPU/GPU para identificar valores; títulos de perfil e lista não repetem rótulos técnicos em caixa alta espaçada. |
| C12 — Sem barra colorida grossa à esquerda | PASSA | Avisos têm contorno completo. A marca de navegação tem `--w-bold`, 3 px, linha 4; não há faixa grossa unilateral nos avisos, cartões ou linhas de salvos. |
| C13 — Texto e caracteres corretos | PASSA | Busca no HTML não encontrou caracteres não ASCII literais; acentos são representados por entidades HTML e escapes Unicode. Capturas exibem acentos corretamente, sem travessão longo ou `?` substituindo letra. |
| C14 — Sem enfeite igual em todo painel | PASSA | Editor usa marcas de canto; perfis usam contornos recortados; telemetria e salvos usam divisórias. Evidência: `pf-ventoinhas-1440.png`. |
| C15 — Sem neon generalizado, varredura ou glitch | REPROVA | `.rpm:after` no estado lendo usa `animation:scan`, linha 6, com linha que cresce e encolhe por `scaleX`. É efeito de varredura explicitamente proibido, mesmo restrito ao carregamento. |
| D — Interruptor: todos os estados e prova em cinza | REPROVA | Capturas mostram apenas O/desligado e versões desabilitadas. Faltam ligado, cursor, foco, pressionado, aguardando confirmação, recusado e bloqueado com motivo, além da comparação em tons de cinza. |
| D — Interruptor em lista de seis ajustes | PASSA — não se aplica | Esta entrega é a tela de ventoinhas, não a peça de demonstração do interruptor nem a tela de ajustes. |
| D — Componentes presentes: estados e tabela de medidas | REPROVA | Não há tabela de medidas em px nem capturas de cursor, foco e pressionado para botões, abas, navegação, tooltip e campo. Também faltam capturas do diálogo e do estado vazio implementado por `estado=vazio`, linha 35. |
| D — Seletor de lista próprio e slider convencional | PASSA — não se aplica | Não há esses componentes na peça. Os pontos da curva com `role=slider` são examinados como editor. |
| D — Seis perfis, ativo evidente e Eco só na bateria | REPROVA | Os seis nomes existem e o ativo tem expansão evidente nas capturas normais. Entretanto, `profiles()`, linha 24, desabilita Eco incondicionalmente por `i===4`; não existe estado de alimentação que permita usá-lo na bateria nem captura dessa condição. |
| D — Modos Automático / Máximo / Personalizado | REPROVA | Personalizado e Automático têm capturas; falta prova visual de Máximo. Em `pf-ventoinhas-1280-auto.png`, “Gravar curva” continua habilitado embora o texto diga que a curva é apenas referência. `refresh()` e `save()`, linhas 32–33, permitem essa gravação. |
| D — CPU/GPU, eixos e edição de pontos | PASSA | `pf-ventoinhas-1280.png`: abas CPU/GPU, eixos °C/% e losangos. Linhas 26–27 implementam arraste, setas, exclusão e criação de pontos; `move()` limita o comando a pelo menos 25%. |
| D — Marcador ao vivo de temperatura e rpm | REPROVA | `live()`, linha 31, usa “4.200 rpm” independentemente da aba. Ao selecionar GPU, o gráfico continua com rpm de CPU, enquanto `fan('GPU',3850...)` mostra 3.850. Em `pf-ventoinhas-1280-lendo.png`, persiste marcador em aproximadamente 72 °C/54% apesar dos valores desconhecidos. |
| D — Zona abaixo de 25% hachurada e bloqueada | REPROVA | Nas capturas normais, a zona hachurada só sobra à esquerda da curva; o restante é coberto pelo polígono. `chart()`, linha 26, estabelece essa ordem incorreta. |
| D — Linha de proteção em 90 °C | REPROVA | `pf-ventoinhas-1440.png`, gráfico: o texto anuncia proteção aos 90 °C, mas a curva só chega a 100% aos 93 °C. O retângulo de perigo é desenhado antes do preenchimento e sua borda de 90 °C fica encoberta. `shown()`, linha 25, não impõe máximo ao cruzar 90 °C. |
| D — Ventoinha da marca girando conforme rpm | REPROVA | `fan()`, linha 30, calcula período com os argumentos fixos 4.200/3.850. As capturas longas exibem 12.480 rpm sem alterar esses argumentos; em proteção, exibem rpm desconhecido enquanto o rotor mantém período calculado com dado fixo. |
| D — Perfis salvos: salvar, renomear, apagar, aplicar | REPROVA | Ações aparecem na lista, mas faltam capturas de salvar/renomear e dos resultados. Linhas 34–36 guardam tudo apenas em memória; “Aplicar” carrega localmente e pede outra gravação. Não há evidência de persistência nem aplicação confirmada. |
| D — Estado lendo | REPROVA | `pf-ventoinhas-1280-lendo.png`: números textuais ficam desconhecidos, mas marcador mantém posição de leitura e os pequenos mostradores conservam segmentos baseados em 72 °C. Linhas 29–31 continuam recebendo a temperatura fixa. |
| D — Estado indisponível / modo monitor | PASSA | `pf-ventoinhas-1280-indisponivel.png`: aviso explícito de firmware ausente, texto “Modo monitor”, hachura e ações de alteração desabilitadas. `locked()`, linha 22, e `refresh()`, linha 32, sustentam o bloqueio. |
| D — Recusa pelo firmware | REPROVA | Nenhuma das nove capturas mostra `estado=recusado`. O código nas linhas 22, 26 e 33 não substitui a prova visual obrigatória; “Tentar de novo” apenas chama a gravação local da demonstração. |
| D — Proteção térmica ativa | REPROVA | `pf-ventoinhas-1280-protecao.png`: aviso e bloqueio estão presentes, mas a lateral mostra rpm “--” enquanto o rodapé da navegação afirma “4.200 rpm”. Linhas 30–31 produzem a contradição. Não existe transição automática de entrada/saída da proteção por temperatura. |
| D — Painel, iluminação, sistema, entrada, ícone e FrameForge | PASSA — não se aplica | São outras peças; a navegação presente não transforma esta tela em entrega dessas funções. |
| E1 — Contraste AA | REPROVA | `pf-ventoinhas-1280-lendo.png`, botão “Gravar curva”: `.primary:disabled` combina `--muted` `#9C9588` com `--accent` `#F2542D`, aproximadamente **1,17:1**. Perfis inativos usam borda `--stroke` contra `--ink`, aproximadamente **2,19:1**, abaixo dos 3:1 exigidos para contorno. |
| E2 — Anel duplo em todo controle | REPROVA | `.pointgroup:focus .point`, linha 6, só muda traço do losango. Controles com `clip-path`, como `.rocker`, `.smallbtn`, abas e `.primary`, não recebem a correção `clip-path:none` aplicada apenas a `.profile`, linha 10; o anel externo fica sujeito a recorte. Não há captura de foco. |
| E3 — Alvo mínimo de 24×24 px | REPROVA | `.hit` mede 28×28 **unidades SVG**, linha 26. Em `pf-ventoinhas-1024.png`, o `viewBox` 700×320 é ajustado à altura de 288 px: alvo resulta em 25,2 px, mas os pontos não têm prova em outras condições de escala/interação. Além disso, os nomes `.savedname` são focáveis sem altura mínima de 24 px, linha 35 e `.savedname`, linha 6. |
| E4 — Movimento reduzido | PASSA | `@media(prefers-reduced-motion:reduce)`, linha 6, remove animações/transições. `still`, linha 18, também impede a oscilação periódica de temperatura da linha 36; valores e marcas permanecem visíveis. |
| E5 — Sem corte, sobreposição ou estouro nas larguras exigidas | REPROVA | `pf-ventoinhas-1024.png` e `pf-ventoinhas-1024-longo.png`, perfil Performance: a frase final fica comprimida contra a borda inferior, com “Escolha sua.” isolado e sem respiro. Nas capturas longas, nomes são truncados; o tooltip de `.savedname` usa `:after` dentro do próprio elemento com `overflow:hidden`, linhas 4 e 6, comprometendo a recuperação do texto completo. |
| E6 — Português brasileiro e frases claras | REPROVA | `pf-ventoinhas-1280.png`, Performance: “100 °C é o limite do processador. Escolha sua.” é uma instrução incompleta. `#link`, linha 15, usa “Ligar CPU e GPU” para uma ação que copia e vincula curvas, linha 33; o rótulo não explica o efeito. |
| E7 — Estado nunca somente por cor | REPROVA | CPU/GPU selecionada é diferenciada visualmente pela borda laranja e pela cor da superfície, sem marcador geométrico ou palavra de seleção. `.tabs button` e regra de `[aria-selected=true]`, linha 6; visível em `pf-ventoinhas-1280.png`. `aria-selected` atende leitura assistiva, mas não resolve a distinção visual sem cor. |

VEREDITO: REPROVADO

1. Em `graphic()` e nos estilos `.profile`, dar a cada perfil identidade própria persistente, independente de estar ativo. Exibir “sem medição” também em Eco, separado da restrição de bateria.

2. Em `chart()`, desenhar a zona hachurada acima do preenchimento da curva e manter toda a faixa abaixo de 25% identificável. Desenhar a linha de 90 °C sobre as áreas preenchidas.

3. Em `shown()` e na lógica de temperatura, garantir máximo a partir do limite de proteção e representar a entrada e a saída desse estado. Eliminar a divergência entre 90 °C anunciado e 93 °C da curva.

4. Em `live()` e `fan()`, usar o dado do componente selecionado. Unificar rpm do gráfico, telemetria, rodapé e animação. Quando a leitura for desconhecida, retirar a posição de medição e os segmentos que sugerem dado conhecido.

5. Remover a oscilação artificial apresentada como leitura real ou identificar permanentemente a tela como demonstração. Separar valores de ensaio de dados medidos.

6. Em `refresh()` e `save()`, desabilitar “Gravar curva” no modo Automático ou substituir a ação por uma que tenha efeito coerente e explicado.

7. Em `profiles()`, condicionar Eco ao estado de alimentação. Apresentar prova do perfil habilitado na bateria e bloqueado na tomada com motivo acessível.

8. Transferir breakpoints, origem de transformação, padrões de traço e tempos para `tokens.css`. Corrigir a geometria de Turbo e aplicar a assinatura de cantos e raios nos controles pertinentes.

9. Corrigir contraste de controles desabilitados e contornos. Garantir anel duplo sem recorte em abas, interruptor, botões e pontos da curva; estabelecer altura mínima de 24 px nos nomes focáveis.

10. Retirar `animation:scan`. Substituir a validação nativa do nome por mensagem própria e fornecer capturas do diálogo vazio, preenchido e com erro.

11. Em `.savedname`, separar o elemento que trunca o texto do elemento que apresenta o tooltip. Ajustar o conteúdo de Performance em 1024 px e substituir “Escolha sua.” por uma instrução completa. Renomear o interruptor para explicar a vinculação das curvas.

12. Acrescentar marcador visual de aba selecionada que sobreviva à remoção das cores.

13. Entregar capturas de recusa pelo firmware, Máximo, GPU selecionada, estado vazio, salvar/renomear e estados de interação dos componentes presentes. Incluir os estados obrigatórios do interruptor, comparação em cinza e tabela de medidas em px.