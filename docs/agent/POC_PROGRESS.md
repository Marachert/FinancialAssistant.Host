# Pulso POC readiness

FIN-9001: [PR336](https://github.com/Marachert/FinancialAssistant.Host/pull/336) verified merged. Product baseline only: 0/10, +0 percentage points.

FIN-9002: [PR337](https://github.com/Marachert/FinancialAssistant.Host/pull/337) verified merged.
Bilingual preview only. No on-device installation proof: 0/10, +0 percentage points.

FIN-9003: [PR338](https://github.com/Marachert/FinancialAssistant.Host/pull/338) verified merged.
Linux account restart passed. HTTPS still pending: 0/10, +0 percentage points.

FIN-9004 (2026-12-20): [PR339](https://github.com/Marachert/FinancialAssistant.Host/pull/339) verified merged.
[Linux CI](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50661285248/job/156324425679)
verified clean Compose, private storage, healthy gateway, HTTPS and restart:
1/10, +10 percentage points. No public VPS or device acceptance.

FIN-9005 (2026-12-20): [PR340](https://github.com/Marachert/FinancialAssistant.Host/pull/340) verified merged.
PWA client login and revocation passed. Cross-account proof pending:
1/10, +0 percentage points.

FIN-9006 (2026-12-20): [PR341](https://github.com/Marachert/FinancialAssistant.Host/pull/341) verified merged.
[Linux CI](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50663784589/job/156332235169)
confirmed two separate identities, caller-scoped lookup, independent sign-out,
rejected old sessions and fresh sign-in: 2/10, +10 percentage points.
Identity only; wallet permissions and real-device installation remain unverified.

FIN-9007 (2026-12-20): [PR342](https://github.com/Marachert/FinancialAssistant.Host/pull/342) verified merged.
Twelve domain tests passed. No wallet runtime acceptance: 2/10, +0 percentage points.

FIN-9008 (2026-12-21): [PR343](https://github.com/Marachert/FinancialAssistant.Host/pull/343) verified merged.
Private PostgreSQL wallet storage passed restart checks. API and PWA still
pending: 2/10, +0 percentage points.

FIN-9009 (2026-12-21): [PR344](https://github.com/Marachert/FinancialAssistant.Host/pull/344) verified merged.
Wallet API verified, PWA setup and reconciliation pending: 2/10, +0 percentage points.

FIN-9010 (2026-12-21): [PR345](https://github.com/Marachert/FinancialAssistant.Host/pull/345) verified merged.
Single-input monobank preview tested with synthetic responses only. Live provider
approval and wallet reconciliation pending: 2/10 (20%), +0 percentage points.

FIN-9011 (2026-12-21): [PR346](https://github.com/Marachert/FinancialAssistant.Host/pull/346) verified merged.
[Linux client and storage checks](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50762077158/job/156643693400)
verified cash, debit, debt, unused credit and separate currency totals. Edge
verified editing, cancellation, retry, default and re-entry with synthetic
responses. Wallets: 3/10 (30%), +10 percentage points. Device testing pending.

FIN-9012 (2026-12-21): [PR347](https://github.com/Marachert/FinancialAssistant.Host/pull/347) verified merged.
Synthetic bank mapping survived restart, partial results and reordered accounts.
No posting, live provider or additional acceptance credit: 3/10 (30%), +0 percentage points.

FIN-9013 (2026-12-21): [PR348](https://github.com/Marachert/FinancialAssistant.Host/pull/348) verified merged.
Expense projection verified without mutation on Linux. Capture confirmation,
retry and durable readback pending: 3/10 (30%), +0 percentage points.

FIN-9014 (2026-12-21): [PR349](https://github.com/Marachert/FinancialAssistant.Host/pull/349) verified merged.
Wallet attribution survived record corrections and lifecycle tests. No end-to-end
expense posting yet: 3/10 (30%), +0 percentage points.

FIN-9015 (2026-12-21): [PR350](https://github.com/Marachert/FinancialAssistant.Host/pull/350) verified merged.
[2209 tests](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50847181703/job/156934379565)
passed. Expense checks ownership and rejects changed retries. Private API and
PWA confirmation still pending: 3/10 (30%), +0 percentage points.

FIN-9016 (2026-12-21): [PR351](https://github.com/Marachert/FinancialAssistant.Host/pull/351) verified merged.
[Linux HTTPS](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50849197888/job/156941423375)
verified one purchase across container recreation, conflicting retry rejection
and owner isolation. PWA confirmation still pending: 3/10 (30%), +0 percentage points.

FIN-9017 (2026-12-21): [PR352](https://github.com/Marachert/FinancialAssistant.Host/pull/352) verified merged.
[Linux](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50852399127/job/156952625155)
verified balances, signed debt, concurrent debit and replay at zero. Wallet
credit already counted; capture awaits PWA: 3/10 (30%), +0 percentage points.

FIN-9018 (2026-12-21): [PR353](https://github.com/Marachert/FinancialAssistant.Host/pull/353) verified merged.
[Linux client](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50855146674/job/156962040881)
retried a lost receipt with one debit. Edge with synthetic routes at 360/390 uk
and 1280 en verified cancel, edit, reopen and retry. A single real browser run
across a server restart is pending: 3/10 (30%), +0 percentage points.

FIN-9019 (2026-12-21): [PR354](https://github.com/Marachert/FinancialAssistant.Host/pull/354) verified merged.
[Linux Chrome](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50892582143/job/157092352965)
discarded a draft, edited and confirmed a purchase, lost the receipt, then
retried in the same tab after Expense restarted. One transaction, original
receipt and correct remaining balance: 4/10 (40%), +10 percentage points.
Physical phone installation and first-user acceptance remain pending.

FIN-9020 (2026-12-21): [PR355](https://github.com/Marachert/FinancialAssistant.Host/pull/355) verified merged.
[2215 tests and Linux browser rerun](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50894386608/job/157103421520)
passed. Income attribution survives revisions; posting still pending.
4/10 (40%), +0 percentage points.

FIN-9021 (2026-12-21): [PR356](https://github.com/Marachert/FinancialAssistant.Host/pull/356) verified merged.
[Linux Chrome](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50897634532/job/157109675984)
confirmed local capture with a delayed bank preview and receipt recovery.
4/10 (40%), +0 percentage points. Money remains open.

FIN-9022 (2026-12-21): [PR357](https://github.com/Marachert/FinancialAssistant.Host/pull/357) verified merged.
[2219 tests and Linux purchase regression](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50900121881/job/157118153359)
passed. Income confirmation logic verified; Linux income and PWA still pending.
4/10 (40%), +0 percentage points.

FIN-9023 (2026-12-21): [PR358](https://github.com/Marachert/FinancialAssistant.Host/pull/358) verified merged.
[2220 tests and Linux income replay](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50904231640/job/157132216655)
passed. A second session recovered one income receipt after restart and the
owner spent the exact credited balance. Money remains open: 4/10 (40%), +0 percentage points.

FIN-9024 (2026-12-22): [PR359](https://github.com/Marachert/FinancialAssistant.Host/pull/359) verified merged.
[2225 tests and Linux browser](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50930650794/job/157221880491)
verified salary review, cancellation, edited confirmation, lost receipt and
single credit after retry. Money remains open: 4/10 (40%), +0 percentage points.

FIN-9025 (2026-12-22): [PR360](https://github.com/Marachert/FinancialAssistant.Host/pull/360) verified merged.
[2227 tests and private Linux preview](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50950642799/job/157288876511)
verified both signed balances, isolation and unchanged funds. Transfer posting
and the PWA are still pending: 4/10 (40%), +0 percentage points.

FIN-9026 (2026-12-22): [PR361](https://github.com/Marachert/FinancialAssistant.Host/pull/361) verified merged.
[2230 tests and private Linux checks](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/50954824308/job/157302825186)
verified restart replay, isolation and single spend when a purchase races a
transfer. The PWA transfer flow, loans, repayments and savings remain open.
4/10 (40%), +0 percentage points.

FIN-9027 (2026-12-22): [PR362](https://github.com/Marachert/FinancialAssistant.Host/pull/362) verified merged.
[2230 tests and Linux browser checks](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/51088481441/job/157751895642)
verified transfer review, credit repayment, retry after a lost receipt and
unchanged net balance. Personal loans, repayments and savings remain open.
4/10 (40%), +0 percentage points. First-user testing: Not Ready.

FIN-9028 (2026-12-22): [PR363](https://github.com/Marachert/FinancialAssistant.Host/pull/363) verified merged.
[2230 tests and repeat Linux checks](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/51091100018/job/157761056660)
passed. Usage reserve policy only; no new product scenario.
4/10 (40%), +0 percentage points. First-user testing: Not Ready.

FIN-9029 (2026-12-22): [PR364](https://github.com/Marachert/FinancialAssistant.Host/pull/364) verified merged.
[2236 tests and private Linux checks](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/51096700576/job/157780669284)
verified borrowing, lending, partial and full repayments, restart replay,
isolation and unchanged income and expense history. PWA loans and optional
goals still pending. 4/10 (40%), +0 percentage points. First-user testing: Not Ready.

FIN-9030 (2026-12-22): [PR365](https://github.com/Marachert/FinancialAssistant.Host/pull/365) verified merged.
[2236 tests and Linux browser checks](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/51123222019/job/157874107012)
verified loan entry and lost receipt recovery, isolated balances and repayments.
Optional goals are still pending. 4/10 (40%), +0 percentage points. First-user
testing: Not Ready.

FIN-9031 (2026-12-22): [PR366](https://github.com/Marachert/FinancialAssistant.Host/pull/366) verified merged.
[Linux CI](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/51128266392/job/157891798797)
verified goal creation, transfer reconciliation, isolation, restart and retirement
alongside income, expense, transfer and loan repayment checks. Money: 5/10 (50%),
+10 percentage points. First-user testing: Not Ready.

FIN-9032 (2026-12-29): [PR367](https://github.com/Marachert/FinancialAssistant.Host/pull/367) verified merged.
[Linux CI](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/51130916605/job/157901108279)
passed with a synthetic compact browser check for separate currency views.
5/10 (50%), +0 percentage points. First-user testing: Not Ready.

FIN-9033 (2026-12-30): [PR368](https://github.com/Marachert/FinancialAssistant.Host/pull/368) verified merged.
[Linux CI](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/52595975439/job/162749284585)
passed with per-currency Pulse rings and signed balance checks. These are
not guidance or device acceptance. 5/10 (50%), +0 percentage points.
First-user testing: Not Ready.

FIN-9034 (2026-12-30): [PR369](https://github.com/Marachert/FinancialAssistant.Host/pull/369) verified merged.
[Linux CI](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/52714212128/job/163143647491)
confirmed the historical daily spending calculation. Not full Guidance.
5/10 (50%), +0 percentage points. First-user testing: Not Ready.

FIN-9035 (2026-12-31): [PR370](https://github.com/Marachert/FinancialAssistant.Host/pull/370) verified merged.
[Linux CI](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/52716566105/job/163151603575)
passed with synthetic PWA ready, zero and sparse history coverage. Not full Guidance.
5/10 (50%), +0 percentage points. First-user testing: Not Ready.

FIN-9036 (2026-12-31): [PR371](https://github.com/Marachert/FinancialAssistant.Host/pull/371) verified merged.
[Linux CI](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/52935401247/job/163888218253)
verified planned bills, retry, release, restart and currency isolation.
5/10 (50%), +0 percentage points. First-user testing: Not Ready.

FIN-9037 (2026-12-31): [PR372](https://github.com/Marachert/FinancialAssistant.Host/pull/372) verified merged.
[Linux CI](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/52937772707/job/163896100675)
verified weekly target restart, sparse history, clearing and stale retries.
5/10 (50%), +0 percentage points. First-user testing: Not Ready.

FIN-9038 (2026-12-31): [PR373](https://github.com/Marachert/FinancialAssistant.Host/pull/373) verified merged.
[Linux CI](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/52940174344/job/163904136002)
verified reminder opt-in, restart, isolation, dismissal and opt-out. The browser
used a stub for the combined Guidance view; require live readback before credit.
5/10 (50%), +0 percentage points. First-user testing: Not Ready.

FIN-9039 (2026-12-31): [PR374](https://github.com/Marachert/FinancialAssistant.Host/pull/374) verified merged.
[Linux CI](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/52984754485/job/164052380743)
verified the signed-in browser against the restored stack: daily reference
and cap, weekly discipline explanation and optional bill reminder. Guidance
accepted. 6/10 (60%), +10 percentage points. First-user testing: Not Ready.

FIN-9040 (2026-12-31): [PR375](https://github.com/Marachert/FinancialAssistant.Host/pull/375) verified merged.
[Linux CI](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/52987391883/job/164061164394)
verified a lost receipt, locked UI during interrupted or mismatched session
checks, then explicit same-session retry with one transaction and one debit.
Offline accepted for same-tab reconnect only, not persistent offline capture.
7/10 (70%), +10 percentage points. First-user testing: Not Ready.

FIN-9041 (2027-01-01): [PR376](https://github.com/Marachert/FinancialAssistant.Host/pull/376) verified merged.
[Linux CI](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/53060224826/job/164303158171)
verified spending questions, contextual period changes and chart labels against
wallet totals, currency isolation, sparse history and stale-date handling.
Voice and photo draft review remain open. 7/10 (70%), +0 percentage points.
First-user testing: Not Ready.

FIN-9042 (2027-01-01): [PR377](https://github.com/Marachert/FinancialAssistant.Host/pull/377) verified merged.
[Linux CI](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/53063998883/job/164315516021)
verified synthetic voice cancellation, editable text and explicit confirmation.
No physical microphone or device language acceptance. Photo review still open.
7/10 (70%), +0 percentage points. First-user testing: Not Ready.

FIN-9043 (2027-01-01): [PR378](https://github.com/Marachert/FinancialAssistant.Host/pull/378) verified merged.
[Linux CI](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/53066303901/job/164323022081)
verified the Assistant journey: reconciled spending chart and follow-up,
local OCR on a generated receipt, editable preview and cancellation, then
synthetic speech correction and explicit confirmation. This covers browser
draft review, not real microphone accuracy, phone installation or recovery.
8/10 (80%), +10 percentage points. First-user testing: Not Ready.

FIN-9044 (2027-01-01): [PR379](https://github.com/Marachert/FinancialAssistant.Host/pull/379) verified merged.
[Linux CI](https://github.com/Marachert/FinancialAssistant.Host/actions/runs/53073829060/job/164347326351)
verified the gallery handoff in a browser, including a changed session and
late selection after typing. Physical phone installation and relaunch still
pending: 8/10 (80%), +0 percentage points. First-user testing: Not Ready.

## Linux and mobile web acceptance

**8/10 verified scenarios (80%). First-user testing: Not Ready.** This measures
evidence on the new target, not code reuse, effort remaining or a delivery date.
Count one checked row per end-to-end scenario, only after independent merge
verification and the specified runtime evidence. Each row contributes 10 points.
Record a dated delta (including zero), PR and evidence on every local closure.
Reopen a failed scenario and subtract its credit. Never count an implementation
PR, mock, or the same scenario twice.

- [x] Linux: clean Compose deployment, HTTPS, healthy gateway, private stores.
- [ ] PWA: install and reopen from Android and iPhone home screens in Ukrainian and English.
- [x] Access: register, return securely, sign out; another account cannot read the first.
- [x] Wallets: reconcile cash, debit and credit, without counting borrowed funds twice.
- [x] Capture: edit, discard or confirm a text draft; retry after restart without duplication.
- [x] Money: reconcile income, expense, transfer, loan, repayment and optional savings goals.
- [x] Assistant: review voice and photo drafts, ask follow-ups and see a reconciled chart.
- [x] Guidance: explain the daily allowance, discipline-led score and an optional reminder.
- [x] Offline: reconnect safely after entry and reconcile without leaks or duplicates.
- [ ] Recovery: restore a backup and repeat the core journey on the owner's test deployment.

## Historical Windows snapshot (frozen, not Pulso readiness)

Last partial increment: [PR335](https://github.com/Marachert/FinancialAssistant.Host/pull/335)
merged as `ad471a2a60193002659c17f40c956083c7293d01` at `2026-12-09T06:56:50Z`,
head `9076b3c1f10be244e75847856848fb1e748a311b`. All five checks passed;
2,171 tests across 27 projects, clear review. No installed acceptance or
FIN-278 closure. The following earlier snapshots and priorities are archival.

Latest verified partial delivery is [PR334](https://github.com/Marachert/FinancialAssistant.Host/pull/334):
actual protected squash `8d14af667684527c03e590fe3141723f15d9d60e` at
`2026-12-09T06:47:11Z`, final `e677b3d3d8fbda7b03ed228412615fb107331f27`, all five
exact-head checks green, decoded CI2161/2161 across27, no failures/skips and
completed review without findings. Final channels were clear.
Confluence synchronization is deferred. No first deployment is claimed.

Current FIN-278 work journals PostgreSQL cluster initialization and refuses an
unproven or interrupted effect. Windows installer444/444 passed. No actual
cluster initialization was performed and no closure credit is claimed.

Delivered FIN-278 work verifies and prepares the PostgreSQL server subset without
running any executable. Windows installer434/434 passed. Cluster initialization
and installed acceptance remain open; no closure credit is claimed.

Delivered FIN-278 work connects the .NET prerequisite subset to the journaled
Windows Dependencies step. Windows installer417/417 passed. The remaining
required adapters are separate, and no closure credit is claimed.

Delivered FIN-278 work composes the guarded .NET prerequisite subset with signed
runtime versions. Windows installer406/406 passed. This does not install
packages, complete the full installer, or add closure credit.

Delivered FIN-278 work reads and corroborates local Windows kernel startup
evidence. Windows installer391/391 passed. This does not perform a restart,
qualify the installed target, or add closure credit.

Delivered FIN-278 work adds a native process adapter for the verified .NET
installers. Windows installer384/384 passed; the adapter is not yet composed
into authenticated installation and no closure credit is claimed.

Delivered FIN-278 work publishes the exact planned .NET installer files in a
protected operation directory. Windows installer379/379 passed. No package is
launched; no closure credit is claimed.

Delivered FIN-278 work journals each .NET package attempt and checks live evidence
before resuming. Windows installer374/374 passed. No actual package is executed;
no closure credit is claimed.

Delivered FIN-278 work makes the three approved offline .NET packages available
as verified byte copies from held staging files. Windows installer361/361
passed. No package is executed and no closure credit is claimed.

Delivered FIN-278 work adds a read-only machine .NET prerequisite check that blocks
later install steps on missing or unverified runtimes. It does not install or run
any dependencies. Scoped Windows installer357/357 passed; no closure credit.
Package installation and an authenticated installer remain open.

Delivered FIN-278 work adds an offline Windows version and installation-type check
before machine mutation. Scoped Windows installer339/339 passed. It does not
qualify an installed release.

Delivered FIN-278 work binds the protected journal, file and disabled service
steps. It requires an authenticated bootstrap and real handlers for the other
steps; no closed ticket or installed release is claimed.
Local2043/2043 tests across27 passed, including Windows installer316/316.

Delivered FIN-278 work publishes the verified version from an operation-bound
protected tree without overwrite and binds pinned files to registration.
Local2031/2031 across27 passed, including Windows installer304/304. Only isolated
Windows fixtures are exercised; no closed ticket or deployment.

Delivered FIN-278 work verifies application payload layouts and file bytes from
the protected staging directory. Local Windows verification passed: 2015/2015
tests across27 projects before review, including288 installer tests. The final
ZIP directory check passed scoped Windows291/291. It does not publish or
run installed files. GitHub CI/review/merge passed as PR322.

Delivered FIN-278 work implements guarded creation of disabled registrations, with
protected intent and readback evidence. Local scoped Windows tests242/242 passed
using synthetic SCM changes. CI/review passed as PR321. Authenticated integration and actual
installed acceptance remain pending; no task closure credit.

Delivered FIN-278 work adds actual read-only Windows SCM inspection and a disabled
registration preview. Scoped restore/Release build0warnings/0errors and222/222
installer tests passed on Windows;26 new cases include real read-only SCM queries.
Full format0/1328, Ledger22/22, privacy1362 and Markdown161/665 links passed.
Full backend CI/review/merge passed as PR320. Existing
registration is a conflict, never inferred ownership. No service mutation or
closure credit is claimed.

Delivered FIN-278 work adds outer offline archive inspection and operation-owned
protected staging; scoped196/196 and full1923/1923 across27 passed, zero failures/
skips, finished `2026-12-08T10:59:01.2746673Z`. Full restore/Release build passed
(zero errors, five existing warnings), final scoped build0warnings/0errors,
privacy1360/Markdown161/663 links and Ledger22/22 passed. Final format passed
with zero changes across1326 files (existing workspace-cache warnings).
CI/review/merge passed as PR319. No nested payload extraction, execution or deployment is claimed.

Delivered FIN-278 work verifies the offline signed qualified release-lock and binds
the exact installation/operation/settings plan, plus protected pinned package
bytes. It is not executable installation authorization or archive qualification.
Scoped131/131 and full1858/1858 across27 passed with zero failures/skips, finished
`2026-12-08T06:29:19.7285723Z`; full restore/build passed (zero errors, five existing
warnings). Final scoped build/tests passed after whitespace-only correction.
Privacy1355/Markdown161/663 links passed; final format passed with zero changes
across1321 files (existing workspace-cache warnings). CI/review/merge passed as PR318.
No installed readiness, runtime migration or additional closure credit is claimed.

Delivered FIN-278 preparation-engine implementation includes
ordered execution, intent-before-mutation, exact-operation resume, reboot pause
and an actual protected journal. Final51/51 installer tests passed on Windows on
December7; post-review full1778/1778 across27 passed with zero failures/skips, finished
`2026-12-07T17:49:39.1771975Z`. Six review regressions reproduced and fixed abandoned
temporary-file accumulation; final scoped build/format passed without build warnings.
Full restore/Release build passed with zero errors
and four existing cache warnings. Privacy1350 and Markdown161/661 links passed;
format passed with zero changes across1316 files (existing workspace-cache warnings).
CI/review/merge subsequently passed as PR317. Privileged adapters,
qualified packages, WPF/bundle and installed acceptance remain pending. No closure
credit or installed readiness follows from this component work.

Delivered FIN-209 preparation-contract work passed fresh November30 restore/Release
build (zero errors, five existing warnings) and full1727/1727 tests across26
projects, including Recovery264/264, with zero failures/skips. Full TRX evidence
finished `2026-11-30T20:24:51.0098534Z` and was saved before filtered tests.
Format passed with zero changes across1305 files (existing workspace-cache
warnings); CI/review/merge subsequently passed as PR316. Privacy1343, Markdown160/658 links and the
official skill validator passed. It also aligns the
project delivery skill with deferred Atlassian synchronization and restart-safe
verification. Keep the POC census unchanged until an actual unique leaf closure.
The next delivery priority is installation execution, WPF and a runnable Windows
bundle, not additional nonessential backup refinements. Confluence upkeep is
deferred until after release/deployment; repository evidence remains current.

The following November21 verification predates PR315 and is retained as history.

Receipt/AI follow-on verification: full restore and Release build passed
(zero errors, four existing MSBuild cache warnings); full1623/1623 across26
projects, zero failures/skips, finished `2026-11-21T13:50:46.6575995Z`.
All eight separately isolated recovery scopes and normal Receipt/AI passed with
verified cleanup. Format verified zero changes across1303 files; ledger21/21,
privacy1341 and Markdown160/656 links passed. These are actual November21 runs
re-read on November22, not newly executed tests. Exact-head CI/review and protected
delivery remain pending; this supersedes earlier local-baseline-pending snapshots.

POC backlog completion after verified local FIN-286 closure is **91.6%**:
**197 of 215 canonical POC leaf tickets are verified complete**.

Jira is unavailable (latest read404 after the earlier suspension). This is
**not a new live Jira census**. The last verified live
baseline remains 193/215 Done (89.8%), P9 17/39 (43.6%), FIN-270 11/19. Four unique
subsequent local completions, FIN-288, FIN-289, FIN-276 and FIN-286, raise the fixed
numerator to 197. No denominator or duplicate rule changed. See
[local tracking](LOCAL_BACKLOG.md) and [actual merge evidence](LOCAL_DELIVERY_EVIDENCE.json).
Jira Done and parent transitions remain pending reconciliation, never fabricated.

Historical partial FIN-209 delivery: [PR314](https://github.com/Marachert/FinancialAssistant.Host/pull/314)
is independently verified merged=true/CLOSED, actual protected squash
`95471121cd6cc720f56dee6a7979ededd9cb7320` at `2026-11-21T13:00:38Z`, final
`4ab22d2b5b0229e944562310dcbff81138808e52`. All five exact-head checks succeeded;
configured review completed without findings. Decoded CI1622/1622 across26
projects, zero failures/skips; all nine post-merge Confluence bodies verified.
The next Receipt/AI increment passed an actual separate database/object restore
and crash/restart at `2026-11-21T13:21:55.0563799Z`. Full local baseline passed as
recorded above; protected delivery remains pending. Separate scope proofs are not one
consistent all-owner backup. FIN-209 remains open: **+0.0 percentage points**,
first-user **Not Ready**.

Historical preceding partial FIN-209 delivery: [PR313](https://github.com/Marachert/FinancialAssistant.Host/pull/313)
is independently verified merged=true/CLOSED, actual protected squash
`53cbc2ed55136858affcf9deceb4ebf06f429d74` at `2026-11-21T11:17:38Z`, final
`1f4401d5444e7532d06733019032d18788873291`. All five exact-head checks and
configured review passed; decoded CI1621/1621 across26 projects, zero failures/
skips. Original November5 test evidence was re-read, not newly executed on
November21. Post-merge Confluence Delivery202/Bootstrap590 were verified.
Summary/Analytics recovery is a separate scope, not complete application backup.
The next Score/Recommendations recovery increment passed its separate actual
restore/crash/restart, normal scenario, all earlier recovery scopes and local
full1622/1622 across26 projects, zero failures/skips, through
`2026-11-21T12:39:04.5095894Z`. Exact-head CI/review and protected delivery remain
pending; this is not complete application backup or installed qualification.
FIN-209 remains open: **+0.0 percentage points**, first-user **Not Ready**.

FIN-209's [portable recovery increment](../engineering/windows-native-recovery.md)
is actually merged through [PR303](https://github.com/Marachert/FinancialAssistant.Host/pull/303):
protected squash `379e6fc630b62aa0f1f269188db89c3e45ac66bd` at
`2026-11-03T08:21:44Z`, final `4515a8229b89a43a0e94866d2972369b84df8237`.
All five exact-head checks passed (Backend41600143931/Mobile41600143848/
Admin41600143814); configured review completed `2026-11-03T08:03:10.597513Z`
without findings. Final review channels/labels were clear and nine pre-merge
Confluence full bodies were verified. FIN-209 remains In Progress: local
full1484/1484 tests and an actual isolated Income/Expense
restore drill passed, including recovered-key denial, exact financial snapshots,
currency/user isolation, immutable replay and crash/restart verification. This is
not a complete POC backup or installed acceptance. All-owner consistency, object/
configuration capture, scheduling and installer qualification remain required.
It adds **0.0 percentage points** and no completion-ledger entry; first-user
testing remains **Not Ready**.

FIN-208's [protected configuration runtime component](../engineering/windows-native-protected-configuration.md)
is actually merged through [PR301](https://github.com/Marachert/FinancialAssistant.Host/pull/301):
protected squash `63fe6b12e8ba2e9cd6f7e24a16b52c91cf74cfb6` at
`2026-11-02T20:45:37Z`, final reviewed head
`b2072ab474616f6eb854619555d66da28814e7ea`. All five exact-head checks succeeded
(Backend41519403037/Mobile41519402763/Admin41519402719); configured re-review
completed `2026-11-02T20:30:12.075428Z` with no findings. The valid missing-baseline
startup finding was reproduced by six regressions, fixed, evidenced and resolved
only after green. Final full1451/1451 tests across25 projects passed, zero failures/
skips; Hosting209/209 and Gateway80/80. Nine pre-merge Confluence full bodies and
central actual-merge evidence were verified. **FIN-208 is not Done**: privileged
atomic provisioning, first-admin bootstrap, coordinated rotation, FIN-278/279
integration, FIN-209 portable recovery and approved-host qualification remain.
This implementation merge adds **0.0 percentage points**, no completion-ledger
entry and no first-user readiness. The canonical numerator/denominator and parent
status are unchanged; machine DPAPI is not a portable backup.

FIN-207's [native HTTPS implementation](../engineering/windows-native-https.md)
is actually merged through [PR299](https://github.com/Marachert/FinancialAssistant.Host/pull/299):
protected squash `f3e117ce127d4f204bb2a88d568badaf6ad3e358` at
`2026-11-02T14:30:58Z`, final reviewed head
`d057950852f78b163bef5ca913384c38fa1431d0`. All five exact-head checks succeeded
(Backend41460084729/Mobile41460084524/Admin41460084647); re-review completed
`2026-11-02T14:18:08.465944Z` with no findings after the valid streaming-body error
finding was reproduced, fixed, regressed, evidenced and resolved only after green.
Full1344/1344 tests across25 projects passed, zero failures/skips. Ten Confluence
full bodies and central actual-merge evidence were verified. This is implementation
delivery, **not FIN-207 Done**: FIN-278 integration and approved-host acceptance
remain required. It adds **0.0 percentage points** and no entry to the verified
completion ledger; the numerator/denominator, P9/parent progress and first-user
readiness are unchanged.

FIN-286 [PR297](https://github.com/Marachert/FinancialAssistant.Host/pull/297)
was independently verified merged=true/CLOSED: actual protected squash
`d1704ab108892d8ee7007633066d5d9a21d751d5` at `2026-11-02T04:57:18Z`, final head
`bf9326a7b2eba1c403c3a7c2af2f2cebb1ed5f7c`. All five exact-head checks passed
(Backend41390314211, Mobile41390314157, Admin41390314113). Configured review
completed at `2026-11-02T04:47:58.580086Z` without findings; final review channels
and labels were clear. Full1286/1286 regressions across25 projects passed with
zero failures/skips, alongside changed-source format, privacy1293, Markdown157/553
and native tooling AST guards. All nine actual owned PostgreSQL initial/crash/
restart/cleanup scenarios passed, including a live uncommitted domain/outbox
transaction interruption. Separate actual native-file recovery/restore/deletion
and junction rejection passed. Nineteen post-merge Confluence full bodies, titles
and versions were verified. Earlier failures remain historical; the unchanged
1000-record projection-capacity test subsequently passed twice, with no speculative
root-cause fix or weakened assertion. See the [qualification crosswalk](../engineering/native-persistence-qualification.md).

The increase from196/215 is100/215=0.4651 percentage points, reported **+0.5 pp**
before rounding.
Local FIN-270 remains In Progress15/19; P9 21/39 (53.8%).
First-user testing is Not Ready. Database/file qualification does not grant
installed Windows, SCM, full backup/restore or first-user acceptance. Protected
HTTPS provisioning/acceptance, protected secrets, first-user bootstrap, Profile-only
refresh and installer/WPF packaging remain launch gates. FIN-207 implementation
is merged, not its qualification. FIN-208's runtime component is also merged, not
its integrated qualification; FIN-209 is the next independent prerequisite before
installer FIN-278/279/280 and owner-run FIN-281/206. The FIN-286 closure ledger is
published through actual PR298 merge `7a92d54201894abe41a471aeabf858a2d788e226`;
the HTTPS checkpoint is separate documentation maintenance and adds no credit.

## Historical FIN-276 Closure Snapshot

POC backlog completion after verified local FIN-276 closure is **91.2%**:
**196 of 215 canonical POC leaf tickets are verified complete**.

Jira is suspended. This is **not a new live Jira census**. The last verified live
baseline remains 193/215 Done (89.8%), P9 17/39 (43.6%), FIN-270 11/19. Three
unique subsequent local completions, FIN-288, FIN-289 and FIN-276, raise the
fixed-scope numerator to 196. No denominator or duplicate rule changed.
See [local tracking](LOCAL_BACKLOG.md) and [actual merge evidence](LOCAL_DELIVERY_EVIDENCE.json).
Jira Done and parent transitions remain pending reconciliation, never fabricated.

FIN-276 [PR295](https://github.com/Marachert/FinancialAssistant.Host/pull/295)
was independently verified merged=true/CLOSED: actual protected squash
`d142b075dced5847da8f12f9d237763e50d06e2c` at `2026-11-02T00:29:46Z`, final head
`2a78ae2c35c6a83218892073a65fff8226a770e8`. All five exact-head checks passed
(Backend41005096005, Mobile41005095799, Admin41005095793). Configured re-review
completed at 2026-10-30T04:53:04.202447Z without findings; all final review channels
and blocking labels were clear. Full 1282/1282 tests across 25 projects passed,
zero failures/skips; full format baseline 0/1250, final changed-source format,
privacy1290 and Markdown156/530 passed. The strengthened actual financial
crash/restart/replay fixture observed the specific original event completing in
the real transactional Income consumer before a subsequent acknowledgement.
Broker recovery/retry/reconnect and private-order proofs passed; owned cleanup
was verified. No manual projectors, provider sends or additional spending.
Sixteen affected Confluence full bodies were updated and read-back verified.

The increase from 195/215 is 100/215 = 0.4651 percentage points, reported **+0.5 pp**.
Local FIN-270 remains In Progress14/19; P9 20/39 (51.3%).
First-user testing is Not Ready. Integrated migration/retention/recovery,
local HTTPS/protected secrets/backup, first-user bootstrap, installer/WPF packaging
and owner-run installed Windows acceptance remain separate gates. The next
prerequisite is FIN-286 after this guarded closure ledger is published.
Maintenance adds no completion credit.

## Historical FIN-289 Closure Snapshot

POC backlog completion after verified local FIN-289 closure is **90.7%**:
**195 of 215 canonical POC leaf tickets are verified complete**.

Jira is suspended. This is **not a new live Jira census**. The last verified live
baseline remains193/215 Done (89.8%), P9 17/39 (43.6%), FIN-27011/19. Two unique
subsequent local completions, FIN-288 and FIN-289, raise the fixed-scope numerator
to195. No denominator or duplicate rule changed. See [the local backlog](LOCAL_BACKLOG.md)
and [actual delivery evidence](LOCAL_DELIVERY_EVIDENCE.json). Jira Done and
parent transitions remain pending reconciliation, never fabricated.

FIN-289 [PR293](https://github.com/Marachert/FinancialAssistant.Host/pull/293)
was independently verified merged=true/CLOSED: actual squash
`f870733b35bc1d74a4248f882d4426faeef1e92e` at `2026-10-29T13:53:43Z`, final head
`77adda433b0e8f3d58c6495a50bc34617615326d`. All five exact-head checks passed
(Backend40883169464, Mobile40883169618, Admin40883169414). Both valid timeout and
historical-admission findings were fixed, regression-tested, answered with evidence
(4413120306/4413122660) and resolved only after green updated-head CI. Re-review
completed at13:36:39.395023UTC with no findings; final channels were clear.
Full1128/1128 local baseline across24 projects passed without failures/skips,
followed by final Audit/fixture builds with zero warnings/errors and30/30 scoped
tests. Initial full format0/1181, final changed-source format, privacy1228,
Markdown155/514 and actual PostgreSQL initial/crash/restart/cleanup passed; final
fixture cleanup verified13:30:10UTC, installed=false/releaseReady=false. Nine
affected Confluence full bodies were updated with actual merge evidence and
read back in full.

The increase from194/215 is100/215=0.4651 percentage points, reported **+0.5 pp**
before rounding.
Local FIN-270 remains In Progress13/19; P9 19/39 (48.7%).
First-user testing is Not Ready: Audit persistence does not qualify live producer
delivery, integrated privacy/backup recovery or installed Windows/WPF acceptance.
FIN-276 is the next prerequisite, then FIN-286 and remaining security/installer
dependencies. Publish this guarded closure ledger before starting FIN-276;
maintenance receives no extra completion credit.

Closure PR294 was independently verified merged=true/CLOSED as
`bd1560d40befa91f14d9469032c26c43dbe70e3d` at `2026-10-29T15:14:41Z`, final
`25f3fe290ca6ba7683193f077299126b9920afe2`, all five CI green
(Backend40897270706, Mobile40897270848, Admin40897271035) and completed review no
findings. Nine final Confluence full bodies and eight additional mapped indexes/
workflow pages were verified. FIN-276 then began from that published main; no
new completion credit before its own verified delivery.

FIN-276 working increment (guarded delivery in progress; **no completion credit**): typed
native transport, owner outbox/inbox workers, scoped Profile HTTP and private
causal order are implemented. Separate focused Messaging73/Audit45/Income20/
Expense20/Profile39/Analytics52/Score33/Hosting60/Recommendations53 tests passed.
Actual broker retry/crash/reconnect, owned settings/order/preparation/preferences
and bounded outbox PostgreSQL recovery proofs passed. Combined automatic financial
convergence and actual duplicate broker replay passed twice, including repository
runner `facb5713df134d088c03bbd2b8626537` at `2026-10-30T03:48:01Z`, cleanup=true,
zero manual projector/provider calls. This is synthetic runtime evidence, not
installed Windows or first-user acceptance. No merge or closed-ticket percentage
increase is inferred before the guarded delivery finishes. See the
[working lifecycle guide](../engineering/native-lifecycle-delivery.md).

Later FIN-276 verification: full1252/1252 across25 projects passed with zero test
failures/skips, before the newly added Audit consumer. The Audit adapter then
passed45/45 scoped tests and its build had zero warnings/errors. These are
separate results, not a larger inferred full-suite total. Completion remains195/215.
Fresh current full restore/build passed (latest zero errors/four existing cache
warnings), full1282/1282 tests across25 projects passed with zero failures/skips,
and full format verified0/1250 changed files. Privacy1290 and Markdown156/530
passed; no completion increase is inferred. The promoted transport runner also
passed actual full-delay retry/restart/reconnect at2026-10-30T04:21:18Z, cleanup=true.

Historical FIN-288 closure snapshot:

POC backlog completion after verified local FIN-288 closure is **90.2%**:
**194 of 215 canonical POC leaf tickets are verified complete**.

Jira is suspended. The owner approved repository-local tracking until restoration;
this is **not a new live Jira census**. The last verified live baseline remains
193/215 Done (89.8%), P9 17/39 (43.6%), FIN-270 11/19. One subsequently verified
local completion, FIN-288, raises the fixed-scope numerator to 194; no denominator,
duplicate rule or unfinished scope changed. See [the local backlog](LOCAL_BACKLOG.md)
and [structured delivery evidence](LOCAL_DELIVERY_EVIDENCE.json). Jira Done and
parent transitions remain pending reconciliation, never fabricated.

FIN-288 [PR291](https://github.com/Marachert/FinancialAssistant.Host/pull/291)
was independently verified merged=true/CLOSED: actual squash
`c4e6a9e15ab2602aa1d68fc45b48bf4899634e60` at `2026-10-29T10:11:34Z`, final head
`5b9a5c04571011cbb86b2fc9b4145d7e9a89d09a`. All five exact-head checks passed
(Backend40853974694, Mobile40853974669, Admin40853974692); configured review
completed at 10:01:35 UTC with no findings and final channels clear. Full local
1119/1119 tests across24 projects, format0/1170, privacy1216, Markdown154/500 and
combined isolated PostgreSQL initial/crash/restart/cleanup passed. Eight affected
Confluence full page bodies were updated with actual merge evidence and verified.

The increase is100/215=0.4651 percentage points, reported **+0.5 pp** before rounding.
Local FIN-270 remains In Progress12/19; P9 18/39 (46.2%). First-user Not Ready:
native Score/Recommendation persistence does not qualify live authorized ingestion,
transport, integrated recovery, real notification delivery or installed Windows.
Next prerequisite is FIN-289, then FIN-276/286 and the remaining security/installer
dependencies. Publish this closure ledger through its guarded PR before new product
work; maintenance adds no further completion credit.

Closure ledger PR292 was independently verified merged=true/CLOSED as
`c46b2ed5d313469d83e8b6c2e4da2c968318f94f` at `2026-10-29T10:51:04Z`, final
`7cc75cb204158b31d447bdfca0b18e80469e3ca7`, all five CI green
(Backend40859385231,Mobile40859385073,Admin40859385110), completed review no
findings and clear final channels. All eight final Confluence complete-body
readbacks passed. FIN-289 then began from that published main; it has no new
completion credit until its own verified delivery.

Historical FIN-287 closure snapshot:

Fresh census2026-10-20 21:14:13 UTC:289 unique issues,193/215, up from192/215
by100/215=0.4651 percentage points, reported +0.5 pp before rounding.
FIN-287 is verified Done after actual PR289 merge
`e6b8f6abc8dac24911eafda65f6515a7feed384a` at `2026-10-20T21:12:28Z`.
Final `f697631db9a8780863f1f03f0c366e22b7ba5cd8` passed all five CI checks;
automated review6301456869 completed with no findings and final channels clear.
Full1101/1101 across24 projects, zero failures/skips; actual owned Windows
PostgreSQL crash/restart, scoped rebuild and both1000-record capacity checks passed.
Separate Summary/Analytics state, immutable publication and durable settings input
do not qualify live transport/source ingestion or cross-owner refresh. All27
postmerge Confluence full-body/actual-merge readbacks passed. FIN-270 remains
In Progress11/19; P9 17/39 (43.6%). First-user Not Ready, not an installed-native Go.
Next local-ranked FIN-286 is blocked by FIN-276/288/289; FIN-276 requires FIN-288/289.
FIN-288 is the next prerequisite with FIN-275/283/287 Done, after this closure
ledger is actually merged and current state is restored. No extra POC credit is
assigned to this maintenance publication.

Historical FIN-285 closure snapshot:

Fresh census2026-10-19 20:28:57 UTC:289 unique issues,192/215, up from191/215
by100/215=0.4651 percentage points, reported +0.5 pp before rounding.
FIN-285 is verified Done after actual PR287 merge
`8a3d53f9508de9eb1577ff377dbe49c73403e4a5` at `2026-10-19T20:26:56Z`.
Final `297354d99492f14a591c4eacf0c36e873bd32f96` passed all five CI checks;
the zero-total OCR P2 was fixed, regressed, replied4318485881 and resolved onlygreen.
Latest1047/1047 across24 projects, zero failures/skips; actual owned Windows NTFS/
PostgreSQL immediate crash/restart verified zero candidates/outboxes and synthetic
AI concurrency/replay/subject isolation, with cleanup. All23 postmerge Confluence
full-body/source/actualmerge readbacks passed. FIN-270 remains In Progress10/19;
P9 16/39 (41.0%). This is not native broker/backup/WPF/SCM/three-OS acceptance.
First-user Not Ready. Next local-ranked FIN-286 is blocked by FIN-276/287/288/289;
follow its prerequisite leaf only after this closure ledger is actually merged
and the remaining persistence/delivery dependencies are read fresh.

Historical FIN-277 closure snapshot:

Fresh census2026-10-15 18:26:46 UTC:289 unique issues,191/215, up from190/215
by100/215=0.4651 percentage points, reported +0.5 pp before rounding.
FIN-277 is verified Done after actual PR285 merge
`dfe9692f1da22aa22e864d4eb9932d5e67316af0` at `2026-10-15T18:24:45Z`.
Final `80ee33b1547fcee3c2edefe8c7955a8442b69a57` passed all five CI checks;
valid cache P2 fixed/regressed/replied `4286728849`/resolved only after green.
Latest local1024/1024 across24 projects, zero failures/skips, plus actual owned
Windows crash/restart/10MiB/encrypted restore/deletion/junction fixtures passed.
FIN-270 remains In Progress9/19; P9 15/39 (38.5%). Native adapter code is not
workflow/broker/collector/full backup/installed acceptance. First-user Not Ready.
At that checkpoint FIN-285 was next with FIN-274/277 Done, after its closure ledger.
Ledger PR286 was independently verified merged as
`41dc7254d3437b8f4ee0c408c1ae092f38de30ff` at `2026-10-19T19:00:17Z`.

Historical FIN-284 closure snapshot:

The fresh 2026-10-15 16:13:51 UTC census contains 289 unique Jira issues.
FIN-284 is verified Done after PR283 actually merged as
`48c7c0941b4b58cf3f7884c5c16182a9803f6594` at `2026-10-15T15:35:33Z`.
The final head `4eb97460da5aa39cb7bb94dc7c54f97aa74dd8c3` passed all five CI
checks; the valid OCR identifier finding was fixed, regression-tested, answered
and resolved only after green. Completion rises from 189/215 (87.9%) by
100/215 = 0.4651 percentage points, reported as +0.5 pp before rounding.
FIN-270 remains In Progress with 8/19 children Done; FIN-38 P9 is 14/39 (35.9%).
Native Intake now owns durable draft/index/source/confirmation-intent/outbox
transactions, not financial-owner tables or synchronous confirmation writes.
Explicit encrypted source retention, immutable replay, concurrency, rollback and
free PostgreSQL crash/restart evidence do not establish live broker, installed
Windows or first-user acceptance. First-user testing remains Not Ready.
Next local-rank leaf FIN-285 is blocked by unfinished FIN-277; follow that
prerequisite only after this closure ledger is actually merged and state is read
fresh. No extra POC credit is assigned to this maintenance publication.
Ledger PR284 was independently verified merged as
`71ac513007bda25d1b56f092aa0baa7a9caad5c0` at `2026-10-15T16:24:56Z`.
At that checkpoint FIN-277 entered In Progress from that main for the
[native adapter contract](../engineering/windows-native-adapters.md).
Local tests and fixture results add no Done credit before review/actual merge/closure.

Historical FIN-275 closure snapshot:

The fresh 2026-10-12 13:26:08 UTC census contains 289 unique Jira issues.
FIN-275 is verified Done after actual PR281 merge at
`fae3226412e05bef6a6a398f30fec0327889173b`, merged `2026-10-12T08:14:15Z`.
This is +0.5 percentage points before rounding (100/215 = 0.4651 pp), from
188/215 (87.4%). FIN-270 remains In Progress with 7/19 children Done; FIN-38 P9
is 13/39 (33.3%). Native Income/Expense records and minimized outboxes commit
atomically, with immutable confirmation replay, exact financial snapshots and
free actual fixture crash/restart verification. Live broker/inbox FIN-276,
integrated recovery FIN-286 and installed/owner acceptance remain separate.
FIN-284 is next by local rank with FIN-274/275 Done prerequisites; start only
after this closure ledger is actually merged and dependencies are read fresh.
Ledger PR282 was independently verified merged as
`e1c446af3fde9b33e219773cc64d8bcf703b5ad3` at `2026-10-12T13:40:02Z`.
At that checkpoint FIN-284 entered In Progress from that verified main with
[native Intake persistence](../engineering/intake-native-persistence.md);
implementation tests do not add completed-ticket credit before review/merge/Done.
First-user testing remains Not Ready; no calendar ETA follows from percentages.

Historical FIN-275 ownership decomposition snapshot:

The fresh 2026-10-11 18:42:32 UTC census contains 289 unique Jira issues. The
[financial persistence inventory](../engineering/native-financial-persistence-scope.md)
preserves FIN-275's seven original owners in four siblings: FIN-275 Income/Expense
and event-driven confirmation, FIN-287 Summary/Analytics, FIN-288 Score/Recommendations/
Notifications, and FIN-289 append-only Audit. Three new unfinished leaf units
change 188/212 (88.7%) to 188/215 (87.4%), a -1.2 percentage-point granularity
adjustment calculated before rounding (-1.2374 pp). No features were added, no
requirement was removed, and no completed work was lost or new delivery credited.
At that checkpoint FIN-270 had 6/19 children Done and FIN-38 P9 was 12/39 (30.8%).
FIN-284 was blocked by FIN-275, so the prerequisite was selected first.
The scope-planning PR did not complete FIN-275.
Planning PR280 was independently verified merged at 2026-10-12T05:27:43Z as
`f6a3e7d747a45d2c492462d3fc790b1a5c306e5e`; FIN-275 remained In Progress until
the subsequent [native financial implementation](../engineering/financial-records-native-persistence.md)
was reviewed, actually merged and verified Done. Planning alone added no credit.

Historical FIN-283 Profile/Category closure snapshot:

The fresh 2026-10-11 18:04:51 UTC census contains 286 unique Jira issues and
confirms 188/212 after actual PR278 merge and FIN-283 Done. This is +0.5 percentage
points calculated before rounding (100/212 = 0.4717 pp), from 187/212 (88.2%).
FIN-270 remains In Progress with 6/16 children Done; FIN-38 P9 is 12/36 (33.3%).
FIN-283 delivers separate native Profile/Category PostgreSQL adapters, exact
preferences/catalog rehydration, owner-isolated concurrent updates, atomic
Category/outbox and replay-safe deletion markers. It does not deliver live broker,
installer, full cross-service privacy erasure or installed-Windows acceptance.
FIN-284 is the next ranked leaf after this closure ledger is merged and its
dependencies are read fresh. First-user testing is Not Ready; no calendar ETA is
inferred from the percentage.

Historical FIN-282 Identity closure snapshot:

The fresh 2026-10-11 12:17:01 UTC census contains 286 unique Jira issues and
confirms 187/212 after actual PR276 merge and FIN-282 Done. This is +0.5 percentage
points calculated before rounding (100/212 = 0.4717 pp), from 186/212 (87.7%).
FIN-270 remains In Progress with 5/16 children Done; FIN-38 P9 is 11/36 (30.6%).
FIN-282 delivers native Identity PostgreSQL accounts/session/challenge/outbox
adapters, atomic owned mutations and restart-safe retention/deletion, not broker,
installer or installed-Windows acceptance. FIN-283 is the next ranked leaf after
this closure ledger is merged and dependencies are read fresh. First-user testing
is Not Ready; no calendar ETA is inferred from the percentage.

Historical FIN-274 foundation closure snapshot:

The fresh 2026-10-11 04:36:46 UTC census contains 286 unique Jira issues and
confirms 186/212 after actual PR274 merge and FIN-274 Done. This is +0.5 percentage
points calculated before rounding (100/212 = 0.4717 pp), from 185/212 (87.3%).
FIN-270 remains In Progress with 4/16 children Done; FIN-38 P9 is 10/36 (27.8%).
FIN-274 delivers the shared PostgreSQL foundation, not completed native domain
adapters or an installed POC. FIN-282 is the next ranked leaf after this closure
ledger is merged and dependencies are read fresh. First-user testing is Not Ready.

The fresh 2026-10-10 19:50 UTC census contains 286 unique Jira issues. FIN-274's
original multi-owner persistence work is split into a PostgreSQL foundation and
five sibling leaves FIN-282 through FIN-286 under FIN-270. All original capabilities
remain required; no new product features or completed work were added/removed.
The leaf-count denominator grows from 207 to 212: 185/207 (89.4%) becomes 185/212
(87.3%), a -2.1 percentage-point scope/granularity adjustment calculated before rounding, not a
delivery regression. At decomposition FIN-270 had 3/16 children Done and FIN-274
was the active foundation leaf; domain adapters and end-to-end persistence
verification remain separate unfinished siblings. First-user testing is Not Ready.

The historical FIN-273 closure census contains 281 unique Jira issues and confirms 185/207
after verified FIN-273 merge and Jira Done. This is a +0.5 percentage-point change
from 184/207 (88.9%), calculated before rounding. FIN-273 delivers Windows Service
hosting code for fifteen APIs, native routing/trust/readiness configuration and a
pure service/publish plan, not an installed POC. The owner explicitly approved the
code/free-verification versus installed-service phase split on 2026-10-10.
Actual SCM registration, recovery, reboot, least privilege, cleanup and the
three-Windows matrix remain mandatory FIN-278/281/final owner acceptance.
FIN-272's inventory/inspection and FIN-278/280 package/installation gates remain
separate. No gate is waived; first-user testing is Not Ready.

The 2026-09-15 scope census contains 281 unique Jira issues. FIN-270 added eleven
initially unfinished canonical Sub-tasks (FIN-271 through FIN-281); its parent Story is
not counted as a leaf. No delivered work was removed. The old 182/196 (92.9%)
becomes 182/207 (87.9%), a -4.9 percentage-point scope adjustment calculated
before rounding. This is not a delivery regression or an elapsed-time estimate.
The previous FIN-271 closure moved 182/207 (87.9%) to 183/207 (88.4%),
a +0.5 percentage-point closure after the separate scope adjustment.

Approved target: [Windows-native WPF installer](../architecture/windows-native-poc.md)
on Windows 11 and Server 2022/2025, without Docker/WSL. Identity and separate
Profile/Category and Income/Expense adapters are merged;
the remaining domain adapters, broker, installer and installed-host acceptance
remain unfinished capabilities.

The POC is **not yet ready for first-user testing**. The percentage measures
completed backlog scope; it is not an estimate of elapsed time or a substitute
for the readiness gates below.

Latest canonical and Jira closure:

- FIN-287: PR289 actual `e6b8f6abc8dac24911eafda65f6515a7feed384a`, merged
  `2026-10-20T21:12:28Z`; final `f697631db9a8780863f1f03f0c366e22b7ba5cd8`
- all5checks green Backend39497383428/Mobile39497383458/Admin39497383459;
  completed automated review6301456869/no findings; final channels clear
- full1101/24, Summary30/Analytics48/Persistence45/Repository323/Hosting58;
  fullrestore/build0errors5existingwarnings/format/privacy1195/MD152490 passed
- actual owned PostgreSQL immediate crash/restart, atomic state/outbox/replay,
  interrupted scoped generations and both1000-record/ten-page capacity gates passed
- all27 postmerge Confluence readbacks verified; FIN-27011/19InProgress,
  P9 17/39 (43.6%), first-user Not Ready; no paid operation or installed acceptance

Previous canonical closure (historical Receipt/AI workflow snapshot):

- FIN-285: PR287 actual `8a3d53f9508de9eb1577ff377dbe49c73403e4a5`, merged
  `2026-10-19T20:26:56Z`; final `297354d99492f14a591c4eacf0c36e873bd32f96`
- all5checks green Backend39318351910/Mobile39318351919/Admin39318351754;
  valid zero-total P2 reply4318485881/resolved onlygreen; final channels clear
- verifiedlatest1047/24, Receipt92/AI72/Repository322/Hosting58/Persistence37;
  fullrestore/build0errors5existingwarnings; scopedformat/privacy1174/MD151480 passed
- actual owned NTFS/PostgreSQL crash/restart/zero candidate and outbox state,
  synthetic AI concurrency/uncertain replay/subject isolation passed with cleanup
- all23 postmerge Confluence readbacks verified; FIN-27010/19InProgress,
  P9 16/39 (41.0%), first-user Not Ready; no extra spending or installed acceptance

Previous canonical closure (historical native-adapter snapshot):

- FIN-277: PR285 actual `dfe9692f1da22aa22e864d4eb9932d5e67316af0`, merged
  `2026-10-15T18:24:45Z`; final `80ee33b1547fcee3c2edefe8c7955a8442b69a57`
- all five checks green: Backend38784644682/Mobile38784644638/Admin38784644710;
  valid cache P2 reply4286728849/resolved onlygreen; final review channels clear
- latest1024/24 local tests, Receipt83/Observability14/Monitoring26/Repository321;
  full build0errors/4existing warnings; format/privacy1157/Markdown150/472 passed
- actual owned Windows crash/restart/10MiB/portable encrypted restore/deletion and
  NTFS junction fixtures passed; all23 post-merge Confluence readbacks verified
- FIN-2709/19 InProgress, P9 15/39 (38.5%); first-user Not Ready, no paid operation

Previous canonical closure (historical Intake snapshot):

- FIN-284 - Persist native transaction drafts idempotency and confirmation workflow
- implementation PR: https://github.com/Marachert/FinancialAssistant.Host/pull/283
- actual merge: https://github.com/Marachert/FinancialAssistant.Host/commit/48c7c0941b4b58cf3f7884c5c16182a9803f6594
- merged at: `2026-10-15T15:35:33Z`
- final head: `4eb97460da5aa39cb7bb94dc7c54f97aa74dd8c3`
- all five exact-head checks succeeded: Backend38267364535, Mobile38267364389,
  Admin38267364375; no pending/cancelled/skipped checks or blocking review/label
- valid OCR identifier P2 fixed with nine native HTTP/pre-SQL regressions;
  reply `4250108837` verified and thread resolved only after green
- initial full baseline 975/975 across 24 projects, zero failures/skips;
  fixing-head scoped Intake 54/54, Release build zero warnings/errors;
  format passed, privacy1139, Markdown149/456 links zero problems
- isolated PostgreSQL initial/crash/restart passed exact snapshots, two owners/
  currencies, concurrent create/review/confirm/reject, stale CAS, atomic rollback,
  parsing outside SQL, bounded source expiry/physical cleanup/no resurrection,
  immutable configured cutoff, pending-safe outbox retention and role isolation
- a separate fixture driver proves repeated FIN-275 owner commits are idempotent;
  this is not live RabbitMQ or distributed delivery qualification
- all 25 affected Confluence post-merge bodies/version readbacks verified;
  owned fixture processes stopped, no paid operation or privileged installation
- FIN-270 remains In Progress 8/19; FIN-38 P9 is 14/39 (35.9%);
  first-user Not Ready, no ETA inferred from task percentages

Previous canonical closure (historical Income/Expense snapshot):

- FIN-275 - Persist native Income and Expense records and confirmation boundaries
- implementation PR: https://github.com/Marachert/FinancialAssistant.Host/pull/281
- actual merge: https://github.com/Marachert/FinancialAssistant.Host/commit/fae3226412e05bef6a6a398f30fec0327889173b
- merged at: `2026-10-12T08:14:15Z`
- final head: `7907369d967a89be78c7663cd3d06c414f985b3a`
- exact-head CI: Backend38221608361, Mobile38221608355, Admin38221608347;
  all five checks succeeded, no pending/cancelled/skipped checks
- previous/current completion: 188/215 (87.4%) to 189/215 (87.9%);
  +0.5 pp before rounding (100/215 = 0.4651 pp)
- valid catalog-secret finding fixed/regressed/useful, replied `4245878617`
  with commit/test/CI evidence and resolved only after green; final channels clear
- full baseline 964/964 plus scoped review rerun: latest per-project 966/966
  across 24 projects, zero failures/skips; Income15/Expense15/Hosting56/Repository316;
  scoped build zero warnings/errors, full build five existing cache warnings;
  format passed with existing workspace warnings, privacy1125, Markdown148/443 links zero
- actual isolated PostgreSQL initial/crash/restart passed exact full snapshot hashes,
  two owners/currencies, separate role/key isolation and SQL denial, concurrent
  confirmation/update, stale CAS, corrected/conflicting/alternate replay,
  create/update/confirmation atomic publisher-failure rollback, strict malformed state,
  pending-safe bounded retention and replay after physical creation-event cleanup
- owned fixtures stopped; 22 affected Confluence actual-merge bodies read-back verified;
  no paid provider/API/runner/credit/fallback, production mutation or SCM registration
- authoritative/archived records and immutable replay state do not automatically expire;
  published-only outbox retention is 30 days and 25 scanned records per maintenance pass;
  live RabbitMQ/inbox qualification remains FIN-276, integrated lifecycle/recovery FIN-286
- FIN-270 remains In Progress 7/19; FIN-38 P9 is 13/39 (33.3%), first-user Not Ready

Previous canonical closure (historical Profile/Category snapshot):

- FIN-283 - Persist native profile preferences and category catalogs
- implementation PR: https://github.com/Marachert/FinancialAssistant.Host/pull/278
- actual merge: https://github.com/Marachert/FinancialAssistant.Host/commit/dba7624e84bcfac7991fc41610e8ad829716e0e6
- merged at: `2026-10-11T18:01:35Z`
- final head: `246ec784ea061a468ad51b8906ca2604da591b1f`
- exact-head CI: Backend38161517454, Mobile38161517466, Admin38161517445;
  all five checks succeeded, no pending/cancelled/skipped checks
- previous/current completion: 187/212 (88.2%) to 188/212 (88.7%); +0.5 pp before rounding
- both null-owner and oversized-correlation findings fixed/regressed, replied with
  commit/test/CI evidence and resolved only after green; final channels clear
- local full baseline plus final scoped regression reruns: 955/955 across 24 projects,
  zero skips; Profile13/Category22/Persistence30/Hosting54/Repository315; final scoped
  and integration builds zero warnings/errors; format passed, privacy1105,
  Markdown146/414 links zero problems; existing full-build/workspace warnings retained
- actual isolated synthetic PostgreSQL initial/concurrent/crash/restart passed exact
  decimal/preferences/taxonomy/aliases/version/time preservation, two-user isolation,
  duplicate/replayed bootstrap and alias updates, atomic service/outbox failure rollback,
  corrupt snapshots, separate runtime-role SQL denial, deletion/replay markers,
  pending-safe retention across 32 published intents with at most 25 deletes per pass
- seven HTTP/boundary regressions verify missing/null registration owners and
  oversized/control correlation metadata fail validation before storage in both
  adapters; actual PostgreSQL confirms no state/outbox mutation on invalid requests
- owned fixtures stopped; Confluence19 post-merge bodies read-back verified;
  no paid provider/API/runner/credit/fallback, production mutation or SCM registration
- native broker/readiness remains FIN-276; integrated retention/recovery FIN-286,
  other native domains and actual installer/three-Windows acceptance remain required
- active preferences/catalogs do not expire; deletion removes values but retains
  minimal encrypted replay markers. Pending routing metadata has no automatic TTL
  until qualified transport/reconciliation; this is not full cross-service erasure
- FIN-270 remains In Progress 6/16; FIN-38 P9 is 12/36 (33.3%), first-user Not Ready

Previous canonical closure (historical Identity snapshot):

- FIN-282 - Persist native identity accounts sessions and challenge state
- implementation PR: https://github.com/Marachert/FinancialAssistant.Host/pull/276
- actual merge: https://github.com/Marachert/FinancialAssistant.Host/commit/d8530fb8a6dde87559fc07fc52dd89352e0afd9e
- merged at: `2026-10-11T12:14:21Z`
- final head: `e12c388f842942fa8951c53c0e2ca2370e0df559`
- exact-head CI: Backend38137763784, Mobile38137763793, Admin38137763841;
  all five checks succeeded, no pending/cancelled/skipped checks
- previous/current completion: 186/212 (87.7%) to 187/212 (88.2%); +0.5 pp before rounding
- both provider-HTTP-lock and hard-retention findings fixed/regressed, replied with
  commit/test/CI evidence and resolved only after green; final channels clear
- local full baseline929/929 across24projects, zero skips; reviewed Identity69/69,
  scoped builds0warnings/0errors; full format0/1033, privacy1085, Markdown145/399links0problems
- real isolated synthetic PostgreSQL initial/crash/restart passed account/provider
  uniqueness, atomic service outbox failure rollback, session rotation/reuse/owner
  isolation, phone workflow/rates, bounded retention/owned-session deletion, cursor
  owner checks, unknown DTO rejection and compatible key/schema checks
- review regressions keep two synthetic provider validators pending while a normal
  owned read completes within2seconds; reject90+30/hard90, accept120, retain session
  at document age119/delete120 and reject an incompatible shorter stored policy
- owned fixtures stopped; Confluence19 current bodies read-back verified and
  141-page/1091-link audit passed; no paid provider, production mutation or SCM install
- native broker/readiness remains FIN-276; other native domains and actual installer,
  recovery, package and three-Windows acceptance remain mandatory, not inferred
- FIN-270 remains In Progress5/16; FIN-38 P9 is11/36 (30.6%), first-user Not Ready

Previous canonical closure (historical foundation snapshot):

- FIN-274 - Build service-owned PostgreSQL durable-state foundation
- implementation PR: https://github.com/Marachert/FinancialAssistant.Host/pull/274
- actual merge: https://github.com/Marachert/FinancialAssistant.Host/commit/dfa29529776ff91f7bb86720bccd45c2198d2b48
- merged at: `2026-10-11T04:34:34Z`
- final head: `c5ff972e4afeafb76b8a517e33a1d86b662a325f`
- exact-head CI: Backend38111590088, Mobile38111590086, Admin38111590087; all five checks succeeded
- previous/current completion: 185/212 (87.3%) to 186/212 (87.7%); +0.5 pp before rounding
- two ACL/CHECK findings fixed, answered with commit/test/CI evidence and resolved
  only after green; final channels clear and protected merge verified
- local full baseline923/923 across24projects, zero skipped; final fixture-safety3/3
  and persistence19/19; build/format/privacy1069/docs144links388 pass
- actual isolated PostgreSQL18.6 role/schema/table/column ACL, default-grant/missing-role,
  all seven CHECKs, weakened/unvalidated constraints, key loss/rotation, revision,
  replay, atomic-prefix rollback, cancellation/concurrency and restart checks passed;
  owned processes stopped, no SCM registration or package qualification inferred
- domain behavior remains FIN-282/283/284/285/286 with FIN-275/276/277 prerequisites;
  FIN-270 is In Progress with 4/16 children Done and first-user testing is Not Ready

Previous canonical closure (historical pre-decomposition scope):

- FIN-273 - Host backend services natively under Windows Service Control Manager
- implementation PR: https://github.com/Marachert/FinancialAssistant.Host/pull/272
- actual merge: https://github.com/Marachert/FinancialAssistant.Host/commit/ea766a9172d0b4ad49ce49c4721b6e7c3d676f52
- merged at: `2026-10-10T18:37:39Z`
- final head: `9df3bc0588a57cbc4695aa4635b952bf0f1e10b5`
- exact-head CI: Backend 38075754127, Mobile 38075754090, Admin Web 38075754085
- previous current-scope completion: 184 / 207, or 88.9%
- current completion: 185 / 207, or 89.4%
- change: +0.5 percentage points
- at FIN-273 closure FIN-270 had 3/11 children Done; after decomposition it has
  3/16 children Done and remained In Progress; FIN-274 was next, subject to fresh
  dependency-aware selection including FIN-207/208/209
- one actionable Monitoring target review thread was fixed, answered and resolved
  after fixing-head CI;
  final merge channels were clear, with no branch-protection bypass
- local repository tests 310/310, baseline other projects 587 cases, final hosting
  54/54; zero skipped; format, privacy1056 and docs143/381 checks pass
- all fifteen win-x64 candidates verified at source67afe6a; corrected Monitoring
  published at9df3; unqualified/uninstalled, with synthetic Gateway console smoke
- first-user testing remains Not Ready; console/unit evidence is not SCM acceptance

Previous-scope FIN-203 closure and its +0.5 pp remain in history below.
The fresh 2026-09-14 census contains 269 unique issues and confirms 182/196 after
FIN-203 closure. All 13 P8 children are Done. FIN-36 remains In Progress because
its integrated runtime DoD is not verified; task counts do not close that gate.
Prior FIN-269 documentation maintenance has no parent or children
and contributes neither numerator nor denominator; its +0.0 pp closure and
publication through PRs #248/#249 remain historical evidence below.

Scope reconciliation on 2026-09-06: the fresh census contains 268 unique Jira
issues. FIN-131 is Done but currently has no parent, confirmed by a direct Jira
read. Under the calculation contract it is outside the canonical hierarchy,
reducing both the previous numerator and denominator by one. On the current
scope FIN-193 moves 171/196 (87.2%) to 172/196 (87.8%): an unrounded increase of
0.5102 percentage points, reported as +0.5 pp. Independently rounded endpoint
percentages can differ by 0.6 pp. Historical snapshots remain unchanged; no Jira
parent was silently repaired and no previously delivered work was undone.

FIN-122 is an exact later duplicate of FIN-121, FIN-125 is an exact later
duplicate of FIN-124, FIN-127 is an exact later duplicate of FIN-126, and
FIN-135 is an exact later duplicate of FIN-134, FIN-220 is an exact later
duplicate of FIN-138, and FIN-141, FIN-142, and FIN-143 are exact later
duplicates of FIN-140, FIN-146 is an exact later duplicate of FIN-145, and
FIN-148, FIN-149, FIN-150, and FIN-151 are exact later duplicates of FIN-147,
FIN-153 and FIN-154 are exact later duplicates of FIN-152, and FIN-156 and
FIN-157 are exact later duplicates of FIN-155. FIN-159, FIN-160, and FIN-161 are
exact later duplicates of FIN-158, and FIN-163 and FIN-164 are exact later
duplicates of FIN-162, and FIN-167, FIN-168, and FIN-169 are exact later
duplicates of FIN-166. FIN-171, FIN-172, and FIN-173 are exact later duplicates
of FIN-170, and FIN-175, FIN-176, and FIN-177 are exact later duplicates of
FIN-174. Closing these duplicates does not change the numerator or denominator.
FIN-179 is an exact later duplicate of FIN-178 and also does not change the
numerator or denominator.

FIN-183, FIN-187, FIN-188, and FIN-190 are Jira-ranked leaves with no parent
field. Their
implementations are not duplicates, but they are outside the canonical epic
hierarchy defined by the calculation contract, so their closures leave the
numerator and denominator unchanged.

Current delivery (native scope revision supersedes previous scope totals):

- FIN-284 is verified Done after guarded PR283 merge at
  `48c7c0941b4b58cf3f7884c5c16182a9803f6594`; native Intake owns durable intent
  and explicit source retention, not financial truth or live delivery acceptance
- FIN-275 is verified Done after guarded PR281 merge at
  `fae3226412e05bef6a6a398f30fec0327889173b`; separate financial-owned native
  records and atomic outbox/replay guards are not live broker/installed acceptance
- FIN-283 is verified Done after guarded PR278 merge at
  `dba7624e84bcfac7991fc41610e8ad829716e0e6`; separate Profile/Category durable
  adapters and atomic outbox intents are not broker/installer/first-user acceptance
- FIN-282 is verified Done after guarded PR276 merge at
  `d8530fb8a6dde87559fc07fc52dd89352e0afd9e`; Identity durable adapters are not
  reliable broker delivery, WPF/SCM installation or first-user acceptance
- FIN-274 is verified Done after guarded PR274 merge at
  `dfa29529776ff91f7bb86720bccd45c2198d2b48`; per-service PostgreSQL infrastructure
  is not completion of the separately tracked native domain adapters
- FIN-273 is Done through guarded merged PR #272; FIN-271/272 remain historical
- native hosting implementation is merged at `ea766a9172d0b4ad49ce49c4721b6e7c3d676f52`
  after exact-head Backend, Mobile and Admin Web CI and a clear review-channel audit
- current locally verified canonical completion is 196/215 (91.2%) after FIN-276;
  last live Jira completion remains193/215, pending reconciliation;
  five persistence leaves retain the original domain requirements. FIN-271/272/273
  remain Done and earlier closure percentages
  remain historical, with no lost delivery
- FIN-31 P7 progress is 18/18 (100.0%); all 33 direct children and the epic are
  verified Done
- FIN-36 P8 progress is 13/13 (100.0%); all children are Done and the epic remains
  In Progress for unverified integrated log/metric/trace, audit, admin and MCP evidence
- FIN-38 P9 progress is 21/39 (53.8%); local evidence only, the epic remains open
- FIN-27 remains In Progress because its event-driven notification delivery
  Definition of Done is not yet satisfied
- first-user testing remains Not Ready because runtime P6, P8, and P9 gates
  remain open
- no paid provider, exporter, alert destination, or additional credits were used
- FIN-200 defines seven operational readiness areas and a separate required rollback
  gate, with a blank Blocked decision record and explicit reviewed-head, actual-merge,
  deployed-candidate and CI provenance. It is a manual template, not a Go validator
- FIN-199's 20 planned scenarios remain execution requirements; source test references
  do not establish that every planned case or host acceptance passed
- no evaluator, paging destination, provider send, administrator provisioning or
  runtime acceptance is enabled by this checklist definition
- FIN-201 coordinates five QA lanes, twelve critical smoke flows, area owners,
  regression cadence and candidate/CI/artifact provenance across the full POC;
  only explicit Pass with valid evidence qualifies, never blank/Fail/Blocked/Not run
- FIN-202 defines seven full user journeys with prerequisites, happy/negative paths,
  explicit backend/mobile/runtime dependencies and a checked synthetic arithmetic
  fixture. Confirmation intent, owner commit, convergence and notification receipt
  remain distinct; no public/native/provider execution is claimed
- FIN-203 maps seven production-like QA areas to owners, execution lanes,
  candidate evidence and blockers within the shared strategy; static checks,
  test hosts and plan completion do not grant runtime or release acceptance
- historical FIN-271 validation: local 180/180 repository tests, focused format, 1036-file privacy scan and
  140 Markdown files/334 local links passed; all five exact-head CI checks were green
- one valid infrastructure-index finding was fixed with regression coverage,
  answered and resolved after green CI; no blocking review/comment remained
- forty Confluence native decision bodies and the new canonical installer page
  were read-back verified; original content/history retained
- all 139 Confluence pages were audited; 118 updated and 79 empty content pages filled;
  historical evidence and three intentional templates were preserved
- FIN-269 GitHub documentation synchronization is merged through PR #248 and Done;
  all five exact-head CI checks passed and every review channel was empty
- current documentation includes the implementation map, preferred storage policy,
  source-to-Confluence maintenance map and explicit financial authorization limits
- FIN-270 is the priority parent with 15/19 children verified complete; FIN-271/272/273/274/282/283/275/284/277/285/287/288/289/276/286
  concept, inventory, hosting, foundation, Identity, Profile/Category, financial
  stores, Intake, native adapters, Receipt/AI workflows, Summary/Analytics,
  Score/Recommendations/Notifications, Audit storage and native persistence qualification are verified complete locally,
  without installed acceptance or a fabricated Jira transition during the outage
- FIN-276 and FIN-286 are verified merged locally; restore FIN-207/208/209 prerequisites
  after this closure ledger merges and fresh dependency reads,
  never from an unmerged base or by skipping unfinished persistence/delivery
- FIN-275 owns Income/Expense and event-driven confirmation; owner APIs reconcile
  state only for Intake, never perform synchronous confirmation writes. FIN-287 delivers
  separate Summary/Analytics storage. FIN-288 Score/Recommendations/Notifications
  and FIN-289 Audit are verified merged locally. FIN-286 verified all nine database
  scenarios across thirteen business owners, with actual delivery qualified in FIN-276
- FIN-274 is the PostgreSQL foundation; FIN-282 Identity, FIN-283 Profile/Category,
  FIN-284 Intake, FIN-285 Receipt/OCR/AI metadata and FIN-286 persistence integration
  retain its original domain/verification scope; prerequisites can override rank
- FIN-207/208/209 TLS, protected secrets and backup/recovery remain separate
  required release gates; satisfy native runtime dependencies before FIN-204 E2E

## Epic Progress

| Epic | POC area | Verified Complete | Total | Progress |
| --- | --- | ---: | ---: | ---: |
| FIN-1 | P0 Product clarification and release scope | 3 | 3 | 100.0% |
| FIN-5 | P1 Architecture definition and technical governance | 17 | 17 | 100.0% |
| FIN-10 | P2 Repository, DevOps, and local platform foundation | 36 | 36 | 100.0% |
| FIN-14 | P3 API Gateway, authentication, and security foundation | 28 | 28 | 100.0% |
| FIN-18 | P4 Financial core backend services | 22 | 22 | 100.0% |
| FIN-23 | P5 AI orchestration and OCR automation | 19 | 19 | 100.0% |
| FIN-27 | P6 Analytics, score, recommendations, and notifications | 20 | 20 | 100.0% |
| FIN-31 | P7 Mobile app UX and React Native implementation | 18 | 18 | 100.0% |
| FIN-36 | P8 Observability, admin UI, audit, and MCP tooling | 13 | 13 | 100.0% |
| FIN-38 | P9 Testing, Windows deployment, and release readiness | 21 | 39 | 53.8% |
| **Total** | **Canonical POC leaf scope** | **197** | **215** | **91.6%** |

## First-User-Test Gates

The POC can be handed to first test users only when all of these gates are
satisfied:

- a usable client flow exists for authentication, free-form transaction input,
  draft review and confirmation, receipt upload, dashboard, and settings;
- the authoritative financial core supports the required income, expense,
  balance, category, and limit flows;
- AI and OCR provider paths have safe privacy, cost, fallback, and release
  controls;
- analytics and user-facing insight flows required by the PoC scope are usable;
- monitoring and support diagnostics expose safe operational state;
- integration, contract, privacy, and end-to-end tests pass with synthetic data;
- the WPF installer deploys the complete native Windows stack without Docker/WSL;
  install/reboot/update/repair/recovery/uninstall and actual first-user environment
  are verified on Windows 11 and Server 2022/2025 Desktop Experience.

Current blocking areas are runtime P6, P8, and P9. P7 now has authentication,
free-form transaction capture, receipt upload, editable draft review, backend
rejection and confirmation, onboarding/profile setup, dashboard,
score/recommendation, settings, analytics/category-chart screens, and the
notification inbox, recommendation detail and lifecycle actions, resilient
offline/error states, and shared loading/empty patterns. Its documented
release-ready smoke and regression validation covers
both Android and iOS paths. FIN-43 now supplies repository-verifiable store
configuration and controlled internal-test runbooks; external account records,
signing, builds, submissions, tester installation, and approved-host runtime
evidence remain part of P9.

## Calculation Contract

This file is updated after every Jira leaf closure. Exact duplicate closures are
recorded with a +0.0 percentage-point change.

1. Source data is the current Jira `FIN` project hierarchy.
2. POC scope is the canonical leaf-ticket scope under epics FIN-1, FIN-5,
   FIN-10, FIN-14, FIN-18, FIN-23, FIN-27, FIN-31, FIN-36, and FIN-38.
3. A leaf ticket is a non-epic issue with no canonical child issue.
4. A ticket contributes to the numerator only when Jira status is Done.
   In Progress receives no partial credit.
5. Issues with the same parent, normalized summary, and normalized description
   are exact duplicates. The lowest Jira key is canonical; later duplicates are
   excluded from both numerator and denominator.
6. The displayed percentage is `Done canonical leaves / all canonical leaves`,
   rounded to one decimal place.
7. Readiness also requires every first-user-test gate above. A high percentage
   alone does not declare the POC usable.

## Closure History

| Recorded at | Jira ticket | Result | POC readiness | Change |
| --- | --- | --- | ---: | ---: |
| 2026-07-30T12:22:16+03:00 | FIN-118 | Merged and Done | 45.9% | +0.5 pp |
| 2026-07-30T13:09:43+03:00 | FIN-121 | Closure delivered by PR 60 | 46.4% | +0.5 pp |
| 2026-07-30T13:59:47+03:00 | FIN-123 | Closure delivered by PR 61 | 46.9% | +0.5 pp |
| 2026-07-30T16:52:31+03:00 | FIN-124 | Merged and Done | 47.4% | +0.5 pp |
| 2026-07-30T17:06:50+03:00 | FIN-50 | Recovered merged work and closed Jira | 48.0% | +0.5 pp |
| 2026-07-30T17:26:23+03:00 | FIN-56 | Recovered delivered work and closed Jira | 48.5% | +0.5 pp |
| 2026-07-30T17:34:05+03:00 | FIN-54 | Recovered delivered work and closed Jira | 49.0% | +0.5 pp |
| 2026-07-30T17:41:07+03:00 | FIN-55 | Recovered delivered work and closed Jira | 49.5% | +0.5 pp |
| 2026-07-30T17:49:00+03:00 | FIN-57 | Recovered delivered CI baseline and closed Jira | 50.0% | +0.5 pp |
| 2026-07-30T18:16:21+03:00 | FIN-59 | Closure delivered by PR 69 | 50.5% | +0.5 pp |
| 2026-07-31T11:22:00+03:00 | FIN-60 | Closure delivered by PR 71 | 51.0% | +0.5 pp |
| 2026-07-31T11:38:00+03:00 | FIN-62 | Closure delivered by PR 73 | 51.5% | +0.5 pp |
| 2026-07-31T11:58:30+03:00 | FIN-64 | Closure delivered by PR 75 | 52.0% | +0.5 pp |
| 2026-07-31T12:25:54+03:00 | FIN-65 | Closure delivered by PR 77 | 52.6% | +0.6 pp |
| 2026-07-31T13:01:00+03:00 | FIN-66 | Closure delivered by PR 79 | 53.1% | +0.5 pp |
| 2026-08-01T17:04:30+03:00 | FIN-67 | Closure delivered by PR 81 | 53.6% | +0.5 pp |
| 2026-08-01T17:18:30+03:00 | FIN-68 | Closure delivered by PR 83 | 54.1% | +0.5 pp |
| 2026-08-01T17:34:05+03:00 | FIN-69 | Closure delivered by PR 85; FIN-10 completed | 54.6% | +0.5 pp |
| 2026-08-01T17:42:03+03:00 | FIN-87 | Recovered completed FIN-19 delivery from PRs 40 and 42 | 55.1% | +0.5 pp |
| 2026-08-01T17:57:00+03:00 | FIN-88 | Closure delivered by PR 88 | 55.6% | +0.5 pp |
| 2026-08-01T18:05:00+03:00 | FIN-89 | Recovered completed FIN-20 delivery from PR 43 | 56.1% | +0.5 pp |
| 2026-08-01T18:12:00+03:00 | FIN-90 | Closure delivered by PR 91 | 56.6% | +0.5 pp |
| 2026-08-01T19:12:00+03:00 | FIN-91 | Closure delivered by PR 93 | 57.1% | +0.5 pp |
| 2026-08-01T19:43:00+03:00 | FIN-92 | Closure delivered by PR 95 | 57.7% | +0.6 pp |
| 2026-08-01T20:34:00+03:00 | FIN-93 | Closure delivered by PR 97 | 58.2% | +0.5 pp |
| 2026-08-02T10:30:00+03:00 | FIN-94 | Closure delivered by PR 99 | 58.7% | +0.5 pp |
| 2026-08-02T11:38:00+03:00 | FIN-95 | Closure delivered by PR 101 | 59.2% | +0.5 pp |
| 2026-08-02T11:55:00+03:00 | FIN-96 | Closure delivered by PR 103 | 59.7% | +0.5 pp |
| 2026-08-02T12:14:00+03:00 | FIN-97 | Closure delivered by PR 105 | 60.2% | +0.5 pp |
| 2026-08-02T12:26:00+03:00 | FIN-98 | Closure delivered by PR 107 | 60.7% | +0.5 pp |
| 2026-08-02T12:43:00+03:00 | FIN-99 | Closure delivered by PR 109 | 61.2% | +0.5 pp |
| 2026-08-02T12:55:30+03:00 | FIN-100 | Closure delivered by PR 111 | 61.7% | +0.5 pp |
| 2026-08-02T13:04:30+03:00 | FIN-101 | Closure delivered by PR 113 | 62.2% | +0.5 pp |
| 2026-08-02T13:20:30+03:00 | FIN-102 | Closure delivered by PR 115 | 62.8% | +0.6 pp |
| 2026-08-02T13:33:30+03:00 | FIN-103 | Closure delivered by PR 117 | 63.3% | +0.5 pp |
| 2026-08-02T14:24:20+03:00 | FIN-104 | Closure delivered by PR 119; FIN-18 completed | 63.8% | +0.5 pp |
| 2026-08-02T16:35:09.228+03:00 | FIN-28 | Closure delivered by PR 121 | 64.3% | +0.5 pp |
| 2026-08-02T17:16:06+03:00 | FIN-29 | Closure delivered by PR 123 | 64.8% | +0.5 pp |
| 2026-08-02T20:28:45+03:00 | FIN-30 | Closure delivered by PR 125 | 65.3% | +0.5 pp |
| 2026-08-02T20:39:30+03:00 | FIN-126 | Recovered analytics baseline from merged PR 121 | 65.8% | +0.5 pp |
| 2026-08-02T20:45:10+03:00 | FIN-127 | Exact duplicate of FIN-126; Jira-linked and Done | 65.8% | +0.0 pp |
| 2026-08-02T21:00:20+03:00 | FIN-128 | Closure delivered by PR 129 | 66.3% | +0.5 pp |
| 2026-08-02T21:23:30+03:00 | FIN-129 | Closure delivered by PR 131 | 66.8% | +0.5 pp |
| 2026-08-02T21:29:00+03:00 | FIN-130 | Recovered Financial Score baseline from merged PR 123 | 67.3% | +0.5 pp |
| 2026-08-09T09:34:00+03:00 | FIN-131 | Closure delivered by PR 134 | 67.9% | +0.6 pp |
| 2026-08-09T09:47:30+03:00 | FIN-132 | Closure delivered by PR 136 | 68.4% | +0.5 pp |
| 2026-08-09T10:12:00+03:00 | FIN-133 | Closure delivered by PR 138 | 68.9% | +0.5 pp |
| 2026-08-09T10:32:00+03:00 | FIN-134 | Closure delivered by PR 140 | 69.4% | +0.5 pp |
| 2026-08-09T10:39:00+03:00 | FIN-135 | Exact duplicate of FIN-134; Jira-linked and Done | 69.4% | +0.0 pp |
| 2026-08-09T10:51:30+03:00 | FIN-136 | Closure delivered by PR 143 | 69.9% | +0.5 pp |
| 2026-08-09T11:06:00+03:00 | FIN-137 | Closure delivered by PR 145 | 70.4% | +0.5 pp |
| 2026-08-09T12:14:07+03:00 | FIN-138 | Closure delivered by PR 147 | 70.9% | +0.5 pp |
| 2026-08-09T12:31:43+03:00 | FIN-139 | Closure delivered by PR 149 | 71.4% | +0.5 pp |
| 2026-08-09T12:56:17+03:00 | FIN-140 | Closure delivered by PR 151 | 71.9% | +0.5 pp |
| 2026-08-09T14:04:00+03:00 | FIN-144 | Closure delivered by PR 153 | 72.4% | +0.5 pp |
| 2026-08-09T14:24:10+03:00 | FIN-145 | Closure delivered by PR 155 | 73.0% | +0.6 pp |
| 2026-08-09T14:38:12+03:00 | FIN-147 | Closure delivered by PR 157 | 73.5% | +0.5 pp |
| 2026-08-09T14:55:00+03:00 | FIN-152 | Closure delivered by PR 159 | 74.0% | +0.5 pp |
| 2026-08-09T15:20:30+03:00 | FIN-155 | Closure delivered by PR 161 | 74.1% | +0.1 pp |
| 2026-08-09T15:26:30+03:00 | FIN-141 | Exact duplicate of FIN-140; Jira-linked and Done | 74.1% | +0.0 pp |
| 2026-08-09T15:33:30+03:00 | FIN-142 | Exact duplicate of FIN-140; Jira-linked and Done | 74.1% | +0.0 pp |
| 2026-08-09T15:39:30+03:00 | FIN-143 | Exact duplicate of FIN-140; Jira-linked and Done | 74.1% | +0.0 pp |
| 2026-08-09T15:45:30+03:00 | FIN-146 | Exact duplicate of FIN-145; Jira-linked and Done | 74.1% | +0.0 pp |
| 2026-08-09T16:17:30+03:00 | FIN-148 | Exact duplicate of FIN-147; Jira-linked and Done | 74.1% | +0.0 pp |
| 2026-08-09T16:22:00+03:00 | FIN-149 | Exact duplicate of FIN-147; Jira-linked and Done | 74.1% | +0.0 pp |
| 2026-08-09T16:26:30+03:00 | FIN-150 | Exact duplicate of FIN-147; Jira-linked and Done | 74.1% | +0.0 pp |
| 2026-08-09T16:30:00+03:00 | FIN-151 | Exact duplicate of FIN-147; Jira-linked and Done | 74.1% | +0.0 pp |
| 2026-08-16T10:06:00+03:00 | FIN-153 | Exact duplicate of FIN-152; Jira-linked and Done | 74.1% | +0.0 pp |
| 2026-08-17T18:57:00+03:00 | FIN-154 | Exact duplicate of FIN-152; Jira-linked and Done | 74.1% | +0.0 pp |
| 2026-08-17T19:25:30+03:00 | FIN-156 | Exact duplicate of FIN-155; Jira-linked and Done | 74.1% | +0.0 pp |
| 2026-08-17T19:31:00+03:00 | FIN-157 | Exact duplicate of FIN-155; Jira-linked and Done | 74.1% | +0.0 pp |
| 2026-08-17T19:37:00+03:00 | FIN-220 | Exact duplicate of FIN-138; Jira-linked and Done | 74.1% | +0.0 pp |
| 2026-08-17T19:58:15+03:00 | FIN-32 | Closure delivered by PR 176 | 74.6% | +0.5 pp |
| 2026-08-20T19:03:00+03:00 | FIN-33 | Closure delivered by PR 178 | 75.1% | +0.5 pp |
| 2026-08-21T19:58:00+03:00 | FIN-34 | Closure delivered by PR 180 | 75.6% | +0.5 pp |
| 2026-08-22T19:10:00+03:00 | FIN-35 | Closure delivered by PR 182 | 76.1% | +0.5 pp |
| 2026-08-22T19:27:00+03:00 | FIN-158 | Recovered mobile UX flow baseline from merged PR 176 | 76.6% | +0.5 pp |
| 2026-08-22T19:35:00+03:00 | FIN-159 | Exact duplicate of FIN-158; Jira-linked and Done | 76.6% | +0.0 pp |
| 2026-08-22T19:42:00+03:00 | FIN-160 | Exact duplicate of FIN-158; Jira-linked and Done | 76.6% | +0.0 pp |
| 2026-08-22T19:49:00+03:00 | FIN-161 | Exact duplicate of FIN-158; Jira-linked and Done | 76.6% | +0.0 pp |
| 2026-08-22T19:55:00+03:00 | FIN-162 | Recovered mobile design-system baseline from merged PR 176 | 77.2% | +0.6 pp |
| 2026-08-22T20:00:00+03:00 | FIN-163 | Exact duplicate of FIN-162; Jira-linked and Done | 77.2% | +0.0 pp |
| 2026-08-22T20:06:00+03:00 | FIN-164 | Exact duplicate of FIN-162; Jira-linked and Done | 77.2% | +0.0 pp |
| 2026-08-22T20:12:00+03:00 | FIN-165 | Recovered React Native app foundation from merged PR 178 | 77.7% | +0.5 pp |
| 2026-08-22T20:18:00+03:00 | FIN-166 | Recovered mobile authentication screens from merged PR 178 | 78.2% | +0.5 pp |
| 2026-08-22T20:24:00+03:00 | FIN-167 | Exact duplicate of FIN-166; Jira-linked and Done | 78.2% | +0.0 pp |
| 2026-08-22T20:30:00+03:00 | FIN-168 | Exact duplicate of FIN-166; Jira-linked and Done | 78.2% | +0.0 pp |
| 2026-08-22T20:36:00+03:00 | FIN-169 | Exact duplicate of FIN-166; Jira-linked and Done | 78.2% | +0.0 pp |
| 2026-08-23T10:23:00+03:00 | FIN-170 | Closure delivered by PR 196 | 78.7% | +0.5 pp |
| 2026-08-23T10:31:00+03:00 | FIN-171 | Exact duplicate of FIN-170; Jira-linked and Done | 78.7% | +0.0 pp |
| 2026-08-23T10:37:00+03:00 | FIN-172 | Exact duplicate of FIN-170; Jira-linked and Done | 78.7% | +0.0 pp |
| 2026-08-23T10:43:00+03:00 | FIN-173 | Exact duplicate of FIN-170; Jira-linked and Done | 78.7% | +0.0 pp |
| 2026-08-23T11:01:00+03:00 | FIN-174 | Closure delivered by PR 201 | 79.2% | +0.5 pp |
| 2026-08-23T11:09:00+03:00 | FIN-175 | Exact duplicate of FIN-174; Jira-linked and Done | 79.2% | +0.0 pp |
| 2026-08-23T11:18:00+03:00 | FIN-176 | Exact duplicate of FIN-174; Jira-linked and Done | 79.2% | +0.0 pp |
| 2026-08-23T11:25:00+03:00 | FIN-177 | Exact duplicate of FIN-174; Jira-linked and Done | 79.2% | +0.0 pp |
| 2026-08-23T11:56:00+03:00 | FIN-178 | Recovered free-form capture from merged PR 180 | 79.7% | +0.5 pp |
| 2026-08-23T12:05:00+03:00 | FIN-179 | Exact duplicate of FIN-178; Jira-linked and Done | 79.7% | +0.0 pp |
| 2026-08-23T12:13:00+03:00 | FIN-180 | Recovered receipt upload from merged PR 180 | 80.2% | +0.5 pp |
| 2026-08-23T13:08:00+03:00 | FIN-181 | Closure delivered by PR 210 after P1 gateway-route fix | 80.7% | +0.5 pp |
| 2026-08-23T13:37:00+03:00 | FIN-182 | Closure delivered by PR 212 | 81.2% | +0.5 pp |
| 2026-08-23T14:54:00+03:00 | FIN-184 | Closure delivered by PR 214 | 81.7% | +0.5 pp |
| 2026-08-23T15:05:00+03:00 | FIN-185 | Recovered API and state foundation from PRs 178, 180, and 182 | 82.2% | +0.5 pp |
| 2026-08-23T15:37:00+03:00 | FIN-186 | Closure delivered by PR 217 | 82.7% | +0.5 pp |
| 2026-08-24T16:21:00+03:00 | FIN-189 | Closure delivered by PR 219; FIN-31 completed | 83.2% | +0.5 pp |
| 2026-08-24T17:11:00+03:00 | FIN-37 | Closure delivered by PR 221 | 83.8% | +0.6 pp |
| 2026-08-24T17:51:00+03:00 | FIN-39 | Closure delivered by PR 223 | 84.3% | +0.5 pp |
| 2026-08-24T18:50:11+03:00 | FIN-40 | Closure delivered by PR 225 | 84.8% | +0.5 pp |
| 2026-08-24T19:22:06+03:00 | FIN-41 | Closure delivered by PR 227 | 85.3% | +0.5 pp |
| 2026-08-24T20:03:11+03:00 | FIN-42 | Closure delivered by PR 229 | 85.8% | +0.5 pp |
| 2026-08-28T18:40:13+03:00 | FIN-43 | Closure delivered by PR 231 | 86.3% | +0.5 pp |
| 2026-08-28T19:23:39+03:00 | FIN-183 | Closure delivered by PR 233; outside canonical epic hierarchy | 86.3% | +0.0 pp |
| 2026-08-29T18:33:09+03:00 | FIN-187 | Closure delivered by PR 235; outside canonical epic hierarchy | 86.3% | +0.0 pp |
| 2026-08-29T20:10:12+03:00 | FIN-188 | Closure delivered by PR 237; outside canonical epic hierarchy | 86.3% | +0.0 pp |
| 2026-08-30T10:19:39+03:00 | FIN-190 | Closure delivered by PR 239; outside canonical epic hierarchy | 86.3% | +0.0 pp |
| 2026-09-04T18:13:11+03:00 | FIN-191 | Closure delivered by PR 241 | 86.8% | +0.5 pp |
| 2026-09-05T17:27:06+03:00 | FIN-192 | Closure delivered by PR 243 | 87.3% | +0.5 pp |
| 2026-09-06T09:50:00+03:00 | FIN-193 | Closure delivered by PR 245; FIN-131 orphan scope reconciled above | 87.8% | +0.5 pp |
| 2026-09-10T20:11:22+03:00 | FIN-194 | PR 247 verified merged; Jira Done verified afterward; 173/196 canonical leaves | 88.3% | +0.5 pp |
| 2026-09-12 | FIN-269 | PR 248 verified merged; Jira Done verified; documentation maintenance outside canonical feature scope | 88.3% | +0.0 pp |
| 2026-09-12 | FIN-195 | PR 250 verified merged and Jira Done; operational index/query design, not runtime deployment | 88.8% | +0.5 pp |
| 2026-09-13 | FIN-196 | PR 252 verified merged and Jira Done; read-only MCP diagnostics definition, not runtime enablement | 89.3% | +0.5 pp |
| 2026-09-13 | FIN-197 | PR 254 verified merged and Jira Done; failed-job support workflow, not runtime recovery or provider enablement | 89.8% | +0.5 pp |
| 2026-09-13 | FIN-198 | PR 256 verified merged and Jira Done after two review fixes; alert definitions and response targets, not runtime paging | 90.3% | +0.5 pp |
| 2026-09-14 | FIN-199 | PR 258 verified merged and Jira Done; observability/admin test plan, not execution of all planned scenarios or host acceptance | 90.8% | +0.5 pp |
| 2026-09-14 | FIN-200 | PR 260 verified merged and Jira Done after provenance and rollback review fixes; readiness checklist definition, not runtime Go approval; FIN-36 remains In Progress for integrated evidence | 91.3% | +0.5 pp |
| 2026-09-14 | FIN-201 | PR 262 verified merged and Jira Done after explicit-Pass review fix; full POC QA strategy, not host/device/provider/store acceptance; FIN-38 remains In Progress | 91.8% | +0.5 pp |
| 2026-09-14 | FIN-202 | PR 264 verified merged and Jira Done; seven MVP E2E scenario definitions and synthetic fixture, not actual public/native/provider acceptance; FIN-38 remains In Progress | 92.3% | +0.5 pp |
| 2026-09-14 | FIN-203 | PR 266 verified merged and Jira Done; seven-area production-like QA scope crosswalk, not runtime acceptance or release approval; FIN-38 remains In Progress | 92.9% | +0.5 pp |
| 2026-09-15 | FIN-271 | PR 268 verified merged and Jira Done after infrastructure-index review fix; Windows-native WPF installer concept/backlog only; scope expanded to 207 before closure, not a completed installer | 88.4% | +0.5 pp |
| 2026-10-10 | FIN-272 | PR 270 verified merged as 52ca12d5269f8ebe6bf20c958b553f540cbcc151 and Jira Done; 184/207 after live census; inventory/inspection only under owner-approved phase split, not package qualification or installed acceptance | 88.9% | +0.5 pp |
| 2026-10-10 | FIN-273 | PR 272 verified merged as ea766a9172d0b4ad49ce49c4721b6e7c3d676f52 and Jira Done; 185/207 after live census; hosting code/free verification under owner-approved phase split, not SCM installation or first-user acceptance | 89.4% | +0.5 pp |
| 2026-10-10 | FIN-274 decomposition | Original persistence scope retained in foundation plus FIN-282–286; five additional leaf units, no completed work lost/new product features; denominator 207 to 212, Done remains 185 | 87.3% | -2.1 pp scope adjustment |
| 2026-10-11 | FIN-274 | PR274 verified merged as dfa29529776ff91f7bb86720bccd45c2198d2b48 and Jira Done; 186/212 after fresh census; service-owned PostgreSQL foundation only, domain adapters and installed acceptance remain mandatory | 87.7% | +0.5 pp |
| 2026-10-11 | FIN-282 | PR276 verified merged as d8530fb8a6dde87559fc07fc52dd89352e0afd9e and Jira Done; fresh census187/212; native Identity state/outbox with provider-lock and hard-retention review regressions, not broker/installer/installed acceptance | 88.2% | +0.5 pp |
| 2026-10-11 | FIN-283 | PR278 verified merged as dba7624e84bcfac7991fc41610e8ad829716e0e6 and Jira Done; fresh census 188/212; separate Profile/Category state and atomic outbox, reviewed input-validation regressions; not broker/installer/installed acceptance | 88.7% | +0.5 pp |
| 2026-10-11 | FIN-275 decomposition | Original seven-owner financial persistence scope retained in FIN-275/287/288/289; three additional unfinished sibling units, no new features or completed work lost; denominator 212 to 215, Done stays 188 | 87.4% | -1.2 pp scope adjustment |
| 2026-10-12 | FIN-275 | PR281 verified merged as fae3226412e05bef6a6a398f30fec0327889173b and Jira Done; fresh census189/215; separate native Income/Expense, atomic outbox and immutable corrected/post-retention replay, reviewed catalog-secret regression; not broker/installer/installed acceptance | 87.9% | +0.5 pp |
| 2026-10-15 | FIN-284 | PR283 verified merged as 48c7c0941b4b58cf3f7884c5c16182a9803f6594 and Jira Done; fresh census190/215; native Intake atomic drafts/indexes/confirmation intent/outbox, explicit source retention and crash/replay safety; OCR identifier review regression fixed, not broker/installer/installed acceptance | 88.4% | +0.5 pp |
| 2026-10-15 | FIN-277 | PR285 actualdfe9692f1da22aa22e864d4eb9932d5e67316af0/JiraDone; census191/215; native objects/cache/technical sink and actual owned crash/junction tests; valid cache review fixed, not workflow/collector/backup/installed acceptance | 88.8% | +0.5 pp |
| 2026-10-19 | FIN-285 | PR287 actual8a3d53f9508de9eb1577ff377dbe49c73403e4a5/JiraDone; census192/215; Receipt/OCR atomic metadata/index/outbox and separate AI metadata/quota/request journal, zero-total review regression and actual owned crash/restart; not broker/backup/WPF/installed acceptance | 89.3% | +0.5 pp |
| 2026-10-21 | FIN-287 | PR289 actuale6b8f6abc8dac24911eafda65f6515a7feed384a/JiraDone; census193/215; separate Summary/Analytics projections, immutable atomic publication, durable settings, scoped generation recovery and both1000-record caps; not transport/source ingestion/cross-owner refresh/installed acceptance | 89.8% | +0.5 pp |
| 2026-10-29 | FIN-288 | PR291 actualc4e6a9e15ab2602aa1d68fc45b48bf4899634e60; locally Verified Merged, Jira reconciliation pending; fixed-scope194/215, not a fresh Jira census; separate native Score/Recommendation/Notification state, atomic replay/outbox, explicit preferences and crash recovery; not live delivery or installed acceptance | 90.2% | +0.5 pp |
| 2026-10-29 | FIN-289 | PR293 actualf870733b35bc1d74a4248f882d4426faeef1e92e; locally Verified Merged, Jira reconciliation pending; fixed-scope195/215, not a fresh Jira census; native append-only Audit metadata/replay/retention and crash recovery, reviewed timeout/admission fixes; not live delivery or installed acceptance | 90.7% | +0.5 pp |
| 2026-11-02 | FIN-276 | PR295 actual d142b075dced5847da8f12f9d237763e50d06e2c; locally Verified Merged, Jira reconciliation pending; final2a78ae2/all5CIgreen/re-review clear; native financial delivery, scoped Profile input, private order and actual broker/PostgreSQL crash/restart/replay, not installed or first-user acceptance | 91.2% | +0.5 pp |
| 2026-11-02 | FIN-286 | PR297 actual d1704ab108892d8ee7007633066d5d9a21d751d5; locally Verified Merged, Jira reconciliation pending; finalbf9326a/all5CIgreen/review clear; full1286/1286, nine actual database crash/restart/cleanup scenarios, live interrupted domain/outbox recovery and separate native-file proof; nineteen Confluence bodies verified, not installed or first-user acceptance | 91.6% | +0.5 pp |
