# SPDX-License-Identifier: AGPL-3.0-only
# Copyright © 2026 ATHENDAT S.R.L.
"""Genera textos-legales.rtf, la página «Textos legales» del instalador de Windows.

Une los tres textos de docs/legal (Términos, Privacidad y Descargo) en un solo RTF que Inno Setup muestra antes de
instalar. Volver a ejecutarlo cada vez que cambie cualquiera de los tres y subir el resultado:

    python tools/instalador-windows/generar-textos.py

Entiende el Markdown sencillo de esos archivos: «# » título, «## » apartado, «- » viñeta, **negrita** y párrafos
separados por una línea en blanco.
"""

import re
import sys
from pathlib import Path

RAIZ = Path(__file__).resolve().parents[2]
TEXTOS = [RAIZ / "docs" / "legal" / n for n in ("terminos.md", "privacidad.md", "descargo.md")]
SALIDA = Path(__file__).resolve().parent / "textos-legales.rtf"


def escapar(texto: str) -> str:
    """Escapa para RTF: las llaves y la barra, y todo lo que no es ASCII como \\uN? (Unicode de 16 bits con signo)."""
    salida = []
    for c in texto:
        if c in "\\{}":
            salida.append("\\" + c)
        elif ord(c) < 128:
            salida.append(c)
        else:
            bytes_ = c.encode("utf-16-le")
            for i in range(0, len(bytes_), 2):
                n = int.from_bytes(bytes_[i:i + 2], "little")
                salida.append(f"\\u{n - 65536 if n > 32767 else n}?")
    return "".join(salida)


def en_linea(texto: str) -> str:
    """Escapa y convierte **negrita**."""
    partes = re.split(r"\*\*(.+?)\*\*", texto)
    return "".join(escapar(p) if i % 2 == 0 else "{\\b " + escapar(p) + "}" for i, p in enumerate(partes))


def convertir(markdown: str) -> str:
    rtf = []
    parrafo: list[str] = []

    def cerrar():
        if parrafo:
            rtf.append("\\pard\\sa120 " + en_linea(" ".join(parrafo)) + "\\par")
            parrafo.clear()

    for linea in markdown.splitlines():
        linea = linea.rstrip()
        if not linea:
            cerrar()
        elif linea.startswith("# "):
            cerrar()
            rtf.append("\\pard\\sb240\\sa120{\\b\\fs26 " + en_linea(linea[2:]) + "}\\par")
        elif linea.startswith("## "):
            cerrar()
            rtf.append("\\pard\\sb200\\sa80\\keepn{\\b " + en_linea(linea[3:]) + "}\\par")
        elif linea.startswith("- "):
            cerrar()
            rtf.append("\\pard\\fi-240\\li360\\sa60\\u8226?\\tab " + en_linea(linea[2:]) + "\\par")
        else:
            parrafo.append(linea.strip())
    cerrar()
    return "\n".join(rtf)


def main() -> int:
    for texto in TEXTOS:
        if not texto.exists():
            print(f"Falta {texto}", file=sys.stderr)
            return 1

    cuerpos = [convertir(t.read_text(encoding="utf-8")) for t in TEXTOS]
    separador = "\n\\pard\\sb120\\sa120\\qc\\u8212?\\u8212?\\u8212?\\par\n"
    rtf = (
        "{\\rtf1\\ansi\\ansicpg1252\\deff0\\uc1"
        "{\\fonttbl{\\f0\\fswiss Segoe UI;}}"
        "\\viewkind4\\f0\\fs18\n"
        + separador.join(cuerpos)
        + "\n}\n"
    )
    SALIDA.write_text(rtf, encoding="ascii", newline="\r\n")
    print(f"{SALIDA.relative_to(RAIZ)}: {len(rtf):,} caracteres")
    return 0


if __name__ == "__main__":
    sys.exit(main())
