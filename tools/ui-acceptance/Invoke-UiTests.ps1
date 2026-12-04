<#
.SYNOPSIS
    Ejecuta las pruebas de Pester del módulo UiAcceptance.
.DESCRIPTION
    Exige Pester 5. Si no está en PSModulePath, lo busca en %LOCALAPPDATA%\PowerShell\Modules, donde se instala con:
    Save-Module Pester -RequiredVersion 5.7.1 -Path "$env:LOCALAPPDATA\PowerShell\Modules"
.PARAMETER Path
    Fichero o carpeta de pruebas. Por defecto, todas las de tools/ui-acceptance/tests.
#>
param([string]$Path = (Join-Path $PSScriptRoot 'tests'))

$ErrorActionPreference = 'Stop'
$pester = Get-Module -ListAvailable Pester | Where-Object Version -ge '5.0' | Sort-Object Version -Descending | Select-Object -First 1
if (-not $pester) {
    $local = Join-Path $env:LOCALAPPDATA 'PowerShell\Modules\Pester'
    $pester = Get-ChildItem $local -Directory -ErrorAction SilentlyContinue | Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
    if (-not $pester) { throw 'Falta Pester 5. Instálalo con Save-Module (ver la ayuda de este script).' }
    Import-Module (Join-Path $pester.FullName 'Pester.psd1') -Force
} else {
    Import-Module $pester.Path -Force
}

$config = New-PesterConfiguration
$config.Run.Path = $Path
$config.Run.Exit = $true
$config.Output.Verbosity = 'Detailed'
Invoke-Pester -Configuration $config
