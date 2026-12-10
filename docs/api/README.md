# API documentation

The API runs on ASP.NET Core .NET 10. In Development, generated Swagger/OpenAPI is available at `/swagger`.

## Endpoints

| Method | Route | Auth | Behavior |
|---|---|---|---|
| `GET` | `/api/health` | Public | Returns `{ "status": "Healthy" }`; process health only, no SQL Server probe |
| `POST` | `/api/auth/register` | Public | Validates input, creates a user, returns `201` with safe user fields, and sets the auth cookie; `400` invalid input, `409` duplicate email, `403` untrusted/missing source origin |
| `POST` | `/api/auth/login` | Public | Validates credentials, returns safe user fields and sets the cookie; generic `401` for unknown/inactive user or incorrect password; `403` untrusted/missing source origin |
| `GET` | `/api/auth/me` | Cookie | Returns the current active user; `401` for missing/invalid/expired cookie or inactive account |
| `POST` | `/api/auth/logout` | Public | Deletes the auth cookie and returns `204`; `403` untrusted/missing source origin |
| `GET` | `/api/assessments/me` | Cookie | Returns the signed-in user's baseline; `404` if not created |
| `POST` | `/api/assessments` | Cookie | Creates the signed-in user's initial baseline; `201`, `400` invalid answers, `409` if one already exists, `403` untrusted/missing source origin |
| `PUT` | `/api/assessments/me` | Cookie | Updates that user's existing baseline in place; `200`, `400` invalid answers, `404` if missing, `403` untrusted/missing source origin |
| `POST` | `/api/challenges/start` | Cookie | Creates a personalized 30-day challenge; `201`, `409` if active challenge exists, `422` if assessment is missing; requires allowed HTTPS Origin/Referer |
| `GET` | `/api/challenges/current` | Cookie | Returns the user's latest challenge and all days/tasks/progress; `404` if none |
| `GET` | `/api/challenges/current/today` | Cookie | Returns today's challenge day; `404` outside its date range or without a challenge |
| `PATCH` | `/api/challenges/tasks/{taskId}/completion` | Cookie | Accepts `{ "isCompleted": true }` or `false`; returns updated challenge; `404` if not owned, `409` after completion, `422` for future task; requires allowed HTTPS Origin/Referer |
| `GET` | `/api/challenges/history` | Cookie | Lists the authenticated user's challenges, newest first |
| `GET` | `/api/tracking/today` | Cookie | Returns today's UTC date and the user's record, or `tracking: null` when not started |
| `PATCH` | `/api/tracking/today` | Cookie | Creates or partially updates today's measurements; `clearFields` explicitly clears optional values |
| `GET` | `/api/tracking/habits` | Cookie | Returns the predefined REBOOT habit catalog |
| `GET` | `/api/tracking/history?page=1&pageSize=20` | Cookie | Returns bounded, newest-first user history (`page` 1–1000, `pageSize` 1–100) |
| `GET` | `/api/tracking/{date}` | Cookie | Reads a specific existing `yyyy-MM-dd` UTC record; future dates are rejected |
| `POST` | `/api/tracking/{date}/activities` | Cookie | Adds a supported activity; `201`, bounded duration 1–600 minutes |
| `DELETE` | `/api/tracking/{date}/activities/{activityId}` | Cookie | Removes an activity owned by the current user; `404` if not owned/found |
| `PUT` | `/api/tracking/{date}/habits/{habitCode}` | Cookie | Sets completion for a predefined habit; body is `{ "isCompleted": true }` or `false` |
| `GET` | `/api/dashboard/summary` | Cookie | Returns UTC date, assessment/challenge state, existing challenge progress, seven-day lifestyle summary, and recent user activity |
| `GET` | `/api/analytics/overview?period=7d` | Cookie | Returns bounded daily points, summary metrics, activity/habit breakdowns, and deterministic insights for `7d`, `30d`, or `challenge`; other period values return `400` |
| `GET` | `/api/coach/status` | Cookie | Returns provider name/configuration flag and this user's consent metadata; configuration is not a live provider check |
| `GET` | `/api/coach/consent` | Cookie | Returns this user's consent state; `404` before consent is recorded |
| `PUT` | `/api/coach/consent` | Cookie | Accepts `{ "isGranted": true|false }`, records UTC timestamp and policy version `v1`; requires allowed HTTPS Origin/Referer |
| `POST` | `/api/coach/chat` | Cookie | Accepts `{ "message": "..." }` (1–2000 characters); personalized context is shared only with current consent; 10 requests/minute per user/IP, `403` untrusted/missing source origin, `429` rate limited |
| `GET` | `/api/coach/daily-suggestions` | Cookie | Returns personalized AI suggestions with consent and configured provider, otherwise labeled deterministic guidance; 10 requests/minute per user/IP, `403` untrusted/missing source origin, `429` rate limited |
| `POST` | `/api/coach/progress-summary` | Cookie | Accepts `{ "period": "7d"|"30d" }`; summarizes only bounded current-user aggregates, with context shared only with consent; 10 requests/minute per user/IP, `403` untrusted/missing source origin, `429` rate limited |

Registration accepts `fullName` (2–100 characters), `email` (valid address up to 254 characters), and `password` (12–128 characters). Login requires a valid email and password up to 128 characters. Emails are trimmed and normalized to uppercase before lookup/storage. The database unique index prevents duplicate normalized addresses.

User response fields are `id`, `fullName`, and `email`. Passwords and hashes are never returned. Login failures use the same generic error for unknown users, inactive users, and wrong passwords. JWTs last 30 minutes and are not returned in JSON; they are sent in an HttpOnly, Secure, SameSite=Strict cookie scoped to `/api`. The frontend must send requests with credentials. There is no refresh-token endpoint.

## Configuration and behavior

- Local `ConnectionStrings:Reboot` and `Jwt:SigningKey` are configured with .NET User Secrets. Development issuer/audience are non-secret settings in `appsettings.Development.json`.
- Production requires `ConnectionStrings__Reboot`, `Jwt__Issuer`, `Jwt__Audience`, and `Jwt__SigningKey` through protected hosting configuration. The signing key must be at least 32 bytes; missing/weak settings fail API startup.
- CORS uses explicit `Cors:AllowedOrigins` and never uses a wildcard. All API controllers except the public health endpoint use the named `AuthCookies` policy, which allows credentials only from configured origins. Development permits `https://localhost:5173`; Production's allowlist starts empty.
- Authentication, assessment, challenge, tracking, analytics, and coach controllers use the credentialed cookie CORS policy. User-specific routes remain authenticated except the explicitly public register/login/logout routes; owner filters use the JWT subject.
- Cookie-authenticated writes and personalized coach generation require an HTTPS `Origin` from `Cors:AllowedOrigins`; when Origin is absent, the HTTPS Referer origin is checked. Missing/untrusted origins are rejected. SameSite=Strict and these checks protect the current flow; no antiforgery token is configured. Review if the frontend is hosted cross-site.
- HTTPS is required for the Secure authentication cookie. `UseHttpsRedirection` is enabled.
- Authentication and authorization middleware run before controller endpoints. `/api/auth/me` is explicitly protected.
- Every assessment route requires authentication. The current JWT subject determines ownership; request bodies reject unknown properties and contain no user ID. A unique `UserId` index allows one baseline per account; `PUT` replaces its answers and updates `UpdatedAt` without creating history.
- Every challenge route requires authentication and scopes access by the JWT subject. Challenge start requires the saved assessment. A filtered unique index permits only one Active challenge per user while retaining prior completed challenges. Challenge responses are DTOs and never expose persistence entities.
- Every tracking route requires authentication and derives ownership from the JWT subject. There is one `DailyTracking` row per user/date, with optional measurement fields and child activity/habit entries. The database enforces the user/date and day/habit unique indexes and cascades tracking rows from their user. Tracking has no challenge dependency; challenge-task completion remains its own source of truth. Writes require an allowed HTTPS Origin/Referer. Tracking endpoints use the configured credentialed cookie CORS policy.
- Dashboard and analytics routes require authentication and take ownership only from the JWT subject. The analytics repository applies user and inclusive UTC `DateOnly` range filters in EF queries. It selects tracking scalars, aggregates activities by day and category in SQL, and selects habit child records only within the same owner/date boundary; it does not load history or entity graphs. Ranges are at most 30 days. The `challenge` period uses the latest challenge's full 30 UTC dates, including future dates with null tracking values; if there is no challenge it falls back to the last 30 UTC dates. The summary endpoint uses the last seven UTC dates.
- `GET /api/dashboard/summary` composes current assessment/challenge state, existing challenge progress, today's tasks, seven-day lifestyle metrics, and bounded recent user activity. A missing assessment or challenge is represented as absent state; missing tracking measurements remain absent rather than zero.
- Analytics daily values are null when absent. Sleep average is recorded sleep minutes divided by days with sleep; activity total is the sum of saved entry minutes and activity-day count is dates with at least one entry; average activity minutes divides by those activity days. Nutrition-recorded days have at least one of meal count, fruit/vegetable inclusion, or estimated water cups; logging consistency is that count divided by all calendar dates in the range. Fruit/vegetable and water counts include only dates with that field recorded. Recreational screen average excludes dates without a value; screen-free-before-bed frequency divides true values by dates where the value was recorded. Habit completion percentage is completed saved entries divided by all saved entries; predefined categories with no entries remain zero-count breakdowns. Missing tracking dates are reported separately and are not failures or zero activity.

### AI lifestyle coach

All coach endpoints require authentication and derive the user from the JWT subject. Consent starts off and is stored on the existing user row with `ConsentUpdatedAt` and policy version `v1`; withdrawal is immediate for subsequent requests. The coach page explains that the configured OpenAI provider may receive only topic-filtered assessment values and goals, challenge day/phase/today task titles, and bounded aggregates from the last 7 or 30 UTC dates. It excludes account identifiers, email, credentials, token, full history and complete entity records. Chat text is sent with the relevant context after consent; it is not retained by REBOOT. Consent is required before AI processing, including progress explanations. Status indicates configuration presence only and never exposes credentials.

OpenAI is the only provider and uses the Responses API via server-side `Llm:Provider`, `Llm:Model`, and `Llm:ApiKey` settings. No real credentials are in the repository. Incomplete settings leave AI unavailable while deterministic, non-personalized or locally derived suggestions continue to work. An upstream failure returns a deterministic fallback and never includes provider response bodies or exception details. External context may already have been transmitted if a request fails after sending; the response indicates whether context was shared. Responses are bounded, checked for emptiness/format/unsafe phrases, and medical/crisis requests are intercepted before external calls. The provider request has a 25-second timeout and output cap; chat, suggestions, and summaries share a per-user/IP limit. The client keeps conversation turns only in page memory; no coach message history is persisted.
- Challenge overview values reuse `ChallengeResponse` and the established completed-task percentage and all-tasks-per-day completion rule. Recent task activity is ordered by task completion timestamp. Deterministic insights describe only records in the named period and make no causal or clinical claims.
- Tracking dates use strict `yyyy-MM-dd` values and UTC calendar days, matching the challenge engine; browser-local dates are not treated as UTC. Future dates are rejected. Sleep is 0–1440 minutes with optional quality (`very_poor`, `poor`, `fair`, `good`, `very_good`); activities are `walking`, `running`, `cycling`, `strength_training`, `yoga`, or `other`, with 1–600 minutes and optional `light`, `moderate`, or `vigorous` self-report; meals are 0–12; estimated water is 0–24 cups; recreational and social-media time are each 0–1080 minutes. Habit codes are limited to `morning_routine`, `walking`, `reading`, `screen_free`, `relaxation`, and `bedtime_routine`. Partial records are supported. Omitted/null fields are unchanged; use `clearFields` to clear supported optional fields. Invalid input returns `400` validation errors. No calorie data, free-text health narrative, clinical score, diagnosis, diet target, or exercise prescription is collected or produced.
- Tracking history is paged and bounded. A category is marked recorded when at least one supported value/entry exists for that category; these indicators are not completion or health scores. Tracking a habit never changes a challenge task.
- A challenge starts on the current UTC calendar date and ends 29 days later; tasks use UTC date boundaries with no user-local timezone setting in this MVP. It has exactly 30 days, two tasks each, and phases Awareness (1–7), Reset (8–14), Strengthen (15–21), and Sustain (22–30). Missed past tasks can be completed later; future tasks cannot be changed. A challenge completes only when the end date has arrived and every day is complete. Completed challenges remain immutable.
- Day completion means every task for that day is complete. Progress percentage is completed tasks divided by all tasks, rounded to the nearest integer. No points, streaks, health scores, diagnosis, or outcome prediction are produced. See [ADR 0005](../architecture/decisions/0005-challenge-engine.md) for deterministic personalization rules and limitations.
- See [ADR 0003](../architecture/decisions/0003-authentication-and-token-storage.md) for cookie and browser-storage trade-offs.

## Assessment questions and accepted values

All assessment fields are required. Numeric entries are checked server-side as well as in the UI:

| Section | Question | Accepted values |
|---|---|---|
| Sleep | Average sleep duration | 1–16 hours, half-hour increments |
| Sleep | Bedtime consistency | `consistent`, `mostly_consistent`, `varies` |
| Sleep | Self-reported sleep quality | `very_poor`, `poor`, `fair`, `good`, `very_good` |
| Sleep | Screen use before bed | `never`, `rarely`, `sometimes`, `often`, `always` |
| Activity | Active days per week | Integer 0–7 |
| Activity | Typical session duration | Integer 0–300 minutes |
| Activity | Daily movement | `mostly_sitting`, `some_movement`, `active`, `very_active` |
| Activity | Exercise experience | `new`, `returning`, `regular` |
| Nutrition | Meal regularity | `usually_regular`, `sometimes_irregular`, `often_irregular` |
| Nutrition | Fruit/vegetable frequency | `less_than_daily`, `1_to_2_daily`, `3_to_4_daily`, `5_or_more_daily` |
| Nutrition | Estimated water intake | Integer 0–24 cups; reflection only, not a hydration target |
| Nutrition | Food routine challenge | `planning`, `time`, `variety`, `remembering`, `no_major_challenge` |
| Digital | Recreational screen time | 0–18 hours, half-hour increments |
| Digital | Social media frequency | `rarely`, `some_days`, `daily`, `many_times_daily` |
| Digital | Phone use before sleep | `never`, `sometimes`, `often`, `always` |
| Digital | Difficulty stopping unnecessary use | `not_at_all`, `a_little`, `somewhat`, `often` |
| Mental wellbeing | Self-reported stress | `low`, `moderate`, `high`, `very_high` |
| Mental wellbeing | Relaxation/mindfulness frequency | `never`, `less_than_weekly`, `weekly`, `several_times_weekly`, `daily` |
| Mental wellbeing | Perceived stress management | `very_difficult`, `difficult`, `mostly_manageable`, `manageable` |
| Goals | Selected improvement goals | One or more unique values: `improve_sleep`, `increase_activity`, `improve_meal_consistency`, `reduce_screen_time`, `manage_stress`, `build_daily_routines` |

The assessment schema stores these answers on one user-owned row; selected goal codes are stored as a JSON array in `Goals`. No diagnosis, medication, lab result, free-text health narrative, calorie target, or scientific score is collected or produced.
