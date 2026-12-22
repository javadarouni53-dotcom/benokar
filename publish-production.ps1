param([string]$Output = 'artifacts/production-20261103')
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$sdk = Join-Path $root '.dotnet/dotnet.exe'
if (!(Test-Path -LiteralPath $sdk)) { $sdk = 'dotnet' }
$env:DOTNET_CLI_HOME = Join-Path $root '.dotnet-home'
$env:NUGET_PACKAGES = Join-Path $root '.nuget'
$sqlSettings = Join-Path $root 'artifacts/iis-sql.clixml'
$sqlConnection = $null
if (Test-Path -LiteralPath $sqlSettings) {
    $storedConnection = Import-Clixml -LiteralPath $sqlSettings
    if ($storedConnection -isnot [Security.SecureString] -or $storedConnection.Length -eq 0) {
        throw 'The local IIS SQL configuration must contain a non-empty secure string.'
    }
    $sqlConnection = [Net.NetworkCredential]::new('', $storedConnection).Password
}
$target = [IO.Path]::GetFullPath((Join-Path $root $Output))
if (!$target.StartsWith(([IO.Path]::GetFullPath($root).TrimEnd('\')+'\'), [StringComparison]::OrdinalIgnoreCase)) { throw 'Output must be inside workspace.' }
if (Test-Path -LiteralPath $target) { throw 'Use a new output directory; existing packages are preserved.' }
$app = Join-Path $target 'app'
$db = Join-Path $target 'database'
New-Item -ItemType Directory -Path $app,$db | Out-Null
& $sdk publish (Join-Path $root 'DaftarMan/DaftarMan.csproj') -c Release -p:ProductionRelease=true --no-restore -o $app
if ($LASTEXITCODE -ne 0) { throw 'Production publish failed.' }
# Both configuration files are production-only in this distribution.
Copy-Item -LiteralPath (Join-Path $app 'appsettings.Production.json') -Destination (Join-Path $app 'appsettings.json') -Force
$schema = & $sdk (Join-Path $app 'DaftarMan.dll') --schema --Database:Provider SqlServer --Database:Initialize false --ConnectionStrings:Default 'Server=localhost;Database=DaftarMan;Integrated Security=True;Encrypt=True;TrustServerCertificate=False' --Storage:Path (Join-Path $target 'schema-work')
if ($LASTEXITCODE -ne 0) { throw 'Schema generation failed.' }
$schema | Set-Content -LiteralPath (Join-Path $db '01-create-empty-database-schema.sql') -Encoding utf8
# Schema mode only creates empty storage directories; keep them outside the handoff.
$work = Join-Path $target 'schema-work'
if (Test-Path -LiteralPath $work) { Remove-Item -LiteralPath $work -Recurse -Force }
[xml]$web = Get-Content -LiteralPath (Join-Path $app 'web.config')
$asp = $web.configuration.location.'system.webServer'.aspNetCore
$variables = $web.CreateElement('environmentVariables')
$variable = $web.CreateElement('environmentVariable')
$variable.SetAttribute('name','ASPNETCORE_ENVIRONMENT'); $variable.SetAttribute('value','Production')
$variables.AppendChild($variable) | Out-Null; $asp.AppendChild($variables) | Out-Null
$web.Save((Join-Path $app 'web.config'))
if ($sqlConnection) {
    $productionSettings = Join-Path $app 'appsettings.Production.json'
    $settings = Get-Content -LiteralPath $productionSettings -Raw | ConvertFrom-Json
    $settings.ConnectionStrings.Default = $sqlConnection
    $settings | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $productionSettings -Encoding utf8
}
Copy-Item -LiteralPath (Join-Path $root 'deployment/PRODUCTION-IT.md') -Destination $target
$forbidden = Get-ChildItem -LiteralPath $app -Recurse -File | Where-Object { $_.Name -match '(?i)(^lab\.|launch|\.pdb$|\.db$|\.sqlite$|testhost|DaftarMan.Tests)' -or $_.FullName -match '[\\/]App_Data[\\/]' }
if ($forbidden) { throw ('Unexpected release files: '+($forbidden.FullName -join ', ')) }
Get-ChildItem -LiteralPath $target -Recurse -File | ForEach-Object { '{0}  {1}' -f (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash, $_.FullName.Substring($target.Length+1) } | Set-Content (Join-Path $target 'SHA256SUMS.txt')
Compress-Archive -Path (Join-Path $target '*') -DestinationPath ($target+'.zip') -CompressionLevel Optimal
Write-Output ('Production package: '+$target+'.zip')
