# Self-contained win-x64 publish of Todo2026 plus output assertions.
# Windows PowerShell 5.1 compatible.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$env:PATH = "$env:ProgramFiles\dotnet;$env:PATH"
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
Set-Location $repoRoot

# Files that must exist in the publish output. Later plans append to this list.
$expectedFiles = @(
    'Todo2026.exe',
    'Todo2026.dll',
    'Todo2026.Core.dll',
    'LiteDB.dll',
    'YamlDotNet.dll',
    'CommunityToolkit.Mvvm.dll',
    'coreclr.dll',
    'hostfxr.dll',
    'PresentationFramework.dll',
    'LICENSE-Inter.txt',
    # Outlook email conversion (D-20) and the licences of everything it ships.
    'MsgReader.dll',
    'MimeKitLite.dll',
    'OpenMcdf.dll',
    'UtfUnknown.dll',
    'RtfPipe.dll',
    'Microsoft.IO.RecyclableMemoryStream.dll',
    'Microsoft.Maui.Graphics.dll',
    # DOCX export of the ARCHIVE (D-16).
    'DocumentFormat.OpenXml.dll',
    'DocumentFormat.OpenXml.Framework.dll',
    'THIRD-PARTY-LICENSES.txt'
)

function Fail([string]$reason) {
    Write-Host "PUBLISH FAILED: $reason"
    exit 1
}

try {
    $outDir = Join-Path $repoRoot 'artifacts\publish\win-x64'
    # A published copy used in place keeps its data in Data beside the executable (the default Data Path): never delete it.
    $dataDir = Join-Path $outDir 'Data'
    if (Test-Path -LiteralPath $dataDir) {
        Fail "$dataDir exists and may hold your Todo2026 data. Nothing was deleted. Move that folder elsewhere, then publish again."
    }
    if (Test-Path -LiteralPath $outDir) {
        Remove-Item -LiteralPath $outDir -Recurse -Force
    }

    & dotnet publish src/Todo2026.App/Todo2026.App.csproj -c Release -r win-x64 --self-contained true -o artifacts/publish/win-x64 --nologo
    if ($LASTEXITCODE -ne 0) {
        Fail "dotnet publish exited with code $LASTEXITCODE"
    }

    foreach ($file in $expectedFiles) {
        if (-not (Test-Path -LiteralPath (Join-Path $outDir $file))) {
            Fail "missing expected file $file in $outDir"
        }
    }

    # SatelliteResourceLanguages is en: no package may publish translated resources (MsgReader ships 17 languages).
    $satellites = @(Get-ChildItem -LiteralPath $outDir -Recurse -Filter 'MsgReader.resources.dll' -ErrorAction SilentlyContinue)
    if ($satellites.Count -gt 0) {
        Fail "satellite resources published: $($satellites[0].FullName)"
    }

    $wpfGfx = @(Get-ChildItem -LiteralPath $outDir -Filter 'wpfgfx*.dll' -ErrorAction SilentlyContinue)
    if ($wpfGfx.Count -lt 1) {
        Fail "no wpfgfx*.dll in $outDir"
    }

    $runtimeConfig = Join-Path $outDir 'Todo2026.runtimeconfig.json'
    if (-not (Test-Path -LiteralPath $runtimeConfig)) {
        Fail "missing Todo2026.runtimeconfig.json in $outDir"
    }
    if (-not ((Get-Content -LiteralPath $runtimeConfig -Raw) -match 'includedFrameworks')) {
        Fail 'Todo2026.runtimeconfig.json does not contain includedFrameworks (not self-contained)'
    }

    Write-Host 'PUBLISH PASSED'
    exit 0
}
catch {
    Fail $_.Exception.Message
}
