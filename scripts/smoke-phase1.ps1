# Scenario-based launch smoke test for the published Todo2026.exe.
# Needs an interactive desktop. Windows PowerShell 5.1 compatible.
# Usage: smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario Launch|...|All
# The Phase 2 to 6 scenarios (CreateItem, Reorder, UndoRedo, ItemEdit, SettingsTags, Filter, Tags, Contents, Links, Archive, Export, DataPath, KeyboardAudit) send real keyboard and mouse
# input to the Todo2026 window under test, and only while that window is the foreground window; leave the keyboard and mouse
# alone while they run. Export drives the Windows Save As dialog through UI Automation only and writes under its sandbox.
# DataPath moves and renames the data folder; every folder it touches, and the settings.yaml it changes, are in its sandbox.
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
    # The exe folder of a Debug build can contain the USER's own Data folder. A scenario must start on an empty
    # store and must never read or write that data, so the copy is removed before the first launch.
    $copiedData = Join-Path $app 'Data'
    if (Test-Path -LiteralPath $copiedData) {
        Remove-Item -LiteralPath $copiedData -Recurse -Force
    }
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
    # The app centres its first window on the monitor under the mouse pointer. With a 4K secondary monitor next to a
    # smaller primary one the window opened there at DPI 96 on a 192-DPI monitor, oversized and partly off-screen, and
    # a real click then landed outside every monitor (measured on the USER's machine). Putting the pointer on the
    # primary monitor first makes the window always start there, at its normal size.
    Initialize-NativeInput
    $primary = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    [void][NativeInput]::SetCursorPos([int]($primary.Left + $primary.Width / 2), [int]($primary.Top + $primary.Height / 2))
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

# --- Phase 2 helpers: UI Automation ----------------------------------------------

function Find-AllByAutomationId {
    # All elements with the id under the main window, in visual order (top to bottom; research A6).
    param($Process, [string]$AutomationId)
    $root = [System.Windows.Automation.AutomationElement]::FromHandle($Process.MainWindowHandle)
    $condition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::AutomationIdProperty, $AutomationId)
    $found = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $condition)
    $list = New-Object System.Collections.Generic.List[object]
    foreach ($element in $found) { $list.Add($element) }
    return , @($list | Sort-Object { $_.Current.BoundingRectangle.Top })
}

function Find-InElement {
    # First descendant of an element with the id, waiting for it to appear.
    param($Element, [string]$AutomationId, [int]$TimeoutSeconds = 10)
    $condition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::AutomationIdProperty, $AutomationId)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        $found = $Element.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
        if ($null -ne $found) {
            return $found
        }
        Start-Sleep -Milliseconds 100
    }
    throw "automation element '$AutomationId' not found inside the element within $TimeoutSeconds seconds"
}

function Test-Shown {
    # True when an element with the id exists and is on screen.
    param($Process, [string]$AutomationId)
    foreach ($element in (Find-AllByAutomationId -Process $Process -AutomationId $AutomationId)) {
        try {
            if (-not $element.Current.IsOffscreen) { return $true }
        }
        catch [System.Windows.Automation.ElementNotAvailableException] { }
    }
    return $false
}

function Wait-Gone {
    # Polls until no visible element has the id.
    param($Process, [string]$AutomationId, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        if (-not (Test-Shown -Process $Process -AutomationId $AutomationId)) { return }
        Start-Sleep -Milliseconds 100
    }
    throw "'$AutomationId' was still shown $TimeoutSeconds seconds later, expected it to be gone"
}

function Assert-StaysAbsent {
    # Fails when an element with the id shows up within the window of time (a dialog that must NOT open).
    param($Process, [string]$AutomationId, [int]$Seconds = 1)
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) {
        if (Test-Shown -Process $Process -AutomationId $AutomationId) {
            throw "'$AutomationId' appeared, expected it to stay absent"
        }
        Start-Sleep -Milliseconds 100
    }
}

function Invoke-Element {
    # InvokePattern on an element, once it is enabled (a command button is disabled until its state is requeried).
    param($Element, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while (-not $Element.Current.IsEnabled) {
        if ((Get-Date) -ge $deadline) {
            throw "'$($Element.Current.AutomationId)' stayed disabled for $TimeoutSeconds seconds, expected it to be enabled"
        }
        Start-Sleep -Milliseconds 100
    }
    $Element.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
}

function Set-ElementText {
    # ValuePattern.SetValue, then reads the value back.
    param($Element, [string]$Text)
    $pattern = $Element.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern)
    $pattern.SetValue($Text)
    $shown = $pattern.Current.Value
    if ($shown -ne $Text) {
        throw "'$($Element.Current.AutomationId)' shows '$shown' after typing '$Text'"
    }
}

function Get-CardTitles {
    # Names (Titles) of the Backlog.Card elements, top to bottom.
    param($Process)
    $titles = New-Object System.Collections.Generic.List[string]
    foreach ($card in (Find-AllByAutomationId -Process $Process -AutomationId 'Backlog.Card')) {
        $titles.Add([string]$card.Current.Name)
    }
    return , @($titles)
}

function Wait-CardTitles {
    # Polls until the cards read exactly as expected, top to bottom; the failure names expected and seen.
    param($Process, [string[]]$Expected, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $seen = '<none>'
    while ($true) {
        try {
            $titles = Get-CardTitles -Process $Process
            $seen = '[' + ($titles -join ', ') + ']'
            if (($titles -join "`n") -ceq ($Expected -join "`n")) { return }
        }
        catch [System.Windows.Automation.ElementNotAvailableException] { }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 100
    }
    throw "the cards read $seen, expected [$($Expected -join ', ')]"
}

function Get-CardElement {
    # The Backlog.Card element whose Name is the Title.
    param($Process, [string]$Title)
    foreach ($card in (Find-AllByAutomationId -Process $Process -AutomationId 'Backlog.Card')) {
        if ($card.Current.Name -ceq $Title) { return $card }
    }
    throw "no card named '$Title'"
}

function Wait-HelpText {
    # Polls the HelpText (the tooltip) of an element until it equals the expected text.
    param($Process, [string]$AutomationId, [string]$Expected, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $seen = '<none>'
    while ($true) {
        try {
            $seen = (Find-ByAutomationId -Process $Process -AutomationId $AutomationId -TimeoutSeconds 2).Current.HelpText
            if ($seen -ceq $Expected) { return }
        }
        catch [System.Windows.Automation.ElementNotAvailableException] { }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 100
    }
    throw "the help text of '$AutomationId' is '$seen', expected '$Expected'"
}

function Wait-Enabled {
    # Polls until an element is (or is not) enabled.
    param($Process, [string]$AutomationId, [bool]$Enabled, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ($true) {
        $element = Find-ByAutomationId -Process $Process -AutomationId $AutomationId -TimeoutSeconds 2
        if ($element.Current.IsEnabled -eq $Enabled) { return }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 100
    }
    throw "'$AutomationId' IsEnabled stayed $(-not $Enabled) for $TimeoutSeconds seconds, expected $Enabled"
}

function Wait-Focus {
    # Polls the keyboard-focused element until it has the id; the failure names the element that has the focus.
    param([string]$AutomationId, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $seen = '<none>'
    while ($true) {
        try {
            $focused = [System.Windows.Automation.AutomationElement]::FocusedElement
            $current = $focused.Current
            $seen = "'$($current.AutomationId)' ($($current.ControlType.ProgrammaticName), name '$($current.Name)')"
            if ($current.AutomationId -ceq $AutomationId) { return }
        }
        catch [System.Windows.Automation.ElementNotAvailableException] { }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 100
    }
    throw "keyboard focus is on $seen, expected '$AutomationId'"
}

function New-ItemViaUi {
    # Creates an ITEM through the capture dialog and returns to the BACKLOG (there is no seeding hook).
    param($Process, [string]$Title)
    Invoke-Element (Find-ByAutomationId -Process $Process -AutomationId 'Backlog.NewItem')
    Set-ElementText (Find-ByAutomationId -Process $Process -AutomationId 'Capture.Title') $Title
    Invoke-Element (Find-ByAutomationId -Process $Process -AutomationId 'Capture.Create')
    Invoke-Element (Find-ByAutomationId -Process $Process -AutomationId 'ItemPage.Close')
    [void](Find-ByAutomationId -Process $Process -AutomationId 'Page.Backlog')
    Wait-Gone -Process $Process -AutomationId 'Page.Item'
}

function Restart-Todo2026 {
    # Closes the app (exit code 0 asserted) and starts it again on the same sandbox; returns the new process.
    param($Process, $Sandbox)
    Stop-Todo2026 -Process $Process
    $next = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $next
    }
    catch {
        if (-not $next.HasExited) { $next.Kill() }
        throw
    }
    return $next
}

# --- Phase 2 helpers: real keyboard and mouse input -------------------------------

function Initialize-NativeInput {
    if (-not ('NativeInput' -as [type])) {
        Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class NativeInput {
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT point);
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(POINT point);
    [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr hwnd, System.Text.StringBuilder text, int maxCount);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr hwnd, System.Text.StringBuilder text, int maxCount);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hwnd, int command);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);
    [DllImport("user32.dll")] public static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool attach);
    [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extraInfo);
    public const uint MOUSEEVENTF_MOVE = 0x0001;
    public const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    public const uint MOUSEEVENTF_LEFTUP = 0x0004;
}
'@
    }
    Add-Type -AssemblyName System.Windows.Forms
}

function Enable-DpiAwareness {
    # Makes this PowerShell process DPI-aware, so UI Automation rectangles and SetCursorPos use the same physical pixels
    # (research assumption A3). Only the scenarios that move the mouse call it; Theme must not (it reads window pixels).
    Initialize-NativeInput
    [void][NativeInput]::SetProcessDPIAware()
}

function Set-Foreground {
    # Restores the app window if minimized and brings it to the foreground (no input is sent), then verifies it.
    param($Process)
    Initialize-NativeInput
    $Process.Refresh()
    $handle = $Process.MainWindowHandle
    if ([NativeInput]::IsIconic($handle)) { [void][NativeInput]::ShowWindow($handle, 9) }
    $deadline = (Get-Date).AddSeconds(5)
    while ((Get-Date) -lt $deadline) {
        $front = [NativeInput]::GetForegroundWindow()
        if ($front -eq $handle) {
            # Real input only goes to a window that sits on the primary monitor (the monitor the pointer was moved to
            # before launch): a window created elsewhere can have a wrong size and DPI, and clicks would miss it.
            $windowRect = New-Object NativeInput+RECT
            [void][NativeInput]::GetWindowRect($handle, [ref]$windowRect)
            $primary = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
            $centreX = ($windowRect.Left + $windowRect.Right) / 2
            $centreY = ($windowRect.Top + $windowRect.Bottom) / 2
            if ($centreX -lt $primary.Left -or $centreX -ge $primary.Right -or $centreY -lt $primary.Top -or $centreY -ge $primary.Bottom) {
                throw "the Todo2026 window opened outside the primary monitor (window $($windowRect.Left),$($windowRect.Top),$($windowRect.Right),$($windowRect.Bottom); primary $($primary.Left),$($primary.Top),$($primary.Right),$($primary.Bottom)): real input refused"
            }
            # Always-on-top for the life of the scenario (the process is closed at its end): a terminal or overlay that is
            # itself topmost, or that overlaps the window on another monitor, can no longer cover a real mouse click.
            # HWND_TOPMOST = -1; SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE = 0x0001 | 0x0002 | 0x0010.
            [void][NativeInput]::SetWindowPos($handle, [IntPtr]::new(-1), 0, 0, 0, 0, 0x0013)
            return
        }
        # The foreground lock refuses SetForegroundWindow from a background process; sharing the input queue of the
        # window that holds the foreground lifts it without sending any key.
        $frontProcessId = [uint32]0
        $frontThread = [NativeInput]::GetWindowThreadProcessId($front, [ref]$frontProcessId)
        $ownThread = [NativeInput]::GetCurrentThreadId()
        $attached = $false
        if ($frontThread -ne 0 -and $frontThread -ne $ownThread) {
            $attached = [NativeInput]::AttachThreadInput($ownThread, $frontThread, $true)
        }
        try {
            [void][NativeInput]::BringWindowToTop($handle)
            [void][NativeInput]::SetForegroundWindow($handle)
        }
        finally {
            if ($attached) { [void][NativeInput]::AttachThreadInput($ownThread, $frontThread, $false) }
        }
        Start-Sleep -Milliseconds 200
    }
    throw 'could not bring the Todo2026 window to the foreground within 5 seconds (is the desktop in use?)'
}

function Assert-Foreground {
    # Real input only goes to the Todo2026 window under test: anything else in front means nothing is sent.
    param($Process)
    Initialize-NativeInput
    $Process.Refresh()
    if ([NativeInput]::GetForegroundWindow() -ne $Process.MainWindowHandle) {
        throw 'real input refused: the Todo2026 window is not in the foreground'
    }
}

function Send-Keys {
    # SendKeys.SendWait syntax (^n, {TAB}, {ESC}, {ENTER}) to the foreground Todo2026 window, then a short settle.
    param($Process, [string]$Keys)
    Assert-Foreground -Process $Process
    [System.Windows.Forms.SendKeys]::SendWait($Keys)
    Start-Sleep -Milliseconds 250
}

function Send-Text {
    # Types plain text (the SendKeys metacharacters are escaped).
    param($Process, [string]$Text)
    Send-Keys -Process $Process -Keys ([regex]::Replace($Text, '[+^%~(){}\[\]]', '{$0}'))
}

function Get-ScreenCenter {
    # Centre of an element's BoundingRectangle in physical pixels (the process must be DPI-aware).
    param($Element)
    $rect = $Element.Current.BoundingRectangle
    return [pscustomobject]@{
        X = [int]($rect.Left + $rect.Width / 2)
        Y = [int]($rect.Top + $rect.Height / 2)
    }
}

function Assert-PointInWindow {
    # A mouse point must lie inside the Todo2026 window under test.
    param($Process, [int]$X, [int]$Y)
    $rect = New-Object NativeInput+RECT
    [void][NativeInput]::GetWindowRect($Process.MainWindowHandle, [ref]$rect)
    if ($X -lt $rect.Left -or $X -ge $rect.Right -or $Y -lt $rect.Top -or $Y -ge $rect.Bottom) {
        throw "real input refused: the point ($X, $Y) is outside the Todo2026 window ($($rect.Left),$($rect.Top),$($rect.Right),$($rect.Bottom))"
    }
}

function Get-WindowDescription {
    # 'title' [class] of a top-level window, for failure messages.
    param([IntPtr]$Handle)
    if ($Handle -eq [IntPtr]::Zero) { return '<no window>' }
    $title = New-Object System.Text.StringBuilder 256
    $class = New-Object System.Text.StringBuilder 256
    [void][NativeInput]::GetWindowText($Handle, $title, 256)
    [void][NativeInput]::GetClassName($Handle, $class, 256)
    return "'$($title.ToString())' [$($class.ToString())]"
}

function Assert-PointReachable {
    # The Todo2026 window must be the topmost window at the point: a real click would otherwise land on whatever covers it.
    param($Process, [int]$X, [int]$Y)
    $point = New-Object NativeInput+POINT
    $point.X = $X
    $point.Y = $Y
    $hit = [NativeInput]::WindowFromPoint($point)
    $root = if ($hit -eq [IntPtr]::Zero) { [IntPtr]::Zero } else { [NativeInput]::GetAncestor($hit, 2) }
    # A popup of the app under test (the calendar of the Deadline) is a top-level window of its own, in the same process:
    # it may hold the point. A window of any other process still refuses the click.
    $rootProcessId = [uint32]0
    if ($root -ne [IntPtr]::Zero) { [void][NativeInput]::GetWindowThreadProcessId($root, [ref]$rootProcessId) }
    if ($root -ne $Process.MainWindowHandle -and $rootProcessId -ne [uint32]$Process.Id) {
        throw "real input refused: another window covers the point ($X, $Y): $(Get-WindowDescription -Handle $root)"
    }
}

function Move-Cursor {
    # Places the cursor and reads it back: a point that is outside every monitor (or in the gap between two of them)
    # is clamped by Windows, and the click would land somewhere else.
    param([int]$X, [int]$Y)
    [void][NativeInput]::SetCursorPos($X, $Y)
    $actual = New-Object NativeInput+POINT
    [void][NativeInput]::GetCursorPos([ref]$actual)
    if ([math]::Abs($actual.X - $X) -gt 2 -or [math]::Abs($actual.Y - $Y) -gt 2) {
        throw "real input refused: the cursor could not be placed at ($X, $Y), it is at ($($actual.X), $($actual.Y)) (point outside every monitor?)"
    }
}

function Invoke-MouseClick {
    # One real left click on the centre of an element.
    param($Process, $Element)
    Assert-Foreground -Process $Process
    $point = Get-ScreenCenter -Element $Element
    Assert-PointInWindow -Process $Process -X $point.X -Y $point.Y
    Assert-PointReachable -Process $Process -X $point.X -Y $point.Y
    Move-Cursor -X $point.X -Y $point.Y
    Start-Sleep -Milliseconds 100
    Assert-Foreground -Process $Process
    [NativeInput]::mouse_event([NativeInput]::MOUSEEVENTF_LEFTDOWN, 0, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 50
    [NativeInput]::mouse_event([NativeInput]::MOUSEEVENTF_LEFTUP, 0, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 300
}

function Invoke-MouseDrag {
    # A real left-button drag from the centre of an element to a screen point. Several intermediate moves (each
    # SetCursorPos plus a zero-delta MOVE so WPF sees a mouse move) and short sleeps let the Thumb capture the mouse.
    # WhileHeld runs with the button still down (used to press keys in the middle of a drag).
    # FromPoint (an object with X and Y) replaces the centre of From as the point where the button goes down.
    param($Process, $From = $null, [int]$ToX, [int]$ToY, [scriptblock]$WhileHeld = $null, [int]$Steps = 12, $FromPoint = $null)
    Assert-Foreground -Process $Process
    $start = if ($null -ne $FromPoint) { $FromPoint } else { Get-ScreenCenter -Element $From }
    Assert-PointInWindow -Process $Process -X $start.X -Y $start.Y
    Assert-PointInWindow -Process $Process -X $ToX -Y $ToY
    Assert-PointReachable -Process $Process -X $start.X -Y $start.Y
    Move-Cursor -X $start.X -Y $start.Y
    Start-Sleep -Milliseconds 150
    Assert-Foreground -Process $Process
    [NativeInput]::mouse_event([NativeInput]::MOUSEEVENTF_LEFTDOWN, 0, 0, 0, [UIntPtr]::Zero)
    $held = $true
    try {
        for ($step = 1; $step -le $Steps; $step++) {
            Assert-Foreground -Process $Process
            $x = [int]($start.X + ($ToX - $start.X) * $step / $Steps)
            $y = [int]($start.Y + ($ToY - $start.Y) * $step / $Steps)
            [void][NativeInput]::SetCursorPos($x, $y)
            [NativeInput]::mouse_event([NativeInput]::MOUSEEVENTF_MOVE, 0, 0, 0, [UIntPtr]::Zero)
            Start-Sleep -Milliseconds 20
        }
        Start-Sleep -Milliseconds 150
        if ($null -ne $WhileHeld) {
            & $WhileHeld
            Assert-Foreground -Process $Process
            [NativeInput]::mouse_event([NativeInput]::MOUSEEVENTF_MOVE, 0, 0, 0, [UIntPtr]::Zero)
        }
    }
    finally {
        # Releasing the button we pressed is the one input that is sent without the foreground check: leaving the
        # button down would be worse than a release in another window.
        if ($held) { [NativeInput]::mouse_event([NativeInput]::MOUSEEVENTF_LEFTUP, 0, 0, 0, [UIntPtr]::Zero) }
    }
    Start-Sleep -Milliseconds 400
}

function Wait-CardsStable {
    # Polls until the card rectangles are the same on three reads in a row: right after a page change the cards are
    # still sliding into place, and a drag aimed at a moving card misses it.
    param($Process, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $previous = $null
    $same = 0
    while ((Get-Date) -lt $deadline) {
        try {
            $now = (Find-AllByAutomationId -Process $Process -AutomationId 'Backlog.Card' |
                ForEach-Object { [string]$_.Current.BoundingRectangle }) -join ';'
            if ($now -ceq $previous) { $same++ } else { $same = 0 }
            $previous = $now
            if ($same -ge 3) { return }
        }
        catch [System.Windows.Automation.ElementNotAvailableException] { $same = 0 }
        Start-Sleep -Milliseconds 150
    }
    throw "the card rectangles kept changing for $TimeoutSeconds seconds"
}

function Assert-CardInViewport {
    # A card the mouse is aimed at must lie fully inside the visible list: a card cut off by the viewport has a grip
    # (or a lower half) that is not under the pointer, and the drag would silently miss.
    param($Process, $Card, [int]$Index)
    $viewport = (Find-ByAutomationId -Process $Process -AutomationId 'Backlog.Scroll').Current.BoundingRectangle
    $rect = $Card.Current.BoundingRectangle
    if ($rect.Top -lt $viewport.Top -or ($rect.Top + $rect.Height) -gt ($viewport.Top + $viewport.Height)) {
        throw "card $Index (y $($rect.Top) to $($rect.Top + $rect.Height)) is cut off by the visible list (y $($viewport.Top) to $($viewport.Top + $viewport.Height)): the window is too small for this scenario"
    }
}

function Get-CardPoint {
    # A screen point inside the card at the index (top to bottom): X in the middle, Y a fraction of the way down it.
    param($Process, [int]$Index, [double]$Fraction)
    Wait-CardsStable -Process $Process
    $cards = Find-AllByAutomationId -Process $Process -AutomationId 'Backlog.Card'
    if ($Index -ge $cards.Count) { throw "card $Index requested, only $($cards.Count) listed" }
    Assert-CardInViewport -Process $Process -Card $cards[$Index] -Index $Index
    $rect = $cards[$Index].Current.BoundingRectangle
    return [pscustomobject]@{
        X = [int]($rect.Left + $rect.Width / 2)
        Y = [int]($rect.Top + $rect.Height * $Fraction)
    }
}

function Get-CardGrip {
    # The Card.Grip thumb of the card at the index (top to bottom).
    param($Process, [int]$Index)
    Wait-CardsStable -Process $Process
    $cards = Find-AllByAutomationId -Process $Process -AutomationId 'Backlog.Card'
    if ($Index -ge $cards.Count) { throw "card $Index requested, only $($cards.Count) listed" }
    Assert-CardInViewport -Process $Process -Card $cards[$Index] -Index $Index
    return (Find-InElement -Element $cards[$Index] -AutomationId 'Card.Grip')
}

# --- Scenarios of Phase 2 -----------------------------------------------------------

$Scenarios['CreateItem'] = {
    param($Sandbox)
    Enable-DpiAwareness
    $process = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $process
        Set-Foreground -Process $process
        [void](Find-ByAutomationId -Process $process -AutomationId 'Backlog.EmptyState')

        # Ctrl+N: the capture dialog opens with the caret in Title.
        Send-Keys -Process $process -Keys '^n'
        Wait-Focus -AutomationId 'Capture.Title'
        Send-Text -Process $process -Text 'Pay rent'
        $typed = (Find-ByAutomationId -Process $process -AutomationId 'Capture.Title').GetCurrentPattern(
            [System.Windows.Automation.ValuePattern]::Pattern).Current.Value
        if ($typed -ne 'Pay rent') { throw "Capture.Title holds '$typed' after typing, expected 'Pay rent'" }

        # UAT gap 1: Tab visits only the dialog's own controls and wraps (Create is enabled once a Title is typed).
        foreach ($expected in @('Capture.Description', 'Capture.Cancel', 'Capture.Create', 'Capture.Title')) {
            Send-Keys -Process $process -Keys '{TAB}'
            Wait-Focus -AutomationId $expected
        }

        # UAT gap 2: Esc closes the dialog and the focus returns to New item.
        Send-Keys -Process $process -Keys '{ESC}'
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        Wait-Focus -AutomationId 'Backlog.NewItem'
        # (No @() around the call: the helper returns the array as ONE object so that an empty list survives the pipeline.)
        $none = Get-CardTitles -Process $process
        if ($none.Count -ne 0) { throw "Cancel created a card ([$($none -join ', ')])" }

        # The same with a real mouse click on New item.
        Invoke-MouseClick -Process $process -Element (Find-ByAutomationId -Process $process -AutomationId 'Backlog.NewItem')
        [void](Find-ByAutomationId -Process $process -AutomationId 'Capture.Title')
        Wait-Focus -AutomationId 'Capture.Title'
        Send-Keys -Process $process -Keys '{ESC}'
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        Wait-Focus -AutomationId 'Backlog.NewItem'

        # Ctrl+N, Title, Enter: the ITEM PAGE opens without the menu (DASHBOARD rule), Esc returns with the new card first.
        Send-Keys -Process $process -Keys '^n'
        Wait-Focus -AutomationId 'Capture.Title'
        Send-Text -Process $process -Text 'Pay rent'
        Send-Keys -Process $process -Keys '{ENTER}'
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Item')
        Wait-Gone -Process $process -AutomationId 'Nav.Backlog'
        Send-Keys -Process $process -Keys '{ESC}'
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Backlog')
        [void](Find-ByAutomationId -Process $process -AutomationId 'Nav.Backlog')
        Wait-CardTitles -Process $process -Expected @('Pay rent')
    }
    finally {
        Stop-Todo2026 -Process $process
    }
}

$Scenarios['ArchiveDelete'] = {
    param($Sandbox)
    $process = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $process
        foreach ($title in @('one', 'two', 'three')) { New-ItemViaUi -Process $process -Title $title }
        Wait-CardTitles -Process $process -Expected @('three', 'two', 'one')

        # Archive the middle card: it goes, the others keep their order.
        $two = Get-CardElement -Process $process -Title 'two'
        Invoke-Element (Find-InElement -Element $two -AutomationId 'Card.ArchiveDelete')
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'ArchiveDialog.Archive')
        Wait-CardTitles -Process $process -Expected @('three', 'one')

        # Undo of an Archive made on the active page asks nothing and puts the card back in the middle.
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'History.Undo')
        Assert-StaysAbsent -Process $process -AutomationId 'Dialog.Overlay' -Seconds 1
        Wait-CardTitles -Process $process -Expected @('three', 'two', 'one')

        # Delete removes at once, with no second question, and empties the session history.
        $one = Get-CardElement -Process $process -Title 'one'
        Invoke-Element (Find-InElement -Element $one -AutomationId 'Card.ArchiveDelete')
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'ArchiveDialog.Delete')
        Wait-CardTitles -Process $process -Expected @('three', 'two')
        Assert-StaysAbsent -Process $process -AutomationId 'Dialog.Overlay' -Seconds 1
        Wait-Enabled -Process $process -AutomationId 'History.Undo' -Enabled $false
    }
    finally {
        Stop-Todo2026 -Process $process
    }
}

$Scenarios['Ordering'] = {
    param($Sandbox)
    $process = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $process
        foreach ($title in @('one', 'two', 'three')) { New-ItemViaUi -Process $process -Title $title }
        Wait-CardTitles -Process $process -Expected @('three', 'two', 'one')

        # The last card becomes SCHEDULED; Default order puts it first, the rest keep their relative order.
        $one = Get-CardElement -Process $process -Title 'one'
        Invoke-Element (Find-InElement -Element $one -AutomationId 'Card.Toggle')
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'Backlog.DefaultOrder')
        Wait-CardTitles -Process $process -Expected @('one', 'three', 'two')
        Wait-HelpText -Process $process -AutomationId 'History.Undo' -Expected 'Undo: Default order'

        # The stored order survives a relaunch.
        $process = Restart-Todo2026 -Process $process -Sandbox $Sandbox
        Wait-CardTitles -Process $process -Expected @('one', 'three', 'two')
    }
    finally {
        Stop-Todo2026 -Process $process
    }
}

$Scenarios['Reorder'] = {
    param($Sandbox)
    # DPI awareness first: the rectangles read from UI Automation and the cursor positions must share one pixel scale.
    Enable-DpiAwareness
    Initialize-WinCapture
    $process = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $process
        # Maximized, with FOUR cards: at 200 % display scaling the visible list holds four cards (a fifth is cut off by the viewport).
        [void][WinCapture]::Maximize($process.MainWindowHandle)
        Start-Sleep -Milliseconds 800
        Set-Foreground -Process $process
        foreach ($title in @('one', 'two', 'three', 'four')) { New-ItemViaUi -Process $process -Title $title }
        $original = @('four', 'three', 'two', 'one')
        Wait-CardTitles -Process $process -Expected $original

        # Drag the first card by its grip into the lower half of the third: it lands after it, as one step.
        $target = Get-CardPoint -Process $process -Index 2 -Fraction 0.75
        Invoke-MouseDrag -Process $process -From (Get-CardGrip -Process $process -Index 0) -ToX $target.X -ToY $target.Y
        Wait-CardTitles -Process $process -Expected @('three', 'two', 'four', 'one')
        Wait-HelpText -Process $process -AutomationId 'History.Undo' -Expected "Undo: Move 'four'"

        # Ctrl+Z (the step was made on this page: no confirmation) puts the order back.
        Send-Keys -Process $process -Keys '^z'
        Assert-StaysAbsent -Process $process -AutomationId 'Dialog.Overlay' -Seconds 1
        Wait-CardTitles -Process $process -Expected $original
        $undoText = (Find-ByAutomationId -Process $process -AutomationId 'History.Undo').Current.HelpText
        if ($undoText -ceq "Undo: Move 'four'") { throw "the Undo tooltip still names the undone move: '$undoText'" }

        # A real Esc during a captured drag cancels the drag first: nothing moves and no step is added (review IN-04).
        $target = Get-CardPoint -Process $process -Index 3 -Fraction 0.75
        Invoke-MouseDrag -Process $process -From (Get-CardGrip -Process $process -Index 0) -ToX $target.X -ToY $target.Y -WhileHeld {
            Send-Keys -Process $process -Keys '{ESC}'
        }
        Wait-CardTitles -Process $process -Expected $original
        Wait-HelpText -Process $process -AutomationId 'History.Undo' -Expected $undoText

        # Ctrl+N during a captured drag opens the dialog and ends the drag with no move.
        $target = Get-CardPoint -Process $process -Index 3 -Fraction 0.75
        Invoke-MouseDrag -Process $process -From (Get-CardGrip -Process $process -Index 0) -ToX $target.X -ToY $target.Y -WhileHeld {
            Send-Keys -Process $process -Keys '^n'
            [void](Find-ByAutomationId -Process $process -AutomationId 'Dialog.Overlay')
        }
        [void](Find-ByAutomationId -Process $process -AutomationId 'Dialog.Overlay')
        Wait-CardTitles -Process $process -Expected $original
        Wait-HelpText -Process $process -AutomationId 'History.Undo' -Expected $undoText
        Send-Keys -Process $process -Keys '{ESC}'
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        Wait-CardTitles -Process $process -Expected $original

        # Drag the last card above the midpoint of the first: it becomes first, and the order survives a relaunch.
        $target = Get-CardPoint -Process $process -Index 0 -Fraction 0.25
        Invoke-MouseDrag -Process $process -From (Get-CardGrip -Process $process -Index 3) -ToX $target.X -ToY $target.Y
        $dragged = @('one', 'four', 'three', 'two')
        Wait-CardTitles -Process $process -Expected $dragged
        $process = Restart-Todo2026 -Process $process -Sandbox $Sandbox
        Wait-CardTitles -Process $process -Expected $dragged
    }
    finally {
        Stop-Todo2026 -Process $process
    }
}

$Scenarios['UndoRedo'] = {
    param($Sandbox)
    Enable-DpiAwareness
    $process = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $process
        New-ItemViaUi -Process $process -Title 'Pay rent'
        Wait-CardTitles -Process $process -Expected @('Pay rent')

        # Undo of a Create asks first, with the exact spec text; Cancel keeps the card.
        $expectedMessage = "Undo `"Create 'Pay rent'`"? The ITEM 'Pay rent' will be removed. Redo can bring it back until your next change."
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'History.Undo')
        $heading = (Find-ByAutomationId -Process $process -AutomationId 'ConfirmDialog.Heading').Current.Name
        if ($heading -cne 'Undo?') { throw "the confirmation heading is '$heading', expected 'Undo?'" }
        $message = (Find-ByAutomationId -Process $process -AutomationId 'ConfirmDialog.Message').Current.Name
        if ($message -cne $expectedMessage) { throw "the confirmation says '$message', expected '$expectedMessage'" }
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'ConfirmDialog.Cancel')
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        Wait-CardTitles -Process $process -Expected @('Pay rent')

        # Confirm removes the card; Redo brings it back without asking.
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'History.Undo')
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'ConfirmDialog.Confirm')
        [void](Find-ByAutomationId -Process $process -AutomationId 'Backlog.EmptyState')
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'History.Redo')
        Assert-StaysAbsent -Process $process -AutomationId 'Dialog.Overlay' -Seconds 1
        Wait-CardTitles -Process $process -Expected @('Pay rent')

        # The real keyboard: Ctrl+Z asks with the focus on its Undo button; Esc keeps the card.
        Set-Foreground -Process $process
        Send-Keys -Process $process -Keys '^z'
        [void](Find-ByAutomationId -Process $process -AutomationId 'ConfirmDialog.Message')
        Wait-Focus -AutomationId 'ConfirmDialog.Confirm'
        Send-Keys -Process $process -Keys '{ESC}'
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        Wait-CardTitles -Process $process -Expected @('Pay rent')

        # Ctrl+Z then Enter removes the card; Ctrl+Y restores it without asking.
        Send-Keys -Process $process -Keys '^z'
        Wait-Focus -AutomationId 'ConfirmDialog.Confirm'
        Send-Keys -Process $process -Keys '{ENTER}'
        [void](Find-ByAutomationId -Process $process -AutomationId 'Backlog.EmptyState')
        Send-Keys -Process $process -Keys '^y'
        Assert-StaysAbsent -Process $process -AutomationId 'Dialog.Overlay' -Seconds 1
        Wait-CardTitles -Process $process -Expected @('Pay rent')

        # Cross page: an Archive made on the BACKLOG, undone from SETTINGS, asks first and names the BACKLOG page.
        $card = Get-CardElement -Process $process -Title 'Pay rent'
        Invoke-Element (Find-InElement -Element $card -AutomationId 'Card.ArchiveDelete')
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'ArchiveDialog.Archive')
        [void](Find-ByAutomationId -Process $process -AutomationId 'Backlog.EmptyState')
        Select-Element (Find-ByAutomationId -Process $process -AutomationId 'Nav.Settings')
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Settings')
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'History.Undo')
        $crossMessage = (Find-ByAutomationId -Process $process -AutomationId 'ConfirmDialog.Message').Current.Name
        if (-not $crossMessage.Contains('This change was made on the BACKLOG page.')) {
            throw "the cross-page confirmation says '$crossMessage', expected it to name the BACKLOG page"
        }
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'ConfirmDialog.Confirm')
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        Select-Element (Find-ByAutomationId -Process $process -AutomationId 'Nav.Backlog')
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Backlog')
        Wait-CardTitles -Process $process -Expected @('Pay rent')
    }
    finally {
        Stop-Todo2026 -Process $process
    }
}

$Scenarios['Persistence'] = {
    param($Sandbox)
    $process = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $process
        foreach ($title in @('alpha', 'beta', 'gamma')) { New-ItemViaUi -Process $process -Title $title }
        Wait-CardTitles -Process $process -Expected @('gamma', 'beta', 'alpha')
        # Closed with exit code 0 and started again on the same store: same titles, same order.
        $process = Restart-Todo2026 -Process $process -Sandbox $Sandbox
        Wait-CardTitles -Process $process -Expected @('gamma', 'beta', 'alpha')
    }
    finally {
        Stop-Todo2026 -Process $process
    }
}

# --- Phase 3 helpers: the ITEM PAGE -----------------------------------------------

function Wait-Shown {
    # Polls until an element with the id is on screen.
    param($Process, [string]$AutomationId, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        if (Test-Shown -Process $Process -AutomationId $AutomationId) { return }
        Start-Sleep -Milliseconds 100
    }
    throw "'$AutomationId' was not shown within $TimeoutSeconds seconds"
}

function Assert-FocusNot {
    # The keyboard-focused element must not have the id (the ITEM PAGE opens with no field focused, D-11).
    param([string]$AutomationId)
    $current = [System.Windows.Automation.AutomationElement]::FocusedElement.Current
    if ($current.AutomationId -ceq $AutomationId) {
        throw "keyboard focus is on '$AutomationId', expected it to be elsewhere"
    }
}

function Find-InProcess {
    # An element with the id in ANY top-level window of the app (a Popup is a window of its own, not under the main window).
    # Waits up to the timeout; with -Optional it returns $null instead of failing when the element is not there.
    param($Process, [string]$AutomationId, [int]$TimeoutSeconds = 5, [switch]$Optional)
    $idCondition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::AutomationIdProperty, $AutomationId)
    $processCondition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::ProcessIdProperty, $Process.Id)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    do {
        $windows = [System.Windows.Automation.AutomationElement]::RootElement.FindAll(
            [System.Windows.Automation.TreeScope]::Children, $processCondition)
        foreach ($window in $windows) {
            $found = $window.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $idCondition)
            if ($null -ne $found) { return $found }
        }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 100
    } while ($true)
    if ($Optional) { return $null }
    throw "automation element '$AutomationId' not found in any window of the app within $TimeoutSeconds seconds"
}

function Wait-AbsentInProcess {
    # Polls until no window of the app holds an element with the id (a popup that has closed).
    param($Process, [string]$AutomationId, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        if ($null -eq (Find-InProcess -Process $Process -AutomationId $AutomationId -TimeoutSeconds 0 -Optional)) { return }
        Start-Sleep -Milliseconds 100
    }
    throw "'$AutomationId' was still there $TimeoutSeconds seconds later, expected it to be gone"
}

function Get-ItemStatus {
    # The UI Automation ItemStatus of an element: the value a top-bar control reports (Priority, Deadline, Reminder).
    param($Element)
    return [string]$Element.Current.ItemStatus
}

function Wait-ItemStatus {
    # Polls the ItemStatus of an element until it matches the case-sensitive pattern; the failure names what it reads.
    param($Process, [string]$AutomationId, [string]$Pattern, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $seen = '<none>'
    while ($true) {
        try {
            $seen = Get-ItemStatus (Find-ByAutomationId -Process $Process -AutomationId $AutomationId -TimeoutSeconds 2)
            if ($seen -clike $Pattern) { return $seen }
        }
        catch [System.Windows.Automation.ElementNotAvailableException] { }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 100
    }
    throw "the status of '$AutomationId' is '$seen', expected it to match '$Pattern'"
}

function Wait-FocusOnDay {
    # Polls until the keyboard focus is on a calendar day button (the popup calendar opens with the focus on its day) and
    # returns that element.
    param($Process, [int]$TimeoutSeconds = 5)
    # The calendar is searched first: until UI Automation has walked the popup, FocusedElement answers with the window
    # (the day has the focus on screen, seen on a screenshot); the check that the focus is on a day stays as it was.
    [void](Find-InProcess -Process $Process -AutomationId 'DateSelector.Calendar' -TimeoutSeconds $TimeoutSeconds -Optional)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $seen = '<none>'
    while ($true) {
        try {
            $focused = [System.Windows.Automation.AutomationElement]::FocusedElement
            $current = $focused.Current
            $seen = "'$($current.AutomationId)' (class '$($current.ClassName)', name '$($current.Name)')"
            if ($current.ClassName -ceq 'CalendarDayButton') { return $focused }
        }
        catch [System.Windows.Automation.ElementNotAvailableException] { }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 100
    }
    throw "keyboard focus is on $seen, expected a calendar day"
}

function Set-ElementFocus {
    # Moves the keyboard focus to an element through UI Automation (no input is sent) and waits until it has it.
    param($Element)
    $Element.SetFocus()
    Wait-Focus -AutomationId $Element.Current.AutomationId
}

function Invoke-MouseDoubleClick {
    # One real double click on the centre of an element: two left clicks at one point within the system double-click time.
    param($Process, $Element)
    Assert-Foreground -Process $Process
    $point = Get-ScreenCenter -Element $Element
    Assert-PointInWindow -Process $Process -X $point.X -Y $point.Y
    Assert-PointReachable -Process $Process -X $point.X -Y $point.Y
    Move-Cursor -X $point.X -Y $point.Y
    Start-Sleep -Milliseconds 100
    Assert-Foreground -Process $Process
    foreach ($click in 1..2) {
        [NativeInput]::mouse_event([NativeInput]::MOUSEEVENTF_LEFTDOWN, 0, 0, 0, [UIntPtr]::Zero)
        Start-Sleep -Milliseconds 40
        [NativeInput]::mouse_event([NativeInput]::MOUSEEVENTF_LEFTUP, 0, 0, 0, [UIntPtr]::Zero)
        if ($click -eq 1) { Start-Sleep -Milliseconds 80 }
    }
    Start-Sleep -Milliseconds 300
}

function Open-CardByDoubleClick {
    # Opens the ITEM PAGE of the card with the Title by a real double click on the card body (BKLG-16).
    param($Process, [string]$Title)
    Wait-CardsStable -Process $Process
    Invoke-MouseDoubleClick -Process $Process -Element (Get-CardElement -Process $Process -Title $Title)
    [void](Find-ByAutomationId -Process $Process -AutomationId 'Page.Item')
    Wait-Gone -Process $Process -AutomationId 'Nav.Backlog'
    Start-Sleep -Milliseconds 500
}

# --- Scenarios of Phase 3 -----------------------------------------------------------

$Scenarios['ItemEdit'] = {
    param($Sandbox)
    Enable-DpiAwareness
    $passed = $false
    $process = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $process
        Set-Foreground -Process $process
        [void](Find-ByAutomationId -Process $process -AutomationId 'Backlog.EmptyState')

        # Ctrl+N, a Title, Enter: the ITEM PAGE opens with no field focused (D-11).
        Send-Keys -Process $process -Keys '^n'
        Wait-Focus -AutomationId 'Capture.Title'
        Send-Text -Process $process -Text 'Pay rent'
        Send-Keys -Process $process -Keys '{ENTER}'
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Item')
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        Start-Sleep -Milliseconds 500
        Assert-FocusNot -AutomationId 'ItemPage.Title'
        Assert-FocusNot -AutomationId 'ItemPage.Description'

        # Ctrl+T selects the Title; typing replaces it and the draft becomes savable (Save is disabled while nothing changed).
        Send-Keys -Process $process -Keys '^t'
        Wait-Focus -AutomationId 'ItemPage.Title'
        Send-Text -Process $process -Text 'Pay the rent'
        Wait-Enabled -Process $process -AutomationId 'ItemPage.Save' -Enabled $true

        # A blank Title is accepted in the draft: the pill says why, and Save is disabled (D-01).
        Send-Keys -Process $process -Keys '^a{DEL}'
        Wait-Shown -Process $process -AutomationId 'ItemPage.TitleRequired'
        Wait-Enabled -Process $process -AutomationId 'ItemPage.Save' -Enabled $false
        Send-Text -Process $process -Text 'Pay the rent'
        Wait-Gone -Process $process -AutomationId 'ItemPage.TitleRequired'
        Wait-Enabled -Process $process -AutomationId 'ItemPage.Save' -Enabled $true

        # Ctrl+S saves (D-13: Save empties the page history, so Undo has nothing).
        Send-Keys -Process $process -Keys '^s'
        Wait-Enabled -Process $process -AutomationId 'ItemPage.Save' -Enabled $false
        Wait-HelpText -Process $process -AutomationId 'History.Undo' -Expected 'Nothing to undo'

        # Esc with no unsaved changes closes the page at once: the card carries the saved Title.
        Send-Keys -Process $process -Keys '{ESC}'
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Backlog')
        Wait-CardTitles -Process $process -Expected @('Pay the rent')

        # Reopen the card with a real double click on its body.
        Open-CardByDoubleClick -Process $process -Title 'Pay the rent'
        Assert-FocusNot -AutomationId 'ItemPage.Title'
        Wait-Enabled -Process $process -AutomationId 'ItemPage.Save' -Enabled $false

        # Priority with the keyboard (ITEM-07, D-07): Enter opens the popup with the focus on its first choice, Down moves to
        # High, Enter chooses it and the popup closes.
        Set-ElementFocus (Find-ByAutomationId -Process $process -AutomationId 'ItemPage.Priority')
        Send-Keys -Process $process -Keys '{ENTER}'
        [void](Find-InProcess -Process $process -AutomationId 'ItemPage.Priority.Highest')
        Wait-Focus -AutomationId 'ItemPage.Priority.Highest'
        Send-Keys -Process $process -Keys '{DOWN}'
        Wait-Focus -AutomationId 'ItemPage.Priority.High'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-AbsentInProcess -Process $process -AutomationId 'ItemPage.Priority.Highest'
        [void](Wait-ItemStatus -Process $process -AutomationId 'ItemPage.Priority' -Pattern 'High')
        # Esc inside a reopened popup closes only the popup: the page stays and no unsaved-changes dialog opens (research Pitfall 6).
        Wait-Focus -AutomationId 'ItemPage.Priority'
        Send-Keys -Process $process -Keys '{ENTER}'
        [void](Find-InProcess -Process $process -AutomationId 'ItemPage.Priority.Highest')
        Send-Keys -Process $process -Keys '{ESC}'
        Wait-AbsentInProcess -Process $process -AutomationId 'ItemPage.Priority.Highest'
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Item')
        Assert-StaysAbsent -Process $process -AutomationId 'UnsavedDialog.Heading' -Seconds 1
        [void](Wait-ItemStatus -Process $process -AutomationId 'ItemPage.Priority' -Pattern 'High')

        # Deadline with one real mouse click on a day of the popup calendar (ITEM-08, Pitfall 4).
        Invoke-MouseClick -Process $process -Element (Find-ByAutomationId -Process $process -AutomationId 'ItemPage.Deadline')
        $day = Wait-FocusOnDay -Process $process
        Invoke-MouseClick -Process $process -Element $day
        try { Wait-AbsentInProcess -Process $process -AutomationId 'DateSelector.Calendar' }
        catch { throw "one real mouse click on the calendar day did not choose it and close the popup ($($_.Exception.Message))" }
        [void](Wait-ItemStatus -Process $process -AutomationId 'ItemPage.Deadline' -Pattern '?*')
        # The mouse capture of the calendar is released with the popup: the next real click elsewhere takes effect at once.
        Invoke-MouseClick -Process $process -Element (Find-ByAutomationId -Process $process -AutomationId 'ItemPage.Title')
        Wait-Focus -AutomationId 'ItemPage.Title' -TimeoutSeconds 2

        # Reminder (ITEM-09): the editor opens on the draft; a real click on today, the interval 7, one real click on Set reminder.
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'ItemPage.Reminder')
        $heading = (Find-ByAutomationId -Process $process -AutomationId 'ReminderDialog.Heading').Current.Name
        if ($heading -cne 'Reminder') { throw "the Reminder editor heading is '$heading', expected 'Reminder'" }
        Start-Sleep -Milliseconds 500
        $reminderDay = Wait-FocusOnDay -Process $process
        Invoke-MouseClick -Process $process -Element $reminderDay
        Set-ElementText (Find-ByAutomationId -Process $process -AutomationId 'ReminderDialog.Interval') '7'
        Wait-Enabled -Process $process -AutomationId 'ReminderDialog.Confirm' -Enabled $true
        Invoke-MouseClick -Process $process -Element (Find-ByAutomationId -Process $process -AutomationId 'ReminderDialog.Confirm')
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        [void](Wait-ItemStatus -Process $process -AutomationId 'ItemPage.Reminder' -Pattern '*, every 7 days')
        Wait-Shown -Process $process -AutomationId 'ItemPage.Reminder.Clear'

        # Undo routing (ITEM-21, D-04). In the Title, Ctrl+Z is the field's own undo and never the page history.
        $titleBox = Find-ByAutomationId -Process $process -AutomationId 'ItemPage.Title'
        Set-ElementFocus $titleBox
        Send-Keys -Process $process -Keys '{END}'
        Send-Text -Process $process -Text '!'
        $typed = $titleBox.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value
        if (-not $typed.EndsWith('!')) { throw "the Title reads '$typed' after typing '!', expected it to end with '!'" }
        Send-Keys -Process $process -Keys '^z'
        $deadline = (Get-Date).AddSeconds(5)
        while ($titleBox.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value.EndsWith('!')) {
            if ((Get-Date) -ge $deadline) { throw 'Ctrl+Z in the Title did not undo the typing in the field' }
            Start-Sleep -Milliseconds 100
        }
        Wait-HelpText -Process $process -AutomationId 'History.Undo' -Expected 'Undo: Set reminder'
        Wait-Shown -Process $process -AutomationId 'ItemPage.Reminder.Clear'
        # Outside a text field, Ctrl+Z is the page history: the last page step ("Set reminder") is undone.
        Set-ElementFocus (Find-ByAutomationId -Process $process -AutomationId 'ItemPage.Close')
        Send-Keys -Process $process -Keys '^z'
        Wait-Gone -Process $process -AutomationId 'ItemPage.Reminder.Clear'
        Assert-StaysAbsent -Process $process -AutomationId 'Dialog.Overlay' -Seconds 1

        # Close flow (ITEM-20, D-05): Esc with changes asks first, with Save focused; Esc cancels; the draft is kept.
        Send-Keys -Process $process -Keys '{ESC}'
        $dialogHeading = (Find-ByAutomationId -Process $process -AutomationId 'UnsavedDialog.Heading').Current.Name
        if ($dialogHeading -cne 'Unsaved changes') { throw "the dialog heading is '$dialogHeading', expected 'Unsaved changes'" }
        Wait-Focus -AutomationId 'UnsavedDialog.Save'
        Send-Keys -Process $process -Keys '{ESC}'
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Item')
        [void](Wait-ItemStatus -Process $process -AutomationId 'ItemPage.Priority' -Pattern 'High')
        # Esc then Discard returns to the BACKLOG with the persisted Title.
        Send-Keys -Process $process -Keys '{ESC}'
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'UnsavedDialog.Discard')
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Backlog')
        Wait-CardTitles -Process $process -Expected @('Pay the rent')

        # Reopen, edit the Title, Esc then Save: back on the BACKLOG with the updated card.
        Open-CardByDoubleClick -Process $process -Title 'Pay the rent'
        Send-Keys -Process $process -Keys '^t'
        Wait-Focus -AutomationId 'ItemPage.Title'
        Send-Text -Process $process -Text 'Pay all rents'
        Send-Keys -Process $process -Keys '{ESC}'
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'UnsavedDialog.Save')
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Backlog')
        Wait-CardTitles -Process $process -Expected @('Pay all rents')

        # Window close with a dirty page (D-08): the unsaved-changes dialog appears and the process keeps running; Discard exits.
        Open-CardByDoubleClick -Process $process -Title 'Pay all rents'
        Send-Keys -Process $process -Keys '^t'
        Wait-Focus -AutomationId 'ItemPage.Title'
        Send-Text -Process $process -Text 'Unsaved'
        [void]$process.CloseMainWindow()
        [void](Find-ByAutomationId -Process $process -AutomationId 'UnsavedDialog.Heading')
        if ($process.WaitForExit(2000)) { throw 'the process exited on a window close with unsaved changes, expected the dialog to keep it running' }
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'UnsavedDialog.Discard')
        if (-not $process.WaitForExit(15000)) { throw 'the process did not exit within 15 seconds of Discard' }
        if ($process.ExitCode -ne 0) { throw "process exit code was $($process.ExitCode), expected 0" }

        # Discard wrote nothing: the same store shows the saved Title after a restart.
        $process = Start-Todo2026 -Sandbox $Sandbox
        Wait-MainWindow -Process $process
        Wait-CardTitles -Process $process -Expected @('Pay all rents')
        $passed = $true
    }
    finally {
        if ($passed) {
            Stop-Todo2026 -Process $process
        }
        elseif (-not $process.HasExited) {
            # A failed step may leave a dirty page that would hold the window open: end the process and keep the first error.
            $process.Kill()
            [void]$process.WaitForExit(5000)
        }
    }
}

# --- Phase 4 helpers: TAGs and the filter ------------------------------------------

function Add-MatchingDescendants {
    # Depth-first, pre-order walk with the raw-view tree walker that collects the elements with the id. FindAll is not used:
    # after a badge is inserted into a list, FindAll (Descendants or Children) returns no children for some of the item
    # containers (here: 0, while the walker finds all 3), so a search by id misses the badges that were already there. The
    # walker reads the live tree, as a screen reader does (a finding, see the 04-10 SUMMARY).
    param($Element, [string]$AutomationId, $Into, [int]$Depth = 0)
    if ($Depth -gt 40) { return }
    $walker = [System.Windows.Automation.TreeWalker]::RawViewWalker
    $child = $walker.GetFirstChild($Element)
    while ($null -ne $child) {
        if ($child.Current.AutomationId -ceq $AutomationId) { $Into.Add($child) }
        Add-MatchingDescendants -Element $child -AutomationId $AutomationId -Into $Into -Depth ($Depth + 1)
        $child = $walker.GetNextSibling($child)
    }
}
function Get-ElementsInTreeOrder {
    # All elements with the id under the main window in UI Automation tree (document) order. Elements that share a row (the
    # badges of a wrapping list, the swatches of a palette) have the same Top, so a sort by position cannot order them.
    param($Process, [string]$AutomationId)
    $root = [System.Windows.Automation.AutomationElement]::FromHandle($Process.MainWindowHandle)
    $list = New-Object System.Collections.Generic.List[object]
    Add-MatchingDescendants -Element $root -AutomationId $AutomationId -Into $list
    return , $list.ToArray()
}
function Get-TagNames {
    # The Names of all elements with the id inside the main window, in tree order (badges, in the order they are listed).
    param($Process, [string]$AutomationId)
    $names = New-Object System.Collections.Generic.List[string]
    foreach ($element in (Get-ElementsInTreeOrder -Process $Process -AutomationId $AutomationId)) {
        $names.Add([string]$element.Current.Name)
    }
    return , @($names)
}

function Wait-TagNames {
    # Polls until the elements with the id read exactly as expected, in tree order; the failure names expected and seen.
    param($Process, [string]$AutomationId, [string[]]$Expected, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $seen = '<none>'
    while ($true) {
        try {
            $names = Get-TagNames -Process $Process -AutomationId $AutomationId
            $seen = '[' + ($names -join ', ') + ']'
            if (($names -join "`n") -ceq ($Expected -join "`n")) { return }
        }
        catch [System.Windows.Automation.ElementNotAvailableException] { }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 100
    }
    throw "the '$AutomationId' elements read $seen, expected [$($Expected -join ', ')]"
}

function Find-ByIdAndName {
    # The element with the id whose Name is exactly the text (the Edit and Delete buttons of a badge carry the TAG in their Name).
    param($Process, [string]$AutomationId, [string]$Name, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ($true) {
        try {
            foreach ($element in (Get-ElementsInTreeOrder -Process $Process -AutomationId $AutomationId)) {
                if ($element.Current.Name -ceq $Name) { return $element }
            }
        }
        catch [System.Windows.Automation.ElementNotAvailableException] { }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 100
    }
    throw "no '$AutomationId' named '$Name' within $TimeoutSeconds seconds"
}

function Wait-NameText {
    # Polls the Name (the text) of an element until it equals the text, or with -Contains until it contains it.
    param($Process, [string]$AutomationId, [string]$Text, [switch]$Contains, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $seen = '<none>'
    while ($true) {
        try {
            $seen = [string](Find-ByAutomationId -Process $Process -AutomationId $AutomationId -TimeoutSeconds 2).Current.Name
            if ($Contains) { if ($seen.Contains($Text)) { return $seen } }
            elseif ($seen -ceq $Text) { return $seen }
        }
        catch [System.Windows.Automation.ElementNotAvailableException] { }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 100
    }
    $relation = if ($Contains) { 'to contain' } else { 'to read' }
    throw "the text of '$AutomationId' is '$seen', expected it $relation '$Text'"
}

function Wait-ElementValue {
    # Polls the value of a text field (ValuePattern) until it equals the text; the failure names what it holds.
    param($Process, [string]$AutomationId, [string]$Expected, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $seen = '<none>'
    while ($true) {
        try {
            $element = Find-ByAutomationId -Process $Process -AutomationId $AutomationId -TimeoutSeconds 2
            $seen = [string]$element.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value
            if ($seen -ceq $Expected) { return }
        }
        catch [System.Windows.Automation.ElementNotAvailableException] { }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 100
    }
    throw "'$AutomationId' holds '$seen', expected '$Expected'"
}

function Wait-TagStatus {
    # Polls the ItemStatus (the TAG color, #RRGGBB) of the badge with the Name until it matches the pattern; returns it.
    param($Process, [string]$AutomationId, [string]$Name, [string]$Pattern, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $seen = '<none>'
    while ($true) {
        try {
            $seen = Get-ItemStatus (Find-ByIdAndName -Process $Process -AutomationId $AutomationId -Name $Name -TimeoutSeconds 2)
            if ($seen -clike $Pattern) { return $seen }
        }
        catch [System.Windows.Automation.ElementNotAvailableException] { }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 100
    }
    throw "the status of the '$AutomationId' badge '$Name' is '$seen', expected it to match '$Pattern'"
}

function Open-PageByKeys {
    # Ctrl+1 / Ctrl+2 / Ctrl+3 (the keys are passed in): sends them and waits for the page, then for the page change to settle.
    param($Process, [string]$Keys, [string]$PageId)
    Send-Keys -Process $Process -Keys $Keys
    [void](Find-ByAutomationId -Process $Process -AutomationId $PageId)
    Start-Sleep -Milliseconds 400
}

function Add-TagsViaTagBar {
    # Focuses the tag entry of the open ITEM PAGE, types each name as '#name' plus a space (the real keys), and waits for its badge.
    param($Process, [string[]]$Names)
    Set-ElementFocus (Find-ByAutomationId -Process $Process -AutomationId 'ItemPage.TagEntry')
    $expected = New-Object System.Collections.Generic.List[string]
    foreach ($name in $Names) {
        Send-Text -Process $Process -Text "#$name "
        $expected.Add($name)
        Wait-TagNames -Process $Process -AutomationId 'ItemPage.TagBadge' -Expected @($expected)
    }
}

function New-ItemViaKeys {
    # Ctrl+N from the BACKLOG, a Title (and a Description reached with Tab), Enter in the Title: the new ITEM PAGE is open.
    param($Process, [string]$Title, [string]$Description = '')
    Send-Keys -Process $Process -Keys '^n'
    Wait-Focus -AutomationId 'Capture.Title'
    Send-Text -Process $Process -Text $Title
    if ($Description -ne '') {
        Send-Keys -Process $Process -Keys '{TAB}'
        Wait-Focus -AutomationId 'Capture.Description'
        Send-Text -Process $Process -Text $Description
        Send-Keys -Process $Process -Keys '+{TAB}'
        Wait-Focus -AutomationId 'Capture.Title'
    }
    Send-Keys -Process $Process -Keys '{ENTER}'
    [void](Find-ByAutomationId -Process $Process -AutomationId 'Page.Item')
    Wait-Gone -Process $Process -AutomationId 'Dialog.Overlay'
    Start-Sleep -Milliseconds 500
}

function Save-AndCloseItemPage {
    # Ctrl+S (Save is disabled again once it ran), then Esc: back on the BACKLOG.
    param($Process)
    Send-Keys -Process $Process -Keys '^s'
    Wait-Enabled -Process $Process -AutomationId 'ItemPage.Save' -Enabled $false
    Send-Keys -Process $Process -Keys '{ESC}'
    [void](Find-ByAutomationId -Process $Process -AutomationId 'Page.Backlog')
    Wait-Gone -Process $Process -AutomationId 'Page.Item'
}

function Stop-ScenarioProcess {
    # The end of a scenario: a clean close on success; on a failure the process may hold a dialog open, so it is ended and the first error is kept.
    param($Process, [bool]$Passed)
    if ($Passed) {
        Stop-Todo2026 -Process $Process
    }
    elseif (-not $Process.HasExited) {
        $Process.Kill()
        [void]$Process.WaitForExit(5000)
    }
}

# --- Scenarios of Phase 4 -----------------------------------------------------------

$Scenarios['SettingsTags'] = {
    param($Sandbox)
    Enable-DpiAwareness
    $passed = $false
    $process = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $process
        Set-Foreground -Process $process
        [void](Find-ByAutomationId -Process $process -AutomationId 'Backlog.EmptyState')

        # Ctrl+3: the SETTINGS PAGE shows the empty TAG list (SETT-01).
        Open-PageByKeys -Process $process -Keys '^3' -PageId 'Page.Settings'
        Wait-Shown -Process $process -AutomationId 'Settings.TagsEmpty'

        # Ctrl+N opens the TAG dialog on this page (SETT-05): the name field has the focus; "work" with the second swatch.
        Send-Keys -Process $process -Keys '^n'
        [void](Wait-NameText -Process $process -AutomationId 'TagDialog.Heading' -Text 'New TAG')
        Wait-Focus -AutomationId 'TagDialog.Name'
        Send-Text -Process $process -Text 'work'
        $swatches = Get-ElementsInTreeOrder -Process $process -AutomationId 'TagDialog.Swatch'
        if ($swatches.Count -lt 3) { throw "the TAG dialog lists $($swatches.Count) swatches, expected at least 3" }
        Select-Element $swatches[1]
        # Choosing a swatch gives the swatch the keyboard focus, and Enter confirms only in the name and color fields: Tab moves on to
        # the color field, whose Enter confirms.
        Send-Keys -Process $process -Keys '{TAB}'
        Wait-Focus -AutomationId 'TagDialog.Hex'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        Wait-Gone -Process $process -AutomationId 'Settings.TagsEmpty'
        Wait-TagNames -Process $process -AutomationId 'Settings.TagName' -Expected @('work')
        $workColor = Wait-TagStatus -Process $process -AutomationId 'Settings.TagName' -Name 'work' -Pattern '#*'

        # The New TAG button does the same; the names are listed alphabetically, ignoring case (UI-05: each badge carries its color).
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'Settings.NewTag')
        [void](Wait-NameText -Process $process -AutomationId 'TagDialog.Heading' -Text 'New TAG')
        Wait-Focus -AutomationId 'TagDialog.Name'
        Send-Text -Process $process -Text 'Home'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        Wait-TagNames -Process $process -AutomationId 'Settings.TagName' -Expected @('Home', 'work')
        [void](Wait-TagStatus -Process $process -AutomationId 'Settings.TagName' -Name 'Home' -Pattern '#*')

        # A name with a space cannot be confirmed; Esc leaves the list as it was.
        Send-Keys -Process $process -Keys '^n'
        Wait-Focus -AutomationId 'TagDialog.Name'
        Send-Text -Process $process -Text 'a b'
        [void](Wait-NameText -Process $process -AutomationId 'TagDialog.Message' -Text 'Spaces are not allowed.')
        Wait-Enabled -Process $process -AutomationId 'TagDialog.Confirm' -Enabled $false
        Send-Keys -Process $process -Keys '{ESC}'
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        Wait-TagNames -Process $process -AutomationId 'Settings.TagName' -Expected @('Home', 'work')

        # An existing name (any case) only recolors it: the message says so, and no second badge appears.
        Send-Keys -Process $process -Keys '^n'
        Wait-Focus -AutomationId 'TagDialog.Name'
        Send-Text -Process $process -Text 'WORK'
        $swatches = Get-ElementsInTreeOrder -Process $process -AutomationId 'TagDialog.Swatch'
        Select-Element $swatches[2]
        [void](Wait-NameText -Process $process -AutomationId 'TagDialog.Message' -Text 'color will change' -Contains)
        Send-Keys -Process $process -Keys '{TAB}'
        Wait-Focus -AutomationId 'TagDialog.Hex'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        Wait-TagNames -Process $process -AutomationId 'Settings.TagName' -Expected @('Home', 'work')
        $recolored = Wait-TagStatus -Process $process -AutomationId 'Settings.TagName' -Name 'work' -Pattern '#*'
        if ($recolored -ceq $workColor) { throw "recoloring 'work' left its color at $workColor, expected a different one" }

        # A carrier ITEM: "Pay rent" with the TAG work, saved; its card shows the badge.
        Open-PageByKeys -Process $process -Keys '^1' -PageId 'Page.Backlog'
        New-ItemViaKeys -Process $process -Title 'Pay rent'
        Add-TagsViaTagBar -Process $process -Names @('work')
        Save-AndCloseItemPage -Process $process
        Wait-TagNames -Process $process -AutomationId 'Card.TagBadge' -Expected @('work')
        [void](Wait-TagStatus -Process $process -AutomationId 'Card.TagBadge' -Name 'work' -Pattern '#*')

        # Rename with the pencil (SETT-06): the list and the card show the new name; Ctrl+Z and Ctrl+Y undo and redo it, no question asked.
        Open-PageByKeys -Process $process -Keys '^3' -PageId 'Page.Settings'
        Invoke-Element (Find-ByIdAndName -Process $process -AutomationId 'Settings.EditTag' -Name "Edit TAG 'work'")
        [void](Wait-NameText -Process $process -AutomationId 'TagDialog.Heading' -Text 'Edit TAG')
        Wait-Focus -AutomationId 'TagDialog.Name'
        Send-Keys -Process $process -Keys '^a'
        Send-Text -Process $process -Text 'job'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        Wait-TagNames -Process $process -AutomationId 'Settings.TagName' -Expected @('Home', 'job')
        Open-PageByKeys -Process $process -Keys '^1' -PageId 'Page.Backlog'
        Wait-TagNames -Process $process -AutomationId 'Card.TagBadge' -Expected @('job')
        Open-PageByKeys -Process $process -Keys '^3' -PageId 'Page.Settings'
        Send-Keys -Process $process -Keys '^z'
        Assert-StaysAbsent -Process $process -AutomationId 'Dialog.Overlay' -Seconds 1
        Wait-TagNames -Process $process -AutomationId 'Settings.TagName' -Expected @('Home', 'work')
        Send-Keys -Process $process -Keys '^y'
        Assert-StaysAbsent -Process $process -AutomationId 'Dialog.Overlay' -Seconds 1
        Wait-TagNames -Process $process -AutomationId 'Settings.TagName' -Expected @('Home', 'job')

        # Delete of a TAG that an ITEM carries asks first (SETT-07); Cancel keeps it, Delete removes it from the list and the card.
        Invoke-Element (Find-ByIdAndName -Process $process -AutomationId 'Settings.DeleteTag' -Name "Delete TAG 'job'")
        [void](Wait-NameText -Process $process -AutomationId 'ConfirmDialog.Heading' -Text 'Delete TAG?')
        [void](Wait-NameText -Process $process -AutomationId 'ConfirmDialog.Message' -Text '1 ITEM' -Contains)
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'ConfirmDialog.Cancel')
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        Wait-TagNames -Process $process -AutomationId 'Settings.TagName' -Expected @('Home', 'job')
        Invoke-Element (Find-ByIdAndName -Process $process -AutomationId 'Settings.DeleteTag' -Name "Delete TAG 'job'")
        [void](Wait-NameText -Process $process -AutomationId 'ConfirmDialog.Heading' -Text 'Delete TAG?')
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'ConfirmDialog.Confirm')
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        Wait-TagNames -Process $process -AutomationId 'Settings.TagName' -Expected @('Home')
        Open-PageByKeys -Process $process -Keys '^1' -PageId 'Page.Backlog'
        Wait-TagNames -Process $process -AutomationId 'Card.TagBadge' -Expected @()

        # Undo of the delete restores it at once, on the list and on the card; Redo of the delete asks first, and Cancel keeps the TAG.
        Open-PageByKeys -Process $process -Keys '^3' -PageId 'Page.Settings'
        Send-Keys -Process $process -Keys '^z'
        Assert-StaysAbsent -Process $process -AutomationId 'Dialog.Overlay' -Seconds 1
        Wait-TagNames -Process $process -AutomationId 'Settings.TagName' -Expected @('Home', 'job')
        Open-PageByKeys -Process $process -Keys '^1' -PageId 'Page.Backlog'
        Wait-TagNames -Process $process -AutomationId 'Card.TagBadge' -Expected @('job')
        Open-PageByKeys -Process $process -Keys '^3' -PageId 'Page.Settings'
        Send-Keys -Process $process -Keys '^y'
        [void](Wait-NameText -Process $process -AutomationId 'ConfirmDialog.Message' -Text "The TAG 'job' will be removed." -Contains)
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'ConfirmDialog.Cancel')
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        Wait-TagNames -Process $process -AutomationId 'Settings.TagName' -Expected @('Home', 'job')

        # Undo of a creation asks first; Cancel keeps the TAG.
        Send-Keys -Process $process -Keys '^n'
        Wait-Focus -AutomationId 'TagDialog.Name'
        Send-Text -Process $process -Text 'temp'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        Wait-TagNames -Process $process -AutomationId 'Settings.TagName' -Expected @('Home', 'job', 'temp')
        Send-Keys -Process $process -Keys '^z'
        [void](Wait-NameText -Process $process -AutomationId 'ConfirmDialog.Message' -Text "The TAG 'temp' will be removed." -Contains)
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'ConfirmDialog.Cancel')
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        Wait-TagNames -Process $process -AutomationId 'Settings.TagName' -Expected @('Home', 'job', 'temp')

        # The TAGs survive a restart on the same store (SETT-01).
        $process = Restart-Todo2026 -Process $process -Sandbox $Sandbox
        Set-Foreground -Process $process
        Open-PageByKeys -Process $process -Keys '^3' -PageId 'Page.Settings'
        Wait-TagNames -Process $process -AutomationId 'Settings.TagName' -Expected @('Home', 'job', 'temp')
        $passed = $true
    }
    finally {
        Stop-ScenarioProcess -Process $process -Passed $passed
    }
}

function Get-ShownCount {
    # How many elements with the id are on screen under the main window (a Collapsed or Hidden element does not count).
    param($Process, [string]$AutomationId)
    $shown = 0
    foreach ($element in (Get-ElementsInTreeOrder -Process $Process -AutomationId $AutomationId)) {
        try {
            if (-not $element.Current.IsOffscreen) { $shown++ }
        }
        catch [System.Windows.Automation.ElementNotAvailableException] { }
    }
    return $shown
}

function Wait-ShownCount {
    # Polls until exactly Count elements with the id are on screen; the failure names the count it saw.
    param($Process, [string]$AutomationId, [int]$Count, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $seen = -1
    while ($true) {
        $seen = Get-ShownCount -Process $Process -AutomationId $AutomationId
        if ($seen -eq $Count) { return }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 100
    }
    throw "$seen '$AutomationId' elements are shown, expected $Count"
}

function Get-NamesInProcess {
    # The Names of the elements with the id in every top-level window of the app, in tree order (a popup is under the main window or a window of its own).
    param($Process, [string]$AutomationId)
    $names = New-Object System.Collections.Generic.List[string]
    $processCondition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::ProcessIdProperty, $Process.Id)
    $windows = [System.Windows.Automation.AutomationElement]::RootElement.FindAll(
        [System.Windows.Automation.TreeScope]::Children, $processCondition)
    foreach ($window in $windows) {
        $found = New-Object System.Collections.Generic.List[object]
        Add-MatchingDescendants -Element $window -AutomationId $AutomationId -Into $found
        foreach ($element in $found) { $names.Add([string]$element.Current.Name) }
    }
    return , @($names)
}

function Wait-NamesInProcess {
    # Polls until the popup elements with the id carry exactly the expected names (in any order); the failure names both.
    param($Process, [string]$AutomationId, [string[]]$Expected, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $seen = '<none>'
    $want = (@($Expected) | Sort-Object) -join "`n"
    while ($true) {
        try {
            $names = Get-NamesInProcess -Process $Process -AutomationId $AutomationId
            $seen = '[' + ($names -join ', ') + ']'
            if ((((@($names) | Sort-Object) -join "`n")) -ceq $want) { return }
        }
        catch [System.Windows.Automation.ElementNotAvailableException] { }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 100
    }
    throw "the popup '$AutomationId' elements read $seen, expected [$($Expected -join ', ')]"
}

function Wait-FilterField {
    # Polls the Backlog.Filter field until it holds the text exactly (a trailing space counts).
    param($Process, [string]$Expected)
    Wait-ElementValue -Process $Process -AutomationId 'Backlog.Filter' -Expected $Expected
}

function Assert-FilterGating {
    # While filtered "Default order" is disabled and no grip is shown; unfiltered it is enabled and every card shows its grip.
    param($Process, [bool]$Filtered, [int]$Cards)
    Wait-Enabled -Process $Process -AutomationId 'Backlog.DefaultOrder' -Enabled (-not $Filtered)
    $grips = if ($Filtered) { 0 } else { $Cards }
    Wait-ShownCount -Process $Process -AutomationId 'Card.Grip' -Count $grips
}

$Scenarios['Filter'] = {
    param($Sandbox)
    Enable-DpiAwareness
    $passed = $false
    $process = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $process
        Set-Foreground -Process $process
        [void](Find-ByAutomationId -Process $process -AutomationId 'Backlog.EmptyState')

        # The data, built through the UI with the real keyboard: three ITEMs with TAGs, one with a Description, one with Contents.
        New-ItemViaKeys -Process $process -Title 'Pay rent'
        Add-TagsViaTagBar -Process $process -Names @('home')
        Save-AndCloseItemPage -Process $process
        New-ItemViaKeys -Process $process -Title 'Weekly report' -Description 'send numbers'
        Add-TagsViaTagBar -Process $process -Names @('work')
        Save-AndCloseItemPage -Process $process
        New-ItemViaKeys -Process $process -Title 'Groceries'
        Add-TagsViaTagBar -Process $process -Names @('home')
        Set-ElementFocus (Find-ByAutomationId -Process $process -AutomationId 'ItemPage.Contents')
        Send-Text -Process $process -Text 'buy milk and pay online'
        Save-AndCloseItemPage -Process $process
        $all = @('Groceries', 'Weekly report', 'Pay rent')
        Wait-CardTitles -Process $process -Expected $all
        Wait-TagNames -Process $process -AutomationId 'Card.TagBadge' -Expected @('home', 'work', 'home')
        foreach ($badge in (Get-ElementsInTreeOrder -Process $process -AutomationId 'Card.TagBadge')) {
            $status = Get-ItemStatus $badge
            if ($status -cnotlike '#*') { throw "the badge '$($badge.Current.Name)' reports the color '$status', expected one starting with #" }
        }
        Assert-FilterGating -Process $process -Filtered $false -Cards 3

        # A typo finds the ITEM (BKLG-11); the filter is applied with Enter; sorting is off while filtered; Esc restores everything.
        Set-ElementFocus (Find-ByAutomationId -Process $process -AutomationId 'Backlog.Filter')
        Send-Text -Process $process -Text 'rnet'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-CardTitles -Process $process -Expected @('Pay rent')
        Assert-FilterGating -Process $process -Filtered $true -Cards 1
        Send-Keys -Process $process -Keys '{ESC}'
        Wait-FilterField -Process $process -Expected ''
        Wait-CardTitles -Process $process -Expected $all
        Assert-FilterGating -Process $process -Filtered $false -Cards 3

        # A TAG alone keeps the persisted order of the ITEMs that carry it (BKLG-12).
        Send-Text -Process $process -Text '#home'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-CardTitles -Process $process -Expected @('Groceries', 'Pay rent')
        Send-Keys -Process $process -Keys '{ESC}'
        Wait-FilterField -Process $process -Expected ''
        Wait-CardTitles -Process $process -Expected $all

        # "#" opens the suggestion list; Down then Enter completes the token without filtering; "pay" after it filters, and the
        # Title match ranks above the Contents match (BKLG-13).
        Send-Text -Process $process -Text '#'
        Wait-NamesInProcess -Process $process -AutomationId 'TagSuggestions.Item' -Expected @('home', 'work')
        Send-Keys -Process $process -Keys '{DOWN}'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-FilterField -Process $process -Expected '#home '
        Assert-StaysAbsent -Process $process -AutomationId 'Backlog.NoMatches' -Seconds 1
        Wait-CardTitles -Process $process -Expected $all
        Send-Text -Process $process -Text 'pay'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-CardTitles -Process $process -Expected @('Pay rent', 'Groceries')

        # A query nothing matches shows "No matching items." and not the empty BACKLOG message (BKLG-14).
        Send-Keys -Process $process -Keys '^a'
        Send-Text -Process $process -Text 'zzzzqq'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-ShownCount -Process $process -AutomationId 'Backlog.NoMatches' -Count 1
        Wait-ShownCount -Process $process -AutomationId 'Backlog.EmptyState' -Count 0

        # Esc order (P4-02): the first Esc closes an open list and keeps the text, the next clears the field.
        Send-Keys -Process $process -Keys '^a'
        Send-Text -Process $process -Text '#w'
        Wait-NamesInProcess -Process $process -AutomationId 'TagSuggestions.Item' -Expected @('work')
        Send-Keys -Process $process -Keys '{ESC}'
        Wait-AbsentInProcess -Process $process -AutomationId 'TagSuggestions.Item'
        Wait-FilterField -Process $process -Expected '#w'
        Send-Keys -Process $process -Keys '{ESC}'
        Wait-FilterField -Process $process -Expected ''
        Wait-CardTitles -Process $process -Expected $all
        Wait-ShownCount -Process $process -AutomationId 'Backlog.NoMatches' -Count 0

        # Leaving the page resets the filter (BKLG-15): filter, open the ITEM by a real double click, close it with Esc.
        Send-Text -Process $process -Text 'report'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-CardTitles -Process $process -Expected @('Weekly report')
        Open-CardByDoubleClick -Process $process -Title 'Weekly report'
        Send-Keys -Process $process -Keys '{ESC}'
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Backlog')
        Wait-Gone -Process $process -AutomationId 'Page.Item'
        Wait-FilterField -Process $process -Expected ''
        Wait-CardTitles -Process $process -Expected $all
        $passed = $true
    }
    finally {
        Stop-ScenarioProcess -Process $process -Passed $passed
    }
}

function Wait-NameInProcess {
    # Polls until a popup element with the id carries the name (other names may be listed too); the failure names what is listed.
    param($Process, [string]$AutomationId, [string]$Name, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $seen = '<none>'
    while ($true) {
        try {
            $names = Get-NamesInProcess -Process $Process -AutomationId $AutomationId
            $seen = '[' + ($names -join ', ') + ']'
            if (@($names) -ccontains $Name) { return }
        }
        catch [System.Windows.Automation.ElementNotAvailableException] { }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 100
    }
    throw "the popup '$AutomationId' elements read $seen, expected one named '$Name'"
}

function Get-BadgeBox {
    # The on-screen rectangle of the badge with the TAG name: the rectangle of the badge's list item (its parent in the UI Automation
    # tree). After the badges of a list were rebuilt, the name and the "x" of an earlier badge can still report no rectangle (a stale
    # child peer, see the 04-10 and 04-11 SUMMARY), while the list item itself is current.
    param($Process, [string]$Name, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $seen = '<none>'
    while ($true) {
        try {
            $badge = Find-ByIdAndName -Process $Process -AutomationId 'ItemPage.TagBadge' -Name $Name -TimeoutSeconds 2
            $parent = [System.Windows.Automation.TreeWalker]::RawViewWalker.GetParent($badge)
            $rect = $parent.Current.BoundingRectangle
            $seen = "off=$($parent.Current.IsOffscreen) rect=$rect"
            if (-not $parent.Current.IsOffscreen -and -not $rect.IsEmpty) { return $rect }
        }
        catch [System.Windows.Automation.ElementNotAvailableException] { }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 100
    }
    throw "the badge '$Name' is not on screen after $TimeoutSeconds seconds ($seen)"
}

function Get-BadgePoint {
    # A screen point on a badge, Fraction of the way across its box (0.3: on the TAG name, before the "x"; 0.15: left of the midpoint,
    # where a drop puts the dragged badge before this one), on the middle of its row.
    param($Process, [string]$Name, [double]$Fraction)
    $box = Get-BadgeBox -Process $Process -Name $Name
    return [pscustomobject]@{
        X = [int]($box.Left + $box.Width * $Fraction)
        Y = [int]($box.Top + $box.Height / 2)
    }
}

$Scenarios['Tags'] = {
    param($Sandbox)
    Enable-DpiAwareness
    $passed = $false
    $process = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $process
        Set-Foreground -Process $process
        [void](Find-ByAutomationId -Process $process -AutomationId 'Backlog.EmptyState')

        # A new ITEM; Ctrl+T, Down, Down reaches the tag entry (ITEM-23): Title, Description, tag entry.
        New-ItemViaKeys -Process $process -Title 'Plan trip'
        Send-Keys -Process $process -Keys '^t'
        Wait-Focus -AutomationId 'ItemPage.Title'
        Send-Keys -Process $process -Keys '{DOWN}'
        Wait-Focus -AutomationId 'ItemPage.Description'
        Send-Keys -Process $process -Keys '{DOWN}'
        Wait-Focus -AutomationId 'ItemPage.TagEntry'

        # "#travel" and Space add the TAG (ITEM-03; the badge carries the TAG color); "visa" and Tab add another and the entry keeps the focus.
        Send-Text -Process $process -Text '#travel'
        Send-Keys -Process $process -Keys ' '
        Wait-TagNames -Process $process -AutomationId 'ItemPage.TagBadge' -Expected @('travel')
        [void](Wait-TagStatus -Process $process -AutomationId 'ItemPage.TagBadge' -Name 'travel' -Pattern '#*')
        Send-Text -Process $process -Text 'visa'
        Send-Keys -Process $process -Keys '{TAB}'
        Wait-TagNames -Process $process -AutomationId 'ItemPage.TagBadge' -Expected @('travel', 'visa')
        Wait-Focus -AutomationId 'ItemPage.TagEntry'
        Wait-ElementValue -Process $process -AutomationId 'ItemPage.TagEntry' -Expected ''

        # The same name in another case is not a second TAG: Enter ends the name, nothing is added.
        Send-Text -Process $process -Text '#TRAVEL'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-ElementValue -Process $process -AutomationId 'ItemPage.TagEntry' -Expected ''
        Wait-TagNames -Process $process -AutomationId 'ItemPage.TagBadge' -Expected @('travel', 'visa')
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Item')

        # "#tr" lists "travel"; Down then Enter completes it: the TAG is already there, so still two badges, and the entry is empty (P4-06).
        Send-Text -Process $process -Text '#tr'
        Wait-NameInProcess -Process $process -AutomationId 'TagSuggestions.Item' -Name 'travel'
        Send-Keys -Process $process -Keys '{DOWN}'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-ElementValue -Process $process -AutomationId 'ItemPage.TagEntry' -Expected ''
        Wait-TagNames -Process $process -AutomationId 'ItemPage.TagBadge' -Expected @('travel', 'visa')
        Wait-AbsentInProcess -Process $process -AutomationId 'TagSuggestions.Item'

        # Esc order (P4-02): with no TAG starting with "bo" no list opens, so the first Esc cancels the entry; with "#tr" the first Esc
        # closes the list and keeps the text, the second cancels the entry. The page stays open and asks nothing (ITEM-03).
        Send-Text -Process $process -Text '#bo'
        Wait-ElementValue -Process $process -AutomationId 'ItemPage.TagEntry' -Expected '#bo'
        Assert-StaysAbsent -Process $process -AutomationId 'TagSuggestions.Item' -Seconds 1
        Send-Keys -Process $process -Keys '{ESC}'
        Wait-ElementValue -Process $process -AutomationId 'ItemPage.TagEntry' -Expected ''
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Item')
        Assert-StaysAbsent -Process $process -AutomationId 'UnsavedDialog.Heading' -Seconds 1
        Send-Text -Process $process -Text '#tr'
        Wait-NameInProcess -Process $process -AutomationId 'TagSuggestions.Item' -Name 'travel'
        Send-Keys -Process $process -Keys '{ESC}'
        Wait-AbsentInProcess -Process $process -AutomationId 'TagSuggestions.Item'
        Wait-ElementValue -Process $process -AutomationId 'ItemPage.TagEntry' -Expected '#tr'
        Send-Keys -Process $process -Keys '{ESC}'
        Wait-ElementValue -Process $process -AutomationId 'ItemPage.TagEntry' -Expected ''
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Item')
        Assert-StaysAbsent -Process $process -AutomationId 'UnsavedDialog.Heading' -Seconds 1
        Wait-TagNames -Process $process -AutomationId 'ItemPage.TagBadge' -Expected @('travel', 'visa')

        # The badge "x" removes "visa" (ITEM-04); outside a text field Ctrl+Z is the page history and brings it back.
        Invoke-Element (Find-ByIdAndName -Process $process -AutomationId 'ItemPage.RemoveTag' -Name "Remove tag 'visa'")
        Wait-TagNames -Process $process -AutomationId 'ItemPage.TagBadge' -Expected @('travel')
        Set-ElementFocus (Find-ByAutomationId -Process $process -AutomationId 'ItemPage.Close')
        Wait-HelpText -Process $process -AutomationId 'History.Undo' -Expected "Undo: Remove tag 'visa'"
        Send-Keys -Process $process -Keys '^z'
        Wait-TagNames -Process $process -AutomationId 'ItemPage.TagBadge' -Expected @('travel', 'visa')

        # A real-mouse drag puts "visa" before "travel" as one step (ITEM-05).
        $grab = Get-BadgePoint -Process $process -Name 'visa' -Fraction 0.3
        $drop = Get-BadgePoint -Process $process -Name 'travel' -Fraction 0.15
        Invoke-MouseDrag -Process $process -FromPoint $grab -ToX $drop.X -ToY $drop.Y
        Wait-TagNames -Process $process -AutomationId 'ItemPage.TagBadge' -Expected @('visa', 'travel')
        Wait-HelpText -Process $process -AutomationId 'History.Undo' -Expected "Undo: Move tag 'visa'"

        # An Esc in the middle of a second drag cancels it: the order stays, the page stays open and asks nothing.
        $grab = Get-BadgePoint -Process $process -Name 'travel' -Fraction 0.3
        $drop = Get-BadgePoint -Process $process -Name 'visa' -Fraction 0.15
        Invoke-MouseDrag -Process $process -FromPoint $grab -ToX $drop.X -ToY $drop.Y -WhileHeld {
            Send-Keys -Process $process -Keys '{ESC}'
        }
        Wait-TagNames -Process $process -AutomationId 'ItemPage.TagBadge' -Expected @('visa', 'travel')
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Item')
        Assert-StaysAbsent -Process $process -AutomationId 'UnsavedDialog.Heading' -Seconds 1
        Wait-HelpText -Process $process -AutomationId 'History.Undo' -Expected "Undo: Move tag 'visa'"

        # Up from the tag entry goes back to the Description.
        Set-ElementFocus (Find-ByAutomationId -Process $process -AutomationId 'ItemPage.TagEntry')
        Send-Keys -Process $process -Keys '{UP}'
        Wait-Focus -AutomationId 'ItemPage.Description'

        # Save and close: the card shows the badges in the new order, and the SETTINGS PAGE lists the TAGs the ITEM created.
        Save-AndCloseItemPage -Process $process
        Wait-TagNames -Process $process -AutomationId 'Card.TagBadge' -Expected @('visa', 'travel')
        Open-PageByKeys -Process $process -Keys '^3' -PageId 'Page.Settings'
        Wait-TagNames -Process $process -AutomationId 'Settings.TagName' -Expected @('travel', 'visa')
        Open-PageByKeys -Process $process -Keys '^1' -PageId 'Page.Backlog'
        $passed = $true
    }
    finally {
        Stop-ScenarioProcess -Process $process -Passed $passed
    }
}

function Get-DocumentText {
    # The text of the document of a rich-text element, read through UI Automation's TextPattern.
    param($Element)
    $pattern = $Element.GetCurrentPattern([System.Windows.Automation.TextPattern]::Pattern)
    return [string]$pattern.DocumentRange.GetText(-1)
}

function Get-RangeAttribute {
    # The value of a text attribute (TextPattern.FontWeightAttribute, ForegroundColorAttribute, ...) over the first occurrence of the text.
    param($Element, [string]$Text, $Attribute)
    $pattern = $Element.GetCurrentPattern([System.Windows.Automation.TextPattern]::Pattern)
    $range = $pattern.DocumentRange.FindText($Text, $false, $false)
    if ($null -eq $range) { throw "the text '$Text' is not in the document of '$($Element.Current.AutomationId)'" }
    return $range.GetAttributeValue($Attribute)
}

function Find-Hyperlink {
    # The Hyperlink element named the caption inside an element: first in the UI Automation tree (raw view), then, if the tree does
    # not list it, among the children of the text range of the caption. Waits up to the timeout.
    param($Element, [string]$Caption, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $seen = '<none>'
    while ($true) {
        try {
            $stack = New-Object System.Collections.Generic.Stack[object]
            $stack.Push($Element)
            $walker = [System.Windows.Automation.TreeWalker]::RawViewWalker
            $listed = New-Object System.Collections.Generic.List[string]
            while ($stack.Count -gt 0) {
                $parent = $stack.Pop()
                $child = $walker.GetFirstChild($parent)
                while ($null -ne $child) {
                    if ($child.Current.ControlType -eq [System.Windows.Automation.ControlType]::Hyperlink) {
                        $listed.Add([string]$child.Current.Name)
                        if ($child.Current.Name -ceq $Caption) { return $child }
                    }
                    $stack.Push($child)
                    $child = $walker.GetNextSibling($child)
                }
            }
            $pattern = $Element.GetCurrentPattern([System.Windows.Automation.TextPattern]::Pattern)
            $range = $pattern.DocumentRange.FindText($Caption, $false, $false)
            if ($null -ne $range) {
                foreach ($candidate in $range.GetChildren()) {
                    if ($candidate.Current.ControlType -eq [System.Windows.Automation.ControlType]::Hyperlink -and $candidate.Current.Name -ceq $Caption) {
                        return $candidate
                    }
                }
            }
            $seen = '[' + ($listed -join ', ') + ']'
        }
        catch [System.Windows.Automation.ElementNotAvailableException] { }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 100
    }
    throw "no Hyperlink named '$Caption' under '$($Element.Current.AutomationId)' (hyperlinks in the tree: $seen)"
}

$Scenarios['Contents'] = {
    param($Sandbox)
    Enable-DpiAwareness
    $passed = $false
    $process = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $process
        Set-Foreground -Process $process
        [void](Find-ByAutomationId -Process $process -AutomationId 'Backlog.EmptyState')

        # A new ITEM; Ctrl+T and three Downs: Title, Description, tag entry, Contents.
        New-ItemViaKeys -Process $process -Title 'Write notes'
        Send-Keys -Process $process -Keys '^t'
        Wait-Focus -AutomationId 'ItemPage.Title'
        foreach ($stop in @('ItemPage.Description', 'ItemPage.TagEntry', 'ItemPage.Contents')) {
            Send-Keys -Process $process -Keys '{DOWN}'
            Wait-Focus -AutomationId $stop
        }

        # Two lines. Up on the second line stays in the editor; Up on the first line leaves it for the tag entry; Down from the entry
        # enters the editor with the caret at its start (ITEM-23, P4-04).
        Send-Text -Process $process -Text 'Hello world'
        Send-Keys -Process $process -Keys '{ENTER}'
        Send-Text -Process $process -Text 'Second line'
        Send-Keys -Process $process -Keys '{UP}'
        Wait-Focus -AutomationId 'ItemPage.Contents'
        Send-Keys -Process $process -Keys '{UP}'
        Wait-Focus -AutomationId 'ItemPage.TagEntry'
        Send-Keys -Process $process -Keys '{DOWN}'
        Wait-Focus -AutomationId 'ItemPage.Contents'

        # Ctrl+Shift+Right selects the first word, Ctrl+B makes it bold (ITEM-06).
        Send-Keys -Process $process -Keys '+^{RIGHT}'
        Send-Keys -Process $process -Keys '^b'
        $editor = Find-ByAutomationId -Process $process -AutomationId 'ItemPage.Contents'
        $deadline = (Get-Date).AddSeconds(5)
        while ((Get-RangeAttribute -Element $editor -Text 'Hello' -Attribute ([System.Windows.Automation.TextPattern]::FontWeightAttribute)) -ne 700) {
            if ((Get-Date) -ge $deadline) { throw 'Ctrl+B did not make "Hello" bold' }
            Start-Sleep -Milliseconds 100
        }

        # Ctrl+K over the selected word "world" opens the Link dialog with the caption filled; a path and Enter embed the link.
        Send-Keys -Process $process -Keys '{RIGHT}'
        Send-Keys -Process $process -Keys '+{END}'
        Send-Keys -Process $process -Keys '^k'
        [void](Wait-NameText -Process $process -AutomationId 'LinkDialog.Heading' -Text 'Link')
        Wait-ElementValue -Process $process -AutomationId 'LinkDialog.Caption' -Expected 'world'
        Wait-Focus -AutomationId 'LinkDialog.Target'
        Send-Text -Process $process -Text 'C:\My Docs\a b.docx'
        Wait-ElementValue -Process $process -AutomationId 'LinkDialog.Target' -Expected 'C:\My Docs\a b.docx'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        [void](Find-Hyperlink -Element (Find-ByAutomationId -Process $process -AutomationId 'ItemPage.Contents') -Caption 'world')

        # Ctrl+T inside the editor focuses the Title.
        Send-Keys -Process $process -Keys '^t'
        Wait-Focus -AutomationId 'ItemPage.Title'

        # Back in the editor, select the second line and color it with the mouse: the toolbar keeps the focus in the editor.
        Set-ElementFocus (Find-ByAutomationId -Process $process -AutomationId 'ItemPage.Contents')
        Send-Keys -Process $process -Keys '^{END}'
        Send-Keys -Process $process -Keys '+{HOME}'
        Invoke-MouseClick -Process $process -Element (Find-ByAutomationId -Process $process -AutomationId 'ItemPage.Contents.TextColor')
        $swatch = Find-InProcess -Process $process -AutomationId 'ItemPage.Contents.Color.Indigo'
        Invoke-MouseClick -Process $process -Element $swatch
        Wait-AbsentInProcess -Process $process -AutomationId 'ItemPage.Contents.Color.Indigo'
        Wait-Focus -AutomationId 'ItemPage.Contents'
        Save-AndCloseItemPage -Process $process

        # STORE-04: the BACKLOG filter finds the ITEM by a word of its Contents, and not by the caption of the link.
        Set-ElementFocus (Find-ByAutomationId -Process $process -AutomationId 'Backlog.Filter')
        Send-Text -Process $process -Text 'second'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-CardTitles -Process $process -Expected @('Write notes')
        Send-Keys -Process $process -Keys '^a'
        Send-Text -Process $process -Text 'world'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-ShownCount -Process $process -AutomationId 'Backlog.NoMatches' -Count 1
        Send-Keys -Process $process -Keys '{ESC}'
        Wait-FilterField -Process $process -Expected ''
        Wait-CardTitles -Process $process -Expected @('Write notes')

        # A restart: the reopened ITEM shows the text, the bold run, the link and the colored run (ITEM-06).
        $process = Restart-Todo2026 -Process $process -Sandbox $Sandbox
        Set-Foreground -Process $process
        Open-CardByDoubleClick -Process $process -Title 'Write notes'
        $editor = Find-ByAutomationId -Process $process -AutomationId 'ItemPage.Contents'
        $text = Get-DocumentText -Element $editor
        if (-not $text.Contains('Hello world') -or -not $text.Contains('Second line')) {
            throw "the reopened Contents read '$text', expected both 'Hello world' and 'Second line'"
        }
        $weight = [System.Windows.Automation.TextPattern]::FontWeightAttribute
        $color = [System.Windows.Automation.TextPattern]::ForegroundColorAttribute
        $helloWeight = Get-RangeAttribute -Element $editor -Text 'Hello' -Attribute $weight
        $secondWeight = Get-RangeAttribute -Element $editor -Text 'Second' -Attribute $weight
        if ($helloWeight -ne 700) { throw "the weight of 'Hello' is '$helloWeight', expected 700 (bold)" }
        if ($secondWeight -eq 700) { throw "the weight of 'Second' is '$secondWeight', expected a normal weight" }
        [void](Find-Hyperlink -Element $editor -Caption 'world')
        $helloColor = Get-RangeAttribute -Element $editor -Text 'Hello' -Attribute $color
        $secondColor = Get-RangeAttribute -Element $editor -Text 'Second' -Attribute $color
        if ($secondColor -isnot [int] -or $helloColor -isnot [int]) { throw "the text colors read '$helloColor' and '$secondColor', expected two colors" }
        if ($helloColor -eq $secondColor) { throw "'Second' has the color of 'Hello' ($secondColor), expected the color chosen on the toolbar" }
        Send-Keys -Process $process -Keys '{ESC}'
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Backlog')
        Wait-Gone -Process $process -AutomationId 'Page.Item'
        Assert-StaysAbsent -Process $process -AutomationId 'UnsavedDialog.Heading' -Seconds 1
        $passed = $true
    }
    finally {
        Stop-ScenarioProcess -Process $process -Passed $passed
    }
}

# --- Phase 5 helpers: the Links control ------------------------------------------------

function Get-LinkCaptions {
    # The captions of the LINK rows of the open ITEM PAGE, top to bottom: the Names of the ItemPage.Link.Caption elements under
    # ItemPage.Links, found with the raw-view walk (a search by id misses rows after an insert, as it does for the TAG badges).
    param($Process)
    $links = Find-ByAutomationId -Process $Process -AutomationId 'ItemPage.Links' -TimeoutSeconds 2
    $found = New-Object System.Collections.Generic.List[object]
    Add-MatchingDescendants -Element $links -AutomationId 'ItemPage.Link.Caption' -Into $found
    $captions = New-Object System.Collections.Generic.List[string]
    foreach ($element in $found) { $captions.Add([string]$element.Current.Name) }
    return , @($captions)
}

function Wait-LinkCaptions {
    # Polls until the LINK rows read exactly as expected, top to bottom; the failure names expected and seen.
    param($Process, [string[]]$Expected, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $seen = '<none>'
    while ($true) {
        try {
            $captions = Get-LinkCaptions -Process $Process
            $seen = '[' + ($captions -join ', ') + ']'
            if (($captions -join "`n") -ceq ($Expected -join "`n")) { return }
        }
        catch [System.Windows.Automation.ElementNotAvailableException] { }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 100
    }
    throw "the LINK rows read $seen, expected [$($Expected -join ', ')]"
}

function Get-LinkRowPoint {
    # A screen point on the LINK row with the caption (modelled on Get-BadgePoint). Without a Fraction: the centre of the row's grip,
    # where a drag starts. With a Fraction: the grip's X and the point that far down the row (0.2: above the row's middle, where a
    # drop puts the dragged row before this one; 0.8: below it). The row is the parent of the grip in the UI Automation tree (the
    # item of the rows list), whose rectangle stays current after the rows were rebuilt. The grip of an earlier row can then report
    # no rectangle (a stale child peer, as the "x" of a TAG badge does, 04-10 and 04-11 SUMMARY): all rows share one layout, so the
    # grip's place inside its row is read from a row whose grip is current and applied to the row with the caption.
    param($Process, [string]$Caption, [double]$Fraction = -1, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $seen = '<none>'
    while ($true) {
        try {
            $links = Find-ByAutomationId -Process $Process -AutomationId 'ItemPage.Links' -TimeoutSeconds 2
            $grips = New-Object System.Collections.Generic.List[object]
            Add-MatchingDescendants -Element $links -AutomationId 'ItemPage.Link.Grip' -Into $grips
            $listed = New-Object System.Collections.Generic.List[string]
            $target = $null
            $reference = $null
            foreach ($grip in $grips) {
                $row = [System.Windows.Automation.TreeWalker]::RawViewWalker.GetParent($grip)
                $captions = New-Object System.Collections.Generic.List[object]
                Add-MatchingDescendants -Element $row -AutomationId 'ItemPage.Link.Caption' -Into $captions
                $name = if ($captions.Count -gt 0) { [string]$captions[0].Current.Name } else { '<no caption>' }
                $gripRect = $grip.Current.BoundingRectangle
                $rowRect = $row.Current.BoundingRectangle
                $listed.Add("$name grip=$gripRect row=$rowRect")
                $entry = [pscustomobject]@{ Grip = $gripRect; Row = $rowRect; Offscreen = $row.Current.IsOffscreen }
                if ($null -eq $reference -and -not $gripRect.IsEmpty -and -not $rowRect.IsEmpty) { $reference = $entry }
                if ($name -ceq $Caption) { $target = $entry }
            }
            $seen = '[' + ($listed -join '; ') + ']'
            if ($null -ne $target -and $null -ne $reference -and -not $target.Offscreen -and -not $target.Row.IsEmpty) {
                $gripCentreX = $reference.Grip.Left + $reference.Grip.Width / 2 - $reference.Row.Left
                $gripCentreY = $reference.Grip.Top + $reference.Grip.Height / 2 - $reference.Row.Top
                $x = [int]($target.Row.Left + $gripCentreX)
                if ($Fraction -lt 0) {
                    return [pscustomobject]@{ X = $x; Y = [int]($target.Row.Top + $gripCentreY) }
                }
                return [pscustomobject]@{ X = $x; Y = [int]($target.Row.Top + $target.Row.Height * $Fraction) }
            }
        }
        catch [System.Windows.Automation.ElementNotAvailableException] { }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 100
    }
    throw "the LINK row '$Caption' is not on screen after $TimeoutSeconds seconds ($seen)"
}

function Get-LinkOpenPoint {
    # A screen point on the caption of the LINK row with the caption, where a click opens the LINK. The caption's own peer can keep the
    # rectangle of the row's earlier place after the rows were rebuilt (a removed row above it), so the click would land on the empty
    # area below the list: Y comes from the row (the parent of the caption button in the UI Automation tree), which is current;
    # X is the middle of the caption text, which no row change moves.
    param($Process, [string]$Caption, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $seen = '<none>'
    while ($true) {
        try {
            $open = Find-ByIdAndName -Process $Process -AutomationId 'ItemPage.Link.Open' -Name "Open LINK '$Caption'" -TimeoutSeconds 2
            $row = [System.Windows.Automation.TreeWalker]::RawViewWalker.GetParent($open)
            $texts = New-Object System.Collections.Generic.List[object]
            Add-MatchingDescendants -Element $open -AutomationId 'ItemPage.Link.Caption' -Into $texts
            $textRect = if ($texts.Count -gt 0) { $texts[0].Current.BoundingRectangle } else { [System.Windows.Rect]::Empty }
            $openRect = $open.Current.BoundingRectangle
            $rowRect = $row.Current.BoundingRectangle
            $seen = "caption=$textRect button=$openRect row=$rowRect"
            $xRect = if (-not $textRect.IsEmpty) { $textRect } else { $openRect }
            if (-not $row.Current.IsOffscreen -and -not $rowRect.IsEmpty -and -not $xRect.IsEmpty) {
                return [pscustomobject]@{ X = [int]($xRect.Left + $xRect.Width / 2); Y = [int]($rowRect.Top + $rowRect.Height / 2) }
            }
        }
        catch [System.Windows.Automation.ElementNotAvailableException] { }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 100
    }
    throw "the caption of the LINK row '$Caption' is not on screen after $TimeoutSeconds seconds ($seen)"
}

function Invoke-MouseClickAt {
    # One real left click at a screen point inside the Todo2026 window, with the same guards as Invoke-MouseClick.
    param($Process, $Point)
    Assert-Foreground -Process $Process
    Assert-PointInWindow -Process $Process -X $Point.X -Y $Point.Y
    Assert-PointReachable -Process $Process -X $Point.X -Y $Point.Y
    Move-Cursor -X $Point.X -Y $Point.Y
    Start-Sleep -Milliseconds 100
    Assert-Foreground -Process $Process
    [NativeInput]::mouse_event([NativeInput]::MOUSEEVENTF_LEFTDOWN, 0, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 50
    [NativeInput]::mouse_event([NativeInput]::MOUSEEVENTF_LEFTUP, 0, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 300
}

function Add-LinkViaDialog {
    # "Add link" opens the empty link dialog (heading "Link", the focus in the Caption); the caption, Tab, the target and Enter add
    # the LINK. Real keys only; the dialog is gone afterwards.
    param($Process, [string]$Caption, [string]$Target)
    Invoke-Element (Find-ByAutomationId -Process $Process -AutomationId 'ItemPage.AddLink')
    [void](Wait-NameText -Process $Process -AutomationId 'LinkDialog.Heading' -Text 'Link')
    Wait-Focus -AutomationId 'LinkDialog.Caption'
    Send-Text -Process $Process -Text $Caption
    Send-Keys -Process $Process -Keys '{TAB}'
    Wait-Focus -AutomationId 'LinkDialog.Target'
    Send-Text -Process $Process -Text $Target
    Wait-ElementValue -Process $Process -AutomationId 'LinkDialog.Target' -Expected $Target
    Send-Keys -Process $Process -Keys '{ENTER}'
    Wait-Gone -Process $Process -AutomationId 'Dialog.Overlay'
}

# --- Scenarios of Phase 5 -----------------------------------------------------------

$Scenarios['Links'] = {
    # Add, edit, reorder by a real grip drag, Esc during a drag, remove, a refused open and a restart (D-16). The only LINK that is
    # opened points to a missing file, refused before anything is launched; the web address is never clicked. Nothing external starts.
    param($Sandbox)
    Enable-DpiAwareness
    $passed = $false
    $process = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $process
        Set-Foreground -Process $process
        [void](Find-ByAutomationId -Process $process -AutomationId 'Backlog.EmptyState')

        # Add LINK to ITEM (Manual): "Add link", a caption, Tab, a target, Enter (ITEM-11).
        New-ItemViaKeys -Process $process -Title 'Collect links'
        Add-LinkViaDialog -Process $process -Caption 'Docs' -Target 'C:\Todo2026-smoke-missing\nothing.txt'
        Wait-LinkCaptions -Process $process -Expected @('Docs')

        # Edit LINK: the pencil opens "Edit link" with the focus in the target (the caption is there); Shift+Tab, select all, a new caption.
        Invoke-Element (Find-ByIdAndName -Process $process -AutomationId 'ItemPage.Link.Edit' -Name "Edit LINK 'Docs'")
        [void](Wait-NameText -Process $process -AutomationId 'LinkDialog.Heading' -Text 'Edit link')
        Wait-ElementValue -Process $process -AutomationId 'LinkDialog.Target' -Expected 'C:\Todo2026-smoke-missing\nothing.txt'
        Wait-Focus -AutomationId 'LinkDialog.Target'
        Send-Keys -Process $process -Keys '+{TAB}'
        Wait-Focus -AutomationId 'LinkDialog.Caption'
        Send-Keys -Process $process -Keys '^a'
        Send-Text -Process $process -Text 'Docs 2'
        Wait-ElementValue -Process $process -AutomationId 'LinkDialog.Caption' -Expected 'Docs 2'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        Wait-LinkCaptions -Process $process -Expected @('Docs 2')
        Wait-HelpText -Process $process -AutomationId 'History.Undo' -Expected "Undo: Edit LINK 'Docs 2'"

        # A second LINK, a web address that is never opened.
        Add-LinkViaDialog -Process $process -Caption 'Site' -Target 'https://example.invalid/'
        Wait-LinkCaptions -Process $process -Expected @('Docs 2', 'Site')

        # Order LINKS, Manual Ordering (ITEM-17): a real drag of the grip of "Site" to the upper part of the row "Docs 2" puts it first,
        # as one page step.
        $grab = Get-LinkRowPoint -Process $process -Caption 'Site'
        $drop = Get-LinkRowPoint -Process $process -Caption 'Docs 2' -Fraction 0.2
        Invoke-MouseDrag -Process $process -FromPoint $grab -ToX $drop.X -ToY $drop.Y
        Wait-LinkCaptions -Process $process -Expected @('Site', 'Docs 2')
        Wait-HelpText -Process $process -AutomationId 'History.Undo' -Expected "Undo: Move LINK 'Site'"

        # An Esc in the middle of a second drag cancels it: the order stays, the Esc is consumed (the page stays open and asks
        # nothing), and no step is added.
        $grab = Get-LinkRowPoint -Process $process -Caption 'Site'
        $drop = Get-LinkRowPoint -Process $process -Caption 'Docs 2' -Fraction 0.8
        Invoke-MouseDrag -Process $process -FromPoint $grab -ToX $drop.X -ToY $drop.Y -WhileHeld {
            Send-Keys -Process $process -Keys '{ESC}'
        }
        Wait-LinkCaptions -Process $process -Expected @('Site', 'Docs 2')
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Item')
        Assert-StaysAbsent -Process $process -AutomationId 'UnsavedDialog.Heading' -Seconds 1
        Wait-HelpText -Process $process -AutomationId 'History.Undo' -Expected "Undo: Move LINK 'Site'"

        # Remove LINK from ITEM (ITEM-16): the "x" of "Site" asks "Remove link?"; "Remove link" removes it.
        Invoke-Element (Find-ByIdAndName -Process $process -AutomationId 'ItemPage.Link.Remove' -Name "Remove LINK 'Site'")
        [void](Wait-NameText -Process $process -AutomationId 'ConfirmDialog.Heading' -Text 'Remove link?')
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'ConfirmDialog.Confirm')
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        Wait-LinkCaptions -Process $process -Expected @('Docs 2')
        Wait-HelpText -Process $process -AutomationId 'History.Undo' -Expected "Undo: Remove LINK 'Site'"

        # Open LINK 2a: a real click on the caption "Docs 2", whose file does not exist, shows the notice and launches nothing.
        Invoke-MouseClickAt -Process $process -Point (Get-LinkOpenPoint -Process $process -Caption 'Docs 2')
        Wait-Shown -Process $process -AutomationId 'Banner.Title' -TimeoutSeconds 10
        [void](Wait-NameText -Process $process -AutomationId 'Banner.Title' -Text 'The link could not be opened')
        [void](Wait-NameText -Process $process -AutomationId 'Banner.Detail' -Text 'nothing.txt' -Contains)
        [void](Wait-NameText -Process $process -AutomationId 'Banner.Detail' -Text 'Your data is unchanged.' -Contains)
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'Banner.Dismiss')
        Wait-Gone -Process $process -AutomationId 'Banner.Title'
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Item')

        # Save ITEM; a restart (Start APPLICATION): the reopened ITEM lists "Docs 2", and Esc closes the unchanged page at once.
        Save-AndCloseItemPage -Process $process
        $process = Restart-Todo2026 -Process $process -Sandbox $Sandbox
        Set-Foreground -Process $process
        Open-CardByDoubleClick -Process $process -Title 'Collect links'
        Wait-LinkCaptions -Process $process -Expected @('Docs 2')
        Send-Keys -Process $process -Keys '{ESC}'
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Backlog')
        Wait-Gone -Process $process -AutomationId 'Page.Item'
        Assert-StaysAbsent -Process $process -AutomationId 'UnsavedDialog.Heading' -Seconds 1
        $passed = $true
    }
    finally {
        Stop-ScenarioProcess -Process $process -Passed $passed
    }
}

# --- Phase 6 helpers: the ARCHIVE PAGE ------------------------------------------------

function Get-ArchiveCardElements {
    # The on-screen elements with the id under Archive.Cards, top to bottom. The list is virtualized and recycles its
    # containers, so an off-screen (recycled) element does not count; no list (the empty ARCHIVE) gives none.
    param($Process, [string]$AutomationId)
    $root = [System.Windows.Automation.AutomationElement]::FromHandle($Process.MainWindowHandle)
    $condition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::AutomationIdProperty, 'Archive.Cards')
    $cards = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
    if ($null -eq $cards) { return , @() }
    $found = New-Object System.Collections.Generic.List[object]
    Add-MatchingDescendants -Element $cards -AutomationId $AutomationId -Into $found
    return , @($found.ToArray() | Where-Object { -not $_.Current.IsOffscreen } |
        Sort-Object { $_.Current.BoundingRectangle.Top })
}

function Get-ArchiveCardTitles {
    # Names of the Archive.Card.Title elements under Archive.Cards, in list order.
    param($Process)
    $titles = New-Object System.Collections.Generic.List[string]
    foreach ($title in (Get-ArchiveCardElements -Process $Process -AutomationId 'Archive.Card.Title')) {
        $titles.Add([string]$title.Current.Name)
    }
    return , @($titles)
}

function Wait-ArchiveCardTitles {
    # Polls until the ARCHIVE cards read exactly as expected, top to bottom; the failure names expected and seen.
    param($Process, [string[]]$Expected, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $seen = '<none>'
    while ($true) {
        try {
            $titles = Get-ArchiveCardTitles -Process $Process
            $seen = '[' + ($titles -join ', ') + ']'
            if (($titles -join "`n") -ceq ($Expected -join "`n")) { return }
        }
        catch [System.Windows.Automation.ElementNotAvailableException] { }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 100
    }
    throw "the ARCHIVE cards read $seen, expected [$($Expected -join ', ')]"
}

function Get-ArchiveCard {
    # The Archive.Card element whose Name is the Title.
    param($Process, [string]$Title, [int]$TimeoutSeconds = 5)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ($true) {
        try {
            foreach ($card in (Get-ArchiveCardElements -Process $Process -AutomationId 'Archive.Card')) {
                if ($card.Current.Name -ceq $Title) { return $card }
            }
        }
        catch [System.Windows.Automation.ElementNotAvailableException] { }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 100
    }
    throw "no ARCHIVE card named '$Title' within $TimeoutSeconds seconds"
}

function Assert-ArchiveCardBadges {
    # The TAG badges of an ARCHIVE card read exactly these names, each with this ItemStatus (the color, or 'neutral').
    param($Process, [string]$Title, [string[]]$Expected, [string]$Status)
    $found = New-Object System.Collections.Generic.List[object]
    Add-MatchingDescendants -Element (Get-ArchiveCard -Process $Process -Title $Title) -AutomationId 'Archive.Card.TagBadge' -Into $found
    $names = @($found.ToArray() | ForEach-Object { [string]$_.Current.Name })
    if (($names -join "`n") -cne ($Expected -join "`n")) {
        throw "the card '$Title' carries the badges [$($names -join ', ')], expected [$($Expected -join ', ')]"
    }
    foreach ($badge in $found) {
        $seen = Get-ItemStatus $badge
        if ($seen -cne $Status) { throw "the badge '$($badge.Current.Name)' of '$Title' has the status '$seen', expected '$Status'" }
    }
}

function Wait-ArchiveEmptyState {
    # The empty ARCHIVE: no card, and both lines of the empty state on screen. They are found by their text, because the id
    # Archive.Empty is set on a StackPanel, which has no UI Automation peer (a finding, see the 06-24 SUMMARY).
    param($Process, [int]$TimeoutSeconds = 5)
    Wait-ArchiveCardTitles -Process $Process -Expected @() -TimeoutSeconds $TimeoutSeconds
    foreach ($text in @('No archived items.', 'ITEMs you archive on the BACKLOG appear here.')) {
        $condition = New-Object System.Windows.Automation.PropertyCondition(
            [System.Windows.Automation.AutomationElement]::NameProperty, $text)
        $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
        while ($true) {
            $root = [System.Windows.Automation.AutomationElement]::FromHandle($Process.MainWindowHandle)
            $found = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
            if ($null -ne $found -and -not $found.Current.IsOffscreen) { break }
            if ((Get-Date) -ge $deadline) { throw "the empty ARCHIVE text '$text' was not shown within $TimeoutSeconds seconds" }
            Start-Sleep -Milliseconds 100
        }
    }
}

function Move-CardToArchive {
    # Archives a BACKLOG card through its Archive/Delete control and the dialog's Archive button.
    param($Process, [string]$Title)
    $card = Get-CardElement -Process $Process -Title $Title
    Invoke-Element (Find-InElement -Element $card -AutomationId 'Card.ArchiveDelete')
    Invoke-Element (Find-ByAutomationId -Process $Process -AutomationId 'ArchiveDialog.Archive')
    Wait-Gone -Process $Process -AutomationId 'Dialog.Overlay'
}

# --- Phase 6 helpers: the export and its files ------------------------------------------

function Find-SaveAsDialog {
    # The common Save As dialog (window class #32770) of the Todo2026 process under test, waited for. An owned window is
    # listed under its owner, so both the main window and the desktop are searched; the process id is part of the search.
    # With -Optional it returns $null instead of failing when there is none.
    param($Process, [int]$TimeoutSeconds = 15, [switch]$Optional)
    $condition = New-Object System.Windows.Automation.AndCondition(
        (New-Object System.Windows.Automation.PropertyCondition(
            [System.Windows.Automation.AutomationElement]::ClassNameProperty, '#32770')),
        (New-Object System.Windows.Automation.PropertyCondition(
            [System.Windows.Automation.AutomationElement]::ProcessIdProperty, $Process.Id)))
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    do {
        $main = [System.Windows.Automation.AutomationElement]::FromHandle($Process.MainWindowHandle)
        $found = $main.FindFirst([System.Windows.Automation.TreeScope]::Children, $condition)
        if ($null -eq $found) {
            $found = [System.Windows.Automation.AutomationElement]::RootElement.FindFirst(
                [System.Windows.Automation.TreeScope]::Children, $condition)
        }
        if ($null -ne $found) { return $found }
        if ((Get-Date) -ge $deadline) { break }
        Start-Sleep -Milliseconds 200
    } while ($true)
    if ($Optional) { return $null }
    throw "no Save As dialog of the Todo2026 process within $TimeoutSeconds seconds"
}

function Complete-SaveAs {
    # Types the full path in the Save As dialog and presses Save through UI Automation patterns only: no key and no click is
    # ever sent to the common dialog (D-29, T-06-54). A dialog of another process is refused, and so is a path outside the
    # sandbox root (T-06-55).
    param($Process, [string]$Path, [string]$Root)
    if (-not $Path.StartsWith($Root + '\', [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Save As refused: '$Path' is not inside the sandbox '$Root'"
    }
    $dialog = Find-SaveAsDialog -Process $Process
    if ($dialog.Current.ProcessId -ne $Process.Id) { throw 'Save As refused: the dialog belongs to another process' }
    # The dialog's field and button are plain Win32 controls, which this managed client lists as panes with no pattern.
    # The client-side providers of the framework give them their control type, ValuePattern and InvokePattern.
    Add-Type -AssemblyName UIAutomationClientsideProviders
    [System.Windows.Automation.ClientSettings]::RegisterClientSideProviderAssembly(
        [UIAutomationClientsideProviders.UIAutomationClientSideProviders].Assembly.GetName())
    $dialog = Find-SaveAsDialog -Process $Process
    # The ids 1001 and 1 are also used by other parts of the common dialog, so the control type is part of the search.
    $fieldCondition = New-Object System.Windows.Automation.AndCondition(
        (New-Object System.Windows.Automation.PropertyCondition(
            [System.Windows.Automation.AutomationElement]::AutomationIdProperty, '1001')),
        (New-Object System.Windows.Automation.PropertyCondition(
            [System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::Edit)))
    $saveCondition = New-Object System.Windows.Automation.AndCondition(
        (New-Object System.Windows.Automation.PropertyCondition(
            [System.Windows.Automation.AutomationElement]::AutomationIdProperty, '1')),
        (New-Object System.Windows.Automation.PropertyCondition(
            [System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::Button)))
    $deadline = (Get-Date).AddSeconds(10)
    while ($true) {
        $field = $dialog.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $fieldCondition)
        $save = $dialog.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $saveCondition)
        if ($null -ne $field -and $null -ne $save) { break }
        if ((Get-Date) -ge $deadline) { throw 'the Save As dialog shows no file-name field or no Save button' }
        Start-Sleep -Milliseconds 200
    }
    Start-Sleep -Milliseconds 500
    Set-ElementText -Element $field -Text $Path
    $save.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    $deadline = (Get-Date).AddSeconds(10)
    while ($null -ne (Find-SaveAsDialog -Process $Process -TimeoutSeconds 0 -Optional)) {
        if ((Get-Date) -ge $deadline) { throw 'the Save As dialog was still open 10 seconds after Save' }
        Start-Sleep -Milliseconds 200
    }
}

function Read-DocxText {
    # The text of word/document.xml of a .docx (the XML itself, UTF-8).
    param([string]$Path)
    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [System.IO.Compression.ZipFile]::OpenRead($Path)
    try {
        $entry = $zip.GetEntry('word/document.xml')
        if ($null -eq $entry) { throw "'$Path' has no word/document.xml" }
        $reader = New-Object System.IO.StreamReader($entry.Open(), [System.Text.Encoding]::UTF8)
        try { return $reader.ReadToEnd() } finally { $reader.Dispose() }
    }
    finally {
        $zip.Dispose()
    }
}

function Read-ExportJson {
    # The JSON export as an object.
    param([string]$Path)
    return (Get-Content -LiteralPath $Path -Raw -Encoding UTF8 | ConvertFrom-Json)
}

function Assert-FolderFiles {
    # The folder holds exactly these files (so no temporary file and no unwanted export is left).
    param([string]$Folder, [string[]]$Expected)
    $seen = @(Get-ChildItem -LiteralPath $Folder -Force | ForEach-Object { $_.Name } | Sort-Object)
    $want = @($Expected | Sort-Object)
    if (($seen -join "`n") -ne ($want -join "`n")) {
        throw "the folder '$Folder' holds [$($seen -join ', ')], expected [$($want -join ', ')]"
    }
}

function Assert-ExportOption {
    # The delete option of the export dialog is ticked (On) or not (Off).
    param($Process, [string]$State)
    $box = Find-ByAutomationId -Process $Process -AutomationId 'ExportDialog.Delete'
    $seen = [string]$box.GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern).Current.ToggleState
    if ($seen -cne $State) { throw "the delete option is '$seen', expected '$State'" }
}

# --- Scenarios of Phase 6 -----------------------------------------------------------

$Scenarios['Archive'] = {
    # Show ARCHIVE PAGE, Filter ARCHIVE, Open ITEM for Viewing, Reopen ITEM and its Undo, Delete TAG (ARCH-01..04, ARCH-08).
    # Both ITEMs are created and archived on the same day. ArchivedDate and CreatedDate are dates without a time, so the two
    # tie on both and the app orders them by id, which follows the creation time: "Pay rent" (created first) is listed first.
    param($Sandbox)
    Enable-DpiAwareness
    $passed = $false
    $process = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $process
        Set-Foreground -Process $process
        [void](Find-ByAutomationId -Process $process -AutomationId 'Backlog.EmptyState')

        # The data, built through the UI: "Pay rent" with the TAG work, and "Call bank". Then both are archived.
        New-ItemViaKeys -Process $process -Title 'Pay rent'
        Add-TagsViaTagBar -Process $process -Names @('work')
        Save-AndCloseItemPage -Process $process
        New-ItemViaKeys -Process $process -Title 'Call bank'
        Save-AndCloseItemPage -Process $process
        Wait-CardTitles -Process $process -Expected @('Call bank', 'Pay rent')
        Move-CardToArchive -Process $process -Title 'Pay rent'
        Wait-CardTitles -Process $process -Expected @('Call bank')
        Move-CardToArchive -Process $process -Title 'Call bank'
        [void](Find-ByAutomationId -Process $process -AutomationId 'Backlog.EmptyState')

        # Delete TAG "work": only an ARCHIVED ITEM carries it, so nothing is asked (Delete TAG step 2).
        Open-PageByKeys -Process $process -Keys '^3' -PageId 'Page.Settings'
        Invoke-Element (Find-ByIdAndName -Process $process -AutomationId 'Settings.DeleteTag' -Name "Delete TAG 'work'")
        Assert-StaysAbsent -Process $process -AutomationId 'Dialog.Overlay' -Seconds 1
        Wait-TagNames -Process $process -AutomationId 'Settings.TagName' -Expected @()
        Wait-Shown -Process $process -AutomationId 'Settings.TagsEmpty'

        # Ctrl+2: both cards with their archive date; "Pay rent" keeps the badge "work", now on the neutral color (ARCH-08).
        $both = @('Pay rent', 'Call bank')
        Open-PageByKeys -Process $process -Keys '^2' -PageId 'Page.Archive'
        Wait-ArchiveCardTitles -Process $process -Expected $both
        foreach ($title in $both) {
            $date = (Find-InElement -Element (Get-ArchiveCard -Process $process -Title $title) -AutomationId 'Archive.Card.ArchivedDate').Current.Name
            if (-not $date.StartsWith('Archived ')) { throw "the card '$title' shows the date '$date', expected it to start with 'Archived '" }
        }
        Assert-ArchiveCardBadges -Process $process -Title 'Pay rent' -Expected @('work') -Status 'neutral'
        Assert-ArchiveCardBadges -Process $process -Title 'Call bank' -Expected @() -Status 'neutral'

        # Filter (ARCH-04): "#work" + Enter, Esc; free text enables the Relevance sort, Esc disables it again.
        Wait-Enabled -Process $process -AutomationId 'Archive.SortBy.Relevance' -Enabled $false
        Set-ElementFocus (Find-ByAutomationId -Process $process -AutomationId 'Archive.FilterField')
        Send-Text -Process $process -Text '#work'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-ArchiveCardTitles -Process $process -Expected @('Pay rent')
        Send-Keys -Process $process -Keys '{ESC}'
        Wait-ElementValue -Process $process -AutomationId 'Archive.FilterField' -Expected ''
        Wait-ArchiveCardTitles -Process $process -Expected $both
        Send-Text -Process $process -Text 'rent'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-ArchiveCardTitles -Process $process -Expected @('Pay rent')
        Wait-Enabled -Process $process -AutomationId 'Archive.SortBy.Relevance' -Enabled $true
        Send-Keys -Process $process -Keys '{ESC}'
        Wait-ElementValue -Process $process -AutomationId 'Archive.FilterField' -Expected ''
        Wait-ArchiveCardTitles -Process $process -Expected $both
        Wait-Enabled -Process $process -AutomationId 'Archive.SortBy.Relevance' -Enabled $false

        # Open ITEM for Viewing (ARCH-02) from a filtered list: a focused card + Enter opens the ITEM read only, and Esc
        # returns to an ARCHIVE with an empty filter.
        Send-Text -Process $process -Text '#work'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-ArchiveCardTitles -Process $process -Expected @('Pay rent')
        Set-ElementFocus (Get-ArchiveCard -Process $process -Title 'Pay rent')
        $focused = [System.Windows.Automation.AutomationElement]::FocusedElement.Current.Name
        if ($focused -cne 'Pay rent') { throw "the focused card is '$focused', expected 'Pay rent'" }
        Send-Keys -Process $process -Keys '{ENTER}'
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Item')
        Wait-Shown -Process $process -AutomationId 'ItemPage.ReadOnly'
        Wait-ElementValue -Process $process -AutomationId 'ItemPage.Title' -Expected 'Pay rent'
        Wait-Enabled -Process $process -AutomationId 'ItemPage.Save' -Enabled $false
        Start-Sleep -Milliseconds 500
        Send-Keys -Process $process -Keys '{ESC}'
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Archive')
        Wait-Gone -Process $process -AutomationId 'Page.Item'
        Assert-StaysAbsent -Process $process -AutomationId 'Dialog.Overlay' -Seconds 1
        Wait-ElementValue -Process $process -AutomationId 'Archive.FilterField' -Expected ''
        Wait-ArchiveCardTitles -Process $process -Expected $both

        # Reopen ITEM (ARCH-03): the confirmation names the TAG that comes back; Enter confirms; the next card takes the focus.
        $card = Get-ArchiveCard -Process $process -Title 'Pay rent'
        Invoke-Element (Find-InElement -Element $card -AutomationId 'Archive.Card.Reopen')
        [void](Wait-NameText -Process $process -AutomationId 'ConfirmDialog.Heading' -Text 'Reopen ITEM?')
        [void](Wait-NameText -Process $process -AutomationId 'ConfirmDialog.Message' -Text "The TAG(s) 'work' will be created again." -Contains)
        Wait-Focus -AutomationId 'ConfirmDialog.Confirm'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        Wait-ArchiveCardTitles -Process $process -Expected @('Call bank')
        Wait-Focus -AutomationId 'Archive.Card.Reopen'
        Open-PageByKeys -Process $process -Keys '^1' -PageId 'Page.Backlog'
        Wait-CardTitles -Process $process -Expected @('Pay rent')
        Wait-TagNames -Process $process -AutomationId 'Card.TagBadge' -Expected @('work')

        # Undo of the Reopen asks first, because it removes the TAG again; Enter puts the card back.
        Open-PageByKeys -Process $process -Keys '^2' -PageId 'Page.Archive'
        Wait-ArchiveCardTitles -Process $process -Expected @('Call bank')
        Send-Keys -Process $process -Keys '^z'
        [void](Wait-NameText -Process $process -AutomationId 'ConfirmDialog.Message' -Text "The TAG(s) 'work' will be removed." -Contains)
        Wait-Focus -AutomationId 'ConfirmDialog.Confirm'
        Send-Keys -Process $process -Keys '{ENTER}'
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        Wait-ArchiveCardTitles -Process $process -Expected $both
        Assert-ArchiveCardBadges -Process $process -Title 'Pay rent' -Expected @('work') -Status 'neutral'
        $passed = $true
    }
    finally {
        Stop-ScenarioProcess -Process $process -Passed $passed
    }
}

$Scenarios['Export'] = {
    # Export ARCHIVE (ARCH-05..07): cancel, a DOCX through Save As, then a JSON with "Delete the exported ITEMs". Every file
    # is written under the sandbox "out" folder, and the Save As dialog is driven through UI Automation only.
    param($Sandbox)
    Enable-DpiAwareness
    $passed = $false
    $out = Join-Path $Sandbox.Root 'out'
    New-Item -ItemType Directory -Path $out | Out-Null
    # The long form of the folder, as the Save As dialog reports it back (TEMP can be given in its short form).
    $out = (Get-Item -LiteralPath $out).FullName
    $root = Split-Path -Parent $out
    $docx = Join-Path $out 'archive.docx'
    $json = Join-Path $out 'archive.json'
    $process = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $process
        Set-Foreground -Process $process
        [void](Find-ByAutomationId -Process $process -AutomationId 'Backlog.EmptyState')

        # "Pay rent" with the Contents "due now", "now" bold, and "Call bank"; both archived.
        New-ItemViaKeys -Process $process -Title 'Pay rent'
        Set-ElementFocus (Find-ByAutomationId -Process $process -AutomationId 'ItemPage.Contents')
        Send-Text -Process $process -Text 'due now'
        Send-Keys -Process $process -Keys '+^{LEFT}'
        Send-Keys -Process $process -Keys '^b'
        $editor = Find-ByAutomationId -Process $process -AutomationId 'ItemPage.Contents'
        $weight = [System.Windows.Automation.TextPattern]::FontWeightAttribute
        $deadline = (Get-Date).AddSeconds(5)
        while ((Get-RangeAttribute -Element $editor -Text 'now' -Attribute $weight) -ne 700) {
            if ((Get-Date) -ge $deadline) { throw 'Ctrl+B did not make "now" bold' }
            Start-Sleep -Milliseconds 100
        }
        if ((Get-RangeAttribute -Element $editor -Text 'due' -Attribute $weight) -eq 700) { throw '"due" is bold, expected only "now"' }
        Save-AndCloseItemPage -Process $process
        New-ItemViaKeys -Process $process -Title 'Call bank'
        Save-AndCloseItemPage -Process $process
        Move-CardToArchive -Process $process -Title 'Pay rent'
        Wait-CardTitles -Process $process -Expected @('Call bank')
        Move-CardToArchive -Process $process -Title 'Call bank'
        [void](Find-ByAutomationId -Process $process -AutomationId 'Backlog.EmptyState')
        Open-PageByKeys -Process $process -Keys '^2' -PageId 'Page.Archive'
        $both = @('Pay rent', 'Call bank')
        Wait-ArchiveCardTitles -Process $process -Expected $both

        # 3a: the dialog states the number of ITEMs in the pre-filled range; Esc leaves no Save As and no file.
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'Archive.Export')
        [void](Wait-NameText -Process $process -AutomationId 'ExportDialog.Count' -Text '2 ITEM(s) in this range')
        Wait-Focus -AutomationId 'ExportDialog.Export'
        Send-Keys -Process $process -Keys '{ESC}'
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        if ($null -ne (Find-SaveAsDialog -Process $process -TimeoutSeconds 1 -Optional)) { throw 'Esc on the export dialog opened Save As' }
        Assert-FolderFiles -Folder $out -Expected @()

        # DOCX: the arrow switches the format, Enter confirms, Save As writes the document.
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'Archive.Export')
        Wait-Focus -AutomationId 'ExportDialog.Export'
        Set-ElementFocus (Find-ByAutomationId -Process $process -AutomationId 'ExportDialog.Json')
        Send-Keys -Process $process -Keys '{RIGHT}'
        Wait-Focus -AutomationId 'ExportDialog.Docx'
        if (-not (Get-IsSelected (Find-ByAutomationId -Process $process -AutomationId 'ExportDialog.Docx'))) { throw 'Right did not choose DOCX' }
        Send-Keys -Process $process -Keys '{ENTER}'
        Complete-SaveAs -Process $process -Path $docx -Root $root
        Wait-Shown -Process $process -AutomationId 'Banner.Title' -TimeoutSeconds 10
        [void](Wait-NameText -Process $process -AutomationId 'Banner.Title' -Text 'Export complete')
        [void](Wait-NameText -Process $process -AutomationId 'Banner.Detail' -Text $docx -Contains)
        Assert-FolderFiles -Folder $out -Expected @('archive.docx')

        [xml]$document = Read-DocxText -Path $docx
        $ns = New-Object System.Xml.XmlNamespaceManager($document.NameTable)
        $ns.AddNamespace('w', 'http://schemas.openxmlformats.org/wordprocessingml/2006/main')
        $headings = @($document.SelectNodes("//w:p[w:pPr/w:pStyle/@w:val='Heading1']", $ns) | ForEach-Object { $_.InnerText })
        if (($headings -join "`n") -cne ($both -join "`n")) { throw "the DOCX headings read [$($headings -join ', ')], expected [$($both -join ', ')]" }
        $bold = @($document.SelectNodes('//w:r[w:rPr/w:b]/w:t', $ns) | ForEach-Object { $_.InnerText })
        if (($bold -join "`n") -cne 'now') { throw "the bold runs of the DOCX read [$($bold -join ', ')], expected [now]" }

        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'Banner.Dismiss')
        Wait-Gone -Process $process -AutomationId 'Banner.Title'
        # An export without the delete option changes no data: the cards and the session history stay.
        Wait-ArchiveCardTitles -Process $process -Expected $both
        Wait-Enabled -Process $process -AutomationId 'History.Undo' -Enabled $true

        # JSON with "Delete the exported ITEMs": the extra confirmation has Cancel focused; Esc goes back with the inputs kept.
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'Archive.Export')
        Wait-Focus -AutomationId 'ExportDialog.Export'
        if (-not (Get-IsSelected (Find-ByAutomationId -Process $process -AutomationId 'ExportDialog.Json'))) { throw 'a new export dialog does not start on JSON' }
        Assert-ExportOption -Process $process -State 'Off'
        Set-ElementFocus (Find-ByAutomationId -Process $process -AutomationId 'ExportDialog.Delete')
        # SendKeys has no {SPACE} keyword: a space is sent as itself.
        Send-Keys -Process $process -Keys ' '
        Assert-ExportOption -Process $process -State 'On'
        Send-Keys -Process $process -Keys '{ENTER}'
        [void](Wait-NameText -Process $process -AutomationId 'ConfirmDialog.Heading' -Text 'Delete 2 ITEM(s)?')
        Wait-Focus -AutomationId 'ConfirmDialog.Cancel'
        Send-Keys -Process $process -Keys '{ESC}'
        Wait-Gone -Process $process -AutomationId 'ConfirmDialog.Heading'
        Wait-Shown -Process $process -AutomationId 'ExportDialog.Delete'
        Wait-Focus -AutomationId 'ExportDialog.Export'
        Assert-ExportOption -Process $process -State 'On'
        if (-not (Get-IsSelected (Find-ByAutomationId -Process $process -AutomationId 'ExportDialog.Json'))) { throw 'the export dialog did not keep JSON after the cancelled confirmation' }
        [void](Wait-NameText -Process $process -AutomationId 'ExportDialog.Count' -Text '2 ITEM(s) in this range')
        if ($null -ne (Find-SaveAsDialog -Process $process -TimeoutSeconds 1 -Optional)) { throw 'the cancelled confirmation opened Save As' }
        Assert-FolderFiles -Folder $out -Expected @('archive.docx')

        # Enter again, Delete, Save As: the file is written first, then the ITEMs are gone and Undo has nothing.
        Send-Keys -Process $process -Keys '{ENTER}'
        [void](Wait-NameText -Process $process -AutomationId 'ConfirmDialog.Heading' -Text 'Delete 2 ITEM(s)?')
        Invoke-Element (Find-ByAutomationId -Process $process -AutomationId 'ConfirmDialog.Confirm')
        Complete-SaveAs -Process $process -Path $json -Root $root
        Wait-Shown -Process $process -AutomationId 'Banner.Title' -TimeoutSeconds 10
        [void](Wait-NameText -Process $process -AutomationId 'Banner.Title' -Text 'Export complete')
        $detail = Wait-NameText -Process $process -AutomationId 'Banner.Detail' -Text 'They were deleted from Todo2026.' -Contains
        if (-not $detail.EndsWith('They were deleted from Todo2026.') -or -not $detail.Contains($json)) {
            throw "the notice reads '$detail', expected it to name '$json' and to end with 'They were deleted from Todo2026.'"
        }
        Wait-ArchiveEmptyState -Process $process
        Wait-Enabled -Process $process -AutomationId 'History.Undo' -Enabled $false
        Assert-FolderFiles -Folder $out -Expected @('archive.docx', 'archive.json')

        $export = Read-ExportJson -Path $json
        if ($export.itemCount -ne 2) { throw "the JSON itemCount is $($export.itemCount), expected 2" }
        $titles = @($export.items | ForEach-Object { $_.title })
        if (($titles -join "`n") -cne ($both -join "`n")) { throw "the JSON titles read [$($titles -join ', ')], expected [$($both -join ', ')]" }
        $html = [string]@($export.items | Where-Object { $_.title -ceq 'Pay rent' })[0].contents.html
        if (-not $html.Contains('<b>')) { throw "the JSON html of 'Pay rent' reads '$html', expected it to hold '<b>'" }
        $passed = $true
    }
    finally {
        Stop-ScenarioProcess -Process $process -Passed $passed
    }
}

# --- Phase 6 helpers: the Data Path ----------------------------------------------------

function Submit-DataPath {
    # Types a folder in the Data Path field and presses Enter in it (Change Data Path). The folder must lie inside the
    # sandbox: a Data Path outside it is refused here, before any key is sent (T-06-56).
    param($Process, [string]$Folder, [string]$Root)
    if (-not $Folder.StartsWith($Root + '\', [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Change Data Path refused: '$Folder' is not inside the sandbox '$Root'"
    }
    $field = Find-ByAutomationId -Process $Process -AutomationId 'Settings.DataPath'
    Set-ElementText -Element $field -Text $Folder
    Set-ElementFocus $field
    Send-Keys -Process $Process -Keys '{ENTER}'
}

function Assert-DataPathRefused {
    # The three-part notice of a refused Change Data Path, whose detail holds the cause; then the notice is dismissed.
    param($Process, [string]$Cause)
    Wait-Shown -Process $Process -AutomationId 'Banner.Title' -TimeoutSeconds 10
    [void](Wait-NameText -Process $Process -AutomationId 'Banner.Title' -Text 'The Data Path was not changed')
    $detail = Wait-NameText -Process $Process -AutomationId 'Banner.Detail' -Text $Cause -Contains
    if (-not $detail.EndsWith('Your data is unchanged.')) {
        throw "the notice reads '$detail', expected it to end with 'Your data is unchanged.'"
    }
    Invoke-Element (Find-ByAutomationId -Process $Process -AutomationId 'Banner.Dismiss')
    Wait-Gone -Process $Process -AutomationId 'Banner.Title'
}

function Assert-SettingsNames {
    # The sandbox settings.yaml holds the folder as the Data Path.
    param($Sandbox, [string]$Folder)
    $text = Get-Content -LiteralPath $Sandbox.SettingsFile -Raw -Encoding UTF8
    if (-not $text.Contains($Folder)) { throw "settings.yaml reads '$($text.Trim())', expected it to name '$Folder'" }
}

$Scenarios['DataPath'] = {
    # Change Data Path 2b, 3, 4, 5, 6 and 7, and 3b with Start APPLICATION 3b (SETT-02..04, D-29): two refusals, a real move
    # in the same window, a restart, and the switch away from an unavailable Data Path. settings.yaml is the one of the
    # sandbox APPDATA, and every folder typed, renamed or read lies under the sandbox root.
    param($Sandbox)
    Enable-DpiAwareness
    $passed = $false
    $moved = Join-Path $Sandbox.Root 'moved'
    $movedAway = Join-Path $Sandbox.Root 'moved-away'
    $oldDb = Join-Path $Sandbox.DataPath 'Todo2026.db'
    $process = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $process
        Set-Foreground -Process $process
        [void](Find-ByAutomationId -Process $process -AutomationId 'Backlog.EmptyState')

        New-ItemViaKeys -Process $process -Title 'Keep me'
        Add-TagsViaTagBar -Process $process -Names @('home')
        Save-AndCloseItemPage -Process $process
        Wait-CardTitles -Process $process -Expected @('Keep me')

        Open-PageByKeys -Process $process -Keys '^3' -PageId 'Page.Settings'
        $process.Refresh()
        $window = $process.MainWindowHandle
        Wait-ElementValue -Process $process -AutomationId 'Settings.DataPath' -Expected $Sandbox.DataPath

        # 2b: the current Data Path (with a trailing "\") and a folder inside it are refused; settings.yaml stays as it is.
        $settingsBefore = (Get-FileHash -LiteralPath $Sandbox.SettingsFile -Algorithm SHA256).Hash
        Submit-DataPath -Process $process -Folder ($Sandbox.DataPath + '\') -Root $Sandbox.Root
        Assert-DataPathRefused -Process $process -Cause 'is the current Data Path'
        $inside = Join-Path $Sandbox.DataPath 'Sub'
        Submit-DataPath -Process $process -Folder $inside -Root $Sandbox.Root
        Assert-DataPathRefused -Process $process -Cause 'inside the current Data Path'
        if (Test-Path -LiteralPath $inside) { throw "the refused folder '$inside' was left behind" }
        Assert-StaysAbsent -Process $process -AutomationId 'Dialog.Overlay' -Seconds 1
        $settingsAfter = (Get-FileHash -LiteralPath $Sandbox.SettingsFile -Algorithm SHA256).Hash
        if ($settingsBefore -ne $settingsAfter) { throw 'settings.yaml changed after two refused Data Paths' }

        # 3 to 7: an empty folder asks "Move data?" naming both folders; Enter on the focused Move moves everything.
        Submit-DataPath -Process $process -Folder $moved -Root $Sandbox.Root
        [void](Wait-NameText -Process $process -AutomationId 'ConfirmDialog.Heading' -Text 'Move data?')
        [void](Wait-NameText -Process $process -AutomationId 'ConfirmDialog.Message' -Text "Todo2026 will move all its data from $($Sandbox.DataPath) to $moved.")
        Wait-Focus -AutomationId 'ConfirmDialog.Confirm'
        Send-Keys -Process $process -Keys '{ENTER}'
        $newDb = Join-Path $moved 'Todo2026.db'
        $deadline = (Get-Date).AddSeconds(30)
        while ((Test-Path -LiteralPath $oldDb) -or -not (Test-Path -LiteralPath $newDb)) {
            if ((Get-Date) -ge $deadline) {
                throw "30 seconds after Move: old store present $(Test-Path -LiteralPath $oldDb), new store present $(Test-Path -LiteralPath $newDb)"
            }
            Start-Sleep -Milliseconds 200
        }
        Wait-Gone -Process $process -AutomationId 'BusyDialog.Heading' -TimeoutSeconds 15
        Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
        Wait-Shown -Process $process -AutomationId 'Page.Settings'
        $process.Refresh()
        if ($process.MainWindowHandle -ne $window) { throw "the move opened another window (handle $($process.MainWindowHandle), was $window)" }
        if (-not (Get-IsSelected (Find-ByAutomationId -Process $process -AutomationId 'Nav.Settings'))) { throw 'Nav.Settings is not the active entry after the move' }
        Wait-ElementValue -Process $process -AutomationId 'Settings.DataPath' -Expected $moved
        Assert-SettingsNames -Sandbox $Sandbox -Folder $moved

        Open-PageByKeys -Process $process -Keys '^1' -PageId 'Page.Backlog'
        Wait-CardTitles -Process $process -Expected @('Keep me')
        Wait-TagNames -Process $process -AutomationId 'Card.TagBadge' -Expected @('home')
        $process = Restart-Todo2026 -Process $process -Sandbox $Sandbox
        Set-Foreground -Process $process
        Wait-CardTitles -Process $process -Expected @('Keep me')
        Wait-TagNames -Process $process -AutomationId 'Card.TagBadge' -Expected @('home')
        if (Test-Path -LiteralPath $oldDb) { throw 'the old Data Path holds a store again after the restart' }

        # SETT-04: the moved folder is renamed while the app is closed; the next start is the unavailable flow.
        Stop-Todo2026 -Process $process
        Rename-Item -LiteralPath $moved -NewName 'moved-away'
        $process = Start-Todo2026 -Sandbox $Sandbox
        Wait-MainWindow -Process $process
        Set-Foreground -Process $process
        [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Settings')
        [void](Find-ByAutomationId -Process $process -AutomationId 'Settings.DataPathStatus')
        Wait-Enabled -Process $process -AutomationId 'Nav.Backlog' -Enabled $false
        Wait-Enabled -Process $process -AutomationId 'Nav.Archive' -Enabled $false

        # 3b: the renamed folder holds the data and is taken as it is, without any question and without a move.
        Submit-DataPath -Process $process -Folder $movedAway -Root $Sandbox.Root
        Assert-StaysAbsent -Process $process -AutomationId 'Dialog.Overlay' -Seconds 1
        Wait-Enabled -Process $process -AutomationId 'Nav.Backlog' -Enabled $true
        Wait-Enabled -Process $process -AutomationId 'Nav.Archive' -Enabled $true
        Assert-SettingsNames -Sandbox $Sandbox -Folder $movedAway
        Open-PageByKeys -Process $process -Keys '^1' -PageId 'Page.Backlog'
        Wait-CardTitles -Process $process -Expected @('Keep me')
        Wait-TagNames -Process $process -AutomationId 'Card.TagBadge' -Expected @('home')
        if (Test-Path -LiteralPath $moved) { throw "the unavailable folder '$moved' was created again" }
        $passed = $true
    }
    finally {
        Stop-ScenarioProcess -Process $process -Passed $passed
    }
}

# --- Phase 6 helpers: the keyboard audit -------------------------------------------------

function Get-FocusedElement {
    # The keyboard-focused element, waited for while UI Automation cannot read it.
    $deadline = (Get-Date).AddSeconds(5)
    while ($true) {
        try {
            $focused = [System.Windows.Automation.AutomationElement]::FocusedElement
            [void]$focused.Current.AutomationId
            return $focused
        }
        catch [System.Windows.Automation.ElementNotAvailableException] {
            if ((Get-Date) -ge $deadline) { throw }
            Start-Sleep -Milliseconds 100
        }
    }
}

function Send-TabUntil {
    # Presses Tab until the focused element has the id (and the Name, when one is given). At least one Tab is pressed, so the
    # element is proven to be a Tab stop. The failure lists the stops it passed.
    param($Process, [string]$AutomationId, [string]$Name = '', [int]$Max = 60)
    $stops = New-Object System.Collections.Generic.List[string]
    for ($press = 1; $press -le $Max; $press++) {
        Send-Keys -Process $Process -Keys '{TAB}'
        $current = (Get-FocusedElement).Current
        if ($current.AutomationId -ceq $AutomationId -and ($Name -eq '' -or $current.Name -ceq $Name)) { return }
        $stops.Add("$($current.AutomationId)[$($current.Name)]")
    }
    $wanted = if ($Name -eq '') { "'$AutomationId'" } else { "'$AutomationId' named '$Name'" }
    throw "Tab did not reach $wanted in $Max presses; it passed: $($stops -join ', ')"
}

function Assert-NeverFocused {
    # Walks one full Tab cycle (until the first stop comes round again) and fails when one of the ids takes the focus.
    # Returns the ids of the stops of the cycle.
    param($Process, [string[]]$AutomationIds, [int]$Tabs = 60)
    $stops = New-Object System.Collections.Generic.List[string]
    $first = $null
    for ($press = 1; $press -le $Tabs; $press++) {
        Send-Keys -Process $Process -Keys '{TAB}'
        $focused = Get-FocusedElement
        $id = [string]$focused.Current.AutomationId
        $key = $focused.GetRuntimeId() -join '.'
        if ($AutomationIds -ccontains $id) { throw "Tab reached '$id', which must not be a stop here (after: $($stops -join ', '))" }
        if ($null -eq $first) { $first = $key }
        elseif ($key -ceq $first) { return , @($stops.ToArray()) }
        $stops.Add($id)
    }
    throw "the Tab cycle did not come round in $Tabs presses; it passed: $($stops -join ', ')"
}

function Fail-Audit {
    # A finding of the keyboard audit (D-29). The runner prints it as "FAIL KeyboardAudit: <page>: <action id>: <expected>".
    param([string]$Page, [string]$ActionId, [string]$Expected)
    throw "${Page}: ${ActionId}: ${Expected}"
}

function Invoke-AuditStep {
    # Runs one step of the checklist; whatever fails in it is reported with the page, the action id and what was expected.
    param([string]$Page, [string]$ActionId, [string]$Expected, [scriptblock]$Step)
    try { & $Step }
    catch {
        Fail-Audit -Page $Page -ActionId $ActionId -Expected "$Expected (script line $($_.InvocationInfo.ScriptLineNumber): $($_.Exception.Message))"
    }
}

$Scenarios['KeyboardAudit'] = {
    # The keyboard audit of D-29 (UI-06, UI-07): the per-page checklist of KeyboardAuditChecklist with real keys only, no click
    # anywhere. The only LINK that is opened points to a missing file, refused before anything is launched (T-06-57), and no
    # common dialog is opened.
    param($Sandbox)
    Enable-DpiAwareness
    $passed = $false
    $missing = 'C:\Todo2026-smoke-missing\nothing.txt'
    $scheduled = 'Scheduled. Click to set it back to open.'
    $open = 'Open. Click to schedule it.'
    $process = Start-Todo2026 -Sandbox $Sandbox
    try {
        Wait-MainWindow -Process $process
        Set-Foreground -Process $process
        [void](Find-ByAutomationId -Process $process -AutomationId 'Backlog.EmptyState')

        # --- BACKLOG ---
        $at = 'BACKLOG'
        Invoke-AuditStep $at 'Backlog.CreateItem' 'Ctrl+N opens the capture dialog with the caret in Title' {
            Send-Keys -Process $process -Keys '^n'
            Wait-Focus -AutomationId 'Capture.Title'
        }
        Invoke-AuditStep $at 'Backlog.CreateItem:Confirm' 'Enter in the Title creates the ITEM and opens its page' {
            Send-Text -Process $process -Text 'Audit item'
            Send-Keys -Process $process -Keys '{ENTER}'
            [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Item')
            Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
            Start-Sleep -Milliseconds 500
        }
        Invoke-AuditStep $at 'EditItem.Close' 'Esc returns to the BACKLOG, which lists the ITEM' {
            Send-Keys -Process $process -Keys '{ESC}'
            [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Backlog')
            Wait-Gone -Process $process -AutomationId 'Page.Item'
            Wait-CardTitles -Process $process -Expected @('Audit item')
        }
        Invoke-AuditStep $at 'Backlog.OpenEditItem' 'Tab reaches the card, Enter opens the ITEM, Esc comes back' {
            Send-TabUntil -Process $process -AutomationId 'Backlog.Card' -Name 'Audit item'
            Send-Keys -Process $process -Keys '{ENTER}'
            [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Item')
            Wait-ElementValue -Process $process -AutomationId 'ItemPage.Title' -Expected 'Audit item'
            Start-Sleep -Milliseconds 500
            Send-Keys -Process $process -Keys '{ESC}'
            [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Backlog')
            Wait-Gone -Process $process -AutomationId 'Page.Item'
        }
        # The Status button reports no ItemStatus: its Name (the tooltip) says which Status the ITEM has.
        Invoke-AuditStep $at 'Backlog.ToggleStatus' 'Tab reaches the Status button and Space schedules the ITEM' {
            Send-TabUntil -Process $process -AutomationId 'Card.Toggle'
            [void](Wait-NameText -Process $process -AutomationId 'Card.Toggle' -Text $open)
            # SendKeys has no {SPACE} keyword: a space is sent as itself.
            Send-Keys -Process $process -Keys ' '
            [void](Wait-NameText -Process $process -AutomationId 'Card.Toggle' -Text $scheduled)
        }
        Invoke-AuditStep $at 'Undo' 'Ctrl+Z restores the Status without a question' {
            Send-Keys -Process $process -Keys '^z'
            Assert-StaysAbsent -Process $process -AutomationId 'Dialog.Overlay' -Seconds 1
            [void](Wait-NameText -Process $process -AutomationId 'Card.Toggle' -Text $open)
        }
        Invoke-AuditStep $at 'Redo' 'Ctrl+Y schedules it again without a question' {
            Send-Keys -Process $process -Keys '^y'
            Assert-StaysAbsent -Process $process -AutomationId 'Dialog.Overlay' -Seconds 1
            [void](Wait-NameText -Process $process -AutomationId 'Card.Toggle' -Text $scheduled)
        }
        Invoke-AuditStep $at 'Undo' 'Ctrl+Z restores the Status again' {
            Send-Keys -Process $process -Keys '^z'
            [void](Wait-NameText -Process $process -AutomationId 'Card.Toggle' -Text $open)
        }
        Invoke-AuditStep $at 'Backlog.ArchiveOrDelete' 'Tab reaches Archive/Delete and Enter shows the dialog with Archive focused' {
            Send-TabUntil -Process $process -AutomationId 'Card.ArchiveDelete'
            Send-Keys -Process $process -Keys '{ENTER}'
            Wait-Shown -Process $process -AutomationId 'ArchiveDialog.Archive'
            Wait-Focus -AutomationId 'ArchiveDialog.Archive'
        }
        Invoke-AuditStep $at 'Backlog.ArchiveOrDelete:Cancel' 'Esc closes the dialog and the ITEM stays' {
            Send-Keys -Process $process -Keys '{ESC}'
            Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
            Wait-CardTitles -Process $process -Expected @('Audit item')
        }

        # --- ITEM PAGE, editable ---
        $at = 'ITEM PAGE (editable)'
        Invoke-AuditStep $at 'Backlog.OpenEditItem' 'Enter on the focused card opens the ITEM PAGE' {
            Send-TabUntil -Process $process -AutomationId 'Backlog.Card' -Name 'Audit item'
            Send-Keys -Process $process -Keys '{ENTER}'
            [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Item')
            Wait-Gone -Process $process -AutomationId 'Nav.Backlog'
            Start-Sleep -Milliseconds 500
        }
        Invoke-AuditStep $at 'EditItem.EditPriority' 'Enter opens the Priority popup, Down and Enter choose High' {
            Send-TabUntil -Process $process -AutomationId 'ItemPage.Priority'
            [void](Wait-ItemStatus -Process $process -AutomationId 'ItemPage.Priority' -Pattern 'Medium')
            Send-Keys -Process $process -Keys '{ENTER}'
            [void](Find-InProcess -Process $process -AutomationId 'ItemPage.Priority.Highest')
            Wait-Focus -AutomationId 'ItemPage.Priority.Highest'
            Send-Keys -Process $process -Keys '{DOWN}'
            Wait-Focus -AutomationId 'ItemPage.Priority.High'
            Send-Keys -Process $process -Keys '{ENTER}'
            Wait-AbsentInProcess -Process $process -AutomationId 'ItemPage.Priority.Highest'
            [void](Wait-ItemStatus -Process $process -AutomationId 'ItemPage.Priority' -Pattern 'High')
            Wait-Focus -AutomationId 'ItemPage.Priority'
        }
        Invoke-AuditStep $at 'EditItem.SetDeadline' 'Enter opens the calendar on today and Enter sets it' {
            Send-TabUntil -Process $process -AutomationId 'ItemPage.Deadline'
            Send-Keys -Process $process -Keys '{ENTER}'
            [void](Wait-FocusOnDay -Process $process)
            Send-Keys -Process $process -Keys '{ENTER}'
            Wait-AbsentInProcess -Process $process -AutomationId 'DateSelector.Calendar'
            $shownDate = Wait-ItemStatus -Process $process -AutomationId 'ItemPage.Deadline' -Pattern '?*'
            $date = [datetime]::MinValue
            if (-not [datetime]::TryParse($shownDate, [System.Globalization.CultureInfo]::CurrentCulture, [System.Globalization.DateTimeStyles]::None, [ref]$date) -or $date.Date -ne [datetime]::Today) {
                throw "the Deadline reads '$shownDate', expected today"
            }
        }
        Invoke-AuditStep $at 'EditItem.EditTitle' 'Ctrl+T focuses the Title' {
            Send-Keys -Process $process -Keys '^t'
            Wait-Focus -AutomationId 'ItemPage.Title'
        }
        Invoke-AuditStep $at 'EditItem.AddTag' 'Tab reaches the tag entry and "#kb " adds the TAG' {
            Send-TabUntil -Process $process -AutomationId 'ItemPage.TagEntry'
            Send-Text -Process $process -Text '#kb '
            Wait-TagNames -Process $process -AutomationId 'ItemPage.TagBadge' -Expected @('kb')
        }
        Invoke-AuditStep $at 'EditItem.EditContent' 'Tab reaches the Contents; Shift+Tab, Space, Right and Enter color the selected text' {
            Send-TabUntil -Process $process -AutomationId 'ItemPage.Contents'
            Send-Text -Process $process -Text 'abc'
            $colorAttribute = [System.Windows.Automation.TextPattern]::ForegroundColorAttribute
            $before = Get-RangeAttribute -Element (Find-ByAutomationId -Process $process -AutomationId 'ItemPage.Contents') -Text 'abc' -Attribute $colorAttribute
            Send-Keys -Process $process -Keys '+{LEFT 3}'
            Send-Keys -Process $process -Keys '+{TAB}'
            Wait-Focus -AutomationId 'ItemPage.Contents.Background'
            Send-Keys -Process $process -Keys '+{TAB}'
            Wait-Focus -AutomationId 'ItemPage.Contents.TextColor'
            Send-Keys -Process $process -Keys ' '
            [void](Find-InProcess -Process $process -AutomationId 'ItemPage.Contents.Color.Indigo')
            Send-Keys -Process $process -Keys '{RIGHT}'
            Send-Keys -Process $process -Keys '{ENTER}'
            Wait-AbsentInProcess -Process $process -AutomationId 'ItemPage.Contents.Color.Indigo'
            Wait-Focus -AutomationId 'ItemPage.Contents'
            $after = Get-RangeAttribute -Element (Find-ByAutomationId -Process $process -AutomationId 'ItemPage.Contents') -Text 'abc' -Attribute $colorAttribute
            if ($after -isnot [int] -or $after -eq $before) { throw "the color of 'abc' reads '$after' (was '$before'), expected the chosen color" }
        }
        Invoke-AuditStep $at 'EditItem.AddLink:Manual' 'Tab reaches Add link; a caption, Tab, a target and Enter add the LINK' {
            if (Test-Path -LiteralPath $missing) { throw "'$missing' exists; the audit only opens a missing target" }
            Send-TabUntil -Process $process -AutomationId 'ItemPage.AddLink'
            Send-Keys -Process $process -Keys '{ENTER}'
            [void](Wait-NameText -Process $process -AutomationId 'LinkDialog.Heading' -Text 'Link')
            Wait-Focus -AutomationId 'LinkDialog.Caption'
            Send-Text -Process $process -Text 'Missing'
            Send-Keys -Process $process -Keys '{TAB}'
            Wait-Focus -AutomationId 'LinkDialog.Target'
            Send-Text -Process $process -Text $missing
            Wait-ElementValue -Process $process -AutomationId 'LinkDialog.Target' -Expected $missing
            Send-Keys -Process $process -Keys '{ENTER}'
            Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
            Wait-LinkCaptions -Process $process -Expected @('Missing')
        }
        Invoke-AuditStep $at 'EditItem.OpenLink' 'Enter on the focused LINK caption shows the refusal notice, dismissed by keyboard' {
            if (Test-Path -LiteralPath $missing) { throw "'$missing' exists; the audit only opens a missing target" }
            Send-TabUntil -Process $process -AutomationId 'ItemPage.Link.Open' -Name "Open LINK 'Missing'"
            Send-Keys -Process $process -Keys '{ENTER}'
            Wait-Shown -Process $process -AutomationId 'Banner.Title' -TimeoutSeconds 10
            [void](Wait-NameText -Process $process -AutomationId 'Banner.Title' -Text 'The link could not be opened')
            [void](Wait-NameText -Process $process -AutomationId 'Banner.Detail' -Text 'nothing.txt' -Contains)
            Send-TabUntil -Process $process -AutomationId 'Banner.Dismiss'
            Send-Keys -Process $process -Keys '{ENTER}'
            Wait-Gone -Process $process -AutomationId 'Banner.Title'
            [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Item')
        }
        Invoke-AuditStep $at 'EditItem.Save' 'Ctrl+S saves' {
            Wait-Enabled -Process $process -AutomationId 'ItemPage.Save' -Enabled $true
            Send-Keys -Process $process -Keys '^s'
            Wait-Enabled -Process $process -AutomationId 'ItemPage.Save' -Enabled $false
        }
        Invoke-AuditStep $at 'EditItem.Close' 'Esc returns to the BACKLOG without a question' {
            Send-Keys -Process $process -Keys '{ESC}'
            [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Backlog')
            Wait-Gone -Process $process -AutomationId 'Page.Item'
            Assert-StaysAbsent -Process $process -AutomationId 'UnsavedDialog.Heading' -Seconds 1
        }

        # --- ITEM PAGE, viewing (the ITEM is archived by keyboard first) ---
        $at = 'ITEM PAGE (viewing)'
        Invoke-AuditStep $at 'Backlog.ArchiveOrDelete:Archive' 'Enter on Archive/Delete, then Enter on the focused Archive, archives the ITEM' {
            Send-TabUntil -Process $process -AutomationId 'Card.ArchiveDelete'
            Send-Keys -Process $process -Keys '{ENTER}'
            Wait-Focus -AutomationId 'ArchiveDialog.Archive'
            Send-Keys -Process $process -Keys '{ENTER}'
            Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
            [void](Find-ByAutomationId -Process $process -AutomationId 'Backlog.EmptyState')
        }
        Invoke-AuditStep $at 'Dashboard.ShowArchive' 'Ctrl+2 shows the ARCHIVE PAGE' {
            Open-PageByKeys -Process $process -Keys '^2' -PageId 'Page.Archive'
            Wait-ArchiveCardTitles -Process $process -Expected @('Audit item')
        }
        Invoke-AuditStep $at 'Archive.OpenItem' 'Enter on the focused archive card opens the ITEM read only' {
            Send-TabUntil -Process $process -AutomationId 'Archive.Card' -Name 'Audit item'
            Send-Keys -Process $process -Keys '{ENTER}'
            [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Item')
            Wait-Shown -Process $process -AutomationId 'ItemPage.ReadOnly'
            Wait-Enabled -Process $process -AutomationId 'ItemPage.Save' -Enabled $false
            Start-Sleep -Milliseconds 500
        }
        Invoke-AuditStep $at 'EditItem.OpenLink' 'a full Tab cycle visits the LINK caption and no control that changes the ITEM' {
            $never = @('ItemPage.Save', 'ItemPage.Priority', 'ItemPage.TagEntry', 'ItemPage.AddLink', 'ItemPage.NewDocument',
                'ItemPage.Deadline', 'ItemPage.Deadline.Clear', 'ItemPage.Reminder', 'ItemPage.RemoveTag', 'ItemPage.Link.Edit',
                'ItemPage.Link.Remove', 'ItemPage.Contents.TextColor', 'ItemPage.Contents.Background')
            $cycle = Assert-NeverFocused -Process $process -AutomationIds $never
            if ($cycle -cnotcontains 'ItemPage.Link.Open') { throw "the Tab cycle did not visit the LINK caption; it visited: $($cycle -join ', ')" }
        }
        Invoke-AuditStep $at 'EditItem.Save' 'Ctrl+S changes nothing on a viewed ITEM' {
            Send-Keys -Process $process -Keys '^s'
            Assert-StaysAbsent -Process $process -AutomationId 'Dialog.Overlay' -Seconds 1
            Assert-StaysAbsent -Process $process -AutomationId 'Banner.Title' -Seconds 1
            Wait-Shown -Process $process -AutomationId 'ItemPage.ReadOnly'
            Wait-ElementValue -Process $process -AutomationId 'ItemPage.Title' -Expected 'Audit item'
            Wait-Enabled -Process $process -AutomationId 'ItemPage.Save' -Enabled $false
        }
        Invoke-AuditStep $at 'EditItem.Close' 'Esc returns to the ARCHIVE without a question' {
            Send-Keys -Process $process -Keys '{ESC}'
            [void](Find-ByAutomationId -Process $process -AutomationId 'Page.Archive')
            Wait-Gone -Process $process -AutomationId 'Page.Item'
            Assert-StaysAbsent -Process $process -AutomationId 'Dialog.Overlay' -Seconds 1
            Wait-ArchiveCardTitles -Process $process -Expected @('Audit item')
        }

        # --- ARCHIVE ---
        $at = 'ARCHIVE'
        Invoke-AuditStep $at 'Archive.Filter' 'Tab reaches the filter field and Enter applies the text' {
            Wait-Enabled -Process $process -AutomationId 'Archive.SortBy.Relevance' -Enabled $false
            Send-TabUntil -Process $process -AutomationId 'Archive.FilterField'
            Send-Text -Process $process -Text 'audit'
            Send-Keys -Process $process -Keys '{ENTER}'
            Wait-Enabled -Process $process -AutomationId 'Archive.SortBy.Relevance' -Enabled $true
            Wait-ArchiveCardTitles -Process $process -Expected @('Audit item')
        }
        Invoke-AuditStep $at 'Archive.Filter:Clear' 'Esc empties the filter' {
            Send-Keys -Process $process -Keys '{ESC}'
            Wait-ElementValue -Process $process -AutomationId 'Archive.FilterField' -Expected ''
            Wait-Enabled -Process $process -AutomationId 'Archive.SortBy.Relevance' -Enabled $false
        }
        Invoke-AuditStep $at 'Archive.SortBy' 'without free text Right keeps the Archive date sort' {
            Send-TabUntil -Process $process -AutomationId 'Archive.SortBy.ArchiveDate'
            Send-Keys -Process $process -Keys '{RIGHT}'
            Wait-Focus -AutomationId 'Archive.SortBy.ArchiveDate'
            if (-not (Get-IsSelected (Find-ByAutomationId -Process $process -AutomationId 'Archive.SortBy.ArchiveDate'))) { throw 'Archive date is no longer selected' }
            if (Get-IsSelected (Find-ByAutomationId -Process $process -AutomationId 'Archive.SortBy.Relevance')) { throw 'Relevance is selected without free text' }
        }
        Invoke-AuditStep $at 'Archive.SortBy' 'with free text Right chooses Relevance and Left chooses Archive date' {
            Send-TabUntil -Process $process -AutomationId 'Archive.FilterField'
            Send-Text -Process $process -Text 'audit'
            Send-Keys -Process $process -Keys '{ENTER}'
            Wait-Enabled -Process $process -AutomationId 'Archive.SortBy.Relevance' -Enabled $true
            Send-TabUntil -Process $process -AutomationId 'Archive.SortBy.ArchiveDate'
            Send-Keys -Process $process -Keys '{RIGHT}'
            Wait-Focus -AutomationId 'Archive.SortBy.Relevance'
            if (-not (Get-IsSelected (Find-ByAutomationId -Process $process -AutomationId 'Archive.SortBy.Relevance'))) { throw 'Right did not choose Relevance' }
            Send-Keys -Process $process -Keys '{LEFT}'
            Wait-Focus -AutomationId 'Archive.SortBy.ArchiveDate'
            if (-not (Get-IsSelected (Find-ByAutomationId -Process $process -AutomationId 'Archive.SortBy.ArchiveDate'))) { throw 'Left did not choose Archive date' }
            Send-TabUntil -Process $process -AutomationId 'Archive.FilterField'
            Send-Keys -Process $process -Keys '{ESC}'
            Wait-ElementValue -Process $process -AutomationId 'Archive.FilterField' -Expected ''
            Wait-ArchiveCardTitles -Process $process -Expected @('Audit item')
        }
        Invoke-AuditStep $at 'Archive.ReopenItem' 'Tab reaches Reopen and Enter asks "Reopen ITEM?"' {
            Send-TabUntil -Process $process -AutomationId 'Archive.Card.Reopen'
            Send-Keys -Process $process -Keys '{ENTER}'
            [void](Wait-NameText -Process $process -AutomationId 'ConfirmDialog.Heading' -Text 'Reopen ITEM?')
            Wait-Focus -AutomationId 'ConfirmDialog.Confirm'
        }
        Invoke-AuditStep $at 'Archive.ReopenItem:Cancel' 'Esc closes the dialog and the ITEM stays archived' {
            Send-Keys -Process $process -Keys '{ESC}'
            Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
            Wait-ArchiveCardTitles -Process $process -Expected @('Audit item')
        }
        Invoke-AuditStep $at 'Archive.Export' 'Enter on Export opens the dialog, Tab cycles inside it, Esc closes it' {
            Send-TabUntil -Process $process -AutomationId 'Archive.Export'
            Send-Keys -Process $process -Keys '{ENTER}'
            Wait-Focus -AutomationId 'ExportDialog.Export'
            foreach ($stop in @('ExportDialog.From', 'ExportDialog.To', 'ExportDialog.Json', 'ExportDialog.Delete', 'ExportDialog.Cancel', 'ExportDialog.Export')) {
                Send-Keys -Process $process -Keys '{TAB}'
                Wait-Focus -AutomationId $stop
            }
            Send-Keys -Process $process -Keys '{ESC}'
            Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
            if ($null -ne (Find-SaveAsDialog -Process $process -TimeoutSeconds 1 -Optional)) { throw 'Esc on the export dialog opened Save As' }
        }

        # --- SETTINGS ---
        $at = 'SETTINGS'
        Invoke-AuditStep $at 'Dashboard.ShowSetting' 'Ctrl+3 shows the SETTINGS PAGE' {
            Open-PageByKeys -Process $process -Keys '^3' -PageId 'Page.Settings'
            Wait-TagNames -Process $process -AutomationId 'Settings.TagName' -Expected @('kb')
        }
        Invoke-AuditStep $at 'Settings.CreateNewTag' 'Ctrl+N, a name, Tab to the swatches, Right and Enter on a swatch create the TAG' {
            Send-Keys -Process $process -Keys '^n'
            [void](Wait-NameText -Process $process -AutomationId 'TagDialog.Heading' -Text 'New TAG')
            Wait-Focus -AutomationId 'TagDialog.Name'
            Send-Text -Process $process -Text 'kbtag'
            Send-Keys -Process $process -Keys '{TAB}'
            Wait-Focus -AutomationId 'TagDialog.Swatch'
            $firstSwatch = (Get-FocusedElement).Current.Name
            Send-Keys -Process $process -Keys '{RIGHT}'
            Wait-Focus -AutomationId 'TagDialog.Swatch'
            $nextSwatch = (Get-FocusedElement).Current.Name
            if ($nextSwatch -ceq $firstSwatch) { throw "Right left the focus on the swatch $firstSwatch" }
            Send-Keys -Process $process -Keys '{ENTER}'
            Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
            Wait-TagNames -Process $process -AutomationId 'Settings.TagName' -Expected @('kb', 'kbtag')
            $color = Wait-TagStatus -Process $process -AutomationId 'Settings.TagName' -Name 'kbtag' -Pattern '#*'
            if ($color -ne $nextSwatch) {
                Write-Host "NOTE KeyboardAudit: Settings.CreateNewTag: Enter on the focused swatch $nextSwatch created the TAG with $color (the color of the Hex field, not of the focused swatch)"
            }
        }
        Invoke-AuditStep $at 'Settings.EditTag' 'Tab reaches Edit TAG, Enter opens it, Space chooses a swatch, Esc discards' {
            $color = Wait-TagStatus -Process $process -AutomationId 'Settings.TagName' -Name 'kbtag' -Pattern '#*'
            Send-TabUntil -Process $process -AutomationId 'Settings.EditTag' -Name "Edit TAG 'kbtag'"
            Send-Keys -Process $process -Keys '{ENTER}'
            [void](Wait-NameText -Process $process -AutomationId 'TagDialog.Heading' -Text 'Edit TAG')
            Wait-Focus -AutomationId 'TagDialog.Name'
            Send-Keys -Process $process -Keys '{TAB}'
            Wait-Focus -AutomationId 'TagDialog.Swatch'
            Send-Keys -Process $process -Keys '{RIGHT}'
            Wait-Focus -AutomationId 'TagDialog.Swatch'
            $swatch = (Get-FocusedElement).Current.Name
            Send-Keys -Process $process -Keys ' '
            Wait-ElementValue -Process $process -AutomationId 'TagDialog.Hex' -Expected $swatch
            Send-Keys -Process $process -Keys '{ESC}'
            Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
            [void](Wait-TagStatus -Process $process -AutomationId 'Settings.TagName' -Name 'kbtag' -Pattern $color)
        }
        # Delete TAG asks only when a BACKLOG ITEM carries the TAG, so one is given the TAG first, by keyboard.
        Invoke-AuditStep $at 'EditItem.AddTag' 'a new BACKLOG ITEM takes the TAG kbtag by keyboard' {
            Open-PageByKeys -Process $process -Keys '^1' -PageId 'Page.Backlog'
            New-ItemViaKeys -Process $process -Title 'Tag carrier'
            Send-TabUntil -Process $process -AutomationId 'ItemPage.TagEntry'
            Send-Text -Process $process -Text '#kbtag '
            Wait-TagNames -Process $process -AutomationId 'ItemPage.TagBadge' -Expected @('kbtag')
            Save-AndCloseItemPage -Process $process
            Open-PageByKeys -Process $process -Keys '^3' -PageId 'Page.Settings'
        }
        Invoke-AuditStep $at 'Settings.DeleteTag' 'Tab reaches Delete TAG, Enter asks, Esc keeps the TAG' {
            Send-TabUntil -Process $process -AutomationId 'Settings.DeleteTag' -Name "Delete TAG 'kbtag'"
            Send-Keys -Process $process -Keys '{ENTER}'
            [void](Wait-NameText -Process $process -AutomationId 'ConfirmDialog.Heading' -Text 'Delete TAG?')
            Send-Keys -Process $process -Keys '{ESC}'
            Wait-Gone -Process $process -AutomationId 'Dialog.Overlay'
            Wait-TagNames -Process $process -AutomationId 'Settings.TagName' -Expected @('kb', 'kbtag')
        }
        Invoke-AuditStep $at 'Settings.ChangeDataPath' 'Enter in the unchanged Data Path field shows the refusal, dismissed by keyboard' {
            $settingsBefore = (Get-FileHash -LiteralPath $Sandbox.SettingsFile -Algorithm SHA256).Hash
            Send-TabUntil -Process $process -AutomationId 'Settings.DataPath'
            Wait-ElementValue -Process $process -AutomationId 'Settings.DataPath' -Expected $Sandbox.DataPath
            Send-Keys -Process $process -Keys '{ENTER}'
            Wait-Shown -Process $process -AutomationId 'Banner.Title' -TimeoutSeconds 10
            [void](Wait-NameText -Process $process -AutomationId 'Banner.Title' -Text 'The Data Path was not changed')
            [void](Wait-NameText -Process $process -AutomationId 'Banner.Detail' -Text 'is the current Data Path' -Contains)
            Send-TabUntil -Process $process -AutomationId 'Banner.Dismiss'
            Send-Keys -Process $process -Keys '{ENTER}'
            Wait-Gone -Process $process -AutomationId 'Banner.Title'
            $settingsAfter = (Get-FileHash -LiteralPath $Sandbox.SettingsFile -Algorithm SHA256).Hash
            if ($settingsBefore -ne $settingsAfter) { throw 'settings.yaml changed after the refused Data Path' }
        }
        $passed = $true
    }
    finally {
        Stop-ScenarioProcess -Process $process -Passed $passed
    }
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
        # Where the script stopped (the scenario step), for the one who reads the failure.
        Write-Host "  at script line $($_.InvocationInfo.ScriptLineNumber): $($_.InvocationInfo.Line.Trim())"
        Write-Host "  stack: $(($_.ScriptStackTrace -split "`n" | Select-Object -First 4) -join ' <- ')"
        Get-Process -Name 'Todo2026' -ErrorAction SilentlyContinue |
            Where-Object { $_.Path -like "$($sandbox.Root)*" } |
            ForEach-Object { $_.Kill() }
        exit 1
    }
}

Write-Host ('Scenarios run: ' + ($names -join ', '))
Write-Host 'SMOKE PASSED'
exit 0
