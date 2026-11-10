Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$env:PATH = "$env:ProgramFiles\dotnet;$env:PATH"
Set-Location (Join-Path $PSScriptRoot '..')

dotnet build Todo2026.slnx -c Debug --nologo
if ($LASTEXITCODE -ne 0) {
    Write-Output 'VERIFY FAILED: build'
    exit 1
}

dotnet test tests/Todo2026.Tests/Todo2026.Tests.csproj -c Debug --nologo
if ($LASTEXITCODE -ne 0) {
    Write-Output 'VERIFY FAILED: test'
    exit 1
}

Write-Output 'VERIFY PASSED'
exit 0
