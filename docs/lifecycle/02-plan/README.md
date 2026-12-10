# 02 — Plan

## 2026-12-10 — Day 10 documentation and CI

- Scope: bring root, developer setup, architecture, API, and test guidance in line with implemented behavior; add one build/test-only GitHub Actions workflow.
- CI acceptance: pushes to `main`, pull requests targeting `main`, and manual dispatch; .NET 10 full restore/build/test plus Node 20 lockfile install and production build; read-only permissions; no deployment, migration, secrets, or feature work.
- Validation: run the exact backend and frontend commands locally, validate workflow syntax with available local tools, inspect placeholders and tracked files, and report separately whether a GitHub run was observed.

## 2026-12-10 — Day 9 quality review

- Scope: audit existing auth, assessment, challenge, tracking, analytics, AI coach, frontend, persistence model, dependency state, and test setup; fix only reproducible defects; no new product features or packages.
- Acceptance: run backend build and complete existing suite, frontend production build, inspect dependency advisories and final diff, record limitations, and commit/push only if validation passes and `main`/`origin` remain as specified.
- Release criteria: no unresolved high-severity defects; explicitly disposition the `Microsoft.Extensions.Identity.Core` advisory, unverified consent migration target, browser checks, and live provider state.
- Review outcome and evidence: [Day 9 quality review](../05-review/day-09-quality-review.md).

## 2026-12-10 — Day 8 AI lifestyle coach

- Scope: one optional OpenAI Responses API integration, no provider switching, no AI dependency in core workflows, and no persisted conversation history.
- Acceptance: explicit opt-in before external context transmission; withdrawal blocks future transmission; bounded topic-filtered owner-scoped context; safe and validated provider responses; deterministic fallback; authenticated and rate-limited endpoints; consent migration remains additive.
- Privacy boundary: share only needed self-reported assessment fields, selected goals, current challenge summary, and bounded 7/30 UTC-day aggregates. Exclude user identity/account data and complete records. The page discloses external processing before consent.
- Validation plan: provider mock tests, authenticated API/consent tests, context-minimization assertions, backend build/full xUnit suite, frontend production build, diff and secret review.
- Open limitation: apply the generated additive consent migration only after confirming the configured SQL Server database is REBOOT; this task does not inspect external secret stores or connect to a database.

## Day 7 — dashboard and lifestyle analytics

**Status:** Implemented; validation recorded in [Test](../04-test/README.md).

- Reuse the challenge service and `ChallengeResponse` progress rules; keep tracking independent from challenge-task completion.
- Add an authenticated dashboard summary and one bounded analytics overview endpoint with `7d`, `30d`, and `challenge` periods.
- Query only the JWT owner and selected inclusive UTC `DateOnly` range. Project tracking scalars and query activity/habit children only for those dates; no schema migration is needed.
- Preserve null values for missing measurements, use explicit recorded-day counts, and make deterministic insights from observed values only.
- Add a responsive dashboard and analytics view using native React/SVG/CSS without a chart package.
- Acceptance: empty/partial data is represented without fabricated values; progress matches the existing challenge contract; invalid periods and anonymous access are rejected; another user's metrics are not returned; backend/frontend builds and the backend test suite are run.

**Status:** In progress — Day 4 assessment baseline planned and implemented; broader journeys, hosting, and ship plan pending.

## Planning checklist

- [ ] Select one end-to-end MVP journey and define measurable acceptance criteria.
- [ ] Prioritize only the screens, endpoints, and data needed for that journey.
- [ ] Decide whether AI is essential to the demonstration; if used, select one provider and define a safe fallback.
- [ ] Define a minimal data model, authentication needs, and user-data retention approach.
- [ ] Break work into daily milestones that fit the stated 12-day window, including testing, documentation, and shipping time.
- [ ] Record material architecture choices under `docs/architecture/decisions/`.
- [ ] Identify hosting and secure configuration path before relying on deployment.

## Decision log

Record decision, date, context, chosen option, alternatives considered, and consequences. Avoid adding infrastructure without a concrete MVP need.

## 2026-12-04 — Day 3 scope

- Vertical slice: registration, login, current-user session, logout, and protected starter dashboard.
- Acceptance: normalize email, hash passwords, reject duplicate email, use signed JWT validation, keep login failure generic, protect `/me`, allow configured frontend origin only, and never expose token/hash in JSON.
- Frontend: React/JSX + Vite + Tailwind; use native `fetch`, environment-based API origin, protected routes, and loading/error states.
- Token storage: short-lived HttpOnly Secure SameSite=Strict cookie; trade-offs recorded in [ADR 0003](../../architecture/decisions/0003-authentication-and-token-storage.md).
- Do not add an AI flow or refresh tokens to this authentication slice. Lifestyle workflows, production hosting, and CI remain future milestones.

## 2026-12-09 — Day 4 lifestyle assessment

- Acceptance: six concise sections cover sleep, activity, nutrition, digital wellbeing, mental wellbeing, and multiple user-selected goals; backend enforces every accepted option and numeric range.
- Data: one fixed assessment row per user, no free-text or clinical inputs, selected goal codes stored as a bounded JSON list, and a unique owner key.
- Ownership: derive the owner only from the signed JWT subject; do not accept a client user ID. Test two-user read/update isolation.
- Retakes: initial `POST` conflicts after the first baseline; `PUT /me` updates the same record. No history or dynamic questionnaire engine for the MVP.
- UX: protected six-step form, progress/back navigation, backend errors, and a descriptive answer summary with no score or diagnosis.
- Decisions and answer definitions: [ADR 0004](../../architecture/decisions/0004-lifestyle-assessment.md), [API reference](../../api/README.md).

## 2026-12-10 — Day 5 challenge engine

- Acceptance: authenticated users with an assessment can create one active 30-day challenge, retrieve current/today/history, and complete or undo owned tasks.
- Data: one challenge aggregate, 30 sequential UTC-dated days, four fixed phases, and two generated task instances per day; completed challenges remain as history.
- Personalization: deterministic balanced task rotation plus reported-answer variations and rotated selected-goal prompts; no LLM, clinical score, or predicted outcome.
- Progress: a day is complete when both tasks are complete; percent is completed tasks divided by 60. Challenge completion requires the end date and every task.
- Date policy, task ownership, missed/future task handling, and heuristic limitations are recorded in [ADR 0005](../../architecture/decisions/0005-challenge-engine.md).

## 2026-12-10 — Day 6 lifestyle tracking

- Acceptance: authenticated users can create partial UTC-date records, add/remove multiple supported activities, set/undo fixed REBOOT habits, review their own history, and never change challenge-task progress by logging measurements.
- Data: one `DailyTracking` per user/date, optional category fields, repeatable activity children, and at most one child entry per supported habit/day. Dates follow the existing UTC challenge calendar; user time zones are deferred.
- Validation: bounded sleep, activity duration, meal count, cup-estimated water, screen minutes, enum values, date format, and habit codes; future dates are rejected. No free text or clinical scores.
- API/UI: owner derived from JWT subject; cookie-authenticated, origin-checked write routes; responsive `/tracking` experience with summary/history and accessible labeled inputs.
- Data model and UTC rationale: [ADR 0006](../../architecture/decisions/0006-daily-lifestyle-tracking.md); endpoint and accepted-value details: [API guide](../../api/README.md).
