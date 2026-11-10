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

# --- Runner -----------------------------------------------------------------

if ($Scenario -eq 'All') {
    $names = @($Scenarios.Keys)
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

Write-Host 'SMOKE PASSED'
exit 0
