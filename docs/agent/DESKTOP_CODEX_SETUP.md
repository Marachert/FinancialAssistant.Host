# Desktop Codex Setup

## Purpose

Use the [Pulso queue](LOCAL_BACKLOG.md) and the repository merge gate.

## One-time operator setup

1. Use a dedicated clone for autonomous delivery.
2. Trust the repository in Desktop Codex so project-scoped configuration is loaded.
3. Authenticate GitHub CLI:

```bash
gh auth login
gh auth status
```

4. Verify included usage and repository identity. Jira is retired; no Atlassian login is required. Keep credentials out of files and logs.
5. Validate repository checks:

```bash
dotnet restore FinancialAssistant.Backend.sln
dotnet build FinancialAssistant.Backend.sln --no-restore --configuration Release
dotnet test FinancialAssistant.Backend.sln --no-build --configuration Release
dotnet format FinancialAssistant.Backend.sln --verify-no-changes
```

## Starting prompt

Use:

```text
Use $financial-assistant-delivery.

Execute one restart-safe Financial Assistant delivery iteration.
Resume an existing codex/ pull request before selecting new local work.
Process all review channels, fix valid findings, add regression tests, wait for CI on the current head, and resolve threads only after green CI.
Merge only when every gate in AGENTS.md passes, then verify the actual merged state, record local evidence, close eligible items and resume the next local leaf.
```

## Automation schedule

Start with supervised manual runs. Create recurring automation only when the
owner explicitly requests it; this setup document does not create or authorize
a schedule. Prefer persisted restart-safe state to assumptions from old chats.

Every run must acquire `.codex-runtime/delivery.lock`. A run finding a fresh lock exits without changes.

On pause, save a privacy-safe checkpoint and release only the run's own lock.
Never discard pre-existing local edits. An interrupted external write requires
a fresh state read before retrying.

## Documentation And Financial Boundary

Read [documentation maintenance](DOCUMENTATION_MAINTENANCE.md) and
[POC progress](POC_PROGRESS.md) before continuation. Confluence is deferred.
Record actual merge/CI evidence and update statistics after
every closure.

Do not enable auto-reload, buy/redeem credits, choose API-billed fallbacks or
activate paid providers/builds/deployments without separate owner approval.
These are project authorization limits, not an account-level billing switch or
a guarantee about remaining subscription usage.

Environment-variable presence does not prove authentication or resource access.
Validate the read without printing secrets. A Confluence MCP widget/sandbox
rendering error can occur independently of the underlying API; distinguish it
from an HTTP authentication error before requesting token replacement.

## Required GitHub protections

- PR required for `main`;
- required Backend CI checks;
- branch protection cannot be bypassed by the agent;
- direct push to `main` disabled;
- force-push disabled;
- repository-approved merge strategy configured;
- optional automatic Codex review enabled for `codex/` PRs.

## Operational expectations

The agent may merge only after current-head CI is green, all actionable feedback is processed, unresolved blocking reviews are absent, labels allow merge, evidence is current, and local key, branch and PR ownership match.

The agent stops and reports a blocker for permission failures, security/privacy decisions, destructive migrations, production-data risk, contradictory ownership, repeated unrelated CI infrastructure failure, or an explicit reviewer request not to merge.
