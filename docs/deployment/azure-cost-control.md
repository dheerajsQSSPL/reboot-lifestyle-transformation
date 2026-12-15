# Azure Cost Control (Portal Only)

**Reviewed:** 2026-12-15
**Budget objective:** Minimize spend and preserve the user-supplied Azure credit. No Portal access or billing changes were made during this review.

## Credit details to verify

The user supplied an Azure Plan account snapshot with status, role, current-cost, credit-balance, and time-to-expiry information. The screenshot date and credit program are not known, so this is not a confirmed current balance or expiration date; account-specific values are intentionally omitted from these repository docs. Azure Plan status does not by itself establish a generic free-trial offer or that each resource is credit-eligible.

Using Azure Portal only:

1. Select the intended subscription/billing scope, then open **Cost Management + Billing**.
2. Inspect the subscription's billing scope, payment method, and **Azure credits** view if available. Confirm credit source, effective date, expiration, current balance, and whether the proposed resource meter is covered. Microsoft's documented credit view shows active credits and their expiry details for supported agreement types; a missing blade can mean wrong scope or no such credit. [Check Azure credit balance](https://learn.microsoft.com/en-us/azure/cost-management-billing/benefits/credits/mca-check-azure-credits-balance).
3. Open **Cost Management → Cost analysis** at the subscription scope. Review actual and forecasted cost, group by service/resource group, and check again after resource creation. Cost/usage data has reporting delay; Microsoft says it is typically available within 8–24 hours, and budgets are evaluated daily. [Budget tutorial](https://learn.microsoft.com/en-us/azure/cost-management-billing/costs/tutorial-acm-create-budgets).
4. Check service-specific free-amount metrics (especially Azure SQL Database's remaining free vCore amount) in addition to monetary Cost Analysis; a free allowance can be consumed without showing a useful early monetary warning.

## Create alerts before creating resources

In Portal, at the intended subscription scope:

1. Open **Cost Management → Budgets → Add**.
2. Set a monthly budget no greater than the amount the owner is willing to spend after considering the credit and its expiry. Set forecast and actual-cost alerts at multiple early thresholds (for example 25%, 50%, 75%, and 90%); use contact recipients already approved by the owner. Do not put personal contact details in repository documentation.
3. Review the budget's scope, period, threshold, and notification recipients before saving. If creating a resource group, a separate resource-group budget can supplement the subscription budget.
4. For Azure SQL Database free tier, select **Auto-pause the database until next month** when the free monthly limit is reached. Do **not** select the option to continue and bill overages if avoiding charges is the priority. Azure SQL free tier currently documents 100,000 vCore seconds, 32 GB data, and 32 GB backups per month per database, with up to 10 eligible databases per subscription. Crossing limits under auto-pause makes the database unavailable until the next month; the alternative bills standard serverless overage. [Free-tier overview](https://learn.microsoft.com/en-us/azure/azure-sql/database/free-tier).

**A budget alert is not a spending cap or automatic shutdown.** Microsoft states that resources are not affected and consumption is not stopped when a budget threshold is reached. Cost data may lag and budget evaluation is periodic. Do not rely on alerts alone to prevent charges. [Budgets and consumption behavior](https://learn.microsoft.com/en-us/azure/cost-management-billing/costs/tutorial-acm-create-budgets).

## Avoid accidental paid resources

- Use the Portal create wizard and verify subscription, region, SKU, compute model, storage, redundancy, networking, and backup defaults on the final Review + create screen. A selected Free plan for one component does not make the rest of the solution free.
- Cancel before Create if an offer label, expected cost, free-limit behavior, or region is unclear. Use Azure's pricing calculator for a configuration estimate, then compare with the subscription-specific Portal offer; do not treat calculator estimates as a credit guarantee.
- For App Service, F1 currently has published small limits (60 CPU minutes/day, 1 GB memory and 1 GB storage), no custom domains on Free/Shared, and no basis for assuming production SLA. Selecting Basic or higher to use custom domains can incur plan charges even when the app is stopped; scale/delete the plan only after checking its apps and data.
- For Azure SQL free tier, start with a new, separate REBOOT database. Confirm the portal explicitly marks the free tier and pause-at-limit behavior. Don't restore/convert an existing database expecting to gain the free tier. Disconnect database tools when idle because open sessions can interfere with auto-pause.
- Keep SQL, hosting, domain/DNS, monitoring/log ingestion, backups, outbound data, certificates where not included, and OpenAI inference as separate cost lines. The app's optional AI provider is external to the Azure SQL allowance.
- Avoid paid networking, private endpoints, gateways, NAT, Application Gateway, Front Door, premium monitoring, reservations, and add-on plans until a documented need and estimate are approved.
- Tag resources with a project and owner label, group them in one clearly named resource group, and review all resources in that group after each Portal session.
- Stopping an app is not equivalent to deleting its App Service plan or companion resources. Before teardown, export/verify required data and remove every billable resource whose retention is no longer needed.

## Credit expiry

The behavior at expiry depends on the credit program and billing agreement. Verify the actual Azure credits record and payment method in Portal; do not assume usage will stop automatically. Credits may no longer offset eligible usage, after which chargeable resources can bill to the subscription's payment method. Azure SQL free-tier allowances are a separate service offer and are documented as recurring while the Azure subscription remains active, but eligibility and account-specific billing behavior still need confirmation. [Azure SQL free-tier FAQ](https://learn.microsoft.com/en-us/azure/azure-sql/database/free-tier-faq).

Before the verified expiry date:

- Review actual/forecast cost and remaining credits.
- Decide whether the app should remain available, pause, or be torn down.
- Back up/export any records that must be retained and test that the export is usable.
- Remove resources and paid plans that are no longer needed; verify the resource group is empty and review any separate billing resources.
- Recheck Cost Analysis after the expected usage reporting delay. Keep budgets and alerts active while any resources remain.

## Candidate limits at a glance

| Service | Published free allowance | What can still cost money / stop working |
|---|---|---|
| Static Web Apps Free | 100 GB monthly bandwidth; 250 MB per environment, 500 MB total app storage; two custom domains. | Does not host this ASP.NET API. Free bandwidth overage is unavailable in the published quota table, so reaching the limit can impact availability. GitHub Actions usage has separate quotas. |
| App Service F1 | 60 CPU minutes/day, 1 GB memory and 1 GB storage. | Small compute/storage limits; no custom domain on Free/Shared; Azure SQL and other services bill separately. Portal must confirm region/runtime. |
| Azure SQL Database Free tier | 100,000 vCore-seconds, 32 GB data, 32 GB backups per database/month; up to 10 DBs per subscription. | Auto-pause-at-cap makes it unavailable until next month. Paid-overage selection bills beyond limits. No SLA; free tier is not a production availability guarantee. |

These are public documented service allowances, not an account-specific quote or confirmation that a selected Central India SKU is available. Confirm the selected options in Azure Portal before creation.
