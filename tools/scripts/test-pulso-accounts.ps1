#Requires -Version 7.4
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
if (-not $IsLinux) { throw 'Run the isolated Pulso account check on Linux.' }
Get-Command docker, curl -CommandType Application -ErrorAction Stop | Out-Null
$compose = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../../infra/pulso/compose.yaml')).Path
$project = 'pulso' + [guid]::NewGuid().ToString('N')
$previous = $env:PULSO_KEYS
$keys = [IO.Directory]::CreateTempSubdirectory('pulso-').FullName
$names = 'bootstrap','runtime','migration','signing','lookup','refresh','provider','events','index','encryption'
$names += 'wallet_runtime','wallet_migration','wallet_index','wallet_encryption','wallet_fixture'
$ca = Join-Path $keys 'root.crt'
# A wildcard in a native argument list can expand to filenames on Unix.
$curlOptions = @('-q','--ipv4','--noproxy','localhost','--globoff','--silent','--max-time','12','--cacert',$ca)
$started = $false

function Invoke-Stack {
    & docker compose --project-name $project --file $compose @args
    if ($LASTEXITCODE -ne 0) { throw 'Pulso Compose operation failed.' }
}

function Start-Accounts {
    Invoke-Stack up --detach --wait --wait-timeout 135 | Out-Host
    $address = Invoke-Stack port edge 8443
    if ($address -notmatch '^127\.0\.0\.1:([0-9]+)$') { throw 'Edge must be loopback-only.' }
    $origin = "https://localhost:$($Matches[1])"
    # Copy the disposable public CA only. Trust it for these requests, never system-wide.
    Invoke-Stack exec -T edge cat /tmp/data/caddy/pki/authorities/local/root.crt |
        Set-Content -LiteralPath $ca -Encoding ascii
    $index = Get-Response $origin '/' 200
    $manifest = (Get-Response $origin '/manifest.webmanifest' 200) | ConvertFrom-Json
    if ($index -notmatch '<title>Pulso</title>' -or $manifest.name -ne 'Pulso' -or $manifest.display -ne 'standalone') {
        throw 'Pulso shell or manifest missing.'
    }
    foreach ($asset in 'app.js','app.css','icon-180.png','icon-192.png','icon-512.png') {
        $size = curl @curlOptions --fail --output /dev/null --write-out '%{size_download}' "$origin/$asset"
        if ($LASTEXITCODE -ne 0 -or [long]$size -lt 100) { throw "Missing Pulso asset $asset." }
    }
    foreach ($path in '/gateway/info','/identity/info','/health/ready','/auth/v1/providers/google/sign-in') {
        Get-Response $origin $path 404 | Out-Null
    }
    Write-Host 'Pulso: HTTPS shell, manifest, icons and internal route isolation verified.'
    return "$origin/auth/v1"
}

function Get-Response([string]$Origin, [string]$Path, [int]$Expected, [string]$Body, [string]$Bearer) {
    # Credentials go through stdin, not process arguments or logs.
    $options = $curlOptions + @('--write-out','\nPULSO_STATUS:%{http_code}', "$Origin$Path")
    if ($Body) {
        $result = $Body | curl @options --header 'Content-Type: application/json' --data-binary '@-'
    } elseif ($Bearer) {
        $result = "Authorization: Bearer $Bearer" | curl @options --header '@-'
    } else {
        $result = curl @options
    }
    if ($LASTEXITCODE -ne 0) { throw "Pulso HTTPS request failed for $Path (curl $LASTEXITCODE)." }
    $lines = @($result)
    if ($lines[-1] -cne "PULSO_STATUS:$Expected" -or @($lines -cmatch '^PULSO_STATUS:').Count -ne 1) {
        throw "Pulso $Path did not return a single HTTP $Expected response."
    }
    if ($Expected -lt 300 -and $lines.Length -gt 1) {
        return $lines[0..($lines.Length - 2)] -join "`n"
    }
}

function Invoke-Account([string]$Path, [int]$Expected, [string]$Body, [string]$Bearer) {
    $response = Get-Response $base "/$Path" $Expected $Body $Bearer
    if ($Expected -lt 300) {
        try { return $response | ConvertFrom-Json }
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
    Invoke-Stack build identity gateway edge wallet-migrate wallets
    $started = $true
    $base = Start-Accounts
    Invoke-Stack run --rm --no-deps -T wallet-check seed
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
    Invoke-Stack run --rm --no-deps -T wallet-check verify
    $current = Invoke-Account 'me' 200 '' $registered.accessToken
    $again = Invoke-Account 'sign-in' 200 $body
    if ($current.userId -cne $registered.user.userId -or $current.sessionId -cne $registered.user.sessionId -or
        $again.user.userId -cne $current.userId -or !$again.user.sessionId -or $again.user.sessionId -ceq $current.sessionId) {
        throw 'Account/session continuity check failed.'
    }
    Write-Host 'Pulso: anonymous denial, registration, container recreation, session and new sign-in verified.'

    # Run the PWA account client against the same edge without publishing another port.
    $edge = Invoke-Stack ps -q edge
    if ($edge -notmatch '^[a-f0-9]{12,64}$') { throw 'Expected a running edge container.' }
    $web = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../../web/pulso')).Path
    & docker run --rm --network "container:$edge" --read-only --user node --cap-drop ALL `
        --mount "type=bind,src=$web/src/access.ts,dst=/check/src/access.ts,readonly" `
        --mount "type=bind,src=$web/access-check.mjs,dst=/check/access-check.mjs,readonly" `
        --mount "type=bind,src=$ca,dst=/check/root.crt,readonly" `
        --env NODE_EXTRA_CA_CERTS=/check/root.crt node:22-bookworm-slim `
        node --experimental-strip-types --dns-result-order=ipv4first /check/access-check.mjs
    if ($LASTEXITCODE -ne 0) { throw 'Pulso client session verification failed.' }
}
finally {
    try {
        if ($started) { Invoke-Stack down --volumes }
    }
    finally {
        $env:PULSO_KEYS = $previous
        if (Test-Path -LiteralPath $ca) { Remove-Item -LiteralPath $ca -Force }
        foreach ($name in $names) {
            $file = Join-Path $keys $name
            if (Test-Path -LiteralPath $file) { Remove-Item -LiteralPath $file -Force }
        }
        [IO.Directory]::Delete($keys)
    }
}
