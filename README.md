# REBOOT

REBOOT is a planned 30-day lifestyle transformation platform focused on sustainable habits in digital wellbeing, nutrition awareness, physical fitness, sleep, mental wellbeing, and metabolic health awareness. It is being developed individually for the Build with Codex One-Month Challenge.

## Current status

The Day 8 vertical slice includes email/password authentication, a SQL Server-backed lifestyle assessment, personalized 30-day challenges, UTC daily lifestyle tracking, a data-backed dashboard with bounded lifestyle analytics, and an optional consent-based AI lifestyle coach. Refresh tokens, CI, and deployment remain planned.

The project is time-boxed, so prioritize one working, safe, demonstrable user journey and essential quality checks over optional features.

## Planned stack

React, JavaScript/JSX, Vite, Tailwind CSS; ASP.NET Core Web API on .NET 10 and C#; Clean Architecture in a modular monolith; SQL Server and EF Core; JWT authentication; one configurable LLM behind an abstraction; xUnit and ASP.NET Core integration tests; GitHub Actions; hosted frontend/backend with secure database configuration.

## Backend setup

Prerequisites: .NET 10 SDK and the configured SQL Server instance for local migration/application use. API integration tests use an in-memory database and do not connect to SQL Server.

From the repository root:

```powershell
dotnet restore backend/REBOOT.sln
dotnet build backend/REBOOT.sln
dotnet test backend/REBOOT.sln
```

If the configured Microsoft Testing Platform integration exits before xUnit discovery (previously observed as exit code 5 with zero tests in this environment), use the project's direct xUnit v3 runner after a build: `dotnet backend/tests/REBOOT.Tests/bin/Debug/net10.0/REBOOT.Tests.dll -noLogo -reporter default`.

The root `global.json` selects Microsoft Testing Platform for `dotnet test` with the .NET 10 SDK. Configure local values through .NET User Secrets; never put actual values in source control. The configured database name must be `REBOOT` before applying a migration.

```powershell
dotnet user-secrets set "ConnectionStrings:Reboot" "<your SQL Server connection string targeting REBOOT>" --project backend/src/REBOOT.Api/REBOOT.Api.csproj
dotnet user-secrets set "Jwt:SigningKey" "<random secret of at least 32 bytes>" --project backend/src/REBOOT.Api/REBOOT.Api.csproj
```

The Development issuer and audience are in `appsettings.Development.json`; production must also set `Jwt__Issuer` and `Jwt__Audience`. Configure frontend origins with `Cors__AllowedOrigins__0`. The signing key must be at least 32 bytes; the API fails startup if JWT configuration is missing or too short.

Apply migrations only after confirming `ConnectionStrings:Reboot` targets the existing `REBOOT` database. Preserve existing database contents; do not drop or recreate the database:

```powershell
dotnet ef database update --project backend/src/REBOOT.Infrastructure/REBOOT.Infrastructure.csproj --startup-project backend/src/REBOOT.Api/REBOOT.Api.csproj
```

Run the API over HTTPS (the authentication cookie is Secure):

```powershell
dotnet dev-certs https --trust
dotnet dev-certs https --export-path frontend/localhost.pfx --format PFX --no-password
dotnet run --project backend/src/REBOOT.Api/REBOOT.Api.csproj --launch-profile https
```

In Development, Swagger UI is at `/swagger` and the health endpoint is `GET /api/health`. The health endpoint reports API process health only; it does not check SQL Server. Swagger UI is disabled outside Development.

## Frontend setup

Prerequisites: Node.js 20 or later and npm. In another terminal:

```powershell
cd frontend
Copy-Item .env.example .env
npm install
npm run dev
```

Run the certificate export command from the backend setup before starting Vite. The PFX is a local development certificate and is ignored by Git. Vite reads its path from `VITE_HTTPS_PFX_PATH`. `VITE_API_BASE_URL` points to the API HTTPS origin and defaults in `.env.example` to the local HTTPS profile. Keep the URL aligned with the API launch profile. The API allows only configured CORS origins; Development allows `https://localhost:5173`.

The browser receives the JWT only as an HttpOnly, Secure, SameSite=Strict cookie. The React app uses `fetch` with credentials and stores only the safe user profile in memory. It does not store tokens in `localStorage`. This limits direct token access from JavaScript; XSS can still perform authenticated actions. See [ADR 0003](docs/architecture/decisions/0003-authentication-and-token-storage.md).

## Authentication API

- `POST /api/auth/register` — validates full name, email, and a 12–128 character password; returns `201` and safe user fields. Duplicate normalized email returns `409`.
- `POST /api/auth/login` — returns `200` with safe user fields and the authentication cookie; invalid credentials receive a generic `401`.
- `GET /api/auth/me` — requires the authentication cookie and returns safe user fields; anonymous, invalid, expired, or inactive sessions receive `401`.
- `POST /api/auth/logout` — expires the authentication cookie.

Password hashes are stored but never returned. Authentication expires after 30 minutes; refresh tokens are not included in this MVP.

## Lifestyle assessment

Authenticated users can complete a six-section baseline questionnaire at `/assessment`, review their saved answers at `/assessment/summary`, and update the same baseline when retaking it. The server gets the owner from the signed-in JWT; the request cannot choose a user ID. The API returns `404` until a baseline exists and `409` for a second initial submission.

The baseline records self-reported sleep, activity, meal routines, recreational screen use, general stress reflections, and selected goals. Numeric inputs are bounded and fixed-choice answers are validated on the server. Water and food answers are estimates, not targets or prescriptions. The summary is descriptive and does not calculate a health score or diagnose a condition. See [assessment API and answer definitions](docs/api/README.md).

## Personalized 30-day challenge

After saving an assessment, start a challenge at `/challenge`. It creates exactly 30 UTC-dated days with two beginner-friendly tasks per day, personalized through deterministic rules and selected goals. The four phases are Awareness (days 1–7), Reset (8–14), Strengthen (15–21), and Sustain (22–30). The challenge page shows progress and all days; users can complete or undo tasks for today and missed days. Future tasks are locked. A day is complete when all its tasks are complete, and overall progress is completed tasks divided by all tasks. A challenge completes after its end date only when all tasks are complete. See the [API guide](docs/api/README.md) and [ADR 0005](docs/architecture/decisions/0005-challenge-engine.md) for rules and limitations.

For production, provide `ConnectionStrings__Reboot`, `Jwt__Issuer`, `Jwt__Audience`, `Jwt__SigningKey`, and the allowed frontend origin(s) using the hosting provider's secure configuration. `appsettings.Production.json` has an empty CORS allowlist by default. Never put actual credentials in committed settings or `.env.example`.

## Daily lifestyle tracking

Authenticated users can log partial daily records at `/tracking`, whether or not they have an active challenge. Sleep duration/quality, meal count, fruit/vegetable inclusion, approximate water cups, recreational screen minutes, optional social-media minutes, bedtime screen-free status, multiple activity entries, and a fixed set of REBOOT habits are supported. Tracking does not mark challenge tasks complete. Dates follow the challenge's UTC calendar; water is an estimate in cups, not a prescribed target. Inputs are bounded and self-reported; the module does not diagnose or provide medical advice. See [tracking API and validation](docs/api/README.md) and [ADR 0006](docs/architecture/decisions/0006-daily-lifestyle-tracking.md).

## Dashboard and lifestyle analytics

After login, `/dashboard` summarizes the authenticated user's challenge progress, today's tasks, recent tracking and completions, and seven-day sleep, activity, nutrition logging, screen-time, and habit metrics. `/analytics` supports the last 7 UTC days, last 30 UTC days, and the latest challenge's 30-day UTC duration. `GET /api/dashboard/summary` and `GET /api/analytics/overview?period=7d|30d|challenge` return DTOs calculated from the signed-in user's saved records; the client does not send an owner ID. Ranges are bounded to at most 30 calendar days. See [analytics API and calculation rules](docs/api/README.md).

Analytics averages include only dates with the corresponding recorded value. Activity totals include saved activity entries; absent activity is not counted as zero. Nutrition logging consistency means the percent of dates in the selected calendar range with at least one nutrition field recorded; it is not an adequacy score. Habit completion is completed saved entries divided by all saved habit entries. Empty dates remain unrecorded, and screen time means recreational screen use only. The analytics are descriptive wellness summaries, not clinical assessments.

## Documentation

- [Contributor and Codex instructions](AGENTS.md)
- [Lifecycle records](docs/lifecycle/)
- [Architecture decisions](docs/architecture/)
- [Research references](docs/research/)
- [API documentation](docs/api/)
- [Codex evidence pack](docs/evidence/)

## Health and privacy

REBOOT is intended for wellness education and habit support, not diagnosis or medical treatment. AI-generated content or estimates must be clearly identified. Do not submit private health information, customer data, credentials, or confidential employer code to this repository.

## License

This project is licensed under the MIT License; see [LICENSE](LICENSE).

## AI lifestyle coach

`/coach` provides optional general wellness guidance, daily suggestions, and a progress explanation. The sole provider integration is OpenAI's Responses API. Configure `Llm__Provider=OpenAI`, `Llm__Model`, and `Llm__ApiKey` through secure environment configuration or .NET User Secrets; the API key stays server-side. With missing/placeholder configuration, the coach remains available with deterministic application guidance. `GET /api/coach/status` reports provider configuration, not a live health probe.

Personalized external processing is off until the user explicitly enables it on the coach page. The consent screen describes the assessment fields, selected goals, active challenge summary, and bounded recent tracking aggregates that may be sent. The API records consent timestamp and policy version on the user row. Withdrawal prevents subsequent external context sharing. Chat text and responses are not persisted; the in-page conversation is cleared when the page is left. Without consent or provider availability, deterministic guidance is labeled as such. Medical and crisis requests are intercepted with supportive direction to qualified or immediate human support. See [AI coach API](docs/api/README.md), [ADR 0007](docs/architecture/decisions/0007-ai-coach-privacy-and-provider.md), and [AI safety notes](docs/ai-safety.md).

An additive migration adds consent fields to `Users`; apply it only after confirming the configured connection targets the existing REBOOT database.
