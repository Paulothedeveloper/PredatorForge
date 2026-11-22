# Pesquisa de concorrentes e referencias (Fase 0)

Data da coleta: 2026-11-22. Todas as fontes abaixo foram "consultadas 2026-11-22"; a data de
publicacao de cada pagina so e citada quando a propria fonte a mostra.

## Como ler e limites desta pesquisa

- **Dono da fase (matriz): Grok CLI. Nao produziu nada.** O comando `grok -p` retornou erro 402
  ("usage balance exhausted"). Substituicao registrada no LOG: `WebSearch` + `WebFetch` + o que
  ja esta coletado em `docs/ui-codex/REFERENCIAS-GAMER.md`. **Nenhuma afirmacao de tendencia
  foi preenchida de memoria.** Onde nao ha fonte, esta escrito "nao visto".
- Rotulos: **visto** = pagina ou captura aberta; **citado** = texto de pagina lida; **inferido** =
  leitura da ferramenta de fetch sobre texto alternativo e nomes de arquivo (nao e imagem vista);
  **nao visto** = sem fonte.
- A linguagem visual dos apps de notebook vem de `REFERENCIAS-GAMER.md` (visto, com data). As
  linhas "inferido" abaixo nao devem sustentar decisao sozinhas.
- Lacunas de acesso: PredatorSense (pagina oficial, tempo esgotado), Lenovo Legion Space e MSI
  Center (HTTP 403), Alienware (redirecionou para a home da Dell), artigo da Windows Central
  (truncado), pagina do G-Helper (404). Estes ficam "nao visto" quanto a copy atual.
- Evidencia sobre CCleaner/Avast e de 2017 a 2018: diz o que gerou desconfianca, nao como o
  produto se comporta hoje.

## Parte A. Concorrentes do PredatorForge (controle de notebook gamer)

| Produto | Posicionamento (como se vende) | Linguagem visual | Funciona | Generico ou fraco | Fonte |
|---|---|---|---|---|---|
| Acer PredatorSense | Central do fabricante do aparelho; modos de energia e ventoinha, luz | Visto (captura de 2025, notebookcheck): painel com canto cortado e hachura na borda, botoes com pontas chanfradas, fonte larga quadrada, perfis em blocos grandes, ativo preenchido | Blocos de perfil grandes; mostradores com numero grande | Critica citada: "um tanto confuso, enrolado e sobrecarregado"; troca de GPU escondida em link de texto; som alto na inicializacao | notebookcheck.net, review do Predator Helios 18 AI (REFERENCIAS-GAMER) |
| Razer Synapse 4 | "Designed for Gamers, Perfected by 1.2 Million Users"; hub de dispositivos, "ate 30% mais rapido" (numero da Razer, nao medido por terceiros) | Visto (imagem oficial): preto e cinzas com uma cor forte so em titulo, ativo e chave; abas de dispositivo | Windows Central (data nao mostrada na copia): visual mais contido, "snappy". PCGamesN: mais intuitivo | Um post de usuario no forum Razer Insider chama a UI de "awful" e inconsistente (data nao confirmada) | razer.com/newsroom (Introducing Razer Synapse 4); windowscentral.com; pcgamesn.com; insider.razer.com |
| ASUS Armoury Crate | "For Those Who Dare"; hub para todo hardware ASUS/ROG, mais loja de jogos e pontos de fidelidade | Visto (capturas de 2022): cartoes de canto reto com cabecalho hachurado e canto cortado; modo em radar pentagonal | Radar de cinco eixos, curva com eixos numerados | Vira vitrine e loja; Notebookcheck cita ~4 GB contra ~5 MB do G-Helper | rog.asus.com/us/armoury-crate; notebookcheck.net (G-Helper parte 2) |
| MSI Dragon Center / Center | Nao visto (pagina atual 403) | Visto (manual de 2020): cinco icones de perfil, anel grosso na cor forte | Perfil como icone + frase | Versao atual nao vista | REFERENCIAS-GAMER |
| Alienware Command Center | Nao visto (redirecionou) | Visto (capturas de 2018, v5): abas em caixa alta, tres barras inclinadas antes do titulo, mostrador fino | Lista de perfis com "novo perfil +" | Versao 6 nao vista | REFERENCIAS-GAMER |
| Lenovo Legion Space | Nao visto (pagina 403) | Visto (imagem oficial de 2025): dois mostradores simetricos, selo hexagonal de temperatura, trilho so de icones | Par CPU e GPU legivel de longe | Curva e interruptores nao vistos | REFERENCIAS-GAMER |
| SteelSeries GG | "BOOST YOUR GAME IN ONE GLORIOUS APP"; app unico (audio, clipes, treino de mira, equipamento) | Inferido: icones brancos e laranja, mascotes, cena de sala | Tom animado, tudo num lugar | Voz de torcida, nada tecnico; laranja e a mesma familia da Brasa | steelseries.com/gg |
| Corsair iCUE | "The most extensive PC monitoring and RGB lighting control software available"; "MAXIMIZE CONTROL, OPTIMIZE PERFORMANCE" | Inferido: luz ambiente, widgets de LCD, efeitos reativos | Ecossistema e escopo | Promessa de maior-que-todos, sem prova; RGB e o produto | corsair.com/us/en/s/icue |
| OpenRGB | "Open source RGB lighting control that doesn't depend on manufacturer software"; "Control RGB without wasting system resources" | Inferido: minimo, utilitario | Posicionamento por contraste: sem bloatware, sem conta online | Nao tem marca nem presenca; aparencia de ferramenta | openrgb.org |
| FanControl (Rem0o) | "Lean. Bloat-free. Deeply customizable."; "Highly focused fan software for Windows"; curvas mistas, histerese, plugins | Visto (captura do repositorio): duas cores, cartoes de largura fixa, ponto da maquina na curva | Voz de entusiasta, foco unico, honesto | Visual de painel de configuracao, sem personalidade de marca | getfancontrol.com |
| G-Helper (ASUS, alternativa livre) | Alternativa leve ao Armoury Crate: Notebookcheck cita ~35 MB de RAM e que ele pode desativar os servicos da ASUS | Interface "parecida com as configuracoes rapidas do Windows" (Yahoo Tech) | Prova que ha publico que larga a central do fabricante por leveza e controle | So ASUS; lacuna citada: perfis de cor de tela | notebookcheck.net; tech.yahoo.com |

### Sintese A: o que a pesquisa permite afirmar

1. **O fabricante vende fantasia de poder; o entusiasta vende honestidade.** Armoury Crate, iCUE e
   SteelSeries misturam controle com loja, pontos, clipes e RGB. OpenRGB, FanControl e G-Helper se
   definem por contraste ("bloat-free", "lean", "sem depender do fabricante").
2. **Brecha:** ninguem une a honestidade e a leveza dos alternativos com presenca de produto
   gamer. Os alternativos parecem utilitarios; os de fabricante parecem vitrine.
3. **Chanfro, hachura e hexagono sao vocabulario do proprio fabricante** (PredatorSense e
   Armoury Crate, visto). Sozinhos nao diferenciam o PredatorForge: dizem "pele de Predator".
4. **Uma cor forte sobre preto e o padrao do genero** (Synapse e FanControl, visto). Nao e
   diferenca.
5. **Gap de funcao ja mapeado** (REFERENCIAS-GAMER): nenhum produto visto desenha zona de perigo
   no grafico nem tem tela de entrada memoravel; o PredatorSense foi criticado por esconder o
   modo de GPU.

## Parte B. Concorrentes do FrameForge (otimizador de Windows)

| Produto | Como se vende | Tom e tatica | Funciona | Parece golpe ou generico | Fonte |
|---|---|---|---|---|---|
| CCleaner | Pagina oficial retornou 403 (copy atual nao vista) | Historico de desconfianca (2017 a 2018): instalacao do Avast sem consentimento segundo o TechSpot, monitoramento obrigatorio segundo o ITPro, ataque a cadeia de suprimento em 2017; um review de 2026 (de um concorrente, CleanMyMac) diz que o episodio ainda pesa na confianca | Marca conhecida | Confianca: "updates e instalacoes nao confiaveis" (AlternativeTo, 2,5 de 61); Trustpilot ~4,0 de ~27.700 (qualidade desigual) | techspot.com; itpro.com; betanews.com; alternativeto.net; trustpilot.com |
| IObit Advanced SystemCare 20 | "Best PC Optimizer & PC Cleaner Free for Windows"; "Just one click a day keeps your computer always running like new"; "+ 50 GB" e "Save 35s" de laboratorio, "indicativo apenas" | Contagem regressiva, "Only For Lucky Users", "Ends very soon"; medo de senha vazada, virus, "o que encheu seu disco?" | Free-first com upsell | Promessas nao quantificadas, numeros de um unico laptop, protecao em tempo real que o FAQ diz nao substituir antivirus; recomenda ponto de restauracao em letra pequena | iobit.com/en/advancedsystemcarefree.php; advanced-systemcare.com |
| Wise Care 365 | "Speed Up Slow Windows PC/Laptop with One Click!"; "World's Fastest System Optimization Tool"; "200 Million Downloads" | Garantia de 60 dias, premios, preco riscado ($15,98 ao lado de $39,95) | Reducao de risco de compra | "Mais rapido do mundo" e "bilhoes de usuarios" sem prova; planos quase iguais | wisecleaner.com/wise-care-365.html |
| Razer Cortex | "Unlock your pc's full potential"; "higher framerates and faster load times"; "FOR GAMERS. BY GAMERS." | Qualitativo, sem percentual de FPS; plataforma com loja e recompensas | Linguagem gamer legitima para quem edita e joga | Sem numero; mesmo vocabulario do "booster" | razer.com/cortex |
| Process Lasso (Bitsum) | "Keep your PC responsive under heavy load, and make every process run your way"; "Think of it as an automated task manager"; "Most Features Are Free. Pro Unlocks the Rest."; paga uma vez | Verbos concretos (Automate, Limit), sem superlativo; mostra a janela real; metrica de responsividade medida em grafico; modo escuro | **E o unico que vende uma medida**; depoimento de terceiro e de 2015 (dado antigo) | Aparencia de utilitario | bitsum.com |
| O&O ShutUp10 | "The antispy tool for Windows 10 and 11!"; "You always retain full control over what your Windows is allowed to reveal about you!"; gratuito, sem instalar, "no additional, unwanted or unnecessary software" | Tranquilizador e direto; recomendacoes dizem o que e seguro desligar | Confianca por transparencia e controle; nao promete desempenho | Copy cobre so privacidade; interface nao descrita na pagina | oo-software.com/en/shutup10 |
| WinUtil (Chris Titus) | "A curated compilation of Windows system tasks"; instala por comando de PowerShell administrador; presets Standard, Minimal e Advanced ("Balanced defaults for most users") | Aviso unico: exige administrador porque faz mudancas em todo o sistema; licenca MIT | Presets nomeados e codigo aberto geram confianca de comunidade; segundo a documentacao da ferramenta cria ponto de restauracao antes de aplicar | "Undo Selected Tweaks" desfaz so o que voce marcou; a pagina inicial do repositorio nao fala de desfazer | github.com/ChrisTitusTech/winutil; winutil.christitus.com |
| Tweaking.com Windows Repair | "designed to help fix a vast majority of known Windows problems"; Pro com preco por PC, 60 dias de garantia | Credencial pessoal ("desde 1995") e apelo de apoio | Gratuito para uso pessoal | **Nenhum aviso de backup ou risco** na pagina, embora mexa em registro e permissoes | tweaking.com |
| Glary Utilities | Nao visto | Nao visto | Nao visto | Nao visto | (sem coleta) |

### Sintese B: o que a pesquisa permite afirmar

1. **Os grandes vendem alivio e medo**: "um clique", "como novo", contagem regressiva, ameaca de
   virus. Os numeros, quando aparecem, sao de um laptop de laboratorio com a ressalva "indicativo".
2. **Os confiaveis vendem controle e transparencia**: O&O ("you always retain full control"),
   WinUtil (presets e codigo aberto), Process Lasso (metrica de responsividade medida).
3. **Brecha:** nenhum produto visto junta (a) leitura da maquina antes de mexer, (b) mudanca com
   previa do que vai acontecer, (c) medida antes e depois e (d) desfazer por item. O WinUtil
   desfaz so o que for marcado; o Tweaking.com nao avisa risco; os "limpadores" nao medem.
4. **Tom:** onde ha confianca, o texto e curto, no imperativo ou na primeira pessoa do usuario, e
   diz o que NAO faz.

## Parte C. Tendencia visual de jogos e interface (uso limitado)

A busca de tendencias de 2026 retornou material de blog e agencia, sem pesquisa primaria e sem
nada sobre aplicativo de desktop. Registrado apenas como contexto, nao como base de decisao:

- **HUD/FUI** (telemetria, grades, retículas) e **retro-futurismo / "cassette futurism"**
  (interface densa e escura com tipografia de terminal): descritos em trends.daisyui.com
  (2026). Fonte de blog.
- **Minimalismo contra densidade:** WebProNews chama o minimalismo de principal tendencia de UI
  de jogo em 2026; um texto da Alibaba argumenta o oposto (UI mais densa). As duas fontes
  discordam; nao ha base para dizer que um lado venceu.
- **Pixel:** Barrett Media (2026-01-21) diz que a comunidade de pixel art segue grande; Tufts
  (2025) fala de revivals de 8 e 16 bits com elementos modernos. Nada que ligue pixel a
  ferramenta termica ou de sistema.
- **Brutalismo:** apenas a pagina "bold and experimental UI" do daisyui (contraste forte,
  estrutura visivel). Nao rotulado como brutalismo.

Conclusao honesta: **nao ha, nesta coleta, tendencia atual comprovada que decida entre
agressivo, minimalista e pixel.** A decisao de linha estetica se apoia na brecha de
posicionamento (Partes A e B) e no publico, nao em moda.

## Fontes (consultado 2026-11-22)

- https://insider.razer.com/the-new-razer-synapse-razer-chroma-app-open-beta-53/the-new-user-interface-is-awful-52985
- https://www.razer.com/newsroom/product-news/introducing-razer-synapse-4
- https://www.windowscentral.com/software-apps/razer-synapse-4-launch (corpo truncado; so o titulo)
- https://www.pcgamesn.com/razer/synapse-4-update
- https://rog.asus.com/us/armoury-crate/
- https://www.corsair.com/us/en/s/icue
- https://steelseries.com/gg
- https://openrgb.org/
- https://getfancontrol.com/
- https://notebookcheck.net/unbloated-g-helper-the-best-open-source-alternative-to-asus-armoury-crate-part-2.1213486.0.html
- https://tech.yahoo.com/computing/articles/finally-found-gaming-laptop-utility-130010751.html
- https://www.notebookcheck.net/Acer-Predator-Helios-18-AI-review-Finally-a-quieter-gaming-laptop-but-at-what-cost.1054468.0.html (via REFERENCIAS-GAMER)
- https://www.razer.com/cortex
- https://bitsum.com/ (processlasso.com redireciona)
- https://www.oo-software.com/en/shutup10
- https://github.com/ChrisTitusTech/winutil e https://winutil.christitus.com/
- https://www.tweaking.com/content/page/windows_repair_all_in_one.html
- https://www.iobit.com/en/advancedsystemcarefree.php e https://www.advanced-systemcare.com/
- https://www.wisecleaner.com/wise-care-365.html
- https://www.techspot.com/news/77949-ccleaner-could-install-avast-anti-virus-without-permission.html
- https://www.itpro.com/security/32125/should-you-stop-using-ccleaner
- https://alternativeto.net/software/ccleaner/about
- https://trends.daisyui.com/ui-design-trends-2026/
- https://barrettmedia.com/2026/01/21/graphic-design-for-video-games-trends-players-notice-in-2026/
