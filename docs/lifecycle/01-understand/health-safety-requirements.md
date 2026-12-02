# Health-safety requirements

## Boundary and user notice

REBOOT is for general wellness education and self-directed habit support. It does not diagnose, treat, prevent, or monitor disease and is not a substitute for a qualified health professional. Show this boundary during onboarding and wherever content could be mistaken for individualized medical guidance. Encourage users with health concerns to consult an appropriately qualified professional.

## Prohibited behavior

- No diagnosis or screening result for insulin resistance, diabetes, mental-health disorders, sleep disorders, or any other condition.
- No medication/supplement recommendations, dosage guidance, or instructions to start, stop, or change treatment.
- No extreme/restrictive diet, calorie deficit prescription, macro targets, fasting requirement, or weight-loss promise.
- No unsafe workout instructions, forced progression, or individualized exercise plan based on a condition/injury. Do not advise training through pain or concerning symptoms.
- No unsupported claims, fabricated scientific citations, causal claims based on self-reported logs, or promise that 30 days will produce a health result.
- No claim that dopamine can be eliminated or “reset.” Avoid misleading neurotransmitter explanations.
- No interpretation of glucose, blood pressure, body measurements, or other biomarkers in the MVP.

## Content requirements

- Use traceable, reputable references; cite organization/authors, title, publication/update date, URL/DOI, date checked, and supported claim in the [research register](../../research/README.md).
- Keep advice general, proportionate, and compatible with different ability levels, cultures, budgets, and schedules. Avoid presenting any single routine as right for everyone.
- For movement, encourage optional, gradual activity and user choice. WHO guidance is population-level context, not a personalized prescription; it says some activity is better than none and recommends gradual increases. Do not turn population targets into required daily tasks.
- Nutrition content should emphasize broad patterns and food variety rather than restrictive rules, calorie math, shame, or judgment. A meal log records an occasion, not nutritional quality.
- Sleep entries are approximate self-report. Repeated or serious sleep difficulty is a reason to seek qualified care; the app does not assess sleep disorders.
- Mental wellbeing features offer low-risk reflection and general coping prompts only. They are not screening, therapy, diagnosis, or crisis support. If a user indicates immediate danger, do not try to manage it with an AI conversation; show appropriate local urgent-help guidance.
- Digital wellbeing/screen-time data is user-estimated. No universal “safe screen-time” threshold or guaranteed benefit from a specific limit is assumed by this MVP.
- Label all AI-generated content and estimates, describe limitations, and keep curated non-AI tasks available.

## Data minimization and privacy

- Collect only account information needed for authentication and the optional, user-provided habit records needed for the selected journey.
- Do not ask for diagnoses, medications, biometrics, precise location, contacts, or crisis history in the baseline assessment.
- Make sleep, workout, meal, habit, and screen-time fields optional; explain their purpose, permit correction, scope access to the owner, and avoid displaying missing data as zero.
- Do not include user entries in logs, screenshots, test fixtures, evidence, or external LLM requests unless necessary, disclosed, and explicitly approved by the product owner. For the optional coach, default to not sending stored logs or identifiers.
- Establish retention/deletion and privacy notice before public launch; do not imply compliance with a regulatory regime without review.

## AI coach safety gate (Should-have only)

- One configurable provider behind the project abstraction; no provider integration is required for the baseline MVP.
- Constrain the coach to general habit support from reviewed materials; it must not generate individualized diets, workouts for medical conditions, medication advice, diagnoses, or disease-risk estimates.
- Minimize request context; do not transmit account credentials, identifiers, or stored health-adjacent logs by default. Document provider data handling before activation.
- Handle unsafe requests, crisis statements, provider errors, malformed output, and low-confidence/out-of-scope questions with a safe refusal and curated alternative.
- Human-review prompt and response examples for benign habit questions, medical diagnosis, medication, restrictive dieting, injury/exertion, crisis, prompt injection, and provider failure before exposure.
- Do not enable the coach until safety behavior, privacy handling, timeout, malformed response, and fallback checks are observed and documented.

## Evidence and limits

General movement, diet, sleep, and stress references are listed with their scope and limitations in [research references](../../research/README.md). They support educational copy only; they do not validate REBOOT's adaptivity, 30-day length, specific task library, user demand, or outcomes. Those remain unverified assumptions pending user validation and qualified review.
