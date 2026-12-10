# ADR 0007: Optional AI coach provider and consent

- Status: Accepted for the Day 8 MVP
- Date: 2026-12-10

## Context

The coach can process self-reported assessment answers and recent tracking, which users may consider sensitive. It must remain optional, avoid coupling core challenge/tracking workflows to an external service, and continue to work without provider credentials.

## Decision

Use OpenAI's Responses API as the single provider, behind the Application-owned `ICoachProvider` contract and an Infrastructure typed `HttpClient`. Configure provider name, model, and key through server-side environment configuration or .NET User Secrets. Keep `ICoachContextPreparer`, deterministic coach service, and consent persistence in existing Clean Architecture boundaries. Do not add conversation persistence, vector storage, agent frameworks, or a frontend provider SDK.

Persist a boolean consent state, UTC update timestamp, and policy version on the existing `User` row. Consent defaults to false. A clear in-product disclosure lists the context categories; grant requires a user action and withdrawal applies to subsequent calls. The coach limits current user context to a topic-filtered summary from at most 30 UTC dates, excluding identifiers and complete records. User text and retrieved context are treated as untrusted prompt data. Chat history is not stored.

If credentials are missing or provider calls fail, return deterministic guidance labeled as application-generated. Intercept apparent diagnosis, medication, emergency, and self-harm requests before provider calls, constrain outputs and apply a defensive phrase check. No coach feature is required by authentication, assessment, challenge or tracking workflows.

## Consequences

- A small additive migration is needed for consent metadata. The migration is generated but is not applied until the configured connection is confirmed to target the existing REBOOT database.
- Provider availability is determined per request; status only indicates configuration presence.
- Context sent externally requires explicit consent, but a request already in flight may have reached the provider when consent is withdrawn.
- No provider data retention guarantees are asserted; provider terms/configuration remain applicable.
- Rule-based safety checks are incomplete and are documented as a limitation.
