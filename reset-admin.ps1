$ErrorActionPreference='Stop'
$workspaceRoot=$PSScriptRoot
$published=Join-Path $workspaceRoot 'artifacts/release/App_Data/daftar.db'
$original=Join-Path $workspaceRoot 'DaftarMan/App_Data/daftar.db'
$database=if(Test-Path -LiteralPath $published){$published}else{$original}
if(!(Test-Path -LiteralPath $database)){throw 'Existing database not found. No changes made.'}
$runtime=Join-Path $workspaceRoot '.dotnet/dotnet.exe'
if(!(Test-Path -LiteralPath $runtime)){$runtime='dotnet'}
& $runtime (Join-Path $workspaceRoot 'artifacts/admin-recovery/AdminRecovery.dll') $database
if($LASTEXITCODE -ne 0){throw 'Password was not reset. Read the message above and retry.'}
