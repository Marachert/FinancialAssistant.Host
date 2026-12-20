# Infrastructure

This folder contains the Financial Assistant local platform assets and
repeatable infrastructure bootstrap tooling.

## Assets

- [Native component inventory](windows-native/README.md), package candidates and
  read-only consistency validation; not a release-approved installer manifest.

- [Pulso Linux target](../docs/architecture/current-implementation.md). No
  current stack qualifies as a complete deployment. The
  [Windows WPF decision](../docs/architecture/windows-native-poc.md) is historical.

- [Docker Compose local stack](docker-compose/README.md) for Elasticsearch,
  RabbitMQ, Redis, MinIO, Prometheus, and Grafana.
- [Elasticsearch sample bootstrap](elasticsearch/bootstrap/README.md) for the
  first Identity Service-owned index template and stable aliases.
- [Operational index and dashboard design](../docs/engineering/operational-indices-and-dashboards.md)
  with offline, owner-scoped query examples; no deployed collector or lifecycle policy.
- [Historical Windows-hosted Compose stack](windows-poc/README.md), retained
  for developer compatibility and FIN-42 evidence, not the current POC target.

Infrastructure is shared at the platform level, but data ownership is not.
Each backend service exclusively owns its Elasticsearch namespace, mappings,
indices, aliases, migrations, retention rules, and credentials.
The existing stacks and index bootstrap describe delivered infrastructure assets,
not a universal Elasticsearch-first architecture or production durability.
[Current storage policy](../docs/architecture/storage-policy.md) prefers
service-owned PostgreSQL for durable authoritative state; no migration is
performed or claimed by this documentation update.

Use development-only configuration and synthetic data. Never commit `.env`
files, credentials, production configuration, user identities, receipts, OCR or
LLM content, or financial records.
