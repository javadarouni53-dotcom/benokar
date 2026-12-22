param([int]$Port=5080, [string]$DataFile='', [switch]$NoBrowser)
$ErrorActionPreference='Stop'
$packageRoot=$PSScriptRoot
if(!(Test-Path -LiteralPath (Join-Path $packageRoot 'DaftarMan.dll'))){throw 'DaftarMan.dll is missing. Extract the entire ZIP before running launch-local.cmd.'}
$runtimeCandidates=@((Join-Path $packageRoot '.dotnet/dotnet.exe'),(Join-Path $packageRoot '../../.dotnet/dotnet.exe'),'dotnet')
$runtime=$null
foreach($candidate in $runtimeCandidates){
 if((Test-Path -LiteralPath $candidate) -or (Get-Command $candidate -ErrorAction SilentlyContinue)){
  $available=& $candidate --list-runtimes 2>$null
  if($available -match 'Microsoft.AspNetCore.App 10\.'){$runtime=$candidate;break}
 }
}
if(!$runtime){throw 'ASP.NET Core Runtime 10 is required. Install it, then run launch-local.cmd again.'}
$env:ASPNETCORE_ENVIRONMENT='Development'
$env:DOTNET_ENVIRONMENT='Development'
$env:Database__Provider='Sqlite'
$env:Database__Initialize='true'
if(!$DataFile){
 $DataFile=Join-Path $packageRoot 'App_Data/daftar.db'
 $workspaceRoot=[System.IO.Path]::GetFullPath((Join-Path $packageRoot '../..'))
 $existing=Join-Path $workspaceRoot 'DaftarMan/App_Data/daftar.db'
 if(!(Test-Path -LiteralPath $DataFile) -and (Test-Path -LiteralPath (Join-Path $workspaceRoot 'DaftarMan.sln')) -and (Test-Path -LiteralPath $existing)){
  $DataFile=$existing
  Write-Host 'Using the existing workspace database. Sign in with your existing username and password.'
 }
}
$env:ConnectionStrings__Default='Data Source='+[System.IO.Path]::GetFullPath($DataFile)
if(!(Test-Path -LiteralPath $DataFile) -and !$env:Bootstrap__Password){
 $secret=Read-Host 'Set initial admin password (10+ chars, upper/lowercase, digit, symbol)' -AsSecureString
 $env:Bootstrap__Password=[System.Net.NetworkCredential]::new('',$secret).Password
}
$logs=Join-Path $packageRoot 'App_Data/logs';New-Item -ItemType Directory -Path $logs -Force | Out-Null
$logFile=Join-Path $logs ('local-'+(Get-Date -Format 'yyyyMMdd-HHmmss')+'.log')
Write-Host "Open http://localhost:$Port . Keep this window open. Log: $logFile"
if(!$NoBrowser){Start-Process "http://localhost:$Port"}
Push-Location $packageRoot
try{ & $runtime (Join-Path $packageRoot 'DaftarMan.dll') --urls "http://localhost:$Port" 2>&1 | Tee-Object -FilePath $logFile; if($LASTEXITCODE -ne 0){throw "Application stopped. See $logFile"} }
finally{Pop-Location;Remove-Item Env:\Bootstrap__Password -ErrorAction SilentlyContinue}
