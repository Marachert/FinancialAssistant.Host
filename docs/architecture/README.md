# Architecture Documentation

This folder contains system-level architecture records and diagrams for Financial Assistant.

## Scope

Architecture documentation should cover:

* system context and client-to-backend flows;
* service boundaries and data ownership;
* Public API Gateway responsibilities;
* synchronous REST and asynchronous RabbitMQ interactions;
* service-owned PostgreSQL durability targets, Elasticsearch legacy/search contracts, and read-model boundaries;
* OCR, LLM, notification, object-storage, and observability integrations;
* architecture decisions and trade-offs.

## Canonical decisions

- [Historical Windows-native POC and WPF installer](windows-native-poc.md)
- [Native component inventory and package qualification](../../infra/windows-native/README.md)

- [Current implementation and target gaps](current-implementation.md)
- [Storage policy](storage-policy.md)

The normative rules for records that may affect balances, reports, limits,
scores, and recommendations are defined in:

```text
docs/architecture/financial-source-of-truth.md
docs/architecture/financial-core-service-boundaries.md
docs/architecture/financial-core-e2e-flow.md
```

The service-boundary contract assigns owned data, synchronous read rules,
asynchronous event direction, failure ownership, and forbidden coupling across
Profile, Category, Transaction Intake, Income, Expense, and Financial Summary.

The cross-service observability contract is defined in:

```text
docs/architecture/backend-observability-strategy.md
```

It assigns privacy-safe log, metric, trace, health, dashboard, alert, retention,
exporter, and runbook obligations to every backend component without changing
financial source-of-truth ownership.

Service documentation and implementation must link to and preserve that
contract.

## Rules

Architecture documents must distinguish business capabilities from technical utility components.

They must make clear that:

* backend deterministic logic is authoritative for financial data and calculations;
* LLM and OCR outputs are probabilistic inputs, not financial truth;
* each service owns its storage and business events;
* the gateway is a technical perimeter, not a domain service;
* analytics and reporting models are separate from transactional ownership.

Implementation details that belong to a single service should live near that service or in engineering documentation and be linked from architecture records when relevant.
