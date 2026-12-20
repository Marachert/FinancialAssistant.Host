# Pulso mobile web

In `web/pulso`, with Node 22 and npm, run `npm ci`, `npm test` and
`npm run dev`. Open the loopback URL printed by esbuild. Serve only the
built `dist/` directory over HTTPS for future phone testing, never the dev server.
Icons are generated at build time. The locale preference is the only stored value.

HTTP is demo-only. The [private Linux stack](../../infra/pulso/README.md)
serves the PWA and account API on one HTTPS origin. Use synthetic accounts only.
Register or sign in with email and password. The client verifies the user and
session via /me before opening the account screen. When backgrounded, the PWA
hides account content and verifies the same user and session again on return.
A failed check requires a new sign-in. Access and refresh values
stay in memory; re-enter credentials after reload or access expiry. Sign out
before closing to revoke the session. A failed sign-out still clears local
state and warns when server revocation is unconfirmed. Closing the tab alone
does not revoke a server session. No automatic renewal or persistent login.

The separate demo uses synthetic data. No live balances, camera, audio,
provider calls or offline transaction queue. No service worker caches private
responses. The installation metadata is not evidence
of installation on a real device. Validate standalone launch, relaunch,
locales, touch targets and reduced motion on both Android and iPhone before
claiming PWA acceptance.
