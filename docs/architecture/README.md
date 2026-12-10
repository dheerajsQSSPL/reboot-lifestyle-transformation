# Architecture

REBOOT is a Clean Architecture modular monolith. Backend projects live under `backend/`; the React/Vite client lives under `frontend/` and calls the API through configured origins.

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

- **Domain** owns the `User` entity and email normalization.
- **Domain** owns the `User` and `LifestyleAssessment` entities.
- **Domain** also owns the challenge aggregate, challenge days/tasks, phases, completion transitions, and aggregate invariants.
- **Domain** owns the `DailyTracking` record, activity entries, the fixed habit catalog, and validation invariants for daily logging.
- **Application** owns authentication, assessment, challenge, and daily tracking use cases; boundary validation; DTOs; and persistence/security interfaces. Challenge templates and deterministic assessment-to-task rules live here, without LLM dependencies.
- **Application** also owns dashboard and bounded analytics response models/calculations plus AI coach orchestration, consent/context/provider contracts, safety checks, and deterministic fallbacks.
- **Infrastructure** implements EF Core persistence for users, assessments, challenges, and daily tracking, ASP.NET Core Identity password hashing, and signed JWT issuance and validation.
- **Infrastructure** implements owner/date-filtered analytics queries, coach-consent persistence, and the sole OpenAI Responses API adapter over `HttpClient`.
- **API** owns HTTP validation and mapping, cookie behavior, authentication/authorization middleware, CORS, request-origin checks, and startup composition.
- **Frontend** owns React routes, the six-step assessment state, summary rendering, API calls, and authenticated UI state. It never reads or stores the JWT itself.
- **Tests** run HTTP integration coverage against the API and EF Core in-memory persistence; they do not connect to SQL Server.

Dependencies point inward: Domain references no other REBOOT layer; Application points to Domain; Infrastructure implements application boundaries; API is the composition root.

## Runtime communication

```mermaid
flowchart LR
    Browser[React + Vite] -->|HTTPS JSON; HttpOnly cookie| Api[ASP.NET Core API]
    Api --> App[Application use cases and DTOs]
    App --> Domain[Domain rules and entities]
    Api --> Infra[Infrastructure adapters]
    Infra --> Db[(SQL Server via EF Core)]
    Infra -->|Coach requests only, after explicit consent| OpenAI[OpenAI Responses API]
```

The API derives the owner from the validated JWT subject and passes it into the Application workflow; clients do not submit an owner ID. Challenge task completion and daily lifestyle tracking are separate workflows. Dashboard progress reuses the challenge response rules, while analytics query saved tracking and habit records over bounded UTC calendar ranges. Consent is stored on the user's existing row; chat history is not stored. Provider credentials remain in backend configuration and never reach the browser.

## Optional AI coach

The coach is an optional Application use case. `LifestyleCoachService` orchestrates consent, message classification, bounded context preparation, provider calls, response checks, and deterministic fallback. `ICoachContextPreparer`, `ICoachConsentRepository`, and `ICoachProvider` are Application-owned boundaries. Infrastructure implements consent persistence and one typed OpenAI Responses API client. API owns authenticated routes, origin checks, input bounds and the fixed-window request limiter. React calls the API and never receives provider configuration.

Consent columns are mapped on `User`; no personal chat transcript table exists. Queries reuse existing assessment, challenge, and analytics services, which scope reads by JWT-derived user ID. Context is summarized and topic-filtered before provider submission. See [ADR 0007](decisions/0007-ai-coach-privacy-and-provider.md) and [AI safety notes](../ai-safety.md).

## Authentication and persistence

Email addresses are trimmed and normalized to uppercase before storage and lookup. SQL Server has a unique index on normalized `Users.Email`. Passwords are hashed by ASP.NET Core Identity's `PasswordHasher<User>`. The JWT includes subject, email, name, and token ID claims. Signature, issuer, audience, and lifetime are validated. Missing or weak signing configuration fails during service registration.

The API places its short-lived JWT in an HttpOnly, Secure, SameSite=Strict cookie scoped to `/api`. Credentialed CORS is limited to `Cors:AllowedOrigins`; Development lists the HTTPS Vite origin and Production starts with no origins. A cookie prevents JavaScript from directly reading the bearer token, but XSS can still perform actions as the signed-in user. See [ADR 0003](decisions/0003-authentication-and-token-storage.md).

`RebootDbContext` uses EF Core 10 with SQL Server and migrations in Infrastructure. The authentication integration tests replace it with a unique in-memory database per API fixture.

## Lifestyle assessment

Each account has one `LifestyleAssessment` row with a required foreign key to `Users` and a unique `UserId` index. GET and update operations filter exclusively by the current JWT subject. Initial create conflicts if a baseline exists; retaking updates that row and timestamps rather than creating history. The fixed answer set and numeric bounds are validated in Application; selected fixed goal codes are serialized as a JSON array in the row. The summary displays reported answers without a score or clinical interpretation. See [ADR 0004](decisions/0004-lifestyle-assessment.md) and [API answer definitions](../api/README.md).

## Personalized challenge

`Challenge` owns exactly 30 `ChallengeDay` values; each day owns two `ChallengeTask` instances generated from reusable deterministic templates. SQL Server persists `Challenges`, `ChallengeDays`, and `ChallengeTasks` with cascading owner/aggregate foreign keys, unique day numbers and task sort order, a partial unique active-challenge-per-user index, and date/number/order constraints. Application reads always include the JWT user ID filter. Start uses the saved assessment, fixed category rotation and selected-goal rotation; no LLM or clinical scoring is involved. Dates use the UTC calendar date and `EndDate = StartDate + 29 days`. A day is complete when all its tasks are complete; overall percentage uses task counts. See [ADR 0005](decisions/0005-challenge-engine.md).

## Daily tracking

`DailyTracking` is an optional user-owned UTC date record, unique by `(UserId, TrackingDate)`. Nullable measurement columns support partial logging; separate `ActivityEntry` and `DailyHabitEntry` children support multiple activities and one entry per predefined habit/day. Tracking has a user FK but intentionally no challenge-day FK, so it works without an active challenge and cannot update `ChallengeTask` completion. SQL Server range/code constraints complement Application and Domain validation. Updates to today's measurements are partial; historical dates can be reviewed, and activity/habit entries can be changed on any non-future tracking date. Dates use `DateOnly` and UTC calendar boundaries; user-specific time zones are a future enhancement. See [ADR 0006](decisions/0006-daily-lifestyle-tracking.md).

## Dashboard and analytics

The authenticated dashboard endpoint composes assessment presence, the latest challenge response, today's task information, recent activity, and a seven-UTC-day tracking summary. It does not create a second challenge completion rule. Analytics supports bounded `7d`, `30d`, and latest-challenge periods. Infrastructure filters by authenticated user and inclusive date range and projects only measurements plus the activity/habit fields needed for aggregation. Missing values remain absent/null and are excluded from averages; no-record days are not converted to zero or failure. Measures are descriptive lifestyle summaries, not clinical scores. See the [API formulas and period rules](../api/README.md).

## Configuration

- Local database connection: .NET User Secrets (`ConnectionStrings:Reboot`).
- Local JWT signing key: .NET User Secrets (`Jwt:SigningKey`); issuer and audience are non-secret Development settings.
- Production connection and JWT values: protected hosting configuration/environment variables, including `ConnectionStrings__Reboot`, `Jwt__Issuer`, `Jwt__Audience`, and `Jwt__SigningKey`.
- Frontend API URL: `VITE_API_BASE_URL` in a local ignored `.env` file or hosting environment.

See [root setup](../../README.md) for exact commands.

## Decisions

- [ADR 0001: initial constraints](decisions/0001-initial-constraints.md)
- [ADR 0002: backend foundation](decisions/0002-backend-foundation.md)
- [ADR 0003: authentication and token storage](decisions/0003-authentication-and-token-storage.md)
- [ADR 0004: lifestyle assessment storage and retakes](decisions/0004-lifestyle-assessment.md)
- [ADR 0005: deterministic personalized challenge engine](decisions/0005-challenge-engine.md)
- [ADR 0006: daily lifestyle tracking](decisions/0006-daily-lifestyle-tracking.md)
