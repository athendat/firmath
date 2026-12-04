BeforeAll {
    Import-Module (Join-Path $PSScriptRoot '..\UiAcceptance.psd1') -Force

    # winapp falso: guarda los argumentos y responde con el código de salida configurado.
    function Set-FakeWinApp([int]$ExitCode = 0, [string]$Output = '') {
        $script:fake = [pscustomobject]@{ Calls = [System.Collections.Generic.List[string[]]]::new(); ExitCode = $ExitCode; Output = $Output }
        $fake = $script:fake
        & (Get-Module UiAcceptance) {
            param($f)
            $script:WinAppCommand = {
                param([string[]]$Arguments)
                $f.Calls.Add($Arguments)
                $global:LASTEXITCODE = $f.ExitCode
                if ($f.ExitCode -ne 0) { [Console]::Error.WriteLine('error falso') }
                $f.Output
            }.GetNewClosure()
        } $fake
    }
}

Describe 'Invoke-WinTap' {
    It 'pasa exactamente ui invoke, el selector y -a Firmath.App.WinUI' {
        Set-FakeWinApp
        Invoke-WinTap 'Desk.OpenPdfButton'
        ($script:fake.Calls[0] -join ' ') | Should -Be 'ui invoke Desk.OpenPdfButton -a Firmath.App.WinUI'
    }
}

Describe 'Wait-WinElement' {
    It 'pasa el tiempo de espera con -t' {
        Set-FakeWinApp
        Wait-WinElement 'Signed.Title' -TimeoutMs 500
        ($script:fake.Calls[0] -join ' ') | Should -Be 'ui wait-for Signed.Title -a Firmath.App.WinUI -t 500'
    }

    It 'pasa --gone cuando se espera a que desaparezca' {
        Set-FakeWinApp
        Wait-WinElement 'Splash' -Gone -TimeoutMs 500
        $script:fake.Calls[0] | Should -Contain '--gone'
    }

    It 'lanza una excepción que nombra el selector si winapp falla' {
        Set-FakeWinApp -ExitCode 1
        { Wait-WinElement 'Signed.Title' -TimeoutMs 500 } | Should -Throw '*Signed.Title*'
    }
}

Describe 'Set-WinText y Get-WinValue' {
    It 'set-value pasa el texto como un único argumento aunque tenga espacios y tildes' {
        Set-FakeWinApp
        Set-WinText 'Confirm.PasswordBox' 'La Habana, aprobación'
        $script:fake.Calls[0] | Should -Be @('ui', 'set-value', 'Confirm.PasswordBox', 'La Habana, aprobación', '-a', 'Firmath.App.WinUI')
    }

    It 'get-value devuelve la salida de winapp' {
        Set-FakeWinApp -Output 'Válida'
        Get-WinValue 'Verify.Status' | Should -Be 'Válida'
    }
}

Describe 'Send-WinKeys' {
    It 'por defecto envía a la ventana sin robar el foco (post-message)' {
        Set-FakeWinApp
        Send-WinKeys 'esc'
        ($script:fake.Calls[0] -join ' ') | Should -Be 'ui send-keys esc -a Firmath.App.WinUI'
    }

    It 'con -SendInput usa --via send-input' {
        Set-FakeWinApp
        Send-WinKeys 'ctrl+s' -SendInput
        ($script:fake.Calls[0] -join ' ') | Should -Be 'ui send-keys ctrl+s -a Firmath.App.WinUI --via send-input'
    }
}

Describe 'Save-WinScreenshot' {
    It 'escribe en screens\<nombre>.png de la pasada y devuelve la ruta' {
        Set-FakeWinApp
        $run = New-UiRun -Platform windows -Root $TestDrive
        $path = Save-WinScreenshot -Run $run -Name 'desk-empty'
        $path | Should -BeLike '*\screens\desk-empty.png'
        $script:fake.Calls[0] | Should -Contain $path
        $script:fake.Calls[0] | Should -Not -Contain '--focus'
    }
}

Describe 'Save-WinScreenshot cuando falla winapp' {
    It 'captura la ventana por su hwnd con el capturador propio' {
        # winapp 0.8.0 falla en «ui screenshot» (TypeInitialization en PngImage.Encode).
        $calls = [System.Collections.Generic.List[string[]]]::new()
        $captured = [System.Collections.Generic.List[object]]::new()
        & (Get-Module UiAcceptance) {
            param($calls, $captured)
            $script:WinAppCommand = {
                param([string[]]$Arguments)
                $calls.Add($Arguments)
                if ($Arguments[1] -eq 'screenshot') { $global:LASTEXITCODE = 1; return '❌ TypeInitialization_Type_NoTypeAvailable' }
                $global:LASTEXITCODE = 0
                '[{"hwnd": 462244, "title": "FIRMATH", "isForeground": true}]'
            }.GetNewClosure()
            $script:WindowCaptureCommand = { param([long]$Hwnd, [string]$Path) $captured.Add(@($Hwnd, $Path)) }.GetNewClosure()
        } $calls $captured

        $run = New-UiRun -Platform windows -Root $TestDrive
        $path = Save-WinScreenshot -Run $run -Name 'desk'

        $path | Should -BeLike '*\screens\desk.png'
        $captured.Count | Should -Be 1
        $captured[0][0] | Should -Be 462244
        $captured[0][1] | Should -Be $path
        ($calls | Where-Object { $_[1] -eq 'list-windows' }) | Should -Not -BeNullOrEmpty
    }
}

Describe 'Invoke-WinApp' {
    It 'lanza con la salida de error si el código no es 0' {
        Set-FakeWinApp -ExitCode 2
        { Invoke-WinApp -Arguments @('ui', 'status', '-a', 'Firmath.App.WinUI') } | Should -Throw '*winapp*'
    }
}
