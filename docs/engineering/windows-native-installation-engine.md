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
the core API. The internal journaled target covers file and service steps;
the complete production bootstrap/package and remaining lifecycle adapters are pending.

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

## Qualified Release And Plan Gate

The delivered `codex/fin-278-qualified-plan` increment is not a runnable installer.
`NativeQualifiedReleaseVerifier`
uses Microsoft IdentityModel JsonWebTokens8.19.1, with an offline directly pinned
RSA public key. Bootstrap supplies SubjectPublicKeyInfo and its independent SHA256;
neither can come from the imported archive/token. RSA3072/4096, RS256, exact
`fa-native-release+jwt` type, qualification issuer and installer audience are
mandatory. No discovery, remote key fetch or financial access-token reuse occurs.
See [Microsoft's validator contract](https://learn.microsoft.com/en-us/dotnet/api/microsoft.identitymodel.jsonwebtokens.jsonwebtokenhandler.validatetokenasync).

Only the signed `qualified-native-release` schema is accepted, not the FIN-272
design inventory or unqualified publish candidate. Strict bounded JSON rejects
missing/unknown/duplicate fields, wrong types and ambiguous claims. UTC not-before,
issued-at and expiry are checked with zero skew and at most30 days of validity.
The manifest binds qualification/release/application identity, NSIS/win-x64,
one safe bundle basename, byte length/SHA256, all three supported targets and the
exact30 components (15 service hosts, 12 native packages and 3 application assets).
Complete offline delivery/data retention must be true; automatic downloads,
spending, external providers and shared-dependency removal must be false.

Independent conservative exclusive runtime release cutoffs are enforced for
net8.0 (2026-11-10) and net10.0 (2028-11-14), based on the
[Microsoft support policy](https://dotnet.microsoft.com/en-us/platform/support/policy).
Signed archive claims cannot extend these dates. Current .NET8 development code
has NOT been migrated by synthetic net10.0 manifest tests: FIN-280 must deliver
and qualify the actual supported-runtime payload before release. Other runtime
families/format changes need an explicit reviewed policy update, not auto-upgrade.

`NativeApprovedInstallationPlan` deterministically hashes the signed token digest,
installation/operation IDs and exact approved settings digest into the engine's
request. Expired/future approvals and invalid identifiers/digests are refused.
This binds metadata; it does not prove operator consent, identity, ownership or
elevation. The trusted target must independently verify those and the actual
settings before each machine operation. No production signing/trust keys or
qualified release are supplied by these tests.

`WindowsNativeVerifiedBundle` then verifies actual cache bytes through the
existing protected local NTFS directory policy. It opens the digest-named `.object`
read-only, with exact signed length, no links/untrusted ACLs and an exclusive cache
lease; hashes the held stream, rechecks expiry/cancellation and rewinds it.
Write/delete replacement is denied while the handle remains open. Consumers must
keep the lease and use that stream, never reopen a path after verification.
`ProtectedDirectory.OpenRead` has a separate8GiB streaming cap; existing buffered
read/write bounds remain unchanged. No whole-bundle memory allocation is required.

`PayloadBytesVerified=true` means only length/hash of that pinned file. Archive
contents/extraction, payload qualification, authenticated elevation/IPC, machine
execution and installed readiness are NOT inferred: `ArchiveContentsVerified`,
`ExecutionAuthorized` and `Installed` stay false. Unsafe archive handling cannot
be skipped merely because metadata or a file digest verified. Root/SID selection
belongs to the trusted adapter, not arbitrary untrusted UI paths.

Scoped build passed with zero warnings/errors and131/131 installer tests passed
on Windows on December8, including69 new signature/plan cases and11 protected-file
cases. Tests use ephemeral synthetic signing keys/files only. Linux exercises the
native-file unsupported-platform guards, not NTFS acceptance. Full restore/Release
build passed (zero errors, five existing warnings); full1858/1858 across27 passed,
zero failures/skips, finished `2026-12-08T06:29:19.7285723Z`. Full TRX summary was
saved before filtered runs. Final scoped build0warnings/0errors and131/131 tests
passed again after a whitespace-only format correction. Privacy1355 and
Markdown161/663 links passed. Final format passed with zero changes across1321
files (existing workspace-cache warnings). PR318 independently reports merged=true:
actual protected squash `d7cdb17ea39da42e4bd658d971ad2cf8f6bbbd7d` at
`2026-12-08T06:43:30Z`, final `aa958f7bb3471bfe9c86643d00f62fe3038fc689`, all five
exact-head checks green, decoded CI1858/27, configured review completed without
findings and final channels clear. FIN-278 stays open.

## Outer Bundle Inspection And Staging

The delivered `codex/fin-278-bundle-staging` uses the BCL `ZipArchive` reader,
accepting exactly `bundle.json` and
30 computed `payloads/<component-id>.payload` files. No directories, arbitrary
paths, case aliases, duplicate entries, symlinks/devices or extra entries are
accepted. The strict 256KiB JSON manifest binds schema1, qualification/release,
application version and runtime to the signed release. Each required component
declares only componentId, format, bytes and uppercase SHA256; format is fixed by
reviewed policy (runtime/Erlang/RabbitMQ EXE, Grafana MSI, other components ZIP).
No commands, download URLs or installation paths come from the archive.

Whole-container signed length/hash and all30 uncompressed payload lengths/hashes
are verified before acquiring/writing a staging target. Individual payloads are
bounded to8GiB and aggregate expansion to16GiB. Streaming uses a64KiB buffer and
rejects short/long streams. Portable inspection is informational, not reusable
privileged authority. Nested ZIP contents and publisher qualification remain
separate mandatory gates before any payload may be installed or executed.

`WindowsNativeBundleStager` accepts only the held protected/pinned bundle and an
exact-token bound plan. The trusted adapter supplies a separate pre-created
protected NTFS root/SID. An exclusive lease, non-secret installation/operation/
plan/release marker and exact inventory prevent foreign-operation adoption.
Validated abandoned temporary files are cleaned only under the lease; unrelated
objects fail closed. Every existing blob is rehashed without rewriting; missing
blobs stream into write-through temporary files, hash/length verified and flushed
before atomic no-overwrite publication. Committed partial progress survives
cancellation/failure for the same exact plan. No committed object is deleted.
Shared content hashes may reuse one verified blob, never conflicting sizes.

Staging does not extract inner payloads, install packages, register/start services,
modify firewall/certificate trust or grant execution/elevation/consent. All such
acceptance remains pending. Final scoped build passed with zero warnings/errors;
196/196 installer tests passed on Windows, including65 new cases for strict ZIP/
manifest/payload verification, actual NTFS streaming staging, exact-plan reuse,
partial cancellation/resume, expiry, foreign/corrupt object preservation,
interrupted-write cleanup and16MiB streaming without weakening buffered limits.
Only portable archive/integrity tests and explicit unsupported-platform guards
run on Linux; Linux CI is not NTFS or installed-host qualification.
Full restore/Release build passed (zero errors, five existing warnings), full
1923/1923 across27 passed with zero failures/skips, finished
`2026-12-08T10:59:01.2746673Z`; full TRX summary saved before filtered runs.
Privacy1360/Markdown161/663 links and Ledger22/22 passed. Final format passed with
zero changes across1326 files in96051ms (existing workspace-cache warnings).
PR319 independently reports merged=true/CLOSED: actual protected squash
`edebbea98e179779ca7feddf519fb66f3949eeee` at `2026-12-08T11:12:52Z`, final
`b9aac148fc045f11bb4834c9943feb86c8bd8d2e`. All five exact-head checks passed,
decoded CI1923/27, configured review completed without findings and final
channels/labels clear. No completion percentage changes.

## Read-Only Service Preflight

`codex/fin-278-service-preflight` was delivered by PR320. The Windows
adapter opens only the local SCM with CONNECT and each of the15 canonical product
services with QUERY_CONFIG|QUERY_STATUS. No create/change/start/stop/delete rights
or corresponding mutation imports exist. Missing is recognized only from the
specific service-not-found error; access denial, concurrent deletion, unreadable
configuration or unexpected state fails closed, never becomes permission to create.
Configuration reads use a bounded8KiB native buffer with checked UTF16 pointer/
terminator boundaries; raw foreign paths/accounts/arguments and native errors
are never exposed in the preview or exception details. Handles/buffers are released.
See [Microsoft's query contract](https://learn.microsoft.com/en-us/windows/win32/api/winsvc/nf-winsvc-queryserviceconfigw)
and [service access rights](https://learn.microsoft.com/en-us/windows/win32/services/service-security-and-access-rights).

The immutable preview binds the exact approved plan/release digests, canonical
virtual accounts, quoted owned release executables, fixed WindowsNative arguments
and Disabled startup. An existing registration always conflicts until protected
ownership is independently proven, even if its account/path/configuration match.
The preview is not a file/trust/resource probe, elevation/consent approval or
installation capability; a later actuator must re-query actual SCM under its
authenticated installation lock. Reading a stopped/disabled service is not runtime
health, recovery-policy validation or installed lifecycle acceptance.

Scoped restore/Release build passed with zero warnings/errors; final222/222
installer tests passed on Windows, including26 new cases for canonical quoting,
disabled/no-adoption policy, failures, cancellation, expiry, bounded UTF16 reads,
minimal access rights and a mutation-free import surface. Actual local SCM reads
covered all15 canonical names plus fixed built-in EventLog configuration/status;
no service was created or changed. Linux exercises pure policy/buffer checks and
the explicit unsupported-platform guard, not native SCM acceptance.
Restricted restore failed; the approved outside-sandbox repeat passed without
disabling auditing or adding dependencies. Full format passed with zero changes
across1328 files in108662ms (existing workspace-cache warnings). Ledger22/22,
privacy1362 and Markdown161/665 links passed. Current local verification is
focused on the isolated installer change; the earlier full1923 local result
belongs to PR319. PR320 independently reports merged=true/CLOSED as
`117b847b41d49d9b7d7c0eddbdb0aee1b292f558` at `2026-12-08T11:53:31Z` on final
`913e9defa0253218de88a2c7587094c4eddec9ee`; all five exact-head checks passed,
CI1949/27 with no failures/skips, configured review and final channels clear.
FIN-278 remains open, with no installed or closure credit.

## Disabled Registration Step

The internal create-only adapter operates on the fifteen catalog entries, not
caller-supplied names, paths or arguments. It asks SCM to create each service as
an own-process, disabled service with its canonical virtual account and no
password. It reads configuration and stopped status on the returned handle before
recording completion. It does not enable, start, change or remove services.
See [CreateServiceW](https://learn.microsoft.com/en-us/windows/win32/api/winsvc/nf-winsvc-createservicew).

The intended caller is a trusted elevated session, not WPF or an untrusted IPC
request. It must hold the dedicated protected receipt lease, pin verified
application files and recheck the exact plan, host ownership, file trust and
operator consent. The callback is an internal composition requirement, not
proof that an authenticated session or verified application layout exists today.

Before creating any service, check the complete roster for conflicts. Persist
and read back a non-secret intent bound to the release, operation, installation
and plan; then recheck live authorization and absence. A confirmed receipt and
fresh matching stopped/disabled SCM configuration, including an operation marker
in the display name, allow same-operation reuse. The marker alone is not proof
of ownership. An intent with no current registration can be retried. A service
present after an unconfirmed attempt, disappearance/drift after confirmation or
a foreign receipt requires operator recovery; nothing is adopted or repaired
automatically. Once creation and readback succeed, finish the receipt write even
if cancellation arrives during the native call. Hard interruption before that
write can still leave an ambiguous service, intentionally requiring recovery.

The scoped Release build passed with zero warnings/errors. Windows installer
tests passed242/242, including20 new cases using actual NTFS receipts and
synthetic SCM effects; they do not invoke CreateServiceW on the owner's machine.
Full format0/1330, ledger22/22, privacy1364 and Markdown161/666 passed. PR321
independently reports merged=true/CLOSED as `7216d3d663899de05767e6b34b5ff5fea55658db`
at `2026-12-08T12:11:24Z`, final `5d1534cec4f02b3a1d0efeb5ce193a5b2bf4646d`;
all five exact-head checks passed, CI1969/27, review without findings and
final channels clear. WPF/elevation, application files, activation and
installed qualification are not implemented or proven by this increment.

## Verified Service Application Files

The application source reader requires the exact signed bundle and operation
marker from protected staging. It opens and pins all fifteen service archives
through the existing NTFS lease, rechecks the nested archive hashes against the
bundle metadata and validates the entire roster before exposing any file. Failed
or cancelled opens release all acquired handles. A successful reader owns the
handles until async disposal and serializes access to its ZIP streams.

Each service ZIP must contain its canonical apphost, assembly, dependency
manifest and runtime configuration with exact root names. Paths are bounded
ASCII relative paths with forward-slash delimiters and at most eight segments
and 112 characters. Explicit directory entries, alternate data streams,
device/short-name aliases, duplicate or case-conflicting entries and parent
directories, nonregular entries and other EXEs are refused. Bounds are 1024
files and 512 MiB expanded per archive, 256 MiB per ZIP or file, and 4 GiB
expanded across the roster. Before ZIP entry objects are allocated, scan the
fixed headers of a contiguous central directory: single disk, ZIP32, no archive
comment, at most 1 MiB of directory bytes and exactly the declared bounded record
count. Encrypted entries are refused. Sizes and hashes are computed by bounded streaming
before use and verified again when copied to a caller-owned temporary stream.
See [the .NET ZIP safety guidance](https://learn.microsoft.com/en-us/dotnet/standard/io/zip-tar-best-practices)
and [Windows naming rules](https://learn.microsoft.com/en-us/windows/win32/fileio/naming-a-file).

The reader never chooses destination paths, publishes to Program Files or
invokes a host. File names and hashes alone do not
qualify actual PE publishers, framework/runtime compatibility or execution.
This scope does not validate nested third-party or WPF/admin asset layouts.

Final local full restore and Release build passed (zero errors, five existing
warnings). The initial Windows installer run rejected the incorrect digest with
an inconsistent exception type; the reader now sanitizes failures and preserves
cancellation. Final full2015/2015 across27 projects passed with zero failures/skips,
including288/288 installer tests (46 new cases). Full TRX summary was saved before
filtered tests. Format0/1333, ledger22/22, privacy1367 and Markdown161/668 passed.
The valid ZIP metadata review finding reproduced two failures before the
bounded central-directory scan. Post-fix scoped Windows291/291 and scoped build
with zero warnings/errors passed; final full format0/1333 passed. Updated exact-head
CI and review passed as PR322; the full local2015 result predates the review fix.
GitHub independently reported merged=true/CLOSED as
`ae710b3a11c0c980f5ea542a5b94f13cb3ac2617` at `2026-12-08T12:42:38Z`, final
`cbbf8cac8d4a45cfbd3f6ea2aa76202eb08c7647`, all five exact-head checks green,
CI2018/27, re-review clear and the valid finding answered and resolved after green.
Installed validation is separate.

## Protected Application Publication

The internal publisher uses the same canonical releases root as the disabled
SCM registration plan. Trusted composition must pre-provision that root on
local NTFS and authenticate the caller, plan and consent before mutation.
Publication does not grant privileges or create the trusted releases root.
It pins and checks canonical ancestry without following reparse points, checks
ownership and ACLs by handle, and holds an exclusive publisher lease. The
production policy permits only SYSTEM/Administrators as owners and writers,
with optional Authenticated Users read/execute. The elevated caller must be
able to create objects with trusted ownership; ordinary user write access is
not an acceptable substitute. The noncanonical-root path is internal and used
for isolated tests; its result never authorizes SCM registration.

The exact installation/operation/plan/release marker is persisted before the
private pending tree is populated. File copies are flushed and moved without
overwrite. A retry verifies all previously written files under the lease,
and may remove only a known temporary name inside the exactly bound pending
tree after validating its handle. Foreign, extra, linked, misowned or corrupt
entries are refused. A pending directory without a valid marker requires
operator recovery, not adoption. No recursive cleanup or replacement is done.

The complete tree is read back before and after same-volume, no-replace
publication. On resume an already published tree must match the exact marker,
roster and per-file hashes. Use extended paths for native calls so temporary
roots do not truncate valid names. See the [Win32 move contract](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-movefileexw).
The result pins all verified files and directories for the caller's session;
real registration now requires a live result for the exact canonical plan.
This does not activate services, guarantee recovery from every power-loss
scenario, or substitute for an authenticated session and installed acceptance.

Isolated NTFS verification passed304/304 installer tests after a Win32
long-path correction; the initial run failed seven scenarios before that fix.
Full local restore/Release build passed, zero errors and five existing warnings.
All2031/2031 tests across27 projects passed, zero failures/skips; full TRX evidence
was saved before filtered runs. Final format0/1334, ledger22/22, privacy1368 and
Markdown161/669 passed. No Program Files or SCM mutation occurred. Exact-head
CI and review passed as PR323. GitHub independently reported merged=true/CLOSED
as `4c6ad3f0a665b147e3a63f288a096c4dd08e4a80` at `2026-12-08T13:08:54Z`,
final `4ec87dd2fd086b739ed4cdd730afe4b1a787ba6d`. All five exact-head checks
passed, CI2031/27 with zero failures/skips, review and final channels clear.

## Journaled Windows Target

The internal Windows target binds the request to the approved plan and staged
payloads, requires the configured operator SID and an effective elevated x64
administrator token without thread impersonation, and calls a mandatory live
host/consent gate before opening storage and throughout the session. It holds
the protected installation journal lease outermost and the registration receipt
lease for the session. The trusted bootstrap must authenticate the input and
choose the same owned journal root for an installation, not a root provided
by the UI. This component does not supply UAC, authenticated IPC,
resource checks or provisioning of that root.

The engine observes application files without publishing or creating a
publisher lock. A safely incomplete pending tree is retryable; an unexplained
tree or failed verification blocks. A verified committed tree retains pinned
handles for registration. Registration observation independently reads SCM
with read-only rights and checks all receipts: only whole-roster live matches
are Applied. Missing unconfirmed registrations are retryable, while uncertain
effects, foreign or changed registrations are Unknown. Apply requires the
exact durable pending journal step. Registration requires a live canonical
publication and never starts a service.

Dependencies, protected configuration, migrations and health require explicit
trusted lifecycle handlers; the target does not simulate them or treat them as
successful. Release approval, journal leases and effective elevation do not
replace authenticated operator consent. Local tests exercise the NTFS and SCM
reconciliation policies and reject wrong requests/identities without making
machine changes. Installed and end-to-end bootstrap validation remain pending.
Full local restore/Release build passed, zero errors and five existing warnings.
All2043/2043 local tests across27 projects passed without failures/skips, including
316 Windows installer tests and12 new cases. Final format0/1335, ledger22/22,
privacy1369 and Markdown161/669 passed. CI/review passed as PR324:
merged=true/CLOSED at `2026-12-08T16:18:26Z`, actual squash
`2a13cc0b2c29d8220f2ad2d190c10018d9e26425`, final
`eb31aa1bd6ec217597b06ec7c3d52d799f5502d7`; five exact-head checks succeeded,
CI2043/27, configured review and final channels clear.

## Windows Host Compatibility

The journaled target fails closed before opening the journal and during later
authorization checks unless the local OS and process are native x64, the OS
version and installation type agree on an allowed target, and the target is
present in the signed release qualification. The read-only probe uses the
[actual runtime Windows version](https://learn.microsoft.com/en-us/dotnet/core/compatibility/core-libraries/5.0/environment-osversion-returns-correct-version)
and [64-bit local registry installation type](https://learn.microsoft.com/en-us/previous-versions/windows/desktop/legacy/ee391629(v=vs.85)).
It does not trust UI values, user environment variables, localized product
names or a numerical build alone.

Approved compatibility families are Windows 11 Client builds 26100, 26200,
26300 and 28000, and Desktop Experience Server builds 20348 (Server 2022) and
26100 (Server 2025). Unknown/older families, Server Core and ARM/x86 are refused.
See [Microsoft's client families](https://learn.microsoft.com/en-us/windows/release-health/supported-versions-windows-client)
and [server releases](https://learn.microsoft.com/en-us/windows-server/get-started/windows-server-release-info).
This is an offline compatibility gate, not a patch, edition servicing, capacity,
package or installed-host qualification claim. The trusted host gate still owns
those checks; it cannot widen the compatibility list. Scoped restore/Release
build and339/339 installer tests passed on Windows, including23 new cases
and an actual read-only local probe. The initial restricted restore failed;
the approved retry succeeded with no new dependencies and audit enabled.
Scoped build zero warnings/errors; final format0/1337, ledger22/22,
privacy1371 and Markdown161/673 passed. PR325 independently reports merged=true:
actual protected squash `f423ed1db4419ddd3663f6732f45ce5971e5d2b5` at
`2026-12-08T16:31:00Z`, final `977c2773dd874f55945a1d68629686ceca1a19c6`.
All five exact-head checks passed, decoded CI2066/27 without failures/skips,
configured review and final channels clear.

## Machine .NET Prerequisites

The journaled target independently checks a lifecycle result of Dependencies
Applied and checks again before each later step applies. If the runtime check
cannot confirm Applied, the dependency observation is Unknown, not permission
to reinstall. NotApplied, RebootRequired and Unknown from the qualified
dependency adapter are unchanged. Missing .NET does not prevent initial consent
and journal acquisition or a separately authorized dependency install.

The x64-only probe reads the
[system Program Files .NET layout](https://learn.microsoft.com/en-us/dotnet/core/install/how-to-detect-installed-versions#check-for-install-folders)
without using PATH, a wizard value, `DOTNET_ROOT`, network access, native library
loading or a child process. It checks the highest canonical stable version in the
signed family for each of the .NET, ASP.NET Core and Windows Desktop frameworks
independently, plus a stable hostfxr of that major or newer. Each version scan is
bounded. It inspects required nonempty files and x64 headers of the native host,
hostfxr and CoreCLR. It rejects noncanonical entries, reparse points, hard-linked
files and unprivileged owners or writers in the inspected Program Files ancestry
and runtime directories/files. No installation, reboot or registry changes occur.

This is point-in-time structural evidence. It does not certify publisher, patch
baseline, loader behavior, machine configuration or service launch; these belong
to release qualification and installed health verification. It does not verify
other dependencies (PostgreSQL, RabbitMQ or Erlang) or implement package execution.
Scoped restore and Release build passed with zero warnings/errors;357/357
installer tests passed on Windows, including18 new cases. A separate local
read-only run found both .NET8 and .NET10 and refused the unsupported .NET9
family. These are not installed-product or release support claims. PR326
independently reports merged=true: actual protected squash
`c1decf0fcda38a8af74cc92d983b1802c8e9632b` at `2026-12-08T17:18:29Z`, final
`d27495b8f26aa1e6334182542c9d6dce2b3ee668`, five exact-head checks green,
decoded CI2084/27 without failures/skips and all final review channels clear.

## Offline .NET Package Bytes

The application payload session verifies the three planned .NET installer
objects (base runtime, ASP.NET Core, Windows Desktop) using the same protected,
operation-owned staging lease as service ZIPs. It checks the bounded signed
manifest entry, size and SHA-256 of each actual staged object. All three files are
held read-only while the session lives. A missing or altered object denies the
whole session, including later workflow steps.

The typed package selection accepts no path or command from the caller.
Each streamed copy checks the exact approved operation, release freshness and
size/hash before returning manifest evidence. The caller must discard an
incomplete or expired copy; the engine does not promote it to an executable.
Package publisher/patch qualification, protected execution and reboot handling
remain separate. Scoped Release build passed with zero warnings/errors and
361/361 installer tests passed on Windows, including4 new package cases.
No vendor installer is run by the tests. PR327 independently reports merged=true:
actual protected squash `6a3cee3514066b389dd479322b2660437cbf96b8` at
`2026-12-08T17:28:09Z`, final `b056e4115ce2756154f2c17ca8c9216281419091`,
five exact-head checks green, decoded CI2088/27 with zero failures/skips and
all final channels clear.

## .NET Package Attempts And Reboot

The .NET subset coordinator uses a dedicated, operation-owned NTFS receipt
directory leased inside the authenticated installation session. The trusted
host supplies independently verified per-package status, the actual boot identity
and a bounded launcher of the exact qualified offline bytes. It supplies these
through typed operations, never through wizard status or command strings.

Only the fixed base-runtime, ASP.NET Core and Windows Desktop order is accepted.
Before any launch, the coordinator checks all receipts and package observations,
skips already verified packages, records and reads back the current intent, and
rechecks the boot identity, absence of the selected package and live consent.
It records this operation, plan and signed release without paths or secrets.
An interrupted attempt, unrecognized exit or completed package that is no longer
verified stops for operator recovery; no retry, adoption, repair or removal is
inferred. An uncompleted intent stays Unknown even if the package later appears.

The [Microsoft installer contract](https://learn.microsoft.com/en-us/dotnet/core/install/windows#command-line-options)
defines success (0) and restart-required (3010). The coordinator records either
known result even if cancellation arrived during the process. A 3010 state
pauses all package work on the same boot; on a subsequent boot, that package
must independently verify before moving on. The coordinator never reboots.
It is not the executable launcher or the full Dependencies step, and does not
provide publisher verification, actual boot/package probes or installed evidence.
The scoped Release build passed with zero warnings or errors. All374 Windows
installer tests passed, including13 new cases with actual isolated NTFS receipts
and simulated process, package and boot observations. PR328 independently
reports merged=true: protected squash `90410f45a3726e4fdac04e16262c718327100069`
at `2026-12-08T20:36:54Z`, final `7ced4a5530a6fa43ee25c74d0d42f6886bffb928`,
all five exact-head checks green, CI2101/27 with zero failures/skips, and final
review channels clear.

## Protected Runtime Execution Files

The publisher reuses guarded NTFS publication for the three fixed .NET installer
filenames. Production uses the system ProgramData location, under
`FinancialAssistant/Installer/RuntimePackages/<operation-id>`. The parent must
already be protected and administrator-owned. The machine entry requires an
elevated non-impersonating process and a separate live authorization gate.
No UI or archive metadata supplies executable destination paths or arguments.

The temporary directory is bound to the exact operation and plan, with a
runtime-specific ownership marker. The publisher streams only the verified
staged bytes, rechecks their size/hash, and publishes the whole directory
without replacement. Known interrupted temporary copies can be resumed;
foreign, modified and unexpected files are not adopted or overwritten.
The returned capability holds the verified directory and files until disposal.
Only the canonical elevated runtime publication can return a launch path for a
matching plan and fixed package, and no runtime publication can authorize SCM
registration. The caller must hold the capability throughout use.

This prepares files only. A qualified, authenticated process launcher, a private
process environment, actual boot/package probes and owner-run installed
qualification remain separate; the publisher runs no vendor executable.
Scoped Release build passed with zero warnings/errors and379/379 installer
tests passed on Windows, including5 new publication cases in isolated fixtures.
PR329 independently reports merged=true: protected squash
`20ba871cd7a77da21798b93022fbca1812cc335f` at `2026-12-08T20:46:32Z`, final
`1af532b767fdf1fa420fb62080efc035c40b6a7c`, five exact-head checks green,
decoded CI2106/27 without failures/skips and final channels clear.

## Offline .NET Process Adapter

After durable intent, the authenticated worker may invoke the native adapter
using the held production publication, exact plan, fixed runtime role and live
authorization. The adapter only accepts the pinned executable path. It requires
an existing, empty, administrator-protected per-operation/per-package scratch
directory at `FinancialAssistant/Installer/RuntimeScratch` under system
ProgramData. The trusted bootstrap provisions that directory separately.

[CreateProcessW](https://learn.microsoft.com/en-us/windows/win32/procthread/creating-processes)
uses the exact image name and fixed `/install /quiet /norestart` arguments,
no shell, no console, no inherited handles, and an explicit environment restricted
to system paths and the private scratch directory. No arbitrary caller paths,
environment, commands or output are returned. The adapter waits up to20 minutes
for a real exit; a timeout or uncertain exit does not terminate or retry the
installer and leaves operator recovery to the receipt policy. There is no
automatic restart. Host probes, bootstrap composition, publisher/patch
qualification and owner-run installed tests remain required. Scoped Release
build passed with zero warnings/errors and384/384 Windows tests passed.
Tests cover fixed command and environment construction and rejection of a
fixture publication; they do not perform a vendor or native launch. PR330
independently reports merged=true: protected squash
`52cb8c34f1df52158509278155b8bf05540aa873` at `2026-12-08T20:56:34Z`, final
`0892087036efcaedc87dbe592a28ea7ccf1a68d7`, five exact-head checks green,
CI2111/27 with zero failures/skips and final review clear.

## Full Windows Boot Evidence

The x64 boot reader anchors an opaque ID to the recorded kernel startup time.
It reads only the newest local System records for the fixed
[Kernel-General startup event](https://learn.microsoft.com/en-us/troubleshoot/windows-server/performance/troubleshoot-unexpected-reboots-system-event-logs)
and Kernel-Boot boot-type event. It requires the expected kernel provider,
process, channel, known schema and full/normal startup type. It corroborates the
recorded start with documented [Windows uptime](https://learn.microsoft.com/en-us/windows/win32/api/sysinfoapi/nf-sysinfoapi-gettickcount64),
which includes time in sleep or hibernation. It does not infer a different
identity from process restart, newly sampled clock time or log record numbers.

Unreadable or cleared logs, unknown event shapes, mixed/stale records, large
clock skew or [hybrid startup/hibernation](https://learn.microsoft.com/en-us/windows/win32/power/system-power-states)
provide no usable full-boot evidence. A conservative refusal may require a full
Windows Restart and healthy local event logging before attempting again. The
adapter does not reboot the machine, invoke shell commands, edit system state or
return event text. It does not replace independent package verification after
boot. Actual lifecycle acceptance on each approved target remains required.
Scoped Release build passed with zero warnings/errors, and all391 Windows
installer tests passed including7 new cases. The live read-only probe returned
the same nonempty identity twice without recording host event values. This did
not test a real reboot or installed workflow. PR331 independently reports
merged=true: protected squash `fc2e4deb2cb97e8d08449248fcaaa7032f0f8749` at
`2026-12-09T06:04:20Z`, final `d8ca8b19a6cc1492a2e66893e2b352f77b7bfe27`,
all five exact-head checks green, CI2118/27 and configured re-review clear.
An initial Linux solution whitespace failure was fixed and did not count as passed.

## Qualified .NET Subset

The release bundle's hash-bound manifest may declare an exact `runtimeVersion`
on the three runtime payload entries only. It must be a canonical stable patch
in the signed runtime family. A legacy manifest can still be checked and staged;
without all three qualified versions it cannot construct the launch adapter.
FIN-280 must supply the actual qualified version and payload evidence.

The per-package probe reads the pinned native Program Files inventory and the
machine x64 .NET registration in both registry views. It accepts an observed
patch at or above the package's version only in the same runtime family, with
the required protected framework files. It rejects alternate registered roots,
lower patches, conflicting registry evidence and uncertain partial layouts.
Only a confirmed absence permits the attempt; nothing is auto-repaired,
overwritten or downgraded when the evidence is uncertain. See the
[Microsoft machine install lookup](https://learn.microsoft.com/en-us/dotnet/core/runtime-discovery/troubleshoot-app-launch#check-the-install-location).

The authenticated host can construct the three-package coordinator using the
verified boot reader, per-package probe, protected publisher and fixed Win32
launcher. The adapter checks absence again before publication and at the live
launch gate. The trusted caller still owns consent and elevation, the
operation-specific protected directories, exclusive receipts and reconciliation.
The subset is not the full Dependencies implementation or an installed release.
Scoped Release build passed with zero warnings/errors;406/406 Windows installer
tests passed, including15 new cases. A live read-only probe verified all three
roles for a satisfied version and returned Unknown for an excessive minimum.
No package was executed and no machine setting was changed. PR332 independently
reports merged=true: protected squash `58e625dd6b8f94979874c9e6c6ef208930b8a23e`
at `2026-12-09T06:16:25Z`, final `fa142c7e62be138e6f96a13a3c8d65bcdf024fd7`,
all five exact-head checks green, decoded CI2133/27 and review clear.

## Journaled Dependency Step

The Windows installation session validates the exact .NET package requirements
after the live authorization check and before opening its leases. It holds a
dedicated .NET receipt directory lease inside the overall installation journal
lease, separately from disabled service registration receipts. The trusted
bootstrap chooses and validates those pre-provisioned protected directories.

The session only considers Dependencies Applied when both the .NET coordinator
and the trusted non-.NET adapter report independently verified state. It checks
both parts before applying, honors reboot and uncertainty without launching
other packages, and re-observes the runtime before remaining dependency
mutations. It also checks both parts before later journal steps can apply.
The full dependency set, authenticated production bootstrap and installed
qualification remain open. No package or machine installation is run by the
composition tests. Scoped Release build passed with zero warnings/errors, and
417/417 Windows installer tests passed including11 new coordination cases.
PR333 independently reports merged=true: protected squash
`ac903e788d6f27edfecef26a4e61fe98cb696bf5` at `2026-12-09T06:27:15Z`, final
`b5a8e39b909c964a050d11a5b12904dcb7de9e02`, five exact-head checks green,
decoded CI2144/27 without failures/skips and review clear.

## Offline PostgreSQL Server Files

The official [Windows distribution](https://www.postgresql.org/download/windows/)
describes the binary ZIP for embedding in an installer. The engine only accesses
the specific hash-bound `package-postgresql` already held in the operation's
verified staging directory. It bounds ZIP32 metadata before allocating entries,
rejects links, aliases, collisions and unsafe server paths, and authenticates
the complete archive before hashing the selected server files. Only the
`pgsql/bin`, `pgsql/lib` and `pgsql/share` trees may be prepared. No pgAdmin,
StackBuilder, program downloads or archive-defined commands are allowed.

Production preparation requires authenticated elevation and a pre-protected
system ProgramData `FinancialAssistant/Installer/PostgresPackages` root. It
uses an operation-owned marker, writes through temporary files, verifies actual
bytes and atomically renames without overwrite. Read-only inspection does not
create a publication lease when the owned tree is absent. The held production
capability can name only the fixed server, initdb, pg_ctl or psql tools; it
does not permit their execution without additional live authorization.

A read-only run inspected1583 selected files in the locally cached EDB
18.6-5 candidate using a synthetic plan and its recorded digest. This
is archive-layout and integrity evidence only; neither publisher or license
qualification, cluster creation, service registration, application control,
nor running acceptance has passed. No package executable ran. Scoped Release
build passed with zero warnings/errors and434/434 Windows installer tests passed,
including17 new archive and protected-publication cases. PR334 independently
reports merged=true: protected squash `8d14af667684527c03e590fe3141723f15d9d60e`
at `2026-12-09T06:47:11Z`, final `e677b3d3d8fbda7b03ed228412615fb107331f27`,
all five exact-head checks green, CI2161/27 without failures/skips and review clear.

## PostgreSQL Cluster Initialization Receipts

The cluster coordinator requires an operation-owned receipt lease inside the
overall journal lock. It binds durable intent to the installation, operation,
approved plan and signed release, then rechecks ownership, empty data state and
consent before the worker may start. A fresh offer must be an independently
verified owned empty directory; an already populated directory with no valid
receipt is never adopted.

The result is recorded only after a clean tool exit and independent validation
of cluster identity. The receipt stores a digest, not the raw system identifier
or secrets. Cancellation after a verified effect does not discard that receipt.
Interrupted intent, changed identity, foreign receipts and ambiguous effects
block retries instead of deleting or replacing data. A completed receipt does not
authorize starting the server, nor does it prove health or database migrations.

The trusted native worker must supply the real protected-directory and
cluster-identity probe, and the qualified [initdb launcher](https://www.postgresql.org/docs/18/app-initdb.html)
under the database owner with a protected credential source. That worker and the
SCM/data ownership integration remain pending. Tests only use synthetic cluster
observations and real local NTFS receipt fixtures; no database tool is executed.
Scoped Release build passed with zero warnings/errors;444/444 Windows installer
tests passed, including10 new cluster-receipt and recovery cases.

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
across1316 files (existing workspace-cache warnings). PR317 was independently
verified merged=true/CLOSED: actual protected squash
`b8d37f0752fe55a812fa6011857fa1ca65e61bcb` at `2026-12-08T05:47:52Z`, final
`6915e41a9dae1f72ebe290b5e9013f520f2a2eeb`. All five exact-head checks and
configured re-review passed, decoded CI1778/27, final channels clear. The valid
abandoned-write finding was answered and resolved only after green CI.
The earlier December1 baseline1771/27 and format0/1316 predate the final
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
