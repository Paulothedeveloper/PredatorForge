# Brief: redesenhar as telas do PredatorForge e do FrameForge

Você é o designer de interface. Entregue HTML estático (um arquivo por app) para o dono validar
antes de qualquer código de produção ser tocado. Trabalhe só dentro desta pasta.

## O que já foi aprovado pelo dono (não mude)
- Símbolo do PredatorForge: a porca hexagonal com ventoinha, `../../branding/concepts/c-symbol.svg`.
- Paleta: carvão `#121110`, papel `#ECE6DA`, cinza quente `#9C9588`, Brasa `#F2542D` (PredatorForge),
  Latão `#E8B931` (FrameForge). Uma cor forte por produto.
- Letras: Bahnschrift (estreita nos rótulos) e Cascadia Mono nos números. As duas vêm no Windows.
- Conteúdo e estrutura do mock atual: `../ui-validacao/index.html` (abra e leia inteiro).

## O que o dono reprovou
"As duas interfaces ficaram boas, só que estão quadradas demais." O mock atual usa cantos de 2 px,
réguas finas e caixas retas em tudo. Resolva isso sem cair no oposto (bolhas, cartões flutuando).
Proponha uma escala de raio coerente (ex.: controle, painel, janela), forma própria para os
elementos que giram ou medem (mostradores, anel de rpm, curva de ventoinha), e mais respiro.

## Proibido (sinais de interface gerada)
Degradê, sombra em repouso, vidro fosco, brilho neon, emoji, selo colorido sem função, ícone em
quadradinho tingido, Inter/Poppins/Bebas, texto de marketing, números inventados.

## Telas do PredatorForge (todas, com os estados)
Use a matriz `../PARIDADE-PREDATORSENSE.md` como lista de recursos. Navegação lateral:
1. **Painel**: temperatura CPU/GPU, carga, rpm das duas ventoinhas, perfil ativo, histórico.
   Estados: normal; "Turbo de segurança" (90 °C em Personalizado); "Recuperado" após encerramento
   forçado; modo monitor (firmware Acer ausente).
2. **Desempenho**: perfis Silencioso / Equilibrado / Performance / Turbo / Eco (Eco só na bateria),
   com a temperatura medida de cada um quando houver (Performance = 100 °C, Equilibrado = 85 °C
   neste PC). Perfil por aplicativo.
3. **Ventoinhas**: Automático / Máximo / Personalizado com dois controles (CPU, GPU), piso de 25 %,
   leitura de rpm ao vivo, aviso da proteção térmica.
4. **Iluminação**: teclado de 4 zonas (cor por zona, brilho, efeitos: fixo, respirar, onda, neon,
   zoom, velocidade, direção). Estado "não testado neste modelo".
5. **Bateria**: saúde, ciclos, limite de carga em 80 %, calibração (com aviso de que leva um ciclo).
6. **Sistema**: LCD Overdrive, som de boot, carga USB com o PC desligado, trava da tecla Windows,
   modo de GPU (pede reinício, risco alto), tecla Predator.
7. **Ajustes**: iniciar com o Windows, fechar o PredatorSense automaticamente, guarda externo,
   sobre e licença (GPL-3.0-or-later).
Itens de risco alto (modo de GPU, overclock) ficam visíveis mas travados atrás de confirmação.

## Telas do FrameForge
1. **Leitura da máquina** (o que detectou, com os números reais do mock).
2. **Plano**: o que será aplicado, o que fica de fora e por quê.
3. **Execução**: progresso por item.
4. **Histórico**: cada otimização passada, desfazer por item, itens sem volta marcados.
Estados: máquina instável (energia bloqueada), leitura falhou (pula por segurança), nada a fazer.

## Regras de entrega
- `predatorforge.html` e `frameforge.html`, CSS e JS embutidos, sem dependência externa, sem rede.
- Navegação entre telas funcionando por clique (JS simples). Foco visível, contraste AA, alvos de
  clique com 32 px ou mais (é app de desktop), sem rolagem horizontal em 1024, 1280 e 1440.
- Texto em português do Brasil, frases curtas, números do mock atual (não invente medições).
- Um `NOTAS.md` curto: escala de raio escolhida e por quê, o que mudou em relação ao mock, e o que
  você não conseguiu resolver.
- Não rode servidores, não instale nada, não saia desta pasta.
