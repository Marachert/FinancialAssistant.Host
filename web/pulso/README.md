# Pulso mobile web preview

In `web/pulso`, with Node 22 and npm, run `npm ci`, `npm test` and
`npm run dev`. Open the loopback URL printed by esbuild. Serve only the
built `dist/` directory over HTTPS for future phone testing, never the dev server.
Icons are generated at build time. The locale preference is the only stored value.

This is an unauthenticated, synthetic preview. No live balances, input, camera,
audio, credentials, provider calls or offline transaction queue. No service
worker caches private responses. The installation metadata is not evidence
of installation on a real device. Validate standalone launch, relaunch,
locales, touch targets and reduced motion on both Android and iPhone before
claiming PWA acceptance.
