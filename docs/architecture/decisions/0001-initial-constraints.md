# ADR 0001: Initial project constraints

- **Status:** Accepted as project-owner constraints
- **Date:** 2026-12-02

## Context

The project brief specifies a 12-day MVP window, an individual challenge project, and a locked implementation stack. The initialization task explicitly excludes application code and feature implementation.

## Decision

Use the stack and architectural boundaries documented in the root `AGENTS.md`. Start with documentation and repository guidance only. Keep the MVP narrow and time-boxed.

## Consequences

- React/JavaScript/Vite/Tailwind and ASP.NET Core/.NET 10/C# remain the target stack, with SQL Server, EF Core, JWT, one configurable LLM abstraction, xUnit, integration tests, and GitHub Actions.
- Initial repository setup contains no application projects or runtime behavior.
- Implementation scope and deployment choices remain to be planned against the remaining time.
