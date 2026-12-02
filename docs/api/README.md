# API documentation

The backend API is in foundation stage. Swagger/OpenAPI is generated from the controller and is available in Development at `/swagger`.

## Implemented endpoint

| Method | Route | Purpose | Notes |
|---|---|---|---|
| `GET` | `/api/health` | Returns `{ "status": "Healthy" }` when registered process health checks are healthy | Does not connect to or verify SQL Server; currently unauthenticated and contains no user data |

## Configuration and behavior

- The API requires `ConnectionStrings:Reboot` at startup to configure EF Core SQL Server. Local Development has a safe placeholder; use user-secrets for real local configuration. Production must supply `ConnectionStrings__Reboot` through secure host configuration.
- Development CORS allows `http://localhost:5173`. Production has an empty allowlist until configured using `Cors__AllowedOrigins__0` (and subsequent indexed entries for more origins).
- Developer exception details and Swagger UI are Development-only. Production uses exception handling, HSTS, and Problem Details; no secrets or internal exception details should be returned.
- No authentication, lifestyle, or persistence endpoints have been implemented.

## API conventions for later endpoints

- Add only endpoints required by approved use cases; use consistent JSON errors and appropriate HTTP status codes.
- Validate inputs and derive user identity from the authenticated principal for user-owned resources.
- Do not expose secrets, internal exception details, another user's data, or sensitive health information.
- Keep this file aligned with actual controllers and generated OpenAPI output.
