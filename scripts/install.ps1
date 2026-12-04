# Installs Todo2026 for the current user into <Folder>\Todo2026 and sets where its data is kept.
# Run again with the same folder to update: program files are overwritten, data is never moved or deleted.
# Windows PowerShell 5.1 compatible.
#
#   scripts\install.ps1 -Folder D:\Apps                      data in D:\Apps\Todo2026\Data
#   scripts\install.ps1 -Folder D:\Apps -DataFolder E:\Todo  data in E:\Todo
param(
    [Parameter(Mandatory = $true)][string]$Folder,
    [string]$DataFolder,
    # A published build to install as it is. Default: this repository, published again on every run.
    [string]$Source
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Fail([string]$reason) {
    Write-Host "INSTALL FAILED: $reason"
    exit 1
}

function Get-FullPath([string]$path) {
    # Relative paths are taken from the PowerShell location, not from the process folder.
    $full = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($path)
    return [System.IO.Path]::GetFullPath($full).TrimEnd('\')
}

try {
    if (-not $Source) {
        $Source = Join-Path $PSScriptRoot '..\artifacts\publish\win-x64'
        & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'publish.ps1')
        if ($LASTEXITCODE -ne 0) { Fail 'publish failed' }
    }
    $Source = Get-FullPath $Source
    if (-not (Test-Path -LiteralPath (Join-Path $Source 'Todo2026.exe'))) { Fail "no Todo2026.exe in $Source" }

    $installDir = Join-Path (Get-FullPath $Folder) 'Todo2026'
    $dataDir = if ($DataFolder) { Get-FullPath $DataFolder } else { Join-Path $installDir 'Data' }
    if ($installDir -eq $Source) { Fail 'the install folder is the build folder' }
    if ($dataDir -eq $installDir) { Fail 'the data folder must not be the program folder itself' }

    $exe = Join-Path $installDir 'Todo2026.exe'
    if (@(Get-Process -Name Todo2026 -ErrorAction SilentlyContinue).Count -gt 0) { Fail 'Todo2026 is running. Close it and run again.' }

    New-Item -ItemType Directory -Force -Path $installDir | Out-Null
    # The source's own Data folder, if any, is somebody's data and not part of the program.
    Get-ChildItem -LiteralPath $Source -Force | Where-Object { $_.Name -ne 'Data' } |
        Copy-Item -Destination $installDir -Recurse -Force
    New-Item -ItemType Directory -Force -Path $dataDir | Out-Null

    # Same rule as the application: a folder inside the program folder is stored relative to it, any other as absolute.
    $stored = $dataDir
    if ($dataDir.StartsWith($installDir + '\', [System.StringComparison]::OrdinalIgnoreCase)) {
        $stored = $dataDir.Substring($installDir.Length + 1)
    }
    $content = "dataPath: '" + $stored.Replace("'", "''") + "'`n"

    $settingsDir = Join-Path $env:APPDATA 'Todo2026'
    $settings = Join-Path $settingsDir 'settings.yaml'
    New-Item -ItemType Directory -Force -Path $settingsDir | Out-Null
    if ((Test-Path -LiteralPath $settings) -and ([System.IO.File]::ReadAllText($settings) -ne $content)) {
        $backup = "$settings.$(Get-Date -Format 'yyyyMMdd-HHmmss').bak"
        Copy-Item -LiteralPath $settings -Destination $backup
        Write-Host "Previous settings saved as $backup"
    }
    [System.IO.File]::WriteAllText($settings, $content, (New-Object System.Text.UTF8Encoding($false)))

    Write-Host "INSTALL PASSED"
    Write-Host "Program: $exe"
    Write-Host "Data:    $dataDir"
    exit 0
}
catch {
    Fail $_.Exception.Message
}
