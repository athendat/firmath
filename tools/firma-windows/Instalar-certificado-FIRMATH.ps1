<#
.SYNOPSIS
    Instala el certificado público de ATHENDAT para poder instalar FIRMATH (MSIX) en este equipo.

.DESCRIPTION
    FIRMATH para Windows se distribuye como paquete MSIX firmado con un certificado propio de ATHENDAT
    (autofirmado). Windows solo instala el paquete si confía en ese certificado. Este script lo añade al
    almacén «Personas de confianza» del equipo (LocalMachine\TrustedPeople). Basta con hacerlo una vez por
    equipo; las actualizaciones de FIRMATH firmadas con el mismo certificado ya no lo necesitan.

    Necesita permisos de administrador: si no los tiene, vuelve a abrirse pidiéndolos.

    Antes de instalar comprueba que el archivo es el certificado de ATHENDAT (sujeto y huella): así no se
    instala por error otro certificado que alguien haya dejado junto al script.

.PARAMETER Certificado
    Ruta del .cer. Por omisión, FIRMATH-ATHENDAT.cer junto a este script.

.EXAMPLE
    Clic derecho en el script > «Ejecutar con PowerShell».

.PARAMETER SinPausa
    No espera a que se pulse Intro al terminar (para instalaciones desatendidas).

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\Instalar-certificado-FIRMATH.ps1
#>
[CmdletBinding()]
param(
    [string] $Certificado = (Join-Path $PSScriptRoot 'FIRMATH-ATHENDAT.cer'),
    [switch] $SinPausa
)

$ErrorActionPreference = 'Stop'

# Certificados de ATHENDAT aceptados (huella SHA-1). Al renovar el certificado se añade aquí la huella nueva.
$SujetoEsperado = 'CN=ATHENDAT, O=ATHENDAT, C=CU'
$HuellasAceptadas = @(
    '5ECB3D11AEE2E13DA7DA5346541C56129E0E7030'  # 2026-11-19 a 2031-11-19
)

function Esperar-Tecla {
    if (-not $SinPausa -and $Host.Name -eq 'ConsoleHost') {
        Write-Host ''
        Write-Host 'Pulse Intro para cerrar.'
        [void][Console]::ReadLine()
    }
}

$identidad = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $identidad.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Host 'Hacen falta permisos de administrador; se abrirá una ventana para concederlos...'
    $argumentos = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"", '-Certificado', "`"$Certificado`"")
    if ($SinPausa) { $argumentos += '-SinPausa' }
    try {
        $proceso = Start-Process -FilePath 'powershell.exe' -ArgumentList $argumentos -Verb RunAs -Wait -PassThru
    }
    catch {
        Write-Host 'No se concedieron los permisos de administrador: el certificado no se ha instalado.' -ForegroundColor Red
        exit 1
    }
    exit $proceso.ExitCode
}

try {
    if (-not (Test-Path -LiteralPath $Certificado)) {
        throw "No se encuentra el certificado: $Certificado"
    }

    $cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2 -ArgumentList (Resolve-Path -LiteralPath $Certificado).Path
    if ($cert.HasPrivateKey) {
        throw 'El archivo contiene una clave privada: no es el certificado público de FIRMATH. No se instala.'
    }
    if ($cert.Subject -ne $SujetoEsperado -or $HuellasAceptadas -notcontains $cert.Thumbprint) {
        throw "El certificado no es el de ATHENDAT (sujeto «$($cert.Subject)», huella $($cert.Thumbprint)). No se instala."
    }

    $almacen = New-Object System.Security.Cryptography.X509Certificates.X509Store('TrustedPeople', 'LocalMachine')
    $almacen.Open('ReadWrite')
    try {
        $ya = $almacen.Certificates.Find('FindByThumbprint', $cert.Thumbprint, $false)
        if ($ya.Count -gt 0) {
            Write-Host "El certificado de ATHENDAT ya estaba instalado (huella $($cert.Thumbprint))." -ForegroundColor Green
        }
        else {
            $almacen.Add($cert)
            Write-Host "Certificado de ATHENDAT instalado en Equipo local > Personas de confianza (huella $($cert.Thumbprint))." -ForegroundColor Green
        }
    }
    finally {
        $almacen.Close()
    }

    Write-Host "Válido hasta el $($cert.NotAfter.ToString('d')). Ya puede abrir el archivo FIRMATH-*.msix para instalar FIRMATH."
    Esperar-Tecla
}
catch {
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
    Esperar-Tecla
    exit 1
}
