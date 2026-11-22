# Revisao: pf-ventoinhas, rodada 4

Revisor: sessao Codex separada, somente leitura. Arquivos: rascunhos/pf-ventoinhas.html
Capturas: pf-ventoinhas-1024.png pf-ventoinhas-1280.png pf-ventoinhas-1440.png pf-ventoinhas-1024-longo.png pf-ventoinhas-1440-longo.png pf-ventoinhas-1280-lendo.png pf-ventoinhas-1280-indisponivel.png pf-ventoinhas-1280-protecao.png pf-ventoinhas-1280-recusado.png pf-ventoinhas-1280-vazio.png pf-ventoinhas-1280-nome-vazio.png pf-ventoinhas-1280-nome-valido.png pf-ventoinhas-1280-salvando.png pf-ventoinhas-1024-salvando.png pf-ventoinhas-1280-salvo.png pf-ventoinhas-1280-renomear.png pf-ventoinhas-1280-renomeado.png pf-ventoinhas-1280-apagar.png pf-ventoinhas-1280-apagado.png pf-ventoinhas-1280-aplicar.png pf-ventoinhas-1280-aplicado.png pf-ventoinhas-1280-tooltip.png pf-ventoinhas-1280-auto.png pf-ventoinhas-1024-auto.png pf-ventoinhas-1440-auto.png pf-ventoinhas-1280-max.png pf-ventoinhas-1024-max.png pf-ventoinhas-1440-max.png pf-ventoinhas-1280-gpu.png pf-ventoinhas-1280-bateria.png pf-ventoinhas-1280-mov0.png pf-ventoinhas-1280-rm.png pf-ventoinhas-1280-vinculo.png pf-ventoinhas-1280-vinculo-gpu.png pf-ventoinhas-1280-foco-tab1.png pf-ventoinhas-1280-foco-tab2.png pf-ventoinhas-1280-foco-tab3.png pf-ventoinhas-1280-foco-tab13.png pf-ventoinhas-1280-foco-tab14.png pf-ventoinhas-1280-foco-tab15.png pf-ventoinhas-1280-foco-tab19.png pf-ventoinhas-1280-foco-tab20.png pf-ventoinhas-1280-foco-tab21.png pf-ventoinhas-1280-foco-tab22.png pf-ventoinhas-1280-foco-tab26.png pf-ventoinhas-1280-foco-tab34.png pf-ventoinhas-1280-foco-tab35.png pf-ventoinhas-1280-foco-tab36.png pf-ventoinhas-1280-foco-tab45.png 

| criterio | PASSA/REPROVA | evidencia |
|---|---|---|
| A1 — Interruptor físico | PASSA | `pf-ventoinhas-1280-vinculo.png`, vínculo CPU/GPU: duas faces com relevo e marcas O/I. Construção em `half()` e `svg()`, linhas 113–116 do HTML. |
| A2 — Gamer marcante e funcional | PASSA | `pf-ventoinhas-1440.png`: telemetria grande, lâminas chanfradas, grafismos segmentados, eixos técnicos, hachuras de segurança e indicador de leitura. |
| A3 — Não reutilizar a interface antiga | PASSA | `pf-ventoinhas-1280.png`: não aparecem título com `//`, cabeçalho “PRODUTO / SEÇÃO”, linguetas laranja nos painéis, anel tracejado ou seleção principal por botões-texto soltos. |
| A4 — Identidade própria dos perfis | PASSA | `pf-ventoinhas-1440.png`, faixa superior: seis lâminas com grafismos distintos e variação de proporção. `graphic()` e `profiles()`, linhas 71–80. |
| A4 — Medições dos perfis | PASSA | `pf-ventoinhas-1280.png`: Performance mostra 100 °C, Equilibrado mostra 85 °C medidos; demais mostram “sem medição”. |
| A4 — Editor, pontos, marcador e segurança | PASSA | `pf-ventoinhas-1280.png`, gráfico: pontos editáveis, marcador atual, piso hachurado e linha de proteção. Manipulação por ponteiro e teclado na linha 83. |
| A5 — Ícone e entrada | PASSA | Não se aplica: a peça entregue é a tela de ventoinhas. A aplicação da marca é avaliada em B3. |
| A6 — Prévia ao alterar configurações | REPROVA | Linhas 80–83: selecionar outro perfil altera `active`, mas não carrega comportamento ou curva diferente. Linhas 96–97: selecionar Máximo muda `mode`, enquanto `shown()` continua usando `committedMode`; a prévia pode continuar inclinada mesmo com “Comando fixo em 100 %”. As capturas `...-max.png` iniciam diretamente nesse modo e não provam a transição. |
| A6 — Continuidade da animação ao vivo | REPROVA | `live()`, linha 94, substitui o conteúdo do marcador e chama `fan()`; `fan()`, linha 93, recria o SVG e o rotor a cada atualização. A transição de `#live` na linha 6 anima `transform`, propriedade que não é alterada. Não há interpolação do marcador, e a reconstrução do rotor reinicia sua animação. |
| A6 — Movimento reduzido e quadro equivalente | PASSA | Linha 6 desliga animações/transições com `?mov=0` e `prefers-reduced-motion`. `pf-ventoinhas-1280-mov0.png` e `...-rm.png` preservam informações e estados. |
| A7 — Escolhas com seletor próprio; exceção para modos e abas | REPROVA | `profiles()`, linha 80, implementa os seis perfis como botões alternáveis com `aria-pressed`. São opções de configuração e não pertencem à exceção expressa de segmentos Automático/Máximo/Personalizado e abas. Não existe seletor com lista própria para essa escolha. |
| A7 — Modos e abas com marca geométrica | PASSA | `pf-ventoinhas-1280-auto.png`, `...-max.png` e `...-gpu.png`: segmentos e abas usam marca cheia/vazia. A exceção de A7 permite esse tratamento. |
| B1 — Paleta aprovada | PASSA | CSS e SVG utilizam variáveis da paleta. Busca no HTML não encontrou cor hexadecimal literal. Capturas de leitura, indisponibilidade e proteção usam cores semânticas em estados. |
| B2 — Chakra Petch local | PASSA | `tokens.css` declara quatro pesos locais; os quatro arquivos `fonts/ChakraPetch-*.ttf` existem. HTML aplica a fonte herdada a campos e botões. Sem CDN ou fonte externa. |
| B3 — Geometria da marca | PASSA | Caminho de `#brand`, linha 57, corresponde a `assets/marca-predatorforge-aprovada.svg`. Caminhos das pás preservados na linha 84 e usados na telemetria na linha 93. |
| B4 — Assinatura chanfrada | PASSA | `pf-ventoinhas-1280.png`: perfis e ações apresentam os cortes de assinatura. Regras `.profile` e `button`, linhas 6, 19 e 44. |
| B5 — Cores e medidas vindas de tokens | PASSA | A largura literal `5ch` foi removida: `.rpm` usa `calc(var(--s-6) + var(--s-3))`, linha 6. Medidas CSS de controles, espaços, traços e tempos usam tokens; coordenadas SVG estão na exceção da rubrica. |
| C1 — Emoji ou dingbat | PASSA | Ícones definidos por caminhos SVG nas linhas 57, 68 e 71–77. Busca no HTML não encontrou caracteres literais não ASCII. |
| C2 — Cartões idênticos em grade uniforme | PASSA | `pf-ventoinhas-1440.png`: lâminas têm grafismos/proporções diferentes; telemetria e perfis salvos usam linhas. |
| C3 — Pílula deslizante | PASSA | `pf-ventoinhas-1280-vinculo.png`: vínculo usa chave basculante O/I. |
| C4 — Degradê decorativo | PASSA | O `repeating-linear-gradient` da linha 6 sinaliza bloqueio em `...-indisponivel.png`; não é decoração. |
| C5 — Vidro ou transparência decorativa | PASSA | Sem `backdrop-filter`. `.hit{fill:transparent}`, linha 6, define área de interação dos pontos. |
| C6 — Ícones de biblioteca ou quadrados tingidos | PASSA | Sem importação de biblioteca. Símbolos SVG locais na linha 57; capturas não mostram ícones em quadradinhos tingidos. |
| C7 — Sombra difusa em repouso | PASSA | Sombras de flutuação restritas a diálogos e tooltip, linhas 6 e 51. Brilho do vínculo condicionado ao estado ligado, linha 35. |
| C8 — Dados demonstrativos identificados | PASSA | `DADOS_EXEMPLO`, linha 64, contém leituras de exemplo. Frase externa exigida por F7 na linha 61 e no rodapé das capturas. |
| C9 — Centralização generalizada | PASSA | `pf-ventoinhas-1280.png`: editor à esquerda, telemetria à direita; textos e ações seguem alinhamento de trabalho. |
| C10 — Controle ou feedback nativo visível | PASSA | Campo e diálogos estilizados; formulário com `novalidate`, linha 62. Sem `title=`, `alert`, `confirm`, select, checkbox, radio ou range nativos. Focos nas capturas são próprios. |
| C11 — Excesso de rótulos técnicos | PASSA | `pf-ventoinhas-1280.png`: CPU/GPU identificam valores; não há rótulo minúsculo espaçado sobre todo bloco. |
| C12 — Barra grossa unilateral | PASSA | Avisos em `...-indisponivel.png`, `...-protecao.png` e `...-recusado.png` têm contorno completo. |
| C13 — Caracteres e acentuação | PASSA | Busca no HTML sem caracteres literais não ASCII; conteúdo usa entidades e escapes Unicode. Capturas mostram acentos, sem `?` substituindo letras ou travessão longo. |
| C14 — Mesmo enfeite em todo painel | PASSA | `pf-ventoinhas-1440.png`: editor com marcas de canto, perfis em lâminas e lateral com divisórias. |
| C15 — Neon, varredura ou glitch | PASSA | Capturas não apresentam esses efeitos. Brilho localizado no vínculo ligado em `...-vinculo.png`. |
| D — Folha completa de componentes e tabela de medidas | PASSA | Não se aplica nesta tela, conforme F6. |
| D — Aplicação do interruptor | REPROVA | Capturas `...-vinculo.png` e `...-foco-tab21.png` provam ligado e foco. Porém, o clique da linha 97 chama `changed()` sem `refresh()`: o texto de compartilhamento em `#hint`, atualizado apenas na linha 96, fica desatualizado após ligar/desligar. |
| D — Seis perfis e ativo evidente | PASSA | `pf-ventoinhas-1280.png`: seis perfis presentes; Performance ampliado e contornado. `profiles()`, linha 80, atualiza a seleção. |
| D — Eco somente na bateria | PASSA | `pf-ventoinhas-1280.png`: Eco desabilitado; `...-bateria.png`: habilitado. Linhas 80 e 103 verificam a alimentação na escolha e no carregamento de salvo. |
| D — Aplicação dos modos Automático/Máximo/Personalizado | REPROVA | Linhas 96, 97 e 101: mudar para Automático/Máximo cria alteração local, mas desabilita Gravar; `save()` também rejeita qualquer modo diferente de `custom`. `committedMode` só muda no sucesso de gravação, linha 99. A interação não consegue efetivar esses modos. |
| D — CPU/GPU e eixos | PASSA | `pf-ventoinhas-1280-gpu.png`: aba GPU, marcador identificado como GPU e eixos °C/%. |
| D — Arraste e teclado | PASSA | Linha 83 implementa captura de ponteiro, arraste, setas, Delete e duplo clique. `...-foco-tab22.png` e `...-foco-tab26.png` mostram foco nos pontos e seus valores. |
| D — Piso de 25% bloqueado | PASSA | `pf-ventoinhas-1280.png`, base do gráfico: hachura, cadeado e explicação. `safe()`, linha 70, e `move()`, linha 83, limitam o comando a pelo menos 25%. |
| D — Linha e detecção de proteção a 90 °C | PASSA | Linha de 90 °C nas capturas; `safe()` fixa o ponto 90/100 e `thermal()`, linha 90, verifica temperatura ≥90 °C. |
| D — Marcador atual separado da tentativa local | PASSA | `pf-ventoinhas-1280-aplicar.png`: curva local tracejada chega a 85%, enquanto “AGORA CPU” e lateral mantêm 54%. `shown()`, linha 81, usa `committed`. |
| D — Giro proporcional ao rpm | PASSA | `fan()`, linha 93, calcula período por `--fan-k/rpm`, limitado pelos tokens; pausa com rpm zero ou leitura pendente. |
| D — Salvar perfil e validar nome | PASSA | Capturas `...-nome-vazio.png`, `...-nome-valido.png` e `...-salvo.png`; validação de nome aparado e limite de 120 caracteres na linha 108. |
| D — Salvamento em andamento | PASSA | `...-1280-salvando.png` e `...-1024-salvando.png`: campo e ações bloqueados, mensagem de espera. `nameBusy()` e guarda `naming`, linhas 106–109. |
| D — Renomear | PASSA | `...-renomear.png` mostra diálogo; `...-renomeado.png`, novo nome e confirmação simulada. Linha 108 altera o nome. |
| D — Apagar | PASSA | `...-apagar.png`: confirmação própria e Cancelar inicialmente focado. `...-apagado.png`: item removido e mensagem. Linha 112. |
| D — Carregar e aplicar perfil salvo | REPROVA | Capturas `...-aplicar.png` e `...-aplicado.png` distinguem carregamento e gravação. Porém, linha 99 marca `applied` comparando somente curvas: não compara `s.profile` com `committedActive`. Um salvo com as mesmas curvas pode ser anunciado como aplicado sob outro perfil de firmware. |
| D — Integridade da gravação pendente | REPROVA | `save()`, linha 101, congela somente `pendingCurve`. Modos, perfis e vínculo continuam alteráveis durante a espera; seus handlers não têm bloqueio uniforme. No retorno, linha 99 combina a curva capturada com `mode`, `active` e `linked` atuais, podendo confirmar uma configuração diferente da enviada. |
| D — Estado lendo | PASSA | `...-lendo.png`: leituras desconhecidas, ausência de pontos/marcador e alterações bloqueadas. Linhas 93–96. |
| D — Firmware ausente / modo monitor | REPROVA | `...-indisponivel.png` mostra os bloqueios. Porém, `aoLeitura()`, linha 91, troca qualquer estado sem temperatura crítica para `normal`. Receber telemetria no modo monitor elimina o estado `indisponivel` e reabilita alterações, sem evento que confirme disponibilidade do firmware. |
| D — Recusa com motivo e tentativa preservada | REPROVA | `...-recusado.png`: motivo diz “valor abaixo do piso de 25 %”, mas tentativa visível começa em 35%. Linha 127 altera o ponto para 35 e dispara essa recusa. O retrato separado existe na linha 99, mas a prova apresenta motivo incompatível com a tentativa. |
| D — Proteção térmica ativa | REPROVA | `...-protecao.png` mostra 92 °C, comando máximo e editor bloqueado. Contudo, uma gravação iniciada antes da proteção continua pendente; seu retorno na linha 99 confirma curvas e reabilita `#retry` sem verificar a proteção. Falta interromper ou invalidar a operação pendente ao entrar nesse estado. |
| D — Estado vazio | PASSA | `...-vazio.png`: ausência de perfis explicada e ação de salvar disponível. |
| D — Tooltip próprio e sem recorte | PASSA | `...-tooltip.png` mostra nome completo; `...-foco-tab13.png`, `...-tab14.png` e `...-tab15.png` mostram tooltip fora das lâminas. Portal `#globaltip`, linhas 129–138. |
| D — Slider convencional e seletor de componente | PASSA | Não se aplica como folha de componente, conforme F6. A exigência de seleção de opções da tela é avaliada em A7. |
| D — Painel, iluminação, sistema, entrada, ícone e FrameForge | PASSA | Não se aplica: são outras peças. |
| E1 — Contraste AA | PASSA | Textos usam papel/cinza quente sobre superfícies escuras; primária usa `--accent-ink` sobre Brasa. Controles habilitados usam `--control-stroke`. Capturas de bloqueio mantêm motivos legíveis, conforme F9. |
| E2 — Foco visível | PASSA | `...-foco-tab1.png` a `...-tab3.png`: anéis completos na barra de título. `...-tab19.png`, `...-tab20.png`, `...-tab21.png`, `...-tab34.png` a `...-tab36.png` e `...-tab45.png`: abas, vínculo e ações com foco sem recorte. |
| E3 — Alvos mínimos de 24×24 px | PASSA | Barra de título com altura de 24 px, linha 52; ações salvas de 28×28, linha 6; vínculo compacto de 52×26, linha 34; pontos com área de interação de 40×40 unidades SVG, linha 82. |
| E4 — Movimento reduzido | PASSA | Regras explícitas na linha 6 e capturas `...-mov0.png` e `...-rm.png`. |
| E5 — Layout sem corte ou estouro | PASSA | Capturas normais de 1024/1280/1440, longas de 1024/1440 e auto/max das três larguras: “Personalizado” inteiro, ações agrupadas, nomes truncados na lateral e recuperáveis por tooltip. |
| E6 — Português brasileiro | PASSA | Capturas mostram acentuação e mensagens compreensíveis. A inconsistência do motivo de recusa está registrada em D. |
| E7 — Estado não comunicado apenas por cor | PASSA | Modos/abas usam marcas geométricas; ativo muda de proporção; vínculo tem O/I e relevo; indisponibilidade, proteção e falhas têm mensagens. |
| Rodada 3 — Correção 1: separar atual e local | PASSA | `shown()`, linha 81, usa curva confirmada. `...-aplicar.png` mantém telemetria 54%/39% enquanto exibe tentativa local tracejada. |
| Rodada 3 — Correção 2: não atribuir aplicação à curva modificada | PASSA | `changed()`, linha 83, limpa `loadedIndex`; linha 99 compara curvas antes de marcar aplicado. Permanece a falha distinta de identidade do perfil registrada em D. |
| Rodada 3 — Correção 3: motivo e retrato da recusa | REPROVA | Linha 99 passou a preservar `refusedCurve` e exibir `resultado.motivo`; porém, `...-recusado.png` demonstra recusa “abaixo de 25%” com tentativa em 35%. |
| Rodada 3 — Correção 4: tooltip fora do recorte | PASSA | Portal fixo `#globaltip`, linha 51, e posicionamento nas linhas 129–138. Capturas de foco dos perfis mostram texto completo. |
| Rodada 3 — Correção 5: foco da barra e provas faltantes | PASSA | Capturas `...-foco-tab1/2/3.png`, `...-tab19/20/21.png` e `...-tab34/35/36.png` mostram os controles solicitados com anéis completos. |
| Rodada 3 — Correção 6: vínculo ligado | PASSA | `...-vinculo.png`, `...-vinculo-gpu.png` e `...-foco-tab21.png`: posição ligada, marcas O/I e foco no tamanho aplicado. |
| Rodada 3 — Correção 7: retirar `5ch` | PASSA | `.rpm`, linha 6, passou a usar composição de tokens. |
| Rodada 3 — Correção 8: Personalizado e rodapé auto/max | PASSA | `...-1024.png`: nome inteiro. `...-1024-auto.png`, `...-1280-auto.png`, `...-1440-auto.png` e equivalentes max: justificativa/status à esquerda e ações agrupadas à direita. |

VEREDITO: REPROVADO

1. **Implementar a aplicação dos três modos**, nas linhas 96–101. Automático e Máximo precisam de um caminho de envio e confirmação; atualmente desabilitam o único caminho de gravação. A prévia deve representar o modo escolhido, preservando a identificação do estado confirmado até o retorno.

2. **Adequar a escolha de perfil a A7**, em `profiles()` e `#profiles`: usar seletor com lista própria para escolher o perfil. As lâminas podem apresentar identidade, medições e prévia do selecionado. Selecionar um perfil também precisa produzir uma prévia correspondente, em vez de alterar apenas `active`.

3. **Manter marcador e rotores persistentes**, em `chart()`, `live()` e `fan()`. Atualizar posição, valores e período sem recriar os elementos animados. Usar os tempos e curvas de Motion dos tokens nas transições e preservar o quadro estático com movimento reduzido.

4. **Congelar a configuração completa enviada**, em `save()`: curvas, modo, perfil e vínculo. No retorno, confirmar esse retrato completo. Bloquear alterações conflitantes durante a espera ou mantê-las como uma nova tentativa local, separada da operação pendente.

5. **Preservar indisponibilidade independentemente das leituras**, em `aoLeitura()`. Telemetria recebida não confirma capacidade de escrita. Exigir um evento específico de disponibilidade para sair do modo monitor.

6. **Invalidar operações pendentes ao ativar proteção térmica**, em `aoLeitura()` e `aoEvento()`. Um retorno atrasado não pode confirmar uma configuração anterior nem reabilitar ações enquanto a proteção estiver ativa.

7. **Comparar a identidade completa ao marcar um salvo como aplicado**, na linha 99: incluir o perfil de firmware e as demais propriedades que fazem parte do perfil salvo. Igualdade de curvas, isoladamente, não identifica a configuração aplicada.

8. **Corrigir a prova de recusa**, na linha 127 e em `pf-ventoinhas-1280-recusado.png`. O motivo precisa corresponder à tentativa exibida. Como o editor bloqueia valores inferiores a 25%, usar uma recusa plausível para uma curva permitida ou demonstrar explicitamente uma rejeição de payload externo.

9. **Atualizar a descrição do vínculo no clique**, na linha 97. Ligar ou desligar deve atualizar imediatamente `#hint` e manter a mensagem coerente na troca CPU/GPU, sem depender de um `refresh()` posterior.

10. **Entregar provas das transições reais**, após as correções: Personalizado → Máximo → Automático; troca de perfil com prévia; vínculo ligado/desligado após interação; leitura recebida com firmware ausente; proteção ativada durante gravação pendente. Capturas iniciadas diretamente por parâmetros de URL não demonstram esses caminhos.