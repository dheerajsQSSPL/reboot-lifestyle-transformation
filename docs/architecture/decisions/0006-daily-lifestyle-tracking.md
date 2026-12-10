# ADR 0006: daily lifestyle tracking

- **Status:** Accepted
- **Date:** 2026-12-10

## Context

Authenticated users need to record partial daily lifestyle observations, several activities, and completion of a small fixed REBOOT habit list. They should be able to log these without an active challenge. Challenge task completion already has separate semantics and must remain its own progress source. The challenge calendar is based on UTC dates.

## Decision

- Persist one `DailyTracking` aggregate per `(UserId, TrackingDate)` using SQL Server `date`/`DateOnly` values aligned to UTC calendar dates.
- Store optional sleep, meal, fruit/vegetable, water estimate, and digital-wellbeing measurements on the aggregate. Store repeatable activity entries and one predefined habit entry per code/day as child rows.
- Scope every query and mutation to the authenticated JWT subject. Do not accept a client-supplied owner identifier.
- Keep tracking independent of challenge days and tasks. Recording a habit or measurement never completes a challenge task.
- Support partial measurement updates. Omitted/null values remain unchanged; clients explicitly clear optional values using the allowlisted `clearFields` request property.
- Reject future dates, malformed date values, out-of-range numbers, unsupported enums, and habit codes outside the fixed catalog.
- Use UTC dates consistently today. User-specific time zones are deferred until the product needs them.

## Alternatives considered

- **Attach tracking to a challenge day:** rejected because users may track without a challenge and the two progress concepts must stay independent.
- **Make every measurement mandatory or create separate rows per category:** rejected to keep logging incremental and allow one canonical record per user/date.
- **Use browser-local dates or server-local timestamps as the day key:** rejected because it would disagree with the existing UTC challenge calendar.
- **Add free-text reflections or mood/energy scores:** deferred to minimize sensitive data; this slice does not collect health narratives or infer scores.

## Consequences

- SQL Server enforces the owner/date uniqueness, foreign keys, supported value ranges, and unique daily habit codes. Application and domain validation provide friendly boundary errors.
- Tracking history is retained with the user's account and is owner-scoped; account deletion cascades to tracking data.
- `UpdatedAt` changes when measurements or child entries are changed. History uses bounded pagination.
- Water cups and all other values are self-reported observations, not targets or medical advice. The module does not diagnose, prescribe, or predict health outcomes.
- The UTC policy is simple and consistent but may not match a user's local midnight; a future timezone-aware policy would require explicit migration and product behavior decisions.
