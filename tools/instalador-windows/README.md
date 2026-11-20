# Instalador de FIRMATH para Windows (MSIX autofirmado + Inno Setup)

Genera `FIRMATH-Setup-<versión>.exe`: un instalador de Inno Setup que lleva dentro el MSIX de FIRMATH (WinUI 3,
self-contained, x64) firmado con un certificado autofirmado, y lo instala **solo para el usuario que lo ejecuta**.

## Generarlo

Requisitos: .NET SDK, Visual Studio con C++ (para el menú «Firmar con FIRMATH» del Explorador) e
[Inno Setup 6.6 o posterior](https://jrsoftware.org/isinfo.php).

```powershell
cd tools\instalador-windows
.\Publicar-FIRMATH.ps1      # MSIX firmado + FIRMATH.cer en salida\  (unos 4 min)
.\Generar-Instalador.ps1    # salida\FIRMATH-Setup-<versión>.exe     (unos 30 s)
```

- `Publicar-FIRMATH.ps1` crea la primera vez un certificado autofirmado (`CN=ATHENDAT, O=ATHENDAT, C=CU`, 5 años) en
  `Cert:\CurrentUser\My` del equipo que compila y lo reutiliza después. La clave privada no sale de ese almacén:
  no hay `.pfx` ni contraseñas. **Todas las versiones deben firmarse con el mismo certificado**: si cambia, los
  equipos tendrán que volver a confiar en el nuevo (otra vez con administrador). Para compilar en otro equipo,
  exporte el certificado con su clave (`Export-PfxCertificate`) y guárdelo fuera del repositorio.
- Cambia `Name` (`ATHENDAT.FIRMATH`) y `Publisher` de `Package.appxmanifest` solo mientras compila y lo restaura
  al terminar. No toca clases ni `.csproj`. El `Name` es distinto del GUID del despliegue de desarrollo para que
  no se pisen.
- No pasa `-r` ni `-p:SelfContained` a `dotnet publish`: el RID y `SelfContained` ya los ponen el csproj y su
  `pubxml`, solo para la app. Un `-r` global llegaría también a la variante `net11.0` de las librerías
  multi-destino y obligaría a descargar unos 280 MB de runtime packs 11.0.0 que no se usan.
- `generar-imagenes.py` regenera las imágenes del asistente (`imagenes\`) a partir del logo y la fuente de la app.

## Qué hace el instalador

1. Corre sin administrador (`PrivilegesRequired=lowest`).
2. Comprueba si el equipo ya confía en el certificado de FIRMATH. Si no, pide permiso de administrador **una
   sola vez por equipo**, solo para ejecutar `certutil -addstore TrustedPeople FIRMATH.cer`. Es inevitable con un
   certificado autofirmado: Windows solo acepta el certificado de un MSIX desde el almacén del **equipo**
   (*Equipo local > Personas de confianza*); el del usuario no sirve (error `0x800B0109`, ver la
   [guía de Microsoft](https://learn.microsoft.com/windows/msix/msix-troubleshooting-guide#signing-and-certificate-errors)).
   Un usuario sin permisos puede pedir a un administrador que escriba su contraseña en ese aviso.
3. Instala el MSIX con `Add-AppxPackage` para el usuario actual. Cierra FIRMATH si está abierto y actualiza la
   versión instalada.

A partir de ahí, cualquier usuario del equipo instala y actualiza FIRMATH sin administrador. Si algo falla, el
asistente lo dice en «Preparando la instalación» con un mensaje en español y no deja nada instalado. El registro
detallado queda en `%TEMP%\Setup Log *.txt`.

Instalación desatendida: `FIRMATH-Setup-<versión>.exe /VERYSILENT`. En un equipo que todavía no confía en el
certificado aparecerá igualmente el aviso de administrador. Para evitarlo en muchos equipos, un administrador
puede distribuir antes `FIRMATH.cer` a *Equipo local > Personas de confianza* (directiva de grupo o
`certutil -addstore TrustedPeople FIRMATH.cer`).

## Desinstalar

Desde *Configuración > Aplicaciones* (entrada «FIRMATH» del instalador) o con
`%LOCALAPPDATA%\Programs\FIRMATH\unins000.exe`. Quita el paquete del usuario. El certificado se queda en el
equipo, porque otros usuarios pueden tener FIRMATH instalado. Para quitarlo, en PowerShell como administrador:

```powershell
Get-ChildItem Cert:\LocalMachine\TrustedPeople | Where-Object Subject -eq 'CN=ATHENDAT, O=ATHENDAT, C=CU' | Remove-Item
```

## Límites

- Un certificado autofirmado sirve para distribuir dentro de una organización. Para no pedir nunca
  administrador hace falta firmar con un certificado de una autoridad pública o con Azure Artifact Signing.
- **No convive con el despliegue de desarrollo** (`winapp run`, paquete con nombre GUID) en la misma cuenta: los
  dos declaran el mismo CLSID del menú «Firmar con FIRMATH» y Windows rechaza el segundo
  (`0x80073CF6` / `0x800700C1`, «Failed to load the extension DLL»). El instalador lo explica en español. Antes de
  probar el instalador en un equipo de desarrollo:
  `Get-AppxPackage 05b84b88-70bb-4a5a-ac94-4dc4afb1537e | Remove-AppxPackage -PreserveApplicationData`.
  Para volver a desarrollar, desinstale FIRMATH y ejecute `winapp run` (o
  `Add-AppxPackage -Register <carpeta AppX de Debug>\AppxManifest.xml`).
