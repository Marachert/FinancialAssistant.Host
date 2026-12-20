# Documentation

Developer, architecture, security, API, event, and delivery documentation workspace for Financial Assistant.

## Start here

- [Pulso: mobile PWA and product decisions](product/README.md)
- [Linux target and current implementation](architecture/current-implementation.md)
- [Native component inventory and qualification gaps](../infra/windows-native/README.md)

- [POC readiness and closure statistics](agent/POC_PROGRESS.md)
- [Pulso local queue and archived Windows backlog](agent/LOCAL_BACKLOG.md)
- [Local delivery evidence](agent/LOCAL_DELIVERY_EVIDENCE.json)
- [POC QA strategy and test scope](engineering/poc-qa-strategy.md)
- [MVP end-to-end user scenarios](engineering/mvp-e2e-scenarios.md)
- [Historical Windows-native decision](architecture/windows-native-poc.md)
- [Service-owned storage policy](architecture/storage-policy.md)
- [Native identity persistence and verification](engineering/identity-native-persistence.md)
- [Native profile and category persistence](engineering/profile-category-native-persistence.md)
- [Native financial persistence ownership and prerequisites](engineering/native-financial-persistence-scope.md)
- [Native Income and Expense persistence](engineering/financial-records-native-persistence.md)
- [Native Summary and Analytics projection persistence](engineering/native-projection-persistence.md)
- [Native Score and Recommendation/Notification persistence](engineering/native-insights-persistence.md)
- [Native append-only Audit persistence](engineering/native-audit-persistence.md)
- [Native lifecycle delivery work and qualification](engineering/native-lifecycle-delivery.md)
- [Native persistence qualification matrix and owner crosswalk](engineering/native-persistence-qualification.md)
- [Native Intake draft and confirmation-intent persistence](engineering/intake-native-persistence.md)
- [Native protected receipt files, health cache and local diagnostics](engineering/windows-native-adapters.md)
- [Native protected configuration and service-bound secret references](engineering/windows-native-protected-configuration.md)
- [Native Receipt, OCR and AI workflow persistence](engineering/receipt-ai-native-persistence.md)
- [Confluence/GitHub maintenance map](agent/DOCUMENTATION_MAINTENANCE.md)
- [September 2026 documentation audit](reviews/documentation-audit-20260910.md)

New contributors should begin with:

```text
docs/delivery/developer-onboarding.md
docs/delivery/local-developer-smoke-test.md
```

Repository entry point:

```text
README.md
```

Contributor and CI details:

```text
docs/engineering/contributing.md
docs/engineering/ci.md
```

Archived Windows deployment and recovery design:

[WPF installer architecture, operator flow and Jira map](architecture/windows-native-poc.md).
The following files retain the superseded Compose implementation and its history:

```text
docs/delivery/windows-server-poc-deployment.md
infra/windows-poc/README.md
```

Platform storage conventions:

```text
docs/engineering/elasticsearch-index-naming.md
```

Platform messaging conventions:

```text
docs/events/rabbitmq-topology.md
docs/events/event-contract-versioning.md
```

Canonical financial calculation policy:

```text
docs/architecture/financial-source-of-truth.md
```

Financial core ownership and interaction boundaries:

```text
docs/architecture/financial-core-service-boundaries.md
```

Financial core end-to-end API and event flow:

```text
docs/architecture/financial-core-e2e-flow.md
```

Financial summary projection baseline:

```text
docs/engineering/financial-summary-read-model.md
```

Analytics dashboard projection and API:

```text
docs/engineering/analytics-dashboard-read-model.md
docs/engineering/analytics-rebuild-backfill.md
docs/api/analytics-dashboard-v1.md
docs/api/analytics-category-breakdown-v1.md
```

Deterministic financial score and history API:

```text
docs/engineering/financial-score-v1.md
docs/api/financial-score-v1.md
```

Recommendations and notification preparation:

```text
docs/engineering/recommendations-notifications-v1.md
docs/api/recommendations-notifications-v1.md
```

Insights validation and release readiness:

```text
docs/engineering/insights-validation-test-plan.md
docs/engineering/insights-release-readiness-checklist.md
```

Privacy-safe monitoring admin API:

```text
docs/architecture/backend-observability-strategy.md
docs/engineering/structured-logging-and-correlation.md
docs/engineering/service-health-and-readiness.md
docs/engineering/operational-indices-and-dashboards.md
docs/api/monitoring-admin-v1.md
```

Privacy-safe append-only audit API and event contract:

```text
docs/engineering/audit-trail-model-and-events.md
docs/api/audit-admin-v1.md
backend/services/audit/README.md
```

Role-controlled internal MCP Server:

```text
docs/api/mcp-server-v1.md
docs/engineering/mcp-operational-diagnostics.md
docs/engineering/failed-job-support-workflow.md
docs/engineering/alerting-and-incident-priorities.md
docs/engineering/observability-admin-test-plan.md
docs/engineering/operational-release-readiness.md
backend/services/mcp/README.md
```

Executable backend release test gate:

```text
docs/engineering/backend-release-test-suite.md
tests/FinancialAssistant.Release.Tests/README.md
```

Mobile PoC experience and UI kit:

```text
docs/product/mobile-poc-ux.md
docs/product/mobile-ui-kit.md
docs/engineering/mobile-smoke-regression-test-plan.md
docs/delivery/mobile-store-release-tracks.md
docs/legal/privacy-policy.md
```

Financial core validation coverage:

```text
docs/engineering/financial-core-validation-test-plan.md
```

## Canonical folders

```text
docs/product/       Product behavior, user flows, and client design contracts
docs/architecture/  System context, service boundaries, ownership, and architecture decisions
docs/api/           Client-facing REST contracts and service integration APIs
docs/events/        RabbitMQ event contracts and asynchronous delivery rules
docs/security/      Security, privacy, abuse protection, and operational safety
docs/delivery/      Onboarding, sequencing, release readiness, and verification evidence
docs/engineering/   Detailed implementation, CI, and contributor guides
docs/reviews/       Review records and acceptance evidence
```

## Documentation rules

- Link the relevant local work item when practical.
- Keep service-owned implementation details near the service or under engineering documentation.
- Distinguish synchronous REST flows from asynchronous RabbitMQ flows.
- Keep backend deterministic logic authoritative for financial data and calculations.
- Treat OCR and LLM output as probabilistic input that requires backend validation.
- Update commands and repository paths in the same pull request as the implementation change.
- Confluence is deferred until after release and deployment.
- Verify actual merge SHA/time and exact-head CI before recording delivery as complete; update scenario evidence after verified closure.
- Use synthetic examples only; do not publish secrets, tokens, real user data, financial records, receipt content, OCR text, or LLM prompts/responses.
