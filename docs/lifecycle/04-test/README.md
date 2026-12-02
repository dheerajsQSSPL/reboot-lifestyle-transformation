# 04 — Test

**Status:** In progress — backend foundation smoke tests exist; feature and authorization coverage is pending implementation.

Record actual test commands, environment, result, date, and unresolved failures. Never record a planned command as a passing result.

## Test record

| Date | Command / scope | Result | Evidence or follow-up |
|---|---|---|---|
| 2026-12-02 | `dotnet restore backend/REBOOT.sln --verbosity minimal` | Succeeded | Packages restored; no SQL Server connection attempted |
| 2026-12-02 | `dotnet build backend/REBOOT.sln --no-restore --verbosity minimal` | Succeeded, 0 warnings, 0 errors | All five projects target .NET 10 |
| 2026-12-02 | `dotnet test backend/REBOOT.sln --no-build --no-restore --verbosity normal` | 3 passed, 0 failed, 0 skipped | Health response, Swagger route, SQL Server provider registration; no database connection |

The sandboxed MSBuild invocation failed during SDK resolver evaluation without compiling the projects. The same requested commands were run outside the sandbox and succeeded. Future coverage should add feature rules and authentication/authorization integration tests as those features are implemented.
