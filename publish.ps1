param([string]$Output='artifacts\release')
$ErrorActionPreference='Stop'
$sdk=Join-Path $PSScriptRoot '.dotnet\dotnet.exe'
if(!(Test-Path -LiteralPath $sdk)){$sdk='dotnet'}
$env:DOTNET_CLI_HOME=Join-Path $PSScriptRoot '.dotnet-home'
$env:NUGET_PACKAGES=Join-Path $PSScriptRoot '.nuget'
$destination=[System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot $Output))
$workspace=[System.IO.Path]::GetFullPath($PSScriptRoot).TrimEnd('\')+'\'
if(!$destination.StartsWith($workspace,[System.StringComparison]::OrdinalIgnoreCase) -or $destination -eq $workspace.TrimEnd('\')){throw 'Publish output must be a child directory inside this workspace.'}
$stamp=Get-Date -Format 'yyyyMMdd-HHmmss-fff'
$staging=$destination+'.staging-'+$stamp
& $sdk restore (Join-Path $PSScriptRoot 'DaftarMan/DaftarMan.csproj') --configfile (Join-Path $PSScriptRoot 'NuGet.Config')
if($LASTEXITCODE -ne 0){throw 'Restore failed; the previous release was not changed.'}
& $sdk publish (Join-Path $PSScriptRoot 'DaftarMan/DaftarMan.csproj') --no-restore -c Release -o $staging
if($LASTEXITCODE -ne 0){throw 'Publish failed; the previous release was not changed.'}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'README.md'),(Join-Path $PSScriptRoot 'VERIFICATION.md') -Destination $staging
Copy-Item -Path (Join-Path $PSScriptRoot 'deployment/*.sql'),(Join-Path $PSScriptRoot 'deployment/local/*') -Destination $staging
$backup=$destination+'.previous-'+$stamp
if(Test-Path -LiteralPath $destination){
 # A running release must be stopped before moving its executable or its data.
 foreach($file in Get-ChildItem -LiteralPath $destination -File -Recurse | Where-Object {$_.Extension -in '.dll','.exe','.db','.sqlite'}){
  try{$stream=[System.IO.File]::Open($file.FullName,'Open','ReadWrite','None');$stream.Dispose()}
  catch{throw "Release is in use. Stop it and retry. Previous release unchanged; complete new files are in $staging"}
 }
 $oldData=Join-Path $destination 'App_Data'
 if(Test-Path -LiteralPath $oldData){$stagedData=Join-Path $staging 'App_Data';New-Item -Path $stagedData -ItemType Directory -Force | Out-Null;Get-ChildItem -LiteralPath $oldData | Copy-Item -Destination $stagedData -Recurse}
 Move-Item -LiteralPath $destination -Destination $backup
}
try{Move-Item -LiteralPath $staging -Destination $destination}
catch{if((Test-Path -LiteralPath $backup) -and !(Test-Path -LiteralPath $destination)){Move-Item -LiteralPath $backup -Destination $destination};throw}
$zip=Join-Path (Split-Path $destination) ('DaftarMan-'+$stamp+'.zip')
$distribution=Join-Path (Split-Path $destination) ('package-'+$stamp)
New-Item -Path $distribution -ItemType Directory | Out-Null
Get-ChildItem -LiteralPath $destination | Where-Object {$_.Name -ne 'App_Data'} | Copy-Item -Destination $distribution -Recurse
Compress-Archive -Path (Join-Path $distribution '*') -DestinationPath $zip -CompressionLevel Optimal
Write-Output "Release: $destination"
Write-Output "ZIP (no user data): $zip"
