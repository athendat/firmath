# Prueba de aceptación de la interfaz de FIRMATH

Fecha: 2026-12-02. Estado: aprobado por el usuario el 2026-12-02.

## Intención

FIRMATH v1.0.0 se inscribe en el registro de la Resolución 125/2019 del MINCOM a nombre de ATHENDAT s.r.l. El artículo 7.3 exige un **aval de certidumbre**: la dirección declara que el producto funciona, a partir de las pruebas que se le hicieron. Queremos que ese aval describa pruebas reales y comprobables, hechas sobre la app tal como se entrega: el `.exe` de Windows y el APK de Android, no una compilación de depuración.

Claude maneja la app como hace con marionette en Flutter: ve la pantalla, toca, escribe y comprueba, y recorre todos los flujos y pantallas de las dos plataformas. La misma pasada produce:

1. el **informe de pruebas**, que va como anexo del aval;
2. las **capturas** que faltan en los dos manuales;
3. un **catálogo de escenarios repetible**, para volver a pasarlo en la próxima versión y en la renovación de la inscripción, que caduca a los 5 años.

## Objetivos

- Cubrir cada pantalla y cada flujo de usuario de Windows (WinUI 3) y de Android (.NET MAUI).
- Cada caso deja evidencia: pasos, resultado esperado, resultado obtenido, fecha, equipo y captura.
- Un PDF firmado durante la prueba no se da por bueno porque la app diga «firmado»: se comprueba aparte.
- Las capturas salen a la resolución y con los datos de ejemplo que necesitan los manuales.

## Fuera del alcance

- Sustituir las pruebas unitarias y de contrato que ya existen; el informe las cita como otra capa de pruebas.
- Ejecutarlo en CI: necesita escritorio interactivo y teléfono. Se podría más adelante.
- Pruebas de rendimiento y de carga.
- La app WPF, que es solo un esqueleto.

## Lo que haría que fracasara aunque «funcione»

- Casos marcados como superados sin evidencia, o un informe que describa pruebas que no se hicieron.
- Certificados o contraseñas personales en el repo o en las capturas publicadas.
- Escenarios tan atados a textos o posiciones en pantalla que se rompan con cualquier cambio menor.

## Enfoques considerados

| Enfoque | A favor | En contra |
|---|---|---|
| **A. `winapp ui` en Windows + adb en Android** (elegido) | `winapp` 0.8.0 ya está instalado y cubre inspeccionar, actuar, comprobar, capturar, grabar, táctil y lápiz; adb ya está, y el SM-A165F está conectado. No hay herramienta que construir. | Dos mecanismos distintos, uno por plataforma. |
| B. Herramienta propia con FlaUI | Control total. | Rehace lo que `winapp ui` ya hace; no cubre Android. |
| C. Appium (WinAppDriver + UiAutomator2) | Es el estándar del sector. | WinAppDriver está abandonado; hay que montar un servidor con Node y Java. Demasiado para lo que se gana. |

El usuario eligió A el 2026-12-02. Si hay un Windows Pro a mano, la opción `--on sandbox` de `winapp ui` puede servir también para probar el instalador en un Windows limpio (Sandbox no existe en Windows 11 Home).

## Diseño

### Selectores estables
- Se añade `AutomationProperties.AutomationId` (WinUI) y `AutomationId` (MAUI) a los controles con los que actúa o que comprueba un escenario, no a todos.
- Nombres en inglés con la forma `<Screen>.<Element>`, por ejemplo `Desk.OpenPdfButton` o `Confirm.PasswordBox`. Se usa el mismo nombre en las dos apps cuando el control es el mismo.
- Hasta que exista el id, un escenario puede usar el texto visible. Los escenarios del informe final solo usan ids.
- En Android se comprueba primero cómo publica MAUI el `AutomationId` en el árbol de `uiautomator` (`resource-id` o `content-desc`), y los ayudantes se adaptan a eso.

### Catálogo de escenarios
- Ruta: `tests/ui-acceptance/scenarios/`, un fichero Markdown por área: bienvenida, certificados, crear firma, firmar, verificar, recientes, ajustes, integración con el sistema (Explorador / abrir con) y errores.
- Cada caso lleva un id (`UI-W-SIGN-03`, `UI-A-VERIFY-01`), la plataforma, la precondición, los pasos, el resultado esperado y la captura que se busca, si la hay. Se marca además si la captura sirve para un manual: en ese caso enlaza con su marcador `[CAPTURA: …]`.
- La base es `docs/comprobacion-manual-fase-1.md` y las pantallas que listan los manuales.

### Ayudantes
- `tools/ui-acceptance/UiAcceptance.psm1`: funciones finas sobre `winapp ui` y adb (abrir app, tocar por id, escribir, esperar, capturar, anotar resultado). Unifican el registro de resultados; no esconden las herramientas.
- Cada pasada escribe en `out/ui-acceptance/<fecha>-<plataforma>/` (fuera de git): `results.jsonl`, capturas PNG y vídeos MP4 opcionales.

### Comprobación independiente de los PDF firmados
- Cada PDF que se firma en la prueba se copia al PC y se verifica fuera de la app. Se usa `VerificadorIndependiente` de `tests/Firmath.Pruebas.Comun`, envuelto en una orden de consola pequeña, y, si está disponible, `pdfsig` (poppler) como segunda opinión.

### Datos de prueba
- La PKI y la TSA de prueba (`PkiDePrueba`, `TsaDePrueba`) generan certificados `.p12` con los que la firma funciona pero la verificación da «No comprobada», porque la app solo confía en las autoridades cubanas incluidas (ADR 0002).
- Para el estado «Válida» hace falta un certificado real de una autoridad cubana. **Pendiente del usuario** (ver abajo).
- Los PDF de ejemplo son neutros (sin datos personales), porque también salen en las capturas de los manuales.

### Informe
- `Informe_de_Pruebas_FIRMATH_v1.0.0`: resumen (equipos, versiones, fechas, totales), una tabla por área con caso, resultado y referencia a la evidencia, las incidencias encontradas con su estado, y un apartado con las otras capas de prueba (unitarias, de contrato, de verificación independiente) con sus totales.
- Se genera desde `results.jsonl` y va al expediente, en `doc.firmath/Expediente para Registro/`, como anexo del aval.

## Orden de trabajo
1. Pasada exploratoria en Windows y en Android con texto visible: sirve para descubrir pantallas y fallos (el issue #2, por ejemplo).
2. Añadir los `AutomationId` y escribir el catálogo.
3. Pasada formal sobre el `.exe` y el APK de la versión candidata a 1.0.0, con capturas para los manuales.
4. Generar el informe y redactar el aval de certidumbre con él.

## Decisiones tomadas por Claude (corregibles)
- **Qué cuenta como prueba hecha.** La pasada formal la ejecutan guiones `.ps1` deterministas, uno por área, con un veredicto automático en cada paso. La exploración en vivo sirve para descubrir y escribir esos guiones, pero no cuenta para el informe. La dirección revisa el informe y sus evidencias antes de firmar el aval; nadie tiene que presenciar cada caso.
- **Capturas.** La pasada cubre las pantallas de la app, el asistente del instalador Inno (que es visible por UI Automation) y las pantallas del sistema que sí se pueden manejar en Android: el instalador de paquetes y «Abrir con». No cubre la web, GitHub, APKLIST, SmartScreen, el UAC ni PowerShell: esas capturas las saca una persona y en el catálogo se marcan como manuales. La lista de capturas del manual de usuario sale de sus marcadores `[CAPTURA: …]`. Las capturas son en tema claro, con la ventana a 1280×800 y al 100 % en Windows, y a la resolución nativa del SM-A165F en Android. Para las capturas del tema oscuro se elige un caso concreto.
- **Android 7.** El único teléfono es el SM-A165F. La compatibilidad con Android 7 no se prueba en un dispositivo real: el informe lo dice así, y si hay tiempo se prueba en un emulador con API 24.
- **Comprobación independiente.** `VerificadorIndependiente` demuestra la integridad (firma criptográfica y ByteRange). `pdfsig` es un extra opcional. La cadena, la revocación y el sello se comprueban con lo que muestra la propia app en Verificar, y el informe distingue las dos cosas.
- **Fallos.** Un fallo que impide completar un flujo bloquea la 1.0.0: se corrige, se compila una candidata nueva y se repite el área afectada, más una pasada rápida por todas las áreas. Los fallos menores entran en el informe como incidencias conocidas, con su estado. Cada pasada guarda sus evidencias en su propia carpeta con fecha.
- **Integración en Android.** El camino principal pasa por la interfaz real («Abrir con» desde Mis archivos de Samsung). Las variantes (Gmail, Compartir, archivos raros) se lanzan con `am start` después de `adb push`, y el informe dice cuáles se simularon.

## Decidido por el usuario (2026-12-02)
- **Certificado real:** sí hay uno, emitido por XETID, para el caso «Válida». Se usa solo en local y no aparece ni en el repo, ni en los registros, ni en las capturas publicadas: las capturas de los manuales se hacen con el certificado de prueba o con los datos ocultos. Solo se afirma la compatibilidad con XETID (#22).
- **Equipos:** se puede sustituir la instalación de desarrollo de este PC y del SM-A165F por el `.exe` y el APK que se entregan, perdiendo los datos y ajustes de prueba.
- **Fuera de la 1.0.0:** la comprobación de revocación en línea (#23). La prueba comprueba que la opción no aparece.
- Antes de la pasada formal se resuelven #2, #24 (Ver firmas) y #25 (confirmar Quitar).

## Lo que se deja a quien lo construya
- Las firmas exactas de las funciones de los ayudantes y el formato de cada línea de `results.jsonl`.
- Cómo se convierte el informe a `.docx` o PDF.
- Qué controles concretos necesitan id, según lo que pidan los escenarios.
