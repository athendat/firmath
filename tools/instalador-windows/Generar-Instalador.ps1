<#
.SYNOPSIS
  Genera el instalador FIRMATH-Setup-<versión>.exe con Inno Setup a partir del MSIX firmado de salida\.

.DESCRIPTION
  Ejecutar antes Publicar-FIRMATH.ps1. El instalador instala el MSIX solo para el usuario que lo ejecuta, sin
  administrador; solo lo pide una vez por equipo para confiar en el certificado (ver README.md).
  Del MSIX saca la versión del paquete (Identity/@Version), con la que el instalador decide si instala, actualiza,
  repara o bloquea, y el tamaño que ocupa instalado, para comprobar el espacio libre y para «Aplicaciones».
  Requiere Inno Setup 6.6 o posterior (https://jrsoftware.org/isinfo.php).

.PARAMETER Iscc
  Ruta de ISCC.exe si no está en una ubicación habitual.
.PARAMETER ArchivoMsix
  (O -Msix.) MSIX que se empaqueta. Por omisión, el FIRMATH-*-windows-*.msix más reciente de salida\.
#>
[CmdletBinding()]
param(
    [string]$Iscc,
    [Alias('Msix')][string]$ArchivoMsix
)

$ErrorActionPreference = 'Stop'
$salida = Join-Path $PSScriptRoot 'salida'

if (-not $Iscc) {
    $Iscc = @(
        (Get-Command iscc -ErrorAction SilentlyContinue).Source,
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
    ) | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1
}
if (-not $Iscc) { throw 'No se encontró ISCC.exe (Inno Setup 6). Instálelo o indique la ruta con -Iscc.' }

$msix = if ($ArchivoMsix) { Get-Item -LiteralPath $ArchivoMsix } else {
    Get-ChildItem -LiteralPath $salida -Filter 'FIRMATH-*-windows-*.msix' -File -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
}
$cer = Join-Path $salida 'FIRMATH.cer'
if (-not $msix -or -not (Test-Path -LiteralPath $cer)) { throw 'Falta el MSIX o el .cer en salida\. Ejecute primero Publicar-FIRMATH.ps1.' }

# El MSIX tiene que estar firmado con ese certificado: si no, el instalador fallaría en el equipo del usuario.
$certificado = [Security.Cryptography.X509Certificates.X509Certificate2]::new($cer)
$firma = Get-AuthenticodeSignature -LiteralPath $msix.FullName
if (-not $firma.SignerCertificate -or $firma.SignerCertificate.Thumbprint -ne $certificado.Thumbprint) {
    throw "$($msix.Name) no está firmado con salida\FIRMATH.cer. Vuelva a ejecutar Publicar-FIRMATH.ps1."
}

# Los textos legales que muestra el asistente tienen que ser los de esta versión de la app (TextosLegales.Version).
$raiz = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$fuente = Get-Content -LiteralPath (Join-Path $raiz 'src\Firmath.Presentation\Legal\TextosLegales.cs') -Raw
$versionTextos = [regex]::Match($fuente, 'const string Version = "([^"]+)"').Groups[1].Value
if (-not $versionTextos) { throw 'No se encontró TextosLegales.Version en src\Firmath.Presentation\Legal\TextosLegales.cs.' }
$rtf = Join-Path $PSScriptRoot 'textos-legales.rtf'
if (-not (Test-Path -LiteralPath $rtf)) { throw 'Falta textos-legales.rtf. Ejecute python generar-textos.py.' }
# En el RTF, «Versión 1.0» se escribe «Versi\u243?n 1.0».
if (-not (Get-Content -LiteralPath $rtf -Raw).Contains("Versi\u243?n $versionTextos ")) {
    throw "textos-legales.rtf no es de la versión $versionTextos de los textos. Ejecute python generar-textos.py."
}

$versionApp = [regex]::Match($msix.Name, '^FIRMATH-(.+)-windows-').Groups[1].Value
# Windows e Inno exigen una versión numérica en los datos del archivo: se quita el sufijo (-beta.1...).
$version = ($versionApp -split '-')[0]

# Versión del paquete y tamaño instalado (la suma de lo que ocupa cada archivo descomprimido).
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::OpenRead($msix.FullName)
try {
    $entrada = $zip.GetEntry('AppxManifest.xml')
    $lector = [IO.StreamReader]::new($entrada.Open())
    try { [xml]$manifiesto = $lector.ReadToEnd() } finally { $lector.Dispose() }
    $versionPaquete = $manifiesto.Package.Identity.Version
    $tamano = ($zip.Entries | Measure-Object -Property Length -Sum).Sum
} finally { $zip.Dispose() }
if ($versionPaquete -notmatch '^\d+\.\d+\.\d+\.\d+$') { throw "Versión del paquete no válida en $($msix.Name): '$versionPaquete'." }
if (-not $versionPaquete.StartsWith("$version.")) { throw "El MSIX dice ser $versionApp, pero su paquete es $versionPaquete." }

Write-Host "Generando el instalador de FIRMATH $versionApp (paquete $versionPaquete) con $($msix.Name)..." -ForegroundColor Cyan
& $Iscc /Qp "/DVersion=$version" "/DVersionApp=$versionApp" "/DMsix=$($msix.FullName)" "/DCer=$cer" `
    "/DHuella=$($certificado.Thumbprint)" "/DVersionTextos=$versionTextos" "/DVersionPaquete=$versionPaquete" `
    "/DTamanoPaquete=$tamano" "/DTamanoMsix=$($msix.Length)" "/DSalida=$salida" (Join-Path $PSScriptRoot 'FIRMATH.iss')
if ($LASTEXITCODE -ne 0) { throw "ISCC terminó con código $LASTEXITCODE" }

$exe = Join-Path $salida "FIRMATH-Setup-$versionApp.exe"
Write-Host ''
Write-Host "Instalador: $exe ($([math]::Round((Get-Item $exe).Length / 1MB, 1)) MB)" -ForegroundColor Green
Write-Host 'Se instala sin permisos de administrador, solo para el usuario que lo ejecuta.'
