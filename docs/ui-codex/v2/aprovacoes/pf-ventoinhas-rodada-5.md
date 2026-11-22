# Revisao: pf-ventoinhas, rodada 5

Revisor: sessao Codex separada, somente leitura. Arquivos: rascunhos/pf-ventoinhas.html
Capturas: pf-ventoinhas-1024.png pf-ventoinhas-1280.png pf-ventoinhas-1440.png pf-ventoinhas-1024-longo.png pf-ventoinhas-1280-lendo.png pf-ventoinhas-1280-indisponivel.png pf-ventoinhas-1280-protecao.png pf-ventoinhas-1280-recusado.png pf-ventoinhas-1280-vazio.png pf-ventoinhas-1280-nome-vazio.png pf-ventoinhas-1280-salvando.png pf-ventoinhas-1280-salvo.png pf-ventoinhas-1280-renomear.png pf-ventoinhas-1280-apagar.png pf-ventoinhas-1280-aplicar.png pf-ventoinhas-1280-aplicado.png pf-ventoinhas-1280-tooltip.png pf-ventoinhas-1280-auto.png pf-ventoinhas-1024-auto.png pf-ventoinhas-1280-max.png pf-ventoinhas-1440-max.png pf-ventoinhas-1280-gpu.png pf-ventoinhas-1280-bateria.png pf-ventoinhas-1280-mov0.png pf-ventoinhas-1280-rm.png pf-ventoinhas-1280-vinculo.png pf-ventoinhas-1280-vinculo-gpu.png pf-ventoinhas-1280-passo-modo-max.png pf-ventoinhas-1280-passo-modo-auto.png pf-ventoinhas-1280-passo-perfil-turbo.png pf-ventoinhas-1280-passo-vinculo-on-gpu.png pf-ventoinhas-1280-passo-firmware-ausente-leitura.png pf-ventoinhas-1280-passo-protecao-gravando.png pf-ventoinhas-1280-foco-tab1.png pf-ventoinhas-1280-foco-tab14.png pf-ventoinhas-1280-foco-tab21.png pf-ventoinhas-1280-foco-tab35.png 

| criterio | PASSA/REPROVA | evidencia |
|---|---|---|
| A1 — Interruptor físico | PASSA | `pf-ventoinhas-1280-vinculo.png`, acima do gráfico: chave com duas faces, relevo e marcas O/I. HTML, linhas 110–113, constrói a geometria. |
| A2 — Gamer marcante com função | PASSA | `pf-ventoinhas-1440.png`: telemetria grande, escala técnica, curva editável, limite térmico e zonas hachuradas. O instrumento permanece identificável sem depender da cor. |
| A3 — Não reutilizar os padrões antigos proibidos | PASSA | `pf-ventoinhas-1280.png`: não apresenta título com `//`, lingueta laranja no topo dos painéis, anel tracejado ou cartões “ZONA n”. |
| A4 — Identidade própria das seis lâminas | REPROVA | `pf-ventoinhas-1280.png`, faixa superior: Silencioso, Equilibrado, Turbo e Personalizado repetem a estrutura nome/grafismo/medição e proporções próximas. HTML, linhas 72–81: o grafismo é a principal diferenciação; Performance e Turbo reutilizam a mesma metáfora de barras ascendentes. Isso não supera o teste de equivalência funcional de A8. |
| A4 — Medições dos perfis | PASSA | `pf-ventoinhas-1280.png`: Performance 100 °C, Equilibrado 85 °C medidos e demais “sem medição”. |
| A4 — Editor, pontos, marcador e segurança | PASSA | `pf-ventoinhas-1280.png`, gráfico: losangos, marcador atual, piso de 25% e limite de 90 °C. HTML, linhas 83–84, implementa manipulação e limites. |
| A5 — Ícone e entrada | PASSA | Não se aplica: esta peça é a tela de perfis e ventoinhas. A marca aplicada é julgada em B3. |
| A6 — Prévia das mudanças de modo e perfil | PASSA | `pf-ventoinhas-1280-passo-modo-max.png`, `...-passo-modo-auto.png` e `...-passo-perfil-turbo.png`: prévia tracejada corresponde à escolha e mantém o confirmado separado. HTML, linhas 126–127 e 143. |
| A6 — Continuidade do marcador e dos rotores | PASSA | HTML, linhas 116 e 146–147: preserva os elementos de telemetria; atualiza posições, textos e período. Linha 56 aplica transições ao círculo e às guias. |
| A6 — Curvas de movimento explícitas | REPROVA | HTML, linha 4: `transition:background var(--d-fast)` usa implicitamente `ease`. Linha 56: `visibility var(--d-base)` também não declara curva. A6 exige curvas de Motion; o catálogo proíbe o padrão implícito em MOV-02. |
| A6/A6b — Prévia identificada e confirmação coerente | REPROVA | `pf-ventoinhas-1280-aplicado.png`: o rodapé diz “Gravada e conferida no firmware”, mas a faixa sob o gráfico continua “Curva do perfil Resolve exportando carregada. Falta gravar.” HTML, linha 144, confirma sem limpar ou atualizar `#loaded`. |
| A7/F10 — Seletor próprio sincronizado com as lâminas | REPROVA | HTML, linhas 129–132, implementa lista própria e sincronização. Porém, nenhuma captura anexada mostra `#profileoptions` aberto. Falta prova visual obrigatória da lista, seleção e foco; o botão fechado não prova seu desenho. As lâminas clicáveis são permitidas por F10. |
| A7 — Modos e abas como segmentos | PASSA | `pf-ventoinhas-1280-auto.png`, `...-max.png` e `...-gpu.png`: seleção por segmento com marca geométrica. A exceção expressa de A7 se aplica. |
| A8 — Scanner e P1–P14 | REPROVA | **Scan executado na raiz:** 1 achado global, `LAY-01`, em `pf-entrada.html:23:1`; **0 achados atribuídos a esta peça**. O HTML de ventoinhas não contém a saída colada exigida. **P1 SIM:** lâminas repetem estrutura na faixa superior de `pf-ventoinhas-1280.png`. **P2 NÃO:** menu e avisos têm contorno completo. **P3 NÃO:** marca das abas pertence à exceção dos segmentos. **P4 SIM:** casa, sol, monitor, lápis, lixeira e seta têm aparência de biblioteca, na navegação e ações salvas. **P5 NÃO:** ícones são caminhos SVG; setas no texto do gráfico expressam uma relação entre valores. **P6 SIM:** 54%, 39%, 85% e 72% são apresentados como atuais/confirmados, mas calculados pela curva, sem leitura percentual fornecida. **P7 SIM:** Turbo exibe barras ascendentes com “sem medição”. **P8 NÃO:** brilho restrito à chave ligada. **P9 NÃO:** curva e segurança definem a tarefa. **P10 NÃO:** predomina alinhamento à esquerda. **P11 SIM:** chanfro repetido em seis lâminas e vários botões, sem função distinta para cada repetição. **P12 SIM:** gráfico domina a área de trabalho. **P13 SIM:** recusa informa timeout e oferece tentar novamente; proteção informa 92 °C e espera pelo resfriamento. **P14 SIM:** estados pedidos aparecem nas capturas e a legenda demonstrativa fica fora da janela. |
| A9 — Percentual condicionado a leitura | REPROVA | HTML, linhas 65, 146–147: as leituras contêm temperatura e rpm; o percentual é calculado com `Math.ceil(interpolate(shown(...),r.temp))`. `pf-ventoinhas-1280-aplicado.png` passa de 54% para 85% mantendo 72 °C e 4.200 rpm. O comando estimado pela curva é apresentado como telemetria atual. |
| B1 — Paleta aprovada | PASSA | CSS usa variáveis de `tokens.css`; a busca no HTML não encontrou cor hexadecimal literal. As capturas empregam cores semânticas para leitura, indisponibilidade e proteção. |
| B2 — Fonte local | PASSA | `tokens.css` declara Chakra Petch por arquivos locais. HTML, linha 4, faz botões e campos herdarem a fonte. Sem importação de fonte externa ou CDN no HTML. |
| B3 — Geometria aprovada em todos os usos | REPROVA | A marca do cabeçalho, linha 58, corresponde ao SVG aprovado. A telemetria, linha 146, usa outra construção: porca vazada por círculo de raio 74, círculo preenchido e pás recortadas. `pf-ventoinhas-1280.png`, CPU/GPU: resulta em disco claro com pás escuras, diferente da geometria aprovada. F5 não autoriza redesenhar a marca para animá-la. |
| B4 — Assinatura chanfrada | PASSA | `pf-ventoinhas-1280.png`: cortes superior esquerdo e inferior direito nas lâminas e controles. O excesso de repetição é reprovado separadamente em A8/C14. |
| B5 — Valores de cor, espaço, raio, chanfro, traço e tempo por tokens | PASSA | HTML, linhas 4–56: medidas CSS desses grupos derivam de tokens. Coordenadas e dimensões internas dos SVGs se enquadram na exceção. Não foi encontrado hexadecimal literal no HTML. |
| C1 — Emoji ou dingbat como ícone | PASSA | HTML, linhas 58, 69 e 72–78: ícones por caminhos SVG. Busca não encontrou caracteres literais não ASCII; textos usam entidades e escapes. |
| C2 — Cartões repetidos | REPROVA | `pf-ventoinhas-1280.png`, faixa superior: repetição de lâmina com nome, grafismo central e medição inferior. As pequenas variações de altura e recorte não afastam LAY-01 pelo teste expresso de A8. |
| C3 — Pílula deslizante | PASSA | `pf-ventoinhas-1280-vinculo.png`: vínculo usa basculante O/I. |
| C4 — Degradê decorativo | PASSA | HTML, linha 6: `repeating-linear-gradient` serve à hachura de bloqueio. `...-indisponivel.png` demonstra esse uso semântico. |
| C5 — Vidro ou transparência decorativa | PASSA | Sem `backdrop-filter`; o preenchimento transparente de `.hit` é área de interação do gráfico, linha 6. |
| C6 — Ícones genéricos | REPROVA | `pf-ventoinhas-1280.png`, navegação e ações de perfis: casa, sol, monitor, seta, lápis e lixeira genéricos. HTML, linhas 58 e 69. ICO-02 julga o resultado visual, mesmo sem importar biblioteca. |
| C7 — Sombra ou brilho indevido | PASSA | HTML, linhas 35, 45, 51 e 56: brilho na chave ligada; sombra de flutuação em diálogo, tooltip e lista. |
| C8 — Dados de exemplo identificados | PASSA | HTML, linha 65, contém `DADOS_EXEMPLO`; rodapé externo nas capturas identifica leituras de exemplo conforme F7. Isso não resolve a atribuição incorreta dos percentuais julgada em A9. |
| C9 — Centralização generalizada | PASSA | `pf-ventoinhas-1280.png`: editor à esquerda, telemetria e salvos à direita, textos majoritariamente alinhados à esquerda. |
| C10 — Controles e tooltips nativos | PASSA | Lista e tooltip próprios nas linhas 129–132 e 172–179. Sem `title=`, `<select>`, checkbox, radio ou range nativos na peça. Diálogos têm apresentação própria nas capturas anexadas. |
| C11 — Rótulo técnico sobre todo bloco | PASSA | `pf-ventoinhas-1280.png`: CPU/GPU rotulam leituras; não há eyebrow espaçado sobre cada bloco. |
| C12 — Barra colorida unilateral | PASSA | `...-indisponivel.png`, `...-protecao.png` e `...-recusado.png`: avisos com contorno completo. |
| C13 — Acentuação, caracteres e “?” | PASSA | Capturas exibem acentuação legível; busca no HTML não encontrou caracteres literais não ASCII. Os `?` de expressões JavaScript e da pergunta de exclusão não substituem acentos. |
| C14 — Enfeite repetido | REPROVA | HTML, linha 44, aplica `clip-path:var(--clip-s)` globalmente a `button`; seis lâminas também são chanfradas. `pf-ventoinhas-1280.png`: repetição supera os limites de LAY-10/GAM-03. |
| C15 — Neon, varredura ou glitch | PASSA | Capturas sem esses efeitos; brilho localizado no vínculo ligado. |
| C16 — Favorito ou chip com visto | PASSA | Não se aplica: a tela não possui favorito nem chip-filtro com visto. |
| D — Folha de componentes, seis linhas e tabela de medidas | PASSA | Não se aplica à tela, conforme F6. Julga-se a aplicação dos componentes. |
| D — Seis perfis e ativo evidente | PASSA | `pf-ventoinhas-1280.png`: seis perfis; Performance ampliado e contornado. `...-passo-perfil-turbo.png`: Turbo passa a ser o destaque local. |
| D — Eco somente na bateria | PASSA | `...-1280.png` e `...-1280-bateria.png`: disponibilidade depende da alimentação. HTML, linhas 100, 127 e 129, bloqueia escolha/carregamento de Eco fora da bateria. |
| D — Três modos aplicáveis | PASSA | HTML, linhas 136 e 143–144: os três modos entram no fluxo de gravação; Automático envia `curvas=null`, Máximo envia 100%. Capturas `passo-modo-*` mostram alteração local e Gravar habilitado. |
| D — CPU/GPU e eixos | PASSA | `...-1280-gpu.png`: GPU selecionada, marcador identificado e eixos °C/%. |
| D — Arraste, teclado e foco dos pontos | REPROVA | HTML, linhas 83–84, implementa arraste, setas, Delete e criação. Porém, nenhuma captura anexada mostra foco em um ponto do gráfico; `foco-tab21` mostra CPU e `foco-tab35` mostra Carregar. Falta prova visual do foco e do rótulo do ponto. |
| D — Piso de 25% bloqueado | PASSA | `...-1280.png`, base do gráfico: hachura, cadeado e explicação. HTML, linhas 71 e 84, limita valores a 25%. |
| D — Proteção a 90 °C | PASSA | `...-protecao.png`: 92 °C, comando máximo e editor bloqueado. HTML, linha 91, verifica temperatura ≥90 °C. |
| D — Marcador atual separado da prévia | PASSA | `...-passo-modo-max.png`: prévia em 100%, confirmado e marcador em 54%. `...-aplicar.png`: curvas local e confirmada separadas. |
| D — Giro conforme rpm | PASSA | HTML, linha 146: período calculado por `--fan-k/rpm`, com limites dos tokens; elemento persistente e pausa quando não há rpm ou durante leitura. |
| D — Salvar e validar nome | PASSA | `...-nome-vazio.png`, `...-salvando.png` e `...-salvo.png`: erro, espera e resultado. HTML, linha 105, valida nome aparado de 1 a 120 caracteres. |
| D — Renomear | REPROVA | `...-renomear.png` prova apenas abertura do diálogo. Falta captura do nome alterado e da confirmação; existe fixture na linha 154, mas ela não foi anexada. |
| D — Apagar | REPROVA | `...-apagar.png` prova apenas confirmação prévia. Falta captura após exclusão com item removido e resultado; a fixture da linha 156 não substitui prova visual. |
| D — Carregar perfil salvo sem alterar seus dados | REPROVA | HTML, linha 100: `loadProfile()` consulta o vínculo **anterior** e pode copiar CPU sobre GPU antes de restaurar `saved[i].linked`. Carregar um salvo com curvas independentes enquanto a tela está vinculada destrói a curva GPU desse salvo na tentativa local. |
| D — Confirmação de perfil aplicado | REPROVA | `...-aplicado.png`: selo “Aplicado” e rodapé de sucesso coexistem com “Falta gravar”. HTML, linha 144, não atualiza a faixa `#loaded`. Contradição proibida por F11. |
| D — Integridade da configuração pendente | PASSA | HTML, linhas 123 e 143–144: captura modo, perfil, vínculo e curvas; confirma o retrato enviado. Linha 135 bloqueia controles conflitantes durante a espera. |
| D — Estado lendo | REPROVA | `...-lendo.png`: leituras atuais são desconhecidas, mas a curva permanece rotulada “Confirmado no firmware”. HTML, linhas 83 e 119, usa curva inicial de exemplo e legenda de confirmação mesmo antes de completar a leitura. |
| D — Firmware ausente / modo monitor | PASSA | `...-passo-firmware-ausente-leitura.png`: leitura recebida mantém controles bloqueados. HTML, linhas 140 e 144, separa disponibilidade de telemetria. |
| D — Recusa com motivo compatível | PASSA | `...-recusado.png`: tentativa permitida é recusada por falta de confirmação no prazo; curva confirmada permanece. HTML, linhas 65, 144 e 158. |
| D — Proteção durante gravação pendente | PASSA | `...-passo-protecao-gravando.png`: “Gravação interrompida pela proteção térmica”. HTML, linhas 140 e 144, invalida pendência e ignora retorno durante proteção. |
| D — Estado vazio | PASSA | `...-vazio.png`: explica ausência de perfis e oferece salvar o atual. |
| D — Tooltip de nome longo | PASSA | `...-tooltip.png`: nome completo em tooltip próprio, sem recorte da lateral. HTML, linhas 172–179. |
| D — Painel, iluminação, sistema, entrada, ícone e FrameForge | PASSA | Não se aplica: são outras peças. |
| E1 — Contraste AA | REPROVA | `...-1280.png`, contorno das lâminas habilitadas: `.profile` usa `--control-stroke` sobre `--panel` (linha 14). O contraste de `#716A5E` contra `#171513` é aproximadamente **3,43:1**, mas a curva confirmada cinza de `...-auto.png` usa essa mesma cor sobre `--pit`, aproximadamente **3,69:1**, enquanto a legenda cinza informa confirmação. Além disso, os traços finos dos grafismos e contornos exigem prova de legibilidade no tamanho renderizado; a peça não fornece essa prova para a lista aberta. A aprovação completa de AA fica sem evidência suficiente. |
| E2 — Foco em todo controle | REPROVA | `foco-tab1`, `foco-tab14`, `foco-tab21` e `foco-tab35` provam somente alguns controles. Faltam capturas de foco da lista aberta, interruptor e pontos do gráfico. Código de foco não substitui a prova visual exigida. |
| E3 — Alvos mínimos de 24×24 px | PASSA | HTML, linha 52: botões de janela com 24 px de altura; linha 47: ações com 28 px; linha 34: chave 52×26 px; linha 83: área dos pontos com 40×40 unidades no gráfico renderizado. |
| E4 — Movimento reduzido | PASSA | `...-mov0.png` e `...-rm.png` preservam informação. HTML, linha 6, desliga animações e transições nos dois casos. |
| E5 — Layout e texto longo | PASSA | `pf-ventoinhas-1024.png`, `...-1280.png`, `...-1440.png`, `...-1024-longo.png` e `...-tooltip.png`: sem corte ou sobreposição visível no conteúdo mostrado; nome longo é acomodado ou truncado com recuperação por tooltip. |
| E6 — Português brasileiro | PASSA | Capturas mostram acentos e mensagens compreensíveis. A contradição “Falta gravar” após confirmação é registrada em D/F11. |
| E7 — Estado além da cor | PASSA | Chave com posição e O/I; segmentos com marca; perfil ativo ampliado; leitura, bloqueio, recusa e proteção identificados por texto. |
| Rodada 4 — Correção 1: aplicar os três modos | PASSA | HTML, linhas 136 e 143–144; capturas `passo-modo-max` e `passo-modo-auto`. |
| Rodada 4 — Correção 2: seletor e prévia por perfil | REPROVA | Prévia por perfil corrigida nas linhas 118 e 127; seletor implementado nas linhas 129–132, mas falta captura da lista aberta. |
| Rodada 4 — Correção 3: marcador e rotores persistentes | PASSA | HTML, linhas 116 e 146–147, preserva os elementos; linha 56 aplica transições às propriedades atualizadas. |
| Rodada 4 — Correção 4: congelar configuração completa | PASSA | HTML, linhas 123 e 143–144: retrato completo e confirmação desse retrato. |
| Rodada 4 — Correção 5: manter indisponibilidade após leitura | PASSA | `...-passo-firmware-ausente-leitura.png`; linhas 140 e 144. |
| Rodada 4 — Correção 6: invalidar pendência na proteção | PASSA | `...-passo-protecao-gravando.png`; linhas 140 e 144. |
| Rodada 4 — Correção 7: identidade completa do salvo aplicado | PASSA | HTML, linha 144, compara perfil, modo, vínculo e curvas ao marcar `applied`. |
| Rodada 4 — Correção 8: motivo de recusa compatível | PASSA | `...-recusado.png`: timeout de confirmação, compatível com tentativa acima do piso. |
| Rodada 4 — Correção 9: descrição do vínculo no clique | PASSA | HTML, linhas 134 e 138–139; `...-passo-vinculo-on-gpu.png` informa “GPU: mesma curva da CPU”. |
| Rodada 4 — Correção 10: provas das transições reais | PASSA | As cinco famílias de transições solicitadas aparecem nas capturas `passo-*`; HTML, linhas 163–167, executa os caminhos de interação e eventos correspondentes. |

VEREDITO: REPROVADO

1. Corrigir `#loaded` após confirmação em `rascunhos/pf-ventoinhas.html:144`: remover “Falta gravar” e apresentar o resultado confirmado. Atualizar a captura `pf-ventoinhas-1280-aplicado.png`.

2. Corrigir `loadProfile()` em `rascunhos/pf-ventoinhas.html:100`: restaurar o vínculo salvo antes de qualquer sincronização e preservar integralmente curvas independentes de CPU/GPU.

3. Separar **comando calculado pela curva** de **leitura do firmware** nas linhas 146–147. Os percentuais calculados não podem aparecer como telemetria medida ou confirmada sem uma leitura correspondente. Atende A9 e elimina o achado visual DAD-03.

4. No estado lendo, trocar a legenda “Confirmado no firmware” por identificação de referência de exemplo ou ocultar a curva até a confirmação. Alterar `chart()` na linha 83 e entregar nova captura de leitura.

5. Entregar capturas da lista própria aberta, com opção selecionada e foco; dos pontos do gráfico focados; e da chave focada. Entregar também os resultados de renomear e apagar. As fixtures existentes não substituem essas provas.

6. Substituir os ícones genéricos de navegação e ações em `rascunhos/pf-ventoinhas.html:58` e `:69`, conforme **ICO-02**. Desenhar formas específicas do domínio e da linguagem da marca.

7. Refazer a apresentação repetida das lâminas, linhas 72–81, conforme **LAY-01**. Diferenciar estrutura e proporção de maneira funcional; variar apenas grafismo e pequeno recorte não basta.

8. Remover o medidor de barras do Turbo enquanto o perfil está “sem medição”, em `rascunhos/pf-ventoinhas.html:76`, conforme **GRA-03**. Usar uma identificação que não simule magnitude medida.

9. Restringir os chanfros por função e retirar a aplicação global a `button` em `rascunhos/pf-ventoinhas.html:44`, conforme **LAY-10/GAM-03**.

10. Restaurar a geometria aprovada da marca na telemetria, linha 146. Animar as pás preservando os caminhos e a composição do SVG mestre, sem substituí-los por disco e recortes diferentes.

11. Declarar curvas de movimento dos tokens em todas as transições, especialmente nas linhas 4 e 56, conforme **MOV-02**.

12. Colar na peça a saída do scanner exigida por A8 e executar novamente `python -I tools/anti_ia_scan.py` a partir da raiz do repositório. O resultado desta revisão foi **zero achados nesta peça e um achado global LAY-01 em `pf-entrada.html:23:1`**; os achados visuais acima permanecem mesmo sem detecção textual.