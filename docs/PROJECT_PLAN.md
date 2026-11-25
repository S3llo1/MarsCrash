# MarsCrash — Project & Execution Plan

As of 25 Nov 2026 · Sello

## Overview

MarsCrash digitises the South African CR1 crash report (sections A–G) and most of it is built: capture, PDF and admin work end to end, while validation, mobile submit and release hardening remain.

Three clients share one API:

| Part | Stack | Repo folder | Role |
| --- | --- | --- | --- |
| API | .NET 10 minimal APIs, EF Core, SQL Server, Mapperly | `src/` | Single source of truth, rules (72h drafts, Rule 28/29), CR1 PDF |
| Web | Angular (standalone, signals, NgRx Signals store) | `web/mars-crash-web` | Officers and citizens capture reports; admin workspace |
| Mobile | Flutter (Riverpod, go_router, Dio) | separate Flutter project | Offline-first capture with sync outbox, licence-disc scan, sketch |

Deployment target is Azure via GitHub Actions; nothing runs in production yet.

## Current state

Everything below works locally; the refactor and admin work from 24–25 Nov is not committed yet.

| Area | Done | Notes |
| --- | --- | --- |
| API — core | Sections A–G save/submit, 72h draft expiry job, CR1 PDF overlay engine, attachments with SHA-256 dedupe, idempotent create (`ClientReportId`) | EF Core migrations applied |
| API — refactor phase 1 | Contracts centralised, Mapperly mappers, `CrashReportService` / `CrashSectionService` / `AttachmentService`, `ReportAccess`, `AuditTrail`, ProblemDetails errors, login lockout | Registered via `AddApplication()` |
| API — admin | `AdminService` (moderation scoped to jurisdiction, Rule 28/29, extend draft), `UserAdminService` (scoped, filtered, paged users; role replaces, single assignment) | First NationalAdmin seeded by SQL |
| Web — capture | Workspace list, create dialog with GPS station match, sections A–G, store via `CrashReportApiService` | C/E/G field names still wrong (see Open work) |
| Web — platform | `environment.apiUrl` (proxy removed), auth interceptor rewrites stray `/api/`, shared `AppLayout` (header + footer), officials-only `/admin` | |
| Web — admin workspace | Command centre, review queue with preview and shortcuts, transfers, users & access with cascading jurisdiction | Review/users still at the larger size |
| Mobile | Fintech-style UI, drawer, sections A–F, block fields, sketch, vehicle damage diagram, offline outbox + auto sync, licence-disc scan | Section G + Submit missing |
| Delivery | GitHub repo, PR flow, GitHub Actions to Azure drafted | No production environment yet |

## Open work

Four items block a first release: uncommitted work, web sections C/E/G losing data, mobile submit, and production config.

| # | Item | Area | Why it matters | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| 1 | Commit and PR the refactor, admin workspace and shared layout | Repo | Two days of work exist only locally | P1 — now | Not started |
| 2 | Align web sections C, E, G with API field names | Web | Captured data silently not saved | P1 — now | Not started |
| 3 | Mobile Section G with signatures + Submit | Mobile | App cannot file a complete report | P1 — now | Not started |
| 4 | Production config: `environment.prod.ts` API URL, CORS origin, secrets in Azure | Ops | Nothing works once deployed without it | P1 — now | Not started |
| 5 | Re-test PDF download after the refactor | API / Web | Parked earlier; core deliverable of the system | P2 — before release | Not started |
| 6 | FluentValidation validators + endpoint filter | API | Bad input gets field-level ProblemDetails | P2 — before release | Not started |
| 7 | Analytics: confirm national count, aggregate in SQL | API | Showed 0; loads every report into memory | P2 — before release | Not started |
| 8 | Seeder creates first NationalAdmin from config | API | New environments need manual SQL today | P2 — before release | Not started |
| 9 | Smoke test against the real database + service unit tests | QA | Refactor only compiled against stand-ins | P2 — before release | Not started |
| 10 | Move auth and lookup logic into services | API | Last fat endpoints | P2 — before release | Not started |
| 11 | DTOs for transfers and audit logs | API | Still return raw entities | P3 — later | Not started |
| 12 | Endpoint to demote a user to Citizen | API / Web | Role picker leaves Citizen out on purpose | P3 — later | Not started |
| 13 | Rule 29 data for the command centre | API / Web | Card left off: list has no injury data | P3 — later | Not started |
| 14 | Replace remaining hard-coded `/api/` calls | Web | Interceptor patches them for now | P3 — later | Not started |
| 15 | Compact review/transfers/users; report page width; officer panel on report page | Web | Visual consistency | P3 — later | Not started |
| 16 | Emulator DDS connection error | Mobile | Slows mobile debugging | P3 — later | Not started |
| 17 | Switch all web icons to Phosphor (`@phosphor-icons/web`, regular) | Web | One icon set; today every screen hand-draws SVGs | P2 — before release | Done |

## Project plan

Four phases, each closed by a gate you can test; phase 1 is in progress now. No dates are set yet: add them once phase 1's gate passes and you know your pace.

| Phase | Items | Scope | Gate (exit criterion) |
| --- | --- | --- | --- |
| 1 · Stabilise (now) | 1, 2, 5, 9 | Commit + PR, smoke test the API, fix web C/E/G, re-test CR1 PDF | Data saves end to end |
| 2 · Complete | 3, 6, 7, 8, 17 | Mobile G + Submit, input validators, admin seeder, analytics in SQL, Phosphor icons | A report is filed on web and on mobile |
| 3 · Release | 4 | Prod config + CORS, Azure secrets, first deploy, smoke test in Azure | Staging is live |
| 4 · Harden | 10–16 | Auth + lookup services, transfer/audit DTOs, Citizen demotion, UI polish, Rule 29 | Backlog cleared |

The next phase starts only once the previous gate passes. Item numbers match the Open work table.

## Execution plan

Run these in order from a PowerShell window; each step ends with a check that tells you it worked. Set the paths once per session:

```powershell
$Repo = 'C:\workspace\training\MarsCrash'
$Web  = "$Repo\web\mars-crash-web"
$Api  = 'http://localhost:5000/api'
```

### Step 1 — Commit and open a PR (item 1)

Check nothing secret is staged (`appsettings.*.json` with real keys, `.env`) before committing.

```powershell
Set-Location $Repo
git checkout -b feature/refactor-admin-workspace
git add -A
git status --short
git commit -m "Refactor API: contracts, Mapperly, services, ProblemDetails" -m "Admin workspace, shared header/footer layout, environment-based API URL"
git push -u origin feature/refactor-admin-workspace
gh pr create --base main --fill
```

Check: the PR shows on GitHub and the Actions build is green.

### Step 2 — Build, migrate and smoke-test the API (items 5, 9)

```powershell
Set-Location $Repo
dotnet build
dotnet ef database update --project src\MarsCrash.Infrastructure --startup-project src\MarsCrash.Api
Start-Process dotnet -ArgumentList 'run --project src\MarsCrash.Api'
```

In a second window, sign in and hit the main endpoints:

```powershell
$pw    = Read-Host 'Password'
$login = Invoke-RestMethod "$Api/auth/login" -Method Post -ContentType 'application/json' `
           -Body (@{ identifier = 'sello@example.com'; password = $pw } | ConvertTo-Json)
$h     = @{ Authorization = "Bearer $($login.accessToken)" }

Invoke-RestMethod "$Api/crash-reports" -Headers $h | Format-Table marsId, status, savedSections
Invoke-RestMethod "$Api/admin/analytics/summary" -Headers $h
$id = (Invoke-RestMethod "$Api/crash-reports" -Headers $h)[0].id
Invoke-WebRequest "$Api/crash-reports/$id/pdf" -Headers $h -OutFile "$env:TEMP\cr1.pdf"; Start-Process "$env:TEMP\cr1.pdf"
```

Check: reports list, analytics totals above 0, and the CR1 PDF opens with your data on it.

### Step 3 — Fix web sections C, E, G field names (item 2)

List what the API expects, then what the facades send, and match them up:

```powershell
Select-String -Path "$Repo\src\MarsCrash.Application\Contracts\SectionContracts.cs" -Pattern 'record Save|record .*Dto'
Get-ChildItem "$Web\src\app" -Recurse -Filter *.facade.ts | Select-String 'section-c|section-e|section-g' -List | Select-Object Path
```

Check: save each section in the browser, reload the report, and every field is still filled.

### Step 4 — Mobile Section G + Submit (item 3)

```powershell
Set-Location '<your Flutter project>'
flutter pub add signature
flutter run --no-dds
```

Check: a report captured on the phone submits and shows as Submitted on the web workspace.

### Step 5 — Validation, seeder, analytics (items 6, 7, 8)

```powershell
Set-Location "$Repo\src\MarsCrash.Application"
dotnet add package FluentValidation.DependencyInjectionExtensions
Set-Location "$Repo\src\MarsCrash.Api"
dotnet user-secrets set 'Seed:AdminEmail' 'sello@example.com'
dotnet user-secrets set 'Seed:AdminIdNumber' '<13-digit ID>'
```

Check: an empty section save returns 400 with field errors; a fresh database gets its NationalAdmin on first run.

### Step 6 — Production config and first deploy (item 4)

```powershell
# Angular: point production at the deployed API
notepad "$Web\src\environments\environment.prod.ts"

# GitHub secrets read by the Actions workflow
Get-Content .\publish-profile.xml -Raw | gh secret set AZURE_WEBAPP_PUBLISH_PROFILE
gh secret set JWT_SIGNING_KEY

# Azure app settings (CORS origin, connection string).
# Program.cs hard-codes localhost:4200 today: read the origin from Cors:Origins first.
az webapp config appsettings set --name <api-app> --resource-group <rg> --settings Cors__Origins=https://<web-host>
az webapp config connection-string set --name <api-app> --resource-group <rg> --connection-string-type SQLAzure --settings Default='<connection string>'
```

Check: the deployed web app signs in and lists reports from the deployed API.

### Step 7 — Clean-up backlog (items 10–16)

```powershell
# Remaining hard-coded API paths in the web app
Get-ChildItem "$Web\src\app" -Recurse -Include *.ts | Select-String "'/api/" | Select-Object Path, LineNumber
```

Work the P3 rows top to bottom; each is independent and can ship as its own PR.

### Step 8 — Phosphor icons across the web app (item 17)

One icon set everywhere: the Phosphor web font, regular weight, loaded once for the whole app.

```powershell
Set-Location $Web
npm install @phosphor-icons/web
```

In `angular.json`, add the stylesheet first under `projects → mars-crash-web → architect → build → options → styles`:

```json
"styles": [
  "node_modules/@phosphor-icons/web/src/regular/style.css",
  "src/styles.scss"
]
```

Use it in templates; size with `font-size`, colour follows `currentColor`:

```html
<i class="ph ph-download-simple" aria-hidden="true"></i> PDF
<button type="button" aria-label="Close"><i class="ph ph-x" aria-hidden="true"></i></button>
```

Icon-only buttons always carry `aria-label`. Find the hand-drawn SVGs left to replace:

```powershell
Get-ChildItem "$Web\src\app" -Recurse -Include *.html | Select-String '<svg' |
  Group-Object Path | Sort-Object Count -Descending | Select-Object Count, Name
```

Check: restart `ng serve` (angular.json changes are read at start-up), icons render on the workspace, report page and admin, and the SVG count above reaches 0 outside charts.

## Working with Claude Code

Claude Code only sees files in the repo, so the plan, the conventions and the scanned CR1 all live in the repo, and `CLAUDE.md` at the root points to them. Claude Code reads `CLAUDE.md` at the start of every session.

```powershell
Set-Location $Repo
New-Item -ItemType Directory -Force docs\reference\cr1-form | Out-Null
Copy-Item '<path to blank CR1 scan>.pdf' docs\reference\cr1-form\cr1-blank.pdf
```

Use a blank or redacted CR1 only. A filled-in form holds personal information (POPIA) and must not go into git.

Each session: `Set-Location $Repo; claude`, then ask by item number, for example "Do item 2 from the plan: align web sections C, E, G with the API contracts, then run the Check."

This file is the working source of truth: update item statuses here as they close.

## Risks, decisions and conventions

The biggest risk is shipping untested refactor code; Step 2's smoke test is the gate before anything deploys.

**Risks**

| Risk | Effect | Mitigation |
| --- | --- | --- |
| Refactor compiled only against stand-ins | Runtime mapping gaps (RMG warnings, wrong field names) | Step 2 smoke test; treat any `RMG` warning as an error |
| Errors now ProblemDetails (`detail`) | Old clients show blank error messages | Web store and Flutter `api_error.dart` already read `detail`; check other screens |
| Role read from the login token | Role/office changes apply only after sign-in again | Say so in the UI (done in Users & access) |
| First admin created by hand-run SQL | New environments start with no admin | Item 8: seed from config |
| Hard-coded localhost CORS | Production web blocked by the browser | Step 6: origin from configuration |

**Decisions already made**

- Mapperly, not AutoMapper (AutoMapper is commercial from v15).
- Built-in .NET dependency injection via `AddApplication()` / `AddInfrastructure()` / `AddPersistence()`; no Autofac in this repo.
- EF Core migrations for schema changes, not DbUp.
- One shared Angular layout (`AppLayoutComponent`) owns the header and footer; pages never include them.
- Citizen demotion is held back until a dedicated endpoint exists (item 12).
- Icons: Phosphor web font, regular weight, loaded globally from `angular.json`.

**Conventions**

- API: thin endpoints → services returning `ServiceResult<T>` → `ToHttpResult()`; contracts live in `Application/Contracts`.
- Web: HTTP only in `core/services`, every URL from `environment.apiUrl`; `@if`/`@for` control flow; signals and OnPush; no inline styles; icons from Phosphor only (`ph ph-<name>` classes), no hand-drawn SVG icons.
- Mobile: every write goes through the sync outbox; never call the API directly from a screen.
- One PR per row of the Open work table, named after the item.
