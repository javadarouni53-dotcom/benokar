param([string]$BaseUrl='http://localhost:5082', [string]$Password='CalendarCheck!2026')
$ErrorActionPreference='Stop'
$s=New-Object Microsoft.PowerShell.Commands.WebRequestSession
function Token($page){[System.Net.WebUtility]::HtmlDecode([regex]::Match($page,'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value)}
$login=Invoke-WebRequest "$BaseUrl/Account/Login" -WebSession $s
$null=Invoke-WebRequest "$BaseUrl/Account/Login" -WebSession $s -Method Post -Body @{Username='admin';Password=$Password;__RequestVerificationToken=(Token $login.Content)}
$page=Invoke-WebRequest "$BaseUrl/Calendar?year=1405&month=7" -WebSession $s
if(!$page.Content.Contains('calendar-grid') -or !$page.Content.Contains('جمعه')){throw 'Calendar render failed'}
'PASS: authenticated Razor calendar renders grid and Friday'
$body=@{Title='Calendar HTTP check';StartDate='۱۴۰۵/۰۷/۲۱';EndDate='۱۴۰۵/۰۷/۲۲';AllDay='true';Color='blue';__RequestVerificationToken=(Token $page.Content)}
$saved=Invoke-WebRequest "$BaseUrl/Calendar/Save" -WebSession $s -Method Post -Body $body
if(!$saved.Content.Contains('Calendar HTTP check')){throw 'Event save failed'}
'PASS: event saved through antiforgery-protected form with Persian dates'
$ics=Invoke-WebRequest "$BaseUrl/Calendar/Export" -WebSession $s
if(!$ics.Content.Contains('Calendar HTTP check')){throw 'ICS failed'}
'PASS: ICS HTTP export includes event'
$agenda=Invoke-WebRequest "$BaseUrl/Calendar?year=1405&month=7&mode=agenda&q=Calendar%20HTTP" -WebSession $s
if(!$agenda.Content.Contains('agenda-event')){throw 'Agenda failed'}
'PASS: agenda and search render saved event'
try {Invoke-WebRequest "$BaseUrl/Calendar/Save" -WebSession $s -Method Post -Body @{Title='Without token'} | Out-Null;throw 'Missing token accepted'} catch {if($_.Exception.Response.StatusCode.value__ -ne 400){throw}}
'PASS: missing antiforgery token rejected'
