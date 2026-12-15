# 04 — Test

## 2026-12-15 — Day 10 documentation and CI finalization

Documentation and evidence were refreshed without changing application behavior or the CI workflow. Final local validation used the repository's .NET 10 SDK and the committed frontend lockfile.

| Check | Observed result |
|---|---|
| `dotnet restore backend/REBOOT.sln` | Passed; projects up to date. NuGet reported the existing NU1902 advisory for `Microsoft.Extensions.Identity.Core` 10.0.0. |
| `dotnet build backend/REBOOT.sln --configuration Release --no-restore` | Passed; 0 errors, 2 NU1902 advisory warnings. |
| `dotnet test backend/REBOOT.sln --configuration Release --no-build --no-restore --verbosity normal` | Passed; 45 total, 45 passed, 0 failed, 0 skipped. |
| Node/npm version | Node.js 20.19.6 and npm 10.8.2. |
| `npm ci` in `frontend/` | Passed; installed 83 packages from the lockfile, audited 90 packages, and reported 0 npm vulnerabilities. |
| `npm run build` in `frontend/` | Passed; Vite 7.3.8 transformed 56 modules and emitted production assets. |
| GitHub Actions | Run #4 succeeded on `main` for commit `1088415`; both backend and frontend jobs passed. [Run](https://github.com/dheerajsQSSPL/reboot-lifestyle-transformation/actions/runs/48963920823). |
| `git diff --check` | Passed after the final documentation edits. |

Repository hygiene review found only placeholder configuration templates tracked; local `.env` files, PFX certificates, build output, and dependency folders are excluded by `.gitignore`. No database, migration, browser, live AI inference, or deployment check was performed in this documentation pass. The unresolved NuGet advisory remains a release limitation and was not changed here.

## 2026-12-12 — CI integration-test JWT configuration

The supplied Actions failure showed API startup reaching `AddInfrastructure()` without a valid effective JWT configuration. Local Development User Secrets could hide this because they are unavailable on GitHub-hosted runners. The factories previously added JWT values through app-configuration callbacks, which did not reliably win in the minimal-host `WebApplicationFactory` startup path. The shared test helper now writes explicit test-only values into the WebHostBuilder's in-memory settings before API startup. `ApiFactory` (and its authentication/health fixtures), the Swagger Development fixture, and `CoachApiFactory` all use it. The test-only issuer/audience, a fixed non-production key longer than 32 bytes, and a 30-minute lifetime are asserted from resolved `JwtSettings`. Authentication tests no longer post-configure JWT options, so they exercise the application's normal validation setup. Production JWT validation and configuration requirements are unchanged.

The CI workflow already restores, builds Release, and runs the full test suite in that order; no workflow changes or secrets were needed. No database connection or migration was used for this fix.

| Check | Observed result |
|---|---|
| `dotnet restore backend/REBOOT.sln` | Passed with host process access; all projects up to date. Two NU1902 warnings identify the existing `Microsoft.Extensions.Identity.Core` 10.0.0 advisory. The restricted attempt exited during solution project enumeration with no actionable MSBuild error. |
| `dotnet build backend/REBOOT.sln --configuration Release --no-restore` | Passed; 0 errors, 2 NU1902 warnings for the existing Identity.Core advisory. |
| Focused `HealthEndpointTests` run | Passed; 4 total, 4 passed, 0 failed, 0 skipped. |
| `dotnet test backend/REBOOT.sln --configuration Release --no-build --no-restore --verbosity normal` | Passed with host process access; 45 total, 45 passed, 0 failed, 0 skipped. |
| `npm run build` in `frontend/` | Passed; Vite 7.3.8 transformed 56 modules and emitted production assets. |
| GitHub Actions run #4 | Passed on `main` for commit `1088415eb3a28379a5d7cad9771da737773a3642`; backend restore/build/tests and frontend install/build jobs both completed successfully. [Run](https://github.com/dheerajsQSSPL/reboot-lifestyle-transformation/actions/runs/48963920823). |

The first full run after switching test hosts to `Testing` exposed that app-configuration callback values were not reaching the minimal host and that this environment also lacks the Development SQL placeholder. The shared helper was changed to the WebHostBuilder's in-memory settings mechanism; the focused and complete reruns above then passed. No real connection string or signing credential was added. The hosted run above independently confirms that the CI fix passed on GitHub Actions.

## 2026-12-10 — CI JWT test-host configuration

The project-owner-provided GitHub Actions log showed 35 API tests failing during `WebApplicationFactory` startup because the test JWT configuration was rejected. The shared API test factory and the coach API factory supplied a test signing key, issuer, and audience but left `Jwt:LifetimeMinutes` dependent on environment configuration. Both factories now supply a test-only 30-minute lifetime explicitly; production JWT validation is unchanged.

| Check | Observed result |
|---|---|
| `dotnet build backend/REBOOT.sln --configuration Release --no-restore --verbosity minimal -m:1` | Passed; 0 errors. Two NU1902 advisory warnings for `Microsoft.Extensions.Identity.Core` 10.0.0. |
| `dotnet test backend/REBOOT.sln --configuration Release --no-build --no-restore --verbosity normal` | Passed with host permissions; 45 total, 45 passed, 0 failed, 0 skipped. |
| `dotnet backend/tests/REBOOT.Tests/bin/Release/net10.0/REBOOT.Tests.dll` | Passed with the direct xUnit v3 runner; 45 total, 45 passed, 0 failed, 0 skipped. |
| Restricted `dotnet test ... --verbosity minimal` attempt | Did not execute tests; Microsoft Testing Platform exited before discovery with a named-pipe `UnauthorizedAccessException` (0 tests). |
| GitHub Actions rerun | At the time of this 2026-12-10 record, no hosted rerun had been observed. Later run #4 passed for commit `1088415`; see the 2026-12-12 record above. |

The test factories now declare all JWT fields needed to start independently of developer secrets or other environment-specific configuration. No production secrets or database settings are used by the tests.

## 2026-12-10 — Day 10 documentation and CI validation

| Check | Observed result |
|---|---|
| `dotnet restore backend/REBOOT.sln --verbosity minimal` | Passed with host permissions; all projects up to date. One existing NU1902 moderate advisory warning was reported. The restricted attempt exited before diagnostics. |
| `dotnet build backend/REBOOT.sln --configuration Release --no-restore --verbosity minimal` | Passed; 0 errors, 1 NU1902 advisory warning for `Microsoft.Extensions.Identity.Core` 10.0.0. |
| `dotnet test backend/REBOOT.sln --configuration Release --no-build --no-restore --verbosity normal` | Passed; 45 total, 45 passed, 0 failed, 0 skipped. The summary was present in command output. |
| `npm ci --no-audit --no-fund` in `frontend/` | Passed with host permissions; installed 83 packages from the lockfile. The restricted process first ended with an npm internal exit-handler error. |
| `npm run build` in `frontend/` | Passed; Vite 7.3.8 transformed 56 modules and emitted production assets. |
| `.github/workflows/ci.yml` | Structural syntax check passed for the workflow's YAML subset (61 lines), using a Python standard-library check. No dedicated YAML parser or `actionlint` was installed, so GitHub schema validation is not claimed. |
| `git diff --check` | Passed after documentation updates. |
| GitHub Actions execution | Not observed; the workflow is configured, but no hosted run result is claimed. |

These local results validate the commands selected for CI on this Windows host. The sandbox-specific named-pipe failure from Day 9 is documented above; the Day 10 Release test suite executed successfully with host permissions. No SQL Server, migration, live AI provider, browser, or deployment check was performed.

## 2026-12-10 — Day 9 full-suite validation

The final Day 9 backend build passed with 0 errors and one NU1902 advisory warning. The host-permission `dotnet test` run and direct xUnit v3 invocation each passed 45/45 tests. The sandboxed `dotnet test` attempt exited before discovery with a named-pipe `UnauthorizedAccessException` and ran zero tests. The frontend Vite production build passed. `npm audit --offline` reported no advisories from its local cache; live NuGet vulnerability metadata was unavailable because NuGet DNS/network access failed. See the [quality review](../05-review/day-09-quality-review.md) for commands, scope, and limitations.

## 2026-12-10 — Day 8 AI lifestyle coach validation

Planned checks: backend solution build; direct xUnit suite including consent/context, anonymous access, withdrawal, provider mock success/error/timeout and safe fallback; frontend production build; `git diff --check`. No paid provider calls are part of tests. Database migration is not applied unless the configured target can be verified as REBOOT. Record the final observed outcomes below after the validation run.

### Day 8 observed validation

- `dotnet build backend/REBOOT.sln --no-restore --verbosity minimal` outside the sandbox — passed, 0 errors. Build reports existing NuGet advisory `NU1902` for `Microsoft.Extensions.Identity.Core` 10.0.0 and xUnit `xUnit1051` analyzer warnings in the coach tests.
- `dotnet test backend/REBOOT.sln --no-build --no-restore --verbosity minimal` — passed, 42/42.
- `dotnet backend/tests/REBOOT.Tests/bin/Debug/net10.0/REBOOT.Tests.dll -noLogo -reporter default` — passed, 42/42.
- `npm run build` in `frontend/` — passed (Vite production build).
- `git diff --check` — passed; Git reported only expected LF-to-CRLF working-copy notices.
- Sandboxed MSBuild restore exited 1 before diagnostics; the successful backend build/test runs were authorized outside the sandbox and used only this repository.
- No live AI inference, SQL Server connection/migration application, browser test, or database inspection occurred.

## 2026-12-10 — Day 7 dashboard and analytics validation

| Check | Observed result | Notes |
|---|---|---|
| `dotnet build backend/REBOOT.sln --no-restore --verbosity minimal -m:1` | Passed; 0 warnings, 0 errors | Includes new API, repository, and integration tests. |
| `dotnet test backend/REBOOT.sln --no-build --no-restore --verbosity minimal -m:1` | Failed before discovery; exit 5, zero tests | The configured Microsoft Testing Platform integration did not start xUnit. |
| `dotnet backend/tests/REBOOT.Tests/bin/Debug/net10.0/REBOOT.Tests.dll -noLogo -reporter default` | Passed; 30 total, 30 passed, 0 failed/skipped | Direct xUnit v3 runner. Data Protection emitted access-denied diagnostics; assertions passed. |
| `npm run build` in `frontend/` | Passed | Vite production build. |
| Frontend automated tests | Not run | No frontend test runner is configured. |
| Browser/accessibility review | Not performed | Build only; no browser behavior is claimed. |

**Status:** In progress — authentication and Day 4 assessment checks pass; production, full authenticated browser, and accessibility validation remain pending.

Record actual test commands, environment, result, date, and unresolved failures. Never record a planned command as a passing result.

## Test record

| Date | Command / scope | Result | Evidence or follow-up |
|---|---|---|---|
| 2026-12-02 | `dotnet restore backend/REBOOT.sln --verbosity minimal` | Succeeded | Packages restored; no SQL Server connection attempted |
| 2026-12-02 | `dotnet build backend/REBOOT.sln --no-restore --verbosity minimal` | Succeeded, 0 warnings, 0 errors | All five projects target .NET 10 |
| 2026-12-02 | `dotnet test backend/REBOOT.sln --no-build --no-restore --verbosity normal` | 3 passed, 0 failed, 0 skipped | Health response, Swagger route, SQL Server provider registration; no database connection |
| 2026-12-04 | `dotnet restore backend/REBOOT.sln --verbosity minimal` | Succeeded | Packages restored outside the sandbox after its MSBuild SDK resolver exited without diagnostics |
| 2026-12-04 | `dotnet build backend/REBOOT.sln --no-restore --verbosity minimal` | Succeeded, 0 warnings, 0 errors | All backend projects built |
| 2026-12-04 | `dotnet test backend/REBOOT.sln --no-build --no-restore --verbosity minimal` | Passed: 9 total, 9 succeeded, 0 failed, 0 skipped | Final run includes registration, duplicate/invalid registration, login success/failure, hash non-plaintext, cookie-authenticated `/me`, anonymous 401, and logout; authentication tests use EF in-memory database |
| 2026-12-04 | `dotnet ef migrations add AddUsers ...` | Succeeded | EF tool 10.0.13 emitted a warning against runtime 10.0.15; migration source generated |
| 2026-12-04 | `dotnet ef database update --no-build ...` | Succeeded | Configured target name was checked as `REBOOT` immediately before update; no drop/recreate command was run |
| 2026-12-04 | SQL schema query against configured database | Succeeded | Verified `Users` columns: Id, FullName, Email, PasswordHash, CreatedAt, IsActive; `IX_Users_Email` reports unique |
| 2026-12-04 | `npm install --no-audit --no-fund` in `frontend/` | Succeeded | Added 83 packages; package lock recorded |
| 2026-12-04 | `npm run build` in `frontend/` | Succeeded | Vite 7.3.8 transformed 45 modules and produced `frontend/dist` |
| 2026-12-09 | `dotnet build backend/REBOOT.sln --no-restore --verbosity minimal` | Succeeded, 0 warnings, 0 errors | Final authentication verification; all five backend projects built |
| 2026-12-09 | `dotnet test backend/REBOOT.sln --no-build --no-restore --verbosity minimal` | Passed: 11 total, 11 succeeded, 0 failed, 0 skipped | Includes CORS credential-scope and untrusted-Origin checks. Sandbox execution was blocked by its named-pipe restriction; the same command passed with host permissions. |
| 2026-12-09 | `npm run build` in `frontend/` | Succeeded | Vite 7.3.8 transformed 45 modules and emitted production assets |
| 2026-12-09 | SQL Server auth smoke against configured `REBOOT` database | Succeeded; disposable account removed and absence verified | Registration persisted one user with a non-plaintext password hash; login, authenticated `/me`, anonymous 401, logout cookie expiry, and post-logout 401 verified. No existing user was deleted. |
| 2026-12-09 | Chrome frontend smoke at `http://localhost:5173` | Partial pass | Registration and login pages loaded; `/dashboard` redirected to `/login`. Browser login/logout was not tested because the local HTTPS developer certificate could not be trusted. |
| 2026-12-09 | `dotnet build backend/REBOOT.sln --no-restore --verbosity minimal` | Succeeded, 0 warnings, 0 errors | Final Day 4 build after adding assessment controller and integration coverage |
| 2026-12-09 | `dotnet test backend/REBOOT.sln --no-build --no-restore --verbosity minimal` | Passed: 18 total, 18 succeeded, 0 failed, 0 skipped | Includes valid/missing/out-of-range/unknown assessment answers, multiple goals, duplicate create, update, anonymous access, untrusted Origin, two-user isolation, existing auth and health coverage |
| 2026-12-09 | `npm run build` in `frontend/` | Succeeded | Vite 7.3.8 transformed 49 modules and emitted production assets |
| 2026-12-09 | `dotnet ef database update AddLifestyleAssessments ...` | Succeeded | Applied migration `20261209120449_AddLifestyleAssessments` only to configured `REBOOT` database after target, baseline row count, and additive migration were checked. EF tools 10.0.13 warned that runtime is 10.0.15. |
| 2026-12-09 | SQL schema verification on configured `REBOOT` database | Succeeded | Confirmed 24 columns, applied migration record, FK to `Users`, unique `UserId` index, and unchanged zero user rows after migration |
| 2026-12-09 | SQL-backed assessment API smoke | Succeeded; disposable account removed | Register `201`, login `200`, anonymous `/me` `401`, authenticated `/me` `200`, create `201`, read `200`, duplicate `409`, update `200`, logout `204`, post-logout `/me` `401`. SQL confirmed user/assessment persistence, JSON goals, and a non-plaintext-sized hash; cleanup by exact generated ID/email/name left zero rows. |
| 2026-12-09 | Chrome at `http://localhost:5173/assessment` | Partial pass | Protected assessment route redirected to `/login` without an authenticated browser session. The authenticated questionnaire/summary flow was not browser-tested because the local HTTPS Secure-cookie certificate setup was unavailable; no warning was bypassed. |
| 2026-12-09 | `git diff --check` | Passed | No whitespace errors; Git reported line-ending conversion warnings for existing modified files |

The sandbox blocks the .NET solution build/test runner's SDK resolver and named-pipe use, so final backend checks ran with host permissions. Migration and live SQL smoke used only the configured integrated-auth `REBOOT` database. The disposable smoke user was deleted by its exact generated ID/email/name; final verification found no user or assessment rows. The live API smoke used the HTTP launch profile and explicitly replayed the Secure cookie; it verifies API/database behavior but not browser Secure-cookie transport. Chrome confirmed the protected assessment route redirects to login without a session. The authenticated questionnaire has no real-browser visual or assistive-technology audit. No production deployment was performed.

## 2026-12-10 — Day 5 challenge validation

| Check | Observed result | Notes |
|---|---|---|
| `dotnet build backend/REBOOT.sln --no-restore --verbosity minimal -m:1` | Passed, 0 warnings and 0 errors | All five backend projects built after migration generation |
| `dotnet test backend/REBOOT.sln --no-build --no-restore --verbosity minimal -m:1` | Runner integration failed before discovery (exit 5, zero tests) | xUnit v3 named-pipe connection was denied by the execution sandbox; host-permission retry also returned zero tests |
| Direct runner `dotnet backend/tests/REBOOT.Tests/bin/Debug/net10.0/REBOOT.Tests.dll -noLogo -reporter default` | Passed: 22 total, 22 passed, 0 failed, 0 skipped | Includes challenge and existing auth/assessment/health coverage. Test-host Data Protection emitted access-denied diagnostics, but all test cases passed. |
| `npm run build` in `frontend/` | Passed | Vite 7.3.8 transformed 51 modules and produced production assets |
| EF migration `20261210044138_AddPersonalizedChallenges` | Passed | Applied only to configured REBOOT; EF tool 10.0.13 warned runtime is 10.0.15 |
| SQL schema verification | Passed | Confirmed DB `REBOOT`, 3 challenge tables, 3 foreign keys, 3 expected indexes and applied migration; existing user/assessment counts were zero |
| SQL-backed API smoke | Passed; disposable account cleaned | Anonymous read 401; registration 201; login 200; assessment 201; start 201; current/today 200; task complete/undo 200. SQL confirmed Identity-format password hash, 1 challenge, 30 days and 60 tasks. The single uniquely identified test account was removed; remaining match count was zero. |
| Browser smoke | Not performed | Frontend build was checked; no interactive browser verification is claimed. |
| `git diff --cached --check` | Passed, no whitespace errors | Ran after staging the combined Day 3–5 changes; Git emitted only line-ending conversion warnings during `git add`. |

The smoke began with zero Users and LifestyleAssessments. It removed only its uniquely identified disposable user; cascaded assessment/challenge data belonged to that account. No credentials, token, cookie, or hash were recorded in evidence.

## 2026-12-10 — Day 6 daily lifestyle tracking validation

| Check | Observed result | Notes |
|---|---|---|
| `dotnet build backend/REBOOT.sln --no-restore --verbosity minimal -m:1` | Passed, 0 warnings and 0 errors | All five backend projects built after the tracking repository/test fixes. |
| `dotnet test backend/REBOOT.sln --no-build --no-restore --verbosity minimal -m:1` | Failed before test discovery (exit 5; zero tests) | The configured Microsoft Testing Platform runner integration did not start xUnit in this environment. |
| `dotnet backend/tests/REBOOT.Tests/bin/Debug/net10.0/REBOOT.Tests.dll -noLogo -reporter default` | Passed: 27 total, 27 passed, 0 failed, 0 skipped | Direct xUnit v3 runner used; test-host Data Protection emitted access-denied diagnostics, unrelated to test assertions. |
| `npm run build` in `frontend/` | Passed | Vite 7.3.8 transformed 53 modules and produced production assets. |
| EF migration `20261210052444_AddDailyLifestyleTracking` | Applied successfully to configured `REBOOT` | Additive table/FK/index/check-constraint statements executed; migration history query lists it as applied. EF tool 10.0.13 warned runtime is 10.0.15. |
| SQL schema verification | Passed | Confirmed all three tracking tables, required foreign keys, unique indexes, and migration history on `REBOOT`. |
| SQL-backed API smoke | Passed; disposable account removed | Registration `201`, login `200`, anonymous tracking `401`, measurement/activity/habit write and readback, `/api/auth/me` `200`, logout `204` with expired cookie, post-logout anonymous `401`. SQL confirmed one matching account with a non-empty stored password hash; exactly that synthetic account and its dependent tracking data were deleted and absence checked. Secure cookie was manually replayed by the HTTP test client. |
| Browser smoke | Not performed | Production bundle was built; no interactive browser behavior or Secure-cookie transport is claimed. |
| `git diff --check` | Passed | No whitespace errors; Git reported only expected LF-to-CRLF working-copy notices. |

The API smoke initially hit a local socket restriction when the API and HTTP client ran in separate sandbox contexts. Running the temporary API and client together with the approved REBOOT SQL operation succeeded. HTTPS developer certificate was unavailable, so this verifies API/database behavior only; it does not verify browser cookie behavior. No CakeStudio or other database was accessed.
