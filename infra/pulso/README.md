# Pulso private Linux account slice

On a disposable Linux Docker host with Compose v2 and PowerShell 7.4+:

```sh
pwsh -NoProfile -NonInteractive -File tools/scripts/test-pulso-accounts.ps1
```

The test uses a unique Compose project, temporary random secrets, isolated
PostgreSQL volume and ephemeral loopback gateway port. It checks anonymous
denial, registration, complete container recreation, the original session and
new sign-in. It removes the test volume and temporary keys on exit. Never use
this test for actual accounts. Run only on an approved no-cost host.

PostgreSQL listens only on loopback within its network namespace. The separate
Identity and one-shot migration containers share that namespace to reuse the
existing local-only persistence adapter without exposing the database. Only
Identity HTTP is reachable by the gateway on the private network (identity-api).
Bootstrap creates distinct roles; migrations run as schema owner. Runtime has
no migration or bootstrap credentials. Keep the generated keys private and
stable across restarts. Lost keys are not regenerated against existing storage.

Only the auth route group is active. Pulso requires explicit secrets and a
validated schema before Identity serves traffic. Its /health/accounts probe
tests storage; full service readiness still reports pending broker transport.
No Caddy, public HTTPS, PWA connection, backup qualification or deployment
is claimed. This internal test uses the repository build baseline; qualify a
supported runtime before any public exposure.
