<#
.SYNOPSIS
  Instala (o actualiza) FIRMATH para Windows desde un paquete MSIX sin firmar.

.DESCRIPTION
  Pide permisos de administrador, comprueba que Windows admite paquetes sin firmar y que estan los
  componentes que necesita la variante elegida, y ejecuta Add-AppxPackage -AllowUnsigned.

  Variantes del paquete:
    FIRMATH-<version>-windows-x64.msix              Lleva todo lo necesario.
    FIRMATH-<version>-windows-x64-sin-runtime.msix  Necesita el Windows App Runtime 2.x y el .NET 10 Runtime (x64)
                                                    ya instalados; si falta alguno, el script se detiene y dice donde bajarlo.

.PARAMETER Ruta
  Ruta del .msix. Si se omite, se usa el FIRMATH-*-windows-x64.msix de la carpeta del script (si hay los dos,
  el que lleva todo incluido).

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File .\Instalar-FIRMATH.ps1
  powershell -ExecutionPolicy Bypass -File .\Instalar-FIRMATH.ps1 -Ruta C:\Descargas\FIRMATH-0.2.0-windows-x64.msix
#>
[CmdletBinding()]
param(
    [Parameter(Position = 0)][string]$Ruta,
    # Interno: lo pone el propio script al relanzarse con permisos de administrador.
    [switch]$Elevado,
    # No espera una tecla al terminar (para automatizar).
    [switch]$SinPausa
)

$ErrorActionPreference = 'Stop'

$UrlWindowsAppRuntime = 'https://learn.microsoft.com/windows/apps/windows-app-sdk/downloads'
$UrlDotNet = 'https://dotnet.microsoft.com/download/dotnet/10.0'
$NombreRuntimeWinAppSdk = 'Microsoft.WindowsAppRuntime.2'
$IdentidadFirmath = 'ATHENDAT.FIRMATH'

function Terminar([int]$codigo) {
    if ($Elevado -and -not $SinPausa) { Write-Host ''; Read-Host 'Pulse Intro para cerrar esta ventana' | Out-Null }
    exit $codigo
}

function Fallar([string]$mensaje) {
    Write-Host ''
    Write-Host "ERROR: $mensaje" -ForegroundColor Red
    Terminar 1
}

try {
    # 1. Paquete a instalar.
    if (-not $Ruta) {
        $carpeta = if ($PSScriptRoot) { $PSScriptRoot } else { (Get-Location).Path }
        $candidatos = @(Get-ChildItem -LiteralPath $carpeta -Filter 'FIRMATH-*-windows-x64*.msix' -File | Sort-Object Name)
        $completo = @($candidatos | Where-Object { $_.Name -notlike '*-sin-runtime.msix' })
        if ($completo.Count -ge 1) { $Ruta = $completo[-1].FullName }
        elseif ($candidatos.Count -ge 1) { $Ruta = $candidatos[-1].FullName }
        else { Fallar "No hay ningun FIRMATH-*-windows-x64.msix en $carpeta. Indique la ruta con -Ruta." }
    }
    if (-not (Test-Path -LiteralPath $Ruta -PathType Leaf)) { Fallar "No existe el archivo: $Ruta" }
    $Ruta = (Resolve-Path -LiteralPath $Ruta).Path

    # 2. Permisos de administrador (un paquete sin firmar con codigo se instala para todos los usuarios).
    $actual = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
    if (-not $actual.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
        Write-Host 'Se necesitan permisos de administrador; Windows pedira confirmacion.'
        $exe = (Get-Process -Id $PID).Path
        $argumentos = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"", '-Ruta', "`"$Ruta`"", '-Elevado')
        if ($SinPausa) { $argumentos += '-SinPausa' }
        try {
            $p = Start-Process -FilePath $exe -ArgumentList $argumentos -Verb RunAs -Wait -PassThru
        } catch {
            Fallar 'No se concedieron los permisos de administrador; no se instalo nada.'
        }
        exit $p.ExitCode
    }

    # 3. Windows debe admitir paquetes sin firmar: Windows 11 o Windows 10 21H2 (compilacion 19044) o posterior.
    $version = [Environment]::OSVersion.Version
    if ($version.Major -lt 10 -or $version.Build -lt 19044) {
        Fallar ("Este Windows (compilacion $($version.Build)) no admite instalar paquetes MSIX sin firmar. " +
                'Hace falta Windows 11 o Windows 10 version 21H2 (compilacion 19044) o posterior. Actualice Windows e intentelo de nuevo.')
    }
    if (-not [Environment]::Is64BitOperatingSystem) { Fallar 'FIRMATH solo esta disponible para Windows de 64 bits (x64).' }
    if ($env:PROCESSOR_ARCHITECTURE -eq 'ARM64' -or $env:PROCESSOR_ARCHITEW6432 -eq 'ARM64') {
        Write-Host 'Aviso: este equipo es ARM64; FIRMATH es x64 y se ejecutara con emulacion.' -ForegroundColor Yellow
    }

    # 4. Leer el manifiesto del paquete: identidad, version y dependencias.
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::OpenRead($Ruta)
    try {
        $entrada = $zip.GetEntry('AppxManifest.xml')
        if (-not $entrada) { Fallar 'El archivo no es un paquete MSIX valido (no tiene AppxManifest.xml).' }
        $lector = New-Object IO.StreamReader($entrada.Open())
        [xml]$manifiesto = $lector.ReadToEnd(); $lector.Dispose()
        $firmado = $null -ne $zip.GetEntry('AppxSignature.p7x')
    } finally { $zip.Dispose() }
    $id = $manifiesto.Package.Identity
    if ($id.Name -ne $IdentidadFirmath) { Fallar "El paquete no es FIRMATH (identidad: $($id.Name))." }
    if ($firmado) { Fallar 'Este paquete esta firmado y este script es solo para el MSIX sin firmar de FIRMATH.' }
    Write-Host "Paquete: $([IO.Path]::GetFileName($Ruta))  (version $($id.Version))"

    # 5. Dependencias de la variante sin runtime: Windows App Runtime 2.x y .NET 10 Runtime x64.
    $dependencia = @($manifiesto.Package.Dependencies.PackageDependency | Where-Object { $_.Name -eq $NombreRuntimeWinAppSdk })
    if ($dependencia.Count -gt 0) {
        $minimo = [version]$dependencia[0].MinVersion
        Write-Host "Variante sin runtime: se comprueban el Windows App Runtime $minimo y el .NET 10 Runtime."

        $instalados = @(Get-AppxPackage -Name $NombreRuntimeWinAppSdk -ErrorAction SilentlyContinue |
            Where-Object { $_.Architecture -eq 'X64' -and $_.Version -ge $minimo })
        if ($instalados.Count -eq 0) {
            Fallar ("Falta el Windows App Runtime $minimo o posterior (x64, serie 2.x), que esta variante necesita.`n" +
                    "Descarguelo del sitio oficial de Microsoft (apartado del runtime de Windows App SDK), instalelo y vuelva a ejecutar este script:`n" +
                    "  $UrlWindowsAppRuntime`n" +
                    'O use el paquete FIRMATH-<version>-windows-x64.msix (el que no dice sin-runtime), que lleva todo incluido.')
        }

        $raizDotNet = Join-Path $env:ProgramFiles 'dotnet\shared\Microsoft.NETCore.App'
        $dotnet10 = @()
        if (Test-Path -LiteralPath $raizDotNet) { $dotnet10 = @(Get-ChildItem -LiteralPath $raizDotNet -Directory -Filter '10.*') }
        if ($dotnet10.Count -eq 0) {
            Fallar ("Falta el .NET 10 Runtime (x64), que esta variante necesita.`n" +
                    "Descargue el Runtime de .NET 10 (x64) del sitio oficial, instalelo y vuelva a ejecutar este script:`n" +
                    "  $UrlDotNet`n" +
                    'O use el paquete FIRMATH-<version>-windows-x64.msix (el que no dice sin-runtime), que lleva todo incluido.')
        }
    }

    # 6. Instalar o actualizar.
    $previo = @(Get-AppxPackage -Name $IdentidadFirmath -ErrorAction SilentlyContinue)
    $parametros = @{ Path = $Ruta; AllowUnsigned = $true }
    if ($previo.Count -gt 0) {
        $viejo = $previo[0]
        Write-Host "Ya hay una version instalada ($($viejo.Version)); se actualiza a $($id.Version)."
        $parametros['ForceApplicationShutdown'] = $true
        if ([version]$id.Version -le $viejo.Version) {
            Write-Host 'La version del paquete no es mayor que la instalada; se reemplaza igualmente.'
            $parametros['ForceUpdateFromAnyVersion'] = $true
        }
    }
    Write-Host 'Instalando FIRMATH...'
    Add-AppxPackage @parametros

    $nuevo = Get-AppxPackage -Name $IdentidadFirmath | Select-Object -First 1
    if (-not $nuevo) { Fallar 'Add-AppxPackage termino sin errores pero FIRMATH no aparece instalado.' }
    Write-Host ''
    Write-Host "FIRMATH $($nuevo.Version) instalado. Buscalo en el menu Inicio." -ForegroundColor Green
    Terminar 0
} catch {
    Fallar "No se pudo instalar FIRMATH: $($_.Exception.Message)"
}
