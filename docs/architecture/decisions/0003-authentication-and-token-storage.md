# ADR 0003: Authentication and token storage

- **Status:** Accepted and implemented
- **Date:** 2026-12-04

## Context

The Day 3 MVP needs email/password registration and login, a protected current-user endpoint, and a React client. The API issues JWTs. Browser storage choices affect XSS, CSRF, persistence, and implementation effort.

## Decision

- Store a `User` entity with an uppercase normalized email and an EF Core unique index.
- Hash passwords using ASP.NET Core Identity's `PasswordHasher<User>` behind an application-owned interface.
- Issue short-lived signed JWTs and validate signature, issuer, audience, and expiry.
- Keep the token out of JavaScript and browser storage. Send it in an HttpOnly, Secure, SameSite=Strict cookie scoped to `/api`. The client uses credentialed `fetch` and receives only safe user fields.
- Restrict credentialed CORS to the auth controller and configured origins. Other endpoints use an explicit-origin CORS policy without credentials. The local frontend origin is allowed in Development; Production has an empty allowlist until configured.
- Require an HTTPS `Origin` matching the configured frontend allowlist for auth POSTs; use the HTTPS `Referer` origin only when `Origin` is absent. Reject missing or untrusted source headers.
- Do not add refresh tokens in this MVP. On expiry, the client receives an unauthorized response, clears user state, and the user signs in again.

## Alternatives considered

- **`localStorage`:** easy to keep a session over reloads and to send an Authorization header, but any successful same-origin XSS can read and exfiltrate a persistent bearer token. It is not fully secure against XSS.
- **HttpOnly cookie:** JavaScript cannot directly read or export the token. The browser sends cookies automatically, so CSRF is a concern; `SameSite=Strict`, an API path restriction, auth-only credentialed CORS, and an exact Origin/Referer allowlist protect the current browser flow. No synchronizer-token antiforgery mechanism is implemented. Cross-site hosting or new state-changing routes need another CSRF review.
- **In-memory bearer token:** limits persistence and token extraction time but loses the session on reload, needing an additional bootstrap flow. It was not selected for this MVP.

## Consequences

- Frontend calls must use `credentials: 'include'`; CORS must use explicit origins and cannot use a wildcard.
- Browser auth POSTs without an allowed HTTPS Origin or Referer are rejected, which means non-browser callers must send a configured source header too.
- Local API and Vite development both use HTTPS so the Secure, SameSite=Strict cookie works across origins. Configure and trust the .NET development certificate; Vite reads its locally exported PFX certificate.
- XSS can still issue authenticated actions even though it cannot read the cookie. Content safety and prevention of script injection remain necessary.
- SameSite and Origin checks do not protect against code executing within an allowed frontend origin. Keep the allowlist narrow and revisit CSRF controls before adding authenticated write endpoints.
- There is no refresh or server-side token revocation. A user marked inactive is rejected by `/me`, and signing out deletes the browser cookie.
- Secrets are supplied through .NET User Secrets in Development and environment/hosting configuration in Production. No secret defaults are committed.

## Current implementation update (2026-12-15)

The initial auth-only credentialed CORS scope was extended as cookie-authenticated features were added. Assessment, challenge, tracking, analytics, and coach controllers now also use the named `AuthCookies` policy, which still permits only configured origins. Browser writes and personalized coach-generation routes validate the HTTPS Origin (or Referer fallback) against that allowlist. The current route scope is documented in the [API guide](../../api/README.md).
