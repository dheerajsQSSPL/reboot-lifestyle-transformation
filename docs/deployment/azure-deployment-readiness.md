# Azure Deployment Readiness Audit

**Reviewed:** 2026-12-15
**Scope:** Repository source/configuration review, Phase 1 same-origin hosting implementation, and local validation. Current Azure resource, database, and identity status below is owner-confirmed and was not independently inspected in Portal or tested against the live application. Azure CLI, deployment credentials, and the production database were not accessed as part of this review.

## Executive summary

The owner confirms an existing Linux App Service named `reboot` (.NET 10, Central India, Free F1) and Azure SQL database `free-sql-db-3070641` on `reboot.database.windows.net`. The database was initially empty; all five EF Core migrations have since been applied via SSMS using Microsoft Entra authentication. The owner also confirms the App Service system-assigned managed identity, its database access, Managed Identity connection-string authentication, and HTTPS Only. These Azure details have not been independently inspected or exercised by the application. Local backend-only publish and a 55-test Release run succeeded. GitHub deployment/OIDC is not configured, and neither backend nor frontend deployment is complete. The application is **not deployment-ready yet**:

1. The API has static-file and non-API SPA fallback routes. Publish includes React assets by default for same-origin hosting; pass `-p:IncludeFrontendAssetsInPublish=false` for a backend-only artifact. `appsettings.Development.json` is excluded from publish while remaining available in local build output.
2. Production Vite builds now use relative `/api` requests; local development still requires its configured API origin.
3. ASP.NET Core startup requires `ConnectionStrings:Reboot` and valid JWT issuer, audience, signing key, and lifetime settings. The owner confirms the App Service connection string is configured to use Managed Identity authentication; secret values were not accessed. Live App Service-to-database connectivity has not been verified.
4. The owner confirmed App Service HTTPS Only is enabled. The production API now relies on that platform redirect, marks the request scheme as HTTPS only behind an explicit production setting, and retains HSTS without processing forwarded headers. Keep HTTPS Only enabled. The actual Azure host has not been smoke-tested.
5. Production `AllowedHosts` now allows only `reboot-dmc8htg0fjdsfkdd.centralindia-01.azurewebsites.net`. GitHub deployment workflow/OIDC is not configured, and live host behavior remains unverified.

The current work corrected the production hostname, excluded development settings from publish, added a backend-only publish switch and hostname configuration test, patched the affected Identity.Core package, generated/reviewed an idempotent migration script, and implemented the HTTPS-only App Service scheme/HSTS behavior described below. No Azure resource/setting or database was modified or accessed.

## Current deployment architecture

- **API:** `backend/src/REBOOT.Api` is an ASP.NET Core Web API targeting `net10.0`. It uses controllers under `/api`, Clean Architecture application/infrastructure dependencies, and EF Core with SQL Server.
- **Frontend:** `frontend` is React + JavaScript + Vite. Its build command is `npm run build`, which generates `frontend/dist`. `BrowserRouter` defines client-side routes including `/dashboard`, `/analytics`, `/coach`, `/assessment`, `/challenge`, and `/tracking`.
- **Hosting now:** `Program.cs` calls `UseDefaultFiles()` and `UseStaticFiles()`, maps controllers, then falls back only for extensionless client routes. The fallback explicitly returns 404 for `/api/*`; requests for missing extension-bearing assets do not receive the SPA document.
- **Packaging:** Same-origin publish remains the default and runs lockfile-based `npm ci` and `npm run build`, then copies `frontend/dist` into `wwwroot`. Use `-p:IncludeFrontendAssetsInPublish=false` to skip both frontend targets for a backend-only package.
- **Frontend API URL:** `frontend/src/services/api.js` uses `VITE_API_BASE_URL` in Vite development mode and a relative URL in production builds, so same-origin deployment does not depend on a localhost or cross-origin build value.
- **Authentication:** Cookie attributes and JWT validation are unchanged. Production `AllowedHosts` is constrained to the supplied App Service host. The origin allowlist still has to be configured in the Azure host settings.
- **CI:** The current CI workflow remains build/test-only and unchanged; it does not create a deployment package or deploy to Azure.
- **Azure boundary:** App Service can run the ASP.NET Core API and static files in one Linux app. SQL Server-compatible persistence remains a separate dependency. The API uses the supplied App Service HTTPS hostname; the report does not assert the site is live or reachable. Frontend and backend deployment are both incomplete.

## Phase 1 implementation status

Implemented in source:

1. `dotnet publish` includes frontend assets by default for same-origin hosting; pass `-p:IncludeFrontendAssetsInPublish=false` for a backend-only package. Development appsettings are excluded from publish.
2. The API serves the default document and static files and provides a `:nonfile` SPA fallback. The fallback refuses `/api/*`, and missing file-like assets are left as 404 responses.
3. Vite development continues to use `VITE_API_BASE_URL`. Production builds use relative API paths.
4. Production `AllowedHosts` is limited to the supplied App Service hostname.
5. Authentication and JWT validation are unchanged. The Secure, HttpOnly, SameSite=Strict cookie attributes remain unchanged. Production HTTPS handling relies on the reported App Service HTTPS Only boundary; Development retains ASP.NET Core HTTPS redirection.

### HTTPS termination and HSTS

Microsoft documents that App Service terminates TLS before forwarding requests to a Linux worker. The worker sees HTTP even when the browser used HTTPS. App Service's HTTPS Only setting redirects public HTTP at the platform boundary. The owner confirmed that this setting is enabled for the target app. [App Service TLS/SSL](https://learn.microsoft.com/en-us/azure/app-service/configure-ssl-bindings) and [App Service security overview](https://learn.microsoft.com/en-us/azure/app-service/overview-security).

Production configuration sets `Hosting:AppServiceEnforcesHttps=true`. Only when `ASPNETCORE_ENVIRONMENT=Production` and this setting is true, the API assigns `Request.Scheme` to `https` before HSTS and other middleware. This is the explicit platform-boundary pattern documented by Microsoft for a proxy that enforces HTTPS for all public requests. No `X-Forwarded-*` header is read, and no peer IP range is trusted or hardcoded. [ASP.NET Core proxy guidance for .NET 10](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0).

Under that setting, ASP.NET Core `UseHttpsRedirection()` is omitted because App Service already redirects external HTTP and the worker cannot see the original scheme. Production HSTS remains enabled; the scheme is set to HTTPS first so HSTS emits its header on responses returned through the HTTPS-only platform edge. `UseHsts()` keeps its standard policy (30-day max-age, no `includeSubDomains` or preload). Development does not use the platform scheme override or HSTS and retains `UseHttpsRedirection()`.

This design depends on the owner-reported platform setting remaining enabled and all public traffic continuing to pass through App Service's HTTPS-only frontend. Do not copy `Hosting:AppServiceEnforcesHttps=true` to a host where HTTPS is not enforced at the edge. Integration tests assert that production returns health successfully with an internal HTTP TestServer request, ignores a client-supplied `X-Forwarded-Proto: http`, emits HSTS, and that Development still redirects HTTP to HTTPS. These tests exercise application behavior, not Azure's network edge. No Azure deployment or live-host smoke test was performed.

The unrestricted `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` setting is not used. Microsoft warns it does not restrict accepted proxies; App Service also has no universal proxy CIDR to hardcode. The application does not enable forwarded-header processing. [ASP.NET Core proxy and security guidance](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0).

## Production settings and secrets

Configure App Service settings in Portal's protected configuration UI. The values below describe names and requirements only; do not place real values in this report or repository.

| Setting | Required? | Purpose / handling |
|---|---:|---|
| `ConnectionStrings__Reboot` | **Required** | Production SQL Server/Azure SQL connection string. The owner confirms the App Service setting uses Managed Identity authentication; its value was not inspected. `AddInfrastructure()` throws during application startup when this setting is empty. |
| `Jwt__Issuer` | **Required** | Production JWT issuer. Must match the issuer used for validation. |
| `Jwt__Audience` | **Required** | Production JWT audience. Must match the audience used for validation. |
| `Jwt__SigningKey` | **Required secret** | Unique production signing key; at least 32 UTF-8 bytes. Never reuse test or development keys. |
| `Jwt__LifetimeMinutes` | Optional with code default | Defaults to 30 minutes; startup validation accepts 5–60 minutes. Configure explicitly only if the intended production lifetime differs. |
| `Cors__AllowedOrigins__0` | **Required by current origin checks** | Exact trusted HTTPS origin. With same-origin hosting, use the app origin (scheme and host, no path). Although browser CORS is not needed for same-origin calls, `AllowedBrowserOrigin` uses this allowlist for auth and protected write/coach requests. Do not use `*`. |
| `AllowedHosts` | Configured in source for this target | Production settings allow only the supplied App Service hostname (hostname only, no scheme/path). Change only when the approved host changes. |
| `ASPNETCORE_ENVIRONMENT` | Recommended | Set to `Production` explicitly; this prevents accidental Development behavior and keeps Swagger/developer exception pages disabled. |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | **Not used** | The app does not parse forwarded headers. For the reported HTTPS-only App Service, production request scheme is set from the explicit platform guarantee. Do not enable this unrestricted shortcut. |
| `VITE_API_BASE_URL` | Development only | Non-secret Vite development API origin. Production builds now ignore this variable and use relative `/api` paths. |
| `Llm__Provider` | Optional | Set to `OpenAI` only when enabling live coach inference. |
| `Llm__Model` | Optional | Provider model identifier; configure only when live inference is approved. |
| `Llm__ApiKey` | Optional secret | OpenAI API credential. Store only in protected backend App Service settings/Key Vault; never expose to Vite or GitHub build logs. |

The repository's `appsettings.Production.json` still has an empty CORS origin list; configure `Cors__AllowedOrigins__0` in App Service because request-Origin validation requires it. `AllowedHosts` is now restricted in source to the supplied hostname. `JwtSettings.LifetimeMinutes` defaults to 30. No other required environment keys were found in the inspected hosting/configuration code. Do not inspect local User Secrets or developer-specific `.env` files for production values.

## Authentication, cookies, HTTPS, and CORS

- Auth endpoints set a `reboot_auth` cookie with `HttpOnly`, `Secure`, `SameSite=Strict`, `Path=/api`, and token expiry. The frontend uses `fetch` with `credentials: 'include'` and does not store JWTs in `localStorage`.
- One public origin for UI and API keeps the existing Strict cookie behavior and avoids credentialed cross-origin CORS. Retain the exact origin allowlist because `AllowedBrowserOrigin` explicitly requires a matching HTTPS Origin (or Referer fallback) on register/login/logout and protected write/coach actions.
- Production CORS currently starts with no origins. Do not enable wildcard origins or broaden credentialed CORS. When frontend and API are served from the same host, browser API calls are same-origin; keep only the origin validation configuration the application requires.
- Production HTTPS handling assumes the owner-reported App Service HTTPS Only setting stays enabled. Verify it in Portal before release and smoke-test the deployed app for HSTS and absence of redirect loops. Do not enable unrestricted forwarded headers. The API does not query or independently verify Azure platform settings.
- Production `AllowedHosts` is restricted to the supplied App Service hostname; update it only if the approved host name changes.
- Deployment and browser tests must confirm cookie creation, cookie return on `/api`, logout deletion attributes, authenticated refreshes on SPA routes, and rejection of untrusted origins. No such test against the Azure hostname was performed here.

## Database and migrations

`AddInfrastructure()` requires `ConnectionStrings:Reboot` before API startup and registers `RebootDbContext` with EF Core SQL Server. It does not test a network connection during registration, and `Program.cs` does not run `Database.Migrate()` or `EnsureCreated()` on startup. The owner confirms the Azure SQL database was initially verified empty and that all five migrations were successfully executed from SSMS using Microsoft Entra authentication. The owner also confirms all five expected migration IDs are present in migration history and all nine expected tables were verified. The migration IDs, in order, are `20261204043909_AddUsers`, `20261209120449_AddLifestyleAssessments`, `20261210044138_AddPersonalizedChallenges`, `20261210052444_AddDailyLifestyleTracking`, and `20261210091644_AddLifestyleCoachConsent`.

The owner confirms the App Service system-assigned managed identity is enabled and database user `[reboot]` has `db_datareader` and `db_datawriter`. Temporary `db_ddladmin` permission was removed after the migrations. The App Service connection string is reported to use Managed Identity authentication. These are owner-confirmed operational results; this review did not connect to the Azure SQL database, independently inspect its schema/history, or verify that the deployed application can connect. No migration script should be reapplied as part of deployment without a new review of the target and migration history.

Previously, an idempotent forward script was generated at `backend/obj/REBOOT-prod-migrations-idempotent.sql` and reviewed without connecting to a database. Its `Up` operations create the REBOOT tables/indexes/constraints and add the three coach-consent columns; the script contains no `DROP`, `DELETE`, `TRUNCATE`, `USE`, cross-database references, or credential assignments. The model snapshot check reported no pending model changes. The EF CLI (10.0.13) was older than the design/runtime package (10.0.15), which produced a tooling-version warning.

Before deployment, verify the configured Managed Identity connection path and least-privilege database access through an application-level health/readiness check after deployment. Do not add automatic destructive database creation or run migrations from app startup/ordinary CI. Verify SQL firewall/network reachability and encrypted transport through the approved deployment process.

Runtime implications:

- **Without a configured connection string:** the API fails during startup.
- **With a syntactically configured but unreachable/invalid database:** host startup may complete, but database-backed endpoints fail when they first query or write.
- **With a reachable but unmigrated database:** startup may complete, but normal data operations fail due to missing schema. The owner reports that this database has been migrated as described above; live application connectivity remains unverified.

`/api/health` currently reports ASP.NET Core registered health checks, but no SQL check is registered. It is process health only; a healthy response does not prove database connectivity or migration state.

## AI coach fallback

AI configuration is optional. `LlmSettings` defaults provider/model/key to empty; `IsConfigured` is false unless provider, model, and key are valid non-placeholder values. Without a key, the OpenAI adapter returns `not_configured` without making a provider request. `LifestyleCoachService` returns deterministic guidance when consent is absent, or when the provider is unconfigured/unavailable/returns invalid output. Personalized context is prepared and passed to the provider only when consent is currently granted and the provider is configured. The API key must stay server-side. Live AI inference, provider connectivity, and billing were not tested.

## GitHub Actions deployment with basic authentication disabled

The existing `.github/workflows/ci.yml` is CI-only: it restores, builds, and tests .NET; installs frontend packages from the lockfile; and builds Vite output. It has no Azure credentials, `id-token: write` permission, deployment step, publish profile, or database migration. It should remain unchanged during this audit.

For a future deployment workflow, prefer **GitHub Actions OpenID Connect (OIDC) with an App Service user-assigned managed identity**. Microsoft documents that App Service Deployment Center can configure GitHub Actions with user-assigned identity OIDC when basic authentication is disabled, and recommends this option for new workflows. Basic-auth workflows/publish profiles do not work when SCM basic authentication is disabled. [Disable App Service basic authentication](https://learn.microsoft.com/en-us/azure/app-service/configure-basic-auth-disable) and [Deploy App Service with GitHub Actions](https://learn.microsoft.com/en-us/azure/app-service/deploy-github-actions).

Recommended future workflow shape:

1. In Portal, configure a user-assigned identity/federated credential for only this GitHub repository and the protected deployment environment/`main` ref. Scope the identity's deployment role to this web app where possible; do not grant subscription-wide Owner or Contributor.
2. Add a separate deployment job/workflow after the existing CI checks pass. Give only that job `id-token: write` and `contents: read`; protect a GitHub `production` environment and restrict deployments to `main`. Do not put a publish profile or long-lived service-principal secret in GitHub.
3. Build .NET Release and the frontend, package the API plus static `wwwroot` output, and deploy the already-published package. Microsoft notes compiled frontend output should be built in Actions and deployed as output rather than relying on remote build automation. [App Service GitHub Actions guidance](https://learn.microsoft.com/en-us/azure/app-service/deploy-github-actions).
4. Keep migrations as a separate manually reviewed operation against the confirmed database; do not run `dotnet ef database update` in the normal deployment job.
5. Verify what the Portal's Deployment Center generates before committing/activating it. OIDC identity setup and deployment are not configured or tested by this audit.

App Service supports deployment via GitHub Actions for Windows and Linux, but the exact combination of this existing F1 Linux app, its current disabled-basic-auth state, generated OIDC identity, and selected deployment method must be tested after Portal configuration. Do not re-enable SCM/FTP basic authentication to make an old publish-profile workflow work.

## Free F1 constraints and known service behavior

Microsoft's published App Service pricing lists F1 as 60 CPU minutes/day, 1 GB memory, and 1 GB storage. Free/Shared tiers run on shared compute, allocate CPU quotas, and cannot scale out. They do not support custom domains; there is no basis to treat F1 as a production SLA or reliable always-on service. See [App Service pricing](https://azure.microsoft.com/en-us/pricing/details/app-service/linux/) and [App Service hosting plans](https://learn.microsoft.com/en-us/azure/app-service/overview-hosting-plans).

The supplied Azure details indicate Linux, .NET 10, Central India, and F1, and Microsoft documents .NET 10 App Service configuration. The existing hostname is Azure's HTTPS hostname, avoiding a custom-domain requirement for the same-origin target. However, the user-supplied runtime/region/plan and basic-auth state were not Portal-verified during this work. F1 quotas, shared compute, no scaling, no custom domain, and limited production resilience make this a demo/validation host, not a production-readiness guarantee. SQL and any OpenAI inference are separate dependencies/costs.

## Remaining blockers before deployment

1. App Service HTTPS Only and TLS 1.2 are owner-confirmed but were not independently inspected in Portal. Smoke-test public HTTP redirection and HSTS on the live hostname, and verify the managed .NET runtime patch level.
2. The database and migration state are owner-confirmed, but live App Service-to-SQL connectivity has not been tested. After deployment, verify the app's system-assigned managed identity can access the database with its current reader/writer permissions.
3. Production CORS has no allowed browser origin in source. Configure the exact allowed origin required by `AllowedBrowserOrigin` before live browser authentication/actions; do not use `*`.
4. NuGet vulnerability metadata warning `NU1900` remains because `api.nuget.org` was unreachable during validation. The directly affected Identity.Core package was updated to the published patched version, but verify the managed App Service .NET runtime patch as well.
5. GitHub deployment workflow/OIDC is not configured. Basic publishing authentication is reported disabled, so use an approved OIDC setup before automating deployment.
6. Backend has not been deployed to App Service. Frontend deployment is also incomplete; no live application smoke test has been performed.
7. F1 remains subject to shared-compute quotas and availability limitations; this phase does not establish production readiness.

## Follow-up deployment plan (approval required)

1. Independently verify the App Service runtime patch, region/plan, HTTPS-only setting, and disabled SCM/FTP basic authentication in Portal. The owner has confirmed the current settings; this review has not inspected them directly. Do not create paid services or change subscription settings.
2. Preserve the owner-confirmed migrated REBOOT database. Do not rerun migrations by default. After deployment, verify the configured Managed Identity connection and reader/writer access without exposing connection values.
3. For backend-only release packaging, publish with `-p:IncludeFrontendAssetsInPublish=false`; do not include frontend build output in this API deployment. Same-origin hosting remains available when frontend inclusion is intentionally enabled.
4. Before deployment, confirm App Service HTTPS Only remains enabled. Keep `Hosting:AppServiceEnforcesHttps=true` only for that HTTPS-only App Service boundary. The app sets the scheme from this explicit platform guarantee and does not process forwarded headers. Production `AllowedHosts` is narrowed in source. Verify public HTTP redirects at App Service and HSTS on HTTPS responses after deployment.
5. Validate production settings (SQL Managed Identity authentication, JWT, exact origin allowlist, host filter, production environment, `Hosting:AppServiceEnforcesHttps`) without printing values. Leave AI settings empty unless separately approved; test deterministic fallback.
6. Configure a least-privilege GitHub OIDC deployment workflow and protected `production` environment. Basic publishing authentication is reported disabled; do not add publish profiles or enable basic authentication.
7. Deploy the backend package only after approval. Frontend hosting/deployment remains a separate incomplete step. Then run a bounded smoke checklist: health response, database connectivity, static assets if same-origin packaging is selected, SPA direct routes if applicable, register/login/logout, Strict/Secure/HttpOnly cookie behavior, protected data ownership, untrusted-origin rejection, and AI deterministic fallback. Do not use real personal health data.
8. Review F1 quota behavior and operational needs. If F1 cannot support the agreed demo traffic/reliability, stop and present the cost implications before any paid scaling; this audit does not authorize paid resources.

## Backend preparation verification

- Read root `AGENTS.md`; verified branch `main` and the exact configured `origin`.
- `dotnet restore backend/REBOOT.sln --verbosity minimal -m:1`: first sandbox attempt failed with NuGet DNS `NU1301`; a network-approved retry succeeded. NuGet vulnerability metadata remained unavailable (`NU1900`).
- `dotnet build backend/REBOOT.sln --configuration Release --no-restore -m:1`: **passed**, 0 errors. Existing xUnit analyzer warnings remain.
- `dotnet vstest backend/tests/REBOOT.Tests/bin/Release/net10.0/REBOOT.Tests.dll`: the latest observed Release run passed, 55 passed, 0 failed, 0 skipped (see HTTPS handling verification below).
- `dotnet publish backend/src/REBOOT.Api/REBOOT.Api.csproj --configuration Release --no-restore -m:1 -p:IncludeFrontendAssetsInPublish=false`: **passed**. The 71-file output had API assemblies, `.deps.json`, `.runtimeconfig.json`, appsettings and `web.config`; it had no `appsettings.Development.json`, `wwwroot`, React assets, environment files, or certificate/private-key files. Local build output still contains development settings.
- `dotnet ef migrations script 0 --idempotent --no-build --project backend/src/REBOOT.Infrastructure/REBOOT.Infrastructure.csproj --startup-project backend/src/REBOOT.Api/REBOOT.Api.csproj --context REBOOT.Infrastructure.Persistence.RebootDbContext --output backend/obj/REBOOT-prod-migrations-idempotent.sql`: **passed** without a database connection. SQL inspection found no destructive forward operations, credential assignments, database switch, or cross-database references. The owner separately confirms applying all five migrations through SSMS; this review did not connect to the database or independently verify that execution.
- `dotnet ef migrations has-pending-model-changes` reported no model changes. EF CLI 10.0.13 emitted a version warning against EF design/runtime 10.0.15.
- GitHub advisory GHSA-47j5-f64q-w7xc identifies 10.0.16 as the patched .NET 10 package release. `Microsoft.Extensions.Identity.Core` resolves to 10.0.16 after the update; the App Service managed runtime patch level was not checked.
- `git diff --check -- backend` passed. A trailing-whitespace check for this report passed. No credentials were added to production configuration or the generated script; external App Service setting values were not accessed.
- This review did not access frontend source, Azure Portal/CLI, production secrets, or the database; it did not execute migrations, deploy, commit, or push. The owner separately reports the database migration and schema verification described above.
- App Service HTTPS Only and TLS 1.2, SQL migration history/table count, Managed Identity configuration, and database grants are owner-confirmed but not independently checked here. Live app-to-database connectivity and live-host behavior remain unverified.

## HTTPS handling implementation verification (2026-12-15)

- `dotnet restore backend/REBOOT.sln --verbosity minimal -m:1`: passed; projects were already up to date. NuGet vulnerability metadata could not be reached (`NU1900`).
- `dotnet build backend/REBOOT.sln --configuration Release --no-restore -m:1`: passed, 0 errors. Existing xUnit cancellation-token analyzer warnings remain.
- `dotnet vstest backend/tests/REBOOT.Tests/bin/Release/net10.0/REBOOT.Tests.dll`: passed, 55 passed, 0 failed, 0 skipped. This includes production HSTS/no app redirect under the configured platform boundary, ignoring a supplied forwarded-proto header, Development HTTP redirection, and existing cookie-attribute coverage.
- `git diff --check`: passed; Git printed line-ending conversion notices only.
- No Azure settings/resources, database, frontend source, migration execution, deployment, commit, or push was accessed/performed for this HTTPS implementation. The owner-reported HTTPS Only setting remains a release prerequisite and was not independently verified in Portal.