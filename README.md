# REBOOT

REBOOT is a planned 30-day lifestyle transformation platform focused on sustainable habits in digital wellbeing, nutrition awareness, physical fitness, sleep, mental wellbeing, and metabolic health awareness. It is being developed individually for the Build with Codex One-Month Challenge.

## Current status

The Day 2 backend foundation is implemented under `backend/`: four .NET 10 projects, SQL Server EF Core registration, a development Swagger UI, a health endpoint, and xUnit integration smoke tests. Lifestyle features, authentication, entities, migrations, frontend, CI, and deployment are not implemented. Database connectivity has not been verified.

The project is time-boxed, so prioritize one working, safe, demonstrable user journey and essential quality checks over optional features.

## Planned stack

React, JavaScript/JSX, Vite, Tailwind CSS; ASP.NET Core Web API on .NET 10 and C#; Clean Architecture in a modular monolith; SQL Server and EF Core; JWT authentication; one configurable LLM behind an abstraction; xUnit and ASP.NET Core integration tests; GitHub Actions; hosted frontend/backend with secure database configuration.

## Backend setup

Prerequisites: .NET 10 SDK. A SQL Server instance is not needed for the health endpoint or integration smoke tests; no database connection is made by those checks.

From the repository root:

```powershell
dotnet restore backend/REBOOT.sln
dotnet build backend/REBOOT.sln
dotnet test backend/REBOOT.sln
```

The root `global.json` selects Microsoft Testing Platform for `dotnet test` with the .NET 10 SDK. For local database work, replace the development placeholder through user-secrets (the value stays outside the repository):

```powershell
dotnet user-secrets set "ConnectionStrings:Reboot" "<your SQL Server connection string>" --project backend/src/REBOOT.Api/REBOOT.Api.csproj
```

Run the API with `dotnet run --project backend/src/REBOOT.Api/REBOOT.Api.csproj`. In Development, Swagger UI is at `/swagger` and the health endpoint is `GET /api/health`. The health endpoint reports API process health only; it does not check SQL Server. Swagger UI is disabled outside Development.

For production, provide `ConnectionStrings__Reboot` and the allowed frontend origin(s) using the hosting provider's secure configuration. `appsettings.Production.json` has an empty CORS allowlist by default. Never put actual credentials in committed settings or `.env.example`.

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
