# ADR 0002: .NET backend foundation

- **Status:** Accepted and implemented
- **Date:** 2026-12-02

## Context

The Day 2 task authorizes a .NET 10 backend foundation but excludes authentication, lifestyle features, migrations, and speculative domain entities. The API must be demonstrable without assuming SQL Server credentials or availability.

## Decision

- Create `backend/REBOOT.sln` with `REBOOT.Api`, `REBOOT.Application`, `REBOOT.Domain`, `REBOOT.Infrastructure`, and `REBOOT.Tests` projects, all targeting `net10.0`.
- Keep dependencies inward: Application → Domain; Infrastructure → Application + Domain; API → Application + Infrastructure. Tests reference API and Infrastructure for HTTP and persistence-registration checks.
- Use EF Core 10's SQL Server provider and register an empty `RebootDbContext` from Infrastructure. Require `ConnectionStrings:Reboot`, use a non-secret placeholder only in Development settings, and require production secrets through the environment/host.
- Keep the first health endpoint process-only so it can work without SQL Server. Do not add entities, migrations, authentication, or feature behavior until separately approved.
- Configure Swagger UI only in Development; configure CORS through per-environment origin allowlists.
- Use xUnit v3 with Microsoft Testing Platform, selected through root `global.json` for the .NET 10 SDK.

## Consequences

- The API and its tests can start without opening a SQL Server connection; this does not demonstrate database connectivity.
- Production startup requires `ConnectionStrings:Reboot` to be supplied securely. Production CORS remains closed until an allowed frontend origin is configured.
- The domain and application projects establish dependency boundaries without creating unsupported product concepts.
- Package versions are pinned in project files: EF Core SQL Server 10.0.15, Swashbuckle.AspNetCore 11.0.1, ASP.NET Core MVC Testing 10.0.15, xUnit v3 4.0.2, xUnit Visual Studio runner 4.0.1, and Microsoft.NET.Test.Sdk 18.12.0.

## Alternatives considered

- Put `DbContext` or SQL Server setup in the API: rejected because provider and persistence concerns belong in Infrastructure.
- Add a generic repository: rejected because no concrete use case requires it.
- Add sample lifestyle entities or database migrations: rejected because the approved product requirements do not yet define persistence entities.
- Use a database-backed health check: rejected for this foundation because the task does not assume a SQL Server instance or credentials.
