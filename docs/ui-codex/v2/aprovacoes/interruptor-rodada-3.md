# Revisao: interruptor, rodada 3

Revisor: sessao Codex separada, somente leitura. Arquivos: rascunhos/interruptor.html
Capturas: interruptor-1024.png interruptor-1280.png interruptor-1440.png interruptor-1024-longo.png interruptor-1280-mov0.png interruptor-1280-rm.png 

| criterio | PASSA/REPROVA | evidencia |
|---|---|---|
| A1 — Chave física em todo liga/desliga | PASSA | `interruptor-1440.png`, “Detalhe”, folha de estados e “Em uso”: tecla basculante com vinco, relevo e marcas O/I. Código: `.switch`, `half()` e `svg()`, linhas 5 e 27–31. |
| A2 — Três recursos funcionais, conforme F3 | PASSA | `interruptor-1440.png`, amostras em tamanho real: carcaça chanfrada, marca técnica O/I e indicador luminoso na posição ligada. Atende aos três recursos sem depender da hachura pequena do bloqueio. |
| A3 — Não reutilizar a interface antiga | PASSA | Nas seis capturas não aparecem títulos com `//`, linguetas laranja, painéis de raio 16 repetidos, checkbox laranja ou avisos com barra lateral. |
| A4 — Perfis de ventoinha | PASSA | Não se aplica: folha do interruptor, sem perfis ou editor de curva. |
| A5 — Ícone e entrada novos | PASSA | Não se aplica: esta peça não é ícone nem tela de entrada. |
| B1 — Paleta aprovada | PASSA | HTML, linhas 5–13: cores referenciadas por tokens. Brasa identifica ligado; `--warn`, espera; `--danger`, recusa. Busca no arquivo não encontrou cor hexadecimal, RGB ou cor nomeada inventada. |
| B2 — Chakra Petch local em tudo | PASSA | `tokens.css` define quatro `@font-face` locais; os quatro TTF correspondentes existem em `fonts/`. HTML usa tokens tipográficos nas linhas 4, 12 e 13. Nenhuma fonte externa ou CDN encontrada. |
| B3 — Geometria da marca aprovada | PASSA | Não se aplica: a marca PredatorForge não aparece nesta folha. O octógono da tecla representa O, não o logotipo. |
| B4 — Chanfros de assinatura e raios pequenos | PASSA | `interruptor-1280.png`, “Detalhe”: chanfros superior esquerdo e inferior direito. HTML, linha 30, caminho `.shell`: cortes diagonais e curvas pequenas nos outros cantos. |
| B5 — Valores visuais provenientes de tokens | PASSA | `.live`, linha 6, deriva posição e tamanho de `--sw-live-*` e `--sw-vb-*`. Espaços, traços, cores e tempos usam tokens. Dimensões de layout são calculadas de tokens nas linhas 4–13. Os números dos caminhos e padrões SVG ficam na exceção de coordenadas SVG. Não permanecem os literais `24%` e `700px` apontados na rodada 2. |
| C1 — Sem emoji ou dingbat | PASSA | HTML, linhas 29–33: O/I, cadeado e recusa são caminhos SVG. Busca não encontrou caracteres não ASCII literais. |
| C2 — Sem cartões idênticos em grade uniforme | PASSA | `interruptor-1440.png`, folha de estados: amostras documentais sem cartões. “Em uso” apresenta linhas de ajustes. |
| C3 — Sem pílula deslizante | PASSA | Nas seis capturas, todos os liga/desliga usam a tecla basculante. |
| C4 — Sem degradê decorativo | PASSA | HTML, CSS das linhas 4–14 e SVG da linha 30: nenhum gradiente. Bloqueio usa padrão de duas cores sólidas. |
| C5 — Sem vidro fosco ou transparência decorativa | PASSA | HTML, linhas 4–14: nenhum `backdrop-filter`. A opacidade de `.live` controla a presença do indicador luminoso. |
| C6 — Sem ícone genérico de biblioteca | PASSA | HTML, linhas 29–33: desenhos SVG embutidos, sem importação de bibliotecas ou ícone em quadradinho tingido. |
| C7 — Sombra difusa restrita ao indicador ligado | PASSA | HTML, linha 6: um `.live` por controle usa `--glow-live`, excluído em espera, desabilitado, bloqueado e movimento. `interruptor-1280.png`, “Detalhe”: brilho restrito à metade ligada. |
| C8 — Sem preenchimento ou medição inventada | PASSA | `interruptor-1024-longo.png`, “Em uso”: seis ajustes distintos e plausíveis. Cabeçalho e mensagens identificam demonstração e confirmação simuladas. Não há telemetria numérica apresentada como medição. |
| C9 — Alinhamento à esquerda e hierarquia | PASSA | `interruptor-1440.png`: títulos, descrições e tabelas alinhados à esquerda; estados e controles em colunas próprias. |
| C10 — Sem controle ou tooltip nativo visível | PASSA | `.switch`, linha 5, remove fundo, borda e preenchimento nativos; linha 7 aplica foco próprio. Não há atributo `title`, select, checkbox, radio, range, `alert()` ou `confirm()`. O `<title>` da linha 2 é título do documento. `tokens.css` define a barra de rolagem. |
| C11 — Sem rótulo minúsculo em caixa alta sobre todo bloco | PASSA | `interruptor-1280.png`: caixa alta no título principal; seções e ajustes não repetem o tratamento proibido. |
| C12 — Sem barra colorida grossa à esquerda | PASSA | `interruptor-1440.png`, estados 9–11: mensagem e controle sem faixa lateral. |
| C13 — ASCII no fonte e caracteres corretos na interface | PASSA | Busca no HTML não encontrou caracteres não ASCII literais. Acentos são produzidos por entidades. Nas capturas não aparece `?` substituindo letra nem travessão longo; `?mov=0` é sintaxe de URL na especificação. |
| C14 — Sem enfeite repetido em todo painel | PASSA | Nas seis capturas, seções separadas por divisórias simples; nenhum adorno repetido nos painéis. |
| C15 — Sem neon generalizado, varredura ou glitch | PASSA | `interruptor-1280.png`: brilho localizado nas teclas ligadas. Código sem varredura ou glitch. |
| D — Desligado e ligado | PASSA | `interruptor-1440.png`, “Detalhe” e estados 1/2: face afundada e parede elevada trocam de lado; O/I permanecem visíveis. |
| D — Sob o cursor, nas duas posições | PASSA | `interruptor-1440.png`, estados 3/4, padrão e compacto. HTML, linha 7: contorno claro; desligado também altera face elevada e parede. |
| D — Foco, nas duas posições | PASSA | `interruptor-1440.png`, estados 5a/5b: anel externo nas duas escalas. HTML, linha 7: `box-shadow:var(--focus)`. |
| D — Pressionado, nas duas origens | PASSA | `interruptor-1440.png`, estados 6/6b: faces niveladas, sem parede elevada. Código: `shapes.flat`, `half()` e `level()`. |
| D — Desabilitado, nas duas posições | PASSA | `interruptor-1440.png`, estados 7/8: versões apagadas. HTML, linhas 7 e 31: tratamento visual, ausência de brilho e atributo `disabled`. |
| D — Aguardando confirmação | PASSA | `interruptor-1280-mov0.png` e `interruptor-1280-rm.png`, estado 9 e Battery Boost: face amarela fixa e “Simulado: conferindo...”. Linhas 9–10 dão precedência à espera. |
| D — Recusado com motivo | PASSA | `interruptor-1280.png`, estado 10: informa que o serviço da Acer não respondeu a tempo e que continua desligado. `status()` e `refusalReasons` fornecem causas textuais. |
| D — Bloqueado com motivo | PASSA | `interruptor-1280.png`, estado 11: cadeado e “Só leitura neste modelo”. Na linha de GPU, descrição informa exigência de confirmação e reinício. |
| D — Distinção em tons de cinza | PASSA | `interruptor-1440.png`, “Em tons de cinza”: posição da parede, relevo e preenchimento diferenciam ligado/desligado; O/I preservados. |
| D — Tamanho real em seis linhas | PASSA | `interruptor-1280.png`, “Em uso”: seis ajustes com controles na coluna direita. `.switch`, linha 5, define 64 × 32 px; `rows` contém seis itens. |
| D — Texto longo | PASSA | `interruptor-1024-longo.png`, “Em uso”: nomes e descrições quebram dentro da primeira coluna, sem invadir mensagens ou interruptores. |
| D — Movimento reduzido | PASSA | `interruptor-1280-mov0.png` e `interruptor-1280-rm.png`: estados continuam legíveis, inclusive espera. HTML, linhas 14 e 26, desativa transições e seleciona troca imediata no JavaScript. As imagens provam a aparência; o código cobre a redução do movimento. |
| D — Tabela de medidas | PASSA | `interruptor-1440.png`, “Medidas”: geometria padrão/compacta, tokens por estado e tempos. HTML, linha 20 e geração de `geometry`/`state-tokens`. |
| D — Demais componentes, telas, ventoinhas e FrameForge | PASSA | Não se aplica ao escopo desta folha. |
| E1 — Contraste AA, com exceção F9 | PASSA | Pares dos tokens usados: `--muted`/`--ink` ≈ 6,35:1; `--accent-ink`/Brasa ≈ 5,46:1; `--control-stroke`/`--ink` ≈ 3,53:1. Motivos de bloqueio mantêm texto claro. Controles desabilitados usam a isenção de F9. |
| E2 — Foco visível em todo controle | PASSA | `.switch:focus-visible`, linha 7, usa o anel duplo `--focus`. `interruptor-1440.png`, estados 5a/5b: foco sem recorte aparente. |
| E3 — Alvo mínimo 24 × 24 px | PASSA | HTML, linha 5: padrão 64 × 32 px; compacto 52 × 26 px. Ambos atendem nos dois eixos. |
| E4 — Redução de movimento sem perda de estado | PASSA | HTML, linhas 14 e 26, mais `duration=reduced()?0:...`: transições e interpolação são eliminadas. Capturas `mov0` e `rm` preservam texto e face fixa de espera. |
| E5 — Sem corte, sobreposição ou estouro | PASSA | `interruptor-1024.png`, `interruptor-1280.png` e `interruptor-1440.png`: amostras redistribuem sem corte aparente. `interruptor-1024-longo.png`: linhas crescem verticalmente; textos e controles permanecem separados. Tabelas quebram conteúdo dentro das colunas. |
| E6 — Português do Brasil | PASSA | `interruptor-1024-longo.png`, “Em uso”: frases compreensíveis e acentuação correta. Battery Boost e LCD Overdrive identificam recursos. O cabeçalho ainda diz “Rodada 2”, mas isso é identificação desatualizada, não erro de português. |
| E7 — Estado nunca comunicado só por cor | PASSA | `interruptor-1440.png`: liga/desliga por relevo; foco por anel; pressionado por nivelamento; espera e recusa por texto; bloqueio por cadeado e motivo. `button()` e `row()` associam semântica e descrições. |
| F1 — Tokens acrescentados e fundos restritos | PASSA | HTML usa `--w-mark`, `--w-hatch` e `--d-wait`. Não usa `--stage`, `--proof-mid` ou `--proof-light` como superfície do interruptor. |
| F2 — Eventos reais na entrada | PASSA | Não se aplica: não há tela de entrada nem progresso de inicialização. |
| F3 — A2 avaliado no componente | PASSA | `interruptor-1440.png`, tamanho real: chanfro, O/I e indicador luminoso presentes. |
| F4 — Demonstração plausível e explicitamente simulada | PASSA | `interruptor-1024-longo.png`: seis conteúdos distintos. `status()` e evento de clique identificam espera e confirmação como “Simulado”. |
| F5 — Marca uniforme em todos os tamanhos | PASSA | Não se aplica: logotipo ausente desta peça. |
| F6 — Estados e medidas na folha do componente | PASSA | `interruptor-1440.png`: folha contém estados padrão/compacto, prova em cinza, uso e tabela de medidas. |
| F7 — Leituras de exemplo em objeto único | PASSA | Não se aplica: não há leituras de sensores ou oscilação numérica. A confirmação simulada está coberta por F4. |
| F8 — Lâminas dos perfis | PASSA | Não se aplica: não há perfis de ventoinha. |
| F9 — Contraste do desabilitado e legibilidade dos motivos | PASSA | `interruptor-1280.png`, estados 7/8 e 11: controle apagado; motivo do bloqueio fora dele, em texto claro. A isenção não foi estendida ao texto informativo. |
| Rodada 2 — Correção 1: quatro medidas de `.live` | PASSA | HTML, linha 6: os quatro percentuais literais foram substituídos por cálculos com `--sw-*`, definidos em `tokens.css`. `interruptor-1280.png`, padrão e compacto: brilho acompanha a metade ligada. |
| Rodada 2 — Correção 2: coluna `24%` e breakpoint `700px` | PASSA | HTML, linha 13: primeira coluna usa `calc(var(--s-8)*3)`. O breakpoint foi removido; não há `var()` inválido em condição de media query. |
| Rodada 2 — Correção 3: conferir novamente seis capturas | PASSA | As seis condições foram anexadas. `1024-longo` mantém separação entre colunas; `mov0` e `rm` preservam espera; 1024/1280/1440 mantêm brilho e controles contidos. |

VEREDITO: APROVADO

1. Atualizar a identificação “Rodada 2” no cabeçalho de `rascunhos/interruptor.html:15` para “Rodada 3” e refletir a alteração nas capturas futuras. É uma correção documental; não há correção obrigatória de interface identificada nesta rodada.