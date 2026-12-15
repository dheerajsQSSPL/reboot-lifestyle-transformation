# 08 — Automate

**Status:** CI configured and verified by GitHub Actions run #4 on `main` (commit `1088415`); both backend and frontend jobs passed. The workflow checks build and tests only; there is no deployment or migration automation.

The workflow `.github/workflows/ci.yml` runs on pushes to `main`, pull requests targeting `main`, and `workflow_dispatch`. It grants `contents: read`, checks out without persisting credentials, and runs independent backend and frontend jobs on `ubuntu-latest`. Backend steps restore, build Release, and run the complete test suite with Microsoft Testing Platform. Frontend steps use Node 20, `npm ci` with the committed lockfile, and `npm run build`. No secrets are required.

No deployment workflow is configured because hosting and deployment secrets are not established. Keep database migrations and deployment outside CI until separately planned and reviewed.

## Automation record

| Date | Workflow / trigger | Checks or action | Observed result |
|---|---|---|---|
| 2026-12-10 | `.github/workflows/ci.yml`; `push` to `main`, `pull_request` targeting `main`, manual dispatch | Backend restore/build/full test; frontend `npm ci` and production build | Configured; matching backend Release build/test and frontend install/build passed locally. GitHub-hosted run not observed. See [04 — Test](../04-test/README.md). |
| 2026-12-10 | Project-owner-provided GitHub Actions failure log | 35 backend tests failed while API test hosts validated JWT configuration; test factories now set the JWT lifetime explicitly | Local Release build and direct xUnit runner pass; hosted rerun pending. See [04 — Test](../04-test/README.md). |
| 2026-12-12 | `.github/workflows/ci.yml`, push to `main`, commit `1088415` | Backend restore/build/full test; frontend lockfile install/production build | GitHub Actions run #4 completed successfully; both jobs passed. [Run details](https://github.com/dheerajsQSSPL/reboot-lifestyle-transformation/actions/runs/48963920823). Local Release build and 45/45 tests also passed. See [04 — Test](../04-test/README.md). |

Record workflow paths and links to actual runs. Never record a green run without checking it.
