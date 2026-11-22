# Revisao: pf-ventoinhas, rodada 3

Revisor: sessao Codex separada, somente leitura. Arquivos: rascunhos/pf-ventoinhas.html
Capturas: pf-ventoinhas-1024.png pf-ventoinhas-1280.png pf-ventoinhas-1440.png pf-ventoinhas-1024-longo.png pf-ventoinhas-1440-longo.png pf-ventoinhas-1280-lendo.png pf-ventoinhas-1280-indisponivel.png pf-ventoinhas-1280-protecao.png pf-ventoinhas-1280-recusado.png pf-ventoinhas-1280-vazio.png pf-ventoinhas-1280-nome-vazio.png pf-ventoinhas-1280-nome-valido.png pf-ventoinhas-1280-salvando.png pf-ventoinhas-1024-salvando.png pf-ventoinhas-1280-salvo.png pf-ventoinhas-1280-renomear.png pf-ventoinhas-1280-renomeado.png pf-ventoinhas-1280-apagar.png pf-ventoinhas-1280-apagado.png pf-ventoinhas-1280-aplicar.png pf-ventoinhas-1280-aplicado.png pf-ventoinhas-1280-tooltip.png pf-ventoinhas-1280-auto.png pf-ventoinhas-1280-max.png pf-ventoinhas-1280-gpu.png pf-ventoinhas-1280-bateria.png pf-ventoinhas-1280-mov0.png pf-ventoinhas-1280-rm.png pf-ventoinhas-1280-foco-tab1.png pf-ventoinhas-1280-foco-tab2.png pf-ventoinhas-1280-foco-tab3.png pf-ventoinhas-1280-foco-tab4.png pf-ventoinhas-1280-foco-tab5.png pf-ventoinhas-1280-foco-tab6.png pf-ventoinhas-1280-foco-tab8.png pf-ventoinhas-1280-foco-tab10.png pf-ventoinhas-1280-foco-tab14.png pf-ventoinhas-1280-foco-tab18.png pf-ventoinhas-1280-foco-tab22.png pf-ventoinhas-1280-foco-tab26.png 

| criterio | PASSA/REPROVA | evidencia |
|---|---|---|
| A1 — Interruptor físico | PASSA | `pf-ventoinhas-1280.png`, vínculo CPU/GPU: chave de duas faces com marcas O/I. Construção em `half()` e `svg()`, linhas 106–109 do HTML. |
| A2 — Gamer marcante com função | PASSA | `pf-ventoinhas-1440.png`: números grandes, lâminas chanfradas, grafismos segmentados, eixos técnicos, hachuras de segurança e indicador de leitura. |
| A3 — Não reutilizar a interface antiga | PASSA | Capturas normais não apresentam título com `//`, cabeçalho “PRODUTO / SEÇÃO”, painéis com lingueta laranja, anel liso tracejado ou seleção de perfil por botões-texto soltos. |
| A4 — Identidade dos seis perfis e medições | PASSA | `pf-ventoinhas-1440.png`, faixa superior: grafismos próprios para silêncio, equilíbrio, performance, turbo, bateria e curva personalizada. Performance informa 100 °C; Equilibrado, 85 °C; demais, “sem medição”. `graphic()` e `profiles()`, linhas 64–73. |
| A4 — Editor com pontos, marcador e segurança | PASSA | `pf-ventoinhas-1280.png`, gráfico: losangos, marcador, piso hachurado com explicação e linha de proteção. Arraste e teclado implementados nas linhas 75–76. A coerência da telemetria é examinada separadamente abaixo. |
| A5 — Ícone e entrada | PASSA — não se aplica | A entrega é a tela de ventoinhas. A marca aplicada é examinada em B3. |
| B1 — Paleta aprovada | PASSA | CSS e SVG usam variáveis da paleta; busca no HTML não encontrou cores hexadecimais soltas. Estados lendo, indisponível e proteção usam as cores semânticas nas capturas correspondentes. |
| B2 — Chakra Petch local | PASSA | `tokens.css` declara quatro pesos locais; os quatro arquivos `fonts/ChakraPetch-*.ttf` existem. HTML linha 4 aplica herança a botões e campos. Sem fonte de rede ou CDN. |
| B3 — Marca aprovada | PASSA | `#brand`, linha 50, reproduz o caminho do SVG aprovado. A telemetria preserva o contorno hexagonal e os caminhos das pás, linhas 77 e 86. |
| B4 — Assinatura dos cantos | PASSA | Regra global `button{clip-path:var(--clip-s)}`, linha 44. `pf-ventoinhas-1280.png`, `...-recusado.png` e `...-protecao.png` mostram chanfros em Descartar, Tentar de novo e Entendi. |
| B5 — Medidas exclusivamente de tokens | REPROVA | HTML linha 6 mantém `.rpm{min-width:5ch}`: medida literal de largura fora de `tokens.css`, sem estar na exceção de coordenadas SVG. `--dash` e `--sw-*` foram transferidos, mas isso não elimina esse valor restante. |
| C1 — Emoji ou dingbat | PASSA | Ícones são caminhos SVG. Busca por caracteres literais não ASCII no HTML não encontrou ocorrências. |
| C2 — Cartões idênticos em grade uniforme | PASSA | `pf-ventoinhas-1440.png`: perfis têm proporções e grafismos diferentes; telemetria e salvos são apresentados em linhas. |
| C3 — Pílula deslizante | PASSA | `#link` é uma chave basculante de faces fixas, visível em `pf-ventoinhas-1280.png`. |
| C4 — Degradê decorativo | PASSA | O `repeating-linear-gradient`, linha 6, sinaliza bloqueio no estado indisponível. `pf-ventoinhas-1280-indisponivel.png` demonstra sua função. |
| C5 — Vidro e transparência decorativa | PASSA | Sem `backdrop-filter`. `fill:transparent` em `.hit` cria a área de interação dos pontos, não uma superfície decorativa. |
| C6 — Ícones de biblioteca ou em quadrados tingidos | PASSA | Não há importação de biblioteca. Ícones são definidos nos símbolos e caminhos do HTML, linhas 50 e 61; capturas não mostram quadradinhos tingidos. |
| C7 — Sombra difusa em repouso | PASSA | `--shadow-float` está aplicado a tooltips e diálogos; botões usam os tokens de relevo. Linhas 4, 6 e 45. |
| C8 — Dados de exemplo identificados | PASSA | `DADOS_EXEMPLO`, linha 57, concentra as leituras demonstrativas. A frase exigida por F7 aparece fora da janela, linha 54 e rodapé das capturas. Os 12.480 rpm foram tratados como teste de largura. |
| C9 — Hierarquia assimétrica | PASSA | `pf-ventoinhas-1280.png`: editor à esquerda e telemetria/salvos à direita. `pf-ventoinhas-1024.png`: conteúdo reorganizado verticalmente. |
| C10 — Controles e feedback nativos visíveis | PASSA | Campo e diálogos têm desenho próprio; formulário usa `novalidate`, linha 55. Sem atributo `title`, `alert`, `confirm`, select, checkbox, radio ou range nativos. Foco exibido nas capturas é próprio; scrollbar tem estilo em `tokens.css`. |
| C11 — Excesso de rótulos técnicos | PASSA | `pf-ventoinhas-1280.png`: CPU/GPU identificam valores; não há rótulo minúsculo espaçado acima de todo bloco. |
| C12 — Barra grossa unilateral | PASSA | Avisos têm contorno completo nas capturas de indisponibilidade, proteção e recusa. A marca lateral da navegação usa `--w-bold`, não uma faixa grossa de aviso. |
| C13 — Caracteres, acentos e pontuação | PASSA | HTML usa entidades e escapes Unicode; busca não encontrou caracteres literais não ASCII. Capturas mostram acentos legíveis, sem `?` substituindo letras ou travessão longo. |
| C14 — Mesmo enfeite em todo painel | PASSA | `pf-ventoinhas-1440.png`: editor com marcas de canto, perfis em lâminas e telemetria/salvos com divisórias. |
| C15 — Neon, varredura ou glitch | PASSA | Capturas não apresentam esses efeitos. Animações do código limitam-se ao rotor, transições e indicador de espera. |
| D/F6 — Folhas de componentes, medidas e seis interruptores | PASSA — não se aplica | F6 dispensa essas provas nesta tela. Cabe avaliar a aplicação dos componentes. |
| D — Aplicação do interruptor | REPROVA | Falta captura do vínculo **ligado** e com **foco real**. As capturas normais mostram desligado; indisponível mostra bloqueio. A série Tab fornecida não inclui o foco de `#link`. A alteração registrada na linha 90 também não demonstra visualmente o estado ligado. |
| D — Seis perfis e ativo evidente | PASSA | `pf-ventoinhas-1280.png`: seis perfis, Performance ampliado e destacado. `profiles()`, linha 73, define `aria-pressed` e seleção. |
| D — Eco somente na bateria | PASSA | `pf-ventoinhas-1280.png`: Eco indisponível; `...-bateria.png`: Eco habilitado e rodapé “Na bateria”. Linhas 73 e 96 verificam energia também ao carregar perfil salvo. |
| D — Modos Automático / Máximo / Personalizado | PASSA | `...-auto.png` mostra referência sem pontos; `...-max.png`, comando fixo em 100%; captura normal, edição personalizada. Explicações e bloqueios em `refresh()`, linha 89. |
| D — CPU/GPU e eixos | PASSA | `pf-ventoinhas-1280-gpu.png`: GPU selecionada, gráfico identificado como GPU e eixos °C/%. |
| D — Pontos arrastáveis e edição por teclado | PASSA | Linhas 75–76 implementam pointer capture, arraste, setas, Delete e duplo clique. `...-foco-tab22.png` e `...-foco-tab26.png` mostram ponto focado e valor identificado. |
| D — Piso de 25% hachurado e bloqueado | PASSA | `pf-ventoinhas-1280.png`, faixa inferior: hachura, cadeado e explicação. `safe()` e `move()`, linhas 63 e 76, limitam os valores a pelo menos 25%. |
| D — Linha e atuação de proteção a 90 °C | PASSA | Linha de 90 °C presente nas capturas; `safe()` fixa 90/100, linha 63, e `thermal()` verifica temperatura ≥90, linha 83. |
| D — Marcador e telemetria ao vivo coerentes | REPROVA | `pf-ventoinhas-1280-aplicar.png`: mensagem diz “carregada. Falta gravar”, mas “AGORA CPU” e lateral já mudam de 54% para 85%; GPU muda de 39% para 72%. `shown()`, linha 74, retorna `curves`; `fan()` e `live()`, linhas 86–87, calculam a suposta leitura usando essa curva local. Prévia ainda não aplicada é apresentada como estado atual. |
| D — Giro conforme rpm | PASSA | `fan()`, linha 86, calcula período por rpm usando `--fan-k` e limites dos tokens; pausa com zero rpm e leitura pendente. Código sustenta a relação, que uma imagem estática isolada não demonstra. |
| D — Salvar perfil e validar nome | PASSA | `...-nome-vazio.png` mostra erro próprio e botão Salvar; `...-nome-valido.png`, nome preenchido; `...-salvo.png`, perfil criado com confirmação simulada. Validação de 1–120 caracteres nas linhas 55 e 101. |
| D — Salvamento em andamento | PASSA | `...-1280-salvando.png` e `...-1024-salvando.png`: campo e ações bloqueados, indicador e “Salvando...” visíveis. `nameBusy()` e guarda `naming`, linhas 99–102. |
| D — Renomear | PASSA | `...-renomear.png` mostra ação Renomear; `...-renomeado.png` mostra novo nome e confirmação simulada. Linha 101 altera o nome. |
| D — Apagar | PASSA | `...-apagar.png` mostra confirmação própria; `...-apagado.png` mostra remoção e mensagem. Linha 105 remove o item. |
| D — Carregar e aplicar perfil salvo | REPROVA | `...-aplicar.png` e `...-aplicado.png` provam as duas etapas, mas a pendente já altera a telemetria atual. Além disso, `loadedIndex` não é invalidado por `changed()`, linha 76: editar a curva depois de carregá-la e gravar ainda marca o perfil original como “Aplicado” na linha 92. |
| D — Estado lendo | PASSA | `...-lendo.png`: leituras desconhecidas, marcador e pontos retirados, alterações bloqueadas, mensagem explícita. Linhas 86–89. |
| D — Indisponível / modo monitor | PASSA | `...-indisponivel.png`: motivo, hachura, cadeado e controles bloqueados; leituras permanecem disponíveis. |
| D — Recusa pelo firmware | REPROVA | `...-recusado.png` identifica “Tentativa recusada” e preserva visualmente a curva gravada, mas não apresenta **motivo**. `aoEvento()`, linha 92, ignora `resultado.motivo`, embora o dado seja fornecido nas linhas 57 e 94. Também descarta `pendingCurve` na recusa, sem manter um retrato próprio da tentativa rejeitada. |
| D — Proteção térmica ativa | PASSA | `...-protecao.png`: aviso de 92 °C, comando 100%, editor bloqueado e ação Entendi. Atualização por leitura em `aoLeitura()`, linha 84. |
| D — Estado vazio | PASSA | `...-vazio.png`: ausência de perfis explicada e ação para salvar o atual disponível. |
| D — Tooltip | REPROVA | `...-tooltip.png` recupera o nome longo completo, mas `...-foco-tab14.png` mostra tooltip do Turbo recortado dentro da lâmina. `...-foco-tab4.png`, `...-tab6.png`, `...-tab8.png` e `...-tab10.png` mostram tooltips estreitos com texto cortado na navegação. Pseudoelemento está dentro do botão com `clip-path`, linhas 4, 44 e 73. |
| D — Slider convencional e seletor em lista | PASSA — não se aplica | Não existem na peça. Os pontos são avaliados como editor de curva. |
| D — Painel, iluminação, sistema, entrada, ícone e FrameForge | PASSA — não se aplica | São outras peças; links na navegação não constituem entrega dessas telas. |
| E1 — Contraste AA | PASSA | Textos usam papel/cinza quente sobre superfícies escuras; ação primária usa `--accent-ink` sobre Brasa. Contornos habilitados usam `--control-stroke`. Controles desabilitados tratados conforme F9. |
| E2 — Foco visível em todo controle | REPROVA | `...-foco-tab1.png` a `...-tab3.png`: anéis dos controles da barra de título encostam no topo e ficam cortados; no Fechar, também na borda direita. Faltam provas do foco em aba CPU/GPU, interruptor e ações de perfil salvo. `...-tab18.png` prova modo; `...-tab22.png` e `...-tab26.png` provam pontos, não os demais controles. |
| E3 — Alvo mínimo 24×24 px | PASSA | Ações salvas usam 28×28; chave compacta, 52×26; nomes focáveis têm altura mínima 24. CSS linhas 6, 28 e 34. Pontos têm área SVG de 40×40 unidades, linha 75. |
| E4 — Movimento reduzido | PASSA | Regra `prefers-reduced-motion` remove animações e transições, linha 6. Capturas `...-mov0.png` e `...-rm.png` preservam conteúdo e estados legíveis. |
| E5 — Sem sobreposição, corte ou estouro | REPROVA | Tooltips cortados nas capturas Tab citadas; anéis cortados na barra de título. Em `pf-ventoinhas-1024.png` e `...-1024-longo.png`, o nome Personalizado é quebrado em “Personaliza” / “do”. Em `...-auto.png`, rodapé fragmenta justificativa, status e ações, jogando Gravar curva para uma linha isolada. |
| E6 — Português brasileiro | PASSA | Capturas mostram acentuação correta e mensagens compreensíveis. Nomes longos são plausíveis; não há texto de preenchimento. |
| E7 — Estado nunca só por cor | PASSA | `...-auto.png`, `...-max.png` e captura normal: quadrado cheio/vazio indica seleção. CPU/GPU também usam marcador. Ativo tem mudança de proporção; bloqueios e falhas têm texto. |
| Rodada 2 — Correção 1: diálogo e confirmação visível | PASSA | Salvar aparece em nome vazio, válido e salvando; Renomear aparece no diálogo correspondente. Resultados anexados. |
| Rodada 2 — Correção 2: espera de salvamento | PASSA | `...-salvando.png`: espera explícita e envio bloqueado; linhas 99–102. |
| Rodada 2 — Correção 3: retirar medidas locais | REPROVA | `--dash`, geometria `--sw-*` e remoção do breakpoint local atendem parte da correção. Resta `min-width:5ch`, linha 6, contrário a B5. |
| Rodada 2 — Correção 4: tentativa, confirmação e recusa | REPROVA | Legenda e ramificação por `resultado.ok` existem, mas motivo é ignorado; telemetria continua derivada da tentativa local. Linhas 74, 86–87 e 92. |
| Rodada 2 — Correção 5: provas dos resultados | PASSA | Capturas salvo, renomeado, apagado, aplicar e aplicado foram fornecidas. As falhas de comportamento dessas etapas permanecem registradas em D. |
| Rodada 2 — Correção 6: seleção geométrica dos modos | PASSA | Linha 44 e capturas auto/max/normal mostram quadrado cheio no modo selecionado. |
| Rodada 2 — Correção 7: chanfros dos botões | PASSA | Regra global da linha 44 alcança Descartar, Tentar de novo e Entendi; capturas respectivas mostram os cortes. |
| Rodada 2 — Correção 8: foco completo e tooltip | REPROVA | Há provas de perfil, modo e pontos, mas faltam aba, interruptor e ação de salvo. Captura do Turbo revela tooltip cortado; barra de título revela anéis cortados. |
| F1 — Tokens adicionais | REPROVA | Novos tokens são usados, mas a medida literal citada em B5 permanece. |
| F2 — Inicialização por eventos | PASSA — não se aplica | Não é tela de entrada nem apresenta etapas de inicialização. |
| F3 — Gamer no componente | PASSA | Chave aplicada conserva faces físicas, marcas O/I e cadeado de bloqueio. |
| F4 — Simulação plausível e identificada | PASSA | Resultados de salvar, renomear, apagar e aplicar são identificados como simulados. Nomes longos descrevem usos plausíveis. |
| F5 — Geometria uniforme da marca | PASSA | Marca usa viewBox quadrado e escala uniforme; caminhos das pás preservados nas linhas 50 e 77. |
| F6 — Aplicação dos componentes | PASSA | Não se exige folha completa de componentes nesta tela. As reprovações dizem respeito ao uso, foco e tooltip efetivamente aplicados. |
| F7 — Leituras demonstrativas | PASSA | Objeto de exemplo e frase externa presentes, linhas 54 e 57. |
| F8 — Chanfros das lâminas | PASSA | Perfis mantêm cortes superior esquerdo e inferior direito; variações de grafismo e proporção não eliminam a assinatura. |
| F9 — Desabilitados | PASSA | Não foi exigido contraste de contorno dos desabilitados. Motivos de bloqueio permanecem em texto legível nas capturas lendo, indisponível e proteção. |

VEREDITO: REPROVADO

1. Separar leitura atual, curva confirmada e curva local em `shown()`, `fan()` e `live()` — linhas 74 e 86–87. Carregar ou editar uma curva deve alterar somente a prévia; o marcador “AGORA” e a telemetria devem conservar o estado confirmado até o resultado de aplicação.

2. Invalidar a associação de aplicação em `changed()`, linha 76, quando uma curva carregada for modificada. Não marcar o perfil original como “Aplicado” se a curva gravada já divergir dele.

3. Exibir `resultado.motivo` em `aoEvento()`, linha 92. Preservar um retrato separado da tentativa recusada e identificá-lo no gráfico, mantendo a curva confirmada intacta.

4. Retirar tooltips de dentro dos botões recortados. Corrigir `[data-tip]`, navegação e perfis nas linhas 4, 44 e 73 para renderizar a mensagem em uma camada sem `clip-path`, posicionada dentro da área visível.

5. Corrigir o foco dos controles da barra de título: reservar espaço ou desenhar o anel para dentro, sem corte no topo e na direita. Entregar capturas reais de foco nas abas CPU/GPU, no vínculo e nas ações de perfis salvos.

6. Entregar captura do vínculo CPU/GPU ligado, além da captura com foco, comprovando posição/relevo e marcas O/I no tamanho aplicado.

7. Transferir `min-width:5ch` de `.rpm`, linha 6, para um token de `tokens.css`, ou compor essa largura usando tokens autorizados.

8. Reorganizar a faixa de perfis em 1024 para não dividir “Personalizado” no meio da palavra. Reorganizar `.savebar` nos modos Automático e Máximo para manter justificativa e status legíveis, com ações agrupadas.