# Builds (if needed) and starts the Todo2026 app from the repository root.
# Usage: .\run            Debug build
#        .\run release    Release build
param([string]$Configuration = 'Debug')

$config = if ($Configuration -ieq 'release') { 'Release' } else { 'Debug' }
Push-Location $PSScriptRoot
try {
    dotnet run --project src\Todo2026.App\Todo2026.App.csproj -c $config --nologo
}
finally {
    Pop-Location
}
