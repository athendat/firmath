# Textos legales de FIRMATH

La fuente de los tres textos que acepta el usuario: [Términos y condiciones](terminos.md), [Política de privacidad](privacidad.md) y [Descargo de responsabilidad](descargo.md). Los tres comparten número de versión y fecha.

Dónde se usan:

- **Instalador de Windows**: `tools/instalador-windows/textos-legales.rtf`, generado con `python tools/instalador-windows/generar-textos.py`. Hay que aceptarlos para instalar.
- **App** (Windows y Android): «Antes de empezar» los pide si no se aceptaron los de esta versión (por ejemplo, en Android, que no tiene paso de instalación propio, o tras una instalación silenciosa en Windows). Enlaza a firmath.cu.
- **firmath.cu**: la versión pública, con las anteriores archivadas.

Para cambiar un texto:

1. Edita el `.md` y sube la versión y la fecha en los tres.
2. Sube `TextosLegales.Version` en `src/Firmath.Presentation/Legal/TextosLegales.cs`: la app volverá a pedirlos.
3. Regenera el RTF del instalador con `generar-textos.py`.
4. Publica el cambio en firmath.cu al menos 3 meses antes de la versión de la app que lo incluya (Términos §15).

La versión 1.0 está en vigor desde el 7 de diciembre de 2026, la misma fecha que publica firmath.cu (`LEGAL_EFFECTIVE_DATE` en `firmath-landing/src/lib/legal.ts`). Si cambia una, hay que cambiar la otra.
