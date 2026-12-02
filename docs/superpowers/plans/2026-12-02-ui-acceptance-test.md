# Plan de implementación de la prueba de aceptación de la interfaz

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Objetivo:** recorrer FIRMATH tal como se entrega (el `.exe` en Windows y el APK en Android) con guiones repetibles que dejen evidencia, para generar el informe que acompaña al aval de certidumbre de la Res. 125 y las capturas de los manuales.

**Arquitectura:**
- Un módulo de PowerShell (`UiAcceptance`) envuelve `winapp ui` en Windows y adb/uiautomator en Android, y anota cada paso en `results.jsonl`.
- Los guiones de escenario, uno por área y plataforma, usan ese módulo.
- Una orden de consola .NET verifica de forma independiente los PDF firmados durante la prueba.
- Un generador convierte los resultados en el informe en Markdown.

**Stack:** PowerShell 7 + Pester 5, `winapp` 0.8.0 (`winapp ui … --json`), adb (`uiautomator dump`, `input`, `screencap`), .NET 11 + xUnit, y `Firmath.Pruebas.Comun` (`VerificadorIndependiente`).

**Spec:** `docs/superpowers/specs/2026-12-02-ui-acceptance-test-design.md`

## Restricciones globales

- Identificadores, ficheros, rutas y claves en inglés. Comentarios, documentación y textos del informe en español.
- Los `AutomationId` siguen el formato `<Screen>.<Element>`, con el nombre de la pantalla en inglés (`Desk`, `Place`, `Confirm`, `Signed`, `Verify`, `Certificates`, `ImportCertificate`, `CreateSignature`, `Settings`, `Welcome`, `Acceptance`), por ejemplo `Desk.OpenPdfButton`. Un mismo control usa el mismo id en WinUI y en MAUI.
- Cada pasada escribe en `out/ui-acceptance/<yyyyMMdd-HHmm>-<windows|android>/`, una carpeta que git ignora.
- El certificado real de XETID y su contraseña se leen de variables de entorno (`FIRMATH_UIT_REAL_P12` y `FIRMATH_UIT_REAL_PASSWORD`). Nunca se escriben en el repo, en `results.jsonl` ni en capturas publicadas. Las capturas de los manuales usan el certificado de prueba.
- Para el informe solo cuentan los pasos ejecutados por guion. La exploración en vivo no.
- Capturas: tema claro, ventana de 1280×800 al 100 % en Windows; resolución nativa del SM-A165F en Android.
- La revocación en línea queda fuera de la 1.0.0 (#23): la prueba comprueba que la opción no aparece.
- Requisitos previos de la pasada formal: #2, #23, #24 y #25 cerrados, y versión 1.0.0 candidata compilada en `.exe` y APK.

## Puntos de revisión

1. **Una app que se queda colgada o se cierra a mitad de un escenario** (como en el #2). El guion tiene que anotar el paso como fallido, con la captura y el log, y seguir con el siguiente escenario. Nunca debe colgarse la pasada entera. Se prueba en la tarea 2 (`Invoke-UiStep` captura la excepción) y en la tarea 3 (`Wait-WinElement` con tiempo de espera).
2. **Dos dispositivos adb conectados a la vez.** Ahora mismo el SM-A165F aparece dos veces, por IP y por mDNS. Sin `-s` adb falla con «more than one device». El módulo exige `-Serial`. Se prueba en la tarea 4.
3. **Textos con tildes, «ñ» y espacios** al escribir con `input text` de adb, por ejemplo el lugar «La Habana» o el motivo «Aprobación». `input text` no admite caracteres que no sean ASCII. Se prueba en la tarea 4 (`ConvertTo-AdbInputText` y la alternativa por portapapeles).
4. **Una ruta de salida con espacios**, como «Expediente para Registro». La orden `verify-pdf` y el generador del informe tienen que aceptarla. Se prueba en las tareas 5 y 6.
5. **Un `results.jsonl` con una línea cortada**, si la pasada se interrumpe. El informe tiene que salir igual y señalar la línea ilegible. Se prueba en la tarea 6.

---

### Task 1: Base del módulo, registro de resultados e ignorar `out/`

**Ficheros:**
- Crear: `tools/ui-acceptance/UiAcceptance.psd1`, `tools/ui-acceptance/UiAcceptance.psm1`, `tools/ui-acceptance/Private/Results.ps1`
- Crear: `tools/ui-acceptance/tests/Results.Tests.ps1`
- Modificar: `.gitignore` (añadir `out/`)

**Interfaces:**
- Produce:
  - `New-UiRun -Platform <'windows'|'android'> [-Root <string>] -> [pscustomobject]@{ Id; Platform; Dir; ResultsPath }`, que crea `Dir` y `Dir/screens`.
  - `Write-UiResult -Run <obj> -CaseId <string> -Step <int> -Action <string> -Expected <string> -Actual <string> -Status <'pass'|'fail'|'blocked'|'manual'> [-Screenshot <string>] [-Note <string>]`, que añade una línea JSON a `ResultsPath` con los campos anteriores más `timestamp` (ISO 8601) y `platform`.
  - `Invoke-UiStep -Run -CaseId -Step -Action -Expected -ScriptBlock <scriptblock> [-Screenshot <scriptblock>]`. Ejecuta el bloque, que devuelve `Actual`, y anota `pass`. Si el bloque lanza una excepción, anota `fail` con el mensaje y hace la captura si se pidió. No relanza la excepción.

- [ ] **Paso 1:** instalar Pester 5 para el usuario (`Install-Module Pester -MinimumVersion 5.6 -Scope CurrentUser -Force -SkipPublisherCheck`) y comprobar que `Get-Module -ListAvailable Pester` lista una versión 5.x.
- [ ] **Paso 2: escribir las pruebas que fallan** en `Results.Tests.ps1`:
  - `New-UiRun` crea `<Root>/<yyyyMMdd-HHmm>-android/screens`.
  - `Write-UiResult` dos veces deja dos líneas en el fichero, cada una un JSON válido con `caseId`, `step`, `status`, `timestamp` y `platform`.
  - `Invoke-UiStep` con `{ throw 'boom' }` anota `status = 'fail'` y `actual` que contiene `boom`, y no lanza la excepción.
  - `Invoke-UiStep` con `{ 'ok' }` anota `status = 'pass'` y `actual = 'ok'`.
- [ ] **Paso 3:** ejecutar `Invoke-Pester tools/ui-acceptance/tests/Results.Tests.ps1` y confirmar que FALLA porque los comandos no existen.
- [ ] **Paso 4:** implementar las funciones. Usar `ConvertTo-Json -Compress` y `Add-Content -Encoding utf8`, y exportarlas desde el `.psd1`.
- [ ] **Paso 5:** ejecutar de nuevo y confirmar que PASA.
- [ ] **Paso 6:** añadir `out/` a `.gitignore`.
- [ ] **Paso 7:** commit: «Prueba de aceptación: módulo base y registro de resultados».

### Task 2: Controlador de Windows sobre `winapp ui`

**Ficheros:**
- Crear: `tools/ui-acceptance/Private/Windows.ps1`, `tools/ui-acceptance/tests/Windows.Tests.ps1`

**Interfaces:**
- Consume: la tarea 1.
- Produce. Todas las funciones apuntan a `-App`, con `FIRMATH` por defecto, y llaman a `winapp` a través de `$script:WinAppCommand`, el punto que se sustituye en las pruebas:
  - `Invoke-WinApp -Arguments <string[]> -> [string]`. Devuelve la salida estándar y, si el código de salida no es 0, lanza una excepción con la salida de error.
  - `Invoke-WinTap -Selector <string>` → `winapp ui invoke <sel> -a <app>`
  - `Set-WinText -Selector <string> -Text <string>` → `winapp ui set-value`
  - `Get-WinValue -Selector <string> -> [string]` → `winapp ui get-value`
  - `Wait-WinElement -Selector <string> [-Gone] [-TimeoutMs <int> = 10000]` → `winapp ui wait-for … -t <ms>`. Lanza una excepción si se agota el tiempo.
  - `Send-WinKeys -Keys <string>` → `winapp ui send-keys … --via send-input`
  - `Save-WinScreenshot -Run <obj> -Name <string> [-Selector <string>] -> [string]`. Escribe `<Run.Dir>/screens/<Name>.png` y devuelve la ruta.
  - `Start-FirmathWindows` (lanza la app instalada por su AUMID y espera a la ventana) y `Stop-FirmathWindows`.

- [ ] **Paso 1: escribir las pruebas que fallan**, con un `winapp` falso (`$script:WinAppCommand` apunta a una función que guarda los argumentos y devuelve un código de salida configurable):
  - `Invoke-WinTap 'Desk.OpenPdfButton'` pasa exactamente `ui invoke Desk.OpenPdfButton -a FIRMATH`.
  - `Wait-WinElement 'Signed.Title' -TimeoutMs 500` pasa `-t 500`. Con salida 1, lanza una excepción cuyo mensaje contiene `Signed.Title`.
  - `Save-WinScreenshot -Name 'desk-empty'` devuelve una ruta que termina en `screens\desk-empty.png`.
- [ ] **Paso 2:** ejecutar `Invoke-Pester tools/ui-acceptance/tests/Windows.Tests.ps1` y confirmar que FALLA.
- [ ] **Paso 3:** implementar. Obtener el AUMID con `Get-AppxPackage *firmath*` y lanzar con `explorer.exe shell:AppsFolder\<AUMID>`.
- [ ] **Paso 4:** ejecutar de nuevo y confirmar que PASA.
- [ ] **Paso 5: comprobación real.** Con la app de desarrollo abierta, ejecutar `Import-Module ./tools/ui-acceptance/UiAcceptance.psd1; Wait-WinElement 'Firmar' -TimeoutMs 5000; Save-WinScreenshot -Run (New-UiRun windows) -Name smoke`. Tiene que generar un PNG que no esté vacío.
- [ ] **Paso 6:** commit: «Prueba de aceptación: controlador de Windows».

### Task 3: Exploración en vivo y fallos encontrados

No produce código. Sirve para descubrir las pantallas y los fallos antes de escribir los ids y los escenarios.

- [ ] **Paso 1:** en Windows, con `winapp ui inspect -a FIRMATH --interactive`, recorrer las 10 pantallas (Aceptación, Bienvenida, Importar, Mis certificados, Crear firma, Mesa, Colocar, Confirmar, Firmado, Verificar, Ajustes), además del menú del Explorador. Anotar en `tests/ui-acceptance/exploration-notes.md` el árbol de cada pantalla y los controles con los que hay que actuar.
- [ ] **Paso 2:** lo mismo en Android con `adb -s <serial> exec-out uiautomator dump /dev/tty`. Anotar también **cómo publica MAUI el `AutomationId`**: en `resource-id`, en `content-desc` o en ninguno de los dos. Para saberlo, añadir de forma provisional un `AutomationId="Probe.Id"` en `MesaPage.xaml` en una compilación Debug y mirar el dump. Esa línea no se sube.
- [ ] **Paso 3:** abrir un issue por cada fallo nuevo (etiqueta `bug`, `needs-triage`) y listar los números en las notas.
- [ ] **Paso 4:** commit de `exploration-notes.md`: «Prueba de aceptación: notas de la exploración».

### Task 4: Controlador de Android sobre adb

**Ficheros:**
- Crear: `tools/ui-acceptance/Private/Android.ps1`, `tools/ui-acceptance/tests/Android.Tests.ps1`
- Crear: `tools/ui-acceptance/tests/fixtures/mesa-dump.xml` (dump real de la Mesa, sacado en la tarea 3)

**Interfaces:**
- Consume: la tarea 1 y el resultado del paso 2 de la tarea 3 (en qué atributo va el id). Todas las funciones exigen `-Serial`. adb se llama a través de `$script:AdbCommand`.
- Produce:
  - `Get-AndroidUiTree -Serial -> [xml]` (con `exec-out uiautomator dump /dev/tty`).
  - `Find-AndroidElement -Tree <xml> (-Id <string> | -Text <string>) -> [pscustomobject]@{ Id; Text; Bounds; CenterX; CenterY }` o `$null`. Es una función pura y busca el id en el atributo que se determinó en la tarea 3.
  - `Invoke-AndroidTap -Serial (-Id | -Text)`, `Set-AndroidText -Serial -Id -Text`, `Wait-AndroidElement -Serial (-Id | -Text) [-Gone] [-TimeoutMs 10000]`, `Send-AndroidKey -Serial -KeyCode <string>` y `Save-AndroidScreenshot -Run -Serial -Name -> [string]` (con `exec-out screencap -p`).
  - `ConvertTo-AdbInputText -Text <string> -> [string]`. Escapa los espacios como `%s` y los caracteres especiales de la shell. Si el texto tiene caracteres que no son ASCII, lanza `NonAsciiText`, y `Set-AndroidText` pasa entonces a escribirlo por el portapapeles (`cmd clipboard set` en Android 12 o superior, y después `KEYCODE_PASTE`).
  - `Install-FirmathApk -Serial -ApkPath` (`install -r`) y `Start-FirmathAndroid -Serial` (`monkey -p com.athendat.firmath 1`).

- [ ] **Paso 1: escribir las pruebas que fallan**:
  - Con `mesa-dump.xml`, `Find-AndroidElement -Id 'Desk.OpenPdfButton'` devuelve `CenterX`/`CenterY` iguales al centro de sus `bounds`.
  - `Find-AndroidElement -Text 'No existe'` devuelve `$null`.
  - `ConvertTo-AdbInputText 'La Habana'` devuelve `La%sHabana`.
  - `ConvertTo-AdbInputText 'Aprobación'` lanza una excepción con `NonAsciiText`.
  - `Invoke-AndroidTap` sin `-Serial` produce un error de parámetro obligatorio.
  - Con el adb falso, `Invoke-AndroidTap -Serial X -Id 'Desk.OpenPdfButton'` termina con `-s X shell input tap <cx> <cy>`.
- [ ] **Paso 2:** ejecutar `Invoke-Pester tools/ui-acceptance/tests/Android.Tests.ps1` y confirmar que FALLA.
- [ ] **Paso 3:** implementar.
- [ ] **Paso 4:** ejecutar de nuevo y confirmar que PASA.
- [ ] **Paso 5: comprobación real** en el SM-A165F: `Start-FirmathAndroid` seguido de `Save-AndroidScreenshot` genera un PNG con la Mesa.
- [ ] **Paso 6:** commit: «Prueba de aceptación: controlador de Android».

### Task 5: Orden `verify-pdf` para la comprobación independiente

**Ficheros:**
- Crear: `tests/Firmath.UiAcceptance.VerifyPdf/Firmath.UiAcceptance.VerifyPdf.csproj` (Exe, `net11.0`, referencia a `Firmath.Pruebas.Comun`), `Program.cs` y `VerifyPdfCommand.cs`
- Crear: `tests/Firmath.UiAcceptance.VerifyPdf.Tests/…` (xUnit), y añadir los dos proyectos a `Firmath.slnx` y a `Firmath.Linux.slnf`
- Modificar: `tools/ui-acceptance/Private/Results.ps1` (añadir `Test-SignedPdf`)

**Interfaces:**
- Produce:
  - `VerifyPdfCommand.Run(string pdfPath, TextWriter output) -> int`. Escribe un JSON `{ "file": …, "signatures": [ { "intact": bool, "coversWholeFile": bool, "error": string|null } ] }`. Devuelve 0 si hay al menos una firma y todas son `intact` sin error, 1 si alguna falla y 2 si el fichero no existe o no es un PDF.
  - `Test-SignedPdf -Path <string> -ExpectedSignatures <int> -> [pscustomobject]` en PowerShell. Llama a `dotnet run --project tests/Firmath.UiAcceptance.VerifyPdf -- <path>` y lanza una excepción si el código no es 0 o si el número de firmas no coincide.

- [ ] **Paso 1: escribir las pruebas que fallan** (xUnit):
  - `Run_PdfFirmadoUnaVez_DevuelveCeroYUnaFirmaIntegra`: firmar un PDF con las fixtures de `Firmath.Pruebas.Comun` (`PkiDePrueba` + motor iText) en una carpeta temporal cuyo nombre contenga un espacio («Expediente para Registro»). Esperado: código 0 y `signatures.Length == 1`, con `intact`.
  - `Run_PdfModificadoTrasFirmar_DevuelveUno`: cambiar un byte dentro del ByteRange firmado. Esperado: 1.
  - `Run_FicheroInexistente_DevuelveDos`.
- [ ] **Paso 2:** ejecutar `dotnet test tests/Firmath.UiAcceptance.VerifyPdf.Tests` y confirmar que FALLA.
- [ ] **Paso 3:** implementar, delegando en `VerificadorIndependiente.Verificar(byte[])`.
- [ ] **Paso 4:** ejecutar de nuevo y confirmar que PASA. Confirmar también que `dotnet build Firmath.slnx` compila.
- [ ] **Paso 5:** commit: «Prueba de aceptación: verificación independiente de los PDF firmados».

### Task 6: Generador del informe

**Ficheros:**
- Crear: `tools/ui-acceptance/Private/Report.ps1`, `tools/ui-acceptance/tests/Report.Tests.ps1`, `tools/ui-acceptance/tests/fixtures/results-sample.jsonl` (con una línea cortada al final)

**Interfaces:**
- Consume: el formato de `results.jsonl` de la tarea 1 y el catálogo de la tarea 8 (título y área de cada `CaseId`).
- Produce: `New-UiReport -RunDirs <string[]> -Catalog <string> -OutFile <string>`. Escribe un Markdown con:
  - un resumen: equipos, versión, fechas y totales por estado y plataforma;
  - una tabla por área con caso, título, plataforma, estado y evidencia (enlace relativo a la captura);
  - las incidencias (casos `fail` o `blocked` con su nota);
  - las líneas ilegibles;
  - otras capas de prueba, con el total de `dotnet test` que se pasa en `-UnitTestSummary <string>`.

- [ ] **Paso 1: escribir las pruebas que fallan**:
  - Con `results-sample.jsonl` (3 pass, 1 fail, 1 línea cortada), el informe contiene «3 superados», «1 fallido» y una sección «Líneas ilegibles» con el número de la línea.
  - Un `CaseId` que no está en el catálogo aparece con el título «(sin catálogo)».
  - `-OutFile` dentro de una carpeta con espacios funciona.
- [ ] **Paso 2:** ejecutar `Invoke-Pester tools/ui-acceptance/tests/Report.Tests.ps1` y confirmar que FALLA.
- [ ] **Paso 3:** implementar.
- [ ] **Paso 4:** ejecutar de nuevo y confirmar que PASA.
- [ ] **Paso 5:** commit: «Prueba de aceptación: generador del informe».

### Task 7: `AutomationId` en las dos apps

**Ficheros:**
- Modificar: las 10 páginas de `src/Firmath.App.WinUI/Vistas/*.xaml` y de `src/Firmath.App.Maui/Vistas/*.xaml`, y `MainWindow.xaml` / `AppShell.xaml` para la navegación
- Crear: `tests/ui-acceptance/automation-ids.json` (lista de ids, con las plataformas de cada uno)
- Crear: la prueba `AutomationIdsTests` en `tests/Firmath.Presentation.Tests/AutomationIdsTests.cs`

**Interfaces:**
- Consume: las notas de la tarea 3, que dicen qué controles necesitan id.
- Produce: los ids de `automation-ids.json`, que usan las tareas 9 y 10.

- [ ] **Paso 1: escribir la prueba que falla**. `CadaIdDelCatalogoEstaEnSusVistas` lee `automation-ids.json` y, para cada id y plataforma (`winui`/`maui`), comprueba que aparece como `AutomationProperties.AutomationId="<id>"` en algún `.xaml` de `src/Firmath.App.WinUI` o como `AutomationId="<id>"` en `src/Firmath.App.Maui`. Una segunda prueba, `NingunIdEstaRepetidoEnLaMismaVista`, comprueba que no hay ids duplicados en un mismo `.xaml`.
- [ ] **Paso 2:** ejecutar `dotnet test tests/Firmath.Presentation.Tests --filter AutomationIds` y confirmar que FALLA.
- [ ] **Paso 3:** añadir los ids a las vistas.
- [ ] **Paso 4:** ejecutar de nuevo y confirmar que PASA. Compilar las dos apps en Debug y comprobar en vivo un id por pantalla con `Wait-WinElement` y `Wait-AndroidElement`.
- [ ] **Paso 5:** commit: «AutomationId en las pantallas de Windows y Android».

### Task 8: Catálogo de escenarios

**Ficheros:**
- Crear: `tests/ui-acceptance/scenarios/01-acceptance-welcome.md`, `02-certificates.md`, `03-create-signature.md`, `04-sign.md`, `05-verify.md`, `06-recent.md`, `07-settings.md`, `08-system-integration.md`, `09-errors.md`, y `catalog.json` (generado a mano o por guion: `CaseId`, título, área, plataforma, captura de manual o `null`, y `manual: true|false`)

**Interfaces:**
- Produce: los `CaseId` con el formato `UI-<W|A>-<AREA>-<nn>` (área: `WELCOME`, `CERT`, `CREATE`, `SIGN`, `VERIFY`, `RECENT`, `SETTINGS`, `SYSTEM`, `ERROR`), que usan las tareas 6, 9 y 10.

- [ ] **Paso 1:** escribir los casos, a partir de `docs/comprobacion-manual-fase-1.md`, de las notas de la tarea 3 y de los marcadores `[CAPTURA: …]` de los dos borradores de manual en `D:\Libraries\GitHub\Proyectos\PA068_FIRMATH\doc.firmath\Expediente para Registro\borradores\`. Cada marcador tiene que corresponder a un caso (automático o `manual: true`) y cada caso lleva precondición, pasos, resultado esperado y captura. Casos obligatorios:
  - firma visible, invisible y segunda firma;
  - los cuatro estados de Verificar («Válida» con el certificado real de XETID; «No comprobada» con el certificado de prueba; «Documento modificado»; «No válida»);
  - que la opción de revocación no aparece (#23);
  - «Ver firmas» y vuelta a Colocar (#24);
  - confirmación de «Quitar» (#25);
  - cambio de tema con la barra lateral (#2);
  - aviso de vencimiento (#26) y etiqueta del emisor (#27).
- [ ] **Paso 2:** comprobar la cobertura de los marcadores con un pequeño guion `tools/ui-acceptance/Test-ManualCoverage.ps1`. Tiene que listar cero marcadores sin caso.
- [ ] **Paso 3:** commit: «Prueba de aceptación: catálogo de escenarios».

### Task 9: Guiones de escenario de Windows

**Ficheros:**
- Crear: `tests/ui-acceptance/windows/Invoke-WindowsPass.ps1` (pasada completa) y un `<NN>-<area>.ps1` por fichero del catálogo
- Crear: `tests/ui-acceptance/data/` con PDF de ejemplo neutros (uno sin firmar, uno ya firmado y uno modificado tras firmar), generados por `New-UiTestData.ps1` con `Firmath.Pruebas.Comun`

**Interfaces:**
- Consume: las tareas 1, 2, 5, 7 y 8.
- Produce: `Invoke-WindowsPass.ps1 [-Areas <string[]>] [-Root out/ui-acceptance] -> <Run.Dir>`.

- [ ] **Paso 1:** escribir `New-UiTestData.ps1` y comprobar que genera los tres PDF, y que `Test-SignedPdf` da 1 firma para el firmado y falla para el modificado.
- [ ] **Paso 2:** escribir un guion por área. Cada caso del catálogo con `W` y `manual: false` se implementa con `Invoke-UiStep` y una captura. Cada PDF firmado se comprueba con `Test-SignedPdf`. Los casos `manual: true` se anotan con `Write-UiResult -Status manual`.
- [ ] **Paso 3:** ejecutar `./tests/ui-acceptance/windows/Invoke-WindowsPass.ps1` sobre la compilación de desarrollo. Esperado: cada caso automático aparece una vez en `results.jsonl`, y los `fail` corresponden solo a issues ya abiertos o se abren ahora.
- [ ] **Paso 4:** commit: «Prueba de aceptación: escenarios de Windows».

### Task 10: Guiones de escenario de Android

**Ficheros:**
- Crear: `tests/ui-acceptance/android/Invoke-AndroidPass.ps1 -Serial <string>` y un `<NN>-<area>.ps1` por área

**Interfaces:**
- Consume: las tareas 1, 4, 5, 7, 8 y 9 (los datos de prueba). Los PDF se pasan al teléfono con `adb push` a `/sdcard/Download/FIRMATH-UIT/`, y los firmados se traen con `adb pull` para comprobarlos con `Test-SignedPdf`.

- [ ] **Paso 1:** escribir un guion por área, como en la tarea 9. El camino principal de «Abrir con» va por la interfaz real de Mis archivos de Samsung. Las variantes se lanzan con `am start -a android.intent.action.VIEW -d <uri>` y se anotan como simuladas en `note`.
- [ ] **Paso 2:** ejecutar `./tests/ui-acceptance/android/Invoke-AndroidPass.ps1 -Serial 192.168.1.106:34485` sobre la compilación de desarrollo, con el mismo criterio que en la tarea 9.
- [ ] **Paso 3:** commit: «Prueba de aceptación: escenarios de Android».

### Task 11: Pasada formal sobre la versión candidata 1.0.0 e informe

Requisitos previos: #2, #23, #24 y #25 cerrados; los artefactos `.exe` y APK de la versión candidata 1.0.0 descargados del Release (o compilados por el workflow de la etiqueta de la versión candidata).

- [ ] **Paso 1:** desinstalar la versión de desarrollo en el PC y en el SM-A165F, e instalar el `.exe` y el APK de la versión candidata. Comprobar en Ajustes que la versión es 1.0.0.
- [ ] **Paso 2:** ejecutar `Invoke-WindowsPass.ps1` e `Invoke-AndroidPass.ps1`. Repetir el área que falle cuando se publique una versión candidata nueva, más una pasada rápida por todas las áreas, como dice el diseño.
- [ ] **Paso 3:** ejecutar `dotnet test` en la solución y guardar el resumen. Si hay tiempo, pasar solo las áreas `SIGN` y `VERIFY` en un emulador con API 24 (Android 7). Si no se hace, el informe dice que Android 7 no se probó en un dispositivo.
- [ ] **Paso 4:** `New-UiReport -RunDirs <las dos carpetas> -Catalog tests/ui-acceptance/scenarios/catalog.json -OutFile "D:\Libraries\GitHub\Proyectos\PA068_FIRMATH\doc.firmath\Expediente para Registro\borradores\Informe_de_Pruebas_FIRMATH_v1.0.0.md" -UnitTestSummary <resumen>`. Copiar al expediente las capturas marcadas para manuales, en `borradores\capturas\`.
- [ ] **Paso 5:** revisar a mano que ninguna captura publicada muestre datos del certificado real.
- [ ] **Paso 6:** commit en el repo de los cambios que haya en los escenarios. El informe y las capturas viven en el expediente, no en el repo.

### Task 12: Revisión detallada contra el diseño inicial

Lo pidió el usuario el 2026-12-02 como tarea final. La referencia es el lienzo de diseño «FIRMATH — Pantallas» (https://claude.ai/artifact/7pKPMQ5AonRJcAmcMx4pcX), que usa el sistema de diseño FIRMATH. Tiene 11 artboards de 1280×800:

1. Bienvenida (`Main.dc.html`)
2. Importar certificado (`Certificado.dc.html`)
3. Crear mi firma (`CrearFirma.dc.html`)
4. Mesa (`Mesa.dc.html`)
5. Colocar (`Colocar.dc.html`)
6. Confirmar (`Confirmar.dc.html`)
7. Firmado (`Firmado.dc.html`)
8. Verificar (`Verificar.dc.html`)
9. Mis certificados (`Certificados.dc.html`)
10. Ajustes (`Ajustes.dc.html`)
11. Estados de error (`Estados.dc.html`)

**Ficheros:**
- Crear: `tests/ui-acceptance/design-review.md`, con una sección por artboard
- Las capturas van a la carpeta de la pasada, en `out/`

**Interfaces:**
- Consume: las tareas 2, 4 y 7 (controladores e ids) y la pasada formal de la tarea 11, que es la fuente de las capturas de la app.

- [ ] **Paso 1:** leer del lienzo `project/canvas.json`, los 11 `.dc.html` y el `tokens.json` del sistema de diseño FIRMATH (Artifact `read` con `paths`). Se lee solo, sin modificar el lienzo.
- [ ] **Paso 2:** para cada artboard, sacar la captura de la pantalla equivalente en Windows (ventana de 1280×800 al 100 %) y en Android, en el mismo estado que dibuja el artboard. Comparar por puntos:
  - estructura y orden de los bloques;
  - textos (palabra por palabra);
  - tipografía, colores contra los tokens, espaciado y radios;
  - estados (vacío, error, cargando, éxito);
  - controles y su comportamiento (los artboards son navegables);
  - accesibilidad visible (foco, contraste).
- [ ] **Paso 3:** clasificar cada diferencia en una de tres categorías:
  - **desviación aceptada**, por un ADR (p. ej. 0004/0005, navegación) o por un ticket cerrado;
  - **fallo**, que lleva un issue con las etiquetas `bug` y `needs-triage`, con las dos capturas;
  - **mejora del diseño en la app**, que se anota para actualizar el lienzo si el usuario lo pide.
- [ ] **Paso 4:** escribir `design-review.md`, con una tabla por artboard (punto, diseño, app, categoría, issue) y un resumen con los totales.
- [ ] **Paso 5:** commit: «Revisión de la interfaz contra el diseño inicial».
