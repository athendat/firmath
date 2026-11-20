<#
.SYNOPSIS
  Genera el instalador FIRMATH-Setup-<versión>.exe con Inno Setup a partir del MSIX firmado de salida\.

.DESCRIPTION
  Ejecutar antes Publicar-FIRMATH.ps1. El instalador resultante NO requiere administrador: registra el certificado
  (solo clave pública) en «Personas de confianza» del usuario e instala el MSIX para ese usuario.
  Requiere Inno Setup 6.6 o posterior (https://jrsoftware.org/isinfo.php).

.PARAMETER Iscc
  Ruta de ISCC.exe si no está en una ubicación habitual.
#>
[CmdletBinding()]
param(
    [string]$Iscc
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

$msix = Get-ChildItem -LiteralPath $salida -Filter 'FIRMATH-*-windows-*.msix' -File -ErrorAction SilentlyContinue |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
$cer = Join-Path $salida 'FIRMATH.cer'
if (-not $msix -or -not (Test-Path -LiteralPath $cer)) { throw 'Falta el MSIX o el .cer en salida\. Ejecute primero Publicar-FIRMATH.ps1.' }

# El MSIX tiene que estar firmado con ese certificado: si no, el instalador fallaría en el equipo del usuario.
$certificado = [Security.Cryptography.X509Certificates.X509Certificate2]::new($cer)
$firma = Get-AuthenticodeSignature -LiteralPath $msix.FullName
if (-not $firma.SignerCertificate -or $firma.SignerCertificate.Thumbprint -ne $certificado.Thumbprint) {
    throw "$($msix.Name) no está firmado con salida\FIRMATH.cer. Vuelva a ejecutar Publicar-FIRMATH.ps1."
}

$versionApp = [regex]::Match($msix.Name, '^FIRMATH-(.+)-windows-').Groups[1].Value
# Windows e Inno exigen una versión numérica en los datos del archivo: se quita el sufijo (-beta.1...).
$version = ($versionApp -split '-')[0]

Write-Host "Generando el instalador de FIRMATH $versionApp con $($msix.Name)..." -ForegroundColor Cyan
& $Iscc /Qp "/DVersion=$version" "/DVersionApp=$versionApp" "/DMsix=$($msix.FullName)" "/DCer=$cer" `
    "/DHuella=$($certificado.Thumbprint)" "/DSalida=$salida" (Join-Path $PSScriptRoot 'FIRMATH.iss')
if ($LASTEXITCODE -ne 0) { throw "ISCC terminó con código $LASTEXITCODE" }

$exe = Join-Path $salida "FIRMATH-Setup-$versionApp.exe"
Write-Host ''
Write-Host "Instalador: $exe ($([math]::Round((Get-Item $exe).Length / 1MB, 1)) MB)" -ForegroundColor Green
Write-Host 'Se instala sin permisos de administrador, solo para el usuario que lo ejecuta.'
