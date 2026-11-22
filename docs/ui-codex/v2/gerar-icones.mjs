// Gera assets/*-icone-*.svg com as cores lidas de tokens.css (B5: nenhuma cor literal escrita a mao).
// Motivo: --makeicon (App.xaml.cs) so entende fill="#RRGGBB" literal em <path>; var() nao atravessa <img>/WPF.
// Uso: node gerar-icones.mjs   (le tokens.css, escreve assets/). Geometria: marca aprovada, escala uniforme (F5).
import { readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
const aqui = dirname(fileURLToPath(import.meta.url));
const css = readFileSync(join(aqui, 'tokens.css'), 'utf8');
const tok = n => { const m = css.match(new RegExp('--' + n + ': *(#[0-9A-Fa-f]{6})')); if (!m) throw new Error('token ausente: --' + n); return m[1].toUpperCase(); };
const ink = tok('ink'), paper = tok('paper'), brasa = tok('brasa'), latao = tok('latao');

// ---- PredatorForge: porca hexagonal + ventoinha de tres pas (assets/marca-predatorforge-aprovada.svg) ----
const marca = 'M128.0 24.0 L218.1 76.0 L218.1 180.0 L128.0 232.0 L37.9 180.0 L37.9 76.0 Z M147.1 117.0 A60 60 0 0 1 193.4 118.8 A66 66 0 0 1 168.6 180.0 A44 44 0 0 0 147.1 139.0 A22 22 0 0 0 147.1 117.0 Z M128.0 150.0 A60 60 0 0 1 103.3 189.2 A66 66 0 0 1 62.6 137.2 A44 44 0 0 0 108.9 139.0 A22 22 0 0 0 128.0 150.0 Z M108.9 117.0 A60 60 0 0 1 87.4 76.0 A66 66 0 0 1 152.7 66.8 A44 44 0 0 0 128.0 106.0 A22 22 0 0 0 108.9 117.0 Z';
const pos = 'translate(14.7692307692 14.7692307692) scale(.8846153846)';   // 256 * 0.8846 = 226.5 de marca, margem 14.77
// base chanfrada: cortes a 45 graus em cima/esquerda e embaixo/direita (assinatura B4), raio pequeno nos outros dois cantos
const base = 'M22 0H246A10 10 0 0 1 256 10V234L234 256H10A10 10 0 0 1 0 246V22Z';
const svg = (label, corpo) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 256 256" role="img" aria-label="${label}">${corpo}</svg>\n`;
const pf = (cor) => `<path fill="${cor}" fill-rule="evenodd" transform="${pos}" d="${marca}"/>`;
const saida = {
  'pf-icone-mestre.svg': svg('PredatorForge', `<path fill="${ink}" d="${base}"/>` + pf(brasa)),
  'pf-icone-pequeno.svg': svg('PredatorForge', `<path fill="${ink}" d="${base}"/>` + pf(brasa)),   // F5: mesma geometria em todos os tamanhos
  'pf-icone-mono-claro.svg': svg('PredatorForge', pf(paper)),
  'pf-icone-mono-escuro.svg': svg('PredatorForge', pf(ink)),
};

// ---- FrameForge: quadro forjado (rodada 1; ver assets/ff-icone-*.svg e rascunhos/ff-icone.html) ----
const ff = 'M24 56H256V176L232 200H0V80ZM32 72 16 88V184H224L240 168V72Z M80 88H192V112H112V128H176L160 152H112V176H80Z';
const ffsvg = cor => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 256 256" role="img" aria-label="FrameForge"><path fill="${cor}" fill-rule="evenodd" d="${ff}"/></svg>\n`;
saida['ff-icone-mestre.svg'] = ffsvg(latao);
saida['ff-icone-mono-claro.svg'] = ffsvg(paper);
saida['ff-icone-mono-escuro.svg'] = ffsvg(ink);

for (const [nome, txt] of Object.entries(saida)) { writeFileSync(join(aqui, 'assets', nome), txt); console.log('escrito assets/' + nome); }
