# Distribución de FIRMATH para Windows

FIRMATH para Windows es una app WinUI 3 empaquetada como **MSIX de proyecto único** (`src/Firmath.App.WinUI`),
solo para **x64** y **sin firmar**. Se publica en los GitHub Releases del repositorio (privado por ahora) en dos
variantes (completa y sin runtime) y se instala con el script `Instalar-FIRMATH.ps1`, que ejecuta
`Add-AppxPackage -AllowUnsigned`.

## Identidad del paquete

| Campo | Valor |
|---|---|
| `Identity/@Name` | `ATHENDAT.FIRMATH` |
| `Identity/@Publisher` | `CN=ATHENDAT, O=ATHENDAT, C=CU, OID.2.25.311729368913984317654407730594956997722=1` |
| `PublisherDisplayName` | `ATHENDAT` |
| `Application/@Id` | `App` |
| Familia del paquete | `ATHENDAT.FIRMATH_<hash del Publisher>` |
| AUMID | `<familia>!App` |

El `OID.2.25.311729368913984317654407730594956997722=1` del `Publisher` es lo que Windows exige para dejar
registrar un paquete sin firmar con `-AllowUnsigned`; sin él, Windows lo rechaza. Es el valor del ejemplo de
Microsoft Learn («Create an unsigned MSIX package»,
<https://learn.microsoft.com/windows/msix/package/unsigned-package>). Por diseño, **un paquete sin firmar nunca
tiene la misma identidad que uno firmado**: eso impide que se haga pasar por uno firmado.

Consecuencia: el día que FIRMATH pase a un paquete firmado (certificado de una autoridad de confianza, Azure
Trusted Signing o la Microsoft Store) habrá que quitar el OID y poner como `Publisher` el sujeto exacto del
certificado, y eso crea **otra familia de paquete = otra app** para Windows: no actualiza la anterior, hay que
desinstalarla y sus datos locales no pasan. Cambiar `Name` o `Publisher` por cualquier otra razón tiene el mismo
efecto, así que no deben tocarse tras el primer lanzamiento.

Nada del código fija la familia ni el AUMID: la DLL del menú del Explorador
(`src/Firmath.ShellExtension/FirmarConFirmath.cpp`) los calcula con `GetCurrentPackageFamilyName` + `!App`, y la
instancia única usa la clave fija `FIRMATH` (`AppInstance.FindOrRegisterForKey`), que es por paquete.

## Versión

La versión única es `VersionPrefix` (y `VersionSuffix`) de `Directory.Build.props`. El objetivo
`VersionDelPaquete` del csproj escribe `X.Y.Z.0` en `Package.appxmanifest` al compilar. En CI no hace falta
confirmar nada: si el manifiesto confirmado está desfasado, el build lo corrige en la copia del runner y el
workflow solo avisa. El MSIX no admite sufijos: `1.2.0-beta.1` da un paquete `1.2.0.0` (el nombre del archivo
sí lleva el sufijo).

## Las dos variantes

| Archivo del Release | Qué lleva | Qué necesita el equipo |
|---|---|---|
| `FIRMATH-<versión>-windows-x64.msix` | Todo: runtime de .NET y runtime del Windows App SDK (self-contained). Unos 116 MB. | Nada más. **Es la recomendada.** |
| `FIRMATH-<versión>-windows-x64-sin-runtime.msix` | Solo la app (unos 43 MB). | El **Windows App Runtime 2.x** (mínimo 2.6.5, x64) y el **.NET 10 Runtime** (x64), instalados antes. |

La variante sin runtime **no incluye ni se publica con ningún instalador de Microsoft**: quien la elija tiene que
bajar esos componentes de los sitios oficiales:

- Windows App Runtime (runtime del Windows App SDK): <https://learn.microsoft.com/windows/apps/windows-app-sdk/downloads>
- .NET 10 Runtime: <https://dotnet.microsoft.com/download/dotnet/10.0>

`Instalar-FIRMATH.ps1` comprueba los dos (el paquete declara la dependencia `Microsoft.WindowsAppRuntime.2`
con `MinVersion` 2.6.5.0) y, si falta alguno, se detiene con un mensaje en español y esos enlaces.

## Instalar FIRMATH en un equipo

Archivos de cada Release: los dos `.msix`, `Instalar-FIRMATH.ps1` y `SHA256SUMS-windows.txt`.

Requisitos: **Windows 11, o Windows 10 21H2 (compilación 19044) o posterior**, x64, y una cuenta de
administrador. Las versiones anteriores no admiten instalar paquetes sin firmar. (Aunque el manifiesto declara
como mínimo 1809, las apps self-contained empaquetadas en MSIX no funcionan en 1809: limitación del Windows App SDK.)

1. Descargar el `.msix` elegido y `Instalar-FIRMATH.ps1` en la misma carpeta.
2. Ejecutar el script: clic derecho > «Ejecutar con PowerShell», o
   `powershell -ExecutionPolicy Bypass -File .\Instalar-FIRMATH.ps1`. Se vuelve a lanzar solo como
   administrador (Windows pide confirmación), comprueba la versión de Windows y, en la variante sin runtime, los
   componentes necesarios, y ejecuta `Add-AppxPackage <msix> -AllowUnsigned`. Si hay varios `.msix` en la
   carpeta usa el completo; para elegir otro: `-Ruta .\FIRMATH-<versión>-windows-x64-sin-runtime.msix`.
3. Para instalar a mano, sin el script, en un PowerShell **como administrador**:
   `Add-AppxPackage .\FIRMATH-<versión>-windows-x64.msix -AllowUnsigned`. Hace falta ser administrador porque un
   paquete sin firmar con código ejecutable se instala para todos los usuarios. No se debe contar con el doble clic en el `.msix`: el Instalador de aplicaciones
   de Windows está pensado para paquetes firmados.

Opcional: comprobar los archivos con `Get-FileHash -Algorithm SHA256` frente a `SHA256SUMS-windows.txt`.

**Actualizar:** descargar el MSIX de la versión nueva (de la misma variante) y volver a ejecutar el script con
él. Misma familia, versión mayor: Windows actualiza sobre la instalada (el script cierra FIRMATH si está abierto)
y conserva los datos. Si la versión no es mayor, el script la reemplaza igualmente
(`-ForceUpdateFromAnyVersion`). Como no hay `.appinstaller` ni firma, no hay actualización automática.

**Desinstalar:** *Configuración > Aplicaciones* o `Get-AppxPackage ATHENDAT.FIRMATH | Remove-AppxPackage -AllUsers`
en PowerShell como administrador.

## El workflow `release-windows.yml`

- **Disparadores:** la etiqueta `vX.Y.Z` (la misma del lanzamiento de Android) y `workflow_dispatch` con
  `publicar` (falso por omisión). A mano, sin `publicar`, compila, prueba y deja los MSIX como artefacto
  `lanzamiento-windows` del workflow, sin tocar ningún Release. (La rama `release/windows` también lo dispara:
  es **temporal**, para probarlo antes de fusionarlo; quitar ese disparador al fusionar.)
- **Runner:** `windows-latest` de GitHub (Windows Server 2025 con Visual Studio 2026).
- **Pasos:** comprueba que la etiqueta coincide con la versión; prueba (`Windows.Common.Tests` y las demás
  baterías); crea los dos MSIX x64 Release sin firmar (completo y `-p:SelfContained=false
  -p:WindowsAppSDKSelfContained=false`); en cada uno comprueba identidad (nombre, `Publisher` con el OID,
  versión, x64), que lleva `Firmath.ShellExtension.dll`, que no lleva `AppxSignature.p7x` y que lleva (o no)
  el runtime según la variante; los renombra a `FIRMATH-<versión>-windows-x64.msix` y
  `FIRMATH-<versión>-windows-x64-sin-runtime.msix`, añade `Instalar-FIRMATH.ps1` y escribe
  `SHA256SUMS-windows.txt`. No usa certificados ni secretos.
- **Release:** el job `release` (solo con etiqueta) es idempotente porque el workflow de Android crea el Release
  de la misma etiqueta: si ya existe, sube los archivos con `gh release upload --clobber`; si no, espera hasta
  unos 15 minutos a que aparezca y, si no aparece, lo crea él con el mismo título (`FIRMATH <versión>`) y las
  notas del CHANGELOG; si la creación choca con la de Android, reintenta la subida.
- **Permisos:** `contents: read` en todo el workflow y `contents: write` solo en el job `release`. Grupo de
  concurrencia por ref.

Para probarlo sin publicar: `gh workflow run release-windows.yml --ref <rama> -f publicar=false` (el archivo
tiene que estar ya en la rama por defecto) y descargar el artefacto con `gh run download`.

### La DLL del menú del Explorador (C++)

`Firmath.ShellExtension.vcxproj` usa `PlatformToolset v145` (Visual Studio 2026). El csproj de la app la compila
con el MSBuild de Visual Studio que encuentra `vswhere` (objetivo `CompilarMenuDelExplorador`) y el workflow
comprueba que la DLL está en el paquete. La imagen `windows-latest` ya trae Visual Studio 2026 con las
herramientas de C++ v145, así que no hace falta nada más. Si el runner (o un equipo) solo tiene Visual Studio
2022, se cambia el conjunto de herramientas sin tocar el vcxproj añadiendo `-p:PlatformToolsetDelMenu=v143` al
`dotnet publish`/`dotnet build` de la app (el csproj se lo pasa al proyecto de C++). Para no depender de cambios
de imagen, se puede fijar `runs-on: windows-2025-vs2026`.

## Compilar a mano

```powershell
# Completo (self-contained)
dotnet publish src/Firmath.App.WinUI/Firmath.App.WinUI.csproj -c Release -r win-x64 -p:Platform=x64 `
  -p:GenerateAppxPackageOnBuild=true -p:AppxPackageSigningEnabled=false -p:AppxBundle=Never `
  -p:UapAppxPackageBuildMode=SideloadOnly -p:AppxPackageDir="$env:TEMP\firmath-msix\completa\"

# Sin runtime
dotnet publish src/Firmath.App.WinUI/Firmath.App.WinUI.csproj -c Release -r win-x64 -p:Platform=x64 `
  -p:SelfContained=false -p:WindowsAppSDKSelfContained=false `
  -p:GenerateAppxPackageOnBuild=true -p:AppxPackageSigningEnabled=false -p:AppxBundle=Never `
  -p:UapAppxPackageBuildMode=SideloadOnly -p:AppxPackageDir="$env:TEMP\firmath-msix\sin-runtime\"
```

Hace falta Visual Studio con las herramientas de C++ para que el paquete lleve el menú del Explorador. El
despliegue de desarrollo (`winapp run` sobre la salida de Debug) crea su propia identidad de depuración y no
depende del `Publisher` del manifiesto ni de ningún certificado.

**Desarrollo y lanzamiento en el mismo equipo.** El MSIX publicado (`ATHENDAT.FIRMATH`) y el despliegue de
desarrollo (`winapp run`, que registra su propio paquete de depuración) son paquetes distintos, pero todos los
paquetes de FIRMATH declaran el mismo CLSID para «Firmar con FIRMATH»: si quedan dos registrados a la vez, al
quitar uno el menú del Explorador puede desaparecer también para el otro. Solución: dejar un solo paquete
(`Get-AppxPackage *FIRMATH*`; el de desarrollo se ve por su nombre, un GUID), volver a desplegar y, si el menú no
aparece, reiniciar el Explorador de Windows.

## Pendiente: distribución pública y actualización automática

Hoy el repositorio es privado: solo quien tenga acceso puede descargar los archivos del Release. Para abrirlo
al público:

1. **Alojamiento público** de los archivos: hacer público el repositorio (o uno solo de lanzamientos, p. ej.
   `athendat/firmath-releases`, al que el workflow suba los archivos con un token con permiso sobre él), o
   subirlos a un servidor web propio de ATHENDAT. Las URL tienen que ser estables y HTTPS.
2. **Firmar el paquete.** Microsoft indica que la instalación sin firma es para probar, no para distribuir
   ampliamente, y un `.appinstaller` (actualización automática) solo funciona con paquetes firmados. Opciones:
   certificado de firma de código de una autoridad de confianza pública, Azure Trusted Signing o la
   Microsoft Store (que firma ella misma). Implica un `Publisher` nuevo, **una identidad de app nueva** (ver
   «Identidad del paquete») y migrar a los usuarios.
3. **Archivo `.appinstaller`** (ya con paquete firmado): un XML que apunta al MSIX y dice cada cuánto comprobar
   actualizaciones. Ejemplo (las URL y el `Publisher` son de ejemplo; el `Publisher` real será el sujeto del
   certificado):

   ```xml
   <?xml version="1.0" encoding="utf-8"?>
   <AppInstaller xmlns="http://schemas.microsoft.com/appx/appinstaller/2021"
                 Version="0.2.0.0" Uri="https://descargas.example/firmath/FIRMATH.appinstaller">
     <MainPackage Name="ATHENDAT.FIRMATH" Publisher="CN=<sujeto del certificado>"
                  Version="0.2.0.0" ProcessorArchitecture="x64"
                  Uri="https://descargas.example/firmath/FIRMATH-0.2.0-windows-x64.msix" />
     <UpdateSettings>
       <OnLaunch HoursBetweenUpdateChecks="24" ShowPrompt="true" UpdateBlocksActivation="false" />
       <AutomaticBackgroundTask />
     </UpdateSettings>
   </AppInstaller>
   ```

   - El workflow lo generaría en cada versión (con `Version` = `X.Y.Z.0` y la URL del MSIX de esa versión) y lo
     publicaría siempre en la **misma URL** (`Uri`), que es la que consultan los equipos instalados.
   - Con GitHub Releases públicos sirve la URL `https://github.com/<org>/<repo>/releases/latest/download/FIRMATH.appinstaller`
     (y el MSIX con su URL de versión); el servidor debe servir `.appinstaller` y `.msix` con tipos MIME
     `application/appinstaller` y `application/msix` si se usa un servidor propio.
   - La primera instalación se hace abriendo el `.appinstaller` (o con
     `Add-AppxPackage -AppInstallerFile <url>`); el protocolo `ms-appinstaller:` del navegador está desactivado
     por omisión en Windows, así que el enlace web debe ser a la descarga del archivo.
   - El MSIX self-contained no tiene dependencias, así que el `.appinstaller` no necesita `<Dependencies>`.
4. Opcional: un manifiesto de WinGet que apunte al MSIX público.
