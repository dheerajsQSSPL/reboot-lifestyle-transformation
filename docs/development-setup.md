# Developer setup

This guide covers local REBOOT development. Examples use PowerShell from the repository root unless a command changes directory. They use placeholders only; do not paste real credentials into source files, chat, logs, or screenshots.

## Prerequisites

Observed during Day 10 finalization on 2026-12-15:

- .NET SDK **10.0.401**; the root `global.json` configures Microsoft Testing Platform for `dotnet test` but does not pin an SDK version.
- Node.js **20.19.6** and npm **10.8.2**; use Node 20 or a newer compatible LTS release.
- EF Core CLI **10.0.13** was available locally. The repository's EF Core runtime/design packages are **10.0.15**; the tool/runtime version mismatch has produced a warning in past EF commands.
- SQL Server or SQL Server LocalDB for API startup and migrations. Availability and connectivity are environment-specific and were not tested as part of Day 10.
- Git and a supported browser for interactive local use.

The API integration suite uses EF Core InMemory and does not require SQL Server. The frontend is JavaScript/JSX; no TypeScript or frontend test framework is configured.

## SQL Server and local settings

Use a dedicated local development SQL Server instance. For a new local database, create an empty database named `REBOOT` in that instance (for example, execute `CREATE DATABASE [REBOOT];` using your SQL Server tooling). Do not run that statement if the database already exists. Never point these setup commands at a database whose identity you have not verified.

The API project already has a `UserSecretsId`. Set local values from the repository root; replace the angle-bracket placeholders on your machine and never commit the resulting values:

```powershell
dotnet user-secrets set "ConnectionStrings:Reboot" "<local connection string targeting REBOOT>" --project backend/src/REBOOT.Api/REBOOT.Api.csproj
dotnet user-secrets set "Jwt:SigningKey" "<random local signing key of at least 32 bytes>" --project backend/src/REBOOT.Api/REBOOT.Api.csproj
```

Development issuer, audience, and allowed browser origin are supplied by the checked-in Development settings. Do not put connection strings, JWT signing keys, or provider keys in `appsettings*.json` or `.env` files that are committed.

### Configuration reference

| Setting | Local Development | Production / hosted environment |
|---|---|---|
| `ConnectionStrings:Reboot` | .NET User Secrets; target a local SQL Server database named `REBOOT`. | Supply `ConnectionStrings__Reboot` through the host's protected configuration. Verify the target before migrations. |
| `Jwt:Issuer`, `Jwt:Audience` | Checked-in Development settings. | Supply `Jwt__Issuer` and `Jwt__Audience` through protected configuration. |
| `Jwt:SigningKey` | .NET User Secrets; at least 32 bytes. | Supply `Jwt__SigningKey` through the host's secret store. Never expose it to the frontend. |
| `Cors:AllowedOrigins` | Checked-in Development setting allows `https://localhost:5173`. | Configure `Cors__AllowedOrigins__0` (and additional numbered entries if needed) to exact HTTPS frontend origins; the Production allowlist is empty by default. |
| `Llm:Provider`, `Llm:Model`, `Llm:ApiKey` | Optional .NET User Secrets for the OpenAI Responses API. Missing settings leave deterministic fallback guidance available. | Optional protected host settings (`Llm__Provider`, `Llm__Model`, `Llm__ApiKey`). Keep the key on the backend. |
| `VITE_API_BASE_URL` | Set in `frontend/.env`; match the API HTTPS origin (`https://localhost:7212` for the checked-in profile). | Set in the frontend hosting build environment to the deployed API HTTPS origin. It is public configuration, not a secret. |
| `VITE_HTTPS_PFX_PATH`, `REBOOT_LOCAL_HTTPS_PFX_PASSPHRASE` | Local Vite HTTPS development only; use `frontend/.env` and the generated ignored PFX. The passphrase is deliberately not `VITE_`-prefixed. | Not needed for a hosted HTTPS frontend; terminate HTTPS at the hosting platform. |

The root `.env.example` is a placeholder reference, not a configuration file loaded by ASP.NET Core. Vite reads `frontend/.env`; start from `frontend/.env.example`. Backend settings belong in User Secrets locally and protected environment configuration when hosted.

The AI coach is optional. To configure live OpenAI Responses API calls locally, use .NET User Secrets for `Llm:Provider` (`OpenAI`), `Llm:Model` (a supported model name), and `Llm:ApiKey`. Keep the key private. When configuration is absent, the application uses its deterministic guidance; personalized provider processing remains disabled until the user explicitly consents. Automated tests use mocked provider responses and make no paid calls.

## Restore, build, and migrations

From the repository root:

```powershell
dotnet restore backend/REBOOT.sln
dotnet build backend/REBOOT.sln
```

Before applying any migration, verify `ConnectionStrings:Reboot` points to the intended REBOOT database and preserve its existing data. The checked-in migrations are additive; migrations are not run by CI. The EF CLI command is:

```powershell
dotnet ef database update --project backend/src/REBOOT.Infrastructure/REBOOT.Infrastructure.csproj --startup-project backend/src/REBOOT.Api/REBOOT.Api.csproj
```

The current project includes migrations for users, assessments, challenges, daily tracking, and AI coach consent. The consent migration's target database status is not verified in this repository's current evidence. Do not infer that a migration has been applied from its presence in source.

## Start the backend

The HTTPS launch profile listens at `https://localhost:7212`. The cookie authentication flow requires HTTPS. Trust the standard local .NET development certificate:

```powershell
dotnet dev-certs https --trust
dotnet run --project backend/src/REBOOT.Api/REBOOT.Api.csproj --launch-profile https
```

In Development, Swagger UI is at `https://localhost:7212/swagger`; `GET /api/health` only reports process health and does not probe SQL Server.

## Start the frontend

In a second PowerShell terminal from the repository root:

```powershell
Copy-Item frontend/.env.example frontend/.env
Set-Location frontend
$rng = [Security.Cryptography.RandomNumberGenerator]::Create()
$randomBytes = New-Object byte[] 32
$rng.GetBytes($randomBytes)
$httpsPfxPassphrase = [Convert]::ToBase64String($randomBytes)
$rng.Dispose()
dotnet dev-certs https --export-path localhost.pfx --password $httpsPfxPassphrase
if ($LASTEXITCODE -ne 0) { Remove-Variable httpsPfxPassphrase; throw 'Local HTTPS certificate export failed.' }
Add-Content .env "REBOOT_LOCAL_HTTPS_PFX_PASSPHRASE=$httpsPfxPassphrase"
Remove-Variable httpsPfxPassphrase
npm ci
npm run dev
```

The exported PFX and its random passphrase in ignored `.env` are local development material; do not commit them. Vite serves HTTPS at `https://localhost:5173` when the PFX file exists at the configured path. If the path is configured but the file is missing, Vite warns and starts the UI over HTTP instead of crashing. This fallback is for viewing the frontend only: REBOOT login and authenticated API actions require HTTPS and will not work until the certificate is exported. `VITE_API_BASE_URL` must match the API HTTPS origin. Vite exposes only `VITE_`-prefixed values to browser code; keep the certificate passphrase unprefixed.

## Tests and production build

From the repository root:

```powershell
dotnet test backend/REBOOT.sln --verbosity normal
```

The root `global.json` selects Microsoft Testing Platform for `dotnet test`. Confirm the output includes the test execution summary and nonzero executed tests; a successful build alone is not test success. In a restricted local sandbox, the MTP test host has previously exited before discovery with a named-pipe access error and zero tests. The same suite has passed when run with host permissions and through the direct xUnit v3 runner:

```powershell
dotnet build backend/REBOOT.sln
dotnet backend/tests/REBOOT.Tests/bin/Debug/net10.0/REBOOT.Tests.dll -noLogo -reporter default
```

The direct runner is a diagnostic alternative for that local host restriction, not a skipped test suite. GitHub Actions runs the normal complete `dotnet test` command on a hosted runner.

Build the frontend from its directory after `npm ci`:

```powershell
Set-Location frontend
npm run build
```

## Troubleshooting

- **API stops during startup:** check that the local User Secrets contain `ConnectionStrings:Reboot` and JWT issuer, audience, and a signing key of at least 32 bytes. Do not print the values while troubleshooting.
- **Database connection fails:** verify the SQL Server instance is running and the configured catalog is exactly the intended `REBOOT` database. Do not apply migrations to an uncertain target.
- **Migration reports a different EF tool version:** the observed local tool was 10.0.13 while project EF packages are 10.0.15. Treat the warning as a tooling version mismatch; review the target and generated SQL before applying changes.
- **Browser request is blocked:** use the configured HTTPS origins (`https://localhost:5173` for Development) and ensure the API and Vite ports match their environment files/launch profile.
- **Secure cookie is not sent:** open the HTTPS frontend and trust the local development certificate; do not disable Secure cookie settings to make HTTP work.
- **`dotnet test` reports a named-pipe error with zero tests:** this indicates test-host startup did not complete in the restricted environment. Retry on a supported host and confirm the full summary, or use the direct xUnit command above for local diagnosis.
- **Coach returns deterministic guidance:** check server-side provider configuration and the user's consent state. The status endpoint reports configuration presence, not upstream availability.

## CI

The repository workflow at [`.github/workflows/ci.yml`](../.github/workflows/ci.yml) runs backend restore/build/test and a lockfile-based frontend install/build on pushes and pull requests targeting `main`, and supports manual runs. It has read-only repository permissions and does not apply migrations or deploy. GitHub Actions [run #4](https://github.com/dheerajsQSSPL/reboot-lifestyle-transformation/actions/runs/48963920823) completed successfully for commit `1088415` on `main`; both backend and frontend jobs passed. See the [automation lifecycle record](lifecycle/08-automate/README.md).
