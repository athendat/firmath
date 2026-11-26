"""Genera las imagenes del asistente de Inno Setup para FIRMATH, en tema claro y oscuro y en todas las escalas de DPI.

Uso (desde cualquier sitio):  python tools/instalador-windows/generar-imagenes.py
Requisitos: Python 3 y Pillow. Parte del logo MSIX (Square150x150Logo.scale-400.png), de la fuente Fraunces de la app y
del isotipo de Athendat (el mismo Path que la Bienvenida), asi que conviene volver a ejecutarlo si cambian
(tools/iconos/generar-iconos.py, src/Firmath.App.WinUI/Vistas/BienvenidaPage.xaml).

Los colores son los tokens de los temas de la app: Papel (claro) y Papel nocturno (oscuro), en
src/Firmath.App.WinUI/Temas/Papel.xaml y PapelNocturno.xaml. Si cambian alli, cambielos aqui y en FIRMATH.iss.

Salidas (tools/instalador-windows/imagenes/), <tema> = claro | oscuro:
  asistente-<tema>-<escala>.png   panel lateral de las paginas de bienvenida y final (202x386 al 100 %)
  icono-<tema>-<escala>.png       icono de la cabecera de las demas paginas (58x58 al 100 %)
  athendat-<tema>-<px>.png        isotipo de Athendat del credito «Desarrollado por Athendat» (14 px al 100 %)
"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

RAIZ = Path(__file__).resolve().parents[2]
ASSETS = RAIZ / "src/Firmath.App.WinUI/Assets"
SALIDA = Path(__file__).resolve().parent / "imagenes"

# Tokens de Papel.xaml y PapelNocturno.xaml.
CLARO = {
    "fondo": (0x1E, 0x2C, 0x6E),      # tinta
    "pluma": (0xF8, 0xF5, 0xEE),      # papel
    "titulo": (0xFF, 0xFD, 0xF8),     # sobre-tinta
    "subtitulo": (0xDD, 0xE2, 0xF2),  # tinta-lavada
    "filete": (0x3D, 0x4C, 0x9B),     # tinta-media
    "azulejo": (0x1E, 0x2C, 0x6E),    # tinta
    "athendat": (0x3A, 0x0C, 0xA3),   # athendat-marca
}
OSCURO = {
    "fondo": (0x1C, 0x1F, 0x2B),      # papel-hoja
    "pluma": (0x9F, 0xB0, 0xF0),      # tinta
    "titulo": (0xEC, 0xE8, 0xDF),     # grafito
    "subtitulo": (0xA3, 0xA2, 0xAA),  # grafito-suave
    "filete": (0x2E, 0x32, 0x42),     # pliegue
    "azulejo": (0x2A, 0x31, 0x56),    # tinta-lavada
    "athendat": (0x4C, 0xC9, 0xF0),   # athendat-marca
}
TEMAS = {"claro": CLARO, "oscuro": OSCURO}

# Tamaño del area de cada imagen en Inno Setup 6.6+ (con la fuente y WizardSizePercent por omision), por escala.
PANEL = {100: (202, 386), 125: (269, 515), 150: (336, 643), 175: (403, 772), 200: (430, 824), 225: (498, 953),
         250: (534, 1022)}
ICONO = {100: 58, 125: 77, 150: 97, 175: 116, 200: 124, 225: 143, 250: 159}
# Isotipo de Athendat: 14 px al 100 %. FIRMATH.iss elige el tamaño mas cercano a ScaleY(14).
ISOTIPO = [14, 18, 21, 25, 28, 32, 35]

# Path del isotipo (BienvenidaPage.xaml, tomado de https://athendat.cu/favicon.svg): dos poligonos.
ISOTIPO_PATH = [
    [(401.66, 799.88), (401.66, 755.43), (666.12, 755.43), (666.12, 533.2), (533.88, 533.2), (533.88, 622.1),
     (489.81, 622.1), (489.81, 488.76), (710.19, 488.76), (710.19, 799.88)],
    [(401.66, 399.88), (798.34, 399.88), (798.34, 799.88), (754.27, 799.88), (754.27, 444.32), (445.73, 444.32),
     (445.73, 666.54), (577.96, 666.54), (577.96, 577.65), (622.03, 577.65), (622.03, 710.99), (401.66, 710.99)],
]


def fuente(nombre, tam):
    return ImageFont.truetype(str(ASSETS / "Fuentes" / nombre), tam)


def centrar(dibujo, y, texto, f, ancho, color):
    caja = dibujo.textbbox((0, 0), texto, font=f)
    dibujo.text(((ancho - (caja[2] - caja[0])) / 2 - caja[0], y), texto, font=f, fill=color)


def capas_del_logo(logo):
    """Separa el logo en azulejo (alfa del cuadrado redondeado) y pluma (alfa de la pluma y la firma).

    El logo es la pluma color papel sobre un cuadrado redondeado color tinta: la luminancia dice cuanto es pluma."""
    r, g, b, a = logo.split()
    lum = Image.merge("RGB", (r, g, b)).convert("L")
    bajo, alto = sum(CLARO["azulejo"]) / 3, sum(CLARO["pluma"]) / 3
    pluma = lum.point(lambda v: max(0, min(255, round((v - bajo) * 255 / (alto - bajo)))))
    pluma = Image.composite(pluma, Image.new("L", logo.size, 0), a)
    return a, pluma


def color_con_alfa(color, alfa):
    capa = Image.new("RGBA", alfa.size, color + (0,))
    capa.putalpha(alfa)
    return capa


def panel(escala, tema, pluma_alfa):
    c = TEMAS[tema]
    ancho, alto = PANEL[escala]
    s = ancho / 202
    # Se dibuja al doble y se reduce: bordes mas finos en el texto.
    k = 2
    W, H = ancho * k, alto * k
    im = Image.new("RGBA", (W, H), c["fondo"] + (255,))
    d = ImageDraw.Draw(im)

    # Pluma y firma, grandes y centradas en el tercio superior.
    lado = round(W * 0.80)
    pluma = color_con_alfa(c["pluma"], pluma_alfa.resize((lado, lado), Image.LANCZOS))
    im.alpha_composite(pluma, ((W - lado) // 2, round(H * 0.12)))

    y = round(H * 0.64)
    centrar(d, y, "FIRMATH", fuente("Fraunces-SemiBold.ttf", round(30 * s * k)), W, c["titulo"])
    y += round(46 * s * k)
    # Filete corto entre el nombre y el lema, como en la Bienvenida de la app.
    mitad = round(18 * s * k)
    d.line([(W // 2 - mitad, y), (W // 2 + mitad, y)], fill=c["filete"], width=max(1, round(1.5 * s * k)))
    y += round(14 * s * k)
    sub = fuente("Fraunces-Medium.ttf", round(12.5 * s * k))
    centrar(d, y, "Firma digital de PDF", sub, W, c["subtitulo"])
    centrar(d, y + round(18 * s * k), "sin conexión", sub, W, c["subtitulo"])
    return im.resize((ancho, alto), Image.LANCZOS).convert("RGB")


def icono(escala, tema, azulejo_alfa, pluma_alfa):
    c = TEMAS[tema]
    lado = ICONO[escala]
    k = 600
    im = color_con_alfa(c["azulejo"], azulejo_alfa)
    claro = (0xF8, 0xF5, 0xEE) if tema == "claro" else (0xEC, 0xE8, 0xDF)
    im.alpha_composite(color_con_alfa(claro, pluma_alfa))
    assert im.size == (k, k)
    return im.resize((lado, lado), Image.LANCZOS)


def isotipo(px, tema):
    color = TEMAS[tema]["athendat"]
    k = 8
    lado = px * k
    mascara = Image.new("L", (lado, lado), 0)
    d = ImageDraw.Draw(mascara)
    x0, y0, caja = 401.66, 399.88, 400.0  # el isotipo ocupa un cuadrado de 400 unidades (como Stretch="Uniform")
    for poligono in ISOTIPO_PATH:
        d.polygon([((x - x0) / caja * lado, (y - y0) / caja * lado) for x, y in poligono], fill=255)
    return color_con_alfa(color, mascara.resize((px, px), Image.LANCZOS))


def main():
    logo = Image.open(ASSETS / "Square150x150Logo.scale-400.png").convert("RGBA")
    azulejo_alfa, pluma_alfa = capas_del_logo(logo)
    SALIDA.mkdir(exist_ok=True)
    for viejo in SALIDA.glob("*.png"):
        viejo.unlink()
    for tema in TEMAS:
        for e in PANEL:
            panel(e, tema, pluma_alfa).save(SALIDA / f"asistente-{tema}-{e}.png", optimize=True)
            icono(e, tema, azulejo_alfa, pluma_alfa).save(SALIDA / f"icono-{tema}-{e}.png", optimize=True)
        for px in ISOTIPO:
            isotipo(px, tema).save(SALIDA / f"athendat-{tema}-{px}.png", optimize=True)
    print(f"Imagenes en {SALIDA}")


if __name__ == "__main__":
    main()
