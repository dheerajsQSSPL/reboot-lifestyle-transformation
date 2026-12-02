# MVP scope — 12-day delivery window

## Release decision

Build a narrow, demonstrable, adult self-guided 30-day habit program. The **baseline MVP includes Must-have workflows 1–7 and 9** with safe, descriptive behavior and no required AI dependency. Workflow 8 (AI lifestyle coach) is **Should-have**: implement its limited, guarded form only after the baseline works end-to-end, is tested, and can be deployed. If that gate is not met, disclose it as not included; do not ship unsafe or unverified AI behavior to claim feature completeness.

The priority is one reliable vertical slice: register/login → brief assessment → start challenge → view tasks → log progress → review simple analytics/report. The plan can be focus-adaptive through a few transparent rules and curated templates; no predictive model is needed.

## Must-have — release baseline

1. **Account and authentication:** registration/login/logout; secure password handling, JWT validation, authorization and user-data isolation.
2. **Brief assessment:** self-attested adult onboarding; primary focus across all six product domains and practical preferences only; no clinical intake. A metabolic-health focus offers general reviewed education, not measurements or clinical interpretation.
3. **Challenge lifecycle:** explicitly start one 30-day program; clear day numbering, persistence, resume behavior, and no destructive restart.
4. **Daily tasks:** a small reviewed static library across the six product domains; focus-based selection, readable task detail, and forgiving missed-day behavior.
5. **Progress check-in:** complete/skip tasks, optional short reflection, edit same-day entry, private ownership.
6. **Five self-report logs:** habit done/not done, approximate sleep, activity/workout type and duration, meal occasion, and approximate screen time. All optional; no calorie or biometrics fields.
7. **Descriptive analytics:** user-entered counts over challenge days, clear missing-data states, no health score or prediction.
8. **30-day progress report:** private, factual participation summary; no causal or clinical outcome claim.
9. **Safety and documentation:** clear wellness disclaimer, accessible/plain language, source-linked content, setup instructions, and documented known limitations.
10. **Quality floor:** xUnit and API integration tests for the core journey and authorization/data isolation; relevant frontend/build checks; repeatable GitHub Actions checks; secure configuration and one runnable/live demo path. These are release work, not optional polish.

## Should-have — conditional on time after baseline

- Constrained AI lifestyle coach using one configured provider behind an abstraction, with safe fallback and prompt/response safety verification (see acceptance criteria in [product requirements](product-requirements.md)).
- Small usability/accessibility refinements surfaced by a real review.
- Basic reminder preference only if it is low-risk and does not threaten release readiness.

## Future enhancements — explicitly excluded

Wearable and health-device integrations; automatic phone screen-time collection; complex predictive or clinical models; social features; multiple LLM providers; AI-generated workouts, diets, or programs; calories/macros and biometric tracking; clinical records; push/email campaigns; advanced gamification; exports; broad integrations; and admin/analytics dashboards.

## 12-day execution guidance

Calendar dates and available hosting/provider credentials are not verified here. Reserve meaningful time for tests, security/safety review, documentation, and shipping; avoid filling all 12 days with feature work. Use short daily checkpoints against this order:

1. Confirm acceptance criteria, hosting availability, and smallest account/data design.
2. Build account and assessment.
3. Build challenge start and static tasks.
4. Build check-in and five simple optional logs.
5. Build descriptive analytics and report.
6. Integrate end-to-end, test authorization and core flows.
7. Review health copy, accessibility basics, errors, and secret handling.
8. Document setup and deploy/run the demo; leave AI coach conditional on remaining capacity.

This is a sequencing guide, not a claim that any stage has been implemented or scheduled on specific calendar dates.

## MVP acceptance gate

The release is MVP-ready only when a fresh adult test account can complete the must-have journey from registration through a challenge day and view private progress; core tests and authorization checks pass; the app can be run or reached using documented steps; no secrets or real personal health data are exposed; and the limitations are visible. AI coach completion is not a gate for the baseline MVP, but if included it must pass its separate safety criteria.

## Explicit risks

- The window may be insufficient for all locked stack layers, hosted SQL Server, secure auth, testing, and deployment. Cut Should-have work first; if needed, reduce task/content breadth while keeping security and tests.
- Authentication, data privacy, and hosted database configuration are high-effort dependencies for a solo MVP; validate them early.
- The assumed value of habit tracking, selected domains, adaptive rules, and the 30-day length has not been validated with target users.
- An AI coach increases privacy and safety risk and depends on a configured provider. Keep it non-blocking and release-gated.
- Scientific references support general educational statements, not a guarantee of individual outcomes or the effectiveness of this specific REBOOT program.
