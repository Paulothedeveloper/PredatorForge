# Bloco para colar na RUBRICA-APROVACAO.md (criterio A8 e perguntas da captura)

Nota de numeracao: a rubrica atual ja usa "A8" na secao F (texto que afirma ganho sem leitura). Ao colar, renomeie aquele para A9 ou cole este como "A8" e mova o antigo para "A9". O conteudo do antigo A8 continua valendo (OTI-07 e DAD-03 do catalogo).

## Bloco 1: criterio (colar na secao A, depois de A7)

- A8 [OBRIGATORIO, rodada 5 em diante] SEM VICIOS DE IA (catalogo `docs/branding/ANTI-IA-VICIOS.md`; scan sem achados).
  1. Antes de julgar, o designer roda `python -I tools/anti_ia_scan.py` e cola a saida na peca. Saida com qualquer achado = REPROVA (o revisor confere rodando, nao confia no texto colado).
  2. Vale o EQUIVALENTE FUNCIONAL: o que produz o mesmo efeito visual de um vicio proibido tambem reprova (quadradinho com contorno = caixa de marcar; barra de 3 px em pseudo-elemento = barra lateral; `calc` que anula ou fraciona token = valor solto; dingbat = emoji).
  3. Contornar um vicio proibido por rotacao, tamanho ou cor de 1 elemento (por exemplo, cartoes de mesmo tamanho com topos inclinados diferentes) NAO descaracteriza o vicio.
  4. O revisor responde P1 a P14 abaixo olhando a captura. Qualquer "SIM" nas perguntas P1 a P11 reprova; P12 a P14 reprovam se a resposta for "NAO".
  5. Nao se aceita a justificativa "a rubrica nao cita": o catalogo e parte da rubrica.

## Bloco 2: perguntas objetivas (revisor responde SIM ou NAO, com regiao da captura)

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

## Bloco 3: formato da resposta do revisor para A8

Linha na tabela: `A8 | PASSA/REPROVA | scan: N achados (IDs) ; P1..P14: respostas SIM/NAO com regiao`. Se REPROVA, a lista de correcoes cita o ID do catalogo (por exemplo LAY-07) e o arquivo:linha dado pelo scan.
