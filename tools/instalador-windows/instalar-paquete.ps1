<#
  Lo ejecuta el instalador de Inno Setup (FIRMATH.iss), no el usuario. Nunca necesita administrador.

  -Consultar:     escribe en -Resultado, en UTF-8, dos líneas: la versión de ATHENDAT.FIRMATH instalada para el usuario
                  actual (vacía si no lo está) y «1» o «0» según esté instalado el paquete de desarrollo
                  (05b84b88-70bb-4a5a-ac94-4dc4afb1537e, el de «winapp run»), que no puede convivir con él.
  -SoloComprobar: sale con 0 si el equipo ya confía en el certificado de FIRMATH (Equipo local > Personas de
                  confianza, o Entidades de certificación raíz de confianza) y con 3 si no.
  Sin ninguno:    instala o actualiza el MSIX de FIRMATH solo para el usuario actual (Add-AppxPackage). Nunca instala
                  una versión anterior a la instalada: sin -ForceUpdateFromAnyVersion, Windows lo rechaza (0x80073D06).
  -Reparar:       el MSIX es la misma versión que la instalada. Se vuelve a añadir y se vuelve a registrar el
                  manifiesto del paquete instalado (menú Inicio, «Firmar con FIRMATH» del Explorador...). Los datos del
                  paquete (LocalState: ajustes y certificados recordados) no se tocan.

  Windows solo acepta el certificado de un MSIX si está en el almacén del EQUIPO; el del usuario no sirve
  (error 0x800B0109). Registrarlo ahí sí requiere administrador: lo hace el instalador aparte, una vez por equipo.

  -VersionTextos: los textos legales de esa versión se aceptaron en el asistente. Tras instalar, se anota en
                  aceptacion.json, en la carpeta de datos del paquete, para que la app no los vuelva a pedir. Si no se
                  puede escribir, la instalación sigue: la app los pedirá al abrirla.

  Al instalar escribe en -Resultado, en UTF-8: «OK», la familia y la versión del paquete; o «ERROR», un mensaje en
  español llano y el detalle técnico. Código de salida 0 si todo fue bien.
#>
param(
    [Parameter(Mandatory)][string]$Huella,
    [string]$Msix,
    [string]$Resultado,
    [string]$VersionTextos,
    [switch]$Reparar,
    [switch]$Consultar,
    [switch]$SoloComprobar
)

$ErrorActionPreference = 'Stop'
$NombrePaquete = 'ATHENDAT.FIRMATH'
$PaqueteDeDesarrollo = '05b84b88-70bb-4a5a-ac94-4dc4afb1537e'

function Confiado {
    (Test-Path "Cert:\LocalMachine\TrustedPeople\$Huella") -or (Test-Path "Cert:\LocalMachine\Root\$Huella")
}

function Escribir([string[]]$lineas) {
    [IO.File]::WriteAllLines($Resultado, $lineas, [Text.UTF8Encoding]::new($true))
}

if ($SoloComprobar) { if (Confiado) { exit 0 } else { exit 3 } }

if ($Consultar) {
    try {
        $instalado = Get-AppxPackage -Name $NombrePaquete | Sort-Object Version -Descending | Select-Object -First 1
        $desarrollo = @(Get-AppxPackage -Name $PaqueteDeDesarrollo).Count -gt 0
        Escribir @($(if ($instalado) { $instalado.Version.ToString() } else { '' }), $(if ($desarrollo) { '1' } else { '0' }))
        exit 0
    } catch {
        exit 1
    }
}

function Mensaje([string]$texto) {
    # El código útil suele venir dentro del texto («HRESULT: 0x80073CF0») y además el detalle («error 0x800B0109»):
    # se busca el más específico conocido.
    $mensajes = [ordered]@{
        '0x800B0109' = 'Windows no confía en el certificado de FIRMATH en este equipo. Vuelva a ejecutar el instalador y acepte el permiso de administrador cuando Windows lo pida.'
        '0x800B010A' = 'Windows no confía en el certificado de FIRMATH en este equipo. Vuelva a ejecutar el instalador y acepte el permiso de administrador cuando Windows lo pida.'
        # Otro paquete de FIRMATH (el de desarrollo, «winapp run») ya declara el mismo CLSID del menú del Explorador.
        '0x800700C1' = 'Hay otra instalación de FIRMATH en esta cuenta (por ejemplo, una versión de desarrollo) que ocupa el menú «Firmar con FIRMATH» del Explorador. Desinstálela y vuelva a ejecutar el instalador.'
        '0x80073CFF' = 'Este equipo no permite instalar aplicaciones fuera de Microsoft Store. Un administrador debe permitirlo (Configuración > Sistema > Para programadores, o directiva de la organización).'
        '0x80073D2E' = 'Este equipo no permite instalar aplicaciones fuera de Microsoft Store (directiva de la organización).'
        '0x80073CFB' = 'Ya hay instalado un paquete de FIRMATH con la misma versión pero distinto contenido. Desinstale FIRMATH y vuelva a intentarlo.'
        '0x80073D02' = 'FIRMATH está abierto y no se pudo cerrar. Ciérrelo y vuelva a intentarlo.'
        '0x80073CF3' = 'El paquete entra en conflicto con otra instalación de FIRMATH (por ejemplo, una versión de desarrollo). Desinstálela y vuelva a intentarlo.'
        '0x80073D06' = 'Ya hay instalada una versión más nueva de FIRMATH. Este instalador no la sustituye por una anterior.'
        '0x80070070' = 'No hay espacio suficiente en el disco.'
        '0x80073CF9' = 'Windows rechazó la instalación. Puede deberse a una directiva de la organización o a falta de espacio en disco.'
    }
    foreach ($codigo in $mensajes.Keys) { if ($texto -match $codigo) { return $mensajes[$codigo] } }
    'Windows no pudo instalar FIRMATH.'
}

# El mismo JSON que escribe la app (ArchivoDeAceptacion): {"Version": "1.0", "Fecha": "<ISO 8601 con zona>"}, en
# ApplicationData.LocalFolder del paquete.
function Anotar-Aceptacion([string]$familia) {
    try {
        $carpeta = Join-Path $env:LOCALAPPDATA "Packages\$familia\LocalState"
        New-Item -ItemType Directory -Path $carpeta -Force | Out-Null
        $fecha = [DateTimeOffset]::Now.ToString('o', [Globalization.CultureInfo]::InvariantCulture)
        $json = [ordered]@{ Version = $VersionTextos; Fecha = $fecha } | ConvertTo-Json
        [IO.File]::WriteAllText((Join-Path $carpeta 'aceptacion.json'), $json, [Text.UTF8Encoding]::new($false))
    } catch {
        # No es grave: la app pedirá los textos al abrirla.
    }
}

try {
    if (-not (Confiado)) { throw 'error 0x800B0109: el certificado de FIRMATH no está en el almacén del equipo.' }

    Add-AppxPackage -Path $Msix -ForceApplicationShutdown

    $paquete = Get-AppxPackage -Name $NombrePaquete | Sort-Object Version -Descending | Select-Object -First 1
    if (-not $paquete) { throw 'Add-AppxPackage terminó sin errores, pero FIRMATH no aparece instalado.' }
    if ($Reparar) {
        # Con el mismo paquete ya instalado, Add-AppxPackage apenas hace nada: se vuelve a registrar su manifiesto para
        # rehacer los accesos (menú Inicio, menú del Explorador, asociaciones). No toca los datos del paquete.
        Add-AppxPackage -Register (Join-Path $paquete.InstallLocation 'AppxManifest.xml') -DisableDevelopmentMode `
            -ForceApplicationShutdown
        $paquete = Get-AppxPackage -Name $NombrePaquete | Sort-Object Version -Descending | Select-Object -First 1
    }
    if ($paquete.Status -ne 'Ok') { throw "FIRMATH quedó instalado, pero Windows indica que el paquete no está bien (estado: $($paquete.Status))." }
    if ($VersionTextos) { Anotar-Aceptacion $paquete.PackageFamilyName }
    Escribir @('OK', $paquete.PackageFamilyName, $paquete.Version.ToString())
    exit 0
} catch {
    $texto = ($_.Exception.Message -replace '\s+', ' ').Trim()
    Escribir @('ERROR', (Mensaje $texto), $texto)
    exit 1
}
