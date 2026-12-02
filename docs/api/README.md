# API documentation

API documentation will describe implemented endpoints only. No backend or API exists at initialization.

When API work begins, document the base URL per environment, authentication requirements, request/response examples without real personal data, validation and error behavior, authorization scope, and any rate or data-retention limits. Keep this file aligned with the actual API and generated OpenAPI output if added.

## Planned conventions

- Version public routes deliberately when needed; avoid speculative endpoint surface.
- Use consistent JSON errors and appropriate HTTP status codes.
- Validate inputs and derive user identity from the authenticated principal for user-owned resources.
- Do not expose secrets, internal exception details, or another user's data.
