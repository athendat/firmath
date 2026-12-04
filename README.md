# FIRMATH

**Firma digital de PDF con validez legal en Cuba, sin conexión.** Hecha por ATHENDAT.

FIRMATH firma un PDF con tu certificado digital en tres pasos (abrir, colocar y firmar) y comprueba las firmas de los PDF que recibes. Todo ocurre en tu equipo: el documento nunca sale de él.

Comprobado con certificados de XETID, cuya cadena termina en la raíz nacional incluida en la app, en archivos `.p12` o `.pfx`. Las demás autoridades cubanas (Softel, Tecnomática, Segurmática y DATYS) están pendientes de comprobar.

## Qué hace

- **Firmar.** Eliges el PDF, colocas la apariencia de tu firma en la página (o eliges una firma invisible), escribes la contraseña del certificado y obtienes un archivo firmado nuevo. El original no se toca. Una segunda firma conserva la primera.
- **Verificar.** Para cada firma de un PDF recibido muestra uno de cuatro estados, en español llano: *Válida*, *No comprobada*, *Documento modificado* o *No válida*. Los detalles técnicos quedan en una sección plegable.
- **Tu firma.** La apariencia se dibuja con el dedo, el ratón o el lápiz, se escribe con una letra manuscrita o se toma de una imagen, con nombre, fecha y hora, lugar, motivo y logo opcionales. Una imagen sola no es una firma digital: FIRMATH siempre añade la firma con tu certificado.
- **Mis certificados.** Guarda los certificados que recuerdas, cifrados en el equipo. La contraseña nunca se guarda.
- **Sello de tiempo.** Opcional: sello RFC 3161. Solo se envía una huella del documento. La comprobación de certificados revocados en línea (OCSP/CRL) queda fuera de la 1.0 (ADR 0006).
- **Confianza acotada.** Verificar solo confía en las autoridades cubanas incluidas en la app, igual en todos los equipos y sin usar el almacén del sistema.

## Plataformas

| Plataforma | Tecnología | Estado |
| --- | --- | --- |
| Windows 10 y 11 | WinUI 3 (MSIX de proyecto único), con menú «Firmar con FIRMATH» en el Explorador | Fase 1 |
| Android 7 o posterior | .NET MAUI (`net11.0-android`), distribución por APK | Fase 1 |
| Windows (WPF) | Solo el esqueleto | Fase 2 |

iOS no está en el alcance.

## Arquitectura

Capas, de dentro hacia fuera, bajo `src/`:

| Proyecto | Qué contiene |
| --- | --- |
| `Firmath.Core` | Casos de uso y reglas del producto (firmar, verificar, elegir el hash, estados de las firmas) y los puertos que usan. No conoce ninguna biblioteca PDF ni ninguna interfaz. |
| `Firmath.Infrastructure` | Lo que no depende del motor PDF: CMS, PKCS#12, sello de tiempo y, sin registrar en la 1.0, OCSP/CRL, con BouncyCastle; almacenes de ajustes y certificados. |
| `Firmath.Pdf.IText` | Motor PDF por defecto de las apps (iText 9.8), portado de la demo. |
| `Firmath.Pdf.MiPdf` | Motor PDF alternativo (miPDFlib, Apache-2.0); no se incluye en las apps, pero conserva sus pruebas. |
| `Firmath.Presentation` | ViewModels, navegación y textos en español, compartidos por todas las apps. |
| `Firmath.App.WinUI` | App de Windows (WinUI 3). |
| `Firmath.App.Maui` | App de Android (.NET MAUI). |
| `Firmath.App.Wpf` | Esqueleto de la fase 2. |
| `Firmath.Windows.Common` | Piezas de Windows compartidas por las apps de escritorio. |
| `Firmath.ShellExtension` | Menú del Explorador de Windows (C++). |

Las decisiones importantes están en `docs/adr/`:

- [ADR 0001](docs/adr/0001-biblioteca-pdf-mipdflib-con-itext-de-respaldo.md): miPDFlib como biblioteca PDF, con iText como respaldo.
- [ADR 0002](docs/adr/0002-confianza-solo-en-autoridades-cubanas-incluidas.md): confianza solo en las autoridades cubanas incluidas.
- [ADR 0003](docs/adr/0003-motor-pdf-intercambiable-con-reglas-en-core.md): motor PDF intercambiable, con las reglas en Core.
- [ADR 0006](docs/adr/0006-sin-revocacion-en-linea-en-1-0.md): la comprobación de revocación en línea queda fuera de la 1.0.
- [ADR 0007](docs/adr/0007-sin-modo-oscuro-en-1-0.md): sin modo oscuro en la 1.0. Sustituido por el ADR 0008.
- [ADR 0008](docs/adr/0008-tres-temas-claro-oscuro-y-sistema.md): tres temas, Claro, Oscuro y Sistema, con un token por esquema y un solo interruptor.

El vocabulario del dominio (firma, apariencia, colocación, sello de tiempo…) está en [`GLOSSARY.md`](GLOSSARY.md). La especificación de la fase 1 y sus tickets, en [`.scratch/firmath-fase-1/`](.scratch/firmath-fase-1/spec.md).

## Requisitos

- SDK de .NET 10 y SDK de .NET 11 (Core y Presentation compilan para los dos; Android y las pruebas usan .NET 11, WinUI usa .NET 10).
- Windows 10 u 11 con el Windows App SDK (llega por NuGet) y las herramientas de MSIX.
- Visual Studio con la carga de trabajo de C++ (Herramientas de C++ para x86/x64), para compilar el menú del Explorador. Sin ella el paquete se genera igual, pero sin el menú moderno.
- Para Android: la carga de trabajo `maui-android` (`dotnet workload install maui-android`), un JDK 17 o posterior y el SDK de Android.
- La CLI `winapp` para ejecutar la app de Windows con identidad de paquete.

## Compilar y probar

```powershell
dotnet build Firmath.slnx
dotnet test
```

### Desplegar para probar en Windows

```powershell
dotnet build src/Firmath.App.WinUI -c Debug -p:Platform=x64
winapp run src/Firmath.App.WinUI/bin/x64/Debug/net10.0-windows10.0.19041.0/win-x64 --detach
```

### Desplegar para probar en Android

Con un teléfono o un emulador conectado:

```powershell
dotnet build src/Firmath.App.Maui -f net11.0-android -c Debug -t:Run
```

En los teléfonos con MIUI (Xiaomi), activa «Instalar mediante USB» en las opciones de desarrollador, o la instalación por `adb` fallará. La compilación Debug lleva los ensamblados dentro del APK porque el despliegue rápido falla en MIUI.

## Pruebas

Las pruebas se organizan en cuatro costuras. Todas usan el motor y la criptografía reales y simulan solo lo que está en los bordes:

- **S1, casos de uso de Core** (`tests/Firmath.Core.Tests`, `tests/Firmath.Infrastructure.Tests`): con miPDFlib, el CMS y BouncyCastle reales. Solo se simulan el reloj, la revocación, el sello de tiempo (una TSA local) y los almacenes en memoria.
- **S2, batería de contrato de `IPdfEngine`** (`tests/Firmath.Pdf.Contract.Tests`): una sola batería abstracta que se ejecuta contra miPDFlib y contra iText. Un motor nuevo solo es válido si la supera.
- **S3, ViewModels de Presentation** (`tests/Firmath.Presentation.Tests`): con Core y el motor reales; se simulan la navegación, el selector de archivos, el tema y demás servicios de la interfaz.
- **S4, comprobación manual**: lo que solo se ve con los ojos y las manos, en [`docs/comprobacion-manual-fase-1.md`](docs/comprobacion-manual-fase-1.md).

Los certificados de prueba se generan autofirmados al ejecutar las pruebas. Nunca se guardan certificados reales en el repositorio.

## Versionado y lanzamientos

FIRMATH usa [Versionado Semántico](https://semver.org/lang/es/) con **una sola versión para todo el producto**, definida en `Directory.Build.props` (`VersionPrefix` y, si hace falta, `VersionSuffix`). De ahí salen:

- las versiones de los ensamblados y los paquetes;
- Android: `versionName` es la versión del producto y `versionCode` es `mayor*10000 + menor*100 + parche` (0.1.0 es 100); CI puede forzarlo con `-p:ApplicationVersion=`;
- Windows: la versión del paquete MSIX es `X.Y.Z.0`; el build sincroniza `Package.appxmanifest`;
- la versión que se ve en Ajustes.

Para publicar una versión: sube `VersionPrefix` (y `VersionSuffix` si es una versión previa), añade la sección `## [X.Y.Z]` al [`CHANGELOG.md`](CHANGELOG.md), súbelo a `main` y crea y sube la etiqueta `vX.Y.Z`:

```bash
git tag -a v0.1.0 -m "FIRMATH 0.1.0"
git push origin v0.1.0
```

## Integración continua y lanzamientos

Tres workflows de GitHub Actions, en `.github/workflows/`:

- **`ci.yml`**: en cada push a `main` y en cada pull request compila y prueba en Linux lo que no depende de Windows, según el filtro de solución `Firmath.Linux.slnf` (Core, Infrastructure, Presentation, los motores PDF y sus pruebas, para net10.0 y net11.0). Quedan fuera WinUI, WPF, `Windows.Common`, sus pruebas y el menú del Explorador (C++), que solo compilan en Windows, y la app MAUI, que se compila en el lanzamiento.
- **`release-android.yml`**: al subir una etiqueta `vX.Y.Z` (o `vX.Y.Z-sufijo`) comprueba que coincide con `Directory.Build.props` y que el `CHANGELOG.md` tiene la sección de esa versión (si no, falla), instala la carga de trabajo y el SDK de Android, ejecuta las pruebas, firma el APK y crea el GitHub Release con las notas del `CHANGELOG.md`. Es una versión previa si lleva sufijo.
- **`release-windows.yml`**: con la misma etiqueta, en un runner `windows-latest` de GitHub, ejecuta las pruebas de `Windows.Common`, publica el MSIX firmado (`Publicar-FIRMATH.ps1`), genera el instalador con Inno Setup (`Generar-Instalador.ps1`) y adjunta `FIRMATH-Setup-<versión>.exe` y `SHA256SUMS-windows.txt` al mismo Release (lo crea si el de Android aún no lo hizo). Falla si el MSIX no lleva el menú del Explorador o no está firmado con el certificado del secreto. A mano (`gh workflow run release-windows.yml -f publicar=false`) deja el instalador como artefacto del workflow.

De Android, el Release lleva tres archivos: `FIRMATH-<versión>-android-arm64-v8a.apk`, `FIRMATH-<versión>-android-armeabi-v7a.apk` y `SHA256SUMS.txt`. Son **dos APK por ABI, no un APK universal** (cada uno pesa menos): el de arm64-v8a sirve en casi todos los teléfonos actuales y el de armeabi-v7a en los de 32 bits. No se incluye x64, que solo sirve en emuladores; el build de Release normal (`dotnet build -c Release`) sigue generando los tres ABI, y el lanzamiento los acota con `-p:AndroidRids=android-arm64 y luego -p:AndroidRids=android-arm`. `versionName` es la versión del producto y `versionCode` sale de la etiqueta (`mayor*10000 + menor*100 + parche`). También se puede lanzar a mano (Actions, «Lanzamiento de Android», o `gh workflow run release-android.yml -f publicar=false`): compila, firma, verifica con `apksigner` y sube los APK como artefacto del workflow, sin crear el Release.

### Firma de Windows

El MSIX se firma con un certificado autofirmado de firma de código cuyo sujeto es `CN=ATHENDAT, O=ATHENDAT, C=CU`, que **no está en el repositorio**. El workflow lo lee de los secretos `WINDOWS_CERT_PFX_BASE64` (el `.pfx` con la clave privada, en base64) y `WINDOWS_CERT_PASSWORD`, lo importa en el almacén del usuario del runner y lo borra al terminar. **Todas las versiones deben firmarse con el mismo certificado**: si cambia, cada equipo tendrá que volver a confiar en el nuevo con permiso de administrador. Conserva una copia segura del `.pfx` y renuévalo antes de que caduque (el workflow falla si le quedan menos de 30 días). Más detalles en [`tools/instalador-windows/README.md`](tools/instalador-windows/README.md).

### Firma de Android

El APK se firma con una clave propia de ATHENDAT que **no está en el repositorio**. Los workflows la leen de estos secretos del repositorio: `ANDROID_KEYSTORE_BASE64` (el almacén en base64), `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS` y `ANDROID_KEY_PASSWORD`. El almacén se decodifica en el directorio temporal del job y se borra siempre al terminar; las contraseñas viajan por variables de entorno, nunca en la línea de comandos. Si se pierde la clave no se podrán publicar más actualizaciones de la misma app, así que conserva una copia segura (gestor de contraseñas o copia de seguridad cifrada). Huella SHA-256 del certificado de firma:

`2D:4F:FE:DE:B1:B1:C5:40:CB:6B:E7:9E:D2:55:75:6B:35:D7:D5:84:E4:EC:83:44:DC:69:7B:DA:62:5B:A5:60`

### Requisitos del runner

Los workflows usan `runs-on: [self-hosted, linux, x64]`: el runner de la organización `dev-lazaro-vps-runner`, del grupo `dev-lazaro-vps` (acceso a repositorios seleccionados; `athendat/firmath` debe estar en la lista). Es un servicio de usuario sin permisos de administrador, así que todo se instala sin ellos:

- Los SDK de .NET 10 y 11 se descargan en cada job (`actions/setup-dotnet`, en un directorio temporal) y `dotnet workload restore` instala ahí la carga de trabajo de Android. Hace falta salida a NuGet y a los servidores de .NET.
- JDK 17 (Temurin) con `actions/setup-java`.
- El SDK de Android se instala con `InstallAndroidDependencies` en `$RUNNER_TOOL_CACHE/firmath-android-sdk` (la caché de herramientas del runner), así persiste entre lanzamientos y solo se descarga la primera vez. Reserva unos 10 GB libres: SDK de Android, SDK y cargas de trabajo de .NET por ejecución, y la compilación del APK.
- Además Git, Bash, `base64`, `sha256sum` y `awk`; `gh` ya lo trae el runner. Los lanzamientos se serializan por etiqueta, pero dos ejecuciones simultáneas comparten la caché del SDK de Android.

## Estado

La fase 1 está terminada (tickets 01 a 21; el 22 espera la [comprobación manual](docs/comprobacion-manual-fase-1.md), todavía pendiente). Versión actual: 0.1.0, ver el [registro de cambios](CHANGELOG.md). La fase 2 trae la app WPF.

## Licencia

FIRMATH es software libre: © 2026 ATHENDAT S.R.L., bajo la [GNU Affero General Public License, versión 3](LICENSE) (`AGPL-3.0-only`). Es la misma licencia que la de iText 9, el motor PDF de las apps.

- [`NOTICE`](NOTICE): componentes de terceros y sus licencias.
- [`TRADEMARKS.md`](TRADEMARKS.md): el nombre FIRMATH, su logo y su icono no forman parte de la licencia; una versión modificada debe publicarse con otro nombre.
- [`SECURITY.md`](SECURITY.md): cómo informar de un fallo de seguridad.
- [`CLA.md`](CLA.md): acuerdo que se acepta al contribuir.
