"""Genera los iconos de FIRMATH (WinUI y MAUI) a partir de los SVG de esta carpeta.

Uso (desde cualquier sitio):  python tools/iconos/generar-iconos.py
Requisitos: Python 3 y Pillow. No hace falta rasterizador de SVG: los dos SVG solo usan un
rect redondeado, un circulo y un path con M/C/L/Z absolutos, que se trazan aqui con supermuestreo.

Salidas:
  src/Firmath.App.WinUI/Assets/*.png        logos MSIX (escalas 100-400 y targetsize)
  src/Firmath.App.WinUI/Assets/AppIcon.ico  copia de firmath.ico (la usa tambien la ShellExtension)
  src/Firmath.App.Maui/Resources/AppIcon/appicon.svg             fondo tinta liso (capa de fondo del icono adaptable)
  src/Firmath.App.Maui/Resources/AppIcon/appicon_foreground.svg  pluma+firma sin fondo (capa de primer plano)
  src/Firmath.App.Maui/Resources/Splash/splash.svg               idem, para la pantalla de inicio
"""
import re
import shutil
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw

RAIZ = Path(__file__).resolve().parents[2]
AQUI = Path(__file__).resolve().parent
WINUI = RAIZ / "src/Firmath.App.WinUI/Assets"
MAUI = RAIZ / "src/Firmath.App.Maui/Resources"
TINTA = (0x1E, 0x2C, 0x6E)
PAPEL = (0xF8, 0xF5, 0xEE)
LADO = 1024.0
RADIO = 200.0


def subrutas(d):
    """Contornos del path; cada uno es una lista de puntos (curvas aplanadas)."""
    tokens = re.findall(r"[MCLZ]|-?\d+\.?\d*(?:e-?\d+)?", d)
    contornos, actual, i, p = [], [], 0, (0.0, 0.0)
    while i < len(tokens):
        c = tokens[i]
        i += 1
        if c == "M":
            if actual:
                contornos.append(actual)
            p = (float(tokens[i]), float(tokens[i + 1]))
            i += 2
            actual = [p]
        elif c == "L":
            p = (float(tokens[i]), float(tokens[i + 1]))
            i += 2
            actual.append(p)
        elif c == "C":
            x1, y1, x2, y2, x, y = map(float, tokens[i:i + 6])
            i += 6
            for k in range(1, 9):
                t = k / 8
                u = 1 - t
                actual.append((u**3 * p[0] + 3 * u * u * t * x1 + 3 * u * t * t * x2 + t**3 * x,
                               u**3 * p[1] + 3 * u * u * t * y1 + 3 * u * t * t * y2 + t**3 * y))
            p = (x, y)
    if actual:
        contornos.append(actual)
    return contornos


def leer_svg(nombre):
    texto = (AQUI / nombre).read_text(encoding="utf-8")
    d = re.search(r'<path[^>]*\sd="([^"]+)"', texto).group(1)
    circulo = re.search(r'<circle cx="([\d.]+)" cy="([\d.]+)" r="([\d.]+)"', texto)
    return texto, subrutas(d), tuple(map(float, circulo.groups())) if circulo else None


def mascara_glifo(contornos, circulo, n):
    """Relleno even-odd (fill-rule del SVG): cada contorno se combina con XOR."""
    k = n / LADO
    total = Image.new("L", (n, n), 0)
    for c in contornos:
        m = Image.new("L", (n, n), 0)
        ImageDraw.Draw(m).polygon([(x * k, y * k) for x, y in c], fill=255)
        total = ImageChops.difference(total, m)
    if circulo:
        cx, cy, r = circulo
        ImageDraw.Draw(total).ellipse([(cx - r) * k, (cy - r) * k, (cx + r) * k, (cy + r) * k], fill=255)
    return total


FONDO_SVG = ('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1024 1024" width="1024" height="1024">\n'
             '  <rect width="1024" height="1024" fill="#1E2C6E"/>\n</svg>\n')

_cache = {}


def icono(nombre, tam):
    """Icono cuadrado tam x tam (RGBA): fondo tinta redondeado y dibujo en papel."""
    clave = (nombre, tam)
    if clave in _cache:
        return _cache[clave]
    _, cont, circ = leer_svg(nombre)
    ss = max(2, min(8, 4096 // tam))
    n = tam * ss
    glifo = mascara_glifo(cont, circ, n)
    alfa = Image.new("L", (n, n), 0)
    ImageDraw.Draw(alfa).rounded_rectangle([0, 0, n - 1, n - 1], radius=RADIO / LADO * n, fill=255)
    base = Image.new("RGB", (n, n), TINTA)
    base.paste(Image.new("RGB", (n, n), PAPEL), mask=glifo)
    img = base.convert("RGBA")
    img.putalpha(alfa)
    img = img.resize((tam, tam), Image.LANCZOS)
    _cache[clave] = img
    return img


def logo_cuadrado(tam):
    # 16-40 px: version pequena (sin firma); de 48 en adelante, la grande.
    return icono("firmath-icon-pequeno.svg" if tam <= 40 else "firmath-icon-grande.svg", tam)


def lienzo(ancho, alto, frac):
    """Fondo tinta con el icono centrado, de alto frac * alto."""
    lado = max(16, round(alto * frac))
    im = Image.new("RGBA", (ancho, alto), TINTA + (255,))
    im.alpha_composite(logo_cuadrado(lado), ((ancho - lado) // 2, (alto - lado) // 2))
    return im


def guardar(img, ruta):
    ruta.parent.mkdir(parents=True, exist_ok=True)
    img.save(ruta, optimize=True)


def main():
    escalas = {100: 1.0, 125: 1.25, 150: 1.5, 200: 2.0, 400: 4.0}

    def s(base, e):
        return round(base * escalas[e])

    for e in escalas:
        guardar(logo_cuadrado(s(44, e)), WINUI / f"Square44x44Logo.scale-{e}.png")
        guardar(logo_cuadrado(s(150, e)), WINUI / f"Square150x150Logo.scale-{e}.png")
        guardar(logo_cuadrado(s(50, e)), WINUI / f"StoreLogo.scale-{e}.png")
        guardar(lienzo(s(310, e), s(150, e), 0.8), WINUI / f"Wide310x150Logo.scale-{e}.png")
        guardar(lienzo(s(620, e), s(300, e), 0.5), WINUI / f"SplashScreen.scale-{e}.png")
        guardar(logo_cuadrado(s(24, e)), WINUI / f"LockScreenLogo.scale-{e}.png")
    guardar(logo_cuadrado(50), WINUI / "StoreLogo.png")
    for t in (16, 24, 32, 48, 256):
        im = logo_cuadrado(t)
        guardar(im, WINUI / f"Square44x44Logo.targetsize-{t}.png")
        guardar(im, WINUI / f"Square44x44Logo.targetsize-{t}_altform-unplated.png")
    for t in (24, 48):
        guardar(logo_cuadrado(t), WINUI / f"Square44x44Logo.targetsize-{t}_altform-lightunplated.png")
    shutil.copyfile(AQUI / "firmath.ico", WINUI / "AppIcon.ico")

    # MAUI: el mismo dibujo sin el rectangulo de fondo; el color de fondo lo pone el csproj.
    texto, _, _ = leer_svg("firmath-icon-grande.svg")
    sin_fondo = re.sub(r"\s*<rect[^>]*/>", "", texto)
    for carpeta in ("AppIcon", "Splash"):
        (MAUI / carpeta).mkdir(parents=True, exist_ok=True)
    (MAUI / "AppIcon/appicon_foreground.svg").write_text(sin_fondo, encoding="utf-8")
    (MAUI / "AppIcon/appicon.svg").write_text(FONDO_SVG, encoding="utf-8")
    (MAUI / "Splash/splash.svg").write_text(sin_fondo, encoding="utf-8")


if __name__ == "__main__":
    sys.exit(main())
