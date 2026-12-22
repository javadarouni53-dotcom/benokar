$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$sqlSettings = Join-Path $root 'artifacts/iis-sql.clixml'
if (!(Test-Path -LiteralPath $sqlSettings -PathType Leaf)) {
    throw 'Missing local IIS SQL settings: artifacts/iis-sql.clixml'
}
$storedConnection = Import-Clixml -LiteralPath $sqlSettings
if ($storedConnection -isnot [Security.SecureString] -or $storedConnection.Length -eq 0) {
    throw 'The local IIS SQL configuration must contain a non-empty secure string.'
}

$sdk = Join-Path $root '.dotnet/dotnet.exe'
if (!(Test-Path -LiteralPath $sdk -PathType Leaf)) { $sdk = 'dotnet' }
$env:DOTNET_CLI_HOME = Join-Path $root '.dotnet-home'
$env:NUGET_PACKAGES = Join-Path $root '.nuget'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:DOTNET_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'http://localhost:5087'
$env:AllowedHosts = 'localhost'
$env:Database__Provider = 'SqlServer'
$env:Database__Initialize = 'false'
$env:Lab__Enabled = 'false'
$env:Storage__Path = Join-Path $root 'artifacts/sql-preview/storage'
$buildPath = Join-Path $root 'artifacts/sql-preview/build'

Push-Location (Join-Path $root 'DaftarMan')
try {
    & $sdk build DaftarMan.csproj --configuration Release --artifacts-path $buildPath
    if ($LASTEXITCODE -ne 0) { throw 'The SQL Server preview could not be built.' }
    $env:ConnectionStrings__Default = [Net.NetworkCredential]::new('', $storedConnection).Password
    Remove-Item Env:Bootstrap__Password -ErrorAction SilentlyContinue
    & $sdk run --project DaftarMan.csproj --configuration Release --artifacts-path $buildPath --no-build --no-launch-profile
    if ($LASTEXITCODE -ne 0) { throw 'The SQL Server preview stopped with an error.' }
} finally {
    Remove-Item Env:ConnectionStrings__Default -ErrorAction SilentlyContinue
    Pop-Location
}
