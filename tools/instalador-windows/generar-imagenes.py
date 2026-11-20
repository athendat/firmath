"""Genera las imagenes del asistente de Inno Setup para FIRMATH (todas las escalas de DPI).

Uso (desde cualquier sitio):  python tools/instalador-windows/generar-imagenes.py
Requisitos: Python 3 y Pillow. Parte del logo MSIX (Square150x150Logo.scale-400.png) y de la fuente Fraunces de la app,
asi que conviene volver a ejecutarlo si cambian (tools/iconos/generar-iconos.py).

Salidas (tools/instalador-windows/imagenes/):
  asistente-<escala>.png   panel lateral de las paginas de bienvenida y final (164x314 al 100 %)
  icono-<escala>.png       icono de la cabecera de las demas paginas (55x55 al 100 %)
"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

RAIZ = Path(__file__).resolve().parents[2]
ASSETS = RAIZ / "src/Firmath.App.WinUI/Assets"
SALIDA = Path(__file__).resolve().parent / "imagenes"
TINTA = (0x1E, 0x2C, 0x6E)
PAPEL = (0xF8, 0xF5, 0xEE)
# Escalas que Inno Setup sabe elegir (100 % a 250 %).
ESCALAS = [100, 125, 150, 175, 200, 225, 250]


def fuente(nombre, tam):
    return ImageFont.truetype(str(ASSETS / "Fuentes" / nombre), tam)


def centrar(dibujo, y, texto, f, ancho, color):
    caja = dibujo.textbbox((0, 0), texto, font=f)
    dibujo.text(((ancho - (caja[2] - caja[0])) / 2 - caja[0], y), texto, font=f, fill=color)


def panel(escala, logo):
    s = escala / 100
    ancho, alto = round(164 * s), round(314 * s)
    # Se dibuja al doble y se reduce: bordes mas finos en el texto.
    k = 2
    im = Image.new("RGB", (ancho * k, alto * k), TINTA)
    d = ImageDraw.Draw(im)

    # Pluma: el logo sin su cuadrado redondeado (es del mismo color que el fondo), grande y centrado arriba.
    lado = round(ancho * k * 0.82)
    pluma = logo.resize((lado, lado), Image.LANCZOS)
    im.paste(pluma, ((ancho * k - lado) // 2, round(alto * k * 0.14)), pluma)

    y = round(alto * k * 0.66)
    centrar(d, y, "FIRMATH", fuente("Fraunces-SemiBold.ttf", round(25 * s * k)), ancho * k, PAPEL)
    y += round(36 * s * k)
    sub = fuente("Fraunces-Medium.ttf", round(10.5 * s * k))
    gris = tuple(round(c * 0.78 + t * 0.22) for c, t in zip(PAPEL, TINTA))
    centrar(d, y, "Firma digital de PDF", sub, ancho * k, gris)
    centrar(d, y + round(15 * s * k), "sin conexión", sub, ancho * k, gris)
    return im.resize((ancho, alto), Image.LANCZOS)


def icono(escala, logo):
    lado = round(55 * escala / 100)
    return logo.resize((lado, lado), Image.LANCZOS)


def main():
    logo = Image.open(ASSETS / "Square150x150Logo.scale-400.png").convert("RGBA")
    SALIDA.mkdir(exist_ok=True)
    for e in ESCALAS:
        panel(e, logo).save(SALIDA / f"asistente-{e}.png", optimize=True)
        icono(e, logo).save(SALIDA / f"icono-{e}.png", optimize=True)
    print(f"Imagenes en {SALIDA}")


if __name__ == "__main__":
    main()
