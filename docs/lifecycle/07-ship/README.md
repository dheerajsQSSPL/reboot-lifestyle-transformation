# 07 — Ship

**Status:** Pending — no release or deployment has been created.

## 2026-12-15 — Day 10 boundary check

No Azure resources, application deployment, database changes, or migration application were performed as part of documentation and CI finalization. A passing CI run validates build/test automation only; it is not a release or deployment.

## 2026-12-15 — Day 11 pre-deployment audit

Reviewed the checked-in hosting/authentication configuration and public Microsoft service documentation. Recommended a single HTTPS origin for the React build and API to preserve the existing Strict cookie behavior; this requires a future application packaging change. Recorded Static Web Apps, App Service, and Azure SQL free-tier limits, cost controls, and Portal-only checks in the [pre-deployment audit](../../deployment/azure-predeployment-audit.md), [architecture decision](../../deployment/azure-architecture-decision.md), and [cost-control guide](../../deployment/azure-cost-control.md). No Azure CLI, Portal session, resource, subscription setting, production database, migration, or deployment was used or changed. Credit balance/expiry and subscription-specific SKU/offer eligibility remain unverified.

Document the actual release identifier, public project URL or runnable artifact, deployment date, configuration approach (never values), smoke checks and their results, known limitations, and rollback approach. A public source repository alone does not establish that the application is deployed or runnable.

## Release record

| Version / date | URL or artifact | Checks performed | Outcome |
|---|---|---|---|
| | | | |

Do not claim a deployment succeeded until the live target or runnable release has been checked.
