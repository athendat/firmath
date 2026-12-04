# Instalador de FIRMATH para Windows (MSIX autofirmado + Inno Setup)

Genera `FIRMATH-Setup-<versión>.exe`: un instalador de Inno Setup que lleva dentro el MSIX de FIRMATH (WinUI 3,
self-contained, x64) firmado con un certificado autofirmado, y lo instala **solo para el usuario que lo ejecuta**.
Sabe qué versión hay instalada: instala, actualiza o repara, y nunca baja de versión.

## Generarlo

Requisitos: .NET SDK, Visual Studio con C++ (para el menú «Firmar con FIRMATH» del Explorador) e
[Inno Setup 6.6 o posterior](https://jrsoftware.org/isinfo.php) (probado con 6.7.3).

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
- La versión sale de `Directory.Build.props`. Para probar actualizaciones sin tocar ese archivo,
  `.\Publicar-FIRMATH.ps1 -Version 0.1.1` publica esa versión (se pasa a `dotnet publish` como
  `VersionPrefix`/`VersionSuffix`). Las versiones de verdad se suben en `Directory.Build.props`.
- No pasa `-r` ni `-p:SelfContained` a `dotnet publish`: la app se publica autocontenida porque su csproj pone
  `SelfContained=true` solo en Release, así el MSIX lleva .NET y el equipo no necesita instalarlo. Un `-r` o un
  `-p:SelfContained` globales llegarían también a la variante `net11.0` de las librerías multi-destino y obligarían
  a descargar unos 280 MB de runtime packs 11.0.0 que no se usan.
- `Generar-Instalador.ps1` usa el MSIX más reciente de `salida\`, o el que se le indique con
  `-Msix salida\FIRMATH-0.1.0-windows-x64.msix`. Del MSIX saca la versión del paquete (`Identity/@Version`, la que
  se compara con la instalada) y lo que ocupa instalado (para comprobar el espacio libre y para la entrada de
  *Aplicaciones*).
- `generar-imagenes.py` regenera las imágenes del asistente (`imagenes\`): el panel lateral en tema claro y oscuro y
  el isotipo de Athendat, en todas las escalas de DPI, a partir del logo, la fuente Fraunces y los colores de los
  temas Papel y Papel nocturno de la app. Ejecútelo si cambia alguno: `python tools\instalador-windows\generar-imagenes.py`.
- `generar-textos.py` regenera `textos-legales.rtf` (la página «Textos legales» del asistente) a partir de
  `docs\legal\`. Ejecútelo y suba el resultado cada vez que cambie cualquiera de los tres textos:
  `python tools\instalador-windows\generar-textos.py`. `Generar-Instalador.ps1` se niega a seguir si el RTF no es
  de la versión de los textos que pide la app (`TextosLegales.Version`), y una prueba de Presentation lo comprueba
  en el CI.

## Aspecto

- `WizardStyle=modern dynamic`: sigue el modo claro u oscuro de Windows. El fondo es el papel de la app (`#F8F5EE`
  en claro, `#14161F` en oscuro) y el panel lateral de la bienvenida y del final lleva la pluma y «FIRMATH» en
  Fraunces: tinta sobre papel en claro, Papel nocturno en oscuro. Las páginas interiores no llevan icono en la
  cabecera: el logo ya está en la barra de título y en el panel.
- En la franja inferior de todas las páginas: isotipo de Athendat y «Desarrollado por **Athendat**», con «Athendat»
  en el color de marca (`#3A0CA3` en claro, `#4CC9F0` en oscuro) y enlazado a <https://athendat.cu>.
- Título de la ventana, bienvenida, botón y página final cambian según lo que vaya a hacer: «Instalar»,
  «Actualizar» o «Reparar».
- Datos del `.exe` y entrada de *Configuración > Aplicaciones*: editor «ATHENDAT S.R.L.», enlaces a
  <https://athendat.cu> (editor) y <https://firmath.cu> (ayuda y actualizaciones), icono de FIRMATH y tamaño del
  paquete instalado.

## Qué hace el instalador

### 1. Al arrancar, antes de enseñar nada y sin tocar el equipo

Comprueba, por este orden, y si algo falla lo explica en español llano y termina con su código de salida:

| Comprobación | Si falla |
|---|---|
| Windows de 64 bits: x64, o ARM64 con emulación de x64 (Windows 11) | código 12 |
| Windows 10 2004 (compilación 19041) o posterior. En Windows 7 y 8.x para antes Inno (`MinVersion=10.0`), con su propio mensaje | código 11 (1 en Windows 7/8) |
| Ninguna directiva impide instalar aplicaciones fuera de Microsoft Store (`AllowAllTrustedApps=0`) ni que un usuario las instale en su cuenta (`BlockNonAdminUserInstall=1`), en `HKLM\SOFTWARE\Policies\Microsoft\Windows\Appx` | código 13 |
| Si se ejecuta como administrador, el usuario confirma que quiere instalarlo en esa cuenta | código 2 |
| Qué hay instalado para el usuario (`Get-AppxPackage`, con Windows PowerShell) | código 16 si no se puede averiguar |
| No está instalado el paquete de desarrollo (`05b84b88-70bb-4a5a-ac94-4dc4afb1537e`, el de `winapp run`): declara el mismo CLSID del menú del Explorador y Windows no admite los dos | código 15 |
| La versión instalada de `ATHENDAT.FIRMATH` no es más nueva que la del instalador | código 10 |
| Hay espacio libre en la unidad de Windows para el paquete instalado más 200 MB (y para el `.msix` en la carpeta temporal) | código 14 |

### 2. Según la versión instalada

| Instalada | Qué hace |
|---|---|
| Ninguna | Instalación normal. |
| Anterior | Actualiza: «Se actualizará FIRMATH X a Y. Sus ajustes y certificados se conservan.» |
| La misma | Ofrece **Reparar** (vuelve a añadir el mismo paquete y a registrar su manifiesto: menú Inicio, «Firmar con FIRMATH»…) o Cancelar. Los datos del paquete no se tocan. |
| Más nueva | **Siempre bloquea**: explica que no se instala una versión anterior y termina (código 10), sin opción de seguir. `instalar-paquete.ps1` ya no usa `-ForceUpdateFromAnyVersion`, así que Windows también lo rechazaría (`0x80073D06`). |

### 3. Asistente

1. Bienvenida, con lo que va a pasar (instalar, actualizar de X a Y o reparar).
2. Textos legales (Términos y condiciones, Política de privacidad y Descargo de responsabilidad). Hay que marcar
   «He leído y acepto» para seguir; «No los acepto» viene marcado. También al actualizar y al reparar. Al
   instalar, deja anotada la aceptación (`aceptacion.json` en la carpeta de datos del paquete) para que la app no
   la vuelva a pedir. Con `/SILENT` o `/VERYSILENT` la página no se ve y no se anota nada: la app pide los textos
   al abrirla.
3. «Preparando la instalación» (`PrepareToInstall`, con `instalar-paquete.ps1`):
   - Corre sin administrador (`PrivilegesRequired=lowest`). Comprueba si el equipo ya confía en el certificado de
     FIRMATH. Si no, pide permiso de administrador **una sola vez por equipo**, solo para ejecutar
     `certutil -addstore TrustedPeople FIRMATH.cer`. Es inevitable con un certificado autofirmado: Windows solo
     acepta el certificado de un MSIX desde el almacén del **equipo** (*Equipo local > Personas de confianza*); el
     del usuario no sirve (error `0x800B0109`, ver la
     [guía de Microsoft](https://learn.microsoft.com/windows/msix/msix-troubleshooting-guide#signing-and-certificate-errors)).
     Un usuario sin permisos puede pedir a un administrador que escriba su contraseña en ese aviso.
   - Instala el MSIX con `Add-AppxPackage` para el usuario actual. Cierra FIRMATH si está abierto.
4. Final, con «Abrir FIRMATH».

A partir de ahí, cualquier usuario del equipo instala y actualiza FIRMATH sin administrador. Si algo falla, el
asistente lo dice en «Preparando la instalación» con un mensaje en español y no deja nada instalado. El registro
detallado queda en `%TEMP%\Setup Log *.txt` (o donde diga `/LOG="archivo"`).

## Instalación desatendida y códigos de salida

`FIRMATH-Setup-<versión>.exe /VERYSILENT /SUPPRESSMSGBOXES` sigue las mismas reglas: instala, actualiza o, con la
misma versión, repara (no hay a quién preguntar, y reparar no toca los datos); nunca baja de versión. Sin
`/SUPPRESSMSGBOXES`, los motivos para parar se muestran igualmente en un aviso, como hace Inno con sus errores.

En un equipo que todavía no confía en el certificado aparecerá igualmente el aviso de administrador. Para evitarlo
en muchos equipos, un administrador puede distribuir antes `FIRMATH.cer` a *Equipo local > Personas de confianza*
(directiva de grupo o `certutil -addstore TrustedPeople FIRMATH.cer`).

| Código | Significado |
|---|---|
| 0 | FIRMATH quedó instalado, actualizado o reparado. |
| 1 | Inno no pudo arrancar (por ejemplo, Windows 7 u 8.x). |
| 2 | El usuario canceló antes de instalar (o no quiso seguir como administrador). |
| 5 | El usuario canceló durante la instalación. |
| 10 | Hay instalada una versión más nueva de FIRMATH: no se instala una anterior. |
| 11 | Windows 10 anterior a la versión 2004 (compilación 19041). |
| 12 | Ni x64 ni ARM64 con emulación de x64. |
| 13 | Una directiva no deja instalar aplicaciones fuera de Microsoft Store en la cuenta del usuario. |
| 14 | No hay espacio libre suficiente. |
| 15 | Está instalado el paquete de desarrollo de FIRMATH. |
| 16 | No se pudo averiguar qué hay instalado (Windows PowerShell no respondió). |
| 17 | El equipo no confía en el certificado y no se pudo registrar (no se concedió el permiso de administrador, o certutil falló). |
| 18 | Windows rechazó el paquete (`Add-AppxPackage` falló; el detalle va en el registro). |

Los códigos 10 a 18 son de FIRMATH. Inno no deja fijar el código de salida cuando para, así que
`DeinitializeSetup` termina el proceso con `ExitProcess` tras borrar la carpeta temporal (en ese punto no hay nada
instalado). Inno puede devolver otros códigos propios (3, 4, 6, 7, 8) en situaciones excepcionales.

## Desinstalar

Desde *Configuración > Aplicaciones* (entrada «FIRMATH» del instalador) o con
`%LOCALAPPDATA%\Programs\FIRMATH\unins000.exe`. Quita el paquete del usuario. El certificado se queda en el
equipo, porque otros usuarios pueden tener FIRMATH instalado. Para quitarlo, en PowerShell como administrador:

```powershell
Get-ChildItem Cert:\LocalMachine\TrustedPeople | Where-Object Subject -eq 'CN=ATHENDAT, O=ATHENDAT, C=CU' | Remove-Item
```

## Probar versiones

Para probar actualizaciones, reparación y bloqueo de versión anterior con dos instaladores:

```powershell
.\Publicar-FIRMATH.ps1                    # salida\FIRMATH-0.1.0-windows-x64.msix
.\Publicar-FIRMATH.ps1 -Version 0.1.1     # salida\FIRMATH-0.1.1-windows-x64.msix
.\Generar-Instalador.ps1 -Msix salida\FIRMATH-0.1.0-windows-x64.msix
.\Generar-Instalador.ps1 -Msix salida\FIRMATH-0.1.1-windows-x64.msix
```

Instale 0.1.0, después 0.1.1 (actualiza), otra vez 0.1.1 (ofrece reparar) y otra vez 0.1.0 (bloquea, código 10).

## Límites

- Un certificado autofirmado sirve para distribuir dentro de una organización. Para no pedir nunca
  administrador hace falta firmar con un certificado de una autoridad pública o con Azure Artifact Signing.
- **No convive con el despliegue de desarrollo** (`winapp run`, paquete con nombre GUID) en la misma cuenta: los
  dos declaran el mismo CLSID del menú «Firmar con FIRMATH» y Windows rechaza el segundo
  (`0x80073CF6` / `0x800700C1`, «Failed to load the extension DLL»). El instalador lo detecta al arrancar, lo
  explica y para (código 15). Antes de probar el instalador en un equipo de desarrollo:
  `Get-AppxPackage 05b84b88-70bb-4a5a-ac94-4dc4afb1537e | Remove-AppxPackage -PreserveApplicationData`.
  Para volver a desarrollar, desinstale FIRMATH y ejecute `winapp run` (o
  `Add-AppxPackage -Register <carpeta AppX de Debug>\AppxManifest.xml`).
- Reparar no sustituye archivos dañados dentro de `WindowsApps` si el paquete tiene el mismo contenido: rehace el
  registro del paquete para el usuario, que es lo que suele romperse. Si la misma versión tiene distinto contenido
  (`0x80073CFB`), hay que desinstalar e instalar.
