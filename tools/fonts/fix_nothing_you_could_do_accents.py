# SPDX-License-Identifier: AGPL-3.0-only
# Copyright © 2026 ATHENDAT S.R.L.
"""Corrige los acentos del español de la fuente Nothing You Could Do (#93).

En la fuente original las tildes tocan o se funden con la letra: a tamaño de firma parecen no existir.
Este script lee la fuente ORIGINAL y reposiciona cada acento para que quede claro sobre la letra:

- Acentos de las minúsculas (á é í ó ú ñ ü): se escalan x1,3 y su punto más bajo queda 62 unidades por encima
  de la parte superior de la letra.
- Acentos de las mayúsculas (Á É Í Ó Ú Ñ Ü): conservan su tamaño y quedan 31 unidades por encima de la letra.
- Todos se centran horizontalmente sobre la tinta de la letra y después se desplazan a la derecha según la
  inclinación de la escritura (HANDWRITING_SLANT).
- Si un acento no cabe bajo el ascender (959), el script termina con error: no reduce la separación en silencio.

Sobre los glifos: el contorno y el avance de los demás glifos no cambian. Al guardar, fontTools recalcula las cajas
(bounding boxes) guardadas de todos los glifos y algunos campos de head y hhea; en la fuente original esas cajas
estaban desfasadas respecto a sus puntos.

Uso (desde la raíz del repositorio), con la fuente original sacada de un commit anterior a la corrección:

    git show abd5599:src/Firmath.App.WinUI/Assets/Fuentes/NothingYouCouldDo.ttf > original.ttf
    python -I tools/fonts/fix_nothing_you_could_do_accents.py original.ttf NothingYouCouldDo.ttf

Requiere fontTools. No ejecutar sobre una fuente ya corregida: el resultado se calcularía dos veces.
"""

import argparse
import sys

from fontTools.ttLib import TTFont

# Acento -> letra base que se corrigen. Las mayúsculas usan las reglas de mayúscula.
ACCENT_TO_BASE = {
    "á": "a", "é": "e", "í": "i", "ó": "o", "ú": "u", "ñ": "n", "ü": "u",
    "Á": "A", "É": "E", "Í": "I", "Ó": "O", "Ú": "U", "Ñ": "N", "Ü": "U",
}

# Medidas en unidades de fuente (1024 por em).
ASCENDER = 959  # hhea.ascent = OS/2 winAscent
LOWERCASE_SCALE = 1.3
LOWERCASE_GAP = 62  # 0,06 em por encima de la letra
CAPITAL_SCALE = 1.0
CAPITAL_GAP = 31  # 0,03 em por encima de la letra

# Inclinación de la letra manuscrita: la escritura se inclina a la derecha unas 0,25 unidades horizontales por unidad
# vertical. post.italicAngle es 0, así que no lo declara la fuente. Sin esta corrección, el acento centrado queda a la
# izquierda de lo que la letra inclinada necesita: en la é de «Pérez» choca con la panza de la P, y en la í de «Díaz»,
# con la D.
HANDWRITING_SLANT = 0.25


def _rules_for(accented: str):
    """Devuelve (escala, separación) según sea minúscula o mayúscula."""
    if accented.isupper():
        return CAPITAL_SCALE, CAPITAL_GAP
    return LOWERCASE_SCALE, LOWERCASE_GAP


def _check_ascender(accented: str, top: float) -> None:
    """Termina con error si el acento colocado sobrepasa el ascender."""
    if top > ASCENDER:
        raise SystemExit(f"{accented}: el acento llega a {top:.0f} unidades, por encima del ascender ({ASCENDER}).")


def _slant_shift(accent_bottom_y: float, base_middle_y: float) -> float:
    """Desplazamiento horizontal del acento: crece con su altura sobre el centro de la letra."""
    return HANDWRITING_SLANT * (accent_bottom_y - base_middle_y)


def _fix_composite(glyf, glyph, accented: str, base_glyph_name: str) -> str:
    """Reposiciona el acento de un glifo compuesto: el primer componente es la letra, el segundo el acento."""
    scale, gap = _rules_for(accented)
    base_comp, accent_comp = glyph.components[0], glyph.components[1]

    base = glyf[base_comp.glyphName]
    base.recalcBounds(glyf)
    base_top = base.yMax + base_comp.y
    base_middle_y = (base.yMin + base.yMax) / 2 + base_comp.y
    base_center_x = (base.xMin + base.xMax) / 2 + base_comp.x

    accent = glyf[accent_comp.glyphName]
    accent.recalcBounds(glyf)
    accent_bottom_y = base_top + gap
    _check_ascender(accented, accent_bottom_y + scale * (accent.yMax - accent.yMin))

    # Con transformación escalada: punto = escala * punto_del_acento + desplazamiento.
    offset_y = accent_bottom_y - scale * accent.yMin
    offset_x = base_center_x - scale * (accent.xMin + accent.xMax) / 2
    offset_x += _slant_shift(accent_bottom_y, base_middle_y)
    accent_comp.x = round(offset_x)
    accent_comp.y = round(offset_y)
    if scale != 1.0:
        accent_comp.transform = [[scale, 0], [0, scale]]

    glyph.recalcBounds(glyf)
    return f"{accented}: escala {scale}, separación {gap} u (letra {base_glyph_name})"


def _fix_simple_iacute(glyf, glyph, accented: str) -> str:
    """Reposiciona el acento de un glifo simple (í): el contorno con el yMin mayor es el acento."""
    scale, gap = _rules_for(accented)
    coords = glyph.coordinates
    ends = glyph.endPtsOfContours

    contours = []
    start = 0
    for end in ends:
        indices = list(range(start, end + 1))
        xs = [coords[i][0] for i in indices]
        ys = [coords[i][1] for i in indices]
        contours.append({"idx": indices, "xMin": min(xs), "xMax": max(xs), "yMin": min(ys), "yMax": max(ys)})
        start = end + 1

    accent_c, stem_c = sorted(contours, key=lambda contour: contour["yMin"], reverse=True)[:2]
    accent_bottom_y = stem_c["yMax"] + gap
    _check_ascender(accented, accent_bottom_y + scale * (accent_c["yMax"] - accent_c["yMin"]))

    anchor_x = (accent_c["xMin"] + accent_c["xMax"]) / 2
    anchor_y = accent_c["yMin"]
    target_x = (stem_c["xMin"] + stem_c["xMax"]) / 2 + _slant_shift(accent_bottom_y, (stem_c["yMin"] + stem_c["yMax"]) / 2)
    target_y = accent_bottom_y

    for i in accent_c["idx"]:
        x, y = coords[i]
        coords[i] = (round(scale * (x - anchor_x) + target_x), round(scale * (y - anchor_y) + target_y))
    glyph.coordinates = coords

    glyph.recalcBounds(glyf)
    return f"{accented}: escala {scale}, separación {gap} u (glifo simple)"


def fix_font(input_path: str, output_path: str) -> None:
    """Lee la fuente original, reposiciona los acentos del español y guarda la fuente corregida en output_path."""
    font = TTFont(input_path, recalcTimestamp=False)
    cmap = font.getBestCmap()
    glyf = font["glyf"]

    report = []
    for accented, base in ACCENT_TO_BASE.items():
        name = cmap.get(ord(accented))
        if name is None:
            raise SystemExit(f"La fuente no tiene el carácter {accented}.")
        glyph = glyf[name]
        base_name = cmap[ord(base)]

        if glyph.isComposite():
            report.append(_fix_composite(glyf, glyph, accented, base_name))
        elif name == "iacute":
            report.append(_fix_simple_iacute(glyf, glyph, accented))
        else:
            raise SystemExit(f"{accented} ({name}) no es compuesto ni es iacute: revisar antes de corregir.")

    font["maxp"].recalc(font)
    font.save(output_path)
    for line in report:
        print(line)


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description="Corrige los acentos del español de Nothing You Could Do (#93).")
    parser.add_argument("input", help="TTF original (sacado de git: git show abd5599:... > original.ttf)")
    parser.add_argument("output", help="TTF corregido de salida")
    args = parser.parse_args()
    fix_font(args.input, args.output)
    return 0


if __name__ == "__main__":
    sys.exit(main())
