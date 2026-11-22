# MarsCrash
National Digital &amp; Printable CR1 Crash Reporting Platform (South Africa) Built to digitize the official South African CR1 Crash Report Form (`CR-Form`) across 9 Provinces,  Districts, SAPS Stations, and Municipal/Metro Traffic (MMT) Offices, with pixel-faithful CR1 PDF generation and strict POPIA compliance.


Architecture & Tech Stack

- Phase 1 — Backend (`.NET 10 LTS` / C# 14):
  - Clean / Onion Architecture built around generics (`EntityBase<TKey>`, `IRepository<TEntity, TKey>`, `ISpecification<TEntity>`, `Result<T>`)
  - Authentication & POPIA Security: ASP.NET Core EF Core Identity + JWT Access/Refresh Tokens + Email/SMS OTP Activation (inactive by default until OTP-verified; login via ID Number + Password or Email + Password; POPIA anti-enumeration recovery)
  - Database: SQL Server with 4-tier national jurisdiction hierarchy (`Province -> District -> AuthorityOffice`), Row-Level Security (RLS), atomic `MARS_ID` sequences, and centralized `LookupCode` tables
  - PDF Engine:** Exact 4-page CR1 layout renderer (`QuestPDF` + `PDFsharp 6`), automatic **Rule 19** overflow appendices (`Form 1 of N`), vector barcodes, and Rule 31 `CANCELLED` stamps
  - Background Workers: Automated 3-day unsubmitted draft expiry (`New` / `Incomplete` -> `Expired`) with 24h warning notifications
- Phase 2 — Web Frontend (`Angular 22`):
  - Standalone Parent Container (`CrashReportContainerComponent`) + 7 independent standalone Child Section Components (`Section A`–`G`) with progressive `[Save]`
  - Interactive Vehicle Damage SVG (`1–21`), Accident Sketch Canvas (with North Arrow), 3-Column Contributory Factors grid, and Scanned CR1/Evidence Uploads
  - Jurisdiction-scoped Officer & Admin Governance Console (`/admin`)
- Phase 3 — Mobile (`Flutter`):
  - Shared `.NET 10` JWT/OTP API, offline draft caching, native GPS `X/Y` station matching, camera damage photos, and field sketching

Core Lifecycle & CR1 Rules Supported

- Main Record Statuses: `New` | `Incomplete` | `Submitted` | `Expired` (after 3 days) | `Cancelled` *(Rule 31)*
- Report & Evidence Uploads: Supports scanned paper CR1 PDFs, appendices, damage photos, and driver/ID scans with SHA-256 verification and Admin moderation (`PendingReview` -> `Verified` / `Rejected`)
- National Routing & Compliance:
  - Rule 6 & 26: Separate `OccurredAtStation` vs `ReportedAtOffice`
  - Rule 28: Automated digital cross-station transfer queue
  - Rule 29: Regulated 30-day fatal injury amendment with immutable `AuditLog`
  - Rule 30: Automated RTMC / CHoCOR escalation for fatal crashes
  - Rule 24–25: Station-level monthly SAPS 506 delivery batching

Repository Structure

MarsCrash/
├── MarsCrash.slnx                  # .NET 10 XML Solution
├── Directory.Build.props           # Global net10.0 / C# 14 settings
├── docs/                           # Architecture flowcharts, ERDs & ADRs
├── src/
│   ├── MarsCrash.Domain/           # Pure entities, centralized enums, Result<T> (0 external deps)
│   ├── MarsCrash.Application/      # Generic repos, specifications, validators, DTOs
│   ├── MarsCrash.Persistence/      # EF Core 10, IdentityDbContext, SQL RLS & seeders
│   ├── MarsCrash.PdfEngine/        # Exact CR1 4-page PDF & appendix generator
│   ├── MarsCrash.Infrastructure/   # JWT, OTP senders, file storage, 3-day expiry worker
│   └── MarsCrash.Api/              # ASP.NET Core 10 endpoints & OpenAPI
├── tests/
│   ├── MarsCrash.ArchitectureTests/
│   └── MarsCrash.UnitTests/
├── web/                            # Angular 22 standalone application (Phase 2)
└── mobile/                         # Flutter application (Phase 3)
