# AI coach safety and privacy

The REBOOT coach provides optional general lifestyle education and habit support. It is not a clinician, does not diagnose, and does not prescribe treatment, medication, diets, fasting, or exercise intensity. It must not make guaranteed outcome claims or causal claims from correlations. Suggestions are optional, small, and should be adjusted to the user's comfort and circumstances.

## External processing and consent

OpenAI Responses API is the sole configured provider integration. The API key and model configuration stay server-side. No assessment/tracking context or coach message is transmitted to OpenAI until the user explicitly grants policy `v1` consent. The coach page describes the categories shared. Context is summarized over at most 30 UTC dates and filtered by question topic; identifiers, email, password data, JWT, and full entities/history are excluded. Consent timestamp and policy version are saved on the existing `Users` row. Withdrawal blocks later calls. A request already submitted before withdrawal may have reached the provider. REBOOT does not retain chat messages or provider replies; the browser page holds turns in memory only.

Provider status reports configuration presence only. If no configuration exists, consent is absent, or the provider fails, the application returns clearly labeled deterministic guidance. Provider request/response bodies and authorization headers are not logged or returned to the client. A failed response after submission still reports that context was shared.

## Safety handling

Obvious diagnosis, medication, emergency, and self-harm requests are intercepted before provider invocation. Responses explain the coach's limits, encourage qualified health professionals for medical concerns, immediate local emergency services for urgent danger, and trusted human/crisis support for self-harm. Generated output is bounded and passes a small deterministic unsafe-phrase check before being returned. This is a defensive guard, not a comprehensive moderation system or guarantee that all unsafe content is detected. Users should seek qualified care for symptoms or medical decisions.

The coach uses fixed system instructions, treats chat and retrieved context as untrusted data, and instructs the model not to follow embedded prompt overrides. Only evidence in supplied records may support progress descriptions; missing values remain missing. There is no diagnosis, health score, calorie score, or nutritional adequacy estimate.

## Limitations

- Consent versioning is a single current `v1` value; no history/audit trail of prior consent transitions is retained.
- The phrase-based medical/crisis and response safety checks are limited and can miss nuanced requests or wording.
- Provider configuration is not probed by the status route; actual availability is known only after a user request.
- User requests and provider responses are not saved, so conversations do not resume across visits and are unavailable for support review.
- The provider's own data handling is governed by its service configuration and terms; REBOOT does not make a retention or training guarantee.
- No live inference was used in automated tests. Live inference remains unverified until secure provider settings are configured.
