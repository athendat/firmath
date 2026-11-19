# FIRMATH

**Firma digital de PDF con validez legal en Cuba, sin conexión.** Hecha por ATHENDAT.

FIRMATH firma un PDF con tu certificado digital en tres pasos (abrir, colocar y firmar) y comprueba las firmas de los PDF que recibes. Todo ocurre en tu equipo: el documento nunca sale de él.

Funciona con certificados de las autoridades cubanas (Softel, Tecnomática, Segurmática, XETID y DATYS) en archivos `.p12` o `.pfx`.

## Qué hace

- **Firmar.** Eliges el PDF, colocas la apariencia de tu firma en la página (o eliges una firma invisible), escribes la contraseña del certificado y obtienes un archivo firmado nuevo. El original no se toca. Una segunda firma conserva la primera.
- **Verificar.** Para cada firma de un PDF recibido muestra uno de cuatro estados, en español llano: *Válida*, *No comprobada*, *Documento modificado* o *No válida*. Los detalles técnicos quedan en una sección plegable.
- **Tu firma.** La apariencia se dibuja con el dedo, el ratón o el lápiz, se escribe con una letra manuscrita o se toma de una imagen, con nombre, fecha y hora, lugar, motivo y logo opcionales. Una imagen sola no es una firma digital: FIRMATH siempre añade la firma con tu certificado.
- **Mis certificados.** Guarda los certificados que recuerdas, cifrados en el equipo. La contraseña nunca se guarda.
- **Sello de tiempo y revocación.** Opcionales: sello RFC 3161 y comprobación en línea de certificados revocados (OCSP/CRL). Solo se envía una huella del documento.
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
| `Firmath.Infrastructure` | Lo que no depende del motor PDF: CMS, PKCS#12, OCSP/CRL y sello de tiempo, con BouncyCastle; almacenes de ajustes y certificados. |
| `Firmath.Pdf.MiPdf` | Motor PDF que se usa (miPDFlib, Apache-2.0). |
| `Firmath.Pdf.IText` | Motor PDF de respaldo (iText), portado de la demo; no se incluye en las apps. |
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

Para publicar una versión: sube `VersionPrefix`, anota los cambios en [`CHANGELOG.md`](CHANGELOG.md) y crea la etiqueta `vX.Y.Z`. La automatización con GitHub Actions es: lanzamiento de Android al subir la etiqueta, y CI en cada push.

## Estado

La fase 1 está terminada (tickets 01 a 21; el 22 espera la [comprobación manual](docs/comprobacion-manual-fase-1.md), todavía pendiente). Versión actual: 0.1.0, ver el [registro de cambios](CHANGELOG.md). La fase 2 trae la app WPF.

## Licencia

Propietario — © ATHENDAT. Todos los derechos reservados.
