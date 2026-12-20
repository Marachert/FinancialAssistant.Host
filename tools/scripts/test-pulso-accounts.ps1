#Requires -Version 7.4
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
if (-not $IsLinux) { throw 'Run the isolated Pulso account check on Linux.' }
Get-Command docker -ErrorAction Stop | Out-Null
$compose = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../../infra/pulso/compose.yaml')).Path
$project = 'pulso' + [guid]::NewGuid().ToString('N')
$previous = $env:PULSO_KEYS
$keys = [IO.Directory]::CreateTempSubdirectory('pulso-').FullName
$names = 'bootstrap','runtime','migration','signing','lookup','refresh','provider','events','index','encryption'
$started = $false

function Invoke-Stack {
    & docker compose --project-name $project --file $compose @args
    if ($LASTEXITCODE -ne 0) { throw 'Pulso Compose operation failed.' }
}

function Start-Accounts {
    Invoke-Stack up --detach --wait --wait-timeout 135 | Out-Host
    $address = Invoke-Stack port gateway 8080
    if ($address -notmatch '^127\.0\.0\.1:[0-9]+$') { throw 'Gateway must be loopback-only.' }
    return "http://$address/auth/v1"
}

function Invoke-Account([string]$Path, [int]$Expected, [string]$Body, [string]$Bearer) {
    $request = @{
        Uri = "$base/$Path"
        MaximumRedirection = 0
        TimeoutSec = 12
        SkipHttpErrorCheck = $true
    }
    if ($Body) {
        $request.Method = 'Post'
        $request.ContentType = 'application/json'
        $request.Body = $Body
    }
    if ($Bearer) { $request.Headers = @{ Authorization = "Bearer $Bearer" } }
    try { $response = Invoke-WebRequest @request }
    catch { throw "Pulso $Path request failed." }
    if ($response.StatusCode -ne $Expected) { throw "Pulso $Path unexpected status $($response.StatusCode)." }
    if ($Expected -lt 300) {
        try { return $response.Content | ConvertFrom-Json }
        catch { throw "Pulso $Path response was invalid." }
    }
}

try {
    $env:PULSO_KEYS = $keys
    foreach ($name in $names) {
        $value = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32)).ToLowerInvariant()
        $file = Join-Path $keys $name
        [IO.File]::WriteAllText($file, $value)
        # Readable by the unprivileged container users via individual bind mounts.
        # The containing temp directory is mode 0700 on the Linux host.
        [IO.File]::SetUnixFileMode($file, [IO.UnixFileMode]'UserRead,GroupRead,OtherRead')
    }
    Invoke-Stack config --quiet
    Invoke-Stack build identity gateway
    $started = $true
    $base = Start-Accounts
    $body = @{
        email = "$project@example.test"
        password = [guid]::NewGuid().ToString('N') + 'A!3'
        client = @{ clientInstanceId = $project; platform = 'web'; appVersion = '1.0.0' }
    } | ConvertTo-Json -Compress

    Invoke-Account 'me' 401
    $registered = Invoke-Account 'register' 201 $body
    if (!$registered.user.userId -or !$registered.accessToken -or !$registered.user.sessionId) {
        throw 'Registration did not issue a session.'
    }

    # Remove all containers and recreate them against the original data volume.
    Invoke-Stack down
    $base = Start-Accounts
    $current = Invoke-Account 'me' 200 '' $registered.accessToken
    $again = Invoke-Account 'sign-in' 200 $body
    if ($current.userId -cne $registered.user.userId -or $current.sessionId -cne $registered.user.sessionId -or
        $again.user.userId -cne $current.userId -or !$again.user.sessionId -or $again.user.sessionId -ceq $current.sessionId) {
        throw 'Account/session continuity check failed.'
    }
    Write-Host 'Pulso: anonymous denial, registration, container recreation, session and new sign-in verified.'
}
finally {
    try {
        if ($started) { Invoke-Stack down --volumes }
    }
    finally {
        $env:PULSO_KEYS = $previous
        foreach ($name in $names) {
            $file = Join-Path $keys $name
            if (Test-Path -LiteralPath $file) { Remove-Item -LiteralPath $file -Force }
        }
        [IO.Directory]::Delete($keys)
    }
}
