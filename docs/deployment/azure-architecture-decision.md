# Architecture Decision: Azure Hosting and Cookie Authentication

**Status:** Recommended for pre-deployment planning; no Azure resources created.
**Reviewed:** 2026-12-15

## Context

REBOOT's React/Vite client calls an ASP.NET Core API using a short-lived JWT stored only in an HttpOnly, Secure cookie with `SameSite=Strict` and `Path=/api`. The client uses credentialed fetch. Production CORS is empty until configured, and API write/coach paths perform an HTTPS Origin (or Referer fallback) allowlist check. These controls are existing security behavior and should remain intact.

Browsers classify `SameSite` using the site (scheme plus registrable domain), while origin includes scheme, hostname, and port. Consequently, `https://app.example.com` and `https://api.example.com` are cross-origin but same-site; `https://name.azurestaticapps.net` and `https://name.azurewebsites.net` are cross-site. `SameSite=Strict` permits only same-site cookie transmission. The request still needs credentialed fetch and exact-origin credentialed CORS when hosts differ. See [MDN cookie/SameSite behavior](https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/Set-Cookie) and [MDN CSRF guidance](https://developer.mozilla.org/en-US/docs/Web/Security/Attacks/CSRF).

## Options

| Option | Cookie/auth behavior | Cost and operational trade-offs | Decision |
|---|---|---|---|
| **1. One HTTPS origin: ASP.NET Core serves React build and API** | Browser uses one origin, so Strict cookie and existing `/api` cookie path align naturally. No cross-origin credentials/CORS are needed for the app's own UI. Keep Origin checks and security middleware. | Requires adding static-file and SPA fallback hosting/publish integration; not present in current `Program.cs`. Could use one App Service app/plan plus SQL, reducing hosting pieces. F1 quotas are small and don't support custom domains, but same-origin can work on its default HTTPS host. Actual Central India SKU/runtime and charges require Portal verification. | **Recommended target.** Lowest auth complexity and fewest hosted components. It is a prerequisite for future deployment, not part of this documentation-only audit. |
| **2. Separate frontend/backend with sibling HTTPS custom domains** | `app.<owned-domain>` → Static Web Apps and `api.<owned-domain>` → App Service share schemeful site, so Strict cookies can be sent in credentialed fetch. They remain different origins: configure `credentials: include`, explicit `Access-Control-Allow-Origin` for the frontend, `Access-Control-Allow-Credentials: true`, and exact `AllowedBrowserOrigin`. Do not set a broad cookie Domain unless needed; keep cookie host-only if current flow permits. | Static Web Apps Free can host the built frontend but not this ASP.NET API. Azure App Service Free/Shared cannot bind custom domains; Microsoft says Basic B1+ is required, with app/domain/other service costs. Domain registration/DNS/TLS, App Service, SQL, monitoring, and external AI can exceed free allowance. Confirm actual pricing, custom-domain certificate, regional availability, and subscription benefits in Portal. | Securely feasible without weakening SameSite, but more moving parts and likely paid backend hosting. Use only if a custom domain and recurring cost are acceptable. |
| **3. Separate default Azure domains and change cookie to `SameSite=None`** | Different Azure-managed registrable domains are cross-site. Strict prevents cookie transmission. `None` would permit cross-site cookie use only with Secure and increases CSRF exposure; third-party-cookie restrictions may add browser variability. Existing origin checks would still be essential and not a substitute for a full CSRF design. | May seem to avoid custom-domain purchase, but carries extra security/browser risk and does not solve CORS configuration. | **Rejected. Do not weaken auth to fit default domains.** |
| **4. Same-origin reverse proxy/gateway in front of separate hosts** | Public browser sees one origin; backend/frontend can remain separate behind proxy. Strict cookie can remain. Proxy must forward paths, headers, HTTPS scheme, and client addresses safely. | Adds another service/configuration and likely recurring cost/operational burden; not justified for this MVP without pricing and deployment evidence. | Not recommended for the current low-spend target. Revisit only with a concrete requirement and estimate. |

## Decision and conditions

Prefer **Option 1**, with a single HTTPS origin that serves the React production build and routes `/api/*` to ASP.NET Core. This best preserves existing cookie protections and avoids a separate CORS trust boundary. The code currently exposes an API and does not configure static serving/SPA fallback, so implementation and build/publish testing are required before this architecture can be used. Do not infer that App Service F1 has sufficient capacity or is production-grade merely because its list price is $0.

If Option 1 cannot be delivered within the application packaging constraints, Option 2 is acceptable only when:

- Both sites are HTTPS subdomains of a controlled shared registrable domain (not Azure default hostnames).
- The API cookie remains Secure, HttpOnly, Strict, and as narrowly scoped as the current flow supports.
- The frontend's exact origin is the only credentialed CORS origin; API Origin/Referer checks match it exactly.
- Browser integration tests verify login, auth cookie sending, logout, rejected foreign origins, and authenticated requests in the production hostname topology.
- App Service custom-domain requirements and ongoing charges have been Portal-verified before create.

The backend should not accept a `UserId` from the browser to select user data; existing authenticated identity scoping remains mandatory. No JWT, provider key, SQL credential, or private tracking data belongs in the frontend build or deployment logs.

## Deployment prerequisites

1. Choose Option 1 or explicitly approve the custom-domain costs/trade-offs of Option 2.
2. Verify Azure Plan credit scope/balance/expiry, Central India SKU/runtime, resource quotas, and budget alert configuration in Portal.
3. Confirm Azure SQL free offer eligibility, Central India option, 32 GB/compute allowance, and pause-at-limit setting; evaluate service availability and migration compatibility separately.
4. Implement and validate the selected static build/API routing arrangement without changing JWT validation or cookie policy.
5. Supply production connection/JWT/CORS/OpenAI settings only through secure host configuration. Leave AI optional unless approved.
6. Establish migration, backup/restore, health/readiness, logging/privacy, and smoke-check procedures before public use.

No application changes or Azure resource creation were performed as part of this decision record.
