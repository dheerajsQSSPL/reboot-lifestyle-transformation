# 03 — Build

## 2026-12-10 — Day 10 documentation and CI

Added a developer setup guide, updated root README and architecture/API documentation, and created `.github/workflows/ci.yml`. The workflow has independent Ubuntu backend and frontend jobs, read-only contents permission, checkout/setup actions pinned to stable major versions, and no secret-dependent step, migration, or deployment. Local verification and the GitHub run status will be recorded in [04 — Test](../04-test/README.md) and [08 — Automate](../08-automate/README.md).

## 2026-12-10 — Day 9 verified corrections

Fixed the coach daily-suggestions route so personalized generation requires an allowed browser Origin, aligned coach limiter rejections to HTTP 429, and isolated integration-test Data Protection keys in memory. Added regression coverage for the origin guard, rate limit, and ephemeral test setup, and passed the current cancellation token through coach test I/O. No product feature, dependency, or schema change was introduced. Findings and exact verification are in the [Day 9 quality review](../05-review/day-09-quality-review.md).

## 2026-12-10 — Day 8 AI lifestyle coach

Implemented consent-gated coach flow in Clean Architecture: Application-owned context/provider/consent contracts, deterministic coach orchestration and safety handling; Infrastructure OpenAI Responses adapter and user-row consent repository; authenticated/rate-limited API; React coach page with disclosure, consent, chat, suggestions and progress explanation. Added an additive migration for consent metadata, OpenAI placeholder configuration, AI privacy/safety/ADR/API/setup documentation, and integration/provider tests. Context is topic-filtered, derived from current-user records, bounded to 7/30 UTC-day summaries, and excludes account identifiers. Conversation messages are not retained. The migration was generated but not applied because the configured database target was not verified.

**Status:** Implemented and build/test validated; database migration is generated but unapplied, and live inference/browser testing were not performed.

## 2026-12-10 — Day 7 dashboard and analytics

Implemented the application analytics DTOs and calculation service, a user/date-filtered EF repository, authenticated dashboard and overview endpoints, and responsive React dashboard/analytics pages. The dashboard uses the existing challenge progress contract; daily tracking remains independent. Periods are inclusive UTC calendar ranges, capped at 30 days; absent values remain null. No migration, package, or charting dependency was added. See [API formulas and query policy](../../api/README.md).

**Status:** In progress — Day 3 authentication, Day 4 assessment, and the Day 5 challenge vertical slice are implemented; deployment and later journeys remain pending.

## 2026-12-02 — Day 2 backend foundation

- Added `backend/REBOOT.sln` and five .NET 10 projects using the requested names.
- Enforced project references: Application → Domain; Infrastructure → Application + Domain; API → Application + Infrastructure; integration tests → API + Infrastructure.
- Added controller-based API composition, Development Swagger UI, health checks, Problem Details/exception handling, and environment-specific CORS configuration.
- Added `GET /api/health`, an empty EF Core `RebootDbContext`, and SQL Server provider DI registration. No entities or migrations were introduced.
- Added three integration checks for health, Swagger route discovery, and SQL Server provider registration without opening a database connection.
- Updated setup, API, and architecture documentation. Recorded [ADR 0002](../../architecture/decisions/0002-backend-foundation.md).

## Verification observed

- `dotnet restore backend/REBOOT.sln --verbosity minimal` — succeeded.
- `dotnet build backend/REBOOT.sln --no-restore --verbosity minimal` — succeeded, 0 warnings and 0 errors.
- `dotnet test backend/REBOOT.sln --no-build --no-restore --verbosity normal` — 3 passed, 0 failed, 0 skipped.
- Restore/build/test required an unsandboxed run because the sandbox's MSBuild SDK resolver failed before project evaluation. The package restore and all commands succeeded outside the sandbox.
- SQL Server connectivity was not tested; the integration tests verify provider registration only.

## 2026-12-04 — Day 3 authentication and frontend foundation

- Added the `User` entity, uppercase email normalization, EF configuration, unique email index, and `AddUsers` migration.
- Added application-owned user repository/password hasher/token issuer interfaces and authentication orchestration. Infrastructure uses ASP.NET Core Identity password hashing and signed JWTs; API exposes register, login, logout, and protected `/me` routes.
- Configured issuer, audience, signing-key, and lifetime checks; JWT secret is held in local User Secrets. Auth token is sent only as a Secure, HttpOnly, SameSite=Strict cookie.
- Added React/JSX, Vite, Tailwind, React Router, native-fetch service, in-memory auth profile state, login/registration pages, protected responsive dashboard, and logout.
- Vite and API use HTTPS in local development so the Secure Strict cookie works. CORS remains limited to configured frontend origins.
- Added six authentication HTTP integration tests; preserved the three original foundation tests.
- Updated setup/API/architecture docs and added [ADR 0003](../../architecture/decisions/0003-authentication-and-token-storage.md).

## Day 3 verification observed

See [04 — Test](../04-test/README.md) for exact build, test, migration, database-schema, and frontend build results. The source changes remain uncommitted for review.

## 2026-12-09 — Day 4 lifestyle assessment

- Added a fixed `LifestyleAssessment` domain entity, Application request/response contracts and allowlist/range validation, a repository boundary, SQL Server mapping, and authenticated assessment endpoints.
- Added an additive `AddLifestyleAssessments` migration with one-to-one user ownership, a foreign key, and a unique `UserId` index. Goal codes are stored as a JSON array on the row.
- Added source-origin checks to authenticated assessment writes and applied the existing credentialed CORS policy only to cookie-authenticated endpoints.
- Added a six-section React wizard with loading/error states, input validation, back/next navigation, duplicate-submit prevention, retake/update support, and a descriptive baseline summary.
- Added authorization, invalid-input, duplicate, update, unknown-property, and cross-user integration coverage. Updated README, API/architecture docs, ADR 0004, and Day 4 lifecycle evidence.
- No diagnosis, clinical score, free-text health narrative, diet prescription, or exercise prescription was added.

## 2026-12-10 — Day 5 personalized challenge

- Added challenge aggregate types and rules for exactly 30 sequential dates, four fixed phases, task completion/undo, future-task protection, and completion only after the end date and all tasks complete.
- Added Application DTOs, service, repository boundary, and deterministic task templates. The generator balances five lifestyle categories and rotates selected-goal prompts, with small variations from saved answers and phase-specific wording. No LLM or health score is used.
- Added authenticated challenge endpoints, owner-scoped SQL persistence, a filtered unique active challenge index, React introduction/dashboard/day overview, task controls, and integration/domain coverage.
- Added and applied additive migration `20261210044138_AddPersonalizedChallenges` to the verified REBOOT database. Updated setup/API/architecture/ADR/lifecycle documentation.
- Date policy is UTC. Past tasks allow catch-up; future tasks cannot be changed. See [ADR 0005](../../architecture/decisions/0005-challenge-engine.md) for thresholds and limitations.

## 2026-12-10 — Day 6 daily lifestyle tracking

- Added Domain tracking entities and a fixed habit catalog; Application contracts, validation, service, and repository boundary; Infrastructure EF mappings/repository; and authenticated tracking controller routes.
- Added additive migration `20261210052444_AddDailyLifestyleTracking` for `DailyTrackings`, `ActivityEntries`, and `DailyHabitEntries`, with owner/child foreign keys, range/code constraints, one user/date unique index, and one daily habit/code unique index.
- Added React `/tracking` page with UTC date display, partial measurement forms, activity add/remove, habit toggle, category summary, and bounded history inspection. Dashboard and challenge navigation link to tracking.
- Kept tracking independent of challenge completion. Application requests never include a user ID; controller derives it from the JWT subject.
- Documented UTC boundaries, measurements/units, validation, privacy, limitations, and schema decisions in [ADR 0006](../../architecture/decisions/0006-daily-lifestyle-tracking.md), README, and API/architecture references.

See [Day 6 verification](../04-test/README.md#2026-12-10--day-6-daily-lifestyle-tracking-validation) for observed build, test, SQL, and frontend results.

Exact build, test, frontend, migration and SQL smoke outcomes are in [04 — Test](../04-test/README.md).
