# REBOOT Project Instructions

## Project overview

REBOOT is an individually developed, 30-day lifestyle transformation platform for the Build with Codex One-Month Challenge. It is intended to help young adults and working professionals build sustainable habits across digital wellbeing, nutrition awareness, physical fitness, sleep, mental wellbeing, and metabolic health awareness. The MVP is time-boxed; prefer a small, demonstrable, safe vertical slice over broad feature coverage.

This repository is in documentation and product-scoping work; the Understand stage has a first-pass brief and MVP definition. Do not assume application code, infrastructure, tests, migrations, deployments, or historical Codex activity exist until they are actually present and verified.

## Locked technology stack

- Frontend: React with JavaScript/JSX and Vite; UI styling with Tailwind CSS.
- Backend: ASP.NET Core Web API on .NET 10 with C#.
- Architecture: Clean Architecture within a modular monolith.
- Data: SQL Server with Entity Framework Core.
- Authentication: JWT bearer authentication.
- AI: one configurable LLM provider behind an application-owned abstraction.
- Tests: xUnit and ASP.NET Core integration tests.
- CI/CD: GitHub Actions.
- Deployment: hosted frontend and backend with securely configured database access.

Do not introduce TypeScript, Angular, microservices, multiple AI providers, unnecessary infrastructure, or unnecessary third-party dependencies. Do not change the locked stack without an explicit project-owner decision.

## Working rules for Codex

1. Inspect the relevant existing files, project instructions, and current Git state before modifying anything. Read the smallest set of files that gives the necessary context.
2. Explain the intended scope before a substantial change. Make the smallest complete change that satisfies the task.
3. Preserve working modules and their public behavior. Do not rewrite, reformat, rename, or replace working modules unnecessarily. Avoid unrelated cleanup.
4. Do not create application code, migrations, install dependencies, commit, push, publish, or deploy unless the user asks for that work. Respect the scope of each task.
5. Never claim a test, build, security review, publication, or deployment succeeded unless it was actually run and its result was observed. Report relevant commands and failures accurately.
6. Keep changes reviewable. Inspect the final diff and summarize changed files, verification, and known limitations.

## Clean Architecture rules

- Keep domain rules and entities independent of frameworks, persistence, web concerns, and vendor SDKs.
- Keep application use cases, interfaces, and validation in the application layer; depend inward on domain abstractions.
- Keep EF Core, SQL Server, JWT infrastructure, and LLM vendor adapters in infrastructure implementations.
- Keep HTTP routing, request/response mapping, authentication middleware, and API composition in the presentation/API layer.
- Dependencies point inward. The domain must not reference application, infrastructure, API, or UI projects.
- Put shared contracts in a deliberate boundary; do not use a shared project as a dumping ground.
- Use a modular monolith with clear module ownership. Do not split deployables or add messaging infrastructure without a demonstrated need.

## Coding conventions

- Use descriptive names and small, cohesive units. Match existing style and formatting before introducing conventions.
- C#: nullable reference types, async I/O with cancellation tokens where supported, explicit access modifiers, and dependency injection rather than service location. Avoid blocking async calls and broad catch-and-ignore behavior.
- JavaScript/JSX: plain JavaScript only; use functional React components and keep UI, API access, and domain decisions understandable and separated.
- Validate untrusted input at boundaries. Return consistent, non-sensitive errors. Do not log secrets, tokens, or sensitive health data.
- Keep configuration external to source code. Do not add credentials, real tokens, or private user information to examples or logs.
- Add comments for non-obvious rationale, not to restate the code.

## Expected repository structure

The structure should grow only as implementation needs arise. A reasonable target is:

```text
.
├── AGENTS.md
├── README.md
├── .env.example
├── docs/
│   ├── api/
│   ├── architecture/decisions/
│   ├── evidence/screenshots/
│   ├── lifecycle/01-understand/ ... 08-automate/
│   └── research/
├── src/
│   ├── frontend/
│   └── backend/
│       ├── Reboot.Api/
│       ├── Reboot.Application/
│       ├── Reboot.Domain/
│       └── Reboot.Infrastructure/
└── tests/
    ├── Reboot.UnitTests/
    └── Reboot.IntegrationTests/
```

This is a target, not a command to create empty projects. Establish projects only when implementation begins and adjust names only with a documented reason.

## Dependency injection

- Register dependencies at the composition root (API startup or focused layer registration methods).
- Application and domain code define interfaces when an abstraction is needed; infrastructure supplies implementations.
- Prefer constructor injection, explicit lifetimes, and focused registration methods such as `AddApplication` and `AddInfrastructure` when the solution warrants them.
- Avoid service locator patterns, static mutable service state, duplicate registrations, and abstractions with only speculative value.

## Database and data handling

- Use EF Core and SQL Server. Keep persistence mappings/configuration explicit and migrations version-controlled once schema work is authorized.
- Use async database calls and cancellation tokens. Query only required fields and avoid accidental N+1 access.
- Treat migrations as reviewed source changes; do not apply destructive schema changes without explicit scope and a backup/rollback plan appropriate to the environment.
- Store secrets outside source control. Use least-privilege database identities and encrypted transport/configuration in deployed environments.
- Collect only data needed for the MVP. Minimize retention and never put private personal health information in fixtures, screenshots, logs, or evidence.

## Authentication and authorization

- Validate JWT signature, issuer, audience, and expiry using configuration supplied through secure environment-specific settings.
- Never hard-code signing keys or commit tokens. Use HTTPS in deployed environments and short-lived access tokens with an explicit renewal strategy if needed.
- Require authorization on user-specific data and scope every read/write to the authenticated user. Do not trust a user ID supplied only by the client.
- Keep public endpoints explicit, return no sensitive details in authentication errors, and test anonymous, unauthorized, and cross-user access cases.

## Health safety and content

- REBOOT provides wellness education and habit support, not diagnosis or medical treatment. State this distinction clearly in user-facing content.
- Do not claim dopamine can be eliminated, diagnose insulin resistance or diabetes, prescribe medication, recommend extreme diets, or generate unsafe workouts.
- Present metabolic information as awareness/education, not as a clinical conclusion. Encourage qualified professional care for medical concerns.
- Use traceable scientific references for health claims. Record source, title, authoring organization, date/version, URL or DOI, and the claim supported in `docs/research/`.
- Avoid false precision. Clearly label AI-generated estimates and explain relevant uncertainty and limitations.
- Use conservative exercise guidance, sensible progression, and stop/seek-care language where appropriate. Do not imply that a generic plan is safe for every user.

## AI integration

- Integrate exactly one configurable LLM provider through an application-owned interface and a single infrastructure adapter.
- Keep provider-specific SDKs, prompts, and response parsing out of domain rules and UI components. Make provider/model configuration external.
- Validate and constrain model output before display or persistence. Handle timeouts, malformed output, and provider failures safely; provide a deterministic non-AI fallback where the user flow requires one.
- Do not send credentials or unnecessary personal/health data to the provider. Document data handling and label generated estimates/content clearly.
- AI output must follow the health-safety rules above. Do not present generated content as medical advice or a diagnosis.

## Testing requirements

- Use xUnit for backend tests and ASP.NET Core integration tests for important HTTP, authentication, persistence, and authorization behavior.
- Test domain/application rules independently; use integration tests for critical end-to-end API behavior. Keep tests deterministic and free of real credentials or private health data.
- Cover valid and invalid input, authorization boundaries, relevant failure paths, and safety constraints for AI-assisted content.
- Run the relevant tests after code changes when the task permits. Report exactly what ran and its outcome; do not fabricate results. Do not add tests unrelated to the requested change.

## Git commit conventions

- Use clear, imperative Conventional Commit-style subjects, for example `docs: record MVP scope` or `feat: add daily check-in endpoint`.
- Keep commits focused and preserve meaningful history. Do not squash/rewrite history unless explicitly requested.
- Never commit secrets, generated build output, customer data, or confidential employer code. Do not commit or push automatically; wait for an explicit request.

## Competition requirements

The final submission must provide a public GitHub repository, complete source code, meaningful commit history, root `AGENTS.md`, automated tests, a Codex evidence pack, documentation of all eight lifecycle stages, actual model names and reasoning effort used, a live project URL or runnable release, and clear setup instructions.

Never fabricate Codex usage, model names, reasoning effort, test results, or deployment results. Keep evidence contemporaneous and verifiable. Never include confidential employer code, customer data, credentials, API keys, passwords, or private personal health information. A blank template is preferable to an invented claim.

## Eight lifecycle stages

Maintain a concise record in `docs/lifecycle/` for each stage:

1. **Understand** — problem, intended users, constraints, scope, risks, and success criteria.
2. **Plan** — MVP priorities, architecture, decisions, milestones, and acceptance criteria.
3. **Build** — implementation notes and links to the actual changes.
4. **Test** — test strategy, commands, observed results, and unresolved gaps.
5. **Review** — code, security, accessibility/usability, and health-safety review findings and dispositions.
6. **Document** — setup, API, architecture, research, and user-facing guidance kept current.
7. **Ship** — release, hosting, configuration, smoke-check evidence, and rollback notes.
8. **Automate** — CI/CD and repeatable quality/deployment automation with observed status.

Record only work that happened. Mark future work as planned and incomplete stages as in progress or pending.

## Future task instructions

For every future task, first inspect the relevant instructions, files, and current state. Confirm the requested scope, then make a minimal, coherent change without disturbing working modules. Follow the stack and safety rules here. Verify only what is appropriate to the requested work, capture factual evidence, update relevant documentation, and report changes and limitations. If requirements conflict, explain the conflict and follow the project owner's latest explicit instruction while preserving safety and security.
