# SPDX-License-Identifier: AGPL-3.0-only
# Copyright © 2026 ATHENDAT S.R.L.
"""Corrige los acentos del español de la fuente Nothing You Could Do (#93).

En la fuente original las tildes tocan o se funden con la letra: a tamaño de firma parecen no existir.
Este script lee la fuente ORIGINAL y reposiciona cada acento para que quede claro sobre la letra:

- Minúsculas (á é í ó ú ñ ü): el acento se escala x1,3 y su punto más bajo queda 62 unidades por encima
  de la parte superior de la letra.
- Mayúsculas (Á É Í Ó Ú Ñ Ü): el acento conserva su tamaño y queda 31 unidades por encima de la letra;
  si con esa separación se sale del ascender (959), la separación se reduce lo justo, sin bajar de 0,025 em.

El acento queda centrado horizontalmente sobre la tinta de la letra y después se desplaza hacia la derecha según
la inclinación de la letra manuscrita (HANDWRITING_SLANT). Las demás tablas y glifos no se tocan.

Uso (desde la raíz del repositorio), con la fuente original sacada del historial:

    git show main:src/Firmath.App.WinUI/Assets/Fuentes/NothingYouCouldDo.ttf > original.ttf
    python -I tools/fonts/fix_nothing_you_could_do_accents.py original.ttf NothingYouCouldDo.ttf

Requiere fontTools. No ejecutar sobre una fuente ya corregida: el resultado se calcularía dos veces.
"""

import argparse
import math
import sys

from fontTools.ttLib import TTFont

# Pares acento -> letra base que se corrigen. Las mayúsculas usan las reglas de mayúscula.
ACCENT_TO_BASE = {
    "á": "a", "é": "e", "í": "i", "ó": "o", "ú": "u", "ñ": "n", "ü": "u",
    "Á": "A", "É": "E", "Í": "I", "Ó": "O", "Ú": "U", "Ñ": "N", "Ü": "U",
}

# Medidas en unidades de fuente (1024 por em).
ASCENDER = 959  # hhea.ascent = OS/2 winAscent
# Inclinación de la letra manuscrita: la escritura se inclina a la derecha unas 0,25 unidades horizontales por unidad
# vertical. post.italicAngle es 0, así que no lo declara la fuente. Sin esta corrección, el acento centrado queda a la
# izquierda de lo que la letra inclinada necesita: en la é de «Pérez» choca con la panza de la P, y en la í de «Díaz»,
# con la D.
HANDWRITING_SLANT = 0.25
LOWERCASE_SCALE = 1.3
LOWERCASE_GAP = 62  # ~0,06 em
LOWERCASE_MIN_GAP = math.ceil(0.06 * 1024)  # 62: no se acepta menos en minúsculas
CAPITAL_SCALE = 1.0
CAPITAL_GAP = 31  # ~0,03 em
CAPITAL_MIN_GAP = math.ceil(0.025 * 1024)  # 26: mínimo absoluto en mayúsculas


def _rules_for(accented: str):
    """Devuelve (escala, separación deseada, separación mínima) según sea minúscula o mayúscula."""
    if accented.isupper():
        return CAPITAL_SCALE, CAPITAL_GAP, CAPITAL_MIN_GAP
    return LOWERCASE_SCALE, LOWERCASE_GAP, LOWERCASE_MIN_GAP


def _fit_gap(desired: int, minimum: int, base_top: float, scale: float, accent_height: float, name: str) -> int:
    """Reduce la separación solo si el acento se saldría del ascender, y falla si no cabe el mínimo."""
    allowed = ASCENDER - base_top - scale * accent_height
    gap = min(desired, math.floor(allowed))
    if gap < minimum:
        raise SystemExit(
            f"{name}: no cabe el acento bajo el ascender ({ASCENDER}) con separación >= {minimum} unidades "
            f"(máximo posible {math.floor(allowed)})."
        )
    return gap


def _fix_composite(glyf, glyph, accented: str, base_glyph_name: str) -> str:
    """Reposiciona el acento de un glifo compuesto: el primer componente es la letra, el segundo el acento."""
    scale, desired, minimum = _rules_for(accented)
    base_comp, accent_comp = glyph.components[0], glyph.components[1]

    base = glyf[base_comp.glyphName]
    base.recalcBounds(glyf)
    base_top = base.yMax + base_comp.y
    base_center_x = (base.xMin + base.xMax) / 2 + base_comp.x

    accent = glyf[accent_comp.glyphName]
    accent.recalcBounds(glyf)
    accent_height = accent.yMax - accent.yMin

    gap = _fit_gap(desired, minimum, base_top, scale, accent_height, accented)

    # Con transformación escalada: punto = escala * punto_del_acento + desplazamiento.
    offset_y = base_top + gap - scale * accent.yMin
    offset_x = base_center_x - scale * (accent.xMin + accent.xMax) / 2
    # El acento está encima de la letra: su altura sobre el centro de la letra determina cuánto hay que desplazarlo.
    base_middle_y = (base.yMin + base.yMax) / 2 + base_comp.y
    offset_x += HANDWRITING_SLANT * (base_top + gap - base_middle_y)
    accent_comp.x = round(offset_x)
    accent_comp.y = round(offset_y)
    if scale != 1.0:
        accent_comp.transform = [[scale, 0], [0, scale]]

    glyph.recalcBounds(glyf)
    return f"{accented}: escala {scale}, separación {gap} u (letra {base_glyph_name})"


def _fix_simple_iacute(glyf, glyph, accented: str) -> str:
    """Reposiciona el acento de un glifo simple (í): el contorno con el yMin mayor es el acento."""
    scale, desired, minimum = _rules_for(accented)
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

    accent_c, stem_c = sorted(contours, key=lambda c: c["yMin"], reverse=True)[:2]
    gap = _fit_gap(desired, minimum, stem_c["yMax"], scale, accent_c["yMax"] - accent_c["yMin"], accented)

    anchor_x = (accent_c["xMin"] + accent_c["xMax"]) / 2
    anchor_y = accent_c["yMin"]
    target_x = (stem_c["xMin"] + stem_c["xMax"]) / 2
    target_y = stem_c["yMax"] + gap
    # Igual que en los compuestos: el acento se desplaza según la inclinación, medida desde el centro del tallo.
    target_x += HANDWRITING_SLANT * (target_y - (stem_c["yMin"] + stem_c["yMax"]) / 2)

    for i in accent_c["idx"]:
        x, y = coords[i]
        coords[i] = (round(scale * (x - anchor_x) + target_x), round(scale * (y - anchor_y) + target_y))
    glyph.coordinates = coords

    glyph.recalcBounds(glyf)
    return f"{accented}: escala {scale}, separación {gap} u (glifo simple)"


def fix_font(input_path: str, output_path: str) -> None:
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
    parser.add_argument("input", help="TTF original (sacado de git: git show main:... > original.ttf)")
    parser.add_argument("output", help="TTF corregido de salida")
    args = parser.parse_args()
    fix_font(args.input, args.output)
    return 0


if __name__ == "__main__":
    sys.exit(main())
