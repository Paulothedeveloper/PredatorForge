"""Gate de aprovacao da implementacao: captura do exe real x mock aprovado, julgada por uma sessao
`codex exec` separada, somente leitura. Uso:
  python -I tools/gate_codex.py <tela> <rodada> <mock.png> <real.png> [<real2.png> ...]
Gera docs/evidencias/aprovacoes/<tela>-r<rodada>-lado-a-lado.png e <tela>-r<rodada>-veredito.md.
Nada de segredo ou dado pessoal e enviado: so imagens do app em modo demonstracao e a rubrica."""
import subprocess, sys, os, pathlib
from PIL import Image, ImageDraw

root = pathlib.Path(__file__).resolve().parent.parent
tela, rodada, mock, *reais = sys.argv[1:]
outdir = root / "docs" / "evidencias" / "aprovacoes"
outdir.mkdir(parents=True, exist_ok=True)

def fit(im, w):
    return im.resize((w, int(im.height * w / im.width)))
mock_im = Image.open(mock).convert("RGB")
imgs = []
for i, r in enumerate(reais):
    real = Image.open(r).convert("RGB")
    w = 1100
    a, b = fit(mock_im, w), fit(real, w)
    h = max(a.height, b.height) + 28
    canvas = Image.new("RGB", (w * 2 + 12, h), (40, 40, 40))
    d = ImageDraw.Draw(canvas)
    d.text((6, 6), "MOCK APROVADO", fill=(255, 255, 255)); d.text((w + 18, 6), f"EXE REAL ({pathlib.Path(r).name})", fill=(255, 255, 255))
    canvas.paste(a, (0, 28)); canvas.paste(b, (w + 12, 28))
    p = outdir / f"{tela}-r{rodada}-lado-a-lado-{i+1}.png"
    canvas.save(p); imgs.append(p)

rubrica = (root / "docs" / "ui-codex" / "v2" / "RUBRICA-APROVACAO.md").read_text(encoding="utf-8")
prompt = f"""Voce e o REVISOR adversarial de uma IMPLEMENTACAO de interface (WPF) do programa PredatorForge, tela "{tela}", rodada {rodada}.
Nao implementou nada e nao conhece quem implementou. Seu trabalho e achar motivo para REPROVAR; na duvida, reprove.
As imagens anexas sao pares lado a lado: a ESQUERDA o mock aprovado, a DIREITA o programa real rodando (modo demonstracao, sem dados pessoais).
Julgue DUAS coisas: (1) fidelidade ao mock (forma, proporcao, hierarquia, estados, textos, numeros, cores, chanfros, tipografia; cada diferenca visivel e um achado);
(2) a rubrica abaixo, aplicada ao programa real (A, B, C, D, E; onde o criterio so se aplica a mock e nao a esta tela, escreva "n/a" com o motivo).
Procure sobreposicao, texto cortado, controle nativo de Windows, fonte errada, estado faltando, numero inventado, cara de IA.
Responda em portugues: tabela criterio | PASSA/REPROVA/n-a | evidencia (qual imagem, qual regiao); linha unica `VEREDITO: APROVADO` ou `VEREDITO: REPROVADO`; lista numerada de correcoes (o que mudar e onde). Voce nao edita arquivos.

=== RUBRICA ===
{rubrica}
"""
out = outdir / f"{tela}-r{rodada}-veredito.md"
cmd = ["codex", "exec", "-s", "read-only", "--skip-git-repo-check", "--ephemeral", "-C", str(outdir), "-o", str(out)]
for p in imgs: cmd += ["-i", str(p)]
cmd += ["-"]
r = subprocess.run(cmd, input=prompt, text=True, encoding="utf-8", capture_output=True, timeout=1500)
print("exit", r.returncode)
if r.returncode != 0: print(r.stderr[-1500:])
print(out.read_text(encoding="utf-8")[-600:] if out.exists() else "sem saida")
