#Requires -Version 7.4
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
if (-not $IsLinux) { throw 'Run the isolated Pulso account check on Linux.' }
Get-Command docker, curl, node, google-chrome -CommandType Application -ErrorAction Stop | Out-Null
$compose = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../../infra/pulso/compose.yaml')).Path
$restoreCheck = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../../infra/pulso/restore-check.yaml')).Path
$stackFiles = @('--file', $compose)
$project = 'pulso' + [guid]::NewGuid().ToString('N')
$previous = $env:PULSO_KEYS
$keys = [IO.Directory]::CreateTempSubdirectory('pulso-').FullName
$names = 'bootstrap','runtime','migration','signing','lookup','refresh','provider','events','index','encryption'
$names += 'wallet_runtime','wallet_migration','wallet_index','wallet_encryption','wallet_fixture'
$names += 'expense_runtime','expense_migration','expense_index','expense_encryption'
$names += 'income_runtime','income_migration','income_index','income_encryption'
$ca = Join-Path $keys 'root.crt'
# A wildcard in a native argument list can expand to filenames on Unix.
$curlOptions = @('-q','--ipv4','--noproxy','localhost','--globoff','--silent','--max-time','12','--cacert',$ca)
$started = $false

function Invoke-Stack {
    & docker compose --project-name $project @stackFiles @args
    if ($LASTEXITCODE -ne 0) { throw 'Pulso Compose operation failed.' }
}

function Assert-DatabaseVolume([string]$Name) {
    $container = Invoke-Stack ps -q database
    if ($container -cnotmatch '^[a-f0-9]{12,64}$') { throw 'Expected a running database.' }
    $mount = '{{range .Mounts}}{{if eq .Destination "/var/lib/postgresql/data"}}{{.Name}}{{end}}{{end}}'
    $actual = & docker inspect --type container --format $mount $container
    if ($LASTEXITCODE -ne 0 -or $actual -cne "${project}_$Name") { throw 'Unexpected database volume.' }
}

function Stop-Capture([string]$Message) {
    if ($Message -cmatch '^failed:(launch|registration|wallet|discard|edit|receipt|restart|replay|readback|income|loans|goals(?:-refresh)?|currency-view|transfer(?:-wallet|-shortfall|-edit|-commit|-retry|-readback)?)$') {
        throw "Browser capture failed at stage: $($Matches[1])."
    }
    throw 'Browser capture failed without a stage.'
}

function Test-Guidance([string]$Origin, [string]$Web, [string]$Account, [string]$HistoryDate) {
    $info = [Diagnostics.ProcessStartInfo]::new('node')
    $info.ArgumentList.Add('--dns-result-order=ipv4first')
    $info.ArgumentList.Add((Resolve-Path -LiteralPath (Join-Path $Web 'guidance-check.mjs')).Path)
    $info.ArgumentList.Add($Origin)
    $info.ArgumentList.Add($HistoryDate)
    $info.Environment['NODE_EXTRA_CA_CERTS'] = $ca
    $info.Environment.Remove('PULSO_KEYS') | Out-Null
    $info.UseShellExecute = $false
    $info.RedirectStandardInput = $true
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    $child = [Diagnostics.Process]::Start($info)
    try {
        # No test credentials in process arguments, files or browser diagnostics.
        $out = $child.StandardOutput.BaseStream.CopyToAsync([IO.Stream]::Null)
        $err = $child.StandardError.BaseStream.CopyToAsync([IO.Stream]::Null)
        $child.StandardInput.WriteLine($Account)
        $child.StandardInput.Close()
        if (!$child.WaitForExit(55000) -or $child.ExitCode -ne 0) { throw 'Live guidance or reconnect browser check failed.' }
        Write-Host 'Pulso: live browser daily reference, weekly discipline and due bill reminder verified.'
        Write-Host 'Pulso: locked reconnect, session mismatch, explicit replay and single debit verified.'
    }
    finally {
        if (!$child.HasExited) { $child.Kill($true); $child.WaitForExit() }
        $child.Dispose()
    }
}

function Test-Capture([string]$Origin, [string]$Web) {
    $container = Invoke-Stack ps -q purchases
    if ($container -notmatch '^[a-f0-9]{12,64}$') { throw 'Expected a running Expense container.' }
    $info = [Diagnostics.ProcessStartInfo]::new('node')
    $info.ArgumentList.Add('--dns-result-order=ipv4first')
    $info.ArgumentList.Add((Resolve-Path -LiteralPath (Join-Path $Web 'capture-check.mjs')).Path)
    $info.ArgumentList.Add($Origin)
    $info.Environment['NODE_EXTRA_CA_CERTS'] = $ca
    $info.Environment.Remove('PULSO_KEYS') | Out-Null
    $info.UseShellExecute = $false
    $info.RedirectStandardInput = $true
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    $child = [Diagnostics.Process]::Start($info)
    try {
        # Never forward browser diagnostics containing test credentials.
        $drain = $child.StandardError.BaseStream.CopyToAsync([IO.Stream]::Null)
        $message = $child.StandardOutput.ReadLineAsync().WaitAsync([TimeSpan]::FromSeconds(60)).GetAwaiter().GetResult()
        if ($message -cne 'restart') { Stop-Capture $message }
        if ((Invoke-Stack ps -q purchases) -cne $container) { throw 'Expense container changed.' }
        $before = docker inspect --format '{{.State.StartedAt}}' $container
        if ($LASTEXITCODE -ne 0 -or !$before) { throw 'Expense state unavailable.' }
        Invoke-Stack restart --no-deps purchases | Out-Host
        $deadline = [DateTime]::UtcNow.AddSeconds(35)
        do {
            $state = docker inspect --format '{{.State.StartedAt}} {{.State.Health.Status}}' $container
            if ($LASTEXITCODE -ne 0) { throw 'Expense inspection failed.' }
            if ($state -match '^(\S+) healthy$' -and $Matches[1] -cne $before) { break }
            if ([DateTime]::UtcNow -ge $deadline) { throw 'Expense did not return healthy.' }
            Start-Sleep -Milliseconds 500
        } while ($true)
        $child.StandardInput.WriteLine('ready')
        $child.StandardInput.Close()
        # Existing 40s browser budget plus one fresh Identity window before transfers.
        if (!$child.WaitForExit(101000)) { throw 'Browser retry timed out.' }
        if ($child.ExitCode -ne 0) { Stop-Capture ($child.StandardOutput.ReadLine()) }
        Write-Host 'Pulso: browser discard, edit, restart and identical confirmation retry verified.'
        Write-Host 'Pulso: browser savings goal creation, exact progress and retirement verified.'
        Write-Host 'Pulso: browser income cancel, edit, lost response and single credit verified.'
        Write-Host 'Pulso: browser transfer review, credit repayment, receipt retry and unchanged net balance verified.'
        Write-Host 'Pulso: lending preview, isolation, partial and full collection, unchanged income and expense history verified.'
    }
    finally {
        if (!$child.HasExited) { $child.Kill($true); $child.WaitForExit() }
        $child.Dispose()
    }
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
    foreach ($path in '/gateway/info','/identity/info','/health/ready','/auth/v1/providers/google/sign-in',
        '/wallets/v1/openings','/wallets/v1/funded','/purchases/v1/totals','/incomes/v1/totals') {
        Get-Response $origin $path 404 | Out-Null
    }
    Write-Host 'Pulso: HTTPS shell, manifest, icons and internal route isolation verified.'
    return "$origin/auth/v1"
}

function Get-Response([string]$Origin, [string]$Path, [int]$Expected, [string]$Body, [string]$Bearer) {
    # Credentials go through stdin, not process arguments or logs.
    $options = $curlOptions + @('--write-out','\nPULSO_STATUS:%{http_code}', "$Origin$Path")
    if ($Body -and $Bearer) {
        # Only synthetic wallet/purchase payloads. Never pass credentials in process arguments.
        $result = "Authorization: Bearer $Bearer" | curl @options --header '@-' --header 'Content-Type: application/json' --data-raw $Body
    } elseif ($Body) {
        $result = $Body | curl @options --header 'Content-Type: application/json' --data-binary '@-'
    } elseif ($Bearer) {
        $result = "Authorization: Bearer $Bearer" | curl @options --header '@-'
    } else {
        $result = curl @options
    }
    if ($LASTEXITCODE -ne 0) { throw "Pulso HTTPS request failed for $Path (curl $LASTEXITCODE)." }
    $lines = @($result)
    if ($lines[-1] -cne "PULSO_STATUS:$Expected" -or @($lines -cmatch '^PULSO_STATUS:').Count -ne 1) {
        $status = if ($lines[-1] -cmatch '^PULSO_STATUS:([0-9]{3})$') { $Matches[1] } else { 'unknown' }
        throw "Pulso $Path expected a single HTTP $Expected response; observed $status."
    }
    if ($Expected -lt 300 -and $lines.Length -gt 1) {
        return $lines[0..($lines.Length - 2)] -join "`n"
    }
}

function Get-WalletSnapshot([string]$BaseUrl, [string]$Bearer) {
    $origin = $BaseUrl -replace '/auth/v1$', ''
    $book = Get-Response $origin '/wallets/v1' 200 '' $Bearer | ConvertFrom-Json
    if (!$book.defaultWalletId -or $book.items.Length -ne 3) { throw 'Unexpected wallet fixture.' }
    # Compare persisted values only; time-dependent recommendations may cross midnight.
    return [ordered]@{ primary = $book.defaultWalletId; wallets = @($book.items | Sort-Object id) } |
        ConvertTo-Json -Depth 5 -Compress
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
    Invoke-Stack --file $restoreCheck --profile verification config --quiet
    Invoke-Stack build identity gateway edge wallet-migrate wallets purchases incomes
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

    $origin = $base -replace '/auth/v1$', ''
    $path = '/purchases/v1'
    Get-Response $origin $path 401 | Out-Null
    $wallet = @{ id = [guid]::NewGuid(); name = 'Test'; kind = 'cash'; currency = 'UAH'; balance = '100.00' }
    $initialBook = Get-Response $origin '/wallets/v1' 201 ($wallet | ConvertTo-Json -Compress) $registered.accessToken | ConvertFrom-Json
    $reminderPath = '/wallets/v1/reminder'
    if ($initialBook.reminder.enabled -or $initialBook.reminder.visible -or $initialBook.reminder.version -ne 0) {
        throw 'Reminder must be off by default.'
    }
    $enable = @{ version = 0; action = 'enable'; asOf = $initialBook.reminder.asOf } | ConvertTo-Json -Compress
    Get-Response $origin $reminderPath 401 $enable | Out-Null
    Get-Response $origin $reminderPath 200 $enable $registered.accessToken | Out-Null
    # Three dated purchases span one full reference window. Keep the original payload for restart replay.
    $historyDay = [DateTime]::UtcNow.Date
    $purchase = @{
        confirmationId = [guid]::NewGuid(); walletId = $wallet.id; currency = 'UAH'; amount = '12.30'
        categoryId = 'expense.food'; merchant = 'Test'; date = $historyDay.AddDays(-7).ToString('yyyy-MM-dd')
    }
    $payload = $purchase | ConvertTo-Json -Compress
    Get-Response $origin $path 401 $payload | Out-Null
    Get-Response $origin $path 400 (($purchase + @{ownerId = 'other'}) | ConvertTo-Json -Compress) $registered.accessToken | Out-Null
    $created = Get-Response $origin $path 201 $payload $registered.accessToken | ConvertFrom-Json
    if (!$created.transactionId -or $created.walletId -ne $wallet.id.ToString() -or $created.amount -cne '12.30' -or
        $created.currency -cne 'UAH' -or $created.userId -or $created.status -cne 'active') {
        throw 'Purchase receipt invalid.'
    }

    $incomePath = '/incomes/v1'
    $income = @{
        confirmationId = [guid]::NewGuid(); walletId = $wallet.id; currency = 'UAH'; amount = '20.00'
        categoryId = 'income.salary'; merchant = 'Synthetic'; date = $purchase.date
    }
    $deposit = $income | ConvertTo-Json -Compress
    Get-Response $origin $incomePath 401 | Out-Null
    Get-Response $origin $incomePath 401 $deposit | Out-Null
    Get-Response $origin $incomePath 400 (($income + @{ownerId = 'other'}) | ConvertTo-Json -Compress) $registered.accessToken | Out-Null
    $received = Get-Response $origin $incomePath 201 $deposit $registered.accessToken | ConvertFrom-Json
    if (!$received.transactionId -or $received.walletId -ne $wallet.id.ToString() -or $received.amount -cne '20.00' -or
        $received.currency -cne 'UAH' -or $received.userId -or $received.status -cne 'active') {
        throw 'Income receipt invalid.'
    }

    $movePath = '/wallets/v1/transfers'
    $fromId = [guid]::NewGuid()
    $toId = [guid]::NewGuid()
    foreach ($account in @(
        @{ id = $fromId; name = 'From'; kind = 'debit'; currency = 'USD'; balance = '25.00' },
        @{ id = $toId; name = 'To'; kind = 'debit'; currency = 'USD'; balance = '0.00' }
    )) {
        Get-Response $origin '/wallets/v1' 201 ($account | ConvertTo-Json -Compress) $registered.accessToken | Out-Null
    }
    $planPath = '/wallets/v1/weekly-plan'
    $plan = @{ currency = 'UAH'; version = 0; target = '100.00' } | ConvertTo-Json -Compress
    Get-Response $origin $planPath 401 $plan | Out-Null
    Get-Response $origin $planPath 200 $plan $registered.accessToken | Out-Null

    $billPath = '/wallets/v1/bills'
    $bill = @{ id = [guid]::NewGuid(); name = 'Water'; currency = 'UAH'; amount = '10.05'; due = '2026-01-03' }
    $billBody = $bill | ConvertTo-Json -Compress
    Get-Response $origin $billPath 401 $billBody | Out-Null
    Get-Response $origin $billPath 201 $billBody $registered.accessToken | Out-Null
    Get-Response $origin $billPath 200 $billBody $registered.accessToken | Out-Null
    $releaseBody = @{ id = $bill.id } | ConvertTo-Json -Compress
    Get-Response $origin "$billPath/release" 200 $releaseBody $registered.accessToken | Out-Null
    Get-Response $origin $billPath 409 $billBody $registered.accessToken | Out-Null
    $bill.id = [guid]::NewGuid()
    Get-Response $origin $billPath 201 ($bill | ConvertTo-Json -Compress) $registered.accessToken | Out-Null

    $goalPath = '/wallets/v1/goals'
    $firstGoal = @{ id = [guid]::NewGuid(); walletId = $fromId; currency = 'USD'; name = 'First'; target = '25' }
    $secondGoal = @{ id = [guid]::NewGuid(); walletId = $toId; currency = 'USD'; name = 'Second'; target = '50' }
    $firstBody = $firstGoal | ConvertTo-Json -Compress
    Get-Response $origin $goalPath 401 $firstBody | Out-Null
    Get-Response $origin $goalPath 201 $firstBody $registered.accessToken | Out-Null
    Get-Response $origin $goalPath 200 $firstBody $registered.accessToken | Out-Null
    Get-Response $origin $goalPath 201 ($secondGoal | ConvertTo-Json -Compress) $registered.accessToken | Out-Null
    $duplicate = $firstGoal.Clone()
    $duplicate.id = [guid]::NewGuid()
    Get-Response $origin $goalPath 409 ($duplicate | ConvertTo-Json -Compress) $registered.accessToken | Out-Null
    $goals = Get-Response $origin $goalPath 200 '' $registered.accessToken | ConvertFrom-Json
    if ($goals.items.Length -ne 2 -or ($goals.items | Where-Object name -eq 'First').percent -ne 100 -or
        ($goals.items | Where-Object name -eq 'Second').percent -ne 0) { throw 'Initial savings incorrect.' }

    $move = @{ confirmationId = [guid]::NewGuid(); sourceId = $fromId; destinationId = $toId; amount = '25.00'; currency = 'USD' }
    $moveBody = $move | ConvertTo-Json -Compress
    Get-Response $origin $movePath 401 $moveBody | Out-Null
    Get-Response $origin $movePath 400 (($move + @{ownerId = 'other'}) | ConvertTo-Json -Compress) $registered.accessToken | Out-Null
    $moved = Get-Response $origin $movePath 201 $moveBody $registered.accessToken | ConvertFrom-Json
    if (!$moved.transactionId -or $moved.confirmationId -ne $move.confirmationId.ToString() -or
        $moved.sourceId -ne $fromId.ToString() -or $moved.destinationId -ne $toId.ToString() -or
        $moved.amount -cne '25.00' -or $moved.currency -cne 'USD' -or $moved.ownerId) {
        throw 'Invalid transfer receipt.'
    }
    $move.amount = '24.99'
    Get-Response $origin $movePath 409 ($move | ConvertTo-Json -Compress) $registered.accessToken | Out-Null
    $move.confirmationId = [guid]::NewGuid()
    Get-Response $origin $movePath 422 ($move | ConvertTo-Json -Compress) $registered.accessToken | Out-Null

    $loans = '/wallets/v1/loans'
    $borrow = @{ confirmationId = [guid]::NewGuid(); action = 'borrow'; counterparty = 'Peer'
        walletId = $fromId; amount = '20.00'; currency = 'USD' } | ConvertTo-Json -Compress
    $debt = Get-Response $origin $loans 201 $borrow $registered.accessToken | ConvertFrom-Json
    if (!$debt.loanId -or !$debt.transactionId) { throw 'Missing loan receipt.' }
    $repay = @{ confirmationId = [guid]::NewGuid(); action = 'repay'; loanId = $debt.loanId
        walletId = $fromId; amount = '20.00'; currency = 'USD' } | ConvertTo-Json -Compress
    Get-Response $origin $loans 201 $repay $registered.accessToken | Out-Null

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

    # Keep the original cold volume intact. Replay the remaining journey on its restored copy.
    Assert-DatabaseVolume 'data'
    $beforeBackup = Get-WalletSnapshot $base $again.accessToken
    Invoke-Stack down
    $stackFiles += @('--file', $restoreCheck)
    Invoke-Stack run --rm --no-deps -T snapshot
    Invoke-Stack run --rm --no-deps -T recover
    & docker compose --project-name $project @stackFiles run --rm --no-deps -T recover
    if ($LASTEXITCODE -ne 42) { throw 'Expected restore to reject a populated destination.' }
    $base = Start-Accounts
    Assert-DatabaseVolume 'recovered'
    $restored = Invoke-Account 'me' 200 '' $again.accessToken
    if ($restored.userId -cne $current.userId -or $restored.sessionId -cne $again.user.sessionId) {
        throw 'Restored account or session changed.'
    }
    if ((Get-WalletSnapshot $base $again.accessToken) -cne $beforeBackup) { throw 'Restored wallets changed.' }
    Write-Host 'Pulso: cold backup, nonempty restore refusal, separate volume, session and wallets verified.'

    $origin = $base -replace '/auth/v1$', ''
    $original = Get-Response $origin $loans 200 $borrow $again.accessToken | ConvertFrom-Json
    $closed = Get-Response $origin $loans 200 '' $again.accessToken | ConvertFrom-Json
    if ($original.transactionId -ne $debt.transactionId -or $closed.items.Length -ne 1 -or
        $closed.items[0].id -ne $debt.loanId -or $closed.items[0].outstanding -cne '0.00') {
        throw 'Borrowing replay or repayment failed.'
    }
    Write-Host 'Pulso: borrowing, full repayment and loan replay after restart verified.'
    $replay = Get-Response $origin $movePath 200 $moveBody $again.accessToken | ConvertFrom-Json
    if ($replay.transactionId -cne $moved.transactionId -or $replay.confirmedAtUtc -ne $moved.confirmedAtUtc) {
        throw 'Transfer did not recover the original receipt.'
    }
    $retry = Get-Response $origin $path 200 $payload $again.accessToken | ConvertFrom-Json
    $purchase.amount = '12.31'
    Get-Response $origin $path 409 ($purchase | ConvertTo-Json -Compress) $again.accessToken | Out-Null
    $history = Get-Response $origin $path 200 '' $again.accessToken | ConvertFrom-Json
    if ($retry.transactionId -cne $created.transactionId -or $history.count -ne 1 -or $history.items.Length -ne 1 -or
        $history.items[0].transactionId -cne $created.transactionId -or $history.totals.Length -ne 1 -or
        $history.totals[0].walletId -ne $wallet.id.ToString() -or $history.totals[0].currency -cne 'UAH' -or
        $history.totals[0].amount -cne '12.30') {
        throw 'Purchase replay or wallet total invalid.'
    }
    $other = Invoke-Account 'register' 201 ($body.Replace("$project@example.test", "$project-other@example.test"))
    Get-Response $origin $movePath 404 $moveBody $other.accessToken | Out-Null
    Get-Response $origin $path 404 $payload $other.accessToken | Out-Null
    $empty = Get-Response $origin $path 200 '' $other.accessToken | ConvertFrom-Json
    if ($empty.count -ne 0 -or $empty.items.Length -ne 0 -or $empty.totals.Length -ne 0) {
        throw 'Purchase isolation failed.'
    }
    Write-Host 'Pulso: purchase confirmation, restart replay, conflict, wallet total and isolation verified.'

    $repeat = Get-Response $origin $incomePath 200 $deposit $again.accessToken | ConvertFrom-Json
    $income.amount = '20.01'
    Get-Response $origin $incomePath 409 ($income | ConvertTo-Json -Compress) $again.accessToken | Out-Null
    Get-Response $origin $incomePath 404 $deposit $other.accessToken | Out-Null
    $foreign = Get-Response $origin $incomePath 200 '' $other.accessToken | ConvertFrom-Json
    $credits = Get-Response $origin $incomePath 200 '' $again.accessToken | ConvertFrom-Json
    if ($repeat.transactionId -cne $received.transactionId -or $credits.count -ne 1 -or $credits.items.Length -ne 1 -or
        $credits.items[0].transactionId -cne $received.transactionId -or $credits.totals.Length -ne 1 -or
        $credits.totals[0].walletId -ne $wallet.id.ToString() -or $credits.totals[0].currency -cne 'UAH' -or
        $credits.totals[0].amount -cne '20.00' -or $foreign.count -ne 0 -or $foreign.items.Length -ne 0 -or $foreign.totals.Length -ne 0) {
        throw 'Income replay, total or isolation failed.'
    }
    Write-Host 'Pulso: income confirmation, restart replay, conflict, wallet total and isolation verified.'

    $purchase.confirmationId = [guid]::NewGuid()
    $purchase.amount = '107.71'
    Get-Response $origin $path 422 ($purchase | ConvertTo-Json -Compress) $again.accessToken | Out-Null
    $preview = @{ currency = 'UAH'; amount = '107.71' } | ConvertTo-Json -Compress
    $estimate = Get-Response $origin '/wallets/v1/expense-preview' 200 $preview $again.accessToken | ConvertFrom-Json
    if ($estimate.state -cne 'insufficient' -or $estimate.balanceBefore -cne '107.70' -or $estimate.balanceAfter -cne '-0.01') {
        throw 'Preview did not use the posted balance.'
    }
    $card = @{ id = [guid]::NewGuid(); name = 'Card'; kind = 'credit'; currency = 'UAH'; balance = '5.00'; creditLimit = '100' }
    $added = Get-Response $origin '/wallets/v1' 201 ($card | ConvertTo-Json -Compress) $again.accessToken | ConvertFrom-Json
    if ($added.totals[0].netBalance -cne '112.70') { throw 'Wallet creation lost the expense.' }
    $purchase.walletId = $card.id
    $purchase.confirmationId = [guid]::NewGuid()
    $purchase.amount = '15.25'
    $purchase.date = $historyDay.AddDays(-4).ToString('yyyy-MM-dd')
    Get-Response $origin $path 201 ($purchase | ConvertTo-Json -Compress) $again.accessToken | Out-Null
    $select = @{ id = $card.id } | ConvertTo-Json -Compress
    $selected = Get-Response $origin '/wallets/v1/default' 200 $select $again.accessToken | ConvertFrom-Json
    $readback = Get-Response $origin '/wallets/v1' 200 '' $again.accessToken | ConvertFrom-Json
    if (($readback.items | Where-Object id -eq $fromId.ToString()).balance -cne '0.00' -or
        ($readback.items | Where-Object id -eq $toId.ToString()).balance -cne '25.00' -or
        ($readback.totals | Where-Object currency -eq 'USD').netBalance -cne '25.00') {
        throw 'Transfer balances did not reconcile.'
    }
    Write-Host 'Pulso: transfer replay after restart, conflict, shortfall and isolation verified.'
    foreach ($book in $selected, $readback) {
        $credit = $book.items | Where-Object kind -eq 'credit'
        if ($book.defaultWalletId -ne $card.id.ToString() -or $credit.balance -cne '-10.25' -or
            $credit.unusedCredit -cne '89.75' -or $book.totals[0].ownFunds -cne '107.70' -or
            $book.totals[0].creditDebt -cne '10.25' -or $book.totals[0].netBalance -cne '97.45') {
            throw 'Signed wallet balances did not reconcile.'
        }
    }
    if (!$readback.reminder.visible -or !$readback.reminder.enabled -or $readback.reminder.version -ne 1) {
        throw 'Reminder opt-in did not survive restart.'
    }
    $reference = $readback.totals[0].daily
    $dollars = ($readback.totals | Where-Object currency -eq 'USD').daily
    if ($reference.state -cne 'insufficient_history' -or $null -ne $reference.remaining -or
        $readback.totals[0].bills.Length -ne 1 -or $readback.totals[0].bills[0].id -ne $bill.id.ToString() -or
        $readback.totals[0].plan.target -cne '100.00' -or $null -ne $readback.totals[0].plan.score -or
        $null -ne ($readback.totals | Where-Object currency -eq 'USD').plan.target -or
        $reference.committed -cne '10.05' -or $dollars.committed -cne '0.00' -or
        $reference.available -cne '87.40' -or $dollars.saved -cne '25.00' -or
        $dollars.available -cne '0.00' -or $dollars.week -cne '0.00') {
        throw 'Sparse history, planned bill or goal exclusion failed.'
    }
    Write-Host 'Pulso: posted wallet balances, overdraft rejection, preview and credit debt verified.'

    $transferPath = '/wallets/v1/transfer-preview'
    $transfer = @{ sourceId = $wallet.id; destinationId = $card.id; currency = 'UAH'; amount = '20' }
    $transferBody = $transfer | ConvertTo-Json -Compress
    Get-Response $origin $transferPath 401 $transferBody | Out-Null
    Get-Response $origin $transferPath 404 $transferBody $other.accessToken | Out-Null
    $quote = Get-Response $origin $transferPath 200 $transferBody $again.accessToken | ConvertFrom-Json
    if ($quote.source.walletId -ne $wallet.id.ToString() -or $quote.destination.walletId -ne $card.id.ToString() -or
        $quote.amount -cne '20.00' -or $quote.currency -cne 'UAH' -or $quote.source.state -cne 'own' -or
        $quote.source.balanceBefore -cne '107.70' -or $quote.source.balanceAfter -cne '87.70' -or
        $quote.source.additionalDebt -cne '0.00' -or $quote.destination.balanceBefore -cne '-10.25' -or
        $quote.destination.balanceAfter -cne '9.75' -or $quote.destination.debtRepaid -cne '10.25') {
        throw 'Transfer projection did not reconcile.'
    }
    $transfer.destinationId = $wallet.id
    Get-Response $origin $transferPath 400 ($transfer | ConvertTo-Json -Compress) $again.accessToken | Out-Null

    $purchase.walletId = $wallet.id
    $purchase.confirmationId = [guid]::NewGuid()
    $purchase.amount = '107.70'
    $purchase.date = $historyDay.AddDays(-1).ToString('yyyy-MM-dd')
    Get-Response $origin $path 201 ($purchase | ConvertTo-Json -Compress) $again.accessToken | Out-Null
    $spent = Get-Response $origin '/wallets/v1' 200 '' $again.accessToken | ConvertFrom-Json
    if (($spent.items | Where-Object kind -eq 'cash').balance -cne '0.00' -or $spent.totals[0].netBalance -cne '-10.25') {
        throw 'Confirmed income did not fund the exact spend.'
    }
    $reference = $spent.totals[0].daily
    if ($reference.asOf -ceq $historyDay.ToString('yyyy-MM-dd')) {
        if ($reference.state -cne 'ready' -or $reference.week -cne '135.25' -or $reference.activeDays -ne 3 -or
            $spent.totals[0].plan.score -ne 73 -or $spent.totals[0].plan.version -ne 1 -or
            $reference.average -cne '19.32' -or $reference.spentToday -cne '0.00' -or $reference.remaining -cne '0.00') {
            throw 'Daily spending reference did not reconcile.'
        }
    } elseif ($reference.asOf -cne $historyDay.AddDays(1).ToString('yyyy-MM-dd') -or
        $reference.state -cne 'insufficient_history' -or $reference.activeDays -ne 2 -or $reference.week -cne '122.95') {
        throw 'Incorrect UTC rollover for daily spending reference.'
    }
    Write-Host 'Pulso: per-currency spending history, saved funds and debt cap verified.'
    Write-Host 'Pulso: confirmed income spend and final signed balance verified.'
    Write-Host 'Pulso: isolated transfer preview and unchanged spendable funds verified.'

    # Each synthetic batch shares the same loopback session-read window.
    Start-Sleep -Seconds 61

    $web = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../../web/pulso')).Path
    # Keep three purchase dates inside the window even if the check crosses UTC midnight.
    $extra = $purchase.Clone()
    $extra.confirmationId = [guid]::NewGuid()
    $extra.walletId = $card.id
    $extra.amount = '0.01'
    $extra.date = $historyDay.AddDays(-2).ToString('yyyy-MM-dd')
    Get-Response $origin $path 201 ($extra | ConvertTo-Json -Compress) $again.accessToken | Out-Null
    Test-Guidance $origin $web $body $historyDay.ToString('yyyy-MM-dd')
    # Isolate the live browser from the API replay and capture windows.
    Start-Sleep -Seconds 61

    Get-Response $origin $planPath 200 $plan $again.accessToken | Out-Null
    $clearPlan = @{ currency = 'UAH'; version = 1; target = $null } | ConvertTo-Json -Compress
    Get-Response $origin $planPath 400 $clearPlan $other.accessToken | Out-Null
    $cleared = Get-Response $origin $planPath 200 $clearPlan $again.accessToken | ConvertFrom-Json
    if ($cleared.version -ne 2) { throw 'Weekly plan was not cleared.' }
    Get-Response $origin $planPath 409 $plan $again.accessToken | Out-Null
    Write-Host 'Pulso: weekly target restart, sparse history, clear and stale retry verified.'

    $progress = Get-Response $origin $goalPath 200 '' $again.accessToken | ConvertFrom-Json
    $fromGoal = $progress.items | Where-Object name -eq 'First'
    $toGoal = $progress.items | Where-Object name -eq 'Second'
    if ($progress.items.Length -ne 2 -or $fromGoal.saved -cne '0.00' -or $fromGoal.percent -ne 0 -or
        $toGoal.saved -cne '25.00' -or $toGoal.remaining -cne '25.00' -or $toGoal.percent -ne 50) {
        throw 'Savings progress did not reconcile after restart.'
    }
    $private = Get-Response $origin $goalPath 200 '' $other.accessToken | ConvertFrom-Json
    if ($private.items.Length -ne 0) { throw 'Savings isolation failed.' }
    $retire = @{ id = $firstGoal.id } | ConvertTo-Json -Compress
    Get-Response $origin "$goalPath/retire" 404 $retire $other.accessToken | Out-Null
    Get-Response $origin "$goalPath/retire" 200 $retire $again.accessToken | Out-Null
    Get-Response $origin "$goalPath/retire" 200 $retire $again.accessToken | Out-Null
    Get-Response $origin $goalPath 409 $firstBody $again.accessToken | Out-Null
    Write-Host 'Pulso: savings isolation, transfer reconciliation, restart and retirement replay verified.'

    # Run the PWA account client against the same edge without publishing another port.
    $edge = Invoke-Stack ps -q edge
    if ($edge -notmatch '^[a-f0-9]{12,64}$') { throw 'Expected a running edge container.' }
    & docker run --rm --network "container:$edge" --read-only --user node --cap-drop ALL `
        --mount "type=bind,src=$web/src/access.ts,dst=/check/src/access.ts,readonly" `
        --mount "type=bind,src=$web/access-check.mjs,dst=/check/access-check.mjs,readonly" `
        --mount "type=bind,src=$ca,dst=/check/root.crt,readonly" `
        --env NODE_EXTRA_CA_CERTS=/check/root.crt node:22-bookworm-slim `
        node --experimental-strip-types --dns-result-order=ipv4first /check/access-check.mjs
    if ($LASTEXITCODE -ne 0) { throw 'Pulso client session verification failed.' }
    # The access check just opened a fresh rate window for its final synthetic batch.
    $foreignBook = Get-Response $origin '/wallets/v1' 200 '' $other.accessToken | ConvertFrom-Json
    if ($foreignBook.reminder.enabled -or $foreignBook.reminder.version -ne 0) { throw 'Reminder isolation failed.' }
    $dismiss = @{ version = 1; action = 'dismiss'; asOf = [DateTime]::UtcNow.ToString('yyyy-MM-dd') } | ConvertTo-Json -Compress
    Get-Response $origin $reminderPath 200 $dismiss $again.accessToken | Out-Null
    $disable = @{ version = 2; action = 'disable'; asOf = [DateTime]::UtcNow.ToString('yyyy-MM-dd') } | ConvertTo-Json -Compress
    Get-Response $origin $reminderPath 200 $disable $again.accessToken | Out-Null
    Get-Response $origin $reminderPath 409 $enable $again.accessToken | Out-Null
    Write-Host 'Pulso: reminder default, opt-in, restart, isolation, dismissal and opt-out verified.'
    Start-Sleep -Seconds 61
    Test-Capture $origin $web
}
finally {
    try {
        if ($started) { Invoke-Stack --profile verification down --volumes }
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
