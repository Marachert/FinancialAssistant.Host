# Pulso: target and current implementation

Target: one Linux VPS with Docker Compose. Serve the mobile PWA and REST gateway
over HTTPS through Caddy. Only the edge is public. Keep service-owned PostgreSQL
data, private keys and backups outside replaceable containers. Retain RabbitMQ
where the confirmed transaction path depends on it. Require explicit unprivileged
runtime identities, tenant isolation, migrations, health checks and restore proof.

**Not publicly deployable yet.** The [private Linux account stack](../../infra/pulso/README.md)
serves Pulso and the authentication gateway on one loopback HTTPS origin.
Identity uses PostgreSQL, not the historical in-memory Compose example.
The PWA verifies the current session and keeps its demo separate. The private
fixture exercises wallets, purchases and income. Its [cold restore drill](../../infra/pulso/README.md)
uses disposable storage and the same keys. Secure persistent return, public
TLS and recovery on the owner's deployment remain unverified. Do not publish
the test stack or reuse the disposable test keys.
Qualify a supported .NET runtime before exposing the service. The monitoring
web project is not the consumer PWA.

See [product](../product/README.md), [queue](../agent/LOCAL_BACKLOG.md) and
[acceptance](../agent/POC_PROGRESS.md). No hosting purchase is authorized.

## Historical implementation evidence

The following Windows priorities and readiness figures predate Pulso. Preserve
the tested components and contracts, not the previous deployment plan.

Delivered FIN-209 work adds guarded restore preparation for a trusted, newly owned
inactive target, including exact-journal resume and full artifact authentication
before target mutation. Fresh November30 full1727/1727 tests across26 projects,
including Recovery264/264, passed with zero failures/skips; restore/Release build
passed with zero errors and five existing warnings. Format passed with zero
changes across1305 files. PR316 merged as `35ab723bda91cf6e781f920cbd160baada318a6f`
at `2026-11-30T20:32:10Z`, all five exact-head checks green, CI1727/26 and review
clear. FIN-278's [ordered execution core and protected journal](../engineering/windows-native-installation-engine.md)
were delivered by PR317, actual merge `b8d37f0752fe55a812fa6011857fa1ca65e61bcb`
at `2026-12-08T05:47:52Z`, final `6915e41a9dae1f72ebe290b5e9013f520f2a2eeb`,
all five exact-head checks green, CI1778/27 and re-review clear. Qualified release/
plan and pinned-byte enforcement were delivered by PR318, actual merge
`d7cdb17ea39da42e4bd658d971ad2cf8f6bbbd7d` at `2026-12-08T06:43:30Z`, final
`aa958f7bb3471bfe9c86643d00f62fe3038fc689`, all five exact-head checks green,
CI1858/27 and review clear. Outer offline archive inspection/protected staging is
delivered by PR319: actual merge `edebbea98e179779ca7feddf519fb66f3949eeee` at
`2026-12-08T11:12:52Z`, final `b9aac148fc045f11bb4834c9943feb86c8bd8d2e`, all five
exact-head checks green, CI1923/27 and configured review clear.
Scoped196/196 and full1923/1923 across27 passed with zero failures/
skips, finished `2026-12-08T10:59:01.2746673Z`. Final format passed with zero
changes across1326 files. Actual read-only Windows SCM inspection and a disabled
registration preview passed scoped restore/build0warnings/0errors,222/222 Windows
tests, format0/1328 and privacy/docs checks. PR320 merged as
`117b847b41d49d9b7d7c0eddbdb0aee1b292f558` at `2026-12-08T11:53:31Z`,
all five checks green, CI1949/27 and review clear. An internal create-only,
disabled service registration step was delivered by PR321, actual merge
`7216d3d663899de05767e6b34b5ff5fea55658db` at `2026-12-08T12:11:24Z`, all five
checks green, CI1969/27 and review clear. Signed staged service application file
layouts and bytes were delivered by PR322 (actual merge
`ae710b3a11c0c980f5ea542a5b94f13cb3ac2617`, `2026-12-08T12:42:38Z`, CI2018/27).
The file publisher and registration binding were delivered by PR323 (actual
merge `4c6ad3f0a665b147e3a63f288a096c4dd08e4a80`, `2026-12-08T13:08:54Z`,
CI2031/27 and review clear). PR324 joins their read/apply steps to the protected
journal (actual merge `2a13cc0b2c29d8220f2ad2d190c10018d9e26425`,
`2026-12-08T16:18:26Z`, CI2043/27 and review clear). The local OS compatibility
gate was delivered by PR325 (actual merge `f423ed1db4419ddd3663f6732f45ce5971e5d2b5`,
`2026-12-08T16:31:00Z`, all five exact-head checks green, CI2066/27 and review
clear). The machine .NET dependency probe was delivered by PR326 (actual merge
`c1decf0fcda38a8af74cc92d983b1802c8e9632b`, `2026-12-08T17:18:29Z`, exact-head
CI2084/27 and review clear). PR327 binds offline .NET packages to the verified
operation staging lease (actual merge `6a3cee3514066b389dd479322b2660437cbf96b8`,
`2026-12-08T17:28:09Z`, CI2088/27 and review clear). PR328 journals each package
attempt and restart gate (actual merge `90410f45a3726e4fdac04e16262c718327100069`,
`2026-12-08T20:36:54Z`, CI2101/27 and review clear). PR329 prepares the
protected execution files (actual merge `20ba871cd7a77da21798b93022fbca1812cc335f`,
`2026-12-08T20:46:32Z`, CI2106/27 and review clear). PR330 delivers the bounded
.NET process adapter (actual merge `52cb8c34f1df52158509278155b8bf05540aa873`,
`2026-12-08T20:56:34Z`, CI2111/27 and review clear). PR331 verifies local Windows
startup evidence (actual merge `fc2e4deb2cb97e8d08449248fcaaa7032f0f8749`,
`2026-12-09T06:04:20Z`, CI2118/27 and re-review clear). PR332 composes the
.NET prerequisite subset (actual merge `58e625dd6b8f94979874c9e6c6ef208930b8a23e`,
`2026-12-09T06:16:25Z`, CI2133/27 and review clear). PR333 integrates .NET in
the journaled Windows Dependencies step (actual merge `ac903e788d6f27edfecef26a4e61fe98cb696bf5`,
`2026-12-09T06:27:15Z`, CI2144/27 and review clear). PR334 prepares the offline
PostgreSQL server files (actual merge `8d14af667684527c03e590fe3141723f15d9d60e`,
`2026-12-09T06:47:11Z`, CI2161/27 and review clear). Current work connects
cluster initialization to durable receipts. The external authenticated bootstrap, complete
dependency handler, remaining lifecycle adapters, complete installer and
service activation remain pending.
The immediate delivery priority is FIN-278's
installation execution path, then WPF and a runnable bundle. See the
[preparation contract](../engineering/windows-native-recovery.md#restore-preparation-contract).

Current FIN-209 follow-on adds separately scoped Receipt/AI recovery, not complete
application backup: PostgreSQL schemas and portable keys plus encrypted objects
restored into a different, initially empty protected NTFS root. Actual scoped
restore/crash/restart passed `2026-11-21T13:21:55.0563799Z`, preserving exact
candidate decimals, quota/request claims, object bytes, retention and tombstones;
durable completed/failed/reserved requests do not invoke the synthetic provider.
Normal delivery is unchanged; bounded Receipt outbox inspection uses the native
decoder without writing its scan cursor. Full local1623/1623 across26 projects,
zero failures/skips, finished `2026-11-21T13:50:46.6575995Z`; format, privacy and
documentation gates passed. PR315 was subsequently verified merged as
`8368c5054725819293a52c4b797b7fd1da8eabf1` at `2026-11-22T22:01:20Z`, with all
five exact-head checks successful and configured review clear.
[Recovery contract](../engineering/windows-native-recovery.md).

Reviewed for FIN-269 against merged FIN-194, PR #247, commit
`783f22746d3902181153076b0871121311e8f4f7` (2026-09-10).
Use the [live closure ledger](../agent/POC_PROGRESS.md) for subsequent progress;
this page describes capability boundaries, not deployed-environment acceptance.

## Capability Map

FIN-276 merged implementation adds opt-in native RabbitMQ producer/outbox and
consumer/inbox workers for confirmed financial changes through Analytics, Score,
Recommendation preparation and minimized Audit, plus scoped Profile HTTP input.
Actual synthetic financial convergence/crash/restart/replay passed locally,
including the repository-owned runner, without manual projector or provider calls.
PR295 is actually merged as `d142b075dced5847da8f12f9d237763e50d06e2c`; local verified
completion after FIN-286 is 197/215 (91.6%), P9 21/39 (53.8%), FIN-270 15/19 open.
Installed and first-user gates below remain distinct. See the
[native lifecycle evidence and limitations](../engineering/native-lifecycle-delivery.md).

FIN-286's [full native persistence qualification
matrix](../engineering/native-persistence-qualification.md) is locally Verified Merged
through PR297, actual `d1704ab108892d8ee7007633066d5d9a21d751d5`, with Jira
reconciliation pending. All nine actual database scenarios and separate native-file
recovery passed, including live uncommitted domain/outbox interruption. This does
not grant installed or first-user acceptance.

FIN-207's [native HTTPS increment](../engineering/windows-native-https.md) is
actually merged through [PR299](https://github.com/Marachert/FinancialAssistant.Host/pull/299),
protected squash `f3e117ce127d4f204bb2a88d568badaf6ad3e358` at
`2026-11-02T14:30:58Z`. Final reviewed head
`d057950852f78b163bef5ca913384c38fa1431d0` passed all five checks, configured
re-review and full1344/1344 local tests. The valid proxied-body413 finding was
fixed and regressed through real dispatcher/exception components before resolution
after green. FIN-207 remains open for FIN-278/approved-host qualification; this
implementation merge adds no POC completion credit or first-user readiness.

FIN-208's [protected configuration runtime component](../engineering/windows-native-protected-configuration.md)
is actually merged through [PR301](https://github.com/Marachert/FinancialAssistant.Host/pull/301),
protected squash `63fe6b12e8ba2e9cd6f7e24a16b52c91cf74cfb6` at
`2026-11-02T20:45:37Z`. Final reviewed head
`b2072ab474616f6eb854619555d66da28814e7ea` passed all five checks, configured
re-review and final full1451/1451 local tests. Six new regressions reproduced and
fixed the valid missing-packaged-baseline startup finding before evidence-based
resolution after green. Actual privileged provisioning, admin bootstrap,
coordinated rotation, WPF/recovery integration and approved-host qualification
remain pending. FIN-208 stays open and adds no completion credit or readiness.

FIN-209's [portable authenticated recovery primitives and owned
Income/Expense recovery drill](../engineering/windows-native-recovery.md) are
actually merged through [PR303](https://github.com/Marachert/FinancialAssistant.Host/pull/303),
protected squash `379e6fc630b62aa0f1f269188db89c3e45ac66bd` at `2026-11-03T08:21:44Z`,
final `4515a8229b89a43a0e94866d2972369b84df8237`. All five exact-head checks and
configured review passed with no findings; local full1484/1484 passed.
The drill restores separately encrypted schemas and key bundles into a new empty
target, proves wrong-key denial, exact financial reconciliation and immutable
replay, then repeats after an actual database crash/restart. This is a bounded
two-owner component, not complete POC backup, installed acceptance or completion
credit. All-owner consistency, objects, protected configuration, scheduling and
FIN-278/280 integration remain open.

The follow-on FIN-209 manifest validator is actually merged through
[PR305](https://github.com/Marachert/FinancialAssistant.Host/pull/305), actual
`edc4a76155d68ebed032bbca06845de7b810c000` at `2026-11-03T08:57:26Z`, final
`5dc07721b8dcef2bccd8a7228ed0810e414481d7`, all five checks/review clear and
full1528/1528 local tests. It binds a complete 30-resource inventory to
authenticated artifact identities, lengths, digests, schema/migration metadata
and conservative broker/search policies. It deliberately rejects the four-
artifact drill as complete POC backup. Metadata validation does not perform
quiescence, capture, bundle-content reconciliation or target activation; see
the [recovery boundaries](../engineering/windows-native-recovery.md).

The portable package layer is actually merged through
[PR306](https://github.com/Marachert/FinancialAssistant.Host/pull/306), actual
`ce26f8344982b884e2f5ba0cb4c01fc1b6fd5ce6` at `2026-11-03T09:35:20Z`, final
`ab4297866f02158bd4ee8d1573e68bdab7e74723`, all five checks/review clear and
full1551/1551 local tests. It constructs and writes the complete encrypted inventory
to caller-owned empty streams, and returns an imported package only after its
manifest and every artifact authenticate. This is not actual cross-resource
capture, secure destination provisioning/publication, scheduling or full business
restore; the installer must enforce those boundaries before first-user acceptance.

The protected Windows package destination is actually merged through
[PR307](https://github.com/Marachert/FinancialAssistant.Host/pull/307), actual
`938ba7d3af08a015ab22178e497fe9da79cfec61` at `2026-11-04T10:10:10Z`, final
`02f0a83d0bfb63a76c0b2f55bb872dfe2a29b951`, all five exact-head checks/re-review
clear. The valid abandoned-temporary-file finding was fixed, tested and resolved
with evidence after green. Full local1557/1557 and final scoped105/105 remain
separate verification results. The destination reuses native file ACL/link/lease checks,
flushed atomic no-overwrite writes and readback verification. Identical retries
are idempotent; conflicts/corruption are preserved and rejected. This does not
provision roots, capture source state, schedule retention or qualify installed
restore. Existing native-file constructor/default limits remain unchanged.

The coordinated capture component is actually merged through
[PR308](https://github.com/Marachert/FinancialAssistant.Host/pull/308), actual
`e469e2b1bd7c27046078a4656af0802cfd850ead` at `2026-11-04T20:39:29Z`, final
`5b1ac33fa8189f7f5f05b6d2ae6dabac70ff01d9`. All five exact-head checks and configured
re-review passed; final decoded CI verified1,614 tests across26 projects, no failures
or skips. A test-only TLS fixture repair resolved an initial CI failure without
changing production limits. This component orders a trusted exclusive source boundary,
ingress/scheduled-work freeze, broker drain, writer stop and repeated complete
quiescence checks around every required resource and package construction. It
clears transferred plaintext and rejects incomplete, stale, foreign or drifting
evidence. Concrete SCM/broker/SQL/object capture adapters and durable journal
recovery are still FIN-278/280 integration, not implemented by the orchestration
interface or certified by synthetic tests. No automatic writer resume or first-user
readiness is inferred. See the [capture contract](../engineering/windows-native-recovery.md#coordinated-capture-boundary).

An additional actual isolated Profile/Category restore scope now verifies portable
key access/wrong-key denial, a new empty target, exact preferences/taxonomy/events/
deletion-state hashes, independent roles and crash/restart with verified cleanup.
It is separate from the Income/Expense drill, not one atomic four-owner backup
or full13-owner capture. FIN-209 and installed/first-user acceptance remain open.

The Profile/Category increment is actually merged through
[PR309](https://github.com/Marachert/FinancialAssistant.Host/pull/309), actual
`53c0a3f41ce20c871a1a8231a596ac3c00eff9f4` at `2026-11-04T21:28:32Z`, final
`4f08be7332c4050c59e35f68d1440e19512e1540`, all five exact-head checks/review clear;
decoded CI1617/1617 across26 projects, no failures/skips. The next separate Identity
owned restore scope now captures compatible synthetic configuration/data keys,
checks restored account/session/challenge/outbox state and replay denial, and proves
rollback-contained native sign-in with actual JWT validation after crash/restart.
This is not real DPAPI export, a common five-owner snapshot, complete backup or
installed/first-user acceptance. No completion credit is added.

The Identity increment is actually merged through
[PR310](https://github.com/Marachert/FinancialAssistant.Host/pull/310), actual
`4f60aef945c09278fcdb86f63ce99583aea6687d` at `2026-11-04T22:50:26Z`, final
`2d01458b2243b958f44d4a86b40b3a1670296cb6`, all five checks green and review clear,
decoded CI1618/1618 across26 projects. The next explicit Intake recovery scope
groups its fixture's Transaction Intake, Income and Expense schemas/key artifacts;
it does not combine the separate Identity/Profile/Category drills into one complete
POC snapshot. No runtime topology/API or complete30-resource manifest change occurs.

The Intake increment is actually merged through
[PR311](https://github.com/Marachert/FinancialAssistant.Host/pull/311), actual
`b0045e0a24ddfdb7a23cdf382654ca102185c4c6` at `2026-11-04T23:33:56Z`, final
`177b3c6c45dd5e7a99d9d504fa6d5346b756ef26`, all five exact-head checks/review clear,
decoded CI1619/1619 across26 projects. The next Audit recovery scope adds bounded
full entry/replay-receipt snapshot comparison around semantic retention/replay
checks. Its empty Score counterpart is role-isolation evidence only. This adds
no service, public API, complete recovery or installed/first-user acceptance.

The Audit increment is actually merged through
[PR312](https://github.com/Marachert/FinancialAssistant.Host/pull/312), actual
`f6a00e883ecda69f4716b532a398dd8374a578d8` at `2026-11-05T00:22:41Z`, final
`67428cab193fd86c0bd77c46a1e8b54cc4fcc550`, all five checks/review clear,
decoded CI1620/1620 across26. The next Summary/Analytics recovery scope verifies
all-record source digests around idempotent replay while preserving staged
rebuilds and pending publications. A bounded native read-only inspection method
uses the existing Analytics outbox decoder/order checks without advancing its
delivery cursor; no new public REST endpoint or runtime topology is introduced.

The Projections increment is actually merged through
[PR313](https://github.com/Marachert/FinancialAssistant.Host/pull/313), actual
`53cbc2ed55136858affcf9deceb4ebf06f429d74` at `2026-11-21T11:17:38Z`, final
`1f4401d5444e7532d06733019032d18788873291`, all five exact-head checks/review clear,
decoded CI1621/1621 across26 projects. The next separate Score/Recommendations
recovery scope passed its separate actual restore/crash/restart and local
full1622/1622 across26 projects; PR314 was subsequently verified merged at
`2026-11-21T13:00:38Z` as `95471121cd6cc720f56dee6a7979ededd9cb7320`, all five
exact-head checks green and configured review clear. This historical snapshot
is distinct from the current Receipt/AI increment above.
It preserves pending work and private order rather than reusing mutating
normal-restart steps. No public API, runtime
topology, complete backup, installed acceptance or completion credit is added.

The 2026-09-15 [Windows-native deployment decision](windows-native-poc.md)
supersedes the Compose POC target. FIN-270 is implementation work: no WPF
installer or accepted native Windows runtime is claimed by this document.

| Area | Implemented repository baseline | Separate target or runtime gate |
| --- | --- | --- |
| Gateway | REST routing, JWT/role checks, exact public allowlist, trusted context, rate limits and safe errors | Route activation and destinations are environment-controlled; not every handler is enabled by repository defaults |
| Native HTTPS perimeter | FIN-207 [opt-in direct Kestrel TLS contract](../engineering/windows-native-https.md), pinned machine-certificate/private-key policy, header/Host/private-endpoint boundaries and free loopback TLS tests | FIN-207 remains open: FIN-278 integration, actual service certificate/firewall and approved-host acceptance are pending; no completion credit or public exposure |
| Native protected configuration | FIN-208 [typed immutable plans, machine-DPAPI packages, read-only service-bound artifact reader and mandatory SCM loading](../engineering/windows-native-protected-configuration.md), with conservative rotation preflight | FIN-208 remains open: privileged atomic activation, coordinated rotation, first-admin bootstrap, WPF integration, portable recovery and approved-host qualification are pending; no completion credit |
| Native portable recovery | FIN-209 [authenticated portable artifacts/key wrapping and actual Income/Expense restore drill](../engineering/windows-native-recovery.md), with wrong-key denial and crash/restart business verification | FIN-209 remains open: complete cross-owner backup, receipt objects/configuration, scheduling, installer integration and approved-host qualification are pending; no completion credit |
| Identity/Profile/Category | Deterministic authentication/session/provider-validation handlers, profile preferences and taxonomy | Stable secrets, durable stores and real provider configuration; phone delivery adapter is disabled by default |
| Intake/Receipt/AI | Editable drafts, review/reject/confirm, receipt/OCR processing and controlled provider abstractions | Approved provider budgets, privacy configuration and end-to-end hosted operation |
| Income/Expense | Separate native PostgreSQL authoritative records, atomic minimized outbox, immutable confirmation replay and lifecycle contracts | Financial delivery FIN-276 and scoped database recovery FIN-286 verified; installed and full backup/restore acceptance remain |
| Summary/Analytics | Separate owned PostgreSQL projections, strict replay and scoped generation recovery; deterministic dashboard composition | Financial Analytics delivery verified in FIN-276; Summary/remaining integration, settings-only refresh and installed acceptance remain |
| Financial Score | Owned PostgreSQL projections, deterministic score factors/history, neutral first reads and atomic immutable outbox | Financial source/settings delivery verified in FIN-276; settings-only refresh and integrated/installed acceptance remain |
| Recommendations/Notifications | Owned PostgreSQL facts/lifecycle, explicit preferences, trigger deduplication, prepared/read state and atomic immutable outbox | Push/web adapters are non-sending placeholders; no real delivery or deferred quiet-hours scheduler claimed |
| Mobile | Home/Add/Insights/Settings, authentication/onboarding, text/receipt draft review, dashboard, inbox and resilience states | Native audio, complete wallet/debt/reserve flows, signed stores and tester acceptance are not all delivered |
| Monitoring/Audit/MCP | Safe operational aggregates, append-only audit contracts and six allowlisted read-only MCP tools | Durable history, complete producer wiring and approved operational acceptance |
| Admin web | Protected React dashboard, memory-only sessions, service status, bounded recent/failed jobs and AI/OCR summaries | Support lookup is disabled; job history is process-local (200 observations, 24 hours), not a durable job scheduler |
| Infrastructure | Retained legacy Compose topology/runbooks; versioned native inventory and [Windows Service process hosting](../../backend/shared/hosting/README.md) | WPF installer, actual registered Windows Service acceptance, durable adapters, approved host/TLS/secrets/recovery and real client installation (FIN-270) |

The internal admin app is not a consumer web application. The product still targets
Android, iOS and Web, but repository directories alone do not establish delivery.

FIN-282 adds [native Identity PostgreSQL adapters](../engineering/identity-native-persistence.md)
for accounts, sessions, challenges/rate state and transactional outbox intents.
Development adapters remain process-local. Native broker delivery/readiness is
not implied by the financial-only FIN-276 proof. FIN-283 adds [separate Profile/Category PostgreSQL
adapters](../engineering/profile-category-native-persistence.md), exact preferences/
catalog rehydration, owner-isolated updates and atomic Category/outbox intents.
Other domain adapters remain their own follow-on tickets. This is not installed-host
or first-user acceptance; developer/test adapters remain process-local.

FIN-275 adds [native Income/Expense persistence](../engineering/financial-records-native-persistence.md)
with atomic record/outbox commits, immutable original replay checks and exact
financial rehydration. Confirmation remains event-driven; transport is not
implemented by the storage adapters. Developer/test stores stay process-local.

FIN-284 adds [native Intake drafts and confirmation intent](../engineering/intake-native-persistence.md):
atomic owned indexes/state/outboxes, explicit bounded encrypted source retention,
replay/rollback/restart safety and parsing outside SQL. Native Intake registers no
financial-owner stores/consumers and does not promise synchronous owner visibility.
Live transport/inbox, orchestration and installed acceptance remain separate.
Implementation PR283 was independently verified merged as
`48c7c0941b4b58cf3f7884c5c16182a9803f6594` on 2026-10-15; FIN-284 is Done.
FIN-277 is Done after actual PR285 merge `dfe9692f1da22aa22e864d4eb9932d5e67316af0`
at `2026-10-15T18:24:45Z`. FIN-285 adds
[Receipt/OCR and AI workflow persistence](../engineering/receipt-ai-native-persistence.md)
on those protected native objects: atomic metadata/index/outbox state, exact candidate
decimals and separate AI metadata/usage/request reservations. No file-only success,
volatile native workflow fallback or paid provider is permitted.
FIN-285 is Done after actual PR287 merge `8a3d53f9508de9eb1577ff377dbe49c73403e4a5`
at `2026-10-19T20:26:56Z`, final297354d/all5CIgreen and zero-total review fixed.
Its closure census is192/215(89.3%), FIN-27010/19 and P9 16/39(41.0%);
native delivery, remaining owners, installer and first-user gates remain required.

FIN-287 adds [separate native Summary/Analytics projections](../engineering/native-projection-persistence.md):
module-owned Summary credentials without another host/port, exact durable read models,
immutable replay/latest-revision guards, atomic Analytics publication intents and
scoped staged rebuilds. The native settings provider distinguishes explicitly known
unconfigured values from unavailable/expired input; native delivery readiness stays
separate from installed acceptance after FIN-276. An Analytics-stage refresh handoff alone is not completed Score
or Recommendation execution. Synthetic database evidence does not certify installed
Windows, live broker/settings ingestion or first-user readiness.
FIN-287 is Done after independently verified actual PR289 merge
`e6b8f6abc8dac24911eafda65f6515a7feed384a` at `2026-10-20T21:12:28Z`,
finalf697631/all5CIgreen/completedreview no findings. Its fresh closure census is
193/215(89.8%), FIN-27011/19 and P9 17/39(43.6%); first-user Not Ready.

FIN-288 adds [native insight persistence](../engineering/native-insights-persistence.md):
separate Score and Recommendations/Notifications roles, deterministic factors and
history, atomic receipts/outboxes, lifecycle/read state and explicit settings/
preferences. The combined isolated PostgreSQL initial/crash/restart fixture passed
on 2026-10-29. PR291 is independently verified merged as
`c4e6a9e15ab2602aa1d68fc45b48bf4899634e60` at `2026-10-29T10:11:34Z`,
final5b9a5c0/all5CIgreen/completedreview no findings. At FIN-288 closure, local fixed-scope progress was
194/215(90.2%),P918/39(46.2%),FIN27012/19; last live Jira baseline193/215 remains
separate with reconciliation pending. First-user Not Ready. No live broker/Profile
ingestion, actual notification send or installed acceptance is claimed. Native
hosts fail closed rather than selecting memory/legacy consumers. While Jira is
suspended, [owner-approved local tracking](../agent/LOCAL_BACKLOG.md) records scope
without fabricating Jira transitions or awarding unfinished-work progress.

FIN-289 adds merged [native append-only Audit persistence](../engineering/native-audit-persistence.md)
with independent PostgreSQL roles/keys, immutable replay receipts, bounded
correlation lookup and durable minimum-retention/cleanup state. Isolated database
initial/crash/restart and native HTTP failure/access tests passed. PR293 is
independently verified merged as `f870733b35bc1d74a4248f882d4426faeef1e92e` at
`2026-10-29T13:53:43Z`, final77adda4/all5CIgreen, both valid findings fixed/tested/
evidenced/resolved after green and completed re-review no findings. Nine post-merge
Confluence full bodies were verified. At FIN-289 closure, local progress was195/215(90.7%),P919/39(48.7%),
FIN27013/19open; last live Jira baseline remains193/215, pending reconciliation.
First-user Not Ready. Audit remains minimized technical metadata, never
financial authority or raw financial/provider content. Live producer/transport
wiring, integrated privacy/backup recovery and installed acceptance remain separate.

The [FIN-275 ownership inventory](../engineering/native-financial-persistence-scope.md)
separates its original seven-owner persistence scope into FIN-275 financial records/
event confirmation, FIN-287 Summary/Analytics, FIN-288 Score/Recommendations/
Notifications and FIN-289 append-only Audit. Planning does not implement those siblings;
FIN-284 follows its verified financial-owner prerequisite rather than writing those
tables or using native in-process financial repositories. Confirmation remains
Intake outbox -> FIN-276 -> matching owner inbox/store/outbox; owner APIs only
reconcile status for Intake and never introduce another write path. All siblings remain
required for FIN-270; their scoped database verification is recorded by FIN-286,
without waiving installed, backup or first-user gates.

## End-To-End User Scenario

FIN-277 adds [protected native adapters](../engineering/windows-native-adapters.md):
restart-safe encrypted receipt objects with ACL/path/key/retention controls,
disposable bounded service-health observations and a private technical diagnostic
sink. FIN-285 native Receipt metadata fails closed when owned storage is invalid; native reliable
delivery outside the confirmed financial path remains an integration gate. The local sink does not qualify retained native collectors,
Elasticsearch, Audit authority or installed-host acceptance. No live provider is enabled.

The implemented contracts support this flow when the required routes, adapters
and environment are enabled and verified:

1. Authenticate through the public gateway and complete profile/onboarding.
2. Submit synthetic text or a receipt; Intake/Receipt/AI produce a draft with
   candidate fields, confidence and explicit ambiguities.
3. Review, correct, reject or confirm. Confirmation validates deterministically
   and records Intake outbox intent; the matching Income/Expense commit follows
   asynchronously, never a synchronous write RPC. AI never writes the ledger.
4. Owned events feed projections, dashboard/score and recommendation preparation.
5. Read the resulting financial overview and inbox through protected APIs.
6. Operators inspect safe monitoring/audit signals, not raw user input or receipts.

Failures retain explicit loading/error/retry/review states. A failed provider,
unconfirmed draft, disabled route or non-sending notification adapter must not be
reported as a successful financial write or notification delivery.

See [financial core flow](financial-core-e2e-flow.md),
[mobile UX](../product/mobile-poc-ux.md), and
[Confluence diagrams](https://marachert.atlassian.net/wiki/spaces/FA/pages/557178).

## Known Concept Differences

- Current mobile navigation uses four tabs. Earlier no-bottom-navigation and
  all-circular-metric concepts are targets, not descriptions of every screen.
- Text and receipt capture are implemented. A voice-transcript source enum does
  not prove native audio recording or transcription exists.
- Current profile bootstrap defaults are en-US/UTC/USD. Ukrainian/UAH is product
  intent, not an already-applied default change.
- A period's income-minus-expense flow is not a bank/cash/available balance.
  Full wallet, transfer, debt and reserve APIs in earlier concepts are not all
  implemented by Summary or Analytics.
- Current amount contracts use decimal amounts. Older `amountMinor` design
  examples must not cause silent scaling by 100 or incompatible renaming.
- [Storage policy](storage-policy.md) distinguishes preferred PostgreSQL
  durability from existing in-memory and Elasticsearch contracts.
- Identity still emits legacy `user.signed_in.v1`; the newer shared naming rule
  rejects underscores. Preserve compatibility until a versioned migration is
  explicitly implemented, tested and documented.

## Acceptance Boundary

POC percentage counts canonical Jira leaves, not elapsed time or production
readiness. First-user testing remains Not Ready until the ledger's runtime,
privacy, provider-cost, integration, deployment and client-installation gates have
evidence. Do not invent a calendar ETA, completed restore drill or live delivery.

Implementation references: [Identity sessions](../engineering/identity-session-lifecycle.md),
[gateway groups](../engineering/gateway-public-api-groups.md),
[notification adapters](../engineering/notification-delivery-adapters.md),
[admin API](../api/monitoring-admin-v1.md), [MCP contract](../api/mcp-server-v1.md),
[release tests](../engineering/backend-release-test-suite.md),
[Windows POC](../../infra/windows-poc/README.md).
