# ADR 0004: Lifestyle assessment storage and retakes

- **Status:** Accepted
- **Date:** 2026-12-09

## Context

Day 4 needs a short baseline across six lifestyle areas, with multiple personal goals, strict user ownership, and a simple way to retake it. The MVP does not need a configurable questionnaire engine or longitudinal assessment history.

## Decision

- Store explicit answer columns on one `LifestyleAssessments` row per user, linked by a required foreign key and unique `UserId` index.
- Store selected goal codes as a JSON array in that row. The API accepts only unique codes from the six documented options.
- Take ownership only from the authenticated JWT subject. Do not accept a user ID in assessment request bodies; reject unknown JSON properties.
- Return `409 Conflict` when a user submits a second initial assessment. `PUT /api/assessments/me` updates the same row and `UpdatedAt`.
- Validate predefined choices and numeric ranges in Application and present a descriptive answer summary without a health score or clinical conclusion.
- Require an allowed HTTPS Origin, or an allowed HTTPS Referer when Origin is absent, for assessment writes; the existing Strict, Secure, HttpOnly cookie and explicit credentialed CORS policy remain in force.

## Consequences

The schema is fixed and easy to review for this MVP. A later product that needs assessment history, new question versions, or analytic queries by goal may require a normalized/versioned model and a data-retention decision. This workflow collects general self-reported habits only; it does not collect diagnoses, medications, lab values, or free-text health narratives.
