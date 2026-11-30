# Financial Assistant Agent Instructions

## Required reading

Before changing code, read:

- `docs/agent/PROJECT_INSTRUCTIONS.md`
- `docs/agent/DELIVERY_WORKFLOW.md`
- `docs/agent/SECURITY_AND_BLOCKERS.md`
- `docs/agent/DOCUMENTATION_MAINTENANCE.md`
- the active Jira issue and its parent/children
- the nearest nested `AGENTS.md`, when present

These are mandatory project instructions.

## Product and architecture

Financial Assistant is an intelligent financial assistant, not a complex accounting system. Minimize manual input and preserve transparent deterministic financial calculations.

Default stack:

- backend: C# / .NET 8;
- public API: REST;
- mobile: React Native;
- web: React or Angular;
- preferred database: PostgreSQL;
- messaging: RabbitMQ;
- OCR and LLM: external providers;
- architecture: pragmatic modular microservices.

Backend deterministic logic is authoritative for transactions, balances, limits, reports, scores, and confirmed financial entities. OCR/LLM output is probabilistic input and must never become financial source of truth.

## Delivery invariant

Owner exception, 2026-10-29: while Jira is suspended, use
`docs/agent/LOCAL_BACKLOG.md` as the active backlog and evidence ledger. Missing
Jira access alone must not stop no-cost local development or guarded GitHub
delivery. Follow the temporary workflow in that file, reconcile Jira when restored,
and never claim an unread or unperformed Jira transition. GitHub review/CI, one
active PR, security, deterministic financial authority and zero-additional-spend
gates remain mandatory. Confluence readback is required except for the explicit
owner deferral below. Prioritize a genuinely working POC;
paid optional integrations stay disabled/unavailable, never fake successful.

Owner release-first directive, 2026-11-23: Confluence maintenance is deferred
until after release and deployment; unavailable Jira/Atlassian connections and
timeouts must not block application work. Keep current scope, progress, evidence
and deferred reconciliation in `docs/agent/LOCAL_BACKLOG.md` and repository docs.
Never invent remote reads, updates or Jira transitions, or blindly repeat an
uncertain write. GitHub CI/review/security and zero-additional-spend gates remain
mandatory; this is not permission to skip failed tests or protection rules.

There must never be more than one active agent-owned delivery PR.

Never start the next Jira leaf-ticket from an unmerged branch. Always restore state from GitHub, CI, Jira, Confluence, and the repository before deciding what to do. Do not rely on previous conversation memory.

## Required iteration order

1. Find an existing open `codex/` PR.
2. When one exists, process it before selecting new work.
3. Fetch inline review threads, review submissions, conversation comments, CI checks, labels, head SHA, and mergeability.
4. Fix every valid actionable finding and add regression coverage where practical.
5. Push, wait for CI on the new head, reply with commit/test/CI evidence, and resolve only after green CI.
6. Recheck all review channels immediately before merge.
7. Merge only when every merge-gate condition passes.
8. Verify GitHub reports `merged = true`; record actual merge commit, `merged_at`, final head, CI, and review state.
9. Update Jira and Confluence, then transition the leaf issue to Done.
10. Close a parent only after all children are verified Done.
11. Select the next unfinished leaf-ticket by Jira rank and branch from current `main`.

## Merge gate

The agent may merge only when all are true:

- repository is `Marachert/FinancialAssistant.Host`;
- branch starts with `codex/` and targets `main`;
- Jira key matches branch and PR title;
- PR is not draft and is mergeable;
- all required checks succeeded on the current head;
- no check is pending, cancelled, or unexpectedly skipped;
- unresolved actionable review threads equal zero;
- no unresolved `CHANGES_REQUESTED` review exists;
- no `blocked`, `do-not-merge`, or equivalent label exists;
- all valid comments were answered with evidence;
- diff remains within Jira scope;
- no secrets, real financial data, generated binaries, or production configuration are included;
- pre-merge Jira/Confluence evidence is current, or explicitly deferred under the owner release-first/local-tracking directive above.

Never bypass branch protection, never force-push, and never push directly to `main`. After merge, re-read the PR; do not use the provisional merge SHA from an open PR.

## Jira hierarchy

When an issue has unfinished children, work the next leaf issue and do not implement the parent directly. Keep the parent In Progress until every child is Done and the parent Definition of Done is satisfied.

Before creating a branch or PR, search for duplicates. Before every mutation, perform a fresh state read.

## Verification baseline

For backend changes run the relevant subset of:

```bash
dotnet restore FinancialAssistant.Backend.sln
dotnet build FinancialAssistant.Backend.sln --no-restore --configuration Release
dotnet test FinancialAssistant.Backend.sln --no-build --configuration Release --logger trx --results-directory TestResults
dotnet format FinancialAssistant.Backend.sln --verify-no-changes --verbosity diagnostic
```

Do not weaken or delete a valid test merely to make CI green.

## Security

Never commit or expose tokens, passwords, API keys, certificates, `.env` files, production configuration, real identities, personal financial data, receipts, raw OCR data, or real LLM prompts/responses. Use synthetic test data and environment-provided credentials.

## Owner Usage Guard

Owner directive, 2026-10-09: the previous 40% pause threshold is revoked on all
development computers. Continue while authorized work and included subscription
allowance remain, until the owner stops work or included usage is exhausted.
Read fresh usage/eligibility at resume, before substantial phases and regularly
during long work. If ordinary included use is unavailable or cannot be verified,
save the checkpoint, preserve edits and release the owned delivery lock safely.
Never redeem credits, enable paid fallback or incur additional spending.
This workflow instruction does not change account billing settings.

## Completion

Keep affected GitHub documentation and Confluence pages synchronized using
`docs/agent/DOCUMENTATION_MAINTENANCE.md`. After each verified Jira leaf closure,
publish the updated `docs/agent/POC_PROGRESS.md` snapshot/history through a guarded
PR and report the percentage-point change and first-user readiness separately.
Do not claim runtime acceptance from task percentage or synthetic CI alone.

A task is complete only after the PR is actually merged, post-merge evidence is recorded, Jira is Done, parent status is evaluated, and the next unfinished leaf-ticket is identified or no work remains.


## Local Windows and PowerShell execution policy

When running in the local Windows project environment, prefer PowerShell 7 (`pwsh`) for repository automation.

### PowerShell-first rules

- Prefer repository-owned PowerShell scripts over ad hoc shell commands.
- Before implementing a workflow manually, check whether an appropriate script already exists under `tools/`.
- Use `pwsh`, not Windows PowerShell 5.1, `cmd.exe`, Git Bash, or WSL, unless the task explicitly requires another shell.
- .NET and repository maintenance commands should normally be launched from PowerShell.
- For repeated or multi-step operations, create or extend a reusable `.ps1` script instead of composing a long one-off command.
- Keep scripts non-interactive so they can run unattended.
- Invoke scripts using this form where practical:

  `pwsh -NoProfile -NonInteractive -File <script-path> <arguments>`

- Scripts must:
  - set `$ErrorActionPreference = "Stop"`;
  - validate required arguments and environment variables before mutation;
  - return a non-zero exit code on failure;
  - use explicit repository-relative or resolved absolute paths;
  - quote paths and arguments safely;
  - avoid printing credentials, tokens, authorization headers, or sensitive financial data;
  - be idempotent where practical;
  - perform fresh state reads before mutations;
  - verify the resulting state after mutations;
  - clean up temporary files in a `finally` block.

### Preferred repository automation

Use or extend repository scripts for:

- local restore, build, test, and format verification;
- delivery-lock acquisition, stale-lock detection, and release;
- branch and repository-state validation;
- project bootstrap and environment validation;
- repeatable code-generation and repository-maintenance operations;
- local development setup and diagnostics.

Direct commands are acceptable for simple read-only inspection, such as:

- `git status`
- `git diff`
- `dotnet --info`

Do not create a new script for a single trivial read-only command.

### Script ownership

- Delivery automation scripts belong under `tools/delivery/`.
- General developer scripts belong under `tools/scripts/`.
- Add tests for scripts that implement critical delivery, security, merge, or credential-handling behavior.
- Update documentation when adding a new operator-facing script.
