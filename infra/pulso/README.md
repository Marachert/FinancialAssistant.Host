# Pulso private Linux account slice

On a disposable Linux Docker host with Compose v2, curl, PowerShell 7.4+,
Node 22 with npm and sandboxed Google Chrome, from the repository root:

```sh
npm ci --prefix web/pulso --ignore-scripts --no-audit --no-fund
pwsh -NoProfile -NonInteractive -File tools/scripts/test-pulso-accounts.ps1
```

The test uses a unique Compose project, temporary random secrets, isolated
PostgreSQL volume and ephemeral loopback HTTPS port. It checks anonymous
denial, registration, complete container recreation, the original session and
new sign-in. It removes the test volumes and temporary keys on exit. Never use
this test for actual accounts. Run only on an approved no-cost host.

After the ordinary restart, the script stops the stack and uses the
[test-only override](restore-check.yaml) for a [cold PostgreSQL backup](https://www.postgresql.org/docs/17/backup-file.html).
The source is read-only. Two networkless jobs archive the stopped cluster,
check the archive checksum and restore into a different, empty volume. The
second restore must refuse to overwrite it. The script verifies the actual
database mount, session, default wallet and wallet contents. The subsequent
loan, transfer, expense and income retries run against the restored cluster.

Only restore the archive created in this disposable run. Its checksum detects
accidental damage, not malicious replacement. The drill reuses the same image
and temporary keys. It does not back up keys, encrypt or export the archive,
test host loss or qualify recovery on the owner's deployment. Never apply the
override to an existing deployment or remove an existing volume to retry it.

The final Playwright check opens the built PWA at mobile width. Its Node
transport forwards same-origin requests to the real loopback edge with the
temporary CA. It creates a separate synthetic account and cash wallet,
holds the background bank preview response while creating the wallet and
discarding a draft, edits another draft and drops only the first successful
confirmation response. PowerShell restarts only this project's purchases
container, verifies a new start time and waits for health. The same tab
must recover the original receipt, one history entry and the expected balance.
This does not test installation on a phone or recovery after losing the tab.

The wallet migration uses its own schema, role and keys. Only the verification
profile receives the random wallet fixture ID. It checks concurrent additions,
owner isolation, signed balances and default choice before and after restart.
Use a fresh disposable volume: init.sql does not upgrade existing volumes.
Never remove an existing data volume to apply this bootstrap.

PostgreSQL listens only on loopback within its network namespace. The separate
Identity, Wallet, Expense, Income and migration containers share that namespace to
reuse the local persistence adapter without exposing the database. The gateway
uses identity-api:8080, wallet-api:8081, expense-api:8082 and income-api:8083
only on the private network.
Bootstrap creates distinct roles; migrations run as schema owner. Runtime has
no migration or bootstrap credentials. Keep the generated keys private and
stable across restarts. Lost keys are not regenerated against existing storage.

Pulso requires explicit secrets and a
validated schema before Identity serves traffic. Its /health/accounts probe
tests storage; full service readiness still reports pending broker transport.
Caddy serves the Ukrainian/English PWA and proxies only the five email
account endpoints, six [wallet paths](../../backend/services/wallet/README.md)
including transfer and loan confirmation and previews, the authenticated [monobank command](../../web/pulso/README.md)
and `/purchases/v1` and `/incomes/v1`. POST requires a confirmation ID to create a record
(201). An identical retry returns the same transaction (200); a changed amount
with that ID conflicts (409). GET returns the owner's latest 50 active records
and totals across all active records by wallet and currency. The test repeats
confirmation after container recreation and checks another session cannot write
to a foreign wallet or read its history. Expense and Income have separate migration and
runtime roles and keys. This checks persistence, not outbox delivery. Wallet
balances and previews reconcile income, transfers, personal loans and purchases.
After recreation, a separate browser signs in to the seeded test account and
checks the live daily calculation, weekly score explanation and due-bill bell.
The same browser loses a real expense receipt, simulates a disconnected
session check and a mismatched identity, then reconnects. It verifies that
the wallet stays hidden until revalidation and an explicit retry recovers
the original transaction, with one debit. This is same-tab recovery only.
It reads only the disposable account via a private input pipe. No wallet response
is stubbed in this path. The browser also creates and closes an optional savings goal. The API fixture
checks two goals before a transfer and after container recreation, including
owner isolation, an idempotent close and rejection of stale creation retries.
The fixture checks loan receipt recovery after restart, owner isolation, partial
and full repayment, and unchanged income and purchase history. Loan checks
exercise the HTTPS API, not a PWA loan interaction.
The fixture retries a transfer after recreation and races a transfer with a purchase
for the same funds. Both depend on the same PostgreSQL database for the shared
transaction lock, without sharing business tables. The restart check also
covers spending the exact available amount, cash shortfall and a signed credit
balance. Test batches wait for fresh 60-second Identity windows because they
share one loopback address. The live guidance sign-in has its own window;
the API replay checks finish before the capture window starts. After the income
browser and savings checks, the suite verifies a fresh wallet overview and
waits for a new window before the transfer review, lost receipt and balance checks.
The PWA client test drops
a receipt after commit and retries the same confirmation before reading back.
No internal service publishes a direct host port. The wallet API is Linux-only:
the Windows inventory validator accounts for it separately and rejects it in
the installer manifest.
The test checks the shell, assets, route isolation and full restart flow via
HTTPS. A disposable local CA is trusted only by the test clients; Caddy
does not install trust on the host. This is not publicly trusted TLS or device
acceptance. A disposable read-only Node 22 container shares the edge network
namespace and mounts the public test root and two client test files.
It verifies the PWA account module against the gateway, including logout and
rejection of revoked access, two independent accounts and return as the same
owner with a fresh session. The wallet API checks cover decimal totals,
duplicate rejection, default selection, cross-account isolation, revocation
and re-entry. The same PWA session client creates debit and cash wallets,
reconciles a duplicate, separates currencies and verifies the default.
Qualify a supported .NET runtime, protected
production keys, backups and public TLS before exposure.
