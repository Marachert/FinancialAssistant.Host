# Native Installation Execution Engine

FIN-278 is locally In Progress under approved temporary Jira tracking. This is
an implementation increment, not a runnable installer, installed qualification
or a claim that FIN-278/270 is Done. No owner-PC services are installed.

## Execution Core

`backend/installer/FinancialAssistant.Installer.Engine` owns a reusable engine
separate from WPF. The request binds installation ID, operation ID and a SHA256
covering both the independently qualified release lock and exact operator-approved
change plan. The inventory under `infra/windows-native` is not such a lock and
cannot authorize execution. The existing NSIS packaging candidate still requires
FIN-280 qualification; this code does not download, invoke or approve it.

The trusted target adapter authenticates elevation/caller and acquires one exclusive
installation lease. Before mutation it must independently verify package approval,
owned resources, supported OS/runtime, prerequisites/resources, explicit consent
and zero-additional-spend policy. A caller-supplied digest alone proves nothing.
Only fixed steps are accepted: dependencies, application files, disabled/stopped
service registration, protected configuration, owned migrations and health verification.
Registering disabled application services first allows subsequent configuration
ACLs to bind their virtual accounts. This is a deliberate integration ordering
choice, consistent with [Windows virtual-account service registration](https://learn.microsoft.com/en-us/windows/win32/api/winsvc/nf-winsvc-createservicea).
The adapter must maintain the no-activation barrier, including across reboot;
automatic/delayed startup is enabled only by a later authorized activation.
No arbitrary command, executable path, script or shell argument is accepted by
the core API. Production Windows/package adapters are not implemented yet.

Persist and read back intent before applying a step. Inspect actual owned resources
first: Applied advances without repeat; NotApplied explicitly attests safe-to-apply;
Unknown refuses recovery without deletion or blind replay. A pending step after a
crash is inspected, not inferred from the journal. Completed steps are rechecked
on resume. RebootRequired records a pending intent and returns without continuing;
only actual post-reboot resource evidence permits progress. Failure/cancellation
preserves the journal and owned state, releases the session and sanitizes diagnostic
exceptions. No automatic binary rollback or destructive compensation is implemented.

The only successful terminal result is Prepared, not activated/installed/release-ready.
There is no service activation API. Activation must later integrate protected
configuration, HTTPS, migrations, backup/recovery and verified health under a
separately authorized privileged boundary. Closing WPF must not supervise runtime.

## Protected Journal

`WindowsNativeInstallationJournal` uses the existing `ProtectedDirectory` native
storage policy: pre-created local NTFS root with protected ownership/DACL, pinned
ancestry, no reparse points/hard links, exclusive writer lease and bounded opaque
filenames. Write-through temporary files are flushed and atomically published;
readback must equal the intended state. The journal is limited to8192 bytes.
Reopening allows a bounded64-entry inventory and acquires the exclusive lease
before removing validated abandoned `.tmp` files. A committed journal plus up to
63 interrupted-write files can resume without changing the committed bytes or
other `.object` files. Excess/unsafe entries fail closed; no recursive cleanup or
deletion of unrelated objects is permitted. The review regression first reproduced
six failures before this fix; all six passed after the correction.

Version1 JSON contains only operation/installation IDs, approved plan digest,
completed-step count and pending/reboot flags. Unknown, missing or duplicate
properties, wrong types/schema, foreign bindings, invalid counts and inconsistent
flags fail closed. Progress may advance by at most one step; backwards progress,
clearing unacknowledged intent and foreign-operation replacement are refused.
Secrets, identity details, paths, command lines and provider payloads are absent.
The elevated adapter must supply the trusted root/SID, never accept an arbitrary
untrusted UI path or treat a writable file as package approval.

## Verification And Remaining Work

Final December7 verification passed:51/51 installer tests on Windows, including
actual NTFS journal behavior, cancellation, disabled-service step ordering and
crash/reboot recovery through synthetic target adapters. Full restore/Release
build passed with zero errors and four existing MSBuild cache warnings.
The first core attempt aborted before tests because testhost could not connect;
the outside-sandbox repeat passed. NuGet vulnerability-data connectivity warnings
were resolved by a successful free restore, not by disabling auditing.
Post-review full1778/1778 across27 projects passed with zero failures/skips, finished
`2026-12-07T17:49:39.1771975Z`. Full TRX evidence was saved before filtered runs.
Final scoped build passed with zero warnings/errors and scoped format passed.
The sandbox review-fix run aborted at testhost connection; the approved outside
sandbox full repeat passed. No aborted run is counted as passed.
Privacy1350 and Markdown161/661 links passed. Final format passed with zero changes
across1316 files (existing workspace-cache warnings); CI/review/merge remain
pending. The earlier December1 baseline1771/27 and format0/1316 predate the final
ordering regression and remain historical evidence, not the current final result.
Linux CI exercises the native store's unsupported-platform guard, not NTFS behavior.

Mandatory remaining implementation: authenticated elevation/IPC and concrete
allowlisted Windows/package adapters, qualified release enforcement and supported
runtime payload, prerequisite consent, ownership/resource probes, safe migration/
backup/configuration/HTTPS integration, WPF wizard and versioned runnable bundle.
The approved Windows11/Server2022/2025 installed lifecycle matrix remains owner-run
acceptance; no synthetic unit result substitutes for it. External paid providers,
API billing, cloud resources, certificate purchases and extra spending stay disabled.
Confluence reconciliation is deferred until after release/deployment.
