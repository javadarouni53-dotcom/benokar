param([string]$BaseUrl = 'http://localhost:5081')
$ErrorActionPreference = 'Stop'
$passed = 0
function Assert-Test([bool]$Condition, [string]$Name) {
    if (-not $Condition) { throw "FAIL: $Name" }
    $script:passed++
    Write-Output "PASS: $Name"
}
function Get-Token([string]$Html) {
    $m = [regex]::Match($Html, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"')
    if (-not $m.Success) { throw 'Missing antiforgery token' }
    return [System.Net.WebUtility]::HtmlDecode($m.Groups[1].Value)
}
function Login-User([string]$Name) {
    $session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
    $page = Invoke-WebRequest "$BaseUrl/Account/Login" -WebSession $session -UseBasicParsing
    $body = @{ Username=$Name; Password='SmokeTest!2026'; __RequestVerificationToken=(Get-Token $page.Content) }
    $result = Invoke-WebRequest "$BaseUrl/Account/Login" -Method Post -Body $body -WebSession $session -UseBasicParsing
    if (-not $result.Content.Contains('/Account/Password')) { throw "Login failed: $Name" }
    return $session
}
function Post-Form($Session, [string]$PagePath, [string]$ActionPath, [hashtable]$Body) {
    $page = Invoke-WebRequest "$BaseUrl$PagePath" -WebSession $Session -UseBasicParsing
    $Body['__RequestVerificationToken'] = Get-Token $page.Content
    return Invoke-WebRequest "$BaseUrl$ActionPath" -Method Post -Body $Body -WebSession $Session -UseBasicParsing
}
function User-Id($Session, [string]$Name) {
    $page = Invoke-WebRequest "$BaseUrl/Work/Create" -WebSession $Session -UseBasicParsing
    $m=[regex]::Match([System.Net.WebUtility]::HtmlDecode($page.Content), '<option value="([^"]+)">'+[regex]::Escape($Name)+'</option>')
    if(-not $m.Success) { throw "Cannot find user $Name" }
    return $m.Groups[1].Value
}
function Act-Work($Session,[int]$Id,[string]$Operation,[string]$Note='',[string]$Target='') {
    $page=Invoke-WebRequest "$BaseUrl/Work/Details/$Id" -WebSession $Session -UseBasicParsing
    $version=[regex]::Match($page.Content,'name="version" value="(\d+)"').Groups[1].Value
    return Post-Form $Session "/Work/Details/$Id" "/Work/Act/$Id" @{ version=$version; operation=$Operation; note=$Note; target=$Target; quality=5 }
}
$anonymous=Invoke-WebRequest "$BaseUrl/Work" -UseBasicParsing
Assert-Test ($anonymous.Content.Contains('name="Username"')) 'anonymous access redirects to login'
$admin=Login-User 'admin'
Assert-Test $true 'admin can sign in with Identity'
$adminId=User-Id $admin 'مدیر دفتر'
$null=Post-Form $admin '/Team' '/Team/Create' @{DisplayName='Smoke Manager';Username='smoke-manager';Password='SmokeTest!2026';Department='Claims';ManagerId=$adminId;Role='Manager'}
$managerId=User-Id $admin 'Smoke Manager'
$null=Post-Form $admin '/Team' '/Team/Create' @{DisplayName='Smoke Employee';Username='smoke-employee';Password='SmokeTest!2026';Department='Claims';ManagerId=$managerId;Role='Employee'}
$employeeId=User-Id $admin 'Smoke Employee'
$null=Post-Form $admin '/Team' '/Team/Create' @{DisplayName='Smoke Other';Username='smoke-other';Password='SmokeTest!2026';Department='Other';Role='Employee'}
$manager=Login-User 'smoke-manager'; $employee=Login-User 'smoke-employee'; $other=Login-User 'smoke-other'
Assert-Test $true 'three coworkers created and logged in'
$create=Post-Form $admin '/Work/Create' '/Work/Create' @{Title='Smoke shared task';Description='Check chain';AssigneeId=$managerId;Priority=3;due='1405/07/25';IsPrivate='false'}
$id=[int][regex]::Match($create.Content,'/Work/Act/(\d+)').Groups[1].Value
if($id -eq 0) { $id=[int][regex]::Match($create.Content,'/Work/Upload/(\d+)').Groups[1].Value }
if($id -eq 0) {
    $list=Invoke-WebRequest "$BaseUrl/Work" -WebSession $admin -UseBasicParsing
    $id=[int][regex]::Match($list.Content,'href="/Work/Details/(\d+)"[^>]*>Smoke shared task').Groups[1].Value
}
Assert-Test ($id -gt 0) 'shared task created through MVC form'
$page=Invoke-WebRequest "$BaseUrl/Work/Details/$id" -WebSession $manager -UseBasicParsing
Assert-Test ($page.Content.Contains('value="delegate"')) 'manager gets delegation action'
$null=Act-Work $manager $id 'delegate' 'Investigate' $employeeId
$page=Act-Work $employee $id 'submit' 'Result is ready'
Assert-Test ($page.Content.Contains('Smoke shared task')) 'employee submits result'
$page=Invoke-WebRequest "$BaseUrl/Work/Details/$id" -WebSession $manager -UseBasicParsing
Assert-Test ($page.Content.Contains('value="approve"')) 'manager gets review action'
$null=Act-Work $manager $id 'approve' 'Reviewed'
$page=Invoke-WebRequest "$BaseUrl/Work/Details/$id" -WebSession $admin -UseBasicParsing
Assert-Test ($page.Content.Contains('value="approve"')) 'original owner gets final approval'
$page=Act-Work $admin $id 'approve' 'Final approval'
Assert-Test (-not $page.Content.Contains('name="version"')) 'completed task no longer mutable'
$null=Post-Form $admin '/Work/Create' '/Work/Create' @{Title='Smoke private secret';Description='Hidden';AssigneeId=$adminId;Priority=2;due='1405/07/25';IsPrivate='true'}
$page=Invoke-WebRequest "$BaseUrl/Work" -WebSession $other -UseBasicParsing
Assert-Test (-not $page.Content.Contains('Smoke private secret') -and -not $page.Content.Contains('Smoke shared task')) 'unrelated user sees neither shared task nor private secret'
try { $null=Invoke-WebRequest "$BaseUrl/Work/Details/$id" -WebSession $other -UseBasicParsing; throw 'Unrelated user could access task' } catch [System.Net.WebException] { Assert-Test ($_.Exception.Response.StatusCode.value__ -eq 404) 'direct task URL blocks unrelated user' }
try { $null=Invoke-WebRequest "$BaseUrl/Team" -WebSession $employee -UseBasicParsing; throw 'Employee accessed admin page' } catch [System.Net.WebException] { Assert-Test ($_.Exception.Response.StatusCode.value__ -eq 403) 'employee cannot manage accounts' }
try { $null=Invoke-WebRequest "$BaseUrl/Work/Act/$id" -WebSession $admin -UseBasicParsing -Method Post -Body @{operation='start'}; throw 'CSRF bypass' } catch [System.Net.WebException] { Assert-Test ($_.Exception.Response.StatusCode.value__ -eq 400) 'POST without antiforgery token rejected' }
$csv=Invoke-WebRequest "$BaseUrl/Work/Export" -WebSession $admin -UseBasicParsing
Assert-Test ($csv.Headers['Content-Type'].StartsWith('text/csv')) 'CSV report downloads'
$reports=Invoke-WebRequest "$BaseUrl/Work/Reports" -WebSession $admin -UseBasicParsing
Assert-Test ($reports.StatusCode -eq 200) 'performance report renders'
Write-Output "$passed HTTP checks passed."
