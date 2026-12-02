# Product requirements

## Product guardrails

- Adults-only (self-attested at registration), self-guided wellness education and habit support.
- Keep assessment and logs minimal, optional where possible, and user-owned.
- Do not collect biometrics, diagnoses, medication history, or health-risk scores for the MVP.
- Give users a useful plan and progress view without AI or a prediction model.
- Use approved, source-traceable content; see [research references](../../research/README.md).
- Acceptance criteria below define observable MVP behavior. They do not assert implementation or verification.

## Must-have — baseline MVP

### 1. Registration and login

**Requirement:** An adult can create an account and access only their own REBOOT data using secure authentication.

**Acceptance criteria:**

- A new user can register with the required account fields and a password that meets the published policy; duplicate/invalid input receives a clear, non-sensitive error.
- The user can log in and log out; successful login provides an authenticated session using the agreed JWT approach.
- Protected challenge, assessment, check-in, and report data is unavailable to anonymous users.
- Attempts to read or modify another user's records are denied; identity is derived from the authenticated principal, not a trusted client-supplied user ID.
- Passwords are never stored or logged in plaintext; secrets are not committed. Password reset/email verification are excluded from baseline unless deployment or security review makes one necessary.

### 2. Lifestyle assessment

**Requirement:** A short onboarding assessment chooses a primary focus and helps select a manageable plan without acting as a medical screen.

**Acceptance criteria:**

- The user confirms they are at least 18 without needing to provide a date of birth, then selects one primary focus from digital wellbeing, nutrition awareness, movement, sleep, mental wellbeing, or non-diagnostic metabolic-health awareness and may choose a small number of secondary interests.
- The user can state a practical constraint or preference using a short, non-sensitive choice (for example, time available or preferred reminder window); free text is optional and must not ask for diagnosis or medical history.
- The assessment explains why each answer is requested, allows the user to skip optional items, and can be edited later.
- The saved answers select or order approved task templates using transparent rules; a metabolic-health focus leads only to reviewed general education/habit tasks, never clinical screening. No disease, risk, calorie, or fitness score is calculated.
- A user can continue without disclosing sensitive health details.

### 3. Start the 30-day challenge

**Requirement:** An assessed user explicitly starts one 30-day, self-guided challenge.

**Acceptance criteria:**

- The user sees a concise explanation of the 30-day format and wellness limits before starting.
- Starting creates one active challenge with a recorded start date and day numbering from 1 through 30; duplicate taps do not create duplicate active challenges.
- The program selects a small number of daily tasks from a reviewed, static task library, using the user's selected focus and constraints.
- Tasks remain available after a missed day; the program does not impose punishment, streak loss pressure, or a catch-up workload.
- Challenge completion or restart behavior is explicit. Restarting must not silently delete prior logs.

### 4. View daily tasks

**Requirement:** A user can see today's task(s) and understand how to complete or dismiss them.

**Acceptance criteria:**

- The authenticated user sees the correct challenge day, task title, plain-language instructions, domain (including metabolic-health awareness as general education only), and estimated time where relevant.
- Tasks come from approved static content; no AI-generated exercise or treatment instructions are required for the baseline.
- The plan contains a manageable default (target: no more than three short tasks per day) and can include a rest/reflection option.
- A missed task remains nonjudgmental and does not block access to the next day.
- When a deterministic adaptation rule changes a task, the interface explains the simple reason (for example, repeat a previously skipped task or offer a shorter option); it does not claim prediction or clinical personalization.

### 5. Record daily progress

**Requirement:** A user can record completion status for assigned tasks and submit one daily check-in.

**Acceptance criteria:**

- Each task can be marked complete or skipped; a user may edit today's entry.
- The user may submit a simple optional reflection or subjective energy/mood check using clearly non-clinical wording; the baseline does not require free text or a mental-health screening questionnaire.
- The system prevents duplicate check-ins for the same user and local challenge day, or updates the existing check-in on resubmission.
- A skipped or missing entry is treated as missing/skip, not as a failure or health deterioration.
- Data is private to the authenticated user and is not exposed in logs or public URLs.

### 6. Log habits, sleep, workouts, meals, and screen time

**Requirement:** The user can make brief, self-reported entries across the requested lifestyle domains without device integrations or clinical measurements.

**Acceptance criteria:**

- The user can record a selected habit as done/not done, sleep as approximate duration (optional), movement/workout as activity label and approximate duration (optional), meals as meal occasion logged (optional, no calorie requirement), and daily screen time as a user-entered estimate (optional).
- Each entry is dated to the user's selected challenge day and can be corrected by that user.
- Users can skip any category; blank data is not shown as zero or interpreted as a negative outcome.
- No calories, macros, weight, glucose, blood pressure, medication, or diagnosis data are required by the baseline.
- Screen time is manual self-report only. There is no OS permission, background collection, wearable, or third-party sync.
- Logging copy describes entries as approximate self-report and does not present them as clinical measurements.

### 7. View lifestyle analytics

**Requirement:** The user can review simple descriptive summaries of their own activity during the challenge.

**Acceptance criteria:**

- The view reports understandable counts such as challenge days elapsed, task completions, and logged days by category over a selected period.
- Charts or summaries only use data the user entered; missing categories are labeled as not logged, not zero.
- The view does not produce a health score, diagnose a condition, infer causation, predict disease, or compare the user against other people.
- The display explains that patterns are descriptive self-report and cannot establish health outcomes or causality.
- Empty and partial data states are understandable and do not imply failure.

### 9. View a 30-day progress report

**Requirement:** At the end of the challenge, the user can review a private summary of participation and self-selected focus.

**Acceptance criteria:**

- The report is available when the 30 challenge days have elapsed, with a clear preview of progress before then if desired.
- It summarizes tasks completed, days with a check-in, category logging counts, and the user's original focus using only their records.
- It includes missing-data context and avoids grades, health outcomes, diagnosis, or unsupported claims that REBOOT caused a change.
- The user can revisit the report while signed in; export/download is not required for the baseline.

## Should-have — add only after Must-have is working

### 8. Constrained AI lifestyle coach

**Requirement:** A user can ask a general, non-clinical question about a REBOOT task or habit, answered by one configured LLM provider through an application-owned abstraction.

**Acceptance criteria if included:**

- AI coach work begins only after the full Must-have journey and its security/safety checks are complete and provider credentials are available securely.
- The coach is clearly labeled AI-generated, uses a fixed safety instruction set, and answers only general habit-support questions within the six wellness/education domains.
- It refuses diagnosis, medication, calorie prescriptions, individualized injury/condition exercise plans, and crisis counseling; it directs medical questions to qualified care and urgent danger to local emergency/crisis resources.
- The integration sends only the minimum user context needed, no account secrets or unnecessary logs, and handles provider timeout, invalid output, and refusal safely.
- A deterministic curated fallback remains available when the provider is unavailable; challenge completion never depends on AI.
- Responses are checked against a reviewed set of normal, medical, unsafe-workout, crisis, malformed, and provider-failure prompts before release.

## Future enhancements — outside this MVP

- Wearables, health devices, automatic phone screen-time collection, or other third-party integrations.
- Predictive/personalized health models, metabolic risk scores, biomarker interpretation, or inferred clinical outcomes.
- Social networking, public profiles, leaderboards, messaging, or coach marketplaces.
- Meal nutrient analysis, calorie/macronutrient targets, diet prescriptions, or weight-loss targets.
- Complex reminder scheduling, push notifications, email campaigns, subscriptions, and admin dashboards.
- Multiple LLM providers, long-term conversational memory, AI-authored challenge plans, or autonomous changes to a user's program.
- Data export, integrations with clinical systems, and broad localization beyond essential plain-language content.
