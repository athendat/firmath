<#
    Controlador de Windows: envoltorios finos sobre «winapp ui» (UI Automation).
    Todas las funciones apuntan a la app por -App (por defecto el nombre exacto del proceso, Firmath.App.WinUI).
    $script:WinAppCommand es el punto de sustitución de las pruebas: recibe los argumentos y devuelve la salida.
#>

$script:WinAppCommand = {
    param([string[]]$Arguments)
    & winapp @Arguments
}

function Invoke-WinApp {
    <#
    .SYNOPSIS
        Ejecuta winapp con los argumentos dados y devuelve la salida estándar; lanza si el código de salida no es 0.
    #>
    [CmdletBinding()]
    param([Parameter(Mandatory)][string[]]$Arguments)
    $errFile = New-TemporaryFile
    try {
        $out = & $script:WinAppCommand $Arguments 2> $errFile.FullName
        $code = $LASTEXITCODE
        if ($code -ne 0) {
            $err = (Get-Content $errFile.FullName -Raw) + ($out | Out-String)
            throw "winapp $($Arguments -join ' ') terminó con código ${code}: $($err.Trim())"
        }
        ($out | Out-String).Trim()
    } finally {
        Remove-Item $errFile.FullName -ErrorAction SilentlyContinue
    }
}

function Invoke-WinTap {
    <# .SYNOPSIS Activa un elemento (botón, pestaña, casilla) con «winapp ui invoke». #>
    [CmdletBinding()]
    param([Parameter(Mandatory, Position = 0)][string]$Selector, [string]$App = 'Firmath.App.WinUI')
    Invoke-WinApp -Arguments @('ui', 'invoke', $Selector, '-a', $App) | Out-Null
}

function Set-WinText {
    <# .SYNOPSIS Escribe el texto de un campo con «winapp ui set-value». #>
    [CmdletBinding()]
    param(
        [Parameter(Mandatory, Position = 0)][string]$Selector,
        [Parameter(Mandatory, Position = 1)][AllowEmptyString()][string]$Text,
        [string]$App = 'Firmath.App.WinUI'
    )
    Invoke-WinApp -Arguments @('ui', 'set-value', $Selector, $Text, '-a', $App) | Out-Null
}

function Get-WinValue {
    <# .SYNOPSIS Lee el texto o el valor de un elemento con «winapp ui get-value». #>
    [CmdletBinding()]
    param([Parameter(Mandatory, Position = 0)][string]$Selector, [string]$App = 'Firmath.App.WinUI')
    Invoke-WinApp -Arguments @('ui', 'get-value', $Selector, '-a', $App)
}

function Wait-WinElement {
    <# .SYNOPSIS Espera a que un elemento aparezca (o desaparezca con -Gone); lanza si se agota el tiempo. #>
    [CmdletBinding()]
    param(
        [Parameter(Mandatory, Position = 0)][string]$Selector,
        [switch]$Gone,
        [int]$TimeoutMs = 10000,
        [string]$App = 'Firmath.App.WinUI'
    )
    $cliArgs = @('ui', 'wait-for', $Selector, '-a', $App, '-t', "$TimeoutMs")
    if ($Gone) { $cliArgs += '--gone' }
    Invoke-WinApp -Arguments $cliArgs | Out-Null
}

function Send-WinKeys {
    <#
    .SYNOPSIS
        Envía teclas (esc, tab, ctrl+s…) a la ventana de la app.
    .DESCRIPTION
        Por defecto usa post-message: llega a la ventana sin traerla al frente, así la prueba corre en segundo plano.
        -SendInput usa la entrada del sistema (necesaria para algunos atajos), pero roba el foco al usuario.
    #>
    [CmdletBinding()]
    param([Parameter(Mandatory, Position = 0)][string]$Keys, [switch]$SendInput, [string]$App = 'Firmath.App.WinUI')
    $cliArgs = @('ui', 'send-keys', $Keys, '-a', $App)
    if ($SendInput) { $cliArgs += @('--via', 'send-input') }
    Invoke-WinApp -Arguments $cliArgs | Out-Null
}

function Save-WinScreenshot {
    <#
    .SYNOPSIS
        Captura la ventana (o un elemento con -Selector) en <Run.Dir>/screens/<Name>.png y devuelve la ruta.
    #>
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)]$Run,
        [Parameter(Mandatory)][string]$Name,
        [string]$Selector,
        [string]$App = 'Firmath.App.WinUI'
    )
    $path = Join-Path $Run.Dir "screens\$Name.png"
    $cliArgs = @('ui', 'screenshot')
    if ($Selector) { $cliArgs += $Selector }
    # Sin --focus: la captura no trae la ventana al frente (PrintWindow tampoco lo necesita).
    $cliArgs += @('-a', $App, '-o', $path)
    try {
        Invoke-WinApp -Arguments $cliArgs | Out-Null
    } catch {
        # winapp 0.8.0 falla en «ui screenshot» (TypeInitialization en PngImage.Encode): se captura la
        # ventana entera con PrintWindow. Con -Selector también se captura la ventana entera.
        $windows = Invoke-WinApp -Arguments @('ui', 'list-windows', '-a', $App, '--json') | ConvertFrom-Json
        $window = @($windows) | Sort-Object { -not $_.isForeground } | Select-Object -First 1
        if (-not $window) { throw "No hay ninguna ventana de $App que capturar." }
        & $script:WindowCaptureCommand ([long]$window.hwnd) $path
    }
    $path
}

$script:WindowCaptureCommand = {
    param([long]$Hwnd, [string]$Path)
    Save-WindowImage -Hwnd $Hwnd -Path $Path
}

function Save-WindowImage {
    <#
    .SYNOPSIS
        Guarda en PNG el contenido de una ventana con PrintWindow (PW_RENDERFULLCONTENT), en píxeles físicos.
    #>
    [CmdletBinding()]
    param([Parameter(Mandatory)][long]$Hwnd, [Parameter(Mandatory)][string]$Path)
    if (-not ('UiAcceptance.WindowCapture' -as [type])) {
        # Solo las llamadas nativas van en C#: compilar contra System.Drawing desde Add-Type falla en .NET 10.
        Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
namespace UiAcceptance {
    public static class WindowCapture {
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
        [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr ctx);
        // Tamaño de la ventana en píxeles físicos (contexto por monitor v2 solo durante la llamada).
        public static int[] Size(long hwnd) {
            var previous = SetThreadDpiAwarenessContext(new IntPtr(-4));
            try {
                if (!GetWindowRect(new IntPtr(hwnd), out var r)) throw new InvalidOperationException("GetWindowRect falló");
                return new[] { r.Right - r.Left, r.Bottom - r.Top };
            } finally { SetThreadDpiAwarenessContext(previous); }
        }
        // PW_RENDERFULLCONTENT (2): necesario para el contenido de WinUI, que compone DirectComposition.
        public static bool Print(long hwnd, IntPtr hdc) => PrintWindow(new IntPtr(hwnd), hdc, 2);
    }
}
'@
    }
    $size = [UiAcceptance.WindowCapture]::Size($Hwnd)
    $bitmap = [System.Drawing.Bitmap]::new($size[0], $size[1])
    try {
        $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
        $hdc = $graphics.GetHdc()
        try {
            if (-not [UiAcceptance.WindowCapture]::Print($Hwnd, $hdc)) { throw 'PrintWindow falló.' }
        } finally {
            $graphics.ReleaseHdc($hdc)
            $graphics.Dispose()
        }
        $bitmap.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
    } finally {
        $bitmap.Dispose()
    }
}

function Get-FirmathAumid {
    <# .SYNOPSIS Devuelve el AUMID (PackageFamilyName!AppId) del paquete FIRMATH instalado. #>
    $pkg = Get-AppxPackage -Name 'ATHENDAT.FIRMATH' | Select-Object -First 1
    if (-not $pkg) { throw 'FIRMATH no está instalado (no hay paquete ATHENDAT.FIRMATH).' }
    $appId = (Get-AppxPackageManifest $pkg).Package.Applications.Application | Select-Object -First 1 -ExpandProperty Id
    "$($pkg.PackageFamilyName)!$appId"
}

function Start-FirmathWindows {
    <# .SYNOPSIS Lanza la app instalada por su AUMID y espera a que su ventana responda. #>
    [CmdletBinding()]
    param([int]$TimeoutMs = 30000, [string]$App = 'Firmath.App.WinUI')
    Start-Process explorer.exe "shell:AppsFolder\$(Get-FirmathAumid)"
    $deadline = (Get-Date).AddMilliseconds($TimeoutMs)
    do {
        # «ui status» conecta aunque la ventana aún no exista: se espera a que list-windows encuentre una.
        try {
            $windows = Invoke-WinApp -Arguments @('ui', 'list-windows', '-a', $App)
            if ($windows -match 'Found [1-9]') { return }
        } catch { }
        Start-Sleep -Milliseconds 500
    } while ((Get-Date) -lt $deadline)
    throw "La ventana de $App no apareció en $TimeoutMs ms."
}

function Stop-FirmathWindows {
    <# .SYNOPSIS Cierra todos los procesos de la app de Windows. #>
    Get-Process | Where-Object { $_.Path -and $_.Path -like '*ATHENDAT.FIRMATH*' } | Stop-Process -Force -ErrorAction SilentlyContinue
}
