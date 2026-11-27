# Decisões de marca e perguntas em aberto

Status de tudo abaixo: **decidido pelo diretor de marca, sem revisor separado nem OK do dono.**
Nada está APROVADO. Detalhes: `MARCA-PREDATORFORGE.md`, `MARCA-FRAMEFORGE.md`; evidência:
`PESQUISA-CONCORRENTES.md`; impacto no design: `ADEQUACAO-DESIGN.md`.

## 1. Decisões

| # | Tema | PredatorForge | FrameForge | Motivo curto |
|---|---|---|---|---|
| D1 | Linha estética | **Industrial de instrumento**: agressivo pela precisão, sem neon | **Minimalismo de laudo**: calmo, espaçado, comparativo | Brecha de posicionamento (pesquisa A e B); neon e "booster" são o território dos concorrentes; pixel sem base |
| D2 | Arquétipo | Herói + Sábio (mecânico de pista) | Sábio + Cuidador (técnico de bancada) | Derivado do brief e do público; não elicitado |
| D3 | Promessa | "Você manda no calor da sua máquina. Ela mostra o que faz e só diz o que mediu." | "Lê a máquina antes de mexer, mostra o que vai mudar, mede o antes e o depois e desfaz o que você não quiser." | Cada frase descreve algo que o produto já faz |
| D4 | Slogan | **Calor sob comando.** | **Mede antes de mexer.** | Curtos e verificáveis. "Desfaz sempre" descartado: há itens sem volta |
| D5 | Descritor | Controle de ventoinha, luz e teclado para notebook Acer Predator. | Otimizador de Windows para edição de vídeo e transmissão. | Descreve sem adjetivo |
| D6 | O que se mantém travado | Paleta, Chakra Petch, marca da porca com ventoinha (B1 a B3) | Paleta, Chakra Petch, interruptor aprovado | A rubrica os torna obrigatórios; a marca foi construída dentro deles |
| D7 | Voz | Comando e instrumento: curta, número primeiro, diz o limite | Laudo: diz primeiro o que não foi alterado; previsto separado de medido | Brecha de confiança (pesquisa B) |
| D8 | Nunca é | Loja, RGB-espetáculo, booster, neon, som alto, conta | Limpador milagroso, antivírus, medo, caixa-preta, urgência | Antídoto direto de cada concorrente |
| D9 | Casa | Forge: **calor** (Brasa) | Forge: **medida** (Latão) | Mesma família (carvão, papel, Chakra Petch, chanfro, I/O), papéis e densidade diferentes |
| D10 | Nenhum ganho afirmado sem leitura | Sem frase de leveza, menos ruído ou FPS enquanto não medir | "Medido" só com leitura nesta máquina; senão "sem medição" | C8 da rubrica; o otimizador nunca rodou na máquina de desenvolvimento |
| D11 | **Regra do dono 1: prévia animada** | Luz do teclado ao vivo; ventoinha e curva com rpm | Antes e depois nos módulos | O produto mostra o que faz. Rótulo "Prévia" (é desenhada pelo app); equivalente estático em `?mov=0`; ocorre antes do clique que leva o interruptor ao AGUARDANDO; depois de aplicar, o rótulo muda para o que o firmware leu de volta, ou diz que o firmware não informa (efeito do teclado) |
| D12 | **Regra do dono 2: controles** | Só interruptor (chave I/O) e seletor desenhado; **proibido** caixa de marcar e botão de marcar/desmarcar | Idem | Leitura da marca: blocos de perfil, segmentado e abas são seleção exclusiva desenhada e contam como seletor; marcação por forma, nunca por visto |
| D13 | Skill dona da fase 1 | `ecc:brand-discovery` usado como roteiro de módulos, sem entrevista | idem | Ver LOG |

## 2. Perguntas ao dono

Poucas e reais. Cada uma já tem um padrão sensato adotado até haver resposta.

| # | Pergunta | Padrão adotado até a resposta | Quem decide |
|---|---|---|---|
| 1 | O nome PredatorForge contém a marca "Predator" da Acer. O programa vai ser distribuído publicamente (fora do uso pessoal e gratuito)? Se sim, que nome usar? | Manter o nome enquanto for de uso pessoal. Antes de distribuir, conferir a política de uso de marca da Acer (não consegui verificá-la desta máquina; não é parecer jurídico) e decidir. Sugestão de nome neutro mantendo a casa: um nome sem "Predator" e com "Forge" | O dono |
| 2 | Arquétipo, promessa e slogans acima batem com o que você quer dizer? Não houve entrevista | Adotar como estão | O dono |
| 3 | Mostrar "da casa Forge" de forma discreta na entrada dos dois? | Sim, uma linha pequena na entrada | Diretor (reversível) |
| 4 | Blocos de perfil, segmentado Automático / Máximo / Personalizado e abas contam como "seletor desenhado"? A frase "dropdown/seletor desenhado" admite essa leitura? | Sim (grupo de rádio desenhado, sem visto); nenhuma peça muda | O dono confirma |
| 5 | Estrela de favorito dos efeitos de teclado e chips-filtro são "botão de marcar/desmarcar"? | Sim: trocar por interruptor ou por ação de menu; sem estrela nem chip com visto | Diretor |
| 6 | O Latão do FrameForge é o **mesmo hexadecimal** do estado `--warn` (`#E8B931`): a chave ligada e a chave aguardando ficam da mesma cor nesse produto. Manter? | Manter; o aguardando se distingue por forma e pelo texto "conferindo" (E7). Se o revisor reprovar, redefinir `--warn` só em `[data-produto="frameforge"]` | O dono (paleta é travada) |
| 7 | Medir peso em disco, memória e CPU do PredatorForge e rodar o FrameForge numa máquina de teste, para poder dizer algo de leveza e de ganho? | Sem frase de leveza nem de ganho até haver medição | O dono |

## 2b. Respostas do dono (2026-11-22)

- **Pergunta 1:** manter o nome PredatorForge.
- **Portão de entrevista (regra nova):** os primeiros modelos de UI dos dois apps só são considerados validados depois de uma entrevista com o dono. O revisor separado (somente leitura, sem Codex em nenhuma etapa) continua sendo o filtro técnico, mas NÃO substitui essa validação. Ordem: revisão técnica separada, depois entrevista com o dono nos portões G0–G4, depois adequação e implementação final.
- **Pergunta 7:** autorizada a medição de peso. Sem frase de leveza no produto até haver medição publicada.
- **Anti-IA:** reforçar a regra com pesquisa na internet (ANTI-IA-VICIOS.md, scan automático e critério A8 na rubrica), porque a regra atual deixa passar vícios de design de IA.

## 3. O que foi deliberadamente não decidido

- Logotipo (marca + nome) e versões horizontal e vertical: fase 2, depois do OK do dono.
- Tom de loja, página de venda e vídeo de lançamento: fase 8.
- Geração de mídia paga: proibida nesta tarefa.
