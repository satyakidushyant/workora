# Workora
## Backend Code Structure Documentation
### Version 2.1 — Multi-Tenant Edition

---

## Cover Page

| Field | Value |
|---|---|
| **Project Name** | Workora — 360° HRMS & Payroll SaaS |
| **Document Title** | Backend Code Structure Documentation |
| **Version** | 2.1 |
| **Author** | Principal .NET Architecture Team |
| **Created Date** | July 2, 2026 |
| **Last Updated** | December 4, 2026 |
| **Audience** | Backend developers, new team members, code reviewers, AI coding agents |
| **Companion documents** | `MultiTenancy_Architecture.md` (tenancy — **authoritative**), `TechnicalDocument.md`, `Workora_FRD.md`, `Workora_Full_Frontend_Backend_Logic.md` |

### Revision History

| Version | Date | Description |
|---|---|---|
| 1.0 | 2026-07-02 | Baseline release, companion to Technical Documentation v1.0 |
| 1.1 | 2026-07-15 | Sections 22–23 synced with the ~202-endpoint API audit |
| 2.0 | 2026-12-03 | **Multi-tenant edition.** Folder trees re-verified against `backend/src` (commit `8494df4`) and drift fixed (NLog not Serilog, Cloudinary not local storage, `Workora.slnx`, real test project names, `ApiResponse.IsSuccess`, `int Id` + `Guid Uuid`, `CurrentUserService` in API). Added tenancy components (Tenant → Companies, `ITenantContext`, named EF Core query filters, `TenantStampingInterceptor`, `TenantResolutionMiddleware`, module licensing). New §16 *Multi-Tenancy (Code-Level)*. All templates made tenant-aware. Standards adopted from the JaXmart backend rules (anti-IDOR, `AsNoTracking` + projection, page-size clamp, rate-limit policies, file upload magic-byte checks, async 202 jobs, idempotency). New §40 *Rules for AI Coding Agents*. |
| 2.1 | 2026-12-04 | §40 rewritten as the authoritative module code standard (AuthController-style controllers, grouped handlers, actor pattern, DTO `From` mappers, `{Module}Messages`/`{Module}Limits`, hand-edited migrations with same-tenant keys and RLS). §4.2 module layout corrected to the real `Commands/Queries/Validators/DTOs/Handlers/Common` folders. |

### How to read file markers in this document

| Marker | Meaning |
|---|---|
| *(no marker)* | File/folder exists in `backend/src` today. |
| **(planned — MT P1…P5)** | Required by the multi-tenancy migration plan; phase number from `MultiTenancy_Architecture.md` §16. |
| **(planned)** | Agreed design, not tied to a tenancy phase. |
| **(legacy — remove in MT P2)** | Exists today, must be deleted when its replacement lands. |

---

## Table of Contents

1. Introduction
2. Solution Structure
3. Projects
4. Folder Structure (Detailed, by Project)
5. Dependency Flow
6. Dependency Injection
7. Entity Design
8. Repository Pattern
9. Unit Of Work
10. CQRS (Commands, Queries, Handlers, Pipeline)
11. Validation
12. AutoMapper & Projection
13. Authentication (Code-Level)
14. Authorization (Code-Level)
15. Middleware
16. **Multi-Tenancy (Code-Level)**
17. Response Model
18. Error Handling
19. Database
20. Naming Standards
21. Code Standards
22. Commenting Standards
23. Worked Module (Employee)
24. Complete Module Structure (All Modules)
25. Dependency Graph
26. Sequence Diagram — API Request
27. Code Templates (Production-Ready, Tenant-Aware)
28. NuGet Packages
29. appsettings.json
30. Developer Workflow
31. Git Strategy
32. Testing Structure
33. Logging Standards
34. Security Standards
35. Performance Standards
36. Coding Checklist
37. Pull Request Checklist
38. Deployment Checklist
39. Drift Register (Doc vs Code)
40. **Module Code Standard and Rules for AI Coding Agents** (authoritative)
41. Appendix

---

## 1. Introduction

This document is the **developer-facing companion** to the *Workora Backend Technical Documentation*. The Technical Documentation explains **what** the system does and **why**; this document explains **how the code is organized** — every project, folder, base class and naming rule — so a new developer can clone the repository and contribute without asking "where does X go?".

Version 2.0 makes Workora a **multi-tenant SaaS** at code level. The tenancy model is fixed by `MultiTenancy_Architecture.md` (ADR-MT-01…05):

| Decision | Code consequence |
|---|---|
| Tenant = customer organization that owns **one or more Companies** | New `Tenant` aggregate above `Company`; every tenant-owned row carries `TenantId`; company-level rows also carry `CompanyId`. |
| Shared PostgreSQL DB, shared schema | EF Core **named global query filters** (`SoftDelete`, `Tenant`, `Company`) + `TenantStampingInterceptor`; PostgreSQL RLS later. |
| Tenant from JWT claims only (`tid`, `cid`) | `TenantResolutionMiddleware` fills a scoped `ITenantContext`; handlers never compute the tenant. |
| Keep the six projects | Tenancy is added to existing layers — no new projects except two test projects. |
| Only `Guid Uuid` leaves the API | Routes, claims and headers use Uuids; `int Id` stays internal. |

> ⚠️ **If this document and `MultiTenancy_Architecture.md` disagree on tenancy, the tenancy spec wins** and this document must be fixed.

---

## 2. Solution Structure

```mermaid
graph TD
    SLN[Workora.slnx]
    SLN --> API[Workora.API]
    SLN --> APP[Workora.Application]
    SLN --> DOM[Workora.Domain]
    SLN --> INF[Workora.Infrastructure]
    SLN --> PER[Workora.Persistence]
    SLN --> SHR[Workora.Shared]
    SLN --> UT[Workora.Application.UnitTests]
    SLN --> IT[Workora.API.IntegrationTests]
    SLN --> AT[Workora.ArchitectureTests - planned MT P5]

    API -->|references| APP
    API -.->|composition root only| INF
    API -.->|composition root only| PER
    APP --> DOM
    APP --> SHR
    INF --> APP
    INF --> DOM
    PER --> APP
    PER --> DOM
    UT --> APP
    IT --> API
    AT -.->|inspects assemblies| DOM
```

```
backend/
├── Workora.slnx                     # XML solution format (.NET 10)
├── Dockerfile
├── docker-compose.yml               # API + PostgreSQL + Redis
├── docs/
│   ├── MultiTenancy_Architecture.md # authoritative tenancy spec
│   ├── TechnicalDocument.md
│   ├── CodeStructure.md             # this file
│   ├── Workora_FRD.md
│   └── Workora_Full_Frontend_Backend_Logic.md
├── src/
│   ├── Workora.API/
│   ├── Workora.Application/
│   ├── Workora.Domain/
│   ├── Workora.Infrastructure/
│   ├── Workora.Persistence/
│   └── Workora.Shared/
└── tests/
    ├── Workora.Application.UnitTests/
    ├── Workora.API.IntegrationTests/
    └── Workora.ArchitectureTests/   (planned — MT P5)
```

> **Note:** There is no `Directory.Packages.props` yet; package versions are set per `.csproj`. Adding Central Package Management is **(planned)** — until then, keep the same version of a package (e.g. `MediatR 14.2.0` in Domain and Application) by hand.

---

## 3. Projects

| Project | Type | References | Responsibility |
|---|---|---|---|
| `Workora.Domain` | Class library | MediatR (for `INotification` only) | Entities, value objects, enums, domain events, domain exceptions, repository interfaces, **tenancy markers** (`ITenantEntity`, `ITenantOptional`, `ICompanyScoped`). |
| `Workora.Application` | Class library | Domain, Shared | Commands, queries, handlers, DTOs, validators, pipeline behaviors, AutoMapper profiles, service interfaces incl. **`ITenantContext`**. |
| `Workora.Infrastructure` | Class library | Application, Domain | JWT/token, password hashing, SMTP email, Cloudinary storage, Redis/memory cache, **tenant-aware cache & storage paths**, background jobs (planned). |
| `Workora.Persistence` | Class library | Application, Domain | `AppDbContext`, EF configurations, migrations, repositories, seeders, **query filters & tenancy interceptors**. |
| `Workora.Shared` | Class library | none | `ApiResponse<T>`, `PagedResponse<T>`, `ErrorResponse`, guard clauses, and every constant: `Constants/Messages`, `Logging`, `Authorization`, `Errors`, `Infrastructure`, `Domain` (§21). |
| `Workora.API` | ASP.NET Core Web API | Application (+ Infrastructure/Persistence at composition root) | Controllers, middleware, authorization policies, `CurrentUserService`, **`TenantResolutionMiddleware`**, `Program.cs`. |
| `Workora.Application.UnitTests` | xUnit | Application | Handler/validator/domain tests with Moq + FluentAssertions. |
| `Workora.API.IntegrationTests` | xUnit | API | `WebApplicationFactory<Program>` tests, incl. **tenant isolation suite** (AC-MT-01…14). |
| `Workora.ArchitectureTests` (planned — MT P5) | xUnit + NetArchTest | all `src` | Layer rules and tenancy rules (spec §14.2). |

> ⚠️ **Warning:** `Application` must **never** reference `Infrastructure` or `Persistence`. A handler that needs email depends on `IEmailService` (Application), implemented by `SmtpEmailService` (Infrastructure).
>
> **Drift note:** `Persistence` references `Application` today (it needs `ICurrentUserService`/`ITenantContext` for filters and interceptors). That is allowed and intended — v1.1 of this document wrongly said Persistence referenced Domain only.

---

## 4. Folder Structure (Detailed, by Project)

### 4.1 `Workora.Domain`

```
Workora.Domain/
├── Common/
│   ├── BaseEntity.cs                 # int Id, Guid Uuid, IsActive, domain-event list
│   ├── AuditableEntity.cs            # CreatedAt/By, UpdatedAt/By, IsDeleted, DeletedAt/By
│   ├── ISoftDeletable.cs
│   ├── IDomainEvent.cs               # : MediatR.INotification
│   ├── ValueObject.cs
│   ├── ITenantEntity.cs              (planned — MT P1)  int TenantId + AssignTenant()
│   ├── ITenantOptional.cs            (planned — MT P1)  int? TenantId (platform-or-tenant rows)
│   └── ICompanyScoped.cs             (planned — MT P1)  int CompanyId
├── Entities/                         # 53 today, one file per entity
│   ├── Company.cs                    # becomes ITenantEntity (MT P1)
│   ├── Branch.cs, Department.cs, Designation.cs, Employee.cs, …
│   ├── SubscriptionPlan.cs           # gains Code, MaxCompanies, TrialDays, IsPublic
│   ├── User.cs, Role.cs, UserRole.cs, RolePermission.cs, Permission.cs
│   ├── Tenant.cs                     (planned — MT P1)
│   ├── TenantSubscription.cs         (planned — MT P4)
│   ├── PlanModule.cs                 (planned — MT P4)
│   ├── TenantModuleOverride.cs       (planned — MT P4)
│   └── UserCompanyAccess.cs          (planned — MT P3)
├── Enums/                            # 34 today
│   ├── EmploymentStatus.cs, LeaveRequestStatus.cs, PayrollStatus.cs, …
│   ├── SubscriptionBillingCycle.cs
│   ├── TenantStatus.cs               (planned — MT P1)  Provisioning|Trial|Active|PastDue|Expired|Suspended|Cancelled|Purged
│   ├── SubscriptionStatus.cs         (planned — MT P4)
│   └── UserType.cs                   (planned — MT P3)  Platform|Tenant
├── Events/
│   ├── Authentication/PasswordResetRequestedEvent.cs
│   ├── Users/UserCreatedEvent.cs, UserDeactivatedEvent.cs
│   └── Tenancy/                      (planned — MT P4)
│       ├── TenantProvisionedEvent.cs
│       ├── TenantSuspendedEvent.cs
│       └── CompanyCreatedEvent.cs
├── Exceptions/
│   ├── DomainException.cs
│   ├── CrossTenantWriteException.cs      (planned — MT P2)
│   └── TenantContextMissingException.cs  (planned — MT P2)
├── Extensions/
│   └── EnumExtensions.cs
├── Interfaces/                       # repository contracts (Domain owns them)
│   ├── IRepository.cs, IGenericRepository.cs, IUnitOfWork.cs
│   ├── IEmployeeRepository.cs, IBranchRepository.cs, … (one per aggregate, 39 files)
│   ├── ITenantRepository.cs          (planned — MT P1)
│   └── ITenantSubscriptionRepository.cs (planned — MT P4)
└── ValueObjects/
    └── EmailAddress.cs               # Money / DateRange (planned)
```

| Folder | Explanation |
|---|---|
| `Common/` | Base classes and **marker interfaces**. A marker decides which global filter an entity receives — adding `ITenantEntity` to a class is how it becomes tenant-isolated. |
| `Entities/` | Aggregate roots and child entities: private setters, static `Create(...)` factories, behaviour methods. Persistence-ignorant. Each entity's **scope** (Platform / Platform-or-Tenant / Tenant / Company) is fixed in spec §3.1. |
| `Enums/` | Domain enumerations stored as strings (`HasConversion<string>()`). |
| `Events/` | Domain events grouped by module subfolder; dispatched after `SaveChanges` by `PublishDomainEventsInterceptor`. Tenancy events carry `TenantId`. |
| `Exceptions/` | Domain exceptions translated by `GlobalExceptionMiddleware`. |
| `Interfaces/` | Repository contracts (Dependency Inversion — Persistence implements). |
| `ValueObjects/` | Immutable, compared by value (`EmailAddress` normalises + validates). |

> **Drift note:** v1.1 listed a `Specifications/` folder. It does not exist; repositories expose purpose-named methods instead. Do not add a Specification framework without an ADR.

### 4.2 `Workora.Application`

```
Workora.Application/
├── DependencyInjection.cs            # AddApplication()
├── Common/
│   ├── Behaviors/
│   │   ├── ValidationBehavior.cs
│   │   ├── LoggingBehavior.cs
│   │   ├── TransactionBehavior.cs
│   │   └── CachingBehavior.cs        (planned)  queries implementing ICacheableQuery
│   ├── Exceptions/
│   │   ├── ValidationException.cs, NotFoundException.cs,
│   │   ├── ForbiddenException.cs, UnauthorizedException.cs
│   │   └── BusinessRuleException.cs  (planned — MT P4)  422 + ErrorCode (seat cap, etc.)
│   ├── Interfaces/
│   │   ├── ICurrentUserService.cs    # UserId, IsAuthenticated, IsInRole, HasPermission
│   │   ├── ITenantContext.cs         (planned — MT P2)
│   │   ├── ITenantContextSetter.cs   (planned — MT P2)
│   │   ├── ITenantResolutionService.cs (legacy — remove in MT P2)
│   │   ├── IModuleLicenseService.cs  (planned — MT P4)
│   │   ├── ISeatLimitService.cs      (planned — MT P4)
│   │   ├── ICacheService.cs, IEmailService.cs, IFileStorageService.cs,
│   │   ├── IPdfGenerationService.cs, IPasswordHasher.cs, ITokenService.cs,
│   │   └── IDateTimeProvider.cs
│   └── Models/
│       ├── PagedQueryBase.cs         # PageNumber, PageSize (clamped 1..100), SearchTerm, SortBy
│       ├── PagedResult.cs
│       └── TenantContextSnapshot.cs  (planned — MT P2)
└── Features/                         # 37 module folders today
    ├── Authentication/  Users/  Roles/  Permissions/
    ├── Companies/  Branches/  Departments/  Designations/  FinancialYears/  Holidays/
    ├── Employees/  Onboarding/  Recruitment/  Training/  Performance/
    ├── Attendance/  Shifts/  Overtime/  Leave/  FieldTracking/
    ├── Payroll/  Compliance/  Loans/  Expenses/
    ├── Assets/  Tasks/  Helpdesk/  Documents/  Policies/
    ├── Notifications/  Reports/  Dashboard/  AuditLogs/  SystemSettings/  WorkoraAI/
    ├── SuperAdmin/                   # plans + organizations (= tenants) + metrics
    ├── Tenant/                       (planned — MT P3)  GetMyTenant, UpdateMyTenant, GetSupportAccessLog
    └── Platform/                     (planned — MT P4)  ProvisionTenant, ChangeSubscription, SetModuleOverrides, CancelTenant, PurgeTenant
```

Inside each module folder (see §40 for the full standard):

```
Features/{Module}/
├── Commands/{Verb}{Thing}Command.cs          # one record per file
├── Queries/Get{Thing}Query.cs
├── Validators/{Command}Validator.cs
├── DTOs/{Thing}Dto.cs, {Thing}Request.cs, {Thing}ActionsDto.cs
├── Handlers/{Module}CommandHandlers.cs       # grouped IRequestHandler classes
│           {Module}QueryHandlers.cs
├── Common/{Module}Actor.cs                   # who may do what (modules with per-record rules)
│         I{Module}ActorResolver.cs, {Module}ActorResolver.cs
├── EventHandlers/                            # optional: INotificationHandler<TEvent>
└── Mappings/{Module}MappingProfile.cs        # older modules only; new modules use static DTO.From(...)
```

| Folder | Explanation |
|---|---|
| `Common/Behaviors/` | MediatR `IPipelineBehavior<,>` applied to every request. |
| `Common/Interfaces/` | Contracts implemented by Infrastructure/Persistence/API. `ITenantContext` is the **only** source of tenant/company scope in a handler. |
| `Common/Models/` | Paging base record and result shapes. All list queries inherit `PagedQueryBase` (gives the page-size clamp for free). |
| `Features/{Module}/Commands`, `Queries`, `Validators` | One public type per file; a validator for every command that takes input. |
| `Features/{Module}/Handlers/` | Handlers grouped by module (commands, queries); each resolves the actor, loads, checks the allowed action, calls the entity, saves once. |
| `Features/{Module}/Common/` | The module's actor record and its resolver. |
| `Features/SuperAdmin`, `Features/Platform` | The **only** folders allowed to call `IgnoreQueryFilters([QueryFilters.Tenant])` (enforced by architecture test). |

### 4.3 `Workora.Infrastructure`

```
Workora.Infrastructure/
├── DependencyInjection.cs            # AddInfrastructure(config)
├── Authentication/
│   ├── JwtSettings.cs
│   ├── TokenService.cs               # + tid, cid, utype, sv claims (MT P2)
│   └── PasswordHasher.cs             # BCrypt
├── Caching/
│   ├── RedisCacheService.cs          # used when Redis is configured
│   ├── MemoryCacheService.cs         # fallback
│   └── TenantCacheKeyBuilder.cs      (planned — MT P5)  t:{tenantUuid}: / p: prefixes
├── Email/
│   ├── SmtpEmailService.cs
│   └── Templates/                    (planned)  per-tenant overridable templates
├── Services/
│   ├── TenantResolutionService.cs    (legacy — remove in MT P2)
│   ├── TenantContext.cs              (planned — MT P2)  scoped ITenantContext + ITenantContextSetter
│   ├── TenantCatalogCache.cs         (planned — MT P2)  tenant:{uuid} → id, status, modules (TTL 5 min)
│   ├── ModuleLicenseService.cs       (planned — MT P4)
│   ├── SeatLimitService.cs           (planned — MT P4)
│   └── DateTimeProvider.cs           (planned)
├── Storage/
│   ├── CloudinarySettings.cs
│   ├── CloudinaryFileStorageService.cs # folder: tenants/{tenantUuid}/companies/{companyUuid}/{module}/… (MT P5)
│   └── FileSignatureValidator.cs     (planned)  magic-byte check for PDF/JPEG/PNG
├── Pdf/                              (planned)  QuestPDF payslip / offer letter / Form 16
└── BackgroundJobs/                   (planned — MT P5)
    ├── TenantJobRunner.cs            # sets ITenantContext per job
    ├── LeaveAccrualJob.cs            # iterates tenants, one scope each
    ├── DocumentExpiryNotifierJob.cs
    ├── TenantDataExportJob.cs
    └── TenantPurgeJob.cs
```

> **Drift note:** v1.1 placed `CurrentUserService` here; it actually lives in `Workora.API/Services/`. It stays in API because it reads `HttpContext`.

### 4.4 `Workora.Persistence`

```
Workora.Persistence/
├── AppDbContext.cs                   # DbSets, IUnitOfWork, ApplyConfigurationsFromAssembly, filter convention
├── DependencyInjection.cs            # AddPersistence(config): Npgsql + snake_case + interceptors + repositories
├── QueryFilters.cs                   (planned — MT P2)  const names: SoftDelete, Tenant, Company
├── Configurations/                   # one IEntityTypeConfiguration<T> per entity
│   ├── EmployeeConfiguration.cs, CompanyConfiguration.cs, …
│   └── TenantConfiguration.cs        (planned — MT P1)
├── Interceptors/
│   ├── PublishDomainEventsInterceptor.cs
│   ├── TenantStampingInterceptor.cs  (planned — MT P2)
│   ├── AuditableEntityInterceptor.cs (planned — MT P2)  moves audit stamping out of AppDbContext.SaveChangesAsync
│   └── TenantConnectionInterceptor.cs (planned — MT P5)  set_config('app.tenant_id') for RLS
├── Migrations/                       # EF Core generated
├── Repositories/
│   ├── GenericRepository.cs
│   ├── EmployeeRepository.cs, BranchRepository.cs, … (one per aggregate)
│   ├── AnalyticsRepository.cs        # dashboard/report aggregates
│   └── TenantRepository.cs           (planned — MT P1)
└── Seeders/
    ├── DatabaseSeeder.cs             # permissions, system roles, dev data
    ├── PermissionCatalog.cs          # module.action catalogue
    └── TenantTemplateSeeder.cs       (planned — MT P4)  default leave types, shift, holidays per new company
```

> **Drift note:** v1.1 listed `AuditSaveChangesInterceptor`, `SoftDeleteInterceptor`, `PermissionSeeder`, `RoleSeeder`, `DevelopmentDataSeeder`. None exist. Audit timestamps are set in `AppDbContext.SaveChangesAsync`; seeding is one `DatabaseSeeder` + `PermissionCatalog`.

### 4.5 `Workora.Shared`

```
Workora.Shared/
├── Guards/
│   └── Guard.cs
├── Responses/
│   ├── ApiResponse.cs                # IsSuccess, Data, Message, Errors, CorrelationId (+ ErrorCode — MT P2)
│   ├── PagedResponse.cs
│   └── ErrorResponse.cs              # FieldError
└── Constants/                        # JaxMart layout: one static class of `const` values per file
    ├── Messages/                     # <Area>Messages: every user-facing text (EmployeeMessages.NotFound, …); "…Format" = string.Format template
    ├── Logging/                      # <Area>LogMessages: structured log templates ("Purged tenant {TenantCode} …")
    ├── Authorization/                # PolicyNames, ApiPolicyNames, ModuleCodes, RoleNames, ClaimNames, PermissionPrefixes, TenancyClaims, TenancyPermissions
    ├── Errors/                       # ErrorCodes, TenancyErrorCodes (spec §13)
    ├── Infrastructure/               # ApiHostSettings, ContentTypes, SecurityHeaders, TenancyHeaders
    └── Domain/                       # business limits and codes: LoanLimits, OvertimeLimits, ExpenseLimits, TaxDeclarationLimits, StatutoryCodes, LeaveApprovalRoles
```

> **Drift note:** v1.1 listed `Constants/` and `Extensions/` in Shared — they do not exist yet. Role and claim names are string literals today (`"SuperAdmin"`, `"permission"`); moving them into constants is part of MT P2.

### 4.6 `Workora.API`

```
Workora.API/
├── Program.cs                        # composition root + pipeline order
├── appsettings.json / appsettings.Development.json
├── nlog.config
├── Workora.API.http
├── Controllers/v1/                   # 38 controllers today
│   ├── AuthController.cs             # + POST auth/switch-company (MT P3)
│   ├── SuperAdminController.cs       # /api/v1/superadmin — plans, organizations (= tenants), metrics
│   ├── CompaniesController.cs        # /company (active) + /companies (tenant's companies)
│   ├── TenantController.cs           (planned — MT P3)  /api/v1/tenant
│   ├── UsersController.cs, RolesController.cs, PermissionsController.cs
│   ├── BranchesController.cs, DepartmentsController.cs, DesignationsController.cs,
│   │   FinancialYearsController.cs, HolidaysController.cs, ShiftsController.cs
│   ├── EmployeesController.cs, OnboardingController.cs, RecruitmentController.cs,
│   │   TrainingController.cs, PerformanceController.cs
│   ├── AttendanceController.cs, OvertimeController.cs, LeaveController.cs, FieldTrackingController.cs
│   ├── PayrollController.cs, PayheadsController.cs, ComplianceController.cs,
│   │   LoansController.cs, ExpensesController.cs
│   ├── AssetsController.cs, TasksController.cs, HelpdeskController.cs,
│   │   DocumentsController.cs, PoliciesController.cs
│   └── NotificationsController.cs, ReportsController.cs, DashboardController.cs,
│       AuditLogsController.cs, SystemSettingsController.cs, WorkoraAiController.cs
├── Converters/
│   └── StringSanitizerJsonConverter.cs   # HtmlSanitizer on every inbound string
├── Extensions/
│   └── AuthorizationPolicyExtensions.cs  # AddWorkoraAuthorization()
├── Middleware/
│   ├── GlobalExceptionMiddleware.cs
│   ├── RequestResponseLoggingMiddleware.cs
│   ├── SecurityHeadersMiddleware.cs
│   ├── UserContextMiddleware.cs          # NLog scope: UserId (+ TenantId, CompanyId, SupportMode — MT P2)
│   └── TenantResolutionMiddleware.cs     (planned — MT P2)
├── Policies/
│   ├── PermissionPolicyProvider.cs
│   ├── PermissionRequirement.cs
│   ├── PermissionAuthorizationHandler.cs
│   ├── RequiresModuleAttribute.cs        (planned — MT P4)
│   ├── ModuleRequirement.cs              (planned — MT P4)
│   └── ModuleLicenseAuthorizationHandler.cs (planned — MT P4)
├── Services/
│   └── CurrentUserService.cs             # ICurrentUserService from HttpContext claims
└── Properties/launchSettings.json
```

> **Drift note:** v1.1 listed `CorrelationIdMiddleware`, `RequestLoggingMiddleware`, `Filters/ApiExceptionFilter.cs`, `SwaggerServiceExtensions`, `AuthenticationServiceExtensions`. None exist; Swagger and JWT are configured inline in `Program.cs`. Correlation id is **(planned)**.

---

## 5. Dependency Flow

```mermaid
flowchart LR
    Domain((Domain))
    Shared((Shared))
    Application[Application] --> Domain
    Application --> Shared
    Infrastructure[Infrastructure] --> Application
    Infrastructure --> Domain
    Persistence[Persistence] --> Application
    Persistence --> Domain
    API[API] --> Application
    API -.composition root.-> Infrastructure
    API -.composition root.-> Persistence
```

Where tenancy pieces live, by layer:

| Concern | Contract (inner layer) | Implementation (outer layer) |
|---|---|---|
| Scope markers | `Domain/Common/ITenantEntity`, `ITenantOptional`, `ICompanyScoped` | entities |
| Tenant scope of request | `Application/Common/Interfaces/ITenantContext` | `Infrastructure/Services/TenantContext` (scoped) |
| Filling the context | `ITenantContextSetter` | `API/Middleware/TenantResolutionMiddleware`, `Infrastructure/BackgroundJobs/TenantJobRunner`, login handler |
| Enforcing on reads | — | `Persistence/AppDbContext` named filters |
| Enforcing on writes | — | `Persistence/Interceptors/TenantStampingInterceptor` |
| Module licence | `IModuleLicenseService` | `Infrastructure/Services/ModuleLicenseService` + `API/Policies/ModuleLicenseAuthorizationHandler` |

---

## 6. Dependency Injection

Each project exposes one `DependencyInjection.cs` extension. `Program.cs` stays a short composition root:

```csharp
// Program.cs (abridged; real file wraps startup in NLog try/catch)
builder.Host.UseNLog();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new StringSanitizerJsonConverter()));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddPersistence(builder.Configuration);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(/* … */);
builder.Services.AddWorkoraAuthorization();       // permission + module policies
builder.Services.AddRateLimiter(/* see §34 */);
builder.Services.AddHealthChecks().AddNpgSql(connectionString);
```

```csharp
// Application/DependencyInjection.cs
public static IServiceCollection AddApplication(this IServiceCollection services)
{
    var asm = typeof(DependencyInjection).Assembly;
    services.AddMediatR(cfg =>
    {
        cfg.RegisterServicesFromAssembly(asm);
        // Registration order = execution order (outermost first) — actual code
        cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));
    });
    services.AddValidatorsFromAssembly(asm);
    services.AddAutoMapper(cfg => { }, asm);
    return services;
}
```

```csharp
// Persistence/DependencyInjection.cs — target (MT P2)
services.AddScoped<TenantStampingInterceptor>();
services.AddScoped<AuditableEntityInterceptor>();
services.AddScoped<PublishDomainEventsInterceptor>();

services.AddDbContext<AppDbContext>((sp, options) =>
    options.UseNpgsql(connectionString)
           .UseSnakeCaseNamingConvention()
           .AddInterceptors(
               sp.GetRequiredService<TenantStampingInterceptor>(),      // 1. tenant/company guard
               sp.GetRequiredService<AuditableEntityInterceptor>(),     // 2. audit columns
               sp.GetRequiredService<PublishDomainEventsInterceptor>())); // 3. events after save
```

**Service lifetimes**

| Service | Lifetime | Why |
|---|---|---|
| `AppDbContext`, repositories, `IUnitOfWork` | Scoped | One per request |
| `ICurrentUserService` | Scoped | Reads `HttpContext` |
| `ITenantContext` / `ITenantContextSetter` (same instance) | **Scoped** | Set once per request/job; **never Singleton** |
| `TenantCatalogCache`, `ICacheService` | Singleton | Stateless over Redis; tenant prefix comes from `ITenantContext` passed per call |
| `ITokenService`, `IPasswordHasher` | Singleton | Stateless |
| `IEmailService`, `IFileStorageService` | Scoped | May read tenant context for sender/folder |
| Interceptors | Scoped | Depend on `ITenantContext` |
| MediatR handlers | Transient | Registered by `AddMediatR` |

> ⚠️ A Singleton that captures `ITenantContext` would leak one tenant's scope into another request. Singletons must resolve tenant data per call (pass it in, or use `IServiceScopeFactory`).

---

## 7. Entity Design

```csharp
// Domain/Common/BaseEntity.cs (actual)
public abstract class BaseEntity
{
    public int Id { get; set; }                       // internal PK/FK — never leaves the API
    public Guid Uuid { get; set; } = Guid.NewGuid();  // external identifier (routes, claims, DTOs)
    public bool IsActive { get; set; } = true;

    private readonly List<IDomainEvent> _domainEvents = new();
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();
    public void AddDomainEvent(IDomainEvent e) => _domainEvents.Add(e);
    public void ClearDomainEvents() => _domainEvents.Clear();
}

// Domain/Common/AuditableEntity.cs (actual)
public abstract class AuditableEntity : BaseEntity, ISoftDeletable
{
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}
```

```csharp
// Domain/Common/ITenantEntity.cs (planned — MT P1)
/// <summary>Row owned by exactly one tenant. Receives the "Tenant" query filter.</summary>
public interface ITenantEntity
{
    int TenantId { get; }
    /// <summary>Sets the tenant once. Throws DomainException if a different tenant is already set.</summary>
    void AssignTenant(int tenantId);
}

/// <summary>Row that is either platform-wide (TenantId null) or tenant-owned (Role, User, SystemSetting, AuditLog…).</summary>
public interface ITenantOptional { int? TenantId { get; } }

/// <summary>Row owned by one company inside a tenant. Always combined with ITenantEntity.</summary>
public interface ICompanyScoped { int CompanyId { get; } }
```

Entity rules:

| Rule | Detail |
|---|---|
| E-01 | Private setters; state changes only through methods (`Terminate()`, `Approve()`). |
| E-02 | Static `Create(...)` factory; private parameterless ctor for EF Core. |
| E-03 | Every entity has exactly one tenancy scope (spec §3.1). Child rows (e.g. `LeaveBalance`) carry `TenantId` and `CompanyId` **directly**, copied from the parent in `Create(...)`. |
| E-04 | `TenantId`/`CompanyId` have **no public setter**. `TenantId` is set by `AssignTenant` (interceptor); `CompanyId` is a factory argument. |
| E-05 | Never put `TenantId` in a factory parameter that comes from a request DTO. |
| E-06 | Moving an employee to another company = new `Employee` (exit + rehire, `PreviousEmployeeId`). There is no `ChangeCompany()` method. |

| Class | Explanation |
|---|---|
| `BaseEntity` | Identity (`Id` + `Uuid`), active flag, domain events. |
| `AuditableEntity` | Audit + soft-delete columns. Almost all entities derive from this. |
| `ISoftDeletable` | Marker for the `SoftDelete` named filter (applied by convention). |
| `ITenantEntity` / `ITenantOptional` / `ICompanyScoped` | Markers for the `Tenant` and `Company` named filters and for `TenantStampingInterceptor`. |

---

## 8. Repository Pattern

```csharp
// Domain/Interfaces/IRepository.cs (actual shape)
public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<T?> GetByUuidAsync(Guid uuid, CancellationToken ct = default);
    Task<T> AddAsync(T entity, CancellationToken ct = default);
    void Update(T entity);
    void Remove(T entity);
}
```

- `GenericRepository<T>` implements CRUD once; specific repositories (`EmployeeRepository : GenericRepository<Employee>, IEmployeeRepository`) add only aggregate-specific queries.
- **Repositories never take `tenantId`/`companyId` parameters for isolation.** The global filters already restrict every `DbSet`. A repository method may accept `companyId` only as a *business narrowing* (e.g. "payroll runs of the active company"), and the value must come from `ITenantContext.CompanyId`.
- Read methods use `AsNoTracking()` and return DTOs via `ProjectTo<T>()` where the result is a list.
- Uniqueness checks (`IsEmployeeCodeUniqueAsync`) are naturally tenant/company-scoped because they run through filters; the matching DB unique index must also include `tenant_id`/`company_id` (spec §11.3).

> **Legacy pattern to remove (MT P2):** methods such as `BranchRepository.GetPagedListAsync(…, int? companyId, …)` that receive a company id computed by `ITenantResolutionService`. Replace with filter-based queries.

---

## 9. Unit Of Work

```csharp
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
```

`AppDbContext` implements `IUnitOfWork`. Handlers stage changes through repositories and call `SaveChangesAsync` once; `TransactionBehavior` wraps commands in a DB transaction. During `SaveChangesAsync` the interceptors run in this order: **TenantStamping → AuditableEntity → PublishDomainEvents** (MT P2).

```mermaid
sequenceDiagram
    participant H as Handler
    participant R as Repository
    participant UoW as AppDbContext
    participant TI as TenantStampingInterceptor
    participant DB as PostgreSQL
    H->>R: AddAsync(entity)
    H->>UoW: SaveChangesAsync()
    UoW->>TI: SavingChanges
    TI->>TI: stamp TenantId, check CompanyId ∈ allowed, block tenant change
    UoW->>DB: INSERT … (tenant_id, company_id, …)
    DB-->>UoW: OK
    UoW-->>H: rows affected
```

---

## 10. CQRS (Commands, Queries, Handlers, Pipeline)

> The handler sample below shows the pipeline and tenancy checks. For the file layout, grouped handlers, the actor pattern and DTO mapping used in all modules today, follow **§40**.

```mermaid
flowchart TB
    Ctrl[Controller] -->|Send| M[IMediator]
    M --> P1[ValidationBehavior]
    P1 --> P2[LoggingBehavior]
    P2 --> P3[TransactionBehavior - commands]
    P3 --> P4[CachingBehavior - queries, planned]
    P4 --> D{Command or Query?}
    D -->|Command| CH[Command Handler]
    D -->|Query| QH[Query Handler]
    CH --> Repo1[Repository / UoW - tracked]
    QH --> Repo2[AsNoTracking + ProjectTo]
```

Tenant checks happen **before** MediatR: `TenantResolutionMiddleware` (status gate) → authorization (module + permission). A handler can assume `ITenantContext` is valid.

- **Commands** mutate state and return `ApiResponse<TDto>` / `ApiResponse<Guid>` / `ApiResponse<bool>`.
- **Queries** are read-only, inherit `PagedQueryBase` when listing, use `AsNoTracking()` + projection.
- **Handlers** return `ApiResponse<T>` (actual convention) and are the only place orchestration happens.
- **Request records never contain `TenantId`.** They may contain `CompanyUuid` only where the user legitimately chooses a company (e.g. TenantAdmin reports across companies), validated against `AllowedCompanyIds`.

```csharp
// Features/Employees/Commands/CreateEmployee/CreateEmployeeCommand.cs
public record CreateEmployeeCommand(
    string FirstName,
    string LastName,
    string Email,
    DateOnly DateOfBirth,
    Guid DepartmentUuid,
    Guid DesignationUuid,
    Guid BranchUuid,
    Guid? ManagerUuid) : IRequest<ApiResponse<EmployeeDto>>;
```

```csharp
// CreateEmployeeCommandHandler.cs — tenant-aware (target)
public async Task<ApiResponse<EmployeeDto>> Handle(CreateEmployeeCommand request, CancellationToken ct)
{
    var companyId = _tenant.CompanyId!.Value;                     // active company from token

    // MT-I-02: load every reference through filtered repositories (foreign tenant → 404)
    var department = await _departments.GetByUuidAsync(request.DepartmentUuid, ct)
        ?? throw new NotFoundException(nameof(Department), request.DepartmentUuid);
    if (department.CompanyId != companyId)
        throw new NotFoundException(nameof(Department), request.DepartmentUuid);
    var designation = await _designations.GetByUuidAsync(request.DesignationUuid, ct)
        ?? throw new NotFoundException(nameof(Designation), request.DesignationUuid);
    var branch = await _branches.GetByUuidAsync(request.BranchUuid, ct)
        ?? throw new NotFoundException(nameof(Branch), request.BranchUuid);

    await _seatLimit.EnsureCanAddAsync(1, ct);                     // 422 PLAN_SEAT_CAP_EXCEEDED

    var code = await _codeGenerator.NextAsync(companyId, ct);
    var employee = Employee.Create(code, companyId, request.FirstName, request.LastName,
        new EmailAddress(request.Email), request.DateOfBirth, department.Id, designation.Id, branch.Id);

    await _employees.AddAsync(employee, ct);                       // TenantId stamped by interceptor
    await _unitOfWork.SaveChangesAsync(ct);

    return ApiResponse<EmployeeDto>.Success(_mapper.Map<EmployeeDto>(employee), "Employee created successfully.");
}
```

---

## 11. Validation (FluentValidation + Pipeline Behavior)

```csharp
public class CreateEmployeeCommandValidator : AbstractValidator<CreateEmployeeCommand>
{
    public CreateEmployeeCommandValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.DateOfBirth)
            .Must(dob => dob <= DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-18)))
            .WithMessage("Employee must be at least 18 years old.");
        RuleFor(x => x.DepartmentUuid).NotEmpty();
        RuleFor(x => x.DesignationUuid).NotEmpty();
        RuleFor(x => x.BranchUuid).NotEmpty();
    }
}
```

- Validators check **shape** (required, length, regex, ranges, valid GUID). They do **not** query the database for tenant ownership — that is the handler's job via filtered repositories (keeps the 404 rule in one place).
- Every input string has a `MaximumLength`; every amount `GreaterThanOrEqualTo(0)`; every enum `IsInEnum()`.
- `ValidationBehavior` runs all validators and throws `ValidationException` → 400 with `FieldError` list. Handlers never call validators manually.

---

## 12. AutoMapper & Projection

```csharp
// Features/Employees/Mappings/EmployeeMappingProfile.cs
public class EmployeeMappingProfile : Profile
{
    public EmployeeMappingProfile()
    {
        CreateMap<Employee, EmployeeDto>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.Uuid))                 // expose Uuid only
            .ForMember(d => d.FullName, o => o.MapFrom(s => s.FirstName + " " + s.LastName))
            .ForMember(d => d.DepartmentName, o => o.MapFrom(s => s.Department.Name));
    }
}
```

- One profile per module in `Features/{Module}/Mappings/`.
- List queries use `ProjectTo<TDto>(_mapper.ConfigurationProvider)` against an `AsNoTracking()` `IQueryable` so SQL selects only needed columns. Query filters still apply to projections.
- **DTOs never expose `TenantId`, `CompanyId` (int) or any internal `Id`.** Map `Uuid` → `Id`/`Uuid` property and include `CompanyUuid`/`CompanyName` where the UI needs the company.

---

## 13. Authentication (Code-Level)

Workora has one login flow (email + password, BCrypt) for both platform and tenant users. Email is unique platform-wide (ADR-MT-03).

```csharp
// Infrastructure/Authentication/TokenService.cs — target claims (MT P2)
public string GenerateAccessToken(User user, TenantContextSnapshot? scope,
    IEnumerable<string> roles, IEnumerable<string> permissions)
{
    var claims = new List<Claim>
    {
        new(JwtRegisteredClaimNames.Sub, user.Uuid.ToString()),
        new(ClaimTypes.NameIdentifier, user.Uuid.ToString()),
        new(JwtRegisteredClaimNames.Email, user.Email.Value),
        new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        new(WorkoraClaimTypes.UserType, user.TenantId is null ? "platform" : "tenant"),
        new(WorkoraClaimTypes.SecurityStamp, user.SecurityStamp.ToString())
    };
    if (scope is not null)
    {
        claims.Add(new(WorkoraClaimTypes.TenantId, scope.TenantUuid.ToString()));   // "tid"
        claims.Add(new(WorkoraClaimTypes.CompanyId, scope.CompanyUuid.ToString())); // "cid"
    }
    claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
    claims.AddRange(permissions.Select(p => new Claim(WorkoraClaimTypes.Permission, p)));

    var creds = new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256);
    var token = new JwtSecurityToken(_settings.Issuer, _settings.Audience, claims,
        expires: DateTime.UtcNow.AddMinutes(_settings.AccessTokenExpiryMinutes), signingCredentials: creds);
    return new JwtSecurityTokenHandler().WriteToken(token);
}
```

| Piece | Location | Notes |
|---|---|---|
| `LoginCommandHandler` | `Features/Authentication/Commands/Login` | Loads user with `IgnoreQueryFilters([Tenant])` (allowed exception), checks tenant status, picks default company, calls `ITenantContextSetter` before writing `login_audit_logs`. |
| `RefreshTokenCommandHandler` | same | Rejects if `sv` < `user.SecurityStamp` or tenant not active. Refresh tokens carry `tenant_id`. |
| `SwitchCompanyCommand` (planned — MT P3) | same | Validates `UserCompanyAccess`, issues a new token pair with new `cid`. |
| `CurrentUserService` | `API/Services` | `UserId` from `sub`; roles; `HasPermission`. **Does not** expose tenant — that is `ITenantContext`. |

Today's `TokenService` emits `sub`, `nameidentifier`, `email`, `jti`, roles, permissions only (drift: v1.1 showed `user.Id` as `sub`; the code correctly uses `Uuid`).

---

## 14. Authorization (Code-Level)

Order of checks for every authenticated request:

```
Authenticated? → TenantResolutionMiddleware (tenant exists, status OK, cid allowed)
             → [RequiresModule] ModuleLicenseAuthorizationHandler  (403 MODULE_NOT_LICENSED)
             → [Authorize(Policy="module.action")] PermissionAuthorizationHandler (403)
             → handler
```

```csharp
// API/Policies/PermissionPolicyProvider.cs (actual idea)
public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName) =>
    Task.FromResult<AuthorizationPolicy?>(new AuthorizationPolicyBuilder()
        .AddRequirements(new PermissionRequirement(policyName)).Build());

// API/Policies/PermissionAuthorizationHandler.cs
protected override Task HandleRequirementAsync(AuthorizationHandlerContext ctx, PermissionRequirement req)
{
    if (ctx.User.HasClaim(WorkoraClaimTypes.Permission, req.Permission))
        ctx.Succeed(req);
    return Task.CompletedTask;
}
```

```csharp
// API/Policies/RequiresModuleAttribute.cs (planned — MT P4)
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequiresModuleAttribute : AuthorizeAttribute
{
    public RequiresModuleAttribute(string moduleCode) => Policy = $"module:{moduleCode}";
}

// API/Policies/ModuleLicenseAuthorizationHandler.cs (planned — MT P4)
public class ModuleLicenseAuthorizationHandler : AuthorizationHandler<ModuleRequirement>
{
    private readonly ITenantContext _tenant;
    private readonly IModuleLicenseService _licenses;

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext ctx, ModuleRequirement req)
    {
        if (_tenant.IsPlatformUser && !_tenant.IsSupportMode) { ctx.Succeed(req); return; } // platform endpoints
        if (_tenant.HasTenant && await _licenses.IsEnabledAsync(_tenant.TenantId!.Value, req.ModuleCode))
            ctx.Succeed(req);
        else
            ctx.Fail(new AuthorizationFailureReason(this, ErrorCodes.ModuleNotLicensed));
    }
}
```

- `PermissionPolicyProvider` resolves `module:{CODE}` names to `ModuleRequirement`, everything else to `PermissionRequirement`.
- Platform permissions (`superadmin.*`, `platform.*`) exist only on platform roles; `SetRolePermissionsCommand` rejects them for tenant roles (`PERMISSION_NOT_ASSIGNABLE`).
- **Do not** add a "SuperAdmin bypasses every permission" shortcut (JaXmart does this; Workora does not — a SuperAdmin in support mode must be read-only unless granted `superadmin.tenant.write`).

---

## 15. Middleware

| Order | Middleware | Status | Responsibility |
|---|---|---|---|
| 1 | Swagger (Development only) | exists | API explorer |
| 2 | `GlobalExceptionMiddleware` | exists | Exceptions → `ApiResponse` + status code |
| 3 | `RequestResponseLoggingMiddleware` | exists | Request/response logging (NLog) |
| 4 | `SecurityHeadersMiddleware` | exists | HSTS, CSP, X-Content-Type-Options, frame options |
| 5 | `UseHttpsRedirection` | exists | |
| 6 | `UseRateLimiter` | exists | Global per-IP + `LoginPolicy` (tenant partition — MT P5) |
| 7 | `UseCors("AllowWorkoraUI")` | exists | Next.js web origin (`http://localhost:3000` in dev) |
| 8 | `UseAuthentication` | exists | JWT → `HttpContext.User` |
| 9 | **`TenantResolutionMiddleware`** | planned — MT P2 | Claims/headers → `ITenantContext`; status gate |
| 10 | `UserContextMiddleware` | exists | NLog scope `UserId` (+ `TenantId`, `CompanyId`, `SupportMode`) |
| 11 | `UseAuthorization` | exists | Module + permission policies |
| 12 | `MapControllers`, `MapHealthChecks("/health")` | exists | |

```csharp
// Program.cs — target pipeline (MT P2)
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseMiddleware<RequestResponseLoggingMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseCors("AllowWorkoraUI");
app.UseAuthentication();
app.UseMiddleware<TenantResolutionMiddleware>();   // MUST be after authentication, before authorization
app.UseMiddleware<UserContextMiddleware>();        // so logs include TenantId
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");
```

> ⚠️ `TenantResolutionMiddleware` before `UseAuthentication` would see an anonymous user and leave the context empty — every query would return nothing (filters compare against `null`). After `UseAuthorization` would let module/permission checks run without tenant data.

---

## 16. Multi-Tenancy (Code-Level)

This section turns `MultiTenancy_Architecture.md` into code. Rule IDs (MT-x-nn) refer to that spec.

### 16.1 Entity implementing `ITenantEntity` + `ICompanyScoped`

```csharp
// Domain/Entities/LeaveRequest.cs (target)
public class LeaveRequest : AuditableEntity, ITenantEntity, ICompanyScoped
{
    public int TenantId { get; private set; }
    public int CompanyId { get; private set; }
    public int EmployeeId { get; private set; }
    public Employee Employee { get; private set; } = null!;
    public int LeaveTypeId { get; private set; }
    public DateOnly FromDate { get; private set; }
    public DateOnly ToDate { get; private set; }
    public LeaveRequestStatus Status { get; private set; } = LeaveRequestStatus.Pending;

    private LeaveRequest() { }

    /// <summary>Creates a leave request. Tenant and company are copied from the employee (MT-S-01).</summary>
    public static LeaveRequest Create(Employee employee, LeaveType type, DateOnly from, DateOnly to)
    {
        if (to < from) throw new DomainException("To date must be on or after from date.");
        if (type.CompanyId != employee.CompanyId) throw new DomainException("Leave type belongs to another company.");

        var r = new LeaveRequest
        {
            CompanyId = employee.CompanyId,
            EmployeeId = employee.Id,
            LeaveTypeId = type.Id,
            FromDate = from,
            ToDate = to
        };
        r.AssignTenant(employee.TenantId);
        return r;
    }

    /// <inheritdoc />
    public void AssignTenant(int tenantId)
    {
        if (TenantId != 0 && TenantId != tenantId)
            throw new DomainException("Tenant cannot be changed once assigned.");
        TenantId = tenantId;
    }
}
```

### 16.2 `ITenantContext` implementation

```csharp
// Infrastructure/Services/TenantContext.cs (planned — MT P2) — registered Scoped for both interfaces
public sealed class TenantContext : ITenantContext, ITenantContextSetter
{
    private TenantContextSnapshot _s = TenantContextSnapshot.Empty;

    public int? TenantId => _s.TenantId;
    public Guid? TenantUuid => _s.TenantUuid;
    public int? CompanyId => _s.CompanyId;
    public Guid? CompanyUuid => _s.CompanyUuid;
    public IReadOnlyCollection<int> AllowedCompanyIds => _s.AllowedCompanyIds;
    public TenantStatus? TenantStatus => _s.Status;
    public bool IsPlatformUser => _s.IsPlatformUser;
    public bool IsSupportMode => _s.IsSupportMode;
    public bool IsSupportWriteAllowed => _s.IsSupportWriteAllowed;

    // Used by AppDbContext filters
    public bool BypassTenantFilter => _s.IsPlatformUser && !_s.IsSupportMode;
    public bool BypassCompanyFilter => BypassTenantFilter;

    public void Set(TenantContextSnapshot snapshot)
    {
        if (_s != TenantContextSnapshot.Empty && _s.TenantId != snapshot.TenantId)
            throw new InvalidOperationException("Tenant context already set for this scope.");
        _s = snapshot;
    }
}
```

### 16.3 `TenantResolutionMiddleware`

```csharp
// API/Middleware/TenantResolutionMiddleware.cs (planned — MT P2)
public class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;
    public TenantResolutionMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext http, ITenantContextSetter setter,
        TenantCatalogCache catalog, ILogger<TenantResolutionMiddleware> log)
    {
        var user = http.User;
        if (user.Identity?.IsAuthenticated != true) { await _next(http); return; }   // MT-R-05

        var userType = user.FindFirstValue(WorkoraClaimTypes.UserType);
        if (userType == "tenant")
        {
            if (http.Request.Headers.ContainsKey(TenantHeaders.TenantId))
                log.LogWarning("Tenant user sent {Header}; ignored", TenantHeaders.TenantId);   // MT-R-04

            var tid = Guid.Parse(user.FindFirstValue(WorkoraClaimTypes.TenantId)!);
            var cid = Guid.Parse(user.FindFirstValue(WorkoraClaimTypes.CompanyId)!);
            var userUuid = Guid.Parse(user.FindFirstValue(JwtRegisteredClaimNames.Sub)!);

            var tenant = await catalog.GetTenantAsync(tid, http.RequestAborted)
                ?? throw new UnauthorizedException(ErrorCodes.TenantNotFound);              // MT-R-01
            var allowed = await catalog.GetAllowedCompaniesAsync(tid, userUuid, http.RequestAborted);
            var company = allowed.SingleOrDefault(c => c.Uuid == cid)
                ?? throw new ForbiddenException(ErrorCodes.CompanyAccessDenied);            // MT-R-02

            TenantStatusGate.Ensure(tenant, http.Request);                                  // MT-R-03

            setter.Set(TenantContextSnapshot.ForTenantUser(tenant, company, allowed));
        }
        else if (http.Request.Headers.TryGetValue(TenantHeaders.TenantId, out var hdr))  // support mode
        {
            if (!user.HasClaim(WorkoraClaimTypes.Permission, "superadmin.tenant.support"))
                throw new ForbiddenException(ErrorCodes.SupportModeNotAllowed);
            var tenant = await catalog.GetTenantAsync(Guid.Parse(hdr!), http.RequestAborted)
                ?? throw new NotFoundException("Tenant", hdr.ToString());
            var write = user.HasClaim(WorkoraClaimTypes.Permission, "superadmin.tenant.write");
            setter.Set(TenantContextSnapshot.ForSupport(tenant, http.Request.Headers[TenantHeaders.CompanyId], write));
        }
        else
        {
            setter.Set(TenantContextSnapshot.Platform());
        }

        await _next(http);
    }
}
```

### 16.4 Named query filters (EF Core 10)

```csharp
// Persistence/QueryFilters.cs (planned — MT P2)
public static class QueryFilters
{
    public const string SoftDelete = "SoftDelete";
    public const string Tenant = "Tenant";
    public const string Company = "Company";
}
```

```csharp
// Persistence/AppDbContext.cs (target)
public class AppDbContext : DbContext, IUnitOfWork
{
    private readonly TenantContext _tenant;   // concrete scoped instance (same as ITenantContext)

    public AppDbContext(DbContextOptions<AppDbContext> options, TenantContext tenant) : base(options)
        => _tenant = tenant;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        foreach (var et in modelBuilder.Model.GetEntityTypes().Where(e => e.BaseType is null))
        {
            var clr = et.ClrType;
            if (typeof(ISoftDeletable).IsAssignableFrom(clr))
                SetFilter(modelBuilder, clr, QueryFilters.SoftDelete, nameof(ApplySoftDelete));
            if (typeof(ITenantEntity).IsAssignableFrom(clr))
                SetFilter(modelBuilder, clr, QueryFilters.Tenant, nameof(ApplyTenant));
            if (typeof(ITenantOptional).IsAssignableFrom(clr))
                SetFilter(modelBuilder, clr, QueryFilters.Tenant, nameof(ApplyTenantOptional));
            if (typeof(ICompanyScoped).IsAssignableFrom(clr))
                SetFilter(modelBuilder, clr, QueryFilters.Company, nameof(ApplyCompany));
        }
    }

    // Generic helpers — referencing _tenant inside the lambda makes EF re-evaluate per query/context
    private void ApplySoftDelete<T>(ModelBuilder b) where T : class, ISoftDeletable
        => b.Entity<T>().HasQueryFilter(QueryFilters.SoftDelete, e => !e.IsDeleted);
    private void ApplyTenant<T>(ModelBuilder b) where T : class, ITenantEntity
        => b.Entity<T>().HasQueryFilter(QueryFilters.Tenant,
            e => _tenant.BypassTenantFilter || e.TenantId == _tenant.TenantId);
    private void ApplyTenantOptional<T>(ModelBuilder b) where T : class, ITenantOptional
        => b.Entity<T>().HasQueryFilter(QueryFilters.Tenant,
            e => _tenant.BypassTenantFilter || e.TenantId == null || e.TenantId == _tenant.TenantId);
    private void ApplyCompany<T>(ModelBuilder b) where T : class, ICompanyScoped
        => b.Entity<T>().HasQueryFilter(QueryFilters.Company,
            e => _tenant.BypassCompanyFilter || _tenant.AllowedCompanyIds.Contains(e.CompanyId));

    private void SetFilter(ModelBuilder b, Type clr, string _, string method) =>
        GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance)!
            .MakeGenericMethod(clr).Invoke(this, new object[] { b });
}
```

Usage rules:

```csharp
// Allowed only in Features/SuperAdmin/**, Features/Platform/**, Seeders, Login/Refresh handlers
var all = await _db.Employees.IgnoreQueryFilters([QueryFilters.Tenant, QueryFilters.Company])
    .GroupBy(e => e.TenantId).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);

// Allowed anywhere: include soft-deleted rows of the SAME tenant (e.g. restore screen)
var withDeleted = _db.Employees.IgnoreQueryFilters([QueryFilters.SoftDelete]);

// Active-company narrowing is explicit — the default filter is "all allowed companies"
var runs = _db.PayrollRuns.AsNoTracking().Where(r => r.CompanyId == _tenant.CompanyId);
```

> ⚠️ An **unnamed** `builder.HasQueryFilter(x => !x.IsDeleted)` inside a configuration class conflicts with the named convention filters. All 50+ per-configuration soft-delete filters are deleted in MT P2.

### 16.5 `TenantStampingInterceptor`

```csharp
// Persistence/Interceptors/TenantStampingInterceptor.cs (planned — MT P2)
public sealed class TenantStampingInterceptor : SaveChangesInterceptor
{
    private readonly TenantContext _tenant;
    public TenantStampingInterceptor(TenantContext tenant) => _tenant = tenant;

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData data, InterceptionResult<int> result, CancellationToken ct = default)
    {
        foreach (var entry in data.Context!.ChangeTracker.Entries())
        {
            if (entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
                && _tenant.IsSupportMode && !_tenant.IsSupportWriteAllowed)
                throw new ForbiddenException(ErrorCodes.SupportModeReadOnly);

            if (entry.Entity is ITenantEntity te)
            {
                if (entry.State == EntityState.Added)
                {
                    if (te.TenantId == 0)
                        te.AssignTenant(_tenant.TenantId ?? throw new TenantContextMissingException(entry.Metadata.Name));
                    else if (_tenant.TenantId is { } tid && te.TenantId != tid)
                        throw new CrossTenantWriteException(entry.Metadata.Name);
                }
                else if (entry.State == EntityState.Modified && entry.Property(nameof(ITenantEntity.TenantId)).IsModified)
                    throw new CrossTenantWriteException(entry.Metadata.Name);
            }

            if (entry.Entity is ICompanyScoped cs)
            {
                if (entry.State == EntityState.Added && !_tenant.BypassCompanyFilter
                    && !_tenant.AllowedCompanyIds.Contains(cs.CompanyId))
                    throw new ForbiddenException(ErrorCodes.CompanyAccessDenied);
                if (entry.State == EntityState.Modified && entry.Property(nameof(ICompanyScoped.CompanyId)).IsModified)
                    throw new CrossTenantWriteException(entry.Metadata.Name);
            }
        }
        return base.SavingChangesAsync(data, result, ct);
    }
}
```

`ExecuteUpdateAsync` / `ExecuteDeleteAsync` bypass interceptors (MT-I-04): they are filtered on read but must never set `tenant_id`/`company_id`.

### 16.6 Handler pattern — 404 for cross-tenant (anti-IDOR)

```csharp
public async Task<ApiResponse<BranchDto>> Handle(UpdateBranchCommand request, CancellationToken ct)
{
    // Filters hide other tenants' rows → a foreign Uuid is simply "not found" (MT-I-01)
    var branch = await _branches.GetByUuidAsync(request.Uuid, ct)
        ?? throw new NotFoundException(nameof(Branch), request.Uuid);

    branch.Update(request.Name, request.Address, request.Latitude, request.Longitude, request.GeofenceRadiusMeters);
    await _unitOfWork.SaveChangesAsync(ct);
    return ApiResponse<BranchDto>.Success(_mapper.Map<BranchDto>(branch), "Branch updated successfully.");
}
```

```csharp
// When a request carries a company choice (TenantAdmin cross-company report)
var company = await _companies.GetByUuidAsync(request.CompanyUuid, ct);
if (company is null || !_tenant.AllowedCompanyIds.Contains(company.Id))
    throw new NotFoundException(nameof(Company), request.CompanyUuid);       // 404, not 403
```

Never:

```csharp
// ❌ trusting input
var e = await _db.Employees.FirstAsync(x => x.Id == request.EmployeeId && x.CompanyId == request.CompanyId);
// ❌ computing tenant in the handler (legacy pattern)
var cid = await _tenantResolutionService.GetCurrentCompanyIdAsync(request.CompanyId, ct);
// ❌ copying a raw foreign key without loading it
var emp = Employee.Create(..., departmentId: request.DepartmentId, ...);
```

### 16.7 Background job context

```csharp
// Infrastructure/BackgroundJobs/TenantJobRunner.cs (planned — MT P5)
public sealed class TenantJobRunner
{
    private readonly IServiceScopeFactory _scopes;
    public TenantJobRunner(IServiceScopeFactory scopes) => _scopes = scopes;

    /// <summary>Runs one MediatR request inside a fresh scope bound to one tenant.</summary>
    public async Task RunAsync<TRequest>(int tenantId, int? companyId, TRequest request, CancellationToken ct)
        where TRequest : IBaseRequest
    {
        using var scope = _scopes.CreateScope();
        var catalog = scope.ServiceProvider.GetRequiredService<TenantCatalogCache>();
        var tenant = await catalog.GetTenantByIdAsync(tenantId, ct);
        if (tenant is null || !tenant.Status.AllowsBackgroundWork()) return;

        scope.ServiceProvider.GetRequiredService<ITenantContextSetter>()
             .Set(TenantContextSnapshot.ForJob(tenant, companyId));
        using (ScopeContext.PushProperty("TenantId", tenantId))
            await scope.ServiceProvider.GetRequiredService<IMediator>().Send(request, ct);
    }
}

// Platform-wide nightly job: iterate tenants, one scope each — never one query across tenants
foreach (var tenantId in await _platformQueries.GetActiveTenantIdsAsync(ct))
    await _runner.RunAsync(tenantId, null, new AccrueMonthlyLeaveCommand(month), ct);
```

### 16.8 Tenant-aware cache keys and file paths

```csharp
// Infrastructure/Caching/RedisCacheService.cs (target)
private string Key(string key) =>
    _tenant.HasTenant ? $"t:{_tenant.TenantUuid}:{key}" : $"p:{key}";

public Task<T?> GetAsync<T>(string key, CancellationToken ct) => GetRawAsync<T>(Key(key), ct);
public Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken ct) => SetRawAsync(Key(key), value, ttl, ct);
// Eviction after a write: _cache.RemoveAsync("leave-types") → removes t:{tenant}:leave-types only
```

```csharp
// Infrastructure/Storage/CloudinaryFileStorageService.cs (target)
private string Folder(string module) =>
    $"tenants/{_tenant.TenantUuid}/companies/{_tenant.CompanyUuid}/{module}/{DateTime.UtcNow:yyyy/MM}";
// Files are uploaded as private/authenticated assets; downloads go through DocumentsController
// which loads the record through filters, then returns a short-lived signed URL.
```

### 16.9 Tenant isolation integration test

```csharp
// tests/Workora.API.IntegrationTests/Tenancy/EmployeeIsolationTests.cs (planned — MT P2)
public class EmployeeIsolationTests : IClassFixture<TwoTenantApiFactory>
{
    private readonly TwoTenantApiFactory _f;
    public EmployeeIsolationTests(TwoTenantApiFactory f) => _f = f;

    [Fact] // AC-MT-01
    public async Task List_as_tenant_A_never_returns_tenant_B_rows()
    {
        var client = _f.CreateClientFor(_f.TenantA.HrAdmin);
        var page = await client.GetFromJsonAsync<ApiResponse<PagedResponse<EmployeeDto>>>("/api/v1/employees?pageSize=100");
        page!.Data!.Items.Should().OnlyContain(e => _f.TenantA.EmployeeUuids.Contains(e.Id));
    }

    [Fact] // AC-MT-02
    public async Task Get_by_uuid_of_tenant_B_returns_404()
    {
        var client = _f.CreateClientFor(_f.TenantA.HrAdmin);
        var res = await client.GetAsync($"/api/v1/employees/{_f.TenantB.AnyEmployeeUuid}");
        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact] // AC-MT-05
    public async Task Tenant_user_header_override_is_ignored()
    {
        var client = _f.CreateClientFor(_f.TenantA.HrAdmin);
        client.DefaultRequestHeaders.Add(TenantHeaders.TenantId, _f.TenantB.Uuid.ToString());
        var page = await client.GetFromJsonAsync<ApiResponse<PagedResponse<EmployeeDto>>>("/api/v1/employees");
        page!.Data!.Items.Should().NotContain(e => _f.TenantB.EmployeeUuids.Contains(e.Id));
    }
}
```

`TwoTenantApiFactory` seeds Tenant A (two companies) and Tenant B (one company) with **identical** employee codes and department names, so any missing filter shows up as duplicate/foreign rows.

### 16.10 Architecture tests

```csharp
// tests/Workora.ArchitectureTests/TenancyRules.cs (planned — MT P5, NetArchTest.Rules)
[Fact]
public void Every_entity_has_a_tenancy_scope()
{
    var platformAllowList = new[] { typeof(Tenant), typeof(SubscriptionPlan), typeof(PlanModule), typeof(Permission) };
    var missing = typeof(Employee).Assembly.GetTypes()
        .Where(t => t.Namespace == "Workora.Domain.Entities" && t.IsClass && !t.IsAbstract)
        .Where(t => !typeof(ITenantEntity).IsAssignableFrom(t)
                 && !typeof(ITenantOptional).IsAssignableFrom(t)
                 && !platformAllowList.Contains(t));
    missing.Should().BeEmpty("spec §3.1 requires a scope for every entity");
}

[Fact]
public void Company_scoped_entities_are_also_tenant_entities() =>
    Types.InAssembly(typeof(Employee).Assembly).That().ImplementInterface(typeof(ICompanyScoped))
        .Should().ImplementInterface(typeof(ITenantEntity)).GetResult().IsSuccessful.Should().BeTrue();

[Fact]
public void No_request_has_TenantId_property() =>
    typeof(DependencyInjection).Assembly.GetTypes()
        .Where(t => t.GetInterfaces().Any(i => i == typeof(IBaseRequest)))
        .SelectMany(t => t.GetProperties()).Where(p => p.Name == "TenantId")
        .Should().BeEmpty();

[Fact]
public void IgnoreQueryFilters_only_in_allowed_namespaces() { /* Mono.Cecil scan of call sites; allow
    Workora.Application.Features.SuperAdmin*, .Features.Platform*, .Features.Authentication.Commands.Login*,
    .Features.Authentication.Commands.RefreshToken*, Workora.Persistence.Seeders* */ }
```

### 16.11 Where each tenancy rule is enforced

| Spec rule | Enforced in code by |
|---|---|
| MT-S-01 denormalised `tenant_id` | Entity factories (§16.1) + backfill migration |
| MT-S-02 every entity classified | Architecture test §16.10 |
| MT-R-01…05 resolution | `TenantResolutionMiddleware` §16.3 |
| MT-I-01 404 on cross-tenant | Filters + handler pattern §16.6 |
| MT-I-02 load references | Handler pattern §10, code review |
| MT-I-03 raw SQL | Code review checklist §36 |
| Write guard | `TenantStampingInterceptor` §16.5 |
| Module licence | `RequiresModule` + handler §14 |
| Seat cap | `ISeatLimitService.EnsureCanAddAsync` inside command transaction |
| Support mode read-only | Interceptor §16.5 + audit |

---

## 17. Response Model

```csharp
// Shared/Responses/ApiResponse.cs (actual + ErrorCode planned MT P2)
public class ApiResponse<T>
{
    public bool IsSuccess { get; init; }
    public T? Data { get; init; }
    public string? Message { get; init; }
    public string? ErrorCode { get; init; }            // planned — MT P2 (e.g. "MODULE_NOT_LICENSED")
    public List<FieldError>? Errors { get; init; }
    public string? CorrelationId { get; init; }

    public static ApiResponse<T> Success(T data, string? message = null) =>
        new() { IsSuccess = true, Data = data, Message = message };
    public static ApiResponse<T> Fail(string message, List<FieldError>? errors = null, string? errorCode = null) =>
        new() { IsSuccess = false, Message = message, Errors = errors, ErrorCode = errorCode };
}

// Shared/Responses/PagedResponse.cs
public record PagedResponse<T>(IReadOnlyList<T> Items, int TotalCount, int PageNumber, int PageSize)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}

// Shared/Responses/ErrorResponse.cs
public record FieldError(string Field, string Message);
```

Status code conventions (controllers return `ApiResponse<T>`; failures are raised as exceptions and mapped in §18):

| Situation | HTTP | Body |
|---|---|---|
| Read OK | 200 | `Success(data)` |
| Created | 201 (or 200 per current controllers) | `Success(dto, "… created successfully.")` |
| Long-running job accepted | **202** | `Success(new { jobId }, "Accepted")` |
| Validation | 400 | `Fail("Validation failed", errors)` |
| Not found / other tenant's record | 404 | `Fail("… not found")` |
| Permission / module / tenant suspended | 403 | `Fail(msg, errorCode: …)` |
| Business rule (seat cap, last admin) | 422 | `Fail(msg, errorCode: …)` |
| Subscription expired | 402 | `Fail(msg, errorCode: "SUBSCRIPTION_EXPIRED")` |

> Messages are user-facing and must **never** contain internal ids or GUIDs of other records.

---

## 18. Error Handling

```csharp
// API/Middleware/GlobalExceptionMiddleware.cs (target mapping)
catch (ValidationException ex)          => Write(400, ApiResponse<object>.Fail("Validation failed", ex.Errors));
catch (NotFoundException ex)            => Write(404, ApiResponse<object>.Fail(ex.Message));
catch (UnauthorizedException ex)        => Write(401, ApiResponse<object>.Fail(ex.Message, errorCode: ex.ErrorCode));
catch (ForbiddenException ex)           => Write(403, ApiResponse<object>.Fail(ex.Message, errorCode: ex.ErrorCode));
catch (SubscriptionExpiredException ex) => Write(402, ApiResponse<object>.Fail(ex.Message, errorCode: ErrorCodes.SubscriptionExpired));
catch (BusinessRuleException ex)        => Write(422, ApiResponse<object>.Fail(ex.Message, errorCode: ex.ErrorCode));
catch (DomainException ex)              => Write(422, ApiResponse<object>.Fail(ex.Message));
catch (CrossTenantWriteException ex)    => { _logger.LogCritical(ex, "SECURITY cross-tenant write"); Write(500, Generic); }
catch (TenantContextMissingException ex)=> { _logger.LogError(ex, "Tenant context missing"); Write(500, Generic); }
catch (DbUpdateConcurrencyException)    => Write(409, ApiResponse<object>.Fail("The record was modified by another user."));
catch (Exception ex)                    => { _logger.LogError(ex, "Unhandled"); Write(500, Generic); }
```

Tenancy error codes and statuses are listed in `MultiTenancy_Architecture.md` §13 and mirrored in `Workora.Shared/Constants/Errors/TenancyErrorCodes.cs` (generic codes in `Errors/ErrorCodes.cs`).

---

## 19. Database

- PostgreSQL via `Npgsql.EntityFrameworkCore.PostgreSQL`, `UseSnakeCaseNamingConvention()`.
- `AppDbContext` exposes one `DbSet<T>` per entity and applies configurations via `ApplyConfigurationsFromAssembly`.
- Migrations: `dotnet ef migrations add {Name} --project src/Workora.Persistence --startup-project src/Workora.API`.
- Seeders: `DatabaseSeeder` (permissions from `PermissionCatalog`, system roles, dev data). Tenant masters for a new company come from `TenantTemplateSeeder` (planned — MT P4), called by the provisioning command, not at startup.

```csharp
// Persistence/Configurations/EmployeeConfiguration.cs (target)
public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("employees");
        builder.HasKey(e => e.Id);
        builder.HasIndex(e => e.Uuid).IsUnique();

        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.CompanyId).IsRequired();
        builder.Property(e => e.EmployeeCode).HasMaxLength(20).IsRequired();

        // MT-DB-01: tenant_id first in a covering index
        builder.HasIndex(e => new { e.TenantId, e.CompanyId, e.EmploymentStatus });
        // MT-DB-02: business keys unique per company / tenant, ignoring soft-deleted rows
        builder.HasIndex(e => new { e.CompanyId, e.EmployeeCode }).IsUnique().HasFilter("is_deleted = false");
        builder.HasIndex(e => new { e.TenantId, e.Email }).IsUnique().HasFilter("is_deleted = false");

        builder.HasOne<Tenant>().WithMany().HasForeignKey(e => e.TenantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>().WithMany().HasForeignKey(e => e.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Department).WithMany().HasForeignKey(e => e.DepartmentId).OnDelete(DeleteBehavior.Restrict);

        // ❌ no builder.HasQueryFilter(...) here — filters are applied by convention (§16.4)
    }
}
```

Index & key rules (from spec §11.3): every tenant table has an index starting with `tenant_id`; every business unique key includes `tenant_id` or `company_id`; `users.email` stays globally unique; composite FKs `(tenant_id, x_id)` are required for `employees`, `payroll_runs`, `leave_requests`.

---

## 20. Naming Standards

| Item | Convention | Example |
|---|---|---|
| Files | Match class name | `CreateEmployeeCommand.cs` |
| Classes | PascalCase nouns | `Employee`, `PayrollRun`, `Tenant` |
| Interfaces | `I` + PascalCase | `IEmployeeRepository`, `ITenantContext` |
| Tenancy markers | `I{Scope}Entity` / `I{Scope}Scoped` | `ITenantEntity`, `ICompanyScoped` |
| DTOs | Suffix `Dto` | `EmployeeDto` |
| Request DTOs | `{Action}RequestDto` | `CreateBranchRequestDto` |
| Commands | Verb + Noun + `Command` | `TerminateEmployeeCommand`, `ProvisionTenantCommand` |
| Queries | `Get{Noun}{ById|List}` + `Query`, `Export{Noun}Query` | `GetBranchesListQuery` |
| Handlers / Validators | `{Request}Handler` / `{Request}Validator` | `CreateEmployeeCommandHandler` |
| Repositories | `I{Aggregate}Repository` / `{Aggregate}Repository` | `ITenantRepository` |
| Controllers | `{Module}Controller` | `EmployeesController`, `SuperAdminController` |
| Routes | `api/v1/{kebab-plural}` + `{uuid:guid}` | `api/v1/employees/{uuid:guid}` |
| Permissions | `{module}.{action}` lower-case | `employee.manage`, `superadmin.tenant.support` |
| Module codes | UPPER_SNAKE | `LEAVE_MGMT`, `FIELD_TRACK` |
| Error codes | UPPER_SNAKE | `PLAN_SEAT_CAP_EXCEEDED` |
| Cache keys | `t:{tenantUuid}:{area}:{id}` / `p:{area}` | `t:8a1b…:leave-types` |
| DB tables/columns | snake_case plural tables | `tenant_subscriptions.tenant_id` |
| Enums | Singular | `TenantStatus.Suspended` |

---

## 21. Code Standards

- **SOLID / DRY / KISS / YAGNI** as before: handlers orchestrate, entities enforce invariants, repositories persist; no speculative abstractions.
- **Thin controllers** (from JaXmart rules): accept request → `_mediator.Send` → return `ApiResponse<T>`. No business logic, no `AppDbContext`, no tenant logic in controllers.
- **Zero-trust tenancy:** tenant/company come only from `ITenantContext`. Never from body, query string, route or a non-platform header.
- **Uuid outward, int inward:** routes and DTOs use `Guid`; `int` ids never appear in responses or messages.
- **Reads:** `AsNoTracking()` + `ProjectTo`/`Select` to DTOs; never return entities from handlers.
- **Lists:** inherit `PagedQueryBase` (page size clamped to `1..100`); no unbounded lists, including exports (stream in batches).
- **Async only:** no `.Result`/`.Wait()`; pass `CancellationToken` everywhere.
- **Heavy work async:** bulk import (> 500 rows), payroll batch, statutory exports, tenant data export → return **202 Accepted** with `jobId`; run through `TenantJobRunner`.
- **Idempotency:** payroll disbursement export, loan disbursal, bulk import and tenant provisioning accept an `Idempotency-Key` header (planned); duplicates return the first result.
- **Clean code:** methods ≲ 30 lines, guard clauses, descriptive names.
- **No inline text (JaxMart):** user-facing messages (validators, `ApiResponse.Fail/Success`, exceptions) come from `Workora.Shared/Constants/Messages/<Area>Messages`; log templates from `Constants/Logging/<Area>LogMessages`; role names, claim types, permission codes, error codes, content types and headers from their `Constants/*` class. A message with values is a `…Format` constant used through `string.Format`. Seed data (`PermissionCatalog`, role descriptions) and EF configuration stay as data.
- **Enums:** all in `Workora.Domain/Enums`, one per file, every member with an explicit value; no enum is used as a message catalogue.
- **Usings:** one block, no blank lines, sorted System → Microsoft → third-party → Workora → aliases; no unused usings (checked with `IDE0005`).

---

## 22. Commenting Standards

- XML documentation comments are **mandatory** on every public class, method and property (current codebase follows this).
- Handlers document: what it does, tenancy assumption ("runs in active company"), exceptions thrown.

```csharp
/// <summary>
/// Terminates an employee in the caller's active company. Does not delete the record.
/// </summary>
/// <remarks>
/// Tenant scope comes from <see cref="ITenantContext"/>; an employee of another tenant
/// or company is reported as not found. Raises <c>EmployeeTerminatedEvent</c>.
/// </remarks>
/// <exception cref="NotFoundException">Employee not visible to the caller.</exception>
public async Task<ApiResponse<bool>> Handle(TerminateEmployeeCommand request, CancellationToken ct) { … }
```

---

## 23. API Folder Structure — Complete Worked Module (Employee)

```
Application/Features/Employees/
├── Commands/
│   ├── CreateEmployee/            Command, Handler (seat cap + 404 refs), Validator
│   ├── UpdateEmployee/
│   ├── UpdateMyEmployeeProfile/   ESS — target resolved from current user, field whitelist
│   ├── TransferEmployee/          branch/department/manager inside the SAME company
│   ├── RehireInCompany/           (planned — MT P3) exit + new Employee in another company (MT-H-03)
│   ├── TerminateEmployee/
│   ├── ReactivateEmployee/        seat cap check
│   ├── BulkImportEmployees/       (planned) 202 + job, whole batch seat-checked
│   ├── UpsertEmergencyContact/
│   └── UpsertBankDetails/
├── Queries/
│   ├── GetEmployeeById/  GetEmployeesList/  GetMyEmployeeProfile/
│   ├── GetEmployeeOrgChart/  GetEmployeeEmploymentHistory/  GetEmployeeDirectReports/
│   └── ExportEmployees/
├── DTOs/                          EmployeeDto, EmployeeListItemDto, OrgChartNodeDto, …
└── Mappings/EmployeeMappingProfile.cs

Domain/Entities/Employee.cs                    ITenantEntity + ICompanyScoped (MT P1)
Domain/Interfaces/IEmployeeRepository.cs
Persistence/Configurations/EmployeeConfiguration.cs
Persistence/Repositories/EmployeeRepository.cs
API/Controllers/v1/EmployeesController.cs      [RequiresModule(ModuleCodes.Employee)]
tests/Workora.API.IntegrationTests/Tenancy/EmployeeIsolationTests.cs
```

| File | Responsibility |
|---|---|
| `CreateEmployeeCommandHandler` | Loads department/designation/branch/manager through filters (404 if foreign), checks seat cap, creates employee in active company, generates code unique per company. |
| `UpdateMyEmployeeProfileCommandHandler` | Ignores any id in the request; resolves employee from `ICurrentUserService.UserId`; whitelisted fields only. |
| `TransferEmployeeCommandHandler` | Branch/department/manager changes **within one company only**. Cross-company → `RehireInCompany`. |
| `GetEmployeesListQueryHandler` | `AsNoTracking` + `ProjectTo`; filters give all allowed companies; optional `companyUuid` narrowing validated against `AllowedCompanyIds`. |
| `ExportEmployeesQueryHandler` | Same filters as list; streams; file name prefixed with company code. |
| `EmployeesController` | Thin; `[RequiresModule]` at class level, `[Authorize(Policy="employee.*")]` per action; routes use `{uuid:guid}`. |

---

## 24. Complete Module Structure (All Modules)

Every module follows §23. Columns: module licence code (gate), tenancy scope of the aggregate, and where active-company narrowing is mandatory.

| Module (Features/…) | Controller | Module code | Main aggregate scope | Active-company only? |
|---|---|---|---|---|
| Authentication | `AuthController` | — (always) | User (Platform-or-Tenant) | — |
| Users | `UsersController` | `USERS` | User | — (tenant-wide) |
| Roles / Permissions | `RolesController`, `PermissionsController` | `ROLES` | Role (Platform-or-Tenant) / Permission (Platform) | — |
| SuperAdmin | `SuperAdminController` | platform | Tenant, SubscriptionPlan | — (platform; `IgnoreQueryFilters` allowed) |
| Tenant (planned) | `TenantController` | — | Tenant | — |
| Platform (planned) | `SuperAdminController` (sub-routes) | platform | Tenant, TenantSubscription | — |
| Companies | `CompaniesController` | `COMPANY` | Company (Tenant) | `/company` = active |
| Branches / Departments | `BranchesController`, `DepartmentsController` | `BRANCHES`, `DEPARTMENTS` | Company | create in active |
| Designations | `DesignationsController` | `DESIGNATIONS` | Tenant | — |
| FinancialYears / Holidays | `FinancialYearsController`, `HolidaysController` | `FINANCIAL_YEAR`, `HOLIDAYS` | Company | yes |
| Employees | `EmployeesController` | `EMPLOYEE` | Company | create in active |
| Onboarding / Recruitment | `OnboardingController`, `RecruitmentController` | `ONBOARDING`, `RECRUITMENT` | Company | create in active |
| Training / Performance | `TrainingController`, `PerformanceController` | `PERFORMANCE`* | Company | — |
| Attendance / Overtime | `AttendanceController`, `OvertimeController` | `ATTENDANCE`, `OVERTIME` | Company | — |
| Shifts | `ShiftsController` | `SHIFTS` | Company | create in active |
| Leave | `LeaveController` | `LEAVE_MGMT`, `LEAVE_TYPES` | Company | — |
| FieldTracking | `FieldTrackingController` | `FIELD_TRACK` | Company | — |
| Payroll / Payheads | `PayrollController`, `PayheadsController` | `PAYROLL`, `SALARY_STRUCT` | Company | **yes** (runs per legal entity) |
| Compliance | `ComplianceController` | `COMPLIANCE` | Company | **yes** (PF/ESIC/PT/TDS per entity) |
| Loans / Expenses | `LoansController`, `ExpensesController` | `LOANS`, `EXPENSES` | Company | — |
| Assets / Tasks / Helpdesk | `AssetsController`, `TasksController`, `HelpdeskController` | `ASSETS`, `TASKS`, `HELPDESK` | Company | — |
| Documents / Policies | `DocumentsController`, `PoliciesController` | `DOCUMENTS`, `POLICIES` | Company | — |
| Notifications | `NotificationsController` | `NOTIFICATIONS` | Tenant | — |
| Reports / Dashboard | `ReportsController`, `DashboardController` | per report / — | read-only | company selector validated |
| AuditLogs | `AuditLogsController` | — | Platform-or-Tenant | — |
| SystemSettings | `SystemSettingsController` | — | Platform-or-Tenant | — |
| WorkoraAI | `WorkoraAiController` | `WORKORA_AI` | read-only | AI tools execute queries inside the caller's `ITenantContext` only |

\* There is no `TRAINING` module code: training is gated by `PERFORMANCE`. A separate code would need adding to every plan in the §6.2 module matrix first.

Command/query naming for any endpoint not listed: `Verb+Noun+Command`, `Get{Noun}ById|List` / `Export{Noun}` + `Query`.

---

## 25. Dependency Graph

```mermaid
graph LR
    subgraph "Feature: Employees"
        C1[CreateEmployeeCommand] --> H1[Handler]
        H1 --> IR[IEmployeeRepository]
        H1 --> TC[ITenantContext]
        H1 --> SL[ISeatLimitService]
        H1 --> IUOW[IUnitOfWork]
    end
    subgraph Persistence
        ER[EmployeeRepository] -.implements.-> IR
        ER --> DBCTX[AppDbContext + named filters]
        DBCTX --> TSI[TenantStampingInterceptor]
    end
    subgraph Infrastructure
        TCI[TenantContext] -.implements.-> TC
    end
    subgraph API
        MW[TenantResolutionMiddleware] -->|Set| TCI
    end
    DBCTX --> TCI
    DBCTX --> PG[(PostgreSQL)]
```

---

## 26. Sequence Diagram — API Request (Generic, Tenant-Aware)

```mermaid
sequenceDiagram
    autonumber
    participant Client
    participant Auth as JwtBearer
    participant TMW as TenantResolutionMiddleware
    participant Authz as Module + Permission policies
    participant Controller
    participant Behaviors as Validation→Logging→Transaction
    participant Handler
    participant Db as AppDbContext (filters)
    participant DB as PostgreSQL

    Client->>Auth: Bearer JWT (tid, cid)
    Auth->>TMW: ClaimsPrincipal
    TMW->>TMW: resolve tenant (cache), status gate, cid allowed
    TMW->>Authz: ITenantContext set
    Authz->>Controller: module licensed + permission OK
    Controller->>Behaviors: Send(request)
    Behaviors->>Handler: Handle
    Handler->>Db: query / add
    Db->>DB: SQL … WHERE tenant_id = @tid AND company_id = ANY(@allowed) AND NOT is_deleted
    DB-->>Handler: rows
    Handler-->>Client: ApiResponse<T>
```

---

## 27. Code Templates (Production-Ready, Tenant-Aware)

### 27.1 Controller Template
```csharp
/// <summary>Endpoints for {module}.</summary>
[ApiController]
[Route("api/v1/{kebab-plural}")]
[RequiresModule(ModuleCodes.{Module})]                       // MT P4
public class {Module}Controller : ControllerBase
{
    private readonly IMediator _mediator;
    public {Module}Controller(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    [Authorize(Policy = "{module}.view")]
    public Task<ApiResponse<PagedResponse<{Entity}Dto>>> GetList([FromQuery] Get{Entity}ListQuery query, CancellationToken ct)
        => _mediator.Send(query, ct);

    [HttpGet("{uuid:guid}")]
    [Authorize(Policy = "{module}.view")]
    public Task<ApiResponse<{Entity}Dto>> GetById(Guid uuid, CancellationToken ct)
        => _mediator.Send(new Get{Entity}ByIdQuery(uuid), ct);

    [HttpPost]
    [Authorize(Policy = "{module}.manage")]
    public Task<ApiResponse<{Entity}Dto>> Create([FromBody] Create{Entity}Command command, CancellationToken ct)
        => _mediator.Send(command, ct);

    [HttpPut("{uuid:guid}")]
    [Authorize(Policy = "{module}.manage")]
    public Task<ApiResponse<{Entity}Dto>> Update(Guid uuid, [FromBody] Update{Entity}Command command, CancellationToken ct)
        => _mediator.Send(command with { Uuid = uuid }, ct);
}
```

### 27.2 Command Template
```csharp
/// <summary>Creates a {entity} in the caller's active company. Never carries TenantId.</summary>
public record Create{Entity}Command(string Name /*, Guid RelatedUuid … */) : IRequest<ApiResponse<{Entity}Dto>>;
```

### 27.3 Query Template
```csharp
public record Get{Entity}ByIdQuery(Guid Uuid) : IRequest<ApiResponse<{Entity}Dto>>;

public record Get{Entity}ListQuery : PagedQueryBase, IRequest<ApiResponse<PagedResponse<{Entity}Dto>>>
{
    public bool? IsActive { get; init; }
    public Guid? CompanyUuid { get; init; }   // optional narrowing; validated against AllowedCompanyIds
}
```

### 27.4 Handler Templates
```csharp
public class Create{Entity}CommandHandler : IRequestHandler<Create{Entity}Command, ApiResponse<{Entity}Dto>>
{
    private readonly I{Entity}Repository _repository;
    private readonly ITenantContext _tenant;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public Create{Entity}CommandHandler(I{Entity}Repository repository, ITenantContext tenant, IUnitOfWork unitOfWork, IMapper mapper)
        => (_repository, _tenant, _unitOfWork, _mapper) = (repository, tenant, unitOfWork, mapper);

    /// <summary>Creates the entity in the active company; TenantId is stamped by the interceptor.</summary>
    public async Task<ApiResponse<{Entity}Dto>> Handle(Create{Entity}Command request, CancellationToken ct)
    {
        var companyId = _tenant.CompanyId ?? throw new ForbiddenException(ErrorCodes.CompanyAccessDenied);
        if (!await _repository.IsNameUniqueAsync(request.Name, ct))          // filtered → per tenant/company
            throw new BusinessRuleException("A {entity} with this name already exists.", ErrorCodes.DuplicateName);

        var entity = {Entity}.Create(companyId, request.Name);
        await _repository.AddAsync(entity, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        return ApiResponse<{Entity}Dto>.Success(_mapper.Map<{Entity}Dto>(entity), "{Entity} created successfully.");
    }
}

public class Get{Entity}ListQueryHandler : IRequestHandler<Get{Entity}ListQuery, ApiResponse<PagedResponse<{Entity}Dto>>>
{
    private readonly IReadDbContext _db;   // or repository returning IQueryable
    private readonly ITenantContext _tenant;
    private readonly IMapper _mapper;

    public async Task<ApiResponse<PagedResponse<{Entity}Dto>>> Handle(Get{Entity}ListQuery q, CancellationToken ct)
    {
        var query = _db.{Entities}.AsNoTracking();                            // filters apply automatically
        if (q.CompanyUuid is { } cu)
        {
            var companyId = await _db.Companies.Where(c => c.Uuid == cu).Select(c => (int?)c.Id).FirstOrDefaultAsync(ct);
            if (companyId is null) throw new NotFoundException("Company", cu);   // other tenant → 404
            query = query.Where(x => x.CompanyId == companyId);
        }
        if (!string.IsNullOrWhiteSpace(q.SearchTerm)) query = query.Where(x => EF.Functions.ILike(x.Name, $"%{q.SearchTerm}%"));

        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.Name)
            .Skip((q.PageNumber - 1) * q.PageSize).Take(q.PageSize)                // PageSize already clamped 1..100
            .ProjectTo<{Entity}Dto>(_mapper.ConfigurationProvider).ToListAsync(ct);

        return ApiResponse<PagedResponse<{Entity}Dto>>.Success(new(items, total, q.PageNumber, q.PageSize));
    }
}
```

### 27.5 Validator Template
```csharp
public class Create{Entity}CommandValidator : AbstractValidator<Create{Entity}Command>
{
    public Create{Entity}CommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        // RuleFor(x => x.RelatedUuid).NotEmpty();   ownership is checked in the handler (404), not here
    }
}
```

### 27.6 Repository Template
```csharp
public class {Entity}Repository : GenericRepository<{Entity}>, I{Entity}Repository
{
    public {Entity}Repository(AppDbContext context) : base(context) { }

    /// <summary>Uniqueness within the caller's visible scope (query filters add tenant/company).</summary>
    public async Task<bool> IsNameUniqueAsync(string name, CancellationToken ct) =>
        !await _context.Set<{Entity}>().AsNoTracking().AnyAsync(e => e.Name == name, ct);
}
```

### 27.7 Interface Template
```csharp
public interface I{Entity}Repository : IRepository<{Entity}>
{
    Task<bool> IsNameUniqueAsync(string name, CancellationToken ct = default);
}
```

### 27.8 DTO Template
```csharp
/// <summary>Read model. Exposes Uuid only — no int ids, no TenantId.</summary>
public record {Entity}Dto(Guid Id, string Name, Guid CompanyUuid, string CompanyName, bool IsActive, DateTimeOffset CreatedAt);
```

### 27.9 Entity Template
```csharp
public class {Entity} : AuditableEntity, ITenantEntity, ICompanyScoped
{
    public int TenantId { get; private set; }
    public int CompanyId { get; private set; }
    public string Name { get; private set; } = default!;

    private {Entity}() { }

    public static {Entity} Create(int companyId, string name)
    {
        Guard.Against.NullOrEmpty(name, nameof(name));
        return new {Entity} { CompanyId = companyId, Name = name.Trim() };   // TenantId stamped on save
    }

    public void AssignTenant(int tenantId)
    {
        if (TenantId != 0 && TenantId != tenantId) throw new DomainException("Tenant cannot be changed.");
        TenantId = tenantId;
    }
}
```
For a tenant-wide entity drop `ICompanyScoped`/`CompanyId`; for a platform entity drop both.

### 27.10 Mapping Profile Template
```csharp
public class {Module}MappingProfile : Profile
{
    public {Module}MappingProfile()
    {
        CreateMap<{Entity}, {Entity}Dto>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.Uuid))
            .ForMember(d => d.CompanyUuid, o => o.MapFrom(s => s.Company.Uuid))
            .ForMember(d => d.CompanyName, o => o.MapFrom(s => s.Company.Name));
    }
}
```

### 27.11 EF Core Configuration Template
```csharp
public class {Entity}Configuration : IEntityTypeConfiguration<{Entity}>
{
    public void Configure(EntityTypeBuilder<{Entity}> builder)
    {
        builder.ToTable("{table_name}");
        builder.HasKey(e => e.Id);
        builder.HasIndex(e => e.Uuid).IsUnique();
        builder.Property(e => e.Name).HasMaxLength(200).IsRequired();

        builder.HasIndex(e => new { e.TenantId, e.CompanyId });                                // MT-DB-01
        builder.HasIndex(e => new { e.CompanyId, e.Name }).IsUnique().HasFilter("is_deleted = false"); // MT-DB-02

        builder.HasOne<Company>().WithMany().HasForeignKey(e => e.CompanyId).OnDelete(DeleteBehavior.Restrict);
        // No HasQueryFilter here — SoftDelete/Tenant/Company filters are applied by convention.
    }
}
```

### 27.12 Middleware Template
```csharp
public class {Name}Middleware
{
    private readonly RequestDelegate _next;
    public {Name}Middleware(RequestDelegate next) => _next = next;

    // Scoped services (ITenantContext, repositories) are injected into InvokeAsync, never the constructor.
    public async Task InvokeAsync(HttpContext context, ITenantContext tenant)
    {
        // pre-processing
        await _next(context);
        // post-processing
    }
}
```

### 27.13 Extension Method Template
```csharp
public static class {Name}Extensions
{
    public static IServiceCollection Add{Name}(this IServiceCollection services, IConfiguration config)
    {
        // registrations — tenant-dependent services must be Scoped
        return services;
    }
}
```

### 27.14 Background Job Template (planned — MT P5)
```csharp
public sealed class {Name}Job
{
    private readonly ITenantDirectory _tenants;   // platform read, no filters
    private readonly TenantJobRunner _runner;

    public async Task ExecuteAsync(CancellationToken ct)
    {
        foreach (var tenantId in await _tenants.GetTenantIdsAllowingBackgroundWorkAsync(ct))
            await _runner.RunAsync(tenantId, companyId: null, new {Name}Command(), ct);
    }
}
```

---

## 28. NuGet Packages (Developer Reference)

Target framework: **`net10.0`** for all projects.

| Package | Version | Project | Purpose |
|---|---|---|---|
| `MediatR` | 14.2.0 | Domain, Application | CQRS dispatch; `INotification` for domain events |
| `FluentValidation.DependencyInjectionExtensions` | 12.1.1 | Application | Validators, auto-registered |
| `AutoMapper` | 16.1.1 | Application | Profiles, `ProjectTo` |
| `Microsoft.EntityFrameworkCore` / `.Relational` | 10.0.9 | Persistence | ORM, **named query filters** |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 10.0.2 | Persistence | PostgreSQL provider |
| `EFCore.NamingConventions` | 10.0.1 | Persistence | snake_case |
| `Microsoft.EntityFrameworkCore.Design` | 10.0.9 | API | `dotnet ef` tooling |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | 10.0.9 | API | JWT validation |
| `System.IdentityModel.Tokens.Jwt` / `Microsoft.IdentityModel.Tokens` | 8.19.1 | Infrastructure | Token creation |
| `BCrypt.Net-Next` | 4.2.0 | Infrastructure | Password hashing |
| `Microsoft.Extensions.Caching.StackExchangeRedis` | 10.0.9 | Infrastructure | Redis cache (tenant-prefixed keys) |
| `Microsoft.Extensions.Caching.Memory` | 10.0.9 | Infrastructure | Fallback cache |
| `CloudinaryDotNet` | 1.27.4 | Infrastructure | File storage (tenant folders) |
| `NLog.Web.AspNetCore` | 6.1.3 | API | Logging (`ScopeContext` TenantId/UserId) |
| `Swashbuckle.AspNetCore` | 10.2.3 | API | Swagger UI |
| `Microsoft.AspNetCore.OpenApi` | 10.0.9 | API | OpenAPI document |
| `AspNetCore.HealthChecks.NpgSql` | 9.0.0 | API | `/health` |
| `HtmlSanitizer` | 9.0.892 | API | `StringSanitizerJsonConverter` |
| `xunit` / `xunit.runner.visualstudio` | 2.9.3 / 3.1.4 | tests | Test framework |
| `FluentAssertions` | 8.10.0 | tests | Assertions |
| `Moq` | 4.20.72 | UnitTests | Mocks |
| `Microsoft.AspNetCore.Mvc.Testing` | 10.0.9 | IntegrationTests | `WebApplicationFactory` |
| `coverlet.collector` | 6.0.4 | tests | Coverage |
| `Testcontainers.PostgreSql` | — (planned) | IntegrationTests | Real PostgreSQL for isolation suite |
| `NetArchTest.Rules` | — (planned — MT P5) | ArchitectureTests | Layer & tenancy rules |
| `QuestPDF` | — (planned) | Infrastructure | Payslips, offer letters, Form 16 |

> **Drift note:** v1.1 listed Serilog, MailKit, QuestPDF, `FluentValidation.AspNetCore` and Testcontainers as in use. Today logging is **NLog**, `SmtpEmailService` is a stub that only logs the message (it logs the reset link — must be removed before production), and the others are not referenced.

---

## 29. appsettings.json (Key-by-Key Explanation)

| Key | Explanation |
|---|---|
| `ConnectionStrings:DefaultConnection` | Npgsql connection string. Non-Development: from environment/secret store only. With RLS (MT P5) the app user is `workora_app` (no `BYPASSRLS`). |
| `ConnectionStrings:PlatformConnection` (planned — MT P5) | `workora_platform` role (`BYPASSRLS`) for migrations, purge/export jobs. |
| `JwtSettings:Issuer` / `Audience` | Must match token creation and validation. |
| `JwtSettings:SecretKey` | HMAC-SHA256 key ≥ 256 bits; environment only. |
| `JwtSettings:AccessTokenExpiryMinutes` / `RefreshTokenExpiryDays` | Short access token; rotating refresh token. |
| `CacheSettings:*` | Redis connection; empty → `MemoryCacheService`. |
| `Tenancy:CatalogCacheMinutes` (planned — MT P2) | TTL for `tenant:{uuid}` entries (default 5). |
| `Tenancy:PastDueGraceDays` (planned — MT P4) | Grace before writes are blocked (`402`). |
| `Tenancy:PurgeRetentionDays` (planned — MT P5) | Days after cancellation before `TenantPurgeJob` (default 90). |
| `CloudinarySettings:*` | Cloud name / key / secret; uploads private, under `tenants/{uuid}/…`. |
| `SmtpSettings:*` | SMTP host/port/credentials for `SmtpEmailService`. |
| `RateLimiting:*` (planned) | Move hard-coded limits from `Program.cs` to config. |
| `Cors:AllowedOrigins` | Next.js web origin(s). |

NLog configuration lives in `nlog.config` (layout must include `${scopeproperty:TenantId}` and `${scopeproperty:UserId}`).

---

## 30. Developer Workflow

```mermaid
flowchart LR
    A[Pick ticket] --> B[Branch from develop]
    B --> C[Classify any new entity - spec §3.1]
    C --> D[Vertical slice: Command/Query + Handler + Validator]
    D --> E[Unit tests + isolation test]
    E --> F[dotnet build + dotnet test]
    F --> G[Pull Request with tenancy checklist]
    G --> H[CI: build, unit, integration, architecture tests]
    H --> I{Review}
    I -->|changes| D
    I -->|approved| J[Merge to develop → Staging]
    J --> K[QA incl. two-tenant smoke test]
    K --> L[Release PR develop → main → Production]
```

### Bug Fix Workflow
Branch from `main` (hotfix) or `develop`. A regression test is mandatory. **Any cross-tenant leak is Severity-1**: hotfix branch, isolation test reproducing it, security log review, and a note to affected tenants if data was exposed.

---

## 31. Git Strategy

| Branch | Purpose |
|---|---|
| `main` | Production, always releasable |
| `develop` | Integration → Staging |
| `feature/{ticket}-{desc}` | New work from `develop` |
| `feature/mt-p{n}-{desc}` | Multi-tenancy migration phases (one phase may span several PRs) |
| `release/{version}` | Stabilisation |
| `hotfix/{ticket}-{desc}` | Urgent production fixes |

Conventional Commits: `feat:`, `fix:`, `refactor:`, `test:`, `docs:`, `chore:`; tenancy work may use scope `feat(tenancy): …`.

---

## 32. Testing Structure

```
tests/
├── Workora.Application.UnitTests/
│   └── Features/{Module}/
│       ├── {Action}CommandHandlerTests.cs     # mock repos + a FakeTenantContext
│       └── {Action}CommandValidatorTests.cs
├── Workora.API.IntegrationTests/
│   ├── Fixtures/
│   │   ├── WorkoraApiFactory.cs               (planned)  WebApplicationFactory<Program>
│   │   └── TwoTenantApiFactory.cs             (planned — MT P2) seeds Tenant A (2 companies) + Tenant B
│   ├── Controllers/{Module}ControllerTests.cs
│   └── Tenancy/                               (planned — MT P2) AC-MT-01…14
└── Workora.ArchitectureTests/                 (planned — MT P5)
    ├── LayerRules.cs
    └── TenancyRules.cs
```

- Unit tests use `FakeTenantContext` (implements `ITenantContext` + setter) — never mock `ITenantContext` per property.
- Integration tests run against real PostgreSQL (Testcontainers) because named filters, partial unique indexes and RLS cannot be verified on the InMemory provider.
- Every new list/get/update endpoint gets one isolation test (spec §17 checklist).

---

## 33. Logging Standards

- Inject `ILogger<T>`; use message templates: `_logger.LogInformation("Payroll run {PayrollRunUuid} approved", run.Uuid)`.
- `UserContextMiddleware` pushes **`UserId`, `TenantId`, `CompanyId`, `SupportMode`** into NLog `ScopeContext`; never add them manually to every message.
- Log at handler boundaries, not in every repository call.
- Never log PII (PAN, Aadhaar, bank account, salary, passwords, tokens). Log Uuids.
- Security events (`LogWarning`/`LogCritical` with event name): header override attempt by tenant user, `CROSS_TENANT_WRITE`, support-mode writes, repeated 404s on foreign Uuids from one user (possible enumeration).
- Background jobs log with the tenant they run for (`TenantJobRunner` pushes `TenantId`).

---

## 34. Security Standards

Adopted from the JaXmart backend rules and adapted to Workora:

1. **Tenancy / anti-IDOR**
   - Never trust `TenantId`/`CompanyId`/`UserId` from body, query, route or headers (except `X-Tenant-Id`/`X-Company-Id` for platform users in support mode).
   - Cross-tenant or cross-company access returns **404**.
   - `IgnoreQueryFilters([Tenant])` only in allowed folders; every use is code-reviewed.
   - Platform overrides (support mode) are audited with `impersonated_by_user_id` and `X-Support-Reason`.
2. **Authorization:** every endpoint has `[Authorize(Policy=…)]` (or explicit `[AllowAnonymous]` for `/auth/login`, `/auth/refresh-token`, `/auth/forgot-password`, `/auth/reset-password`, `/health`, biometric push with device key) and a class-level `[RequiresModule]`.
3. **Rate limiting policies** (`Program.cs`):

   | Policy | Applies to | Limit (initial) | Partition |
   |---|---|---|---|
   | Global | all | 100/min | IP (anonymous) / tenant (authenticated — MT P5) |
   | `LoginPolicy` (exists) | `/auth/login` | 5/min | IP |
   | `PasswordResetPolicy` (planned) | forgot/reset password | 3/15 min | IP + email |
   | `BulkImportPolicy` (planned) | bulk import endpoints | 5/hour | tenant |
   | `ExportPolicy` (planned) | report/statutory exports | 20/hour | tenant |
   | `AdminPolicy` (planned) | `/superadmin/*` | 60/min | user |
   | `DevicePushPolicy` (planned) | biometric push | 600/min | device key |
4. **Input:** FluentValidation on every field; `StringSanitizerJsonConverter` strips HTML from all strings; LINQ/parameterised SQL only.
5. **File uploads:** verify **magic bytes** (PDF `%PDF`, JPEG `FF D8 FF`, PNG `89 50 4E 47`) via `FileSignatureValidator`, not the `Content-Type` header or extension; max 10 MB per document, 25 MB for bulk import files; store **private** in Cloudinary under the tenant folder; serve via API with short-lived signed URLs; never under `wwwroot`.
6. **Sensitive data:** bank account numbers, PAN, Aadhaar encrypted at rest via `EncryptedFields` and `FieldCipher` in `Workora.Persistence/Security`; masked in DTOs except for users with `employee.sensitive.view`.
7. **Secrets:** from configuration/environment only; never logged.
8. **Tokens:** `sv` (security stamp) checked at refresh; suspension/role change/company-access change bumps the stamp.
9. **External calls:** explicit timeouts; failures translated by `GlobalExceptionMiddleware`.

---

## 35. Performance Standards

1. **Reads:** `AsNoTracking()` on every read; project with `ProjectTo`/`Select` — never load entities to map in memory.
2. **Pagination:** all lists inherit `PagedQueryBase` (`PageSize` clamped `1..100`); no unbounded result sets.
3. **Indexes:** every tenant table has an index **starting with `tenant_id`**; new queries ship with their index in the same PR.
4. **Caching:** master data (leave types, shifts, holidays, designations, payheads, permission catalogue, tenant catalogue) cached via `ICacheService` with tenant prefix; **evict on write** in the same command.
5. **Async background work:** imports > 500 rows, payroll batch, statutory files, tenant export → `202 Accepted` + `jobId`.
6. **No N+1:** use `Include`/projection; review generated SQL for new list endpoints.
7. **High-volume tables:** `field_gps_pings`, `attendance_records`, `audit_logs` — plan list partitioning by `tenant_id` hash or month when > 50 M rows.
8. **No blocking I/O:** `.Result`/`.Wait()` are rejected in review.

---

## 36. Coding Checklist

General:

- [ ] Naming per §20; XML doc comments present (§22)
- [ ] Handler has a validator if it takes input
- [ ] Repository interface in Domain, implementation in Persistence
- [ ] Controller is thin; no `AppDbContext`/Infrastructure reference in API controllers or Application
- [ ] Reads use `AsNoTracking` + projection; lists paginated via `PagedQueryBase`
- [ ] No secrets or PII in logs; messages contain no internal ids
- [ ] Unit tests for handler and new domain invariants

Tenancy (spec §17):

- [ ] New entity classified in spec §3.1 and implements the right marker(s)
- [ ] No `TenantId` in any request DTO, query string or route
- [ ] Any `CompanyId`/`CompanyUuid` input checked against `ITenantContext.AllowedCompanyIds`
- [ ] Every referenced entity loaded through the filtered `DbContext` (no raw ids copied in)
- [ ] Not-found and cross-tenant both return **404**
- [ ] No `IgnoreQueryFilters` outside allowed folders
- [ ] Raw SQL includes a `tenant_id` predicate
- [ ] Unique indexes include `tenant_id` or `company_id`
- [ ] Cache keys go through `ICacheService` (auto prefix); file paths through `IFileStorageService` (tenant folder)
- [ ] Background job payload carries `TenantId`
- [ ] Controller has `[RequiresModule(...)]`
- [ ] Isolation test added for any new list/get/update endpoint

## 37. Pull Request Checklist

- [ ] PR links the ticket; tenancy-affecting PRs reference the MT phase (P1–P5)
- [ ] CI green: build, unit, integration (incl. tenancy suite), architecture tests
- [ ] Migration included if schema changed, with `Down()`; backfill tested on a Staging snapshot
- [ ] Swagger reviewed; routes use `{uuid:guid}`; DTOs expose no int ids / TenantId
- [ ] Reviewer confirmed the tenancy checklist (§36) item by item
- [ ] At least one approval from a reviewer outside the feature area

## 38. Deployment Checklist

- [ ] Migration dry-run against a Staging snapshot (check backfill counts: zero rows with `tenant_id IS NULL` on tenant tables)
- [ ] Feature flag defaults off in Production where applicable
- [ ] `/health` green after deploy
- [ ] Two-tenant smoke test on Staging (login as two tenants, compare lists)
- [ ] Rollback plan (previous image tag) documented
- [ ] Error-rate and security-event dashboards checked for 30 minutes post-deploy

---

## 39. Drift Register (Doc v1.1 vs Code at `8494df4`)

| # | v1.1 said | Code actually has | Resolution in v2.0 |
|---|---|---|---|
| D-01 | `Workora.sln`, `Directory.Packages.props`, `.editorconfig` | `Workora.slnx`; no CPM file; no `.editorconfig` | Tree fixed; CPM marked planned |
| D-02 | Tests `Workora.UnitTests`, `Workora.IntegrationTests` | `Workora.Application.UnitTests`, `Workora.API.IntegrationTests` | Renamed |
| D-03 | `Domain/Specifications/` | Not present | Removed |
| D-04 | `Money`, `DateRange` value objects | Only `EmailAddress` | Marked planned |
| D-05 | `CachingBehavior` exists | Only Logging/Validation/Transaction | Marked planned |
| D-06 | `Common/Mappings/MappingProfile.cs` | Per-module `Features/{Module}/Mappings/` | Fixed |
| D-07 | Infrastructure `FileStorage/LocalFileStorageService`, `Pdf/`, `BackgroundJobs/` | `Storage/CloudinaryFileStorageService`; no Pdf/BackgroundJobs | Fixed / planned |
| D-08 | `CurrentUserService` in Infrastructure | In `API/Services` | Fixed |
| D-09 | Persistence interceptors `AuditSaveChanges`, `SoftDelete`; seeders `PermissionSeeder`, `RoleSeeder`, `DevelopmentDataSeeder` | `PublishDomainEventsInterceptor`; `DatabaseSeeder` + `PermissionCatalog`; audit stamping in `AppDbContext.SaveChangesAsync` | Fixed |
| D-10 | Shared `Constants/`, `Extensions/` | Only `Guards/`, `Responses/` | Constants marked planned |
| D-11 | API `CorrelationIdMiddleware`, `RequestLoggingMiddleware`, `Filters/`, Swagger/Auth extensions | `RequestResponseLoggingMiddleware`, `SecurityHeadersMiddleware`, `UserContextMiddleware`, `Converters/`, `Services/`, `AuthorizationPolicyExtensions` | Fixed |
| D-12 | `BaseEntity` with `string Uuid`, audit fields duplicated | `int Id`, `Guid Uuid`, `IsActive`, domain events; audit fields only in `AuditableEntity` | Fixed |
| D-13 | `ApiResponse.Success` property | `IsSuccess` | Fixed |
| D-14 | Handlers return raw types (`Guid`) | Handlers return `ApiResponse<T>` | Templates fixed |
| D-15 | Persistence depends on Domain only | Persistence → Application + Domain | Fixed |
| D-16 | Serilog, MailKit, QuestPDF, Testcontainers in use | NLog; none of the others | Package table fixed |
| D-17 | Routes `{id:guid}` | Routes use `{id:int}` today | Target is `{uuid:guid}` (spec G-16) |
| D-18 | `ICurrentUserService` exposes `TenantId` | It does not; tenant via `ITenantResolutionService` (legacy) | Target: `ITenantContext` |
| D-19 | Middleware order with `UseAuthorization` before `UseRateLimiter` | Rate limiter → CORS → Authentication → UserContext → Authorization | §15 fixed |

---

## 40. Module Code Standard and Rules for AI Coding Agents

**This section is authoritative for how backend code is written today** (in force since December 2026; reference modules: Tasks, Performance, Helpdesk, Recruitment, Onboarding). Where an older section of this document shows a different shape (one folder per action, AutoMapper in handlers, `Uuid` routes), follow this section. On tenancy rules, `MultiTenancy_Architecture.md` still wins. The `backend-standards` agent in `.claude/agents/` and `.agents/AGENTS.md` apply these rules.

### 40.1 Where a module's code lives

```
Workora.Domain/
├── Entities/{Entity}.cs                  # rich entity: private setters, static Create(...), behaviour methods, DomainException on rule breaks
├── Enums/{Name}.cs                       # every enum, explicit values starting at 1
└── Interfaces/I{Module}Repository.cs     # repository contract (Async suffix, CancellationToken last)
Workora.Shared/Constants/
├── Messages/{Module}Messages.cs          # every user-facing text; values via "...Format" + string.Format
├── Domain/{Module}Limits.cs              # numeric limits, file types, storage folder names
└── Authorization/PolicyNames.cs, ModuleCodes.cs
Workora.Application/Features/{Module}/
├── Commands/{Verb}{Thing}Command.cs      # record : IRequest<ApiResponse<TDto>>
├── Queries/Get{Thing}Query.cs            # record; list queries inherit PagedQueryBase
├── Validators/{Command}Validator.cs      # FluentValidation, messages from {Module}Messages
├── DTOs/{Thing}Dto.cs, {Thing}Request.cs, {Thing}ActionsDto.cs   # one public type per file; static From(...) mappers
├── Handlers/{Module}CommandHandlers.cs, {Module}QueryHandlers.cs # grouped IRequestHandler classes
└── Common/{Module}Actor.cs, I{Module}ActorResolver.cs, {Module}ActorResolver.cs
Workora.Persistence/
├── Configurations/{Entity}Configuration.cs
├── Repositories/{Module}Repository.cs    # : GenericRepository<TRoot>, I{Module}Repository
└── Migrations/                           # generated, then hand-edited (see 40.6); never edit an existing migration
Workora.API/
├── Controllers/v1/{Module}Controller.cs  # AuthController style (40.2)
└── Models/{Thing}Form.cs                 # multipart forms only
```

Older modules still have a `Mappings/` folder with an AutoMapper profile; new modules map with static `From(...)` methods on the DTO instead.

### 40.2 Controllers (AuthController style)

```csharp
/// <summary>
/// Onboarding: the company checklist, each new joiner's onboarding, and the documents they hand in.
/// </summary>
[ApiController]
[Route("api/v1/onboarding")]
[RequiresModule(ModuleCodes.Onboarding)]
public class OnboardingController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="OnboardingController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public OnboardingController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Onboardings
    /// <summary>
    /// Gets an onboarding with its items. Open to HR, the employee and their manager.
    /// </summary>
    /// <param name="id">The onboarding ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the onboarding and its items.</returns>
    [HttpGet("{id:int}")]
    [Authorize]
    public async Task<ApiResponse<OnboardingDetailDto>> GetOnboarding(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetOnboardingQuery(id), cancellationToken);

    #endregion
}
```

Rules:
- Only `IMediator` is injected. No repositories, `DbContext` or services.
- Route prefix `api/v1/<resource>`; ids are `{id:int}`; state changes are `POST <resource>/{id}/<verb>` (`publish`, `cancel`, `complete`, ...).
- `[RequiresModule(...)]` on the class; `[Authorize(Policy = PolicyNames.X.Y)]` on each action. Use plain `[Authorize]` only when the handler itself decides (self-service, "my manager", the owner) — the actor then checks.
- Multi-line `/// <summary>`, a `<param>` for **every** parameter (`cancellationToken` = "Cancels the request."), a `<returns>` on every action.
- Signature on one line; `=> await _mediator.Send(..., cancellationToken);` on the next line, for every action.
- Actions grouped in `#region <Resource>` blocks; private helpers in `#region Helpers`.
- Commands are built from a `...Request` body record plus route values: `new UpdateThingCommand(id, body.A, body.B)`.
- File upload: `[Consumes("multipart/form-data")]`, `[RequestSizeLimit]` and `[RequestFormLimits]` from `{Module}Limits`, and the form model in `API/Models/{Thing}Form.cs`. No logic in actions, file actions included: an upload passes `form.File.ToUploadedFile()` (or `ToOptionalUploadedFile()` when the file may be left out) from `Workora.API.Extensions`; a download is `=> this.ToFileResult(await _mediator.Send(..., cancellationToken));` (file on success, the `ApiResponse` on failure; the result DTO implements `IFileContent`). No `try`/`finally`, `if` or stream handling in a controller. The upload is `UploadedFile` (`Application/Common/Models`); ASP.NET Core disposes the request stream at the end of the request.

### 40.3 Commands, queries, validators and handlers

- Commands/queries are `record`s returning `ApiResponse<T>`; they never carry `TenantId`. Company comes from `ITenantContext.ResolveCompanyId()`.
- Every command with input has a validator; every message comes from `{Module}Messages`. Field errors use the command property name.
- Handlers are grouped per module (`{Module}CommandHandlers`, `{Module}QueryHandlers`, optionally one more for a sub-area) and implement several `IRequestHandler<,>`.
- Handler shape: resolve the actor → load through the repository → `actor.Actions(entity).X` must be true (else `ActionNotAllowed`) → call the entity method → `SavedAsync(...)` saves once and reloads the detail DTO.
- Not found and not allowed-to-see both return `{Thing}NotFound` (no existence leak across users or tenants).
- Input problems tied to a field: `FieldFail<T>("field", message)`; rule breaks inside the entity throw `DomainException` (mapped to a failed `ApiResponse` by the middleware).
- "Today" for business dates is India time: `DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime)`.

### 40.4 Actor and allowed actions

Every module with per-record rules has an actor record built once per request by `I{Module}ActorResolver` (registered in `Application/DependencyInjection.cs`) from `ISelfServiceEmployeeResolver`, `ICurrentUserService.HasPermission(...)` and `IUserRepository`:

```csharp
public record OnboardingActor(int? EmployeeId, string Name, bool CanView, bool CanManage)
{
    public bool CanSee(Onboarding o) => SeesAll || IsSelf(o) || IsManagerOf(o.Employee);
    public OnboardingActionsDto Actions(Onboarding o) => new(Cancel: CanManage && o.Status == OnboardingStatus.InProgress, AddItem: CanManage && o.IsOpen);
}
```

The `...ActionsDto` goes out with each DTO so the frontend shows only allowed buttons, and the same object guards the handler. Never repeat a permission rule in two places.

### 40.5 Domain, enums and repositories

- Entities: `TenantAuditableEntity` (+ `ICompanyScoped` when company-owned), private setters, private parameterless constructor for EF, `static Create(...)`, behaviour methods that guard state (`DomainException` with a `{Module}Messages` text). Child collections are a private `List<>` exposed as `IReadOnlyCollection<>` (`UsePropertyAccessMode(Field)` in the configuration).
- Enums: only in `Workora.Domain/Enums`, explicit values from 1, one per file. Moves on a record are an enum too (`OnboardingItemMove`).
- Repositories: interface in `Domain/Interfaces`, implementation in `Persistence/Repositories`; every method `...Async(..., CancellationToken cancellationToken = default)`; reads `AsNoTracking()` unless the caller will change the result ("tracked" in the XML comment); paging returns `(IReadOnlyList<T> Items, int TotalCount)`. No `tenantId` parameters — the named query filters scope every query.

### 40.6 Migrations

Generate with `dotnet ef migrations add <Name>`, then hand-edit:
- data conversions (`UPDATE ... CASE`) before dropping old columns, and the reverse in `Down`;
- same-tenant composite keys: `ALTER TABLE t ADD CONSTRAINT ak_t_tenant_id_id UNIQUE (tenant_id, id)` and `FOREIGN KEY (tenant_id, col) REFERENCES other (tenant_id, id)`;
- row-level security on every new table (`tenant_isolation` policy, see `AddOnboardingWorkflow`);
- `Down` drops those constraints first and restores what `Up` removed.
Check with `dotnet ef migrations has-pending-model-changes` and a down/up round-trip on a scratch database. Never edit an existing migration.

### 40.7 Checklist before work is done

1. `dotnet build Workora.slnx --no-incremental` with no new warnings.
2. `dotnet test` for `tests/Workora.Application.UnitTests` and `tests/Workora.ArchitectureTests`; new domain rules and actor permissions get unit tests.
3. `dotnet ef migrations has-pending-model-changes` reports no changes.
4. XML comments on every public member; no inline user-facing strings; no enum outside `Domain/Enums`; one public type per file; usings sorted (System, Microsoft, third-party, Workora).
5. Docs: `TechnicalDocument.md` (tables, endpoints) and `Workora_FRD.md` when behaviour changes.

### 40.8 Short rules (tenancy and safety)

1. **Layers:** `API → Application → Domain`; `Infrastructure`/`Persistence` implement Application/Domain interfaces.
2. **Tenancy:** classify every new entity and implement `ITenantEntity` (+ `ICompanyScoped`) or `ITenantOptional`; read tenant/company only from `ITenantContext`; no `HasQueryFilter` in configurations; `IgnoreQueryFilters` only in `Features/SuperAdmin`, `Features/Platform`, login/refresh handlers and seeders.
3. **Reads:** inherit `PagedQueryBase`; never return unbounded lists.
4. **Writes:** load referenced entities through repositories and check they belong to the active company; one `SaveChangesAsync` per command.
5. **Uploads:** size cap and extension allow-list from `{Module}Limits`; stored through `IFileStorageService` under the tenant folder; downloads go through a permission-checked query.

---

## 41. Appendix

### References
- `backend/docs/MultiTenancy_Architecture.md` — tenancy specification (authoritative)
- `backend/docs/TechnicalDocument.md` — architecture, schema, API catalogue
- `backend/docs/Workora_FRD.md` — functional requirements
- Martin, R. C., *Clean Architecture*; Evans, E., *Domain-Driven Design*
- EF Core 10 — named global query filters; MediatR; FluentValidation; OWASP API Security Top 10 (API1 BOLA)

### Glossary

| Term | Meaning |
|---|---|
| Tenant | Customer organization holding one subscription; root of isolation (UI: "Organization") |
| Company | Legal entity inside a tenant; owns branches, employees, payroll |
| Active company | Company in the JWT `cid` claim |
| Platform user | User with `TenantId = null` (SuperAdmin, PlatformSupport, PlatformBilling) |
| Support mode | Platform user acting inside one tenant via `X-Tenant-Id`; audited, read-only by default |
| Named query filter | EF Core 10 filter with a name, so one can be ignored without the others |
| MT Pn | Multi-tenancy migration phase n (spec §16) |
| IDOR / BOLA | Accessing another tenant's object by guessing its identifier |

---

*End of Workora — Backend Code Structure Documentation v2.1*
