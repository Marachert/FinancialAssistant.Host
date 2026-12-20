# Confluence And GitHub Documentation Maintenance

Documentation is part of delivery, not an optional
postscript. GitHub holds versioned implementation contracts, commands and the POC
ledger; Confluence holds discoverable product, architecture and operational
summaries. Neither should contradict merged behavior or silently treat a target
design as deployed functionality.

Owner release-first exception, 2026-11-23: Confluence synchronization is deferred
until after release and deployment. Keep implementation contracts, progress and
actual merge/test evidence current in GitHub; list deferred Confluence work in
`docs/agent/LOCAL_BACKLOG.md` for later reconciliation. Do not wait on unavailable
Atlassian connections/timeouts or invent remote updates. An uncertain write must
be read back before a later retry. GitHub CI/review/security and truthful readiness
remain mandatory; source documentation and financial correctness are not waived.

## Per-Change Gate

1. Read the local scope, GitHub sources and relevant tests. Jira is retired.
2. Keep current contracts, commands and limitations in the implementation PR.
3. Verify CI, reviews, `merged=true`, actual merge SHA/time and final head before local closure.
4. Update POC_PROGRESS.md in a guarded PR after each verified leaf.
   Record numerator, denominator, delta and first-user readiness separately.
   No verified scenario means zero credit. Do not change the frozen census.
5. The map below is for later Confluence maintenance only. Before any remote
   edit, read and back up the full current body, preserve human edits and page
   identity, use version protection and verify by reading back. Never overwrite
   from a truncated response or replay an uncertain update.

## Source-To-Page Map

| GitHub source area | Confluence owner pages |
| --- | --- |
| `README.md`, `docs/architecture/current-implementation.md`, `docs/agent/POC_PROGRESS.md` | [Home](https://marachert.atlassian.net/wiki/spaces/FA/pages/262339), [Overview](https://marachert.atlassian.net/wiki/spaces/FA/pages/458753), [Epic Map](https://marachert.atlassian.net/wiki/spaces/FA/pages/262618) |
| `docs/architecture/`, service READMEs | [Architecture](https://marachert.atlassian.net/wiki/spaces/FA/pages/262398), [Catalog](https://marachert.atlassian.net/wiki/spaces/FA/pages/589905), [Diagrams](https://marachert.atlassian.net/wiki/spaces/FA/pages/557178) |
| `docs/architecture/storage-policy.md`, Elasticsearch contracts | [Storage policy](https://marachert.atlassian.net/wiki/spaces/FA/pages/491621), [Data section](https://marachert.atlassian.net/wiki/spaces/FA/pages/557057), [Index catalog](https://marachert.atlassian.net/wiki/spaces/FA/pages/557260) |
| `docs/api/`, service contracts and gateway groups | [API index](https://marachert.atlassian.net/wiki/spaces/FA/pages/131075) and each affected contract page |
| Identity implementation/engineering guides | [Identity baseline](https://marachert.atlassian.net/wiki/spaces/FA/pages/1835031), [API](https://marachert.atlassian.net/wiki/spaces/FA/pages/1966104), [Sessions](https://marachert.atlassian.net/wiki/spaces/FA/pages/2129922), [Events](https://marachert.atlassian.net/wiki/spaces/FA/pages/2326539) |
| `docs/events/`, shared and service event contracts | [Event envelope](https://marachert.atlassian.net/wiki/spaces/FA/pages/262498), [Event governance](https://marachert.atlassian.net/wiki/spaces/FA/pages/622674), affected producer/consumer pages |
| `docs/product/`, mobile README and screens | [UX index](https://marachert.atlassian.net/wiki/spaces/FA/pages/524289), [UI specification](https://marachert.atlassian.net/wiki/spaces/FA/pages/131116), affected screen/flow pages |
| AI/OCR engineering and security guides | [AI/OCR index](https://marachert.atlassian.net/wiki/spaces/FA/pages/491541), [AI test plan](https://marachert.atlassian.net/wiki/spaces/FA/pages/622594), [Safety](https://marachert.atlassian.net/wiki/spaces/FA/pages/426153) |
| `docs/security/`, `docs/legal/` | [Security/privacy](https://marachert.atlassian.net/wiki/spaces/FA/pages/557077), [Privacy checklist](https://marachert.atlassian.net/wiki/spaces/FA/pages/590005), affected access/deletion/export pages |
| Monitoring/Audit/MCP/admin source and contracts | Catalog/Diagrams plus [Operational metrics](https://marachert.atlassian.net/wiki/spaces/FA/pages/622614), [Audit](https://marachert.atlassian.net/wiki/spaces/FA/pages/458833), [MCP](https://marachert.atlassian.net/wiki/spaces/FA/pages/262518) |
| `.github/workflows/`, test plans, `docs/delivery/`, `infra/` | [Testing](https://marachert.atlassian.net/wiki/spaces/FA/pages/131095), [Deployment](https://marachert.atlassian.net/wiki/spaces/FA/pages/425993), [Release checklist](https://marachert.atlassian.net/wiki/spaces/FA/pages/131336) |
| `AGENTS.md`, `docs/agent/`, delivery skill/scripts | [Delivery](https://marachert.atlassian.net/wiki/spaces/FA/pages/458773), [DoD](https://marachert.atlassian.net/wiki/spaces/FA/pages/426194), [Bootstrap](https://marachert.atlassian.net/wiki/spaces/FA/pages/4259842) |

## Audit And Safety

Inventory all current pages and repository Markdown before broad audits. Retain
intentional templates; do not fabricate meeting records, people, approvals,
deployments or dates. Check Markdown links, code paths, page IDs/titles and
source commit existence. Explain historical or compatibility exceptions.

Use immutable source links for audit evidence and relative links for repository
navigation. Distinguish code merged, local tests, exact-head CI, configured
environment, deployed system and first-user acceptance. Green synthetic tests
alone do not certify production readiness, privacy compliance or zero spending.

Never publish raw provider payloads, credentials, financial data or private
machine paths. Runtime checkpoints remain ignored and local; sanitize the
tracked report. On pause, persist the active issue/branch/PR/head, unfinished
verification and next priority, then release only the owned lock.
