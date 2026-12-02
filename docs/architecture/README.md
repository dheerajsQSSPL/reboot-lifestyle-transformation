# Architecture

REBOOT is a Clean Architecture modular monolith. Backend projects live under `backend/`; the current implementation is deliberately a foundation only. The project rules are in the root [AGENTS.md](../../AGENTS.md).

## Projects and dependency direction

```mermaid
flowchart LR
    Application[REBOOT.Application] --> Domain[REBOOT.Domain]
    Infrastructure[REBOOT.Infrastructure] --> Application
    Infrastructure --> Domain
    Api[REBOOT.Api] --> Application
    Api --> Infrastructure
    Tests[REBOOT.Tests] --> Api
    Tests --> Infrastructure
```

Arrows point from the project that references another project toward its dependency.

- **Domain** is framework-independent and owns entities and business rules when the approved product scope defines them. It currently contains no speculative entities.
- **Application** references Domain and is the future home of use cases, DTOs, and application interfaces. It currently has no feature behavior.
- **Infrastructure** references Application and Domain. It owns EF Core, SQL Server provider configuration, `RebootDbContext`, and the `AddInfrastructure` composition extension.
- **API** references Application and Infrastructure. It owns controller routing, middleware, Swagger, CORS, health checks, configuration, and startup composition.
- **Tests** references the API for HTTP integration tests and Infrastructure for persistence-registration verification. It does not use a real database.

Dependencies point inward: Domain references no other REBOOT layer; Application points to Domain; Infrastructure implements outward-facing persistence concerns while referencing inner layers; API is the composition root. No project references Domain in the outward direction, and no generic repository abstraction or circular reference is present.

## Persistence and environment configuration

`RebootDbContext` is registered in Infrastructure with the EF Core 10 SQL Server provider. There are no entity sets, mappings, or migrations until product requirements approve a domain model. The API requires `ConnectionStrings:Reboot`; Development contains an unmistakable placeholder, while production must receive a secret through host configuration. The tests confirm provider selection but do not open a database connection. CORS permits the Vite development origin in Development and has no production origin until explicitly configured.

## API foundation

`GET /api/health` reports process health and does not include a SQL Server check. Swagger/OpenAPI and Swagger UI are available in Development. Authentication and lifestyle endpoints are not implemented.

## Decisions

See [`decisions/`](decisions/), including [ADR 0002: backend foundation](decisions/0002-backend-foundation.md).
