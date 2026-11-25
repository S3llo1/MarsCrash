# MarsCrash

Digital capture of the South African CR1 crash report (sections A–G).
API: .NET 10 in `src/` · Web: Angular in `web/mars-crash-web` · Mobile: Flutter (separate project).

## Plan
Work from `docs/PROJECT_PLAN.md`. Pick items by number from the Open work table,
follow the matching Execution step and run its Check. Mark the item Done in that file when the Check passes.

## CR1 reference
The official form is `docs/reference/cr1-form/cr1-blank.pdf`.
On-screen sections and the PDF overlay must match its layout, field order and codes.
Read it before changing any section screen, mapping or PDF field.

## Conventions
- API: thin endpoints -> services returning `ServiceResult<T>` -> `ToHttpResult()`; contracts in `Application/Contracts`; Mapperly mappers; built-in DI via `AddApplication()`; EF Core migrations.
- Web: HTTP only in `core/api`; URLs from `environment.apiUrl`; `@if`/`@for`; signals + OnPush; no inline styles; icons are Phosphor (`ph ph-<name>`), never hand-drawn SVG.
- Web structure (`src/app`): `core/` app-wide singletons (`api`, `auth`, `models`, `ui`) — never imports from `features`; `shared/` reusable UI (`components`, `layout`, `styles`); `features/<feature>/<page>/` one folder per screen (component + facade), state in `features/<feature>/data-access`. Kebab-case folders. Import across areas with `@core/…`, `@shared/…`, `@features/…`, `@env/…`; relative only inside a feature.
- Web design system: tokens in `src/styles.scss` (`--ui-*`, `--font-sans`, `--font-mono`; benchmark = admin workspace). Dropdowns show names only, never codes ("Limpopo", not "1. Limpopo").
- Mobile: every write goes through the sync outbox.
- One branch and PR per Open work item.

## Commands (PowerShell)
- API: `dotnet build`; `dotnet run --project src\MarsCrash.Api`
- Migrations: `dotnet ef database update --project src\MarsCrash.Infrastructure --startup-project src\MarsCrash.Api`
- Web: `cd web\mars-crash-web; ng serve`

## Never
- Commit secrets, appsettings with real keys, or filled-in CR1 scans.
