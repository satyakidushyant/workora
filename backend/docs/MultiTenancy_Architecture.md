# Workora
## Multi-Tenancy Architecture Specification
### Version 1.0 — Canonical Reference

---

## Document Control

| Field | Value |
|---|---|
| **Project** | Workora — 360° HRMS & Payroll SaaS |
| **Document** | Multi-Tenancy Architecture Specification |
| **Version** | 1.0 |
| **Status** | Implemented through P5 — see §18 for what is in the code and what is still open |
| **Created** | 2026-12-03 |
| **Owner** | Backend Architecture |
| **Applies to** | `backend/src/*` (all six projects), `frontend/workora-web` |

### Authority

This document is the **single source of truth for tenancy**. Where `Workora_FRD.md`, `TechnicalDocument.md`, `CodeStructure.md` or `Workora_Full_Frontend_Backend_Logic.md` describe tenancy, they summarise this document and link back to it. If they disagree, this document wins and the other document is a defect.

### Revision History

| Version | Date | Description |
|---|---|---|
| 1.1 | 2026-12-03 | P1–P5 implemented; §18 records what is in the code and what is still open. |
| 1.0 | 2026-12-03 | First canonical spec. Fixes the tenant model (Tenant → Companies), isolation strategy (shared DB + `TenantId` + EF Core named query filters, RLS as second line), resolution (JWT claims only), and the migration path from the current code. |

### Architecture Decisions (ADR summary)

| # | Decision | Chosen option | Rejected options | Reason |
|---|---|---|---|---|
| ADR-MT-01 | What is a tenant? | **Tenant = customer organization** (the subscription holder). A tenant owns **one or more Companies** (legal entities). | Tenant = Company (1:1) | Indian employer groups run several legal entities (separate PAN/TAN/PF/ESIC codes, separate payroll) under one HR team and one subscription. |
| ADR-MT-02 | Data isolation | **Shared PostgreSQL database, shared schema, `tenant_id` column on every tenant-owned table**, enforced by EF Core global query filters + a save-changes interceptor. PostgreSQL Row-Level Security added later as defence in depth. | Database per tenant; hybrid | Lowest operating cost, one migration path, fits current EF Core code. |
| ADR-MT-03 | Tenant resolution | **JWT claims only** (`tid`, `cid`). Email is unique platform-wide. SuperAdmin switches context with the `X-Tenant-Id` header. | Subdomain per tenant | No DNS/certificate work; single login page; simpler mobile app. |
| ADR-MT-04 | Code layout | **Keep the six projects** (Domain / Application / Infrastructure / Persistence / Shared / API). | JaXmart 4-project layout | No refactor churn; tenancy is a cross-cutting concern that fits the existing layers. |
| ADR-MT-05 | Identifier exposure | Internal `int Id` stays the PK/FK; **only `Guid Uuid` leaves the API** (URLs, JWT claims, headers). | Exposing int ids | Prevents enumeration across tenants (OWASP API1 BOLA). |

---

## Table of Contents

1. [Terminology](#1-terminology)
2. [Tenancy Hierarchy](#2-tenancy-hierarchy)
3. [Data Scope Classification (All Entities)](#3-data-scope-classification-all-entities)
4. [Tenant Context — How a Request Gets Its Tenant](#4-tenant-context--how-a-request-gets-its-tenant)
5. [Data Isolation Enforcement](#5-data-isolation-enforcement)
6. [Identity, Users, Roles & Company Access](#6-identity-users-roles--company-access)
7. [Platform (SuperAdmin) Access & Support Mode](#7-platform-superadmin-access--support-mode)
8. [Subscriptions, Plans, Module Licensing & Seat Cap](#8-subscriptions-plans-module-licensing--seat-cap)
9. [Tenant Lifecycle & Provisioning](#9-tenant-lifecycle--provisioning)
10. [Tenant-Aware Infrastructure (Cache, Files, Jobs, Events, Logs, Email)](#10-tenant-aware-infrastructure)
11. [Database Schema Changes](#11-database-schema-changes)
12. [API Contract Changes](#12-api-contract-changes)
13. [Error Codes](#13-error-codes)
14. [Testing & Verification](#14-testing--verification)
15. [Gap Analysis — Current Code vs Target](#15-gap-analysis--current-code-vs-target)
16. [Migration Plan](#16-migration-plan)
17. [Developer Rules (Checklist)](#17-developer-rules-checklist)

---

## 1. Terminology

| Term | Meaning | UI label |
|---|---|---|
| **Platform** | Workora itself, operated by the platform owner. | — |
| **Platform user** | A user with `TenantId = null` (SuperAdmin, PlatformSupport, PlatformBilling). | "Workora Admin" |
| **Tenant** | A customer organization that holds one subscription. Root of data isolation. Entity: `Tenant`. | **Organization** |
| **Company** | A legal entity inside a tenant (own PAN, TAN, PF establishment code, ESIC code, PT registration, GSTIN, fiscal year, payroll). Entity: `Company`. | **Company** |
| **Active company** | The company a tenant user is currently working in (JWT claim `cid`). | Company switcher |
| **Tenant user** | A user with a non-null `TenantId`. Can access one or more companies of that tenant. | — |
| **Tenant-owned row** | Any row carrying a non-null `tenant_id`. | — |
| **Support mode** | A platform user acting inside one tenant via `X-Tenant-Id`. Always audited. | "Viewing as <Org>" banner |

> The existing API and UI already use the word **Organization** for what this spec calls a Tenant (`/api/v1/superadmin/organizations`). That naming is kept. In code the class is `Tenant`.

---

## 2. Tenancy Hierarchy

```mermaid
flowchart TD
    P[Platform — Workora] --> T1[Tenant: Acme Group]
    P --> T2[Tenant: Beta Textiles]
    T1 --> S1[TenantSubscription → SubscriptionPlan]
    T1 --> C1[Company: Acme Industries Pvt Ltd]
    T1 --> C2[Company: Acme Logistics LLP]
    C1 --> B1[Branch: Pune Plant]
    C1 --> B2[Branch: Mumbai HO]
    B1 --> D1[Department]
    D1 --> E1[Employee]
    T1 --> U1[Users of Acme — may access C1, C2 or both]
    T2 --> C3[Company: Beta Textiles Pvt Ltd]
```

Rules:

1. **MT-H-01** Every tenant has **at least one** company. The first company is created during provisioning (§9).
2. **MT-H-02** A company belongs to exactly one tenant for its whole life. Companies are never moved between tenants.
3. **MT-H-03** An employee belongs to exactly one company. Moving a person between two companies of the same tenant is an **exit + rehire** (new `Employee` row, new employee code, new statutory joining), because PF/ESIC/TDS are per legal entity. The two records are linked by `PreviousEmployeeId`.
4. **MT-H-04** A user belongs to at most one tenant. Platform users have no tenant.
5. **MT-H-05** Subscription, seat limit and licensed modules are held at **tenant** level and shared by all companies of the tenant.

---

## 3. Data Scope Classification (All Entities)

Every entity in `Workora.Domain/Entities` has exactly one scope. The scope decides which marker interfaces it implements and which filters apply.

| Scope | Marker interface(s) | Filter applied | Columns |
|---|---|---|---|
| **Platform** | none | soft-delete only | no `tenant_id` |
| **Platform-or-Tenant** | `ITenantOptional` | `tenant_id IS NULL OR tenant_id = @tid` | `tenant_id NULL` |
| **Tenant** | `ITenantEntity` | `tenant_id = @tid` | `tenant_id NOT NULL` |
| **Company** | `ITenantEntity`, `ICompanyScoped` | `tenant_id = @tid AND company_id IN @allowedCompanies` | `tenant_id`, `company_id` NOT NULL |

**Rule MT-S-01 — denormalise `tenant_id` everywhere.** Child tables (e.g. `leave_balances`, `loan_emi_schedules`) carry `tenant_id` (and `company_id` when company-scoped) **directly**, copied from the parent on insert. Filters must never depend on a join.

### 3.1 Classification table

| Entity | Scope | Notes |
|---|---|---|
| `Tenant` *(new)* | Platform | The root. |
| `SubscriptionPlan` | Platform | Plan catalogue. |
| `PlanModule` *(new)* | Platform | Modules included in a plan. |
| `Permission` | Platform | Global permission catalogue (`module.action`). |
| `SystemSetting` | Platform-or-Tenant | `tenant_id NULL` = platform default; tenant row overrides. Replaces today's `CompanyId`. |
| `User` | Platform-or-Tenant | `NULL` = platform user. |
| `Role` | Platform-or-Tenant | `NULL` + `IsSystemRole` = built-in role visible to all tenants (read-only); tenant rows = custom roles. |
| `RolePermission` | Platform-or-Tenant | Copies `tenant_id` from its role. |
| `AuditLog` | Platform-or-Tenant | `NULL` = platform event. Also stores `ImpersonatedByUserId`. |
| `LoginAuditLog` | Platform-or-Tenant | Same as `AuditLog`. |
| `TenantSubscription` *(new)* | Tenant | Current and historical subscriptions. |
| `TenantModuleOverride` *(new)* | Tenant | Per-tenant add-on/remove of modules. |
| `Company` | Tenant | Legal entity. |
| `UserRole` | Platform-or-Tenant | `NULL` = platform user's role assignment; non-null = tenant user's assignment (copies `tenant_id` from the user). |
| `UserCompanyAccess` *(new)* | Tenant | Which companies a user may enter; one row flagged `IsDefault`. |
| `RefreshToken` | Platform-or-Tenant | Copies `tenant_id` from user. |
| `PasswordResetToken` | Platform-or-Tenant | Copies `tenant_id` from user. |
| `Notification` | Tenant | Platform broadcast notifications are fanned out per tenant. |
| `Designation` | Tenant | Shared job titles/grades across companies of a tenant. |
| `Branch` | Company | |
| `Department` | Company | |
| `Employee` | Company | **Gains `CompanyId`** (today derived via department/branch). As built (2026-12-07): a move to another company ends the record and creates a new one there, linked by `previous_employee_id` (same-tenant FK); email and national ID are unique among people still employed in the tenant. |
| `FinancialYear` | Company | Fiscal settings are per legal entity. As built (2026-12-04): `company_id` with a same-tenant FK; names unique and at most one current year per company; existing tenant-wide years were moved to the first company and copied to the others. |
| `Holiday` | Company | Optional `BranchId` narrows further. |
| `LeaveType` | Company | |
| `Shift` | Company | |
| `SalaryStructure` | Company | |
| `PayrollRun` | Company | |
| `Asset` | Company | |
| `Document` | Company | Same-tenant FKs to the company and the employee (NULL for a company document). Files are served only through `DocumentsController` after the access check. |
| `Policy` | Company | Same-tenant FK to the company; principal of `(tenant_id, id)` for its versions and acknowledgments. Files are served only through `PoliciesController` after the access check. |
| `HelpdeskTicket` | Company | |
| `TaskItem` | Company | |
| `TrainingProgram` | Company | |
| `JobPosting` | Company | |
| `OnboardingChecklist` | Company | |
| `Appraisal` | Company | |
| `Candidate` | Company | Copies company from job posting. |
| `Interview` | Company | |
| `JobOffer` | Company | |
| `AttendanceRecord` | Company | Copies `tenant_id`, `company_id` from employee. |
| `AttendanceCorrection` | Company | " |
| `EmployeeBankDetail` | Company | " |
| `EmployeeEmergencyContact` | Company | " |
| `EmployeeEmploymentHistory` | Company | " |
| `Onboarding` | Company | Copies `tenant_id`, `company_id` from employee. |
| `OnboardingItem` | Company | Copies from its onboarding. |
| `EmployeeSalaryAssignment` | Company | " |
| `EmployeeShiftAssignment` | Company | " |
| `ExpenseClaim` | Company | " |
| `FieldVisit` | Company | " |
| `FieldGpsPing` | Company | " (high volume — partition by `tenant_id` later) |
| `LeaveBalance` | Company | " |
| `LeaveRequest` | Company | " |
| `LeaveApproval` | Company | " |
| `LoanRecord` | Company | " |
| `LoanEmiSchedule` | Company | " |
| `OvertimeRequest` | Company | " |
| `HelpdeskTicketComment` | Company | Copies from ticket. |

**Planned entities (described in the FRD, not yet in code) — scope fixed in advance:**

| Entity | Scope | Notes |
|---|---|---|
| `Payhead` | Company | Earning/deduction heads; seeded from templates at company provisioning. As built (2026-12-04): `company_id` with a same-tenant FK, codes unique per company, ten usual payheads seeded for new companies and added to existing ones by migration. |
| `WeeklyOffPolicy` | Company | Optional `BranchId`. |
| `ShiftRoster` / `RosterAssignment` | Company | Rotating rosters. |
| `PolicyVersion` | Company | Same-tenant FKs to the company and the policy; principal of `(tenant_id, id)` for acknowledgments. |
| `PolicyAcknowledgment` | Company | Same-tenant FKs to the company, the policy, the version and the employee. |
| `BiometricDevice` | Company | Carries `BranchId`; `api_key` resolves tenant context for device push (§10). |
| `PerformanceCycle`, `EmployeeGoal` | Company | |
| `TrainingEnrollment` | Company | Copies `tenant_id`, `company_id` from `TrainingProgram`; same-tenant FKs to the program and the employee. |
| `SalaryRevision` | Company | Copies from employee. As built (2026-12-04): `company_id` with a same-tenant FK; always the active company. |
| `EmployeeExit` (+ `EmployeeExitItem`) | Company | As built (2026-12-04): `company_id` with a same-tenant FK, copied from the employee; the steps belong to the exit. |

**Rule MT-S-02 — every new entity must be added to this table** and to the allow-list in the architecture test (§14.2). An entity with no scope fails the build.

---

## 4. Tenant Context — How a Request Gets Its Tenant

### 4.1 JWT claims

| Claim | Type | Present for | Meaning |
|---|---|---|---|
| `sub` | Guid | all | `User.Uuid` |
| `tid` | Guid | tenant users | `Tenant.Uuid` |
| `cid` | Guid | tenant users | Active `Company.Uuid` |
| `utype` | string | all | `platform` or `tenant` |
| `role` | string[] | all | Role names |
| `permission` | string[] | all | Permission codes |
| `sv` | int | all | Security stamp version — bumped on role/company-access change to invalidate old tokens |

Claims carry **Uuids only** (ADR-MT-05). The request pipeline turns them into internal ids through a cached lookup.

### 4.2 `ITenantContext` (Application layer contract)

```csharp
namespace Workora.Application.Common.Interfaces;

/// <summary>Tenant scope of the current request. Populated once per request by TenantResolutionMiddleware.</summary>
public interface ITenantContext
{
    int? TenantId { get; }                 // null for platform users outside support mode
    Guid? TenantUuid { get; }
    int? CompanyId { get; }                // active company
    Guid? CompanyUuid { get; }
    IReadOnlyCollection<int> AllowedCompanyIds { get; }
    TenantStatus? TenantStatus { get; }
    bool IsPlatformUser { get; }
    bool IsSupportMode { get; }            // platform user acting inside a tenant
    bool IsSupportWriteAllowed { get; }
    bool HasTenant => TenantId.HasValue;
}

/// <summary>Write side, used only by the middleware, background-job runner and tests.</summary>
public interface ITenantContextSetter
{
    void Set(TenantContextSnapshot snapshot);
}
```

`ITenantContext` replaces `ITenantResolutionService` (see §15). Handlers read it; they never compute the tenant themselves.

### 4.3 `TenantResolutionMiddleware` (API layer)

Pipeline position: **after** `UseAuthentication()`, **before** `UseAuthorization()`.

```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant Auth as JwtBearer
    participant MW as TenantResolutionMiddleware
    participant Cache as Redis (tenant:{uuid})
    participant DB as PostgreSQL
    participant H as MediatR Handler

    C->>Auth: Bearer JWT (+ X-Tenant-Id if SuperAdmin)
    Auth-->>MW: ClaimsPrincipal
    alt utype = tenant
        MW->>Cache: get tenant:{tid}
        Cache-->>MW: miss
        MW->>DB: tenants + subscription + modules
        MW->>Cache: set (TTL 5 min)
        MW->>MW: verify cid ∈ user's allowed companies (cache user:{sub}:companies)
        MW->>MW: verify tenant status allows request
    else utype = platform and X-Tenant-Id present
        MW->>MW: require superadmin.tenant.support permission
        MW->>MW: support mode (read-only unless superadmin.tenant.write)
    else platform without header
        MW->>MW: TenantId = null (platform scope)
    end
    MW->>MW: ITenantContextSetter.Set(...) + NLog scope TenantId/CompanyId
    MW->>H: continue
```

Rules:

1. **MT-R-01** A tenant user's `tid` must resolve to an existing tenant, else `401 TENANT_NOT_FOUND`.
2. **MT-R-02** `cid` must be in the user's `UserCompanyAccess`, else `403 COMPANY_ACCESS_DENIED`.
3. **MT-R-03** Status gate (see §9.1): `Suspended` → `403 TENANT_SUSPENDED` (except `/auth/*`, `/auth/me`); `Cancelled` → `401 TENANT_CANCELLED`; `PastDue` → reads allowed, writes allowed during grace, then `402 SUBSCRIPTION_EXPIRED`.
4. **MT-R-04** `X-Tenant-Id` / `X-Company-Id` sent by a **tenant** user are **ignored and logged** as a security event.
5. **MT-R-05** Anonymous endpoints (`/auth/login`, `/auth/forgot-password`, `/health`, biometric device push) run with no tenant; the handler resolves the tenant from the record it loads (user by email, device by API key) and calls `ITenantContextSetter` itself.

### 4.4 Company switching

`POST /api/v1/auth/switch-company { companyUuid }` → validates access → issues a new access + refresh token pair with the new `cid`. No header-based company switching for tenant users (keeps the token the only source of truth).

---

## 5. Data Isolation Enforcement

Four layers. A defect in one must not leak data.

| Layer | Mechanism | Owner |
|---|---|---|
| L1 | Handlers never accept `TenantId` from input; `CompanyId` from input is checked against `AllowedCompanyIds`. | Application |
| L2 | EF Core **named global query filters** on every scoped entity. | Persistence |
| L3 | `TenantStampingInterceptor` on `SaveChanges` sets and guards `tenant_id`/`company_id`. | Persistence |
| L4 | PostgreSQL **Row-Level Security** with `app.tenant_id` session variable (Phase 5). | Database |

### 5.1 Domain markers

```csharp
namespace Workora.Domain.Common;

public interface ITenantEntity   { int TenantId { get; } void AssignTenant(int tenantId); }
public interface ITenantOptional { int? TenantId { get; } }
public interface ICompanyScoped  { int CompanyId { get; } }
```

`AssignTenant` throws `DomainException` if a different non-zero tenant is already set.

### 5.2 Named query filters (EF Core 10)

```csharp
// AppDbContext.OnModelCreating — applied by convention over all entity types
foreach (var et in modelBuilder.Model.GetEntityTypes())
{
    if (typeof(ISoftDeletable).IsAssignableFrom(et.ClrType))
        modelBuilder.Entity(et.ClrType).HasQueryFilter(QueryFilters.SoftDelete, BuildSoftDeleteFilter(et.ClrType));

    if (typeof(ITenantEntity).IsAssignableFrom(et.ClrType))
        modelBuilder.Entity(et.ClrType).HasQueryFilter(QueryFilters.Tenant,
            BuildFilter<ITenantEntity>(e => _tenant.BypassTenantFilter || e.TenantId == _tenant.TenantId));

    if (typeof(ICompanyScoped).IsAssignableFrom(et.ClrType))
        modelBuilder.Entity(et.ClrType).HasQueryFilter(QueryFilters.Company,
            BuildFilter<ICompanyScoped>(e => _tenant.BypassCompanyFilter || _tenant.AllowedCompanyIds.Contains(e.CompanyId)));

    if (typeof(ITenantOptional).IsAssignableFrom(et.ClrType))
        modelBuilder.Entity(et.ClrType).HasQueryFilter(QueryFilters.Tenant,
            BuildFilter<ITenantOptional>(e => _tenant.BypassTenantFilter || e.TenantId == null || e.TenantId == _tenant.TenantId));
}
```

- Filter names live in `Workora.Persistence/QueryFilters.cs`: `SoftDelete`, `Tenant`, `Company`.
- **Per-configuration `HasQueryFilter(x => !x.IsDeleted)` calls are removed** — an unnamed filter in a configuration would replace the convention filters.
- `BypassTenantFilter` is true **only** for a platform user outside support mode. A platform user in support mode is filtered to the chosen tenant like everyone else.
- `IgnoreQueryFilters([QueryFilters.Tenant])` is allowed **only** in `Features/SuperAdmin/**` and `Features/Platform/**` handlers, in seeders and in migrations. An architecture test enforces this (§14.2).
- The default filter for company-scoped data is **all allowed companies**, not only the active one. Handlers that work on "the current company" (payroll run, statutory exports, company dashboard) add `.Where(x => x.CompanyId == _tenant.CompanyId)` explicitly.

### 5.3 `TenantStampingInterceptor`

On `SavingChanges`:

| Entry state | Entity | Action |
|---|---|---|
| Added | `ITenantEntity` with `TenantId == 0` | `AssignTenant(_tenant.TenantId)`; throw `TenantContextMissingException` if context has no tenant. |
| Added | `ITenantEntity` with `TenantId != _tenant.TenantId` | throw `CrossTenantWriteException` (500, logged as security incident). |
| Added | `ICompanyScoped` with `CompanyId ∉ AllowedCompanyIds` | throw `ForbiddenException(COMPANY_ACCESS_DENIED)`. |
| Modified | any | `TenantId` / `CompanyId` marked unmodified; a change attempt throws `CrossTenantWriteException`. |
| Any | support mode without write permission | throw `ForbiddenException(SUPPORT_MODE_READ_ONLY)`. |

Order in `AddInterceptors`: `TenantStampingInterceptor` → `AuditableEntityInterceptor` → `PublishDomainEventsInterceptor`.

### 5.4 Handler rules (anti-IDOR)

```csharp
// Correct: lookup by Uuid through the filtered DbSet; another tenant's row is simply not found.
var employee = await _employees.GetByUuidAsync(request.EmployeeUuid, ct)
    ?? throw new NotFoundException(nameof(Employee), request.EmployeeUuid);

// Correct: validate a company chosen in the request
if (!_tenant.AllowedCompanyIds.Contains(company.Id))
    throw new NotFoundException(nameof(Company), request.CompanyUuid);   // 404, not 403
```

- **MT-I-01** Cross-tenant access returns **404 Not Found**, never 403 — the caller must not learn the record exists.
- **MT-I-02** Every foreign key in a command (department, designation, branch, manager, shift, leave type…) is loaded through the filtered context before use. Passing a raw id into a new entity without loading it is forbidden.
- **MT-I-03** `ProjectTo<T>()`, `AsNoTracking()` and raw `FromSql` queries are all subject to filters, **except** raw SQL. Raw SQL must include `tenant_id = {_tenant.TenantId}` and be reviewed.
- **MT-I-04** Bulk operations (`ExecuteUpdateAsync`, `ExecuteDeleteAsync`) are filtered by EF Core, but the interceptor does not run — they must not change `tenant_id`/`company_id`.

### 5.5 Row-Level Security (Phase 5, defence in depth)

```sql
ALTER TABLE employees ENABLE ROW LEVEL SECURITY;
CREATE POLICY tenant_isolation ON employees
  USING (tenant_id = current_setting('app.tenant_id', true)::int)
  WITH CHECK (tenant_id = current_setting('app.tenant_id', true)::int);
```

- A `TenantConnectionInterceptor` (DbConnectionInterceptor) runs `SELECT set_config('app.tenant_id', @tid, false)` when a connection opens.
- The application connects as role `workora_app` (subject to RLS). Migrations and platform jobs use `workora_platform` (`BYPASSRLS`).
- Connection pooling: the setting is re-applied on every `ConnectionOpened`, so pooled connections never keep another tenant's value.
- System and platform scopes (sign-in, seeders, jobs, SuperAdmin outside support mode) set `app.bypass_rls = on` instead of a tenant; an anonymous scope sets neither and sees no tenant rows. The policy is `bypass_rls = 'on' OR tenant_id = app.tenant_id`; on nullable `tenant_id` columns NULL rows are hidden from tenant sessions except system `roles`.
- RLS is opt-in (`Database:EnableRowLevelSecurity`) because policies do not bind the table owner. Staging/production: create the app role with `backend/scripts/rls/create_app_role.sql`, point `DefaultConnection` at it and `MigrationConnection` at the owner.

---

## 6. Identity, Users, Roles & Company Access

### 6.1 Users

- `users.email` is **unique across the platform** (ADR-MT-03). The same person in two tenants needs two email addresses.
- `users.tenant_id` NULL = platform user; non-null = tenant user.
- `users.user_type` (`Platform` | `Tenant`) is stored for readability and checked against `tenant_id`.
- `users.security_stamp` (int) increments on password change, role change, company-access change, tenant suspension → tokens with an older `sv` are rejected at refresh.

### 6.2 Roles

| Role | Scope | Created by | Editable by tenant |
|---|---|---|---|
| `SuperAdmin` | Platform | Seeder | No |
| `PlatformSupport` | Platform | Seeder | No |
| `PlatformBilling` | Platform | Seeder | No |
| `TenantAdmin` *(new)* | System role shared by all tenants | Seeder | No (can assign) |
| `HRAdmin` | System role | Seeder | No (can assign) |
| `FinanceManager` | System role | Seeder | No (can assign) |
| `Manager` | System role | Seeder | No (can assign) |
| `Employee` | System role | Seeder | No (can assign) |
| Custom roles | Tenant (`tenant_id` set) | TenantAdmin | Yes |

- `TenantAdmin` is the tenant owner: all tenant permissions + `tenant.manage`, `company.create`, `billing.view`. At least one active `TenantAdmin` per tenant is required (cannot remove the last one).
- Platform permissions (`superadmin.*`, `platform.*`) can **never** be granted to a tenant role. The role-permission command rejects them with `PERMISSION_NOT_ASSIGNABLE`.
- Role names are unique per `(tenant_id, name)`; custom roles cannot reuse a system role name.

### 6.3 Company access

`user_company_access (tenant_id, user_id, company_id, is_default)`:

- A tenant user must have **at least one** row; exactly one `is_default = true`.
- `TenantAdmin` gets access to every company automatically (new companies included).
- An `Employee` user gets access to the company of their employee record only.
- `AllowedCompanyIds` in `ITenantContext` = this table (cached at `t:{tid}:user:{uid}:companies`, evicted on change).

### 6.4 Login flow (summary)

1. `POST /auth/login {email, password}` — runs with no tenant context.
2. Load user with `IgnoreQueryFilters([Tenant])` by email.
3. If tenant user: load tenant; reject `Suspended`/`Cancelled` (except `TenantAdmin` on `Suspended`, who may log in to see billing).
4. Pick active company = default `UserCompanyAccess`.
5. Issue JWT (`sub`, `tid`, `cid`, `utype`, roles, permissions, `sv`) + rotating refresh token stamped with `tenant_id`.
6. Write `login_audit_logs` with `tenant_id`.

### 6.5 `/auth/me` contract additions

```json
{
  "user": { "uuid": "…", "fullName": "…", "email": "…", "userType": "tenant" },
  "tenant": { "uuid": "…", "name": "Acme Group", "code": "ACME", "status": "Active",
              "plan": "Professional", "seatLimit": 500, "activeSeats": 312,
              "modules": ["EMPLOYEE", "ATTENDANCE", "LEAVE_MGMT", "PAYROLL"] },
  "activeCompany": { "uuid": "…", "name": "Acme Industries Pvt Ltd", "code": "ACME-IND" },
  "companies": [ { "uuid": "…", "name": "…", "code": "…", "isDefault": true } ],
  "roles": ["HRAdmin"],
  "permissions": ["employee.view", "employee.manage"],
  "employee": { "uuid": "…", "employeeCode": "…", "departmentName": "…", "designationTitle": "…" },
  "supportMode": null
}
```

---

## 7. Platform (SuperAdmin) Access & Support Mode

| Mode | How | Data visible | Writes |
|---|---|---|---|
| Platform scope | Platform user, no header | Platform tables; tenant data only through `Features/SuperAdmin` handlers that call `IgnoreQueryFilters` explicitly (aggregates, tenant list) | Platform tables only |
| Support mode (read) | `X-Tenant-Id: <tenantUuid>` (+ optional `X-Company-Id`) with `superadmin.tenant.support` | Exactly what a `TenantAdmin` of that tenant sees | Rejected `403 SUPPORT_MODE_READ_ONLY` |
| Support mode (write) | Same header + `superadmin.tenant.write` + reason header `X-Support-Reason` | Same | Allowed; every write audited with `impersonated_by_user_id` and reason |

- **MT-P-01** Every support-mode request writes an `audit_logs` row (`action = SupportAccess`) once per session/tenant per 30 minutes, plus a row for every write.
- **MT-P-02** The tenant's `TenantAdmin` can see support access history at `GET /api/v1/tenant/support-access-log`.
- **MT-P-03** Support mode never grants access to employee bank details or document files unless the platform user also has `superadmin.tenant.sensitive`.

---

## 8. Subscriptions, Plans, Module Licensing & Seat Cap

### 8.1 Model

```mermaid
erDiagram
    SUBSCRIPTION_PLANS ||--o{ PLAN_MODULES : includes
    SUBSCRIPTION_PLANS ||--o{ TENANT_SUBSCRIPTIONS : "used by"
    TENANTS ||--o{ TENANT_SUBSCRIPTIONS : has
    TENANTS ||--o{ TENANT_MODULE_OVERRIDES : has
    TENANTS ||--o{ COMPANIES : owns
```

- `subscription_plans`: `name`, `code`, `price`, `billing_cycle`, `max_employees`, `max_companies`, `trial_days`, `is_public`.
- `plan_modules`: `(plan_id, module_code)`.
- `tenant_subscriptions`: `tenant_id`, `plan_id`, `status` (`Trial`, `Active`, `PastDue`, `Cancelled`, `Expired`), `start_date`, `end_date`, `grace_until`, `seat_limit` (copied from plan, may be raised), `company_limit`, `is_current`.
- `tenant_module_overrides`: `(tenant_id, module_code, is_enabled)` — add-ons and removals.

**Effective modules** = `plan_modules(current plan)` ∪ overrides(enabled) − overrides(disabled). Cached in `tenant:{uuid}`.

### 8.2 Module enforcement

- Module codes live in `Workora.Shared/Constants/Authorization/ModuleCodes.cs` (list in `TechnicalDocument.md` §6.2).
- Controllers declare `[RequiresModule(ModuleCodes.Payroll)]` at class level.
- `ModuleLicenseAuthorizationHandler` returns `403 MODULE_NOT_LICENSED` when the module is not in the effective set.
- Order of checks per request: authenticated → tenant resolved & status OK → module licensed → permission policy → handler.
- `/auth/me` returns the module list so the React (Next.js) sidebar hides unlicensed modules.

### 8.3 Seat cap

- Seat = active `Employee` (`employment_status` in `Active`, `Probation`, `NoticePeriod`) across **all companies of the tenant**.
- Checked in `CreateEmployeeCommandHandler`, `ReactivateEmployeeCommandHandler`, `ConvertCandidateToEmployeeCommandHandler` and bulk import (whole batch checked before insert).
- Uses `SELECT count(*) … FOR UPDATE` on the tenant subscription row inside the command transaction to avoid races.
- Failure: `422 PLAN_SEAT_CAP_EXCEEDED` with `{ seatLimit, activeSeats, requested }`.
- Company cap: `CreateCompanyCommand` checks `company_limit` → `422 PLAN_COMPANY_CAP_EXCEEDED`.

---

## 9. Tenant Lifecycle & Provisioning

### 9.1 States

```mermaid
stateDiagram-v2
    [*] --> Provisioning
    Provisioning --> Trial: provisioning succeeded
    Provisioning --> [*]: provisioning failed (rolled back)
    Trial --> Active: plan purchased
    Trial --> Expired: trial ended, no plan
    Active --> PastDue: renewal missed
    PastDue --> Active: payment recorded
    PastDue --> Suspended: grace period over
    Active --> Suspended: SuperAdmin suspend
    Suspended --> Active: SuperAdmin reactivate
    Expired --> Active: plan purchased
    Suspended --> Cancelled: cancellation
    Active --> Cancelled: cancellation
    Cancelled --> Purged: retention period (90 days) over
    Purged --> [*]
```

| Status | Login | Read | Write | Notes |
|---|---|---|---|---|
| Provisioning | No | No | No | Transient. |
| Trial | Yes | Yes | Yes | `trial_days` from plan. |
| Active | Yes | Yes | Yes | |
| PastDue | Yes | Yes | Yes until `grace_until`, then `402` | Banner shown. |
| Expired | TenantAdmin only | Yes | `402` | |
| Suspended | TenantAdmin only (billing page) | `403` | `403` | |
| Cancelled | No | No | No | Data export available to platform for 90 days. |
| Purged | — | — | — | Rows hard-deleted by `TenantPurgeJob`; audit row kept on platform. |

### 9.2 Provisioning (`RegisterOrganizationCommand`)

Single transaction (`TransactionBehavior`):

1. Create `Tenant` (`code` unique, `status = Provisioning`).
2. Create `TenantSubscription` (plan chosen, `Trial`).
3. Create first `Company` (legal name, PAN, state, currency `INR`, fiscal start month 4).
4. Seed tenant masters for that company from templates: current `FinancialYear`, default `LeaveType`s, `General` shift, weekly-off policy, national holidays of current year, default salary payheads.
5. Create the owner `User` (tenant user), assign `TenantAdmin`, add `UserCompanyAccess` (default).
6. Set tenant `status = Trial`.
7. After commit: raise `TenantProvisionedEvent` → send invitation email with set-password link (no password chosen by the platform).

Adding another company later: `POST /api/v1/companies` (TenantAdmin, `company.create`) runs steps 3–4 for the new company and grants every `TenantAdmin` access.

### 9.3 Offboarding

- Cancel → status `Cancelled`, `cancelled_at` recorded, all sessions revoked (`security_version++`).
- Export on demand: `GET /api/v1/tenant/export` (TenantAdmin) or `GET /api/v1/superadmin/organizations/{uuid}/export` → ZIP of CSVs (one per table) + `manifest.json`; secrets never exported; document files stay in storage.
- Purge at +90 days by the hourly lifecycle run (`Tenancy:AutoPurge`), or at once with `POST …/organizations/{uuid}/purge` (`confirmCode` = organization code). All tenant rows are deleted in one transaction; the tenant row stays as a platform record (`data_purged_at`, contact details removed) and cannot be reactivated.

---

## 10. Tenant-Aware Infrastructure

| Concern | Rule |
|---|---|
| **Cache keys** | `ICacheService` prefixes every key with `t:{tenantUuid}:` automatically when `ITenantContext.HasTenant`. Platform keys use `p:`. A tenant key can never be read without a tenant. |
| **File storage (Cloudinary / blob)** | Folder = `tenants/{tenantUuid}/companies/{companyUuid}/{module}/{yyyy}/{MM}/{fileUuid}.{ext}`. Downloads go through the API (`DocumentsController`) which checks the record through filters, then returns a short-lived signed URL. |
| **Background jobs** | Every job payload carries `TenantId` (and `CompanyId` when relevant). The job runner calls `ITenantContextSetter.Set(...)` before running the handler. Platform-wide jobs (e.g. nightly accrual) iterate tenants and run one scope per tenant — **never one query across tenants**. |
| **Domain events** | `IDomainEvent` gets `TenantId`; handlers run inside the same request scope, so context is already set. Out-of-process events (future bus) carry `TenantId` in headers. |
| **Logging (NLog)** | `UserContextMiddleware` pushes `TenantId`, `CompanyId`, `UserId`, `SupportMode` into `ScopeContext`; every log line carries them. |
| **Audit logs** | `audit_logs.tenant_id`, `company_id`, `impersonated_by_user_id` columns. As built: `tenant_id` (the record's tenant, else the context's), `company_id` (the record's company, else the active one) and `via_support` (the platform user is `user_id`); `login_audit_logs` carry the user's `tenant_id`. Every audit query adds `tenant_id = @tid` and is refused without a tenant, so an organization reads only its own trail and sign-ins; an unknown-email sign-in has no tenant and is visible to the platform only. |
| **Email** | From-name = company display name; reply-to = company HR email; templates may be overridden per tenant (`system_settings` with `tenant_id`). |
| **Rate limiting** | Partition key = `tenantUuid` for authenticated APIs (per-tenant fairness), IP for anonymous endpoints. |
| **Reports/exports** | Run inside tenant context. `ReportScopeResolver` limits every report to the active company, or to the caller's allowed companies with `allCompanies` (only when they have more than one), or to a manager's direct reports; payroll figures are refused in support mode without sensitive-data access. Excel files are built in memory and never stored. |
| **Field tracking** | Visits and locations carry the employee's `company_id` (same-tenant FK) and are written only for the signed-in employee; boards and lists use the active company and `field.manage` (everyone) or `field.view` (direct reports). |
| **Holidays** | The company is the active one, never sent by the client; a branch must belong to it (else a field error). Without `holidays.manage` a person sees company-wide holidays and their own branch's. Weekly days off are one `system_settings` value per company. |
| **Notifications** | Rows carry `tenant_id` (stamped on save) and are read only by their own user. Recipients are found inside the acting request's tenant: employees' sign-ins, or users whose roles grant a permission and who may use the company (`user_company_access`, none meaning every company). Nothing is sent outside Workora (no email, push or SMS yet). |
| **AI assistant** | Every lookup is an existing query sent as the caller after the same module and permission checks as its API call, so it runs inside the caller's tenant and company context. With Claude on, only the question, the earlier messages and those lookups' results are sent; nothing of another tenant and no embeddings. Without `Ai:Anthropic:ApiKey` nothing is sent. |
| **Biometric devices** | `biometric_devices.api_key` maps to `(tenant_id, company_id, branch_id)`; the push endpoint sets context from the device. |

---

## 11. Database Schema Changes

### 11.1 New tables

```sql
CREATE TABLE tenants (
  id            serial PRIMARY KEY,
  uuid          uuid NOT NULL UNIQUE,
  code          varchar(20) NOT NULL UNIQUE,     -- e.g. ACME
  name          varchar(200) NOT NULL,
  legal_name    varchar(200),
  primary_email varchar(256) NOT NULL,
  phone         varchar(20),
  country_code  char(2) NOT NULL DEFAULT 'IN',
  time_zone     varchar(64) NOT NULL DEFAULT 'Asia/Kolkata',
  status        varchar(20) NOT NULL,           -- TenantStatus
  suspended_reason text,
  is_active     boolean NOT NULL DEFAULT true,
  created_at timestamptz NOT NULL, created_by uuid, updated_at timestamptz, updated_by uuid,
  is_deleted boolean NOT NULL DEFAULT false, deleted_at timestamptz, deleted_by uuid
);

CREATE TABLE tenant_subscriptions (
  id serial PRIMARY KEY, uuid uuid NOT NULL UNIQUE,
  tenant_id int NOT NULL REFERENCES tenants(id),
  plan_id int NOT NULL REFERENCES subscription_plans(id),
  status varchar(20) NOT NULL,
  start_date date NOT NULL, end_date date, grace_until date,
  seat_limit int NOT NULL, company_limit int NOT NULL,
  is_current boolean NOT NULL,
  /* audit columns */
);
CREATE UNIQUE INDEX ux_tenant_subscriptions_current ON tenant_subscriptions(tenant_id) WHERE is_current;

CREATE TABLE plan_modules (plan_id int REFERENCES subscription_plans(id), module_code varchar(40), PRIMARY KEY (plan_id, module_code));
CREATE TABLE tenant_module_overrides (tenant_id int REFERENCES tenants(id), module_code varchar(40), is_enabled boolean NOT NULL, PRIMARY KEY (tenant_id, module_code));

CREATE TABLE user_company_access (
  tenant_id int NOT NULL REFERENCES tenants(id),
  user_id int NOT NULL REFERENCES users(id),
  company_id int NOT NULL REFERENCES companies(id),
  is_default boolean NOT NULL DEFAULT false,
  PRIMARY KEY (user_id, company_id)
);
CREATE UNIQUE INDEX ux_user_company_default ON user_company_access(user_id) WHERE is_default;
```

### 11.2 Columns added to existing tables

| Table | Add | Backfill from |
|---|---|---|
| `companies` | `tenant_id NOT NULL`, `pan`, `tan`, `pf_establishment_code`, `esic_code`, `pt_registration_no`, `gstin`, `state_code` | one new tenant per existing company |
| `users` | `tenant_id NULL`, `user_type`, `security_stamp` | employee → company → tenant; SuperAdmins stay NULL |
| `roles`, `role_permissions`, `user_roles` | `tenant_id NULL` | NULL for system roles |
| `employees` | `tenant_id`, `company_id` | department.company_id |
| every Company-scoped table in §3.1 | `tenant_id` (+ `company_id` if missing) | parent row |
| `system_settings` | `tenant_id NULL` (replaces `company_id`) | company → tenant. As built (2026-12-04): still `company_id`; the settings page writes typed per-company values whose defaults live in code; platform rows not built |
| `audit_logs`, `login_audit_logs` | `tenant_id NULL`, `company_id NULL`, `impersonated_by_user_id NULL` | user → tenant |
| `subscription_plans` | `code`, `max_companies`, `trial_days`, `is_public` | defaults |

### 11.3 Index rules

- **MT-DB-01** Every tenant table has an index whose **first column is `tenant_id`** (filters always include it).
- **MT-DB-02** Business-key uniques become tenant/company-scoped and partial on soft delete:

| Table | Old unique | New unique |
|---|---|---|
| `companies` | `code` | `(tenant_id, code) WHERE NOT is_deleted` |
| `employees` | `employee_code` | `(company_id, employee_code) WHERE NOT is_deleted` |
| `employees` | `email` | `(tenant_id, email) WHERE NOT is_deleted` |
| `departments` | `code` | `(company_id, code) WHERE NOT is_deleted` |
| `branches` | `code` | `(company_id, code) WHERE NOT is_deleted` |
| `designations` | `title` | `(tenant_id, title) WHERE NOT is_deleted` |
| `roles` | `name` | `(coalesce(tenant_id,0), name)` |
| `leave_types` | `code` | `(company_id, code)` |
| `payroll_runs` | `(year, month)` | `(company_id, year, month)` |
| `financial_years` | `name` | `(company_id, name)` |
| `users` | `email` | `email` (stays global) |

- **MT-DB-03** Foreign keys between two tenant tables should be composite where practical (`(tenant_id, department_id) → departments(tenant_id, id)`) so the database rejects cross-tenant links. Required for `employees`, `payroll_runs`, `leave_requests`; recommended elsewhere.

---

## 12. API Contract Changes

| Area | Endpoint | Change |
|---|---|---|
| Auth | `POST /api/v1/auth/login` | Response adds `tenant`, `activeCompany`, `companies`. Errors `TENANT_SUSPENDED`, `TENANT_CANCELLED`. |
| Auth | `POST /api/v1/auth/switch-company` *(new)* | Re-issues tokens for another allowed company. |
| Auth | `GET /api/v1/auth/me` | Contract in §6.5. |
| Tenant | `GET /api/v1/tenant` *(new)* | Current organization profile, plan, seats, modules. |
| Tenant | `PUT /api/v1/tenant` *(new)* | TenantAdmin updates organization profile. |
| Tenant | `GET /api/v1/tenant/support-access-log` *(new)* | MT-P-02. |
| Companies | `GET /api/v1/companies` | Returns companies **of the caller's tenant** (all for TenantAdmin, allowed ones otherwise). No `companyId` query param for tenant users. |
| Companies | `POST /api/v1/companies` *(new)* | Create additional legal entity (`company.create`, company cap). |
| Companies | `GET/PUT /api/v1/company` | Active company profile (unchanged route). |
| Users | `PUT /api/v1/users/{uuid}/company-access` *(new)* | Set allowed companies + default. |
| Platform | `GET/POST /api/v1/superadmin/organizations` | Organization = Tenant. Create runs provisioning (§9.2). |
| Platform | `GET /api/v1/superadmin/organizations/{uuid}` | Route parameter changes from `int id` to `Guid uuid`. |
| Platform | `PATCH …/organizations/{uuid}/suspend` · `/reactivate` · `/cancel` *(cancel new)* | Lifecycle. |
| Platform | `GET/PUT …/organizations/{uuid}/subscription` *(new)* | Change plan, seat/company limit, dates. |
| Platform | `GET/PUT …/organizations/{uuid}/modules` *(new)* | Module overrides. |
| Tenant | `GET /api/v1/tenant/export` *(new)* | ZIP of the organization's data (`tenant.manage`). |
| Platform | `GET …/organizations/{uuid}/export` *(new)* | Same export for platform staff. |
| Platform | `POST …/organizations/{uuid}/purge` *(new)* | Purge a cancelled organization now (`confirmCode`). |
| Platform | `GET /api/v1/superadmin/metrics` | Adds MRR, tenants by status, seats used vs sold. |
| All tenant APIs | — | Must **not** accept `tenantId`; any `companyId`/`companyUuid` parameter is validated against `AllowedCompanyIds`. |

Headers:

| Header | Who may send | Purpose |
|---|---|---|
| `Authorization: Bearer` | everyone | Identity + tenant claims |
| `X-Tenant-Id` | platform users only | Support mode tenant (Uuid) |
| `X-Company-Id` | platform users only (in support mode) | Company inside support tenant |
| `X-Support-Reason` | platform users writing in support mode | Mandatory justification text |

---

## 13. Error Codes

| Code | HTTP | When |
|---|---|---|
| `TENANT_NOT_FOUND` | 401 | `tid` claim points to no tenant. |
| `TENANT_SUSPENDED` | 403 | Tenant suspended. |
| `TENANT_CANCELLED` | 401 | Tenant cancelled. |
| `SUBSCRIPTION_EXPIRED` | 402 | Trial expired / grace over (writes). |
| `MODULE_NOT_LICENSED` | 403 | Module not in effective plan. |
| `PLAN_SEAT_CAP_EXCEEDED` | 422 | Active employees would exceed seat limit. |
| `PLAN_COMPANY_CAP_EXCEEDED` | 422 | Companies would exceed company limit. |
| `COMPANY_ACCESS_DENIED` | 403 | `cid` not allowed (token) — data lookups return 404 instead. |
| `SUPPORT_MODE_READ_ONLY` | 403 | Platform user writes without `superadmin.tenant.write`. |
| `TENANT_CONTEXT_MISSING` | 500 | Tenant entity saved with no tenant context (bug). |
| `CROSS_TENANT_WRITE` | 500 | Attempt to write another tenant's id (bug / attack) — security alert. |
| `PERMISSION_NOT_ASSIGNABLE` | 422 | Platform permission added to a tenant role. |
| `LAST_TENANT_ADMIN` | 409 | Removing the last TenantAdmin. |
| `SESSION_REVOKED` | 401 | Token `sv` is older than the user's security version (roles, access or password changed; tenant cancelled). Refresh or sign in again. |
| `SENSITIVE_DATA_RESTRICTED` | 403 | Support mode without `superadmin.tenant.sensitive` opens a document file or exports the tenant (other sensitive fields are masked instead). |

All are returned in the standard `ApiResponse<T>` envelope with `errorCode`.

---

## 14. Testing & Verification

### 14.1 Tenant isolation integration suite (`Workora.API.IntegrationTests/Tenancy`)

Seed **Tenant A** (2 companies) and **Tenant B** (1 company) with the same employee codes and department names.

| ID | Test | Expected |
|---|---|---|
| AC-MT-01 | Every `GET` list endpoint as Tenant A HR | No Tenant B rows. |
| AC-MT-02 | Every `GET /{uuid}` with a Tenant B uuid as Tenant A | 404. |
| AC-MT-03 | Every `PUT/PATCH/DELETE` with a Tenant B uuid | 404, row unchanged. |
| AC-MT-04 | `POST` with a foreign department/branch/designation uuid | 404/422, nothing inserted. |
| AC-MT-05 | Tenant user sends `X-Tenant-Id: B` | Header ignored, data still A, security log written. |
| AC-MT-06 | User with access to company A1 only | No A2 rows. |
| AC-MT-07 | Same `employee_code` in A and B | Both inserts succeed. |
| AC-MT-08 | SuperAdmin without header | Platform endpoints work; tenant endpoints return empty/`TENANT_CONTEXT_MISSING`-safe responses. |
| AC-MT-09 | SuperAdmin support mode read-only | GET works; POST → 403 `SUPPORT_MODE_READ_ONLY`. |
| AC-MT-10 | Suspended tenant | Login blocked for non-TenantAdmin; API 403. |
| AC-MT-11 | Seat cap | N+1th employee → 422. Concurrent creates never exceed cap. |
| AC-MT-12 | Unlicensed module endpoint | 403 `MODULE_NOT_LICENSED`. |
| AC-MT-13 | Cache key | Tenant A cached item not returned to B. |
| AC-MT-14 | Background job for tenant A | Writes only A rows. |

### 14.2 Architecture tests (`Workora.ArchitectureTests`)

1. Every class in `Workora.Domain.Entities` implements exactly one scope marker or is on the Platform allow-list (§3.1).
2. Every `ICompanyScoped` entity also implements `ITenantEntity`.
3. `IgnoreQueryFilters` is referenced only from `Features.SuperAdmin`, `Features.Platform`, `Persistence.Seeders`, and `Authentication/Login`.
4. No command/query DTO in `Workora.Application` has a property named `TenantId`.
5. No entity configuration calls the unnamed `HasQueryFilter(...)`.
6. Every tenant entity maps a `tenant_id` column, and the purge order (required foreign keys) has no cycle.
7. Every feature controller has `[RequiresModule]` (allow-list: Auth, SuperAdmin, Tenant, AuditLogs, SystemSettings).
8. No code builds a `t:` cache key by hand (tenant keys are scoped by `TenantAwareCacheService`).

Implemented with reflection and a source scan (no NetArchTest dependency). Rule 3 allows all of `Workora.Persistence` (repositories and services that own their filters).

### 14.3 Release gate

Any failing AC-MT test or a confirmed cross-tenant leak is a **Severity-1, release-blocking defect**.

---

## 15. Gap Analysis — Current Code vs Target

State of `backend/src` at commit `8494df4` (2026-12-03):

| # | Area | Today | Target | Gap |
|---|---|---|---|---|
| G-01 | Tenant entity | None. `Company` comment says "company/tenant". | `Tenant` above `Company`. | Add `Tenant`, `TenantSubscription`, `PlanModule`, `TenantModuleOverride`, `UserCompanyAccess`. |
| G-02 | Tenant key on rows | 17 of 53 entities have `CompanyId`; **none** have `TenantId`. `Employee` has no `CompanyId`. | All tenant rows carry `TenantId`; company rows carry `CompanyId`. | Add columns + backfill (§16). |
| G-03 | Users | `User` has no tenant/company link. | `TenantId`, `UserType`, `SecurityStamp`, `UserCompanyAccess`. | Add. |
| G-04 | Tenant resolution | `TenantResolutionService` walks user → employee → department/branch → company, then **matches company by email domain**; returns `-1` when not found. Called in only ~6 handlers. | `ITenantContext` from JWT claims, set by middleware, applied by global filters. | Replace. The email-domain match is a leak risk and is removed. |
| G-05 | JWT | Claims: `sub`, email, roles, permissions. | + `tid`, `cid`, `utype`, `sv`. | Extend `TokenService`. |
| G-06 | Query filters | Per-configuration `HasQueryFilter(x => !x.IsDeleted)` only. | Named filters `SoftDelete`, `Tenant`, `Company` by convention. | Rewrite `AppDbContext.OnModelCreating`; delete per-config filters. |
| G-07 | Save interceptor | `PublishDomainEventsInterceptor` only; audit fields set elsewhere. | `TenantStampingInterceptor` + `AuditableEntityInterceptor` + events. | Add. |
| G-08 | Roles | Global; unique by name; 5 system roles. | System roles + tenant custom roles; `TenantAdmin` + platform roles. | Add `TenantId` to roles/user_roles/role_permissions; seed new roles. |
| G-09 | Subscription | `SubscriptionPlan` exists (`MaxEmployees`) but nothing links a company/tenant to a plan. | `TenantSubscription`, modules, seat cap, status gate. | Add. |
| G-10 | Module licensing | Not enforced. | `[RequiresModule]` + handler. | Add. |
| G-11 | SuperAdmin context switch | Optional `companyId` query param honoured by `TenantResolutionService` for SuperAdmin. | `X-Tenant-Id` support mode, audited, read-only default. | Replace. |
| G-12 | Unique indexes | Global (`employee_code`, codes, role name). | Tenant/company scoped (§11.3). | New migration. |
| G-13 | Cache / storage / logs | No tenant prefix; no `TenantId` in NLog scope. | §10. | Add. |
| G-14 | `SystemSetting` | `CompanyId`. | `TenantId NULL` platform/tenant override. | Change. |
| G-15 | Tests | No tenancy tests. | §14. | Add. |
| G-16 | Ids in routes | `SuperAdminController` uses `{id:int}`. | `{uuid:guid}`. | Change (breaking for UI). |

---

## 16. Migration Plan

Each phase is one PR series; the app stays deployable after each.

| Phase | Scope | Key work | Exit criteria |
|---|---|---|---|
| **P0** | Documentation | This spec + updated FRD, Technical Document, Code Structure, Logic doc. | Docs merged. |
| **P1** | Schema foundation | Domain markers; `Tenant` & related entities; nullable `tenant_id`/`company_id` columns; **backfill migration**: one tenant per existing company (`code = company.code`), rows stamped via parent joins; then `NOT NULL`. | All rows have `tenant_id`; app unchanged functionally. |
| **P2** | Context & filters | `ITenantContext`, `TenantResolutionMiddleware`, JWT claims, named filters, `TenantStampingInterceptor`, remove `TenantResolutionService` and every manual `companyId` resolution in handlers. | AC-MT-01…07 green. |
| **P3** | Identity | `TenantAdmin` & platform roles; tenant custom roles; `UserCompanyAccess`; `/auth/switch-company`; `/auth/me` contract; tenant-scoped unique indexes. | AC-MT-08 green; UI company switcher works. |
| **P4** | Commercial | `TenantSubscription`, plan modules, module gate, seat & company caps, lifecycle states, provisioning command, support mode. | AC-MT-09…12 green. |
| **P5** | Hardening | Cache/storage/job/log tenant awareness, composite FKs, PostgreSQL RLS, architecture tests, tenant export & purge jobs. | AC-MT-13…14 + architecture tests green; RLS enabled in staging. |

Backfill SQL sketch (P1):

```sql
INSERT INTO tenants (uuid, code, name, primary_email, status, created_at)
SELECT gen_random_uuid(), code, name, coalesce(email, 'admin@' || lower(code) || '.local'), 'Active', now()
FROM companies;

UPDATE companies c SET tenant_id = t.id FROM tenants t WHERE t.code = c.code;
UPDATE employees e SET company_id = d.company_id, tenant_id = c.tenant_id
  FROM departments d JOIN companies c ON c.id = d.company_id WHERE d.id = e.department_id;
UPDATE leave_requests x SET tenant_id = e.tenant_id, company_id = e.company_id
  FROM employees e WHERE e.id = x.employee_id;
-- … repeat per table in §3.1 …
UPDATE users u SET tenant_id = e.tenant_id, user_type = 'Tenant' FROM employees e WHERE e.id = u.employee_id;
```

Users that cannot be linked to an employee are listed in a report and fixed by hand before `NOT NULL` is applied — **no email-domain guessing**.

---

## 17. Developer Rules (Checklist)

Copy into every PR that touches data access:

- [ ] New entity classified in §3.1 and implements the right marker(s).
- [ ] No `TenantId` in any request DTO, query string or route.
- [ ] Any `CompanyId`/`CompanyUuid` input checked against `ITenantContext.AllowedCompanyIds`.
- [ ] Every referenced entity loaded through the filtered `DbContext` (no raw ids copied in).
- [ ] Not-found and cross-tenant both return **404**.
- [ ] No `IgnoreQueryFilters` outside allowed folders.
- [ ] Raw SQL includes `tenant_id` predicate.
- [ ] Unique indexes include `tenant_id` or `company_id`.
- [ ] Cache keys go through `ICacheService` (auto prefix); file paths through `IFileStorageService` (tenant folder).
- [ ] Background job payload carries `TenantId`.
- [ ] Controller has `[RequiresModule(...)]`.
- [ ] Isolation test added for any new list/get/update endpoint.

---

## 18. Implementation Status

### P1 + P2 — done (2026-12-03, migration `AddMultiTenancy`)

| Area | What is in the code |
|---|---|
| Domain | `Tenant` aggregate + `TenantStatus`; `ITenantEntity` / `ITenantOptional` / `ICompanyScoped`; tenant base classes with a guarded `AssignTenant`; `Employee.CompanyId`; `Role.IsPlatformRole` |
| Context | `ITenantContext` / `ITenantContextSetter` (scoped `TenantContext`): tenant, platform, support and system scopes; empty scope fails closed |
| Tokens | `utype`, `tid`, `cid` claims; login and refresh re-check tenant status; refresh accepts an optional `companyUuid` to switch company |
| API | `TenantResolutionMiddleware` after authentication; support mode via `X-Tenant-Id` + `X-Support-Reason` (read-only unless `superadmin.tenant.write`); `errorCode` on `ApiResponse` |
| Reads | Named query filters `SoftDelete`, `Tenant`, `Company` applied by convention to every entity; index on every `tenant_id` |
| Writes | `TenantStampingInterceptor`: stamps `TenantId`, blocks cross-tenant writes, foreign companies and writes in read-only support mode |
| Data | Backfill: one tenant per existing company; `tenant_id` filled from `company_id` / `employee_id` / `user_id` and foreign keys; single-tenant fallback |
| Platform | Register organization creates tenant + first company (Trial); suspend/reactivate change the tenant status and clear its cache |

### P3 — done (2026-12-03, migration `AddCompanyAccessAndTenantScopedIndexes`)

| Area | What is in the code |
|---|---|
| Roles | Seeded `TenantAdmin` (system role, every tenant permission) and platform roles `PlatformSupport`, `PlatformBilling`; new permissions `tenant.manage`, `company.create`, `billing.view` |
| Role rules | Tenant custom roles; names unique per `(tenant_id, name)` (`NULLS NOT DISTINCT`) and never a system role name; system roles read-only for tenants (`ROLE_NOT_EDITABLE`); platform permissions only on platform roles (`PERMISSION_NOT_ASSIGNABLE`); platform roles never given to tenant users (`ROLE_NOT_ASSIGNABLE`); last active TenantAdmin protected (`LAST_TENANT_ADMIN`) |
| Company access | `user_company_access` table; TenantAdmin = every active company; others = their grants (or their employee's company); `AllowedCompanyIds` and the login company come from it (cached `p:user-access:{uuid}`) |
| Endpoints | `POST /auth/switch-company`; `GET`/`PUT /users/{id}/company-access`; `/auth/me` adds `userType`, `tenant`, `activeCompany`, `companies`, `supportMode` |
| Indexes | `companies (tenant_id, code)`, `helpdesk_tickets (company_id, ticket_number)`, `roles (tenant_id, name)` |
| Login | Permissions come from the user's own role rows (names are per tenant); no role guessing from the email address; `employees.view` no longer granted to everyone |
| Backfill | Existing tenant users get their employee's company, or every tenant company if they have no employee record |

### P4 — done (2026-12-03, migration `AddSubscriptionsAndModuleLicensing`)

| Area | What is in the code |
|---|---|
| Plans | `subscription_plans` gains `code` (unique), `max_companies`, `trial_days`, `is_public`; `plan_modules (plan_id, module_code)`. Seeded STARTER (1 company), GROWTH (3), ENTERPRISE (10, all modules); core modules are always included. Plan CRUD accepts modules and limits; a plan used by a current subscription cannot be deleted; changing modules clears the cache of every tenant on the plan |
| Subscriptions | `tenant_subscriptions` (one `is_current` row per tenant, filtered unique index; old rows kept as history) with status, dates, `grace_until`, `seat_limit`, `company_limit`; `tenant_module_overrides` (add-ons / removals) |
| Modules | `ModuleCodes` (Workora.Shared); effective modules cached in the tenant snapshot; `[RequiresModule]` on every tenant controller → `403 MODULE_NOT_LICENSED`; platform scope is not module-gated; `/auth/me` returns `modules` and a `subscription` summary (plan, status, end, grace, limits, `isReadOnly`) |
| Caps | `IPlanLimitService` locks the current subscription row (`FOR UPDATE`) inside the command transaction; seat cap on create / reactivate / bulk import → `422 PLAN_SEAT_CAP_EXCEEDED` with `{ seatLimit, activeSeats, requested }`; company cap on `POST /companies` → `422 PLAN_COMPANY_CAP_EXCEEDED`. `TransactionBehavior` commits or rolls back a transaction a handler opened |
| Lifecycle | Hourly `TenantLifecycleHostedService` (and `POST /superadmin/lifecycle/run?today=`): trial over → Expired; paid period over → PastDue (7 grace days); grace over → Suspended. Expired or grace-over tenants are read-only (`402 SUBSCRIPTION_EXPIRED` on writes). A suspended tenant's TenantAdmin can sign in and read `GET /tenant` only |
| Provisioning | `POST /superadmin/organizations` creates tenant → trial subscription (chosen or STARTER plan) → first company (INR, April fiscal year by default) → masters (current financial year, General shift, CL/SL/EL/LOP leave types, national holidays) → owner user with TenantAdmin and default company → Trial; the owner gets a 7-day set-password invitation (no password chosen by the platform). One transaction |
| Tenant API | `GET /tenant` (profile, plan, seats and companies used, modules; `billing.view`), `PUT /tenant` (`tenant.manage`), `GET /tenant/support-access-log` (`tenant.manage`), `POST /companies` (`company.create`, seeds masters, creator gets access) |
| Platform API | By tenant uuid: `GET /superadmin/organizations/{uuid}`, `GET`/`PUT …/subscription`, `GET`/`PUT …/modules`, `PATCH …/suspend` · `/reactivate` · `/cancel`. Cancel ends every session of the tenant |
| Support audit | Every support-mode request writes `audit_logs` in the tenant: `SupportAccess` once per platform user and tenant per 30 minutes, `SupportWrite` for every write request |
| Security stamp | `users.security_version` → claim `sv`; checked on every request (`401 SESSION_REVOKED`, the client refreshes). Raised by role assignment, role permission changes (all holders), company access changes, password change/reset, deactivation and tenant cancellation; the user-access cache is cleared on save |
| Backfill | Existing plans get codes from their names; existing tenants get a current subscription on a non-public LEGACY plan with every module and high limits (Trial tenants keep a 30-day trial), so nothing they use is taken away |

### P5 — done (2026-12-03, migration `AddTenantHardening`)

| Area | What is in the code |
|---|---|
| Cache (§10) | `ICacheService` is the scoped `TenantAwareCacheService`: `p:` keys are platform keys; every other key is stored as `t:{tenantUuid}:{key}` and throws without a tenant. Memory and Redis stores are unchanged underneath |
| Storage (§10) | `IFileStorageService.UploadAsync(stream, fileName, module)` writes to `{root}/tenants/{tenantUuid}/companies/{companyUuid or shared}/{module}/{yyyy}/{MM}/{uuid}`; platform uploads go to `{root}/platform/…`. The original file name is never part of the path |
| Logging (§10) | Every log line of a signed-in request carries `TenantId` (tenant code), `CompanyId` and `SupportMode` (`nlog.config` layout `tenant: … company: … support: …`) |
| Rate limiting (§10) | Runs after authentication. Partition: `t:{tenantUuid}` for tenant users (`RateLimiting:TenantPermitPerMinute`, 1000), `u:{userId}` for platform users (300), `ip:{address}` for anonymous calls (100). Sign-in (`LoginPolicy`) is now per IP (`RateLimiting:LoginPermitPerMinute`, 5) — it used to be one bucket shared by every user |
| Sensitive data (MT-P-03) | Permission `superadmin.tenant.sensitive`. In support mode without it, `[SensitiveData]` response fields are masked by `SensitiveDataMaskingBehavior` (bank account numbers → last four digits, document links → empty), `GET /documents/{id}/download` and `GET /tenant/export` return `403 SENSITIVE_DATA_RESTRICTED` |
| Export (§9.3) | `GET /tenant/export` (`tenant.manage`) and `GET /superadmin/organizations/{uuid}/export`: ZIP with one CSV per table holding the tenant's rows + `manifest.json`. Password hashes, refresh tokens and reset tokens are never exported; document files stay in storage (their links are in `documents.csv`). Generated on demand from the EF model, so new tables are included automatically |
| Purge (§9.3) | Cancel records `tenants.cancelled_at`. The hourly lifecycle run purges tenants cancelled ≥ 90 days ago (`Tenancy:AutoPurge`, default on); `POST /superadmin/organizations/{uuid}/purge` with `{ "confirmCode": "<org code>" }` purges a cancelled tenant at once. One transaction: optional references cleared, rows deleted dependents first (order from the EF model), tenant row kept as a platform record with `data_purged_at` and no contact details; a purged tenant cannot be reactivated |
| Composite FKs (MT-DB-03) | `(tenant_id, x_id) → x (tenant_id, id)` for employees (company, department, designation, branch, manager), departments (company), payroll_runs (company), payslips (run, employee), leave_requests (employee, leave type) |
| RLS (§5.5) | Policy `tenant_isolation` on every table with `tenant_id`. Opt-in with `Database:EnableRowLevelSecurity`: `TenantConnectionInterceptor` sets `app.tenant_id` / `app.bypass_rls` on every connection open. Production setup: `backend/scripts/rls/create_app_role.sql` + `ConnectionStrings:MigrationConnection` for the owner |
| Architecture tests (§14.2) | New project `tests/Workora.ArchitectureTests` (reflection + source scan, no extra packages): scope marker on every entity, company-scoped ⇒ tenant entity, `tenant_id` column on every tenant table, purge order has no cycle, no request with `TenantId`, every feature controller has `[RequiresModule]`, `IgnoreQueryFilters` only in Persistence / SuperAdmin / Platform, no unnamed `HasQueryFilter`, no hand-built `t:` cache keys |
| Cleanup | `ITenantResolutionService` removed; the 27 list/dashboard handlers call `ITenantContext.ResolveCompanyId(requested)`. Invitation and reset links use `App:FrontendBaseUrl` (`IAppLinkBuilder`) |
| Verified | Unit 42/42, architecture 10/10; smoke on a throwaway database, as table owner and again as a non-owner role with RLS on: P5 41/41 (+7 direct RLS checks), P4 50/50, P2 22/23 and P3 30/32 (same known results as P4) |

### Not done yet (differs from the target above)

| Item | Now | Target phase |
|---|---|---|
| Route ids | Users and the legacy organization routes still take `int` ids; new organization routes take the tenant uuid | Before the Next.js app goes live |
| Child tables | Carry `tenant_id` only, no denormalized `company_id` | When a module needs company-level filtering on child rows |
| Plan masters | The usual payheads are seeded for each new company (2026-12-04); a new company's weekly days off start as Sunday (see Holidays) | — |
| Billing | No payment gateway or invoices: the platform records payments by setting the subscription (`PUT …/subscription`). `superadmin/metrics` has no MRR / seats-sold yet | Later |
| Export files | The export lists document links; it does not copy the files from storage. Export is on demand (no scheduled export at cancellation) | Later |
| Signed download URLs | `GET /documents/{id}/download` returns the stored link; no short-lived signed URL yet | With the storage upload flow |
| RLS coverage | Join tables without `tenant_id` (`user_roles`, `role_permissions`) are protected by the EF filters only. RLS is off unless `Database:EnableRowLevelSecurity` is set and the app connects as a non-owner role | Enable in staging, then production |
| SuperAdmin permissions | Sign-in gives SuperAdmin every permission regardless of its role rows, so `superadmin.tenant.sensitive` / `.write` restrict only other platform roles | Review |
| HRAdmin authorization bypass | HRAdmin/CompanyAdmin still pass every non-platform, non-owner permission check | Review |
| Integration test suite | AC-MT tests are run as scripted smoke tests, not yet as `Workora.API.IntegrationTests/Tenancy` | Next |
