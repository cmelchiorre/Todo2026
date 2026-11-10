# Scenario-based launch smoke test for the published Todo2026.exe.
# Needs an interactive desktop. Windows PowerShell 5.1 compatible.
# Usage: smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario Launch|All
param(
    [string]$ExeDir = 'artifacts/publish/win-x64',
    [string]$Scenario = 'All'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
if (-not [System.IO.Path]::IsPathRooted($ExeDir)) {
    $ExeDir = Join-Path $repoRoot $ExeDir
}
$exePath = Join-Path $ExeDir 'Todo2026.exe'
if (-not (Test-Path -LiteralPath $exePath)) {
    Write-Host "SMOKE FAILED: Todo2026.exe not found in $ExeDir"
    exit 1
}

Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes

# --- Helpers ---------------------------------------------------------------

function New-Sandbox {
    $root = Join-Path $env:TEMP ('Todo2026.Smoke.' + [guid]::NewGuid().ToString('N'))
    $app = Join-Path $root 'app'
    $appData = Join-Path $root 'appdata'
    New-Item -ItemType Directory -Path $root | Out-Null
    New-Item -ItemType Directory -Path $appData | Out-Null
    Copy-Item -LiteralPath $ExeDir -Destination $app -Recurse
    return [pscustomobject]@{
        Root         = $root
        App          = $app
        AppData      = $appData
        SettingsFile = Join-Path $appData 'Todo2026\settings.yaml'
        DataPath     = Join-Path $app 'Data'
    }
}

function Start-Todo2026 {
    param($Sandbox)
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = Join-Path $Sandbox.App 'Todo2026.exe'
    $psi.UseShellExecute = $false
    # Deliberately different from the exe folder: the app must not depend on the working directory.
    $psi.WorkingDirectory = $Sandbox.Root
    $psi.EnvironmentVariables['APPDATA'] = $Sandbox.AppData
    return [System.Diagnostics.Process]::Start($psi)
}

function Wait-MainWindow {
    param($Process, [int]$TimeoutSeconds = 20)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        if ($Process.HasExited) {
            throw "process exited before showing a window (exit code $($Process.ExitCode))"
        }
        $Process.Refresh()
        if ($Process.MainWindowHandle -ne [IntPtr]::Zero) {
            return
        }
        Start-Sleep -Milliseconds 200
    }
    throw "no main window within $TimeoutSeconds seconds"
}

function Find-ByAutomationId {
    param($Process, [string]$AutomationId, [int]$TimeoutSeconds = 10)
    $root = [System.Windows.Automation.AutomationElement]::FromHandle($Process.MainWindowHandle)
    $condition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::AutomationIdProperty, $AutomationId)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        $found = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
        if ($null -ne $found) {
            return $found
        }
        Start-Sleep -Milliseconds 200
    }
    throw "automation element '$AutomationId' not found within $TimeoutSeconds seconds"
}

function Stop-Todo2026 {
    param($Process)
    if (-not $Process.HasExited) {
        [void]$Process.CloseMainWindow()
        if (-not $Process.WaitForExit(15000)) {
            $Process.Kill()
            throw 'process did not exit within 15 seconds of CloseMainWindow (killed)'
        }
    }
    if ($Process.ExitCode -ne 0) {
        throw "process exit code was $($Process.ExitCode), expected 0"
    }
}

function Remove-Sandbox {
    param($Sandbox)
    if ($null -ne $Sandbox -and (Test-Path -LiteralPath $Sandbox.Root)) {
        Remove-Item -LiteralPath $Sandbox.Root -Recurse -Force -ErrorAction SilentlyContinue
    }
}

# --- Scenarios (ordered; later plans append entries) -------------------------

$Scenarios = [ordered]@{}

$Scenarios['Launch'] = {
    param($Sandbox)
    $process = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $process
        $process.Refresh()
        if ($process.MainWindowTitle -ne 'Todo2026') {
            throw "window title was '$($process.MainWindowTitle)', expected 'Todo2026'"
        }
    }
    finally {
        if ($null -ne $process) {
            try { Stop-Todo2026 -Process $process } catch {
                if (-not $process.HasExited) { $process.Kill() }
                throw
            }
        }
    }
}

$Scenarios['FirstRun'] = {
    param($Sandbox)
    if (Test-Path -LiteralPath $Sandbox.SettingsFile) {
        throw 'sandbox already has settings.yaml before the first launch'
    }
    $process = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $process
        [void](Find-ByAutomationId -Process $process -AutomationId 'Backlog.EmptyState')
    }
    finally {
        Stop-Todo2026 -Process $process
    }
    if (-not (Test-Path -LiteralPath $Sandbox.SettingsFile)) {
        throw 'settings.yaml was not created'
    }
    $settingsText = Get-Content -LiteralPath $Sandbox.SettingsFile -Raw
    if ($settingsText -notmatch 'dataPath:\s*Data') {
        throw "settings.yaml does not contain 'dataPath: Data'"
    }
    if (-not (Test-Path -LiteralPath (Join-Path $Sandbox.DataPath 'Todo2026.db'))) {
        throw "store was not created at $($Sandbox.DataPath)"
    }
}

$Scenarios['SecondRun'] = {
    param($Sandbox)
    $first = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $first
        [void](Find-ByAutomationId -Process $first -AutomationId 'Backlog.EmptyState')
    }
    finally {
        Stop-Todo2026 -Process $first
    }
    $settingsBefore = (Get-FileHash -LiteralPath $Sandbox.SettingsFile -Algorithm SHA256).Hash

    $second = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $second
        [void](Find-ByAutomationId -Process $second -AutomationId 'Backlog.EmptyState')
    }
    finally {
        Stop-Todo2026 -Process $second
    }
    $settingsAfter = (Get-FileHash -LiteralPath $Sandbox.SettingsFile -Algorithm SHA256).Hash
    if ($settingsBefore -ne $settingsAfter) {
        throw 'settings.yaml changed between the first and second launch'
    }
}

function Get-IsSelected {
    param($Element)
    return [bool]$Element.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Current.IsSelected
}

function Select-Element {
    param($Element)
    $Element.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
}

function Initialize-WinCapture {
    if (-not ('WinCapture' -as [type])) {
        Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Runtime.InteropServices;
public static class WinCapture {
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hwnd, int command);
    // SW_MAXIMIZE: keeps the whole window on the primary monitor, so PrintWindow sees rendered pixels.
    public static bool Maximize(IntPtr hwnd) { return ShowWindow(hwnd, 3); }
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
    [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr hwnd, out RECT rect);
    [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr hwnd, ref POINT point);
    public static Color PixelAt(IntPtr hwnd, int clientX, int clientFromBottom) {
        RECT windowRect; GetWindowRect(hwnd, out windowRect);
        RECT clientRect; GetClientRect(hwnd, out clientRect);
        POINT origin = new POINT(); ClientToScreen(hwnd, ref origin);
        int width = windowRect.Right - windowRect.Left;
        int height = windowRect.Bottom - windowRect.Top;
        int offsetX = origin.X - windowRect.Left;
        int offsetY = origin.Y - windowRect.Top;
        using (Bitmap bitmap = new Bitmap(width, height)) {
            using (Graphics graphics = Graphics.FromImage(bitmap)) {
                IntPtr hdc = graphics.GetHdc();
                try { PrintWindow(hwnd, hdc, 2); } finally { graphics.ReleaseHdc(hdc); }
            }
            int clientY = (clientRect.Bottom - clientRect.Top) - clientFromBottom;
            return bitmap.GetPixel(offsetX + clientX, offsetY + clientY);
        }
    }
}
'@
    }
}

function Get-PixelColor {
    # Captures the window with PrintWindow (full content) and returns the pixel at a client point
    # (clientX from the left, clientFromBottom from the bottom edge of the client area).
    param($Process, [int]$ClientX, [int]$ClientFromBottom)
    Initialize-WinCapture
    return [WinCapture]::PixelAt($Process.MainWindowHandle, $ClientX, $ClientFromBottom)
}

$Scenarios['Navigation'] = {
    param($Sandbox)
    $process = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $process
        if (-not (Get-IsSelected (Find-ByAutomationId -Process $process -AutomationId 'Nav.Backlog'))) {
            throw 'Nav.Backlog is not selected after a normal start'
        }
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Backlog')

        Select-Element (Find-ByAutomationId -Process $process -AutomationId 'Nav.Archive')
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Archive')
        if (Get-IsSelected (Find-ByAutomationId -Process $process -AutomationId 'Nav.Backlog')) {
            throw 'Nav.Backlog is still selected after Nav.Archive was selected'
        }

        Select-Element (Find-ByAutomationId -Process $process -AutomationId 'Nav.Settings')
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Settings')
        $dataPathField = Find-ByAutomationId -Process $process -AutomationId 'Settings.DataPath'
        $shown = $dataPathField.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value
        if ($shown -ne $Sandbox.DataPath) {
            throw "the Data Path field shows '$shown', expected '$($Sandbox.DataPath)'"
        }

        Select-Element (Find-ByAutomationId -Process $process -AutomationId 'Nav.Backlog')
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Backlog')
    }
    finally {
        Stop-Todo2026 -Process $process
    }
}

$Scenarios['Theme'] = {
    param($Sandbox)
    $process = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $process
        # Capture before any UI Automation call: after a UIA lookup PrintWindow returned black frames here.
        Initialize-WinCapture
        [void][WinCapture]::Maximize($process.MainWindowHandle)
        Start-Sleep -Milliseconds 800
        # 16 px from the left and 16 px above the bottom edge: the window background, outside the menu column.
        $pixel = Get-PixelColor -Process $process -ClientX 16 -ClientFromBottom 16
        $hex = '#{0:X2}{1:X2}{2:X2}' -f $pixel.R, $pixel.G, $pixel.B
        if ([math]::Abs($pixel.R - 0xEE) -gt 3 -or [math]::Abs($pixel.G - 0xF2) -gt 3 -or [math]::Abs($pixel.B - 0xFC) -gt 3) {
            throw "the window background pixel is $hex, expected #EEF2FC"
        }
    }
    finally {
        Stop-Todo2026 -Process $process
    }
}

$Scenarios['InvalidSettings'] = {
    param($Sandbox)
    New-Item -ItemType Directory -Path (Split-Path -Parent $Sandbox.SettingsFile) -Force | Out-Null
    [System.IO.File]::WriteAllText($Sandbox.SettingsFile, '::: not yaml', (New-Object System.Text.UTF8Encoding($false)))
    $settingsBefore = (Get-FileHash -LiteralPath $Sandbox.SettingsFile -Algorithm SHA256).Hash

    $process = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $process
        $title = Find-ByAutomationId -Process $process -AutomationId 'Banner.Title'
        if ($title.Current.Name -ne 'Settings could not be read') {
            throw "banner title was '$($title.Current.Name)'"
        }
        $detail = Find-ByAutomationId -Process $process -AutomationId 'Banner.Detail'
        if ($detail.Current.Name -notlike "*$($Sandbox.SettingsFile)*") {
            throw "banner detail does not name the settings file: '$($detail.Current.Name)'"
        }
        if (-not (Test-Path -LiteralPath (Join-Path $Sandbox.DataPath 'Todo2026.db'))) {
            throw "the default Data Path store was not created at $($Sandbox.DataPath)"
        }

        $dismiss = Find-ByAutomationId -Process $process -AutomationId 'Banner.Dismiss'
        $dismiss.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
        $deadline = (Get-Date).AddSeconds(5)
        $gone = $false
        while ((Get-Date) -lt $deadline) {
            $root = [System.Windows.Automation.AutomationElement]::FromHandle($process.MainWindowHandle)
            $condition = New-Object System.Windows.Automation.PropertyCondition(
                [System.Windows.Automation.AutomationElement]::AutomationIdProperty, 'Banner.Title')
            if ($null -eq $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)) {
                $gone = $true
                break
            }
            Start-Sleep -Milliseconds 200
        }
        if (-not $gone) {
            throw 'the banner was still shown 5 seconds after Dismiss'
        }
    }
    finally {
        Stop-Todo2026 -Process $process
    }

    $settingsAfter = (Get-FileHash -LiteralPath $Sandbox.SettingsFile -Algorithm SHA256).Hash
    if ($settingsBefore -ne $settingsAfter) {
        throw 'settings.yaml changed while the app ran on the default Data Path'
    }
}

$Scenarios['Unavailable'] = {
    param($Sandbox)
    $missing = Join-Path $Sandbox.Root 'missing'
    New-Item -ItemType Directory -Path (Split-Path -Parent $Sandbox.SettingsFile) -Force | Out-Null
    # The absolute path is quoted, so its backslashes and colon are read literally.
    [System.IO.File]::WriteAllText($Sandbox.SettingsFile, "dataPath: '$missing'`n", (New-Object System.Text.UTF8Encoding($false)))
    $settingsBefore = (Get-FileHash -LiteralPath $Sandbox.SettingsFile -Algorithm SHA256).Hash

    $process = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $process
        $backlog = Find-ByAutomationId -Process $process -AutomationId 'Nav.Backlog'
        $archive = Find-ByAutomationId -Process $process -AutomationId 'Nav.Archive'
        $settings = Find-ByAutomationId -Process $process -AutomationId 'Nav.Settings'
        if ($backlog.Current.IsEnabled) { throw 'Nav.Backlog is enabled while the Data Path is unavailable' }
        if ($archive.Current.IsEnabled) { throw 'Nav.Archive is enabled while the Data Path is unavailable' }
        if (-not $settings.Current.IsEnabled) { throw 'Nav.Settings is disabled' }
        if (-not (Get-IsSelected $settings)) { throw 'Nav.Settings is not the active entry' }
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Settings')
        [void](Find-ByAutomationId -Process $process -AutomationId 'Settings.DataPathStatus')

        $title = Find-ByAutomationId -Process $process -AutomationId 'Banner.Title'
        if ($title.Current.Name -ne 'Data Path unavailable') {
            throw "banner title was '$($title.Current.Name)'"
        }
        $detail = Find-ByAutomationId -Process $process -AutomationId 'Banner.Detail'
        if ($detail.Current.Name -notlike "*$missing*") {
            throw "banner detail does not name the missing folder: '$($detail.Current.Name)'"
        }
    }
    finally {
        Stop-Todo2026 -Process $process
    }

    if (Test-Path -LiteralPath $missing) { throw 'the missing Data Path folder was created' }
    if (Test-Path -LiteralPath $Sandbox.DataPath) { throw 'the default Data Path was created' }
    $settingsAfter = (Get-FileHash -LiteralPath $Sandbox.SettingsFile -Algorithm SHA256).Hash
    if ($settingsBefore -ne $settingsAfter) { throw 'settings.yaml changed' }
}

# --- Runner -----------------------------------------------------------------

if ($Scenario -eq 'All') {
    # Each scenario runs in its own PowerShell process. In one shared process, UI Automation calls made by an
    # earlier scenario left the next window capture black (see the Theme scenario).
    $names = @($Scenarios.Keys)
    foreach ($name in $names) {
        & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $PSCommandPath -ExeDir $ExeDir -Scenario $name
        if ($LASTEXITCODE -ne 0) {
            Write-Host "FAIL ${name}: the scenario exited with code $LASTEXITCODE (its output is above)"
            exit 1
        }
    }
    Write-Host ('Scenarios run: ' + ($names -join ', '))
    Write-Host 'SMOKE PASSED'
    exit 0
}
elseif ($Scenarios.Contains($Scenario)) {
    $names = @($Scenario)
}
else {
    Write-Host "FAIL ${Scenario}: unknown scenario (known: $(@($Scenarios.Keys) -join ', '))"
    exit 1
}

foreach ($name in $names) {
    $sandbox = New-Sandbox
    try {
        & $Scenarios[$name] $sandbox
        Write-Host "PASS $name"
        Remove-Sandbox -Sandbox $sandbox
    }
    catch {
        Write-Host "FAIL ${name}: $($_.Exception.Message) (sandbox kept at $($sandbox.Root))"
        Get-Process -Name 'Todo2026' -ErrorAction SilentlyContinue |
            Where-Object { $_.Path -like "$($sandbox.Root)*" } |
            ForEach-Object { $_.Kill() }
        exit 1
    }
}

Write-Host ('Scenarios run: ' + ($names -join ', '))
Write-Host 'SMOKE PASSED'
exit 0
