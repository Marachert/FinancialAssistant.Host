# Autonomous Delivery Workflow

## Permanent local tracking

[The repository queue](LOCAL_BACKLOG.md) is the only tracker for Pulso.
Read scope, dependencies, ownership and evidence there. Jira is retired;
no login, reconciliation or transition is required.

Owner release-first update, 2026-11-23: Confluence maintenance is deferred until
after release and deployment. Skip unavailable Atlassian connections and timeouts;
record scope, actual delivery/progress and deferred reconciliation in repository
docs rather than waiting on them. Preserve uncertain-write evidence and read the
actual remote state before any later retry. GitHub CI/review/security, one active
PR, financial correctness, protected merge and zero additional spending remain
mandatory.

## State recovery

Every run starts by reading current state. Never infer state from a previous run.

Read:

- current `main` SHA;
- open PRs with `codex/` branches;
- local items in progress and their hierarchy;
- CI for the current PR head;
- inline threads, review submissions, conversation comments, labels, and mergeability;
- local evidence and Pulso readiness.

If multiple active agent PRs or conflicting active local leaves exist, stop and report the conflict.

## State A: open agent PR exists

Do not start another issue.

1. Process all review channels.
2. Fix every valid finding with the smallest correct change.
3. Add regression coverage where practical.
4. Push and wait for CI on the updated head.
5. Reply in the original thread with commit, test, and CI evidence.
6. Resolve only after green CI.
7. Repeat until no actionable comments remain.
8. Run the merge gate from `AGENTS.md`.
9. Merge using the repository-approved method.
10. Re-fetch the PR and verify `merged = true`.
11. Record actual merge commit, merged timestamp, final head, CI, and review state.
12. Record actual local evidence.
13. Close the verified leaf and evaluate its parent.

A `COMMENTED` review is not automatically blocking; inspect its findings. A `CHANGES_REQUESTED` review is blocking until resolved or dismissed by an authorized reviewer.

## State B: no agent PR exists

1. Select the next local leaf by dependency order. Never implement a parent directly.
2. Read description, Definition of Done, dependencies, parent, and children.
3. Search for duplicate branches and PRs.
4. Transition the leaf to In Progress.
5. Create `codex/fin-<number>-<short-description>` from current `main`.
6. Implement only that local scope.
7. Add tests, documentation, edge cases, and ownership notes.
8. Run local verification.
9. Review the diff for secrets, generated output, unrelated changes, and architecture violations.
10. Open a draft PR, record verification evidence and mark ready for review.
11. Continue using State A.

## Idempotency

Documentation is a delivery gate: follow
[repository maintenance](DOCUMENTATION_MAINTENANCE.md). Update affected contracts and publish progress after each verified closure.

Before every mutation, perform a fresh read:

- before branch creation, search branches;
- before PR creation, search PRs;
- before local closure, read current status;
- before evidence insertion, inspect existing evidence;
- before merge, re-fetch head, CI, reviews, threads, comments, labels, and mergeability.

Repeated executions must resume safely and must not duplicate branches, PRs, comments, or evidence.

## Runtime locking

Desktop automation must use a local lock under `.codex-runtime/delivery.lock`.

- create the lock atomically;
- record process/run identifier and timestamp;
- exit without mutation when a fresh lock exists;
- recover only stale locks after confirming no active process owns them;
- release in a `finally` block.

The lock directory is local-only and must be ignored by Git.

## Stable stopping points

A run may stop only at a safe state:

- PR open with external CI/review pending;
- PR updated and waiting for a newly triggered check;
- documented blocker;
- no unfinished local work.

Always report active issue, branch, PR, head, CI state, review state, merge state, and next expected transition.
