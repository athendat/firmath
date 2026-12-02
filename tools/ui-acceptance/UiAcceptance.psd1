@{
    # Prueba de aceptación de la interfaz de FIRMATH: maneja la app con winapp ui (Windows) y adb (Android)
    # y anota cada paso en results.jsonl. Ver docs/superpowers/specs/2026-12-02-ui-acceptance-test-design.md.
    RootModule        = 'UiAcceptance.psm1'
    ModuleVersion     = '0.1.0'
    GUID              = '5b6f2b8e-4f0e-4f38-9c3e-2a8d7f1c6e01'
    Author            = 'ATHENDAT'
    PowerShellVersion = '7.2'
    FunctionsToExport = @(
        'New-UiRun', 'Write-UiResult', 'Invoke-UiStep',
        'Invoke-WinApp', 'Invoke-WinTap', 'Set-WinText', 'Get-WinValue', 'Wait-WinElement', 'Send-WinKeys',
        'Save-WinScreenshot', 'Get-FirmathAumid', 'Start-FirmathWindows', 'Stop-FirmathWindows'
    )
    CmdletsToExport   = @()
    VariablesToExport = @()
    AliasesToExport   = @()
}
