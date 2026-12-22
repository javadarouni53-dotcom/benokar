$ErrorActionPreference = 'Stop'
$taskRoot = $PSScriptRoot
$sdk = Join-Path $taskRoot '.dotnet\dotnet.exe'
if (-not (Test-Path -LiteralPath $sdk)) { $sdk = 'dotnet' }
$env:DOTNET_CLI_HOME = Join-Path $taskRoot '.dotnet-home'
$env:NUGET_PACKAGES = Join-Path $taskRoot '.nuget'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
if (-not $env:Bootstrap__Password) {
    $securePassword = Read-Host 'Set initial admin password (10+ chars, uppercase, lowercase, digit, symbol)' -AsSecureString
    $env:Bootstrap__Password = [System.Net.NetworkCredential]::new('', $securePassword).Password
}
Push-Location (Join-Path $taskRoot 'DaftarMan')
try {
    & $sdk restore --configfile (Join-Path $taskRoot 'NuGet.Config')
    if ($LASTEXITCODE -ne 0) { throw 'Restore failed' }
    & $sdk run --no-restore --urls http://localhost:5080
} finally { Pop-Location; Remove-Item Env:\Bootstrap__Password -ErrorAction SilentlyContinue }
