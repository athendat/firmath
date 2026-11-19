# Distribución de FIRMATH para Windows

FIRMATH para Windows es una app WinUI 3 empaquetada como **MSIX de proyecto único** (`src/Firmath.App.WinUI`),
solo para **x64**, **self-contained** (el paquete lleva el runtime de .NET y el del Windows App SDK) y firmada con
un **certificado propio de ATHENDAT**. Se publica en los GitHub Releases del repositorio (privado por ahora).

## Identidad del paquete

| Campo | Valor |
|---|---|
| `Identity/@Name` | `ATHENDAT.FIRMATH` |
| `Identity/@Publisher` | `CN=ATHENDAT, O=ATHENDAT, C=CU` |
| `PublisherDisplayName` | `ATHENDAT` |
| `Application/@Id` | `App` |
| Familia del paquete | `ATHENDAT.FIRMATH_<hash del Publisher>` |
| AUMID | `<familia>!App` |

El `Publisher` del manifiesto tiene que ser **idéntico** al sujeto del certificado que firma el paquete; si no,
Windows lo rechaza. Cambiar `Name` o `Publisher` crea otra familia de paquete: Windows la trata como otra app
(no actualiza la anterior y sus datos locales no pasan). Por eso no deben cambiarse tras el primer lanzamiento.

Nada del código fija la familia ni el AUMID: la DLL del menú del Explorador
(`src/Firmath.ShellExtension/FirmarConFirmath.cpp`) los calcula con `GetCurrentPackageFamilyName` + `!App`, y la
instancia única usa la clave fija `FIRMATH` (`AppInstance.FindOrRegisterForKey`), que es por paquete.

## Versión

La versión única es `VersionPrefix` (y `VersionSuffix`) de `Directory.Build.props`. El objetivo
`VersionDelPaquete` del csproj escribe `X.Y.Z.0` en `Package.appxmanifest` al compilar. En CI no hace falta
confirmar nada: si el manifiesto confirmado está desfasado, el build lo corrige en la copia del runner y el
workflow solo avisa. El MSIX no admite sufijos: `1.2.0-beta.1` da un paquete `1.2.0.0` (el nombre del archivo
sí lleva el sufijo).

## Certificado de firma

- Autofirmado, sujeto `CN=ATHENDAT, O=ATHENDAT, C=CU`, RSA 4096, SHA-256, uso «Firma de código»
  (1.3.6.1.5.5.7.3.3), válido del 2026-11-19 al 2031-11-19.
- Huella (SHA-1): `5ECB3D11AEE2E13DA7DA5346541C56129E0E7030`.
- La parte pública está en el repositorio: `tools/firma-windows/FIRMATH-ATHENDAT.cer`.
- El `.pfx` (clave privada) y su contraseña **no** están en el repositorio. La copia maestra está fuera de él,
  con un `LEEME.txt` que explica qué hacer; en GitHub están en los secretos del repositorio
  `WINDOWS_CERT_PFX_BASE64` (el `.pfx` en Base64) y `WINDOWS_CERT_PASSWORD`.
- Las firmas llevan sello de tiempo RFC 3161 (DigiCert), así que los paquetes ya publicados siguen siendo válidos
  después de que caduque el certificado.

### Renovar el certificado (antes de noviembre de 2031)

1. Generar un certificado nuevo con **el mismo sujeto** (así el `Publisher` y la familia del paquete no cambian
   y las actualizaciones siguen funcionando), por ejemplo:

   ```powershell
   New-SelfSignedCertificate -Type Custom -Subject 'CN=ATHENDAT, O=ATHENDAT, C=CU' `
     -KeyAlgorithm RSA -KeyLength 4096 -HashAlgorithm SHA256 -KeyUsage DigitalSignature `
     -KeyExportPolicy Exportable -NotAfter (Get-Date).AddYears(5) `
     -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}') `
     -CertStoreLocation Cert:\CurrentUser\My
   ```

2. Exportar el `.pfx` (con contraseña nueva) y el `.cer`; guardarlos fuera del repositorio y actualizar el
   `LEEME.txt`; borrar el certificado del almacén `CurrentUser\My`.
3. Reemplazar `tools/firma-windows/FIRMATH-ATHENDAT.cer` y añadir la huella nueva a `$HuellasAceptadas` en
   `tools/firma-windows/Instalar-certificado-FIRMATH.ps1`.
4. Actualizar los secretos (sin que los valores salgan por pantalla):

   ```powershell
   [Convert]::ToBase64String([IO.File]::ReadAllBytes("$PWD\FIRMATH-ATHENDAT.pfx")) | gh secret set WINDOWS_CERT_PFX_BASE64 --repo athendat/firmath
   Get-Content .\contraseña.txt -Raw | gh secret set WINDOWS_CERT_PASSWORD --repo athendat/firmath
   ```

5. Cada equipo tendrá que instalar el `.cer` nuevo (con el script) antes de la primera actualización firmada
   con él.

Si la clave se filtra: quitar el certificado de `TrustedPeople` en los equipos, generar uno nuevo y seguir los
pasos anteriores.

## Instalar FIRMATH en un equipo

Archivos de cada Release: `FIRMATH-<versión>-windows-x64.msix`, `FIRMATH-ATHENDAT.cer`,
`Instalar-certificado-FIRMATH.ps1` y `SHA256SUMS-windows.txt`.

1. **Una vez por equipo:** descargar `FIRMATH-ATHENDAT.cer` e `Instalar-certificado-FIRMATH.ps1` en la misma
   carpeta y ejecutar el script (clic derecho > «Ejecutar con PowerShell», o
   `powershell -ExecutionPolicy Bypass -File .\Instalar-certificado-FIRMATH.ps1`). Pide permisos de
   administrador, comprueba que el `.cer` es el de ATHENDAT (sujeto y huella) y lo añade a
   *Equipo local > Personas de confianza* (`LocalMachine\TrustedPeople`).
2. Abrir el `.msix` (lo instala el Instalador de aplicaciones de Windows) o, en PowerShell,
   `Add-AppxPackage .\FIRMATH-<versión>-windows-x64.msix`.
3. Para actualizar basta con instalar el MSIX de la versión nueva: misma familia, versión mayor.

Opcional: comprobar el archivo con `Get-FileHash -Algorithm SHA256` frente a `SHA256SUMS-windows.txt`.

Requisitos: Windows 10 1903 (18362) o posterior, o Windows 11, x64. Aunque el manifiesto declara como mínimo
1809 (17763), las apps self-contained empaquetadas en MSIX no funcionan en 1809 (limitación del Windows App SDK).
La instalación de paquetes de fuera de la Tienda («sideloading») viene activada por omisión desde Windows 10
2004; en versiones anteriores puede hacer falta activarla en *Configuración > Para programadores*.

## El workflow `release-windows.yml`

- **Disparadores:** la etiqueta `vX.Y.Z` (la misma del lanzamiento de Android) y `workflow_dispatch` con
  `publicar` (falso por omisión). A mano, sin `publicar`, compila, prueba, firma y deja el MSIX como artefacto
  `lanzamiento-windows` del workflow, sin tocar ningún Release.
- **Runner:** `windows-latest` de GitHub (Windows Server 2025 con Visual Studio 2026).
- **Pasos:** comprueba que la etiqueta coincide con la versión; prueba (`Windows.Common.Tests` y las demás
  baterías); crea el MSIX x64 Release self-contained sin firmar; comprueba la identidad, la versión y que lleva
  `Firmath.ShellExtension.dll`; lo firma con `signtool` (el `.pfx` se descodifica en `$RUNNER_TEMP` y se borra
  siempre al final) y sello de tiempo `/tr http://timestamp.digicert.com /td sha256`; verifica la firma (y que
  el firmante es el `.cer` del repositorio); lo renombra a `FIRMATH-<versión>-windows-x64.msix` y escribe
  `SHA256SUMS-windows.txt`.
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

## Compilar y firmar a mano

```powershell
dotnet publish src/Firmath.App.WinUI/Firmath.App.WinUI.csproj -c Release -r win-x64 -p:Platform=x64 `
  -p:GenerateAppxPackageOnBuild=true -p:AppxPackageSigningEnabled=false -p:AppxBundle=Never `
  -p:UapAppxPackageBuildMode=SideloadOnly -p:AppxPackageDir="$env:TEMP\firmath-msix\"
& "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.0.26100.0\x64\signtool.exe" sign /fd SHA256 `
  /f <ruta>\FIRMATH-ATHENDAT.pfx /p <contraseña> /tr http://timestamp.digicert.com /td sha256 <ruta del .msix>
```

Hace falta Visual Studio con las herramientas de C++ para que el paquete lleve el menú del Explorador. El
despliegue de desarrollo (`winapp run` sobre la salida de Debug) no necesita el certificado.

**Desarrollo y lanzamiento en el mismo equipo.** El despliegue de desarrollo (`winapp run`) y el MSIX publicado
tienen la misma identidad (`ATHENDAT.FIRMATH`), así que en un equipo solo puede haber uno de los dos: registrar
uno sustituye al otro. Además, todos los paquetes de FIRMATH declaran el mismo CLSID para «Firmar con FIRMATH»:
si quedan dos paquetes distintos registrados a la vez (por ejemplo, el de desarrollo con la identidad antigua y
uno de prueba), al quitar uno el menú del Explorador puede desaparecer también para el otro. Solución: dejar un
solo paquete (`Get-AppxPackage *FIRMATH*`, `Get-AppxPackage 05b84b88* | Remove-AppxPackage` para el de la
identidad antigua), volver a desplegar y, si el menú no aparece, reiniciar el Explorador de Windows.

## Pendiente: distribución pública y actualización automática

Hoy el repositorio es privado: solo quien tenga acceso puede descargar los archivos del Release. Para abrirlo
al público:

1. **Alojamiento público** de los archivos: hacer público el repositorio (o uno solo de lanzamientos, p. ej.
   `athendat/firmath-releases`, al que el workflow suba los archivos con un token con permiso sobre él), o
   subirlos a un servidor web propio de ATHENDAT. Las URL tienen que ser estables y HTTPS.
2. **Archivo `.appinstaller`** para la actualización automática: un XML que apunta al MSIX y dice cada cuánto
   comprobar actualizaciones. Ejemplo (las URL son de ejemplo):

   ```xml
   <?xml version="1.0" encoding="utf-8"?>
   <AppInstaller xmlns="http://schemas.microsoft.com/appx/appinstaller/2021"
                 Version="0.2.0.0" Uri="https://descargas.example/firmath/FIRMATH.appinstaller">
     <MainPackage Name="ATHENDAT.FIRMATH" Publisher="CN=ATHENDAT, O=ATHENDAT, C=CU"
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
3. **Confianza:** con el certificado autofirmado cada equipo sigue necesitando el `.cer` en
   `TrustedPeople`. Para que no haga falta, firmar con un certificado de firma de código de una autoridad de
   confianza pública (o Azure Trusted Signing) cuyo sujeto sea el mismo `Publisher`; si el sujeto cambia, cambia
   la familia del paquete y hay que migrar a los usuarios. Alternativa: publicar en la Microsoft Store, que
   firma el paquete ella misma.
4. Opcional: un manifiesto de WinGet que apunte al MSIX público.
