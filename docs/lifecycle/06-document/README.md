# 06 — Document

## 2026-12-15 — Day 10 documentation finalization

Reviewed and clarified configuration boundaries for SQL Server, JWT, CORS, OpenAI, frontend API origin, and local Vite HTTPS. The root `.env.example` is now explicitly labeled as a reference only; backend local values use User Secrets, while Vite reads `frontend/.env`. Corrected a duplicate Domain responsibility bullet, refreshed current project/CI status, and linked successful hosted Actions run #4. API routes and AI safety/privacy notes were reviewed against the current controllers and coach implementation; no API contract change was needed. Full validation and the final change list are in [04 — Test](../04-test/README.md). Exact model/effort values for this session were not shown and remain unrecorded.

## 2026-12-10 — Day 10 documentation update

Updated the root project overview and status, added `docs/development-setup.md` with locally observed tool versions and safe configuration/migration/startup commands, expanded the architecture guide with runtime communication and analytics boundaries, and corrected API CORS/origin-policy wording. The root links to setup, architecture, API, testing, screenshot placeholder, and limitations. The docs and matching CI commands were locally validated; exact outcomes are in [04 — Test](../04-test/README.md). Hosted Actions execution remains unverified.

## 2026-12-10 — Day 8 AI coach documentation

Updated README setup and provider configuration, endpoint and privacy behavior in the API guide, architecture boundaries, ADR 0007, and the AI safety note. The docs describe explicit opt-in, context categories, UTC bounds, fallback behavior, no conversation retention, limitations of phrase-based safeguards, and the migration application prerequisite. Build, 42-test backend suite and frontend production build outcomes are recorded in [04 — Test](../04-test/README.md).

**Status:** In progress — current MVP setup, API, architecture, configuration, AI safety, and CI guidance are documented. Hosting-specific configuration and deployment instructions remain pending until a real hosting target is selected.

Keep the root README, API guidance, architecture decisions, research references, lifecycle records, and evidence pack aligned with actual behavior. Document prerequisites, environment configuration, startup, tests, and known limitations when they become real. Never place secrets or private health data in examples.

## Documentation checklist

- [x] Project overview and initialization status.
- [x] Root Codex/project instructions.
- [x] Lifecycle stage templates.
- [x] Evidence templates.
- [x] Backend/frontend setup, environment and User Secrets requirements, migration command, and test instructions.
- [x] API endpoints, architecture, and token-storage trade-offs documented.
- [x] Day 6 tracking categories, limits, UTC date policy, ownership, data relationships, endpoints, and limitations documented.
- [ ] Deployment instructions based on a real hosting configuration.
