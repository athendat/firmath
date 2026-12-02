BeforeAll {
    Import-Module (Join-Path $PSScriptRoot '..\UiAcceptance.psd1') -Force
}

Describe 'New-UiRun' {
    It 'crea la carpeta de la pasada con su subcarpeta de capturas' {
        $run = New-UiRun -Platform android -Root $TestDrive
        $run.Platform | Should -Be 'android'
        $run.Dir | Should -Match '\\\d{8}-\d{4}-android(-\d+)?$'
        Test-Path (Join-Path $run.Dir 'screens') | Should -BeTrue
        $run.ResultsPath | Should -Be (Join-Path $run.Dir 'results.jsonl')
    }

    It 'da carpetas distintas a dos pasadas creadas en el mismo minuto' {
        $root = Join-Path $TestDrive 'mismo-minuto'
        $a = New-UiRun -Platform windows -Root $root
        $b = New-UiRun -Platform windows -Root $root
        $b.Dir | Should -Not -Be $a.Dir
        $b.Dir | Should -Match '\\\d{8}-\d{4}-windows-2$'
    }
}

Describe 'Write-UiResult' {
    It 'añade una línea JSON por resultado' {
        $run = New-UiRun -Platform windows -Root $TestDrive
        Write-UiResult -Run $run -CaseId 'UI-W-SIGN-01' -Step 1 -Action 'Abrir' -Expected 'Mesa' -Actual 'Mesa' -Status pass
        Write-UiResult -Run $run -CaseId 'UI-W-SIGN-01' -Step 2 -Action 'Firmar' -Expected 'Firmado' -Actual 'Error' -Status fail -Note 'falló'

        $lines = Get-Content $run.ResultsPath
        $lines.Count | Should -Be 2
        $first = $lines[0] | ConvertFrom-Json
        $first.caseId | Should -Be 'UI-W-SIGN-01'
        $first.step | Should -Be 1
        $first.status | Should -Be 'pass'
        $first.platform | Should -Be 'windows'
        { [datetimeoffset]::Parse($first.timestamp) } | Should -Not -Throw
        ($lines[1] | ConvertFrom-Json).note | Should -Be 'falló'
    }

    It 'rechaza un estado desconocido' {
        $run = New-UiRun -Platform windows -Root $TestDrive
        { Write-UiResult -Run $run -CaseId 'X' -Step 1 -Action 'a' -Expected 'b' -Actual 'c' -Status 'quizá' } | Should -Throw
    }
}

Describe 'Invoke-UiStep' {
    It 'anota pass con lo que devuelve el bloque' {
        $run = New-UiRun -Platform windows -Root $TestDrive
        Invoke-UiStep -Run $run -CaseId 'UI-W-X-01' -Step 1 -Action 'a' -Expected 'ok' -ScriptBlock { 'ok' }
        $r = Get-Content $run.ResultsPath | ConvertFrom-Json
        $r.status | Should -Be 'pass'
        $r.actual | Should -Be 'ok'
    }

    It 'anota fail sin relanzar cuando el bloque lanza, y hace la captura pedida' {
        $run = New-UiRun -Platform windows -Root $TestDrive
        { Invoke-UiStep -Run $run -CaseId 'UI-W-X-02' -Step 1 -Action 'a' -Expected 'ok' -ScriptBlock { throw 'boom' } -Screenshot { 'C:\captura.png' } } | Should -Not -Throw
        $r = Get-Content $run.ResultsPath | ConvertFrom-Json
        $r.status | Should -Be 'fail'
        $r.actual | Should -Match 'boom'
        $r.screenshot | Should -Be 'C:\captura.png'
    }

    It 'anota la captura también cuando el paso pasa' {
        $run = New-UiRun -Platform windows -Root $TestDrive
        Invoke-UiStep -Run $run -CaseId 'UI-W-X-03' -Step 1 -Action 'a' -Expected 'ok' -ScriptBlock { 'ok' } -Screenshot { 'C:\b.png' }
        (Get-Content $run.ResultsPath | ConvertFrom-Json).screenshot | Should -Be 'C:\b.png'
    }
}
