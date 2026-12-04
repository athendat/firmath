<#
.SYNOPSIS
  Publica FIRMATH (WinUI 3) como MSIX x64 self-contained firmado con un certificado autofirmado.

.DESCRIPTION
  1. Crea (o reutiliza) un certificado autofirmado de firma de código en Cert:\CurrentUser\My, con el sujeto
     igual al Publisher del paquete. La clave privada no sale del almacén: no hay .pfx ni contraseñas.
  2. Ajusta temporalmente Name y Publisher de Package.appxmanifest (los restaura siempre al terminar, aunque falle).
     No se toca ninguna clase ni ningún .csproj.
  3. Ejecuta `dotnet publish` generando el MSIX firmado, con el runtime de .NET y el del Windows App SDK incluidos.
  4. Deja en salida\ el .msix y el .cer (solo clave pública) que usa Generar-Instalador.ps1.

.PARAMETER Publisher
  Sujeto del certificado y Publisher del paquete.
.PARAMETER Nombre
  Identity/@Name del paquete. Distinto del GUID del despliegue de desarrollo para que no choquen.
.PARAMETER Plataforma
  x64 (por omisión), x86 o ARM64.
.PARAMETER AniosCertificado
  Validez del certificado si hay que crearlo.
.PARAMETER Version
  Versión que se publica (X.Y.Z o X.Y.Z-sufijo) en lugar de la de Directory.Build.props, sin tocar ese archivo.
  Sirve para probar actualizaciones con dos versiones; las versiones de verdad se suben en Directory.Build.props.
#>
[CmdletBinding()]
param(
    [string]$Publisher = 'CN=ATHENDAT, O=ATHENDAT, C=CU',
    [string]$Nombre = 'ATHENDAT.FIRMATH',
    [ValidateSet('x64', 'x86', 'ARM64')][string]$Plataforma = 'x64',
    [int]$AniosCertificado = 5,
    [ValidatePattern('^\d+\.\d+\.\d+(-[0-9A-Za-z.]+)?$')][string]$Version
)

$ErrorActionPreference = 'Stop'
$raiz = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$proyecto = Join-Path $raiz 'src\Firmath.App.WinUI\Firmath.App.WinUI.csproj'
$manifiesto = Join-Path $raiz 'src\Firmath.App.WinUI\Package.appxmanifest'
$salida = Join-Path $PSScriptRoot 'salida'
$trabajo = Join-Path $env:TEMP 'firmath-msix-build'

# --- Versión del producto (Directory.Build.props) ---
[xml]$props = Get-Content -LiteralPath (Join-Path $raiz 'Directory.Build.props') -Raw
$prefijo = ($props.Project.PropertyGroup.VersionPrefix | Where-Object { $_ } | Select-Object -First 1).Trim()
$sufijo = ($props.Project.PropertyGroup.VersionSuffix | Where-Object { $_ } | Select-Object -First 1)
if ($Version) {
    # -Version manda: se pasa a dotnet publish como VersionPrefix/VersionSuffix (el paquete MSIX sale de ahí).
    $prefijo, $sufijo = $Version -split '-', 2
}
$versionProducto = if ($sufijo) { "$prefijo-$($sufijo.Trim())" } else { $prefijo }
Write-Host "FIRMATH $versionProducto ($Plataforma)" -ForegroundColor Cyan

# --- 1. Certificado autofirmado ---
$cert = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert |
    Where-Object { $_.Subject -eq $Publisher -and $_.NotAfter -gt (Get-Date).AddDays(30) -and $_.HasPrivateKey } |
    Sort-Object NotAfter -Descending | Select-Object -First 1
if ($cert) {
    Write-Host "Certificado existente: $($cert.Thumbprint) (caduca $($cert.NotAfter.ToString('yyyy-MM-dd')))"
} else {
    Write-Host "Creando certificado autofirmado para '$Publisher'..."
    $cert = New-SelfSignedCertificate -Type Custom -Subject $Publisher -FriendlyName 'FIRMATH (autofirmado)' `
        -KeyUsage DigitalSignature -KeyAlgorithm RSA -KeyLength 3072 -HashAlgorithm SHA256 `
        -CertStoreLocation Cert:\CurrentUser\My -NotAfter (Get-Date).AddYears($AniosCertificado) `
        -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}')
    Write-Host "Certificado creado: $($cert.Thumbprint)"
}
New-Item -ItemType Directory -Force -Path $salida | Out-Null
$rutaCer = Join-Path $salida 'FIRMATH.cer'
Export-Certificate -Cert $cert -FilePath $rutaCer -Force | Out-Null

# --- 2 y 3. Manifiesto temporal + publish ---
if (Test-Path $trabajo) { Remove-Item -Recurse -Force $trabajo }
New-Item -ItemType Directory -Force -Path $trabajo | Out-Null
$bytesOriginales = [IO.File]::ReadAllBytes($manifiesto)
try {
    $bom = $bytesOriginales.Length -ge 3 -and $bytesOriginales[0] -eq 0xEF -and $bytesOriginales[1] -eq 0xBB
    $texto = [Text.UTF8Encoding]::new($false).GetString($bytesOriginales, $(if ($bom) { 3 } else { 0 }), $bytesOriginales.Length - $(if ($bom) { 3 } else { 0 }))
    $texto = [regex]::Replace($texto, '(<Identity\b[^>]*?\bName=")[^"]*(")', "`${1}$Nombre`${2}", 'Singleline')
    $texto = [regex]::Replace($texto, '(<Identity\b[^>]*?\bPublisher=")[^"]*(")', "`${1}$([Security.SecurityElement]::Escape($Publisher))`${2}", 'Singleline')
    [IO.File]::WriteAllText($manifiesto, $texto, [Text.UTF8Encoding]::new($bom))

    # Sin -r ni -p:SelfContained globales. La app se publica autocontenida (el MSIX lleva .NET) porque su csproj pone
    # SelfContained=true fuera de Debug, y el RID por defecto lo toma de la arquitectura de la máquina que compila
    # (RuntimeInformation.ProcessArchitecture), no de -p:Platform (#29). Un -r o un -p:SelfContained globales también
    # llegarían a la variante net11.0 de las librerías multi-destino y obligarían a descargar los runtime packs 11.0.0
    # (cientos de MB) que no hacen falta. PublishTrimmed=false: no se recorta en 1.0.0 (WinUI, la reflexión de
    # BouncyCastle y la serialización JSON hacen el recorte arriesgado); el tamaño queda anotado en el CHANGELOG.
    & dotnet publish $proyecto -c Release "-p:Platform=$Plataforma" `
        -p:WindowsAppSDKSelfContained=true -p:PublishTrimmed=false `
        -p:GenerateAppxPackageOnBuild=true -p:AppxBundle=Never -p:UapAppxPackageBuildMode=SideloadOnly `
        -p:AppxPackageSigningEnabled=true "-p:PackageCertificateThumbprint=$($cert.Thumbprint)" `
        "-p:AppxPackageDir=$trabajo\" "-p:VersionPrefix=$prefijo" "-p:VersionSuffix=$sufijo"
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish terminó con código $LASTEXITCODE" }
} finally {
    [IO.File]::WriteAllBytes($manifiesto, $bytesOriginales)
}

# --- 4. Recoger el MSIX ---
$msix = Get-ChildItem -LiteralPath $trabajo -Recurse -Filter '*.msix' -File | Sort-Object Length -Descending | Select-Object -First 1
if (-not $msix) { throw "No se generó ningún .msix en $trabajo" }
$destino = Join-Path $salida "FIRMATH-$versionProducto-windows-$($Plataforma.ToLowerInvariant()).msix"
Copy-Item -LiteralPath $msix.FullName -Destination $destino -Force

$firma = Get-AuthenticodeSignature -LiteralPath $destino
if (-not $firma.SignerCertificate -or $firma.SignerCertificate.Thumbprint -ne $cert.Thumbprint) {
    throw "El MSIX no está firmado con el certificado esperado (estado: $($firma.Status))."
}

Write-Host ''
Write-Host "MSIX firmado: $destino ($([math]::Round((Get-Item $destino).Length / 1MB, 1)) MB)" -ForegroundColor Green
Write-Host "Certificado público: $rutaCer"
Write-Host "Siguiente paso: .\Generar-Instalador.ps1"
