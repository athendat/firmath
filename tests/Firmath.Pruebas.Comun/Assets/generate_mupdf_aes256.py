# SPDX-License-Identifier: AGPL-3.0-only
# Copyright © 2026 ATHENDAT S.R.L.
#
# Genera mupdf-aes256.pdf: PDF de prueba cifrado con AES-256 por una herramienta ajena a miPDFlib (PyMuPDF/MuPDF).
# Se ejecuta UNA vez y el PDF resultante se versiona; las pruebas no necesitan Python.
#   python -I generate_mupdf_aes256.py

import os

import fitz  # PyMuPDF

OUTPUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "mupdf-aes256.pdf")
USER_PASSWORD = "1234"
OWNER_PASSWORD = "propietario-1234"

document = fitz.open()
page = document.new_page(width=612, height=792)
page.insert_text((72, 90), "Texto visible del PDF de terceros", fontsize=24, color=(0, 0, 0))
page.draw_rect(fitz.Rect(72, 140, 300, 260), color=(0.09, 0.25, 0.49), fill=(0.09, 0.25, 0.49))
document.save(
    OUTPUT,
    encryption=fitz.PDF_ENCRYPT_AES_256,
    user_pw=USER_PASSWORD,
    owner_pw=OWNER_PASSWORD,
)
print("Written", OUTPUT)
