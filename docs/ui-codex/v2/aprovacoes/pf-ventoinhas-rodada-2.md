# Revisao: pf-ventoinhas, rodada 2

Revisor: sessao Codex separada, somente leitura. Arquivos: rascunhos/pf-ventoinhas.html
Capturas: pf-ventoinhas-1024.png pf-ventoinhas-1280.png pf-ventoinhas-1440.png pf-ventoinhas-1024-longo.png pf-ventoinhas-1440-longo.png pf-ventoinhas-1280-lendo.png pf-ventoinhas-1280-indisponivel.png pf-ventoinhas-1280-protecao.png pf-ventoinhas-1280-recusado.png pf-ventoinhas-1280-vazio.png pf-ventoinhas-1280-nome-vazio.png pf-ventoinhas-1280-salvando.png pf-ventoinhas-1280-auto.png pf-ventoinhas-1280-max.png pf-ventoinhas-1280-gpu.png pf-ventoinhas-1280-bateria.png pf-ventoinhas-1280-mov0.png pf-ventoinhas-1280-rm.png 

| criterio | PASSA/REPROVA | evidencia |
|---|---|---|
| A1 — Interruptor físico | PASSA | `pf-ventoinhas-1280.png`, acima do gráfico: vínculo CPU/GPU usa duas faces basculantes com marcas O/I. Geometria em `half()` e `svg()`, HTML linhas 89–90. |
| A2 — Gamer marcante com função | PASSA | `pf-ventoinhas-1440.png`: rpm grandes e tabulares, mostradores segmentados, perfis chanfrados, escalas, zona de perigo hachurada e indicador luminoso de leitura. |
| A3 — Não reutilizar a interface antiga | PASSA | Capturas normais: não há título com `//`, cabeçalho “PRODUTO / SEÇÃO”, painéis com raio 16 e lingueta, checkbox laranja ou seleção de perfil por botões-texto soltos. |
| A4 — Identidade própria dos seis perfis e números reais | PASSA | `pf-ventoinhas-1440.png`, faixa superior: Silencioso usa traçado baixo, Equilibrado barras verticais, Performance barras inclinadas largas, Turbo sequência inclinada crescente, Eco bateria e Personalizado curva com pontos. `graphic()`, linhas 58–65. Performance informa 100 °C; Equilibrado, 85 °C; demais, “sem medição”. |
| A4 — Editor com pontos, marcador e segurança desenhada | PASSA | `pf-ventoinhas-1280.png`, gráfico: losangos, marcador de leitura, faixa inferior hachurada e linha de proteção. `chart()`, linha 69; interação na linha 70. A hachura agora fica acima do preenchimento. |
| A5 — Ícone e entrada | PASSA — não se aplica | Esta entrega é a tela de ventoinhas. A marca usada nela é examinada em B3. |
| B1 — Paleta aprovada e cores semânticas | PASSA | CSS e SVG usam variáveis da paleta. Busca no HTML não encontrou cores hexadecimais soltas. Amarelo identifica atenção/bloqueio; vermelho identifica perigo/recusa. |
| B2 — Chakra Petch local em tudo | PASSA | `tokens.css` declara quatro pesos locais; os quatro arquivos `fonts/ChakraPetch-*.ttf` existem. `button,input{font:inherit}`, linha 4. Não há fonte externa ou CDN no HTML. |
| B3 — Geometria da marca aprovada | PASSA | O caminho de `#brand`, linha 44, corresponde ao de `assets/marca-predatorforge-aprovada.svg`. Os caminhos das três pás são preservados em `blade`, linha 71. |
| B4 — Assinatura dos cantos | REPROVA | Os perfis preservam os dois chanfros, inclusive Turbo, conforme F8. Entretanto, `#discard`, `#retry` e `#understood` recebem apenas `border-radius`, sem os chanfros usados nos demais botões. Exemplos em `pf-ventoinhas-1280.png`, rodapé do editor, e `pf-ventoinhas-1280-protecao.png`, aviso. HTML linhas 15 e 47. |
| B5 — Valores exclusivamente em `tokens.css` | REPROVA | HTML linha 14 declara `--dash-curve:6 5` e `--break-layout:1100px`. São valores locais, não tokens provenientes de `tokens.css`. A linha 37 também contém medidas percentuais literais em `.live`. Nomear uma variável dentro do HTML não satisfaz B5/F1. Coordenadas SVG foram desconsideradas conforme a exceção. |
| C1 — Sem emoji ou dingbat | PASSA | Ícones são caminhos SVG, como em `#brand`, símbolos de ações, navegação e avisos. Busca por caracteres não ASCII literais no HTML não encontrou ocorrências. |
| C2 — Sem grade uniforme de cartões idênticos | PASSA | `pf-ventoinhas-1440.png`: faixa de perfis tem proporções e grafismos distintos; telemetria e salvos usam linhas, sem grade uniforme de cartões. |
| C3 — Sem pílula iOS | PASSA | `#link` usa faces fixas basculantes, não bolinha deslizante. HTML linhas 36 e 89–90. |
| C4 — Sem degradê decorativo | PASSA | O `repeating-linear-gradient` da linha 6 desenha hachura de indisponibilidade. Tem função de bloqueio, visível em `pf-ventoinhas-1280-indisponivel.png`. |
| C5 — Sem vidro ou transparência decorativa | PASSA | Não há `backdrop-filter`. `.hit{fill:transparent}` é área invisível de interação dos pontos, não superfície decorativa. |
| C6 — Sem ícone de biblioteca ou quadradinho tingido | PASSA | Não há importação de biblioteca de ícones. Caminhos estão definidos no HTML, linhas 44 e 55; capturas não mostram ícones dentro de quadrados tingidos. |
| C7 — Sem sombra difusa em repouso | PASSA | `--shadow-float` está restrito a tooltip e diálogo; botões usam relevo `--bevel-up/down`. HTML linhas 4 e 6. |
| C8 — Dados de exemplo identificados, conforme F7 | PASSA | Leituras ficam em `DADOS_EXEMPLO`, linha 51. A linha de especificação exigida aparece fora de `.janela`, linha 48, e no rodapé de todas as capturas. Não reprovo pela ausência de hardware real. |
| C9 — Hierarquia assimétrica | PASSA | `pf-ventoinhas-1280.png`: título e editor à esquerda, telemetria e perfis salvos na coluna direita. Em 1024, a telemetria passa para baixo do editor. |
| C10 — Sem controles ou feedback nativos visíveis | PASSA | Formulário usa `novalidate` e erro próprio, linhas 49 e 94–95. `pf-ventoinhas-1280-nome-vazio.png` mostra mensagem desenhada pela peça. Não há atributo `title`, `alert/confirm`, `select`, checkbox, radio ou range nativos. Barra de rolagem tem estilo em `tokens.css`. |
| C11 — Sem excesso de rótulos técnicos | PASSA | Capturas usam CPU/GPU para identificar telemetria; não repetem rótulo minúsculo em caixa alta acima de todo bloco. |
| C12 — Sem barra grossa unilateral | PASSA | Avisos têm contorno completo. A marca de navegação é um traço de 3 px; não há faixa grossa unilateral nos avisos ou perfis. |
| C13 — Caracteres e acentuação | PASSA | HTML usa entidades e escapes Unicode; busca não encontrou caracteres não ASCII literais. Nas capturas, não há `?` substituindo acento nem travessão longo. `<title>` da página não é atributo `title` de tooltip. |
| C14 — Sem enfeite igual em todo painel | PASSA | `pf-ventoinhas-1440.png`: editor tem marcas de canto; perfis têm lâminas recortadas; telemetria e salvos usam divisórias. |
| C15 — Sem neon generalizado, varredura ou glitch | PASSA | A antiga animação de varredura não está presente. O estado lendo usa alteração do LED, linhas 33–34, sem linha de varredura sobre os rpm. |
| D/F6 — Folha completa de estados, medidas e lista de seis interruptores | PASSA — não se aplica | F6 reserva essa prova às folhas dos componentes. Não exijo tabela de medidas nem lista de seis ajustes nesta tela. |
| D/F6 — Aplicação do interruptor | PASSA | Rótulo explica o vínculo; estado indisponível mostra cadeado e motivo no editor. Linhas 47 e 83–84 implementam bloqueio, espera e retorno simulado com texto. Forma física examinada em A1. |
| D — Seletor de lista e slider convencional | PASSA — não se aplica | Não existem esses componentes nesta peça. Os pontos com `role=slider` são examinados como editor de curva. |
| D — Seis perfis e ativo evidente | PASSA | `pf-ventoinhas-1280.png`: seis perfis presentes; Performance tem expansão e conteúdo detalhado. `profiles()` define `aria-pressed`, linha 67. |
| D — Eco somente na bateria | PASSA | `pf-ventoinhas-1280.png`: Eco bloqueado com “só na bateria”. `pf-ventoinhas-1280-bateria.png`: Eco habilitado e rodapé “Na bateria”. Condição de energia na linha 67; aplicação de salvo Eco também verifica energia, linha 86. |
| D — Modos Automático / Máximo / Personalizado | PASSA | Capturas `pf-ventoinhas-1280-auto.png` e `pf-ventoinhas-1280-max.png` mostram curva de referência e comando fixo em 100%, respectivamente. Editor, modelos e gravação ficam bloqueados com explicação; `refresh()`, linha 83. Distinção visual da seleção é reprovada em E7. |
| D — CPU/GPU e eixos | PASSA | `pf-ventoinhas-1280-gpu.png`: GPU selecionada com marcador geométrico; gráfico informa GPU, 64 °C e 3.850 rpm. Eixos °C e % presentes. |
| D — Edição dos pontos e piso de 25% | PASSA | Linha 70 implementa arraste, setas, Delete e duplo clique; `move()` limita comando a pelo menos 25%. `safe()`, linha 57, também normaliza modelos. |
| D — Marcador ao vivo coerente | PASSA | `pf-ventoinhas-1280.png`: CPU 72 °C/4.200 rpm; `pf-ventoinhas-1280-gpu.png`: GPU 64 °C/3.850 rpm. `live()` usa `readings[tab]`, linha 81. No estado lendo, o marcador é retirado. |
| D — Zona inferior hachurada e bloqueada | PASSA | `pf-ventoinhas-1280.png`, faixa de 0–25%: hachura contínua, cadeado e explicação. Em `chart()`, linha 69, a faixa é desenhada depois do preenchimento. |
| D — Proteção a partir de 90 °C | PASSA | Linha vertical de 90 °C permanece visível nas capturas. `safe()` fixa ponto 90/100, linha 57; `thermal()` verifica temperatura ≥90, linha 77; `aoLeitura()` atualiza o estado, linha 78. |
| D — Giro da marca conforme rpm | PASSA | `fan()`, linha 80, calcula período usando `r.rpm` e tokens de velocidade, inclusive para os 12.480 rpm das capturas longas. Zero rpm e leitura pendente pausam o rotor. |
| D — Perfis salvos: salvar e renomear | REPROVA | `pf-ventoinhas-1280-salvando.png` e `pf-ventoinhas-1280-nome-vazio.png`: o diálogo mostra campo e “Cancelar”, mas **não mostra a ação “Salvar”**. O botão existe no HTML, linha 49, sem resultado visual utilizável nas provas. Também falta captura do fluxo de renomear e de seu resultado. |
| D — Perfis salvos: apagar e aplicar | REPROVA | Ações estão desenhadas na lista, mas não há captura do resultado de apagar ou aplicar. Linha 86 carrega a curva local e pede “Grave para aplicar”; não foi fornecida prova da aplicação concluída. Isso é falta de prova do fluxo, não exigência de acesso real ao hardware. |
| D — Estado lendo | PASSA | `pf-ventoinhas-1280-lendo.png`: rpm, percentual e temperatura ficam desconhecidos; marcador e segmentos de medição são retirados; controles de alteração ficam bloqueados. Linhas 72, 80–83. |
| D — Estado indisponível / modo monitor | PASSA | `pf-ventoinhas-1280-indisponivel.png`: motivo explícito, hachura, cadeado e controles desabilitados; telemetria continua visível. |
| D — Recusa pelo firmware | REPROVA | `pf-ventoinhas-1280-recusado.png`: linha tracejada não tem legenda que a identifique como tentativa recusada. No código, `attempt` nasce do parâmetro de URL, linha 57; `save()` e “Tentar de novo” confirmam incondicionalmente a gravação, linha 84. Não há tratamento de resultado recusado para essa ação. |
| D — Proteção térmica ativa | PASSA | `pf-ventoinhas-1280-protecao.png`: aviso de 92 °C, comando 100%, editor bloqueado, gráfico no máximo e rpm coerentes entre gráfico e lateral. `aoLeitura()` permite atualizar entrada/saída por novas leituras, linhas 77–78. |
| D — Estado vazio | PASSA | `pf-ventoinhas-1280-vazio.png`: “Nenhum perfil salvo”, instrução para criar e ação “Salvar o atual como...”. `savedlist()`, linha 86. |
| D — Nome vazio | PASSA | `pf-ventoinhas-1280-nome-vazio.png`: erro próprio informa intervalo de 1–40 caracteres. Linhas 94–95 validam, focam o campo e removem o erro ao editar. A ausência visual do botão Salvar continua reprovada no fluxo de salvamento. |
| D — Estado “salvando” | REPROVA | `pf-ventoinhas-1280-salvando.png` mostra somente diálogo preenchido, sem “Salvando”, indicador de espera ou ação visível de confirmação. Linha 96 apenas preenche o campo e abre o diálogo; não implementa estado de gravação em andamento. |
| D — Painel, iluminação, sistema, entrada, ícone e FrameForge | PASSA — não se aplica | São outras peças. A navegação lateral não constitui entrega dessas telas. |
| E1 — Contraste AA, com F9 | PASSA | Texto secundário usa `--muted` sobre superfícies escuras; botão primário usa `--accent-ink` sobre `--accent`. `.primary:disabled`, linha 24, agora usa fundo escuro. Contornos de controles habilitados usam `--control-stroke`; não aplico 3:1 aos desabilitados, conforme F9. |
| E2 — Foco visível sem recorte | REPROVA | `.focus-shell` e os anéis dos pontos, linhas 25–29, corrigem a estrutura do foco. Porém, nenhuma captura anexada demonstra foco nos perfis, abas, pontos, interruptor ou ações da lista. Os diálogos só provam o foco do campo. Falta prova visual da aplicação sem recorte, exigida por F6. |
| E3 — Alvos mínimos de 24×24 px | PASSA | Ações da lista medem 28×28 px; interruptor compacto, 52×26 px; nomes focáveis têm altura mínima de 24 px. Pontos têm área SVG de 40×40 unidades, suficiente nas escalas exibidas. HTML linhas 6, 30, 36 e 69. |
| E4 — Movimento reduzido | PASSA | `@media(prefers-reduced-motion:reduce)` remove animações e transições, linha 6. `still` também considera a preferência, linha 52. Capturas `pf-ventoinhas-1280-mov0.png` e `pf-ventoinhas-1280-rm.png` preservam valores e estados legíveis. |
| E5 — Sem corte, sobreposição ou estouro | REPROVA | Capturas normais de 1024/1280/1440 e longas de 1024/1440 não mostram estouro geral; Performance tem espaço e os nomes longos usam reticências. Contudo, nos diálogos `pf-ventoinhas-1280-nome-vazio.png` e `pf-ventoinhas-1280-salvando.png`, a ação Salvar desaparece. Não há prova do tooltip recuperando o nome longo completo. |
| E6 — Português brasileiro e clareza | PASSA | A frase incompleta da rodada 1 foi substituída no perfil Performance. O vínculo agora diz “Usar a mesma curva na CPU e na GPU”. Capturas mostram acentos corretos e mensagens compreensíveis. |
| E7 — Estado nunca somente por cor | REPROVA | CPU/GPU ganhou quadrado indicador, mas a seleção entre **Automático / Máximo / Personalizado** continua dependendo da cor da borda e do fundo. Compare as três capturas de modos; não há marca geométrica, palavra ou posição de seleção. Regras de `[aria-pressed=true]`, linha 6; marcador adicional existe somente para `.tabs`, linha 28. |
| F1 — Esclarecimento dos tokens | REPROVA | Tempos de espera e limites de giro passaram a usar tokens, mas a linha 14 mantém traço e breakpoint locais. F1 não autoriza essa exceção. |
| F2 — Inicialização por eventos | PASSA — não se aplica | Esta peça não é tela de entrada nem apresenta etapas de inicialização. |
| F3 — Gamer no componente | PASSA | A aplicação do interruptor mantém faces físicas, marcas O/I e hachura/cadeado no bloqueio; não depende apenas da cor. |
| F4 — Simulação plausível e identificada | PASSA | Nomes longos descrevem usos plausíveis. Confirmações simuladas são identificadas como “simulado/simulada” nas linhas 84; não há “lorem” ou texto de teste apresentado como conteúdo. |
| F5 — Marca uniforme em todos os tamanhos | PASSA | Marca usa `viewBox` quadrado e dimensões quadradas; não há variante pequena redesenhada. Caminhos conferidos contra o SVG aprovado. |
| F6 — Avaliar aplicação dos componentes | PASSA | Não foram cobradas folhas completas de estados ou medidas nesta tela. A falta de prova de foco refere-se à aplicação nesta peça, e os diálogos reprovados fazem parte de seus fluxos. |
| F7 — Leituras de exemplo | PASSA | Objeto `DADOS_EXEMPLO` e linha externa de especificação presentes, linhas 48 e 51. Corrige a reprovação anterior de dados demonstrativos sem identificação. |
| F8 — Chanfros das lâminas | PASSA | Perfis usam `--clip-s/m/l`, preservando corte superior esquerdo e inferior direito. Turbo foi corrigido; linha 21 e capturas da faixa superior. |
| F9 — Contraste de desabilitados | PASSA | Não reprovo bordas desabilitadas por ficarem abaixo de 3:1. Motivos de bloqueio usam texto secundário sobre fundo escuro, separado do estado visual do controle. |

VEREDITO: REPROVADO

1. Corrigir o diálogo em `#namedialog`, `.actions` e `.focus-shell` para que **Salvar** apareça integralmente ao lado de Cancelar. Entregar capturas com nome vazio, nome válido e renomeação, incluindo os resultados.

2. Implementar um estado de salvamento em andamento. `estado=salvando` deve mostrar espera identificável e impedir envio duplicado; atualmente só abre um formulário preenchido.

3. Retirar `--dash-curve`, `--break-layout` e medidas literais de estilo do HTML. Solicitar sua inclusão em `tokens.css` ou compor as medidas com tokens existentes.

4. Em `save()` e no fluxo de recusa, separar tentativa, confirmação e rejeição. Preservar a curva confirmada quando houver recusa e identificar no gráfico qual traçado representa a tentativa recusada. “Tentar de novo” deve processar um resultado, inclusive simulado, em vez de confirmar incondicionalmente.

5. Acrescentar prova visual dos resultados de salvar, renomear, apagar e aplicar perfil. Se Aplicar apenas preparar uma curva local, explicitar essa etapa no controle e demonstrar a confirmação posterior.

6. Acrescentar marcador visual de seleção aos três modos da ventoinha, como já foi feito nas abas CPU/GPU. A seleção precisa continuar inequívoca sem cores.

7. Aplicar a assinatura de chanfros aos botões ainda retangulares pertinentes, especialmente Descartar, Tentar de novo e Entendi.

8. Entregar capturas de foco nesta tela: perfil, modo, aba, interruptor, ponto da curva e ação de perfil salvo. Incluir tooltip de nome longo aberto para comprovar recuperação do texto sem corte.