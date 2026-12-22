param([switch]$Server,[switch]$NoBrowser,[switch]$Verification)
$ErrorActionPreference='Stop'
$labFolder=Join-Path $PSScriptRoot 'artifacts/current-lab'
$dll=Join-Path $labFolder 'release/DaftarMan.dll'
$url='http://127.0.0.1:5082'
if(!(Test-Path -LiteralPath $dll)){throw 'The current lab release is missing. Do not run the old project.'}
if(!$Server){
 $identity=$null
 try{$identity=Invoke-RestMethod -Uri ($url+'/Lab/Identity') -TimeoutSec 2}catch{}
 if($identity){
  $hashAlgorithm=[Security.Cryptography.SHA256]::Create();$hashStream=[IO.File]::OpenRead($dll)
  try{$expected=([BitConverter]::ToString($hashAlgorithm.ComputeHash($hashStream))).Replace('-','')}finally{$hashStream.Dispose();$hashAlgorithm.Dispose()}
  $profile=if($Verification){'AcceptanceLabV2-verification'}else{'AcceptanceLabV2'}
  if($identity.marker -ne 'benokar-current-local-v2' -or $identity.build -ne $expected -or $identity.profile -ne $profile){throw 'A different lab is using port 5082. Close it before opening this version.'}
 }else{
  $arguments=@('-NoProfile','-ExecutionPolicy','Bypass','-File',('"'+$PSCommandPath+'"'),'-Server')
  if($Verification){$arguments+='-Verification'}
  Start-Process powershell.exe -WindowStyle Hidden -ArgumentList $arguments | Out-Null
  for($i=0;$i -lt 40;$i++){Start-Sleep -Milliseconds 500;try{$identity=Invoke-RestMethod -Uri ($url+'/Lab/Identity') -TimeoutSec 1;if($identity.marker -eq 'benokar-current-local-v2'){break}}catch{}}
  if(!$identity -or $identity.marker -ne 'benokar-current-local-v2'){throw 'Lab did not start. See artifacts/current-lab/lab.log. Port 5082 may be occupied.'}
 }
 if(!$NoBrowser){Start-Process ($url+'/Activities')}
 Write-Output ('BenoKar V17 review: '+$url+'/Activities')
 exit
}
$runtime=Join-Path $PSScriptRoot '.dotnet/dotnet.exe'
if(!(Test-Path -LiteralPath $runtime)){$runtime='dotnet'}
$env:DOTNET_CLI_HOME=Join-Path $PSScriptRoot '.dotnet-home'
$env:ASPNETCORE_ENVIRONMENT='AcceptanceLab'
$env:DOTNET_ENVIRONMENT='AcceptanceLab'
$env:Lab__Enabled='true'
$env:Lab__Instance='benokar-current-local-v2'
$env:Lab__Profile=if($Verification){'verification'}else{'user'}
& $runtime $dll 2>&1 | Tee-Object -FilePath (Join-Path $labFolder 'lab.log')
if($LASTEXITCODE -ne 0){throw 'Lab process stopped with an error.'}
