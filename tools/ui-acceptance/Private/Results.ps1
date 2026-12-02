<#
    Registro de resultados de una pasada: una carpeta por pasada con results.jsonl y las capturas.
    Cada línea de results.jsonl es un paso: caseId, step, action, expected, actual, status,
    screenshot, note, platform y timestamp (ISO 8601).
#>

function New-UiRun {
    <#
    .SYNOPSIS
        Crea la carpeta de una pasada (<Root>/<yyyyMMdd-HHmm>-<plataforma>) y su subcarpeta de capturas.
    #>
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][ValidateSet('windows', 'android')][string]$Platform,
        [string]$Root = (Join-Path (Get-Location) 'out/ui-acceptance')
    )
    $base = '{0}-{1}' -f (Get-Date -Format 'yyyyMMdd-HHmm'), $Platform
    # Dos pasadas en el mismo minuto no deben mezclar sus resultados: la segunda lleva -2, la tercera -3…
    $id = $base
    $n = 1
    while (Test-Path (Join-Path $Root $id)) { $n++; $id = "$base-$n" }
    $dir = Join-Path $Root $id
    New-Item -ItemType Directory -Force (Join-Path $dir 'screens') | Out-Null
    $dir = (Resolve-Path $dir).Path
    [pscustomobject]@{
        Id          = $id
        Platform    = $Platform
        Dir         = $dir
        ResultsPath = Join-Path $dir 'results.jsonl'
    }
}

function Write-UiResult {
    <#
    .SYNOPSIS
        Añade un paso al results.jsonl de la pasada.
    #>
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)]$Run,
        [Parameter(Mandatory)][string]$CaseId,
        [Parameter(Mandatory)][int]$Step,
        [Parameter(Mandatory)][string]$Action,
        [Parameter(Mandatory)][AllowEmptyString()][string]$Expected,
        [Parameter(Mandatory)][AllowEmptyString()][string]$Actual,
        [Parameter(Mandatory)][ValidateSet('pass', 'fail', 'blocked', 'manual')][string]$Status,
        [string]$Screenshot,
        [string]$Note
    )
    $line = [ordered]@{
        caseId     = $CaseId
        step       = $Step
        action     = $Action
        expected   = $Expected
        actual     = $Actual
        status     = $Status
        screenshot = $Screenshot
        note       = $Note
        platform   = $Run.Platform
        timestamp  = (Get-Date).ToString('o')
    } | ConvertTo-Json -Compress
    Add-Content -Path $Run.ResultsPath -Value $line -Encoding utf8
}

function Invoke-UiStep {
    <#
    .SYNOPSIS
        Ejecuta un paso y lo anota: pass con lo que devuelve el bloque, o fail con el mensaje de la excepción.
    .DESCRIPTION
        Nunca relanza: un paso fallido (la app se cuelga o se cierra) no debe parar la pasada entera.
        -Screenshot es un bloque que hace la captura y devuelve su ruta; se ejecuta pase o falle el paso.
    #>
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)]$Run,
        [Parameter(Mandatory)][string]$CaseId,
        [Parameter(Mandatory)][int]$Step,
        [Parameter(Mandatory)][string]$Action,
        [Parameter(Mandatory)][AllowEmptyString()][string]$Expected,
        [Parameter(Mandatory)][scriptblock]$ScriptBlock,
        [scriptblock]$Screenshot,
        [string]$Note
    )
    $status = 'pass'
    try {
        $actual = (& $ScriptBlock | Out-String).Trim()
    } catch {
        $status = 'fail'
        $actual = "Error: $($_.Exception.Message)"
    }
    $shot = $null
    if ($Screenshot) {
        try { $shot = (& $Screenshot | Select-Object -Last 1) } catch { $actual += " (sin captura: $($_.Exception.Message))" }
    }
    Write-UiResult -Run $Run -CaseId $CaseId -Step $Step -Action $Action -Expected $Expected -Actual $actual `
        -Status $status -Screenshot $shot -Note $Note
}
