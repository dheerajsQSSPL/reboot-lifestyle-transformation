# ADR 0005: deterministic personalized challenge engine

- **Status:** Accepted for the Day 5 MVP
- **Date:** 2026-12-10

## Context

The product needs a persisted 30-day challenge based on the user's saved assessment, without medical claims or non-deterministic recommendations. The MVP also needs simple retry/history behavior and a consistent date basis across clients.

## Decision

- Store a `Challenge` aggregate with exactly 30 dated days and two task instances per day. Keep reusable task-generation rules in Application and enforce core invariants in Domain.
- Rotate core tasks through sleep, physical activity, nutrition, digital wellbeing, and mental wellbeing. Each day also receives a task connected to a selected goal, rotated in the order saved by the assessment. Phase-specific wording gradually changes the reflection prompt.
- Apply answer-based variations for reported bedtime screen use/consistency, activity frequency, meal regularity, fruit/vegetable frequency, recreational screen use, and self-reported stress. The screen-time heuristic uses 4 or more reported hours as a prompt threshold. These are simple habit heuristics, not clinical thresholds or a user risk score.
- Persist the exact phases: Awareness 1–7; Reset 8–14; Strengthen 15–21; Sustain 22–30. Use UTC `DateOnly` dates: start is the current UTC date, end is start plus 29 days. No local timezone configuration is available in this MVP.
- Permit only one active challenge per account using both an application check and a filtered unique SQL index. Preserve completed challenges; a new challenge may start after completion. Past tasks remain available for catch-up; future tasks cannot be changed. Completion requires the end date and all tasks completed. A completed challenge is immutable.
- Day completion requires all of the day's tasks. Completion percentage is completed tasks divided by all tasks, rounded to the nearest integer.

## Alternatives considered

- LLM-generated recommendations: rejected for this MVP because deterministic, reviewable behavior is sufficient and avoids introducing model output to a wellness flow.
- User-local dates: deferred until profile timezone support exists; UTC date boundaries are predictable and persist consistently today.
- Points, streaks, or weighted health scores: rejected because they add artificial scoring and are not needed to show task progress.

## Consequences and limitations

The engine is predictable, testable, and easy to audit, but its recommendation set is intentionally small and may feel repetitive. Fixed thresholds do not measure clinical need. Users can provide inaccurate assessment answers. The experience is habit education, not diagnosis, medical treatment, or guaranteed health outcome. Local timezone selection, variable task counts, challenge pausing/rescheduling, and task-generation versioning are deferred.
