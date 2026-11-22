"""Scanner anti-vicios de IA (catalogo: docs/branding/ANTI-IA-VICIOS.md).

Varre docs/ui-codex/v2/rascunhos/*.html e docs/ui-codex/v2/tokens.css e aponta arquivo:linha:coluna
dos vicios detectaveis por texto. Uso:   python -I tools/anti_ia_scan.py [--so ID,ID] [--lista]
Saida: tabela; exit 1 se houver achado. Sem dependencia externa. So le arquivos.
Limite conhecido: telas montadas por JavaScript (innerHTML) so aparecem aqui pelo codigo-fonte; o que so existe
na captura (ver ANTI-IA-RUBRICA-BLOCO.md, perguntas P1 a P14) continua com o revisor.
"""
import html
import pathlib
import re
import sys
from html.parser import HTMLParser

RAIZ = pathlib.Path(__file__).resolve().parent.parent
V2 = RAIZ / "docs" / "ui-codex" / "v2"
TOKENS = V2 / "tokens.css"

# Tokens aprovados que PODEM conter sombra/brilho (definicao em tokens.css).
TOKENS_COM_SOMBRA = ("--glow-live", "--shadow-float", "--bevel-up", "--bevel-down", "--focus", "--shadow-rest")
FONTES_OK = ("chakra petch", "bahnschrift", "var(--font)", "inherit", "sans-serif")
MARKETING = (
    r"eleve\b", r"transforme", r"descomplique", r"potencialize", r"turbine", r"acelere", r"revolucion", r"incr[ií]vel",
    r"poderos[oa]", r"sem esfor[cç]o", r"pr[oó]ximo n[ií]vel", r"experi[eê]ncia (?:única|premium|incr)", r"o melhor",
    r"seamless", r"unlock", r"supercharge", r"effortless", r"elevate", r"empower", r"leverage", r"\bboost\b",
    r"powered by ai", r"alimentado por ia", r"inteligente", r"m[aá]ximo desempenho garantido", r"\bsuper\b",
    r"limpeza profunda", r"libere todo", r"domine", r"destrave", r"em segundos", r"1 clique", r"um clique",
)
PLACEHOLDER = r"lorem|ipsum|john doe|jane doe|acme|techcorp|\bfoo\b|\bbar\b|placeholder|\bteste\b|exemplo de texto|texto aqui"
LIB_ICONES = r"lucide|feather|heroicons|material-icons|material symbols|fontawesome|font-awesome|\bfa-[a-z]|phosphor|bootstrap-icons|ionicons"
FONTES_IA = r"\binter\b|roboto|open sans|space grotesk|geist|instrument serif|poppins|montserrat|orbitron|rajdhani|audiowide|exo 2|saira|oxanium|share tech|press start|bebas"
# gradiente: so a hachura de zona bloqueada (repeating-linear-gradient com tokens --hazard) e permitida.
HAZARD_OK = re.compile(r"repeating-linear-gradient\(\s*45deg.*var\(--hazard-a\).*var\(--hazard-b\)", re.I)

ACHADOS = []  # (id, arquivo, linha, coluna, trecho, motivo)


def add(i, f, ln, col, trecho, motivo):
    ACHADOS.append((i, f, ln, col, re.sub(r"\s+", " ", trecho).strip()[:70], motivo))


def pos(texto, indice):
    ln = texto.count("\n", 0, indice) + 1
    col = indice - (texto.rfind("\n", 0, indice) + 1) + 1
    return ln, col


def varre(f, texto, regex, i, motivo, flags=re.I, filtro=None):
    for m in re.finditer(regex, texto, flags):
        if filtro and not filtro(m, texto):
            continue
        ln, col = pos(texto, m.start())
        add(i, f, ln, col, texto[m.start():m.end() + 30], motivo)


def dentro_de_script(texto, idx):
    a = texto.rfind("<script", 0, idx)
    return a != -1 and texto.rfind("</script>", 0, idx) < a


def so_css(m, t):  # fora de <script>/<body> texto: aceita style e <style>
    return not dentro_de_script(t, m.start())


class Arvore(HTMLParser):
    """Monta arvore minima para achar irmaos identicos (LAY-01)."""
    VOID = {"br", "img", "input", "meta", "link", "hr", "path", "circle", "rect", "line", "polygon", "polyline", "use", "stop"}

    def __init__(self):
        super().__init__(convert_charrefs=True)
        self.raiz = {"t": "root", "c": "", "k": [], "l": 1}
        self.pilha = [self.raiz]

    def handle_starttag(self, tag, attrs):
        d = dict(attrs)
        n = {"t": tag, "c": d.get("class", ""), "k": [], "l": self.getpos()[0], "id": d.get("id", "")}
        self.pilha[-1]["k"].append(n)
        if tag not in self.VOID:
            self.pilha.append(n)

    def handle_endtag(self, tag):
        for i in range(len(self.pilha) - 1, 0, -1):
            if self.pilha[i]["t"] == tag:
                del self.pilha[i:]
                break


def forma(n):
    return (n["t"], n["c"], tuple(forma(k) for k in n["k"]))


def irmaos_identicos(f, texto):
    p = Arvore()
    p.feed(texto)

    def anda(n):
        ks = [k for k in n["k"] if k["t"] not in ("svg", "span", "i", "b", "strong", "small", "li", "option", "button", "tr", "td", "th", "script", "style", "path", "symbol", "defs")]
        i = 0
        while i < len(ks):
            j = i
            while j + 1 < len(ks) and forma(ks[j + 1]) == forma(ks[i]) and ks[i]["k"]:
                j += 1
            if j - i + 1 >= 3:
                add("LAY-01", f, ks[i]["l"], 1, f"<{ks[i]['t']} class=\"{ks[i]['c']}\"> x{j - i + 1}", "3 ou mais irmaos com a mesma estrutura (cartoes identicos)")
            i = j + 1
        for k in n["k"]:
            anda(k)
    anda(p.raiz)


def scan_css_html(f, texto):
    # COR-01/02: gradientes
    for m in re.finditer(r"(linear|radial|conic|repeating-linear|repeating-radial)-gradient\([^;}]*", texto, re.I):
        if dentro_de_script(texto, m.start()) and "style" not in texto[max(0, m.start() - 80):m.start()]:
            pass
        trecho = m.group(0)
        if HAZARD_OK.search(trecho):
            continue
        ln, col = pos(texto, m.start())
        roxo = re.search(r"#(6366f1|8b5cf6|7c3aed|667eea|764ba2|a855f7|9333ea|3b82f6)|purple|violet|indigo", trecho, re.I)
        add("COR-01" if roxo else "COR-02", f, ln, col, trecho, "gradiente roxo/azul" if roxo else "gradiente decorativo (so hachura --hazard e permitida)")
    varre(f, texto, r"background-clip:\s*text|-webkit-text-fill-color:\s*transparent", "COR-02", "texto com gradiente/clip")
    # COR-03: brilho, sombra difusa, vidro
    varre(f, texto, r"backdrop-filter|filter:\s*[^;}]*blur\(", "COR-05", "vidro fosco / desfoque decorativo")
    varre(f, texto, r"text-shadow\s*:", "COR-03", "text-shadow (neon)")
    varre(f, texto, r"drop-shadow\(", "COR-03", "drop-shadow (brilho)")
    for m in re.finditer(r"box-shadow\s*:\s*([^;}]+)", texto, re.I):
        v = m.group(1)
        sem_vars = re.sub(r"var\((--[a-z0-9-]+)\)", lambda x: "" if x.group(1) in TOKENS_COM_SOMBRA else x.group(0), v)
        if re.search(r"\d+(?:px)?\s+\d+(?:px)?\s+\d+px", sem_vars) or re.search(r"rgba?\(|hsla?\(", v):
            ln, col = pos(texto, m.start())
            add("COR-03", f, ln, col, m.group(0), "sombra/brilho literal fora dos tokens (--shadow-float, --glow-live, --bevel-*)")
    # raio de pilula / liso
    varre(f, texto, r"border-radius\s*:\s*(?:9{3,}|50%|100px|\d{2,}px)", "LAY-04", "raio grande/pilula (cartao liso ou chave iOS)")
    for m in re.finditer(r"border-radius\s*:\s*([^;}]+)", texto, re.I):
        if not re.fullmatch(r"\s*(var\(--r-[a-z]+\)|0|inherit)(\s+(var\(--r-[a-z]+\)|0))*\s*", m.group(1)) and not re.search(r"9{3,}|50%|\d{2,}px", m.group(1)):
            ln, col = pos(texto, m.start())
            add("TOK-01", f, ln, col, m.group(0), "raio literal fora de --r-*")
    # tipografia
    for m in re.finditer(r"font-family\s*:\s*([^;}]+)", texto, re.I):
        v = m.group(1).lower().replace('"', "").replace("'", "")
        if not all(any(x in p.strip() for x in FONTES_OK) for p in v.split(",")):
            ln, col = pos(texto, m.start())
            add("TIP-01", f, ln, col, m.group(0), "fonte fora de Chakra Petch (var(--font))")
    varre(f, texto, FONTES_IA, "TIP-02", "fonte-padrao de IA ou de 'sci-fi' gamer", filtro=lambda m, t: "font" in t[max(0, m.start() - 60):m.start()].lower() or "googleapis" in t[max(0, m.start() - 60):m.start()])
    varre(f, texto, r"https?://[^\s\"')]+\.(?:woff2?|ttf|otf|css)|fonts\.googleapis|cdn\.|unpkg\.com|jsdelivr", "TIP-01", "recurso de rede (fonte/CDN)")
    # cor: hex solto
    tok = set(h.lower() for h in re.findall(r"#[0-9a-fA-F]{6}\b", TOKENS.read_text(encoding="utf-8")))
    for m in re.finditer(r"#[0-9a-fA-F]{3,8}\b", texto):
        h = m.group(0).lower()
        ctx = texto[max(0, m.start() - 40):m.start()]
        if re.search(r"&$|href=\"$|&#$", ctx) or dentro_de_script(texto, m.start()) and "rgb" in ctx.lower():
            continue
        ln, col = pos(texto, m.start())
        add("COR-04", f, ln, col, texto[max(0, m.start() - 20):m.end()], "hex fora de var(--token)" + ("" if h in tok else " e fora dos tokens"))
    varre(f, texto, r"\b(?:rgba?|hsla?)\(", "COR-04", "rgb()/hsl() literal (amostra de teclado RGB e dado)", filtro=lambda m, t: "DADOS" not in t[max(0, m.start() - 200):m.start()] and not dentro_de_script(t, m.start()))
    # laundering de token (B5 burlada por aritmetica)
    varre(f, texto, r"calc\(\s*\(?\s*var\((--[a-z0-9-]+)\)\s*-\s*var\(\1\)\s*\)?", "TOK-02", "calc que se anula (0 disfarcado de token)")
    varre(f, texto, r"calc\([^;{}]*var\(--s-\d\)\s*[-+][^;{}]*var\(--(?:s|w)-\d\)[^;{}]*\/\s*\d|calc\([^;{}]*\*\s*\.\d+", "TOK-03", "valor fracionado derivado de tokens (token falso por aritmetica)")
    varre(f, texto, r"style=\"[^\"]*\d+(?:\.\d+)?px", "TOK-01", "px solto em style inline", filtro=lambda m, t: "viewBox" not in t[m.start():m.end() + 40])
    # estado, controles nativos, dingbats
    varre(f, texto, r"<select\b|type=[\"']?(?:checkbox|radio|range)\b|\balert\(|\bconfirm\(|\bprompt\(", "NAT-01", "controle/dialogo nativo")
    varre(f, texto, r"\btitle=\"", "NAT-02", "tooltip por atributo title (nativo)", filtro=lambda m, t: not re.match(r"<(?:title|svg)", t[max(0, m.start() - 12):m.start()].lstrip()))
    varre(f, texto, r"::?(?:before|after)\s*\{[^}]*content:\s*\"\"[^}]*width:\s*var\(--s-[12]\)[^}]*height:\s*var\(--s-[12]\)[^}]*border:", "NAT-03", "quadradinho com contorno como ::before = caixa de marcar disfarcada (A7)")
    varre(f, texto, r"left:\s*0;\s*top:\s*0;\s*bottom:\s*0;\s*width:\s*(?:var\(--w-bold\)|\d+px)|border-(?:left|right):\s*(?:var\(--w-bold\)|[3-9]px)", "LAY-07", "listra lateral colorida (C12)")
    varre(f, texto, r"(?:^|[}\s,])button\s*\{[^}]*box-shadow:\s*var\(--bevel-up\)", "GAM-09", "bevel (falso relevo) em TODO botao: o relevo e so da chave")
    varre(f, texto, r"text-align:\s*center", "LAY-03", "texto centralizado (conte: mais de 3 por arquivo = tudo centralizado)")
    varre(f, texto, r"@keyframes\s+(?:[a-z-]*(?:pulse|glitch|shimmer|bounce|blink|scan|float|glow|wiggle|ping)[a-z-]*)", "MOV-03", "animacao de pulso/glitch/flutuar decorativa")
    varre(f, texto, r"animation[^;}]*(?:pulse|glitch|shimmer|bounce|float|glow)", "MOV-03", "animacao decorativa em uso")
    varre(f, texto, r"cubic-bezier\(", "MOV-01", "curva literal (use --e-*)", filtro=lambda m, t: True)
    varre(f, texto, r"transition\s*:\s*all\b|transition-timing-function:\s*(?:ease|linear)\b|transition[^;}]*\s(?:ease|linear)\s*[;}]", "MOV-02", "transition: all / ease / linear")
    varre(f, texto, r"transition[^;}]*\b(?:width|height)\b|animation[^;}]*\b(?:width|height)\b", "MOV-04", "anima largura/altura (layout)")
    varre(f, texto, LIB_ICONES, "ICO-02", "biblioteca de icones generica")
    varre(f, texto, r"clip-path:\s*polygon\([^)]*\)", "GAM-03", "polygon literal (use --clip-*)", filtro=lambda m, t: "var(--" not in m.group(0))
    varre(f, texto, r"hexagon|hex-grid|hex-pattern|polygon\(\s*50%\s+0%\s*,\s*100%\s+25%", "GAM-02", "hexagono como textura/decoracao (a porca da marca e o unico hexagono)")
    varre(f, texto, r"particles?|canvas[^>]*background|scanline|crt|matrix-rain|vignette", "GAM-07", "particulas/scanlines/CRT/vinheta")
    # texto: marketing, placeholder, emoji, travessao, numeros redondos
    corpo = re.sub(r"<(script|style)\b.*?</\1>", lambda m: re.sub(r"[^\n]", " ", m.group(0)), texto, flags=re.S | re.I)
    corpo_t = re.sub(r"<[^>]+>", lambda m: re.sub(r"[^\n]", " ", m.group(0)), corpo)
    corpo_t = html.unescape(corpo_t) if len(html.unescape(corpo_t)) == len(corpo_t) else corpo_t
    for pat in MARKETING:
        varre(f, corpo_t, pat, "TXT-01", "texto de marketing / verbo vazio")
    varre(f, corpo_t, PLACEHOLDER, "DAD-02", "texto/nome de preenchimento")
    varre(f, corpo_t, r"[—–]|(?<=\w) -- (?=\w)", "TXT-02", "travessao/meia-risca no texto (C13)")
    varre(f, corpo_t, r"!{1,}(?=\s|$|<)", "TXT-05", "ponto de exclamacao")
    varre(f, corpo_t, r"\b\d{1,3}[.,]000\+?\s*(?:usu|client|dowload|download|pc|m[aá]quin)|\b(?:100|99|95|90)\s?%\s*(?:otimiz|satisf|limp|seguro|garant)|\+\s?\d{2,3}\s?%|\b\d{2,3}\s?%\s*(?:mais|menos|faster|more)", "DAD-03", "numero redondo/percentual de ganho sem leitura (C8, A8)")
    varre(f, corpo_t, r"(?:ganho|melhora|aument\w+|reduz\w+|libera\w*)\s+(?:de\s+)?(?:at[eé]\s+)?\d+\s?(?:%|fps|gb|mb|°c|c\b)", "DAD-03", "afirma ganho numerico (A8: so com leitura)")
    varre(f, corpo_t, r"\b(?:score|pontua[cç][aã]o|nota de sa[uú]de|sa[uú]de do (?:pc|sistema)|\d{1,3}\s?/\s?100)\b", "OTI-04", "score/pontuacao de saude")
    varre(f, corpo_t, r"\b(?:ameaça|ameaca|amea[cç]as|virus|v[ií]rus|infectad|risco cr[ií]tico|perigo|urgente|erros? encontrad|problemas? encontrad|limpar registro|registro (?:sujo|quebrado)|escudo)\b", "OTI-05", "copy de medo / ameaca / escudo / registro")
    varre(f, corpo_t, r"\b(?:otimizar tudo|otimizar agora|limpar tudo|reparar tudo|corrigir tudo|one[- ]click|boost)\b", "OTI-02", "botao unico 'otimizar tudo' / boost")
    # emoji e dingbats (inclui entidades numericas)
    bruto = texto
    for m in re.finditer(r"&#(x[0-9a-fA-F]+|\d+);|[^\x00- ‐-‧‰-⃿℀-↏−•…×→↑↓]", bruto):
        try:
            cp = int(m.group(1)[1:], 16) if m.group(1) and m.group(1).startswith("x") else int(m.group(1)) if m.group(1) else ord(m.group(0))
        except ValueError:
            continue
        if cp < 0x2190 or cp in (0x27, 0x22, 0xB0, 0x2192) or 0x2200 <= cp <= 0x22FF and cp in (0x2212, 0x00D7):
            continue
        if cp in (0x2022, 0xB7):
            continue
        if 0x2190 <= cp <= 0x2BFF or 0x1F000 <= cp <= 0x1FAFF or 0xFE00 <= cp <= 0xFE0F:
            ln, col = pos(bruto, m.start())
            add("ICO-01" if cp >= 0x1F000 else "ICO-05", f, ln, col, bruto[m.start():m.end() + 12], f"emoji/dingbat U+{cp:04X} como icone (C1)")
    irmaos_identicos(f, texto)


def scan_tokens(f, texto):
    varre(f, texto, r"-gradient\(", "COR-02", "gradiente em token")
    varre(f, texto, r"backdrop-filter|text-shadow|drop-shadow|blur\(", "COR-05", "vidro/brilho em token")
    varre(f, texto, r"font-family\s*:\s*(?!\s*\"Chakra Petch\")[^;]*", "TIP-01", "font-family que nao e Chakra Petch/--font",
          filtro=lambda m, t: "Chakra Petch" not in m.group(0) and "var(--font)" not in m.group(0))
    varre(f, texto, r"(--[a-z0-9-]*(?:neon|glow|blur|gradient|purple|violet|indigo|cyan)[a-z0-9-]*)\s*:", "COR-03", "token de brilho/gradiente novo (so --glow-live e permitido)",
          filtro=lambda m, t: m.group(1) != "--glow-live")
    for m in re.finditer(r"(--[a-z0-9-]+)\s*:\s*(#[0-9a-fA-F]{6})", texto):
        h = m.group(2)
        r, g, b = int(h[1:3], 16), int(h[3:5], 16), int(h[5:7], 16)
        if (r in (0, 255) and g in (0, 255) and b in (0, 255)) and m.group(1) != "--stage":
            ln, col = pos(texto, m.start())
            add("COR-05", f, ln, col, m.group(0), "preto/branco puro fora de --stage")
        if b > r + 60 and b > g and r > 40 and g < b:  # azul/roxo dominante
            ln, col = pos(texto, m.start())
            add("COR-01", f, ln, col, m.group(0), "token de cor azul/roxo (paleta aprovada e quente)")


def main():
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    args = sys.argv[1:]
    if "--lista" in args:
        print(__doc__)
        return 0
    so = set()
    if "--so" in args:
        so = set(args[args.index("--so") + 1].upper().split(","))
    for p in sorted((V2 / "rascunhos").glob("*.html")):
        scan_css_html(p.name, p.read_text(encoding="utf-8", errors="replace"))
    scan_tokens("tokens.css", TOKENS.read_text(encoding="utf-8"))
    # LAY-03: so vira achado se passar de 3 por arquivo
    cont = {}
    for a in ACHADOS:
        if a[0] == "LAY-03":
            cont[a[1]] = cont.get(a[1], 0) + 1
    res, vistos = [], set()
    for a in ACHADOS:
        if a[0] == "LAY-03" and cont[a[1]] <= 3:
            continue
        if so and a[0] not in so:
            continue
        k = a[:4]
        if k in vistos:
            continue
        vistos.add(k)
        res.append(a)
    res.sort(key=lambda a: (a[0], a[1], a[2]))
    print(f"{'ID':7} {'arquivo:linha:col':32} {'achado':72} motivo")
    for i, f, ln, col, t, mot in res:
        print(f"{i:7} {f + ':' + str(ln) + ':' + str(col):32} {t:72} {mot}")
    por = {}
    for a in res:
        por[a[0]] = por.get(a[0], 0) + 1
    print("\nTotal:", len(res), "achado(s)", "|", ", ".join(f"{k}={v}" for k, v in sorted(por.items())) or "nenhum")
    return 1 if res else 0


if __name__ == "__main__":
    sys.exit(main())
