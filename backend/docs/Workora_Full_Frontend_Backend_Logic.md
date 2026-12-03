# Workora — Complete Frontend & Backend Logic Flow

## 360° Human Resource Management & Payroll Platform — Multi-Tenant SaaS

---

## Document Control

| Field | Value |
|---|---|
| **Document** | Complete Frontend & Backend Logic Flow |
| **Version** | 2.0 (Multi-Tenant Aligned) |
| **Last Updated** | 2026-12-03 |
| **Status** | Approved baseline — backend tenancy implementation pending (see spec §15 Gap Analysis) |
| **Frontend** | Next.js 15 + React 19 + TypeScript (target; replaces the Angular 19 app in `frontend/workora-ui`) |
| **Backend** | .NET 10, Clean Architecture, CQRS (MediatR), EF Core 10, PostgreSQL, Redis |
| **Related** | `Workora_FRD.md`, `TechnicalDocument.md`, `CodeStructure.md` |

### Authority

Tenancy rules in this document (tenant/company hierarchy, JWT claims, `ITenantContext`, query filters, support mode, subscription gating, error codes) are a **summary** of the canonical [`MultiTenancy_Architecture.md`](./MultiTenancy_Architecture.md). If this document and the spec disagree, **the spec wins** and this document is a defect.

### Revision History

| Version | Date | Description |
|---|---|---|
| 1.0 | 2026-08-26 | Initial end-to-end logic flows for 3 user tiers and all modules. |
| 2.0 | 2026-12-03 | Multi-tenant alignment: Organization (Tenant) → Company hierarchy; platform vs tenant users; new tenant provisioning, add-company, company-switcher, module/subscription gating and suspension flows; login with `tid`/`cid`/`utype`/`sv` claims and new `/auth/me`; tenant/company scoping step added to every module flow; support mode replaces impersonation. |

### Conventions used in flows

- **"Tenant scoping"** blocks list exactly what the backend does to keep the request inside the caller's tenant and company. They apply on top of the generic pipeline in §1.4.
- Uuids are the only identifiers that leave the API. Internal `int` ids never appear in URLs, tokens or screens.
- Every request to a record of another tenant (or a company the user cannot access) returns **404 Not Found**, never 403.

---

## Table of Contents

1. [System Overview & User Types](#1-system-overview--user-types)
2. [Tenant Lifecycle Flows (Organization, Company, Subscription)](#2-tenant-lifecycle-flows-organization-company-subscription)
3. [Login & Authentication Flow](#3-login--authentication-flow)
4. [Dashboard Logic by User Type](#4-dashboard-logic-by-user-type)
5. [Organization Module Logic](#5-organization-module-logic)
6. [Employee Management Module Logic](#6-employee-management-module-logic)
7. [Attendance Module Logic](#7-attendance-module-logic)
8. [Leave Management Module Logic](#8-leave-management-module-logic)
9. [Payroll Module Logic](#9-payroll-module-logic)
10. [Expense Management Module Logic](#10-expense-management-module-logic)
11. [Loan Management Module Logic](#11-loan-management-module-logic)
12. [Asset Management Module Logic](#12-asset-management-module-logic)
13. [Performance Management Module Logic](#13-performance-management-module-logic)
14. [Task Management Module Logic](#14-task-management-module-logic)
15. [Helpdesk Module Logic](#15-helpdesk-module-logic)
16. [Document Management Module Logic](#16-document-management-module-logic)
17. [Compliance Module Logic](#17-compliance-module-logic)
18. [Reporting Module Logic](#18-reporting-module-logic)
19. [Cross-Cutting Workflows](#19-cross-cutting-workflows)
20. [Key Implementation Notes](#key-implementation-notes)

---

## 1. System Overview & User Types

### 1.1 Platform, Organization (Tenant) and Company

Workora is one platform serving many customer **Organizations** (in code: `Tenant`). Each organization holds one subscription and owns **one or more Companies** (legal entities with their own PAN, TAN, PF establishment code, ESIC code, PT registration, fiscal year and payroll).

```
┌─────────────────────────────────────────────────────────────────┐
│                     WORKORA PLATFORM                            │
│   Platform users: SuperAdmin · PlatformSupport · PlatformBilling│
│   (users.tenant_id = NULL)                                      │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  ┌───────────────────────────────────────────────────────────┐ │
│  │  ORGANIZATION (TENANT): Acme Group                        │ │
│  │  Subscription: Professional · 500 seats · 3 companies     │ │
│  │  Licensed modules: EMPLOYEE, ATTENDANCE, LEAVE, PAYROLL…  │ │
│  │                                                           │ │
│  │  ┌─────────────────────────┐  ┌─────────────────────────┐ │ │
│  │  │ COMPANY: Acme Industries│  │ COMPANY: Acme Logistics │ │ │
│  │  │ Pvt Ltd (PF/ESIC/PAN A) │  │ LLP (PF/ESIC/PAN B)     │ │ │
│  │  │  └ Branches             │  │  └ Branches             │ │ │
│  │  │    └ Departments        │  │    └ Departments        │ │ │
│  │  │      └ Employees        │  │      └ Employees        │ │ │
│  │  └─────────────────────────┘  └─────────────────────────┘ │ │
│  │  Tenant users: TenantAdmin · HRAdmin · FinanceManager ·   │ │
│  │  Manager · Employee · custom roles                        │ │
│  │  Each user may access one or more companies of the tenant │ │
│  └───────────────────────────────────────────────────────────┘ │
│                                                                 │
│  ┌───────────────────────────────────────────────────────────┐ │
│  │  ORGANIZATION (TENANT): Beta Textiles  … fully isolated … │ │
│  └───────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────────┘
```

Hierarchy rules (spec §2):

- Every organization has at least one company; the first is created during provisioning.
- A company belongs to one organization for its whole life.
- An employee belongs to exactly one company. Moving a person between two companies of the same organization is **exit + rehire** (new employee record, new code, new statutory joining, linked by `PreviousEmployeeId`).
- A user belongs to at most one organization; platform users belong to none. Email is unique platform-wide.
- Subscription, seat limit and licensed modules are held at organization level and shared by all its companies.

### 1.2 Three Operating Tiers

| Tier | Who | Scope | Landing route |
|---|---|---|---|
| **Level 1 — Platform** | SuperAdmin, PlatformSupport, PlatformBilling | Platform tables; tenant data only through platform handlers or **support mode** | `/platform/dashboard` |
| **Level 2 — Organization / Company administration** | TenantAdmin, HRAdmin, FinanceManager, Manager, custom roles | Their organization; company-scoped data limited to companies in their `UserCompanyAccess` | `/app/dashboard` |
| **Level 3 — Employee Self-Service (ESS)** | Employee | Own records in their own company (`/me` endpoints) | `/employee/home` |

### 1.3 User Role Hierarchy & Permissions Mapping

| Role | Type | Can View | Can Create/Edit | Can Approve | Notes |
|---|---|---|---|---|---|
| **SuperAdmin** | Platform | All organizations (list, metrics), plans, platform users | Organizations, plans, module overrides, subscriptions | N/A | Tenant data only via support mode |
| **PlatformSupport** | Platform | Organization list; tenant data in support mode (read-only) | — | N/A | Needs `superadmin.tenant.support` |
| **PlatformBilling** | Platform | Subscriptions, MRR, invoices | Subscription status, dates, seat limits | N/A | |
| **TenantAdmin** *(new)* | Tenant (system role) | Whole organization, every company | Organization profile, companies, users, company access, custom roles | All workflows | At least one active per organization; gets access to every company automatically |
| **HRAdmin** | Tenant (system role) | Employees, attendance, leave of allowed companies | Employees, policies, holidays | Leave, attendance | |
| **FinanceManager** | Tenant (system role) | Payroll, expenses, loans of allowed companies | Payheads, salary structures | Payroll, expenses, loans | |
| **Manager** | Tenant (system role) | Team members only | Team tasks | Team leave, attendance | |
| **Employee** | Tenant (system role) | Self data only | Self leave, expenses, claims | N/A | Access limited to own company |
| **Custom role** | Tenant (`tenant_id` set) | As configured by TenantAdmin | As configured | As configured | Cannot hold `superadmin.*` / `platform.*` permissions (`PERMISSION_NOT_ASSIGNABLE`) |

### 1.4 Generic Request Pipeline (applies to every flow below)

```mermaid
sequenceDiagram
    autonumber
    participant UI as Next.js App
    participant INT as HTTP Interceptor
    participant API as ASP.NET Core
    participant MW as TenantResolutionMiddleware
    participant AZ as Authorization (module + permission)
    participant H as MediatR Handler
    participant EF as AppDbContext (named filters)
    participant DB as PostgreSQL

    UI->>INT: request
    INT->>API: Bearer JWT (+ X-Tenant-Id / X-Company-Id / X-Support-Reason in SuperAdmin support mode only)
    API->>MW: authenticated ClaimsPrincipal
    MW->>MW: resolve tid/cid → ITenantContext (Redis tenant:{uuid}), status gate
    MW->>AZ: continue
    AZ->>AZ: [RequiresModule] licensed? permission policy?
    AZ->>H: dispatch command/query
    H->>EF: query by Uuid
    EF->>DB: WHERE is_deleted = false AND tenant_id = @tid AND company_id = ANY(@allowed)
    DB-->>EF: rows of this tenant only
    H->>EF: SaveChanges (TenantStampingInterceptor stamps tenant_id/company_id)
    H-->>UI: ApiResponse<T>
```

Order of checks: authenticated → tenant resolved and status allows the request → module licensed → permission policy → handler. Handlers read `ITenantContext`; they never compute the tenant themselves and never accept `tenantId` from input.

---

## 2. Tenant Lifecycle Flows (Organization, Company, Subscription)

### 2.1 Tenant Onboarding & Provisioning Flow

```
┌─────────────────────────────────────────────────────────────────┐
│          NEW ORGANIZATION (TENANT) PROVISIONING                 │
├─────────────────────────────────────────────────────────────────┤
│  FRONTEND: SuperAdmin → Organizations → [+ New Organization]    │
│                                                                 │
│  ┌──────────────────────────────────────────────┐              │
│  │ Organization                                 │              │
│  │  - Name: Acme Group      Code: ACME          │              │
│  │  - Primary email, phone, country, time zone  │              │
│  │ Subscription                                 │              │
│  │  - Plan: Professional (trial 14 days)        │              │
│  │  - Seat limit: 500   Company limit: 3        │              │
│  │ First Company (legal entity)                 │              │
│  │  - Legal name, PAN, TAN, state, GSTIN        │              │
│  │  - Fiscal start month: April, currency INR   │              │
│  │ Owner (TenantAdmin)                          │              │
│  │  - First name, last name, email              │              │
│  │ [CREATE ORGANIZATION]                        │              │
│  └──────────────────────────────────────────────┘              │
└─────────────────────────────────────────────────────────────────┘
```

```mermaid
sequenceDiagram
    autonumber
    participant SA as SuperAdmin UI
    participant API as POST /api/v1/superadmin/organizations
    participant H as RegisterOrganizationCommandHandler
    participant DB as PostgreSQL (one transaction)
    participant EV as TenantProvisionedEvent handler
    participant Mail as Email Service
    participant Owner as Owner (TenantAdmin)

    SA->>API: organization + plan + first company + owner
    API->>API: policy superadmin.access, platform scope (no X-Tenant-Id)
    API->>H: RegisterOrganizationCommand
    H->>DB: 1. INSERT tenants (code unique, status = Provisioning)
    H->>DB: 2. INSERT tenant_subscriptions (plan, Trial, seat/company limit, is_current)
    H->>DB: 3. INSERT companies (tenant_id, PAN, TAN, state, fiscal month 4, INR)
    H->>DB: 4. Seed masters for the company: FinancialYear, default LeaveTypes, General shift, weekly-off, national holidays, default payheads
    H->>DB: 5. INSERT users (tenant_id, user_type = Tenant), user_roles (TenantAdmin), user_company_access (is_default)
    H->>DB: 6. UPDATE tenants SET status = Trial
    DB-->>H: COMMIT (any failure → full ROLLBACK, nothing left behind)
    H-->>SA: 201 { organizationUuid, status: "Trial" }
    H->>EV: after commit: TenantProvisionedEvent
    EV->>Mail: invitation email with one-time set-password link
    Mail-->>Owner: "Welcome to Workora — set your password"
    Owner->>API: POST /api/v1/auth/reset-password (token, new password)
    Owner->>API: POST /api/v1/auth/login → JWT with tid, cid
    API-->>Owner: redirect /app/setup (company profile wizard) → /app/dashboard
```

**Business rules:**
- The platform never chooses the owner's password; only the invitation link is sent.
- Provisioning is all-or-nothing (`TransactionBehavior`). A failed run leaves no tenant, company or user rows.
- Duplicate organization code → `409`; owner email already used anywhere on the platform → `409` (email is globally unique).
- Platform UI routes use the organization **Uuid** (`/platform/organizations/{uuid}`), never the int id.

### 2.2 Add Company Flow (additional legal entity)

```mermaid
sequenceDiagram
    autonumber
    participant TA as TenantAdmin UI (Organization → Companies)
    participant API as POST /api/v1/companies
    participant MW as TenantResolutionMiddleware
    participant H as CreateCompanyCommandHandler
    participant DB as PostgreSQL

    TA->>API: legal name, PAN, TAN, PF code, ESIC code, PT reg., GSTIN, state
    API->>MW: tid from token → ITenantContext
    MW->>H: permission company.create
    H->>DB: SELECT tenant_subscriptions WHERE is_current FOR UPDATE
    H->>DB: count companies of tenant
    alt count >= company_limit
        H-->>TA: 422 PLAN_COMPANY_CAP_EXCEEDED { companyLimit, activeCompanies }
    else within limit
        H->>DB: INSERT companies (tenant_id stamped, code unique per tenant)
        H->>DB: seed company masters (as provisioning step 4)
        H->>DB: INSERT user_company_access for every TenantAdmin
        H-->>TA: 201 { companyUuid }
        TA->>TA: refresh company list + company switcher
    end
```

- The request body never carries `tenantId`; the interceptor stamps it from the token.
- Other users get access to the new company only when a TenantAdmin grants it (`PUT /api/v1/users/{uuid}/company-access`). This bumps the user's security stamp so their next refresh picks up the new list.

### 2.3 Company Switcher Flow

```
┌─────────────────────────────────────────────────────────────────┐
│ TOPBAR:  Acme Group ▸ [Acme Industries Pvt Ltd ▾]   HR Admin    │
│          ┌───────────────────────────────┐                      │
│          │ ✓ Acme Industries Pvt Ltd     │                      │
│          │   Acme Logistics LLP          │                      │
│          └───────────────────────────────┘                      │
└─────────────────────────────────────────────────────────────────┘
```

```mermaid
sequenceDiagram
    autonumber
    participant UI as Next.js (CompanySwitcher component)
    participant API as POST /api/v1/auth/switch-company
    participant H as SwitchCompanyCommandHandler
    participant DB as PostgreSQL
    participant ST as Zustand stores / SWR cache

    UI->>API: { companyUuid }
    API->>H: tid, sub from current token
    H->>DB: user_company_access WHERE user = sub AND company = companyUuid
    alt not allowed
        H-->>UI: 404 (company not visible to this user)
    else allowed
        H->>DB: revoke current refresh token, issue new pair (cid = new company)
        H-->>UI: { accessToken, refreshToken, activeCompany }
        UI->>ST: replace tokens; clear all module stores and HTTP cache
        UI->>API: GET /api/v1/auth/me
        UI->>UI: reload sidebar (modules/permissions), navigate to /app/dashboard
    end
```

- Tenant users switch company **only** by re-issued token; `X-Company-Id` sent by a tenant user is ignored and logged.
- Open forms with unsaved changes trigger a confirm dialog before switching.
- The switch is recorded in `audit_logs` (`action = CompanySwitched`).

### 2.4 Subscription & Module Gating Flow

```mermaid
sequenceDiagram
    autonumber
    participant UI as Next.js App
    participant ME as GET /api/v1/auth/me
    participant API as Module endpoint e.g. /api/v1/assets
    participant MW as TenantResolutionMiddleware
    participant AZ as ModuleLicenseAuthorizationHandler

    UI->>ME: after login / company switch
    ME-->>UI: tenant { status, plan, seatLimit, activeSeats, modules[] }
    UI->>UI: sidebar hides modules not in modules[]; `<RequireModule>` layout guard blocks deep links
    UI->>API: request (e.g. bookmarked /app/assets)
    API->>MW: status gate
    alt status PastDue and grace over / Expired, write request
        MW-->>UI: 402 SUBSCRIPTION_EXPIRED
        UI->>UI: red banner "Subscription expired — contact your administrator" (TenantAdmin sees [Renew])
    else status OK
        MW->>AZ: [RequiresModule(ASSETS)]
        alt not licensed
            AZ-->>UI: 403 MODULE_NOT_LICENSED
            UI->>UI: "This module is not in your plan" page (TenantAdmin sees [Upgrade plan])
        else licensed
            AZ-->>UI: normal processing
        end
    end
```

**Seat-cap UX (`422 PLAN_SEAT_CAP_EXCEEDED`):**
- Add Employee, Reactivate Employee, Convert Candidate and Bulk Import show the seat counter `312 / 500 seats used` from `/auth/me`.
- On `422` the form stays filled and a dialog shows `{ seatLimit, activeSeats, requested }` with "Ask your TenantAdmin to raise the seat limit".
- Bulk import checks the **whole batch** before inserting; nothing is imported if the batch exceeds the remaining seats.

**PastDue banner:** amber banner on every page with days left until `grace_until`; reads and writes still work during grace.

### 2.5 Tenant Suspension Flow

```mermaid
sequenceDiagram
    autonumber
    participant SA as SuperAdmin UI
    participant API as PATCH /api/v1/superadmin/organizations/{uuid}/suspend
    participant H as SuspendOrganizationCommandHandler
    participant DB as PostgreSQL
    participant R as Redis
    participant U as Tenant user (any)

    SA->>API: { reason }
    API->>H: superadmin.access
    H->>DB: tenants.status = Suspended, suspended_reason
    H->>DB: users.security_stamp++ for every user of the tenant
    H->>R: evict tenant:{uuid}
    H->>DB: audit_logs (tenant_id, action = TenantSuspended)
    H-->>SA: 200
    U->>API: next API call with old token
    API-->>U: 403 TENANT_SUSPENDED (except /auth/*)
    U->>API: refresh token → rejected (old sv)
    U->>U: redirect to login, message "Your organization's access is suspended"
    Note over U: TenantAdmin may still log in and sees only the billing/status page
```

- Reactivation (`PATCH …/reactivate`) sets status `Active`, evicts the cache; users log in again normally.
- Cancellation (`PATCH …/cancel`) sets `Cancelled`: no logins at all, data export prepared for the platform, purge after 90 days.

| Status | Login | Read | Write |
|---|---|---|---|
| Trial / Active | Yes | Yes | Yes |
| PastDue | Yes | Yes | Yes until `grace_until`, then `402` |
| Expired | TenantAdmin only | Yes | `402` |
| Suspended | TenantAdmin only (billing page) | `403` | `403` |
| Cancelled | No (`401 TENANT_CANCELLED`) | No | No |

---

## 3. Login & Authentication Flow

### 3.1 Complete Login Process

```
┌─────────────────────────────────────────────────────────────────┐
│                      LOGIN FLOW                                 │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  1. USER ENTERS CREDENTIALS (single login page for everyone)    │
│     ┌──────────────────────────────────────────────┐           │
│     │  Email: priya@acme.example                   │           │
│     │  Password: ********                          │           │
│     │  [LOGIN]                                    │           │
│     └──────────────────────────────────────────────┘           │
│                          │                                      │
│                          ▼                                      │
│  2. BACKEND AUTHENTICATION (runs with NO tenant context)       │
│     ┌──────────────────────────────────────────────┐           │
│     │  Load user by email (IgnoreQueryFilters      │           │
│     │    [Tenant] — email is unique platform-wide) │           │
│     │  Verify BCrypt password hash                 │           │
│     │  Check account lockout (5 fails → 15 min)    │           │
│     └──────────────────────────────────────────────┘           │
│                          │                                      │
│                          ▼                                      │
│  3. TENANT CHECKS (tenant users only)                          │
│     ┌──────────────────────────────────────────────┐           │
│     │  Load tenant + current subscription          │           │
│     │  Suspended → only TenantAdmin (billing page) │           │
│     │  Cancelled → 401 TENANT_CANCELLED            │           │
│     │  Expired   → only TenantAdmin                │           │
│     │  Pick active company = default               │           │
│     │    user_company_access row                   │           │
│     └──────────────────────────────────────────────┘           │
│                          │                                      │
│                          ▼                                      │
│  4. ISSUE TOKENS                                               │
│     ┌──────────────────────────────────────────────┐           │
│     │  JWT claims:                                 │           │
│     │   sub   = User.Uuid                          │           │
│     │   tid   = Tenant.Uuid   (tenant users)       │           │
│     │   cid   = Company.Uuid  (active company)     │           │
│     │   utype = platform | tenant                  │           │
│     │   role[], permission[]                       │           │
│     │   sv    = users.security_stamp               │           │
│     │  Refresh token (rotating, hashed, stamped    │           │
│     │   with tenant_id)                            │           │
│     │  login_audit_logs row with tenant_id         │           │
│     └──────────────────────────────────────────────┘           │
│                          │                                      │
│                          ▼                                      │
│  5. FRONTEND LOADS CONTEXT: GET /api/v1/auth/me                │
│                          │                                      │
│                          ▼                                      │
│  6. FRONTEND ROUTES BASED ON USER TYPE                         │
│     ┌──────────────────────────────────────────────┐           │
│     │  utype = platform    → /platform/dashboard   │           │
│     │  TenantAdmin/HR/Mgr  → /app/dashboard        │           │
│     │  Employee only       → /employee/home        │           │
│     │  Suspended TenantAdmin → /app/billing-status │           │
│     └──────────────────────────────────────────────┘           │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

Claims carry **Uuids only**. The backend turns `tid`/`cid` into internal ids through a cached lookup (`tenant:{uuid}`, TTL 5 min).

### 3.2 `/auth/me` Response Contract

```json
{
  "user": { "uuid": "…", "fullName": "Priya Sharma", "email": "priya@acme.example", "userType": "tenant" },
  "tenant": { "uuid": "…", "name": "Acme Group", "code": "ACME", "status": "Active",
              "plan": "Professional", "seatLimit": 500, "activeSeats": 312,
              "modules": ["EMPLOYEE", "ATTENDANCE", "LEAVE_MGMT", "PAYROLL"] },
  "activeCompany": { "uuid": "…", "name": "Acme Industries Pvt Ltd", "code": "ACME-IND" },
  "companies": [ { "uuid": "…", "name": "Acme Industries Pvt Ltd", "code": "ACME-IND", "isDefault": true },
                 { "uuid": "…", "name": "Acme Logistics LLP", "code": "ACME-LOG", "isDefault": false } ],
  "roles": ["HRAdmin"],
  "permissions": ["employee.view", "employee.manage"],
  "employee": { "uuid": "…", "employeeCode": "EMP-0042", "departmentName": "HR", "designationTitle": "HR Manager" },
  "supportMode": null
}
```

- Platform users get `tenant: null`, `activeCompany: null`, `companies: []` (unless in support mode, where `supportMode` = `{ tenantUuid, tenantName, readOnly, reason }`).
- The app keeps this in the Zustand `useSessionStore`; the sidebar, layout guards (`<RequirePermission>`, `<RequireModule>`, `<PlatformOnly>`) and access components (`<Can>`, `<HasModule>`) read from it.
- Topbar shows Organization name, active Company (switcher, §2.3), and role badge.

### 3.3 Axios Interceptor Behaviour (`src/lib/axios.ts`)

| Caller | Headers the interceptor adds |
|---|---|
| Tenant user | `Authorization: Bearer <jwt>` **only**. Never `X-Tenant-Id` / `X-Company-Id` (the server ignores and logs them anyway). |
| Platform user, platform scope | `Authorization` only. |
| Platform user, support mode | `Authorization` + `X-Tenant-Id: <tenantUuid>` (+ `X-Company-Id: <companyUuid>` if a company is picked) + `X-Support-Reason` on writes. Set from `useSupportModeStore`, cleared on exit. |

Error mapping in the interceptor:

| Response | Frontend action |
|---|---|
| `401` | Try refresh once (§3.4); on failure → logout to `/login`. |
| `401 TENANT_CANCELLED` / `TENANT_NOT_FOUND` | Logout, show message. |
| `402 SUBSCRIPTION_EXPIRED` | Subscription banner; keep user on page. |
| `403 TENANT_SUSPENDED` | Logout (non-TenantAdmin) or route to `/app/billing-status`. |
| `403 MODULE_NOT_LICENSED` | "Not in your plan" page. |
| `403 SUPPORT_MODE_READ_ONLY` | Toast "Support mode is read-only". |
| `404` | "Not found" — also what a foreign-tenant uuid returns. |
| `422 PLAN_SEAT_CAP_EXCEEDED` / `PLAN_COMPANY_CAP_EXCEEDED` | Cap dialog (§2.4). |

### 3.4 Token Refresh Flow

```
┌─────────────────────────────────────────────────────────────────┐
│                    TOKEN REFRESH FLOW                           │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  1. ACCESS TOKEN EXPIRES (15 minutes)                          │
│     ┌──────────────────────────────────────────────┐           │
│     │  API returns 401 Unauthorized                 │           │
│     │  Frontend interceptor catches                 │           │
│     └──────────────────────────────────────────────┘           │
│                          │                                      │
│                          ▼                                      │
│  2. FRONTEND CALLS REFRESH ENDPOINT                            │
│     ┌──────────────────────────────────────────────┐           │
│     │  POST /api/v1/auth/refresh-token             │           │
│     │  Body: { refreshToken: "..." }               │           │
│     └──────────────────────────────────────────────┘           │
│                          │                                      │
│                          ▼                                      │
│  3. BACKEND VALIDATES REFRESH TOKEN                            │
│     ┌──────────────────────────────────────────────┐           │
│     │  Check SHA-256 hash matches stored token      │           │
│     │  Verify token not revoked / not expired       │           │
│     │  Verify device fingerprint                    │           │
│     │  Compare token sv with users.security_stamp   │           │
│     │   (bumped on password/role/company-access     │           │
│     │    change or tenant suspension) → mismatch    │           │
│     │    = reject, force login                      │           │
│     │  Re-check tenant status (Suspended/Cancelled) │           │
│     │  Re-check cid still in user_company_access    │           │
│     │   (else fall back to default company)         │           │
│     └──────────────────────────────────────────────┘           │
│                          │                                      │
│                          ▼                                      │
│  4. BACKEND ISSUES NEW TOKENS                                  │
│     ┌──────────────────────────────────────────────┐           │
│     │  New access token (fresh roles/permissions,  │           │
│     │   tid, cid, sv)                              │           │
│     │  New refresh token, old one revoked          │           │
│     │  Store new refresh token hash (tenant_id)    │           │
│     │  Return tokens to frontend                   │           │
│     └──────────────────────────────────────────────┘           │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

---

## 4. Dashboard Logic by User Type

### 4.1 SuperAdmin Platform Dashboard

```
┌─────────────────────────────────────────────────────────────────┐
│                  PLATFORM DASHBOARD (SuperAdmin)                │
├─────────────────────────────────────────────────────────────────┤
│  TOP KPIs                                                       │
│  ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌────────┐│
│  │Organiz-  │ │  Active  │ │   MRR    │ │ Seats    │ │Compan- ││
│  │ations 156│ │   142    │ │₹38.4 L   │ │sold 41k  │ │ies 231 ││
│  │          │ │          │ │          │ │used 33k  │ │        ││
│  └──────────┘ └──────────┘ └──────────┘ └──────────┘ └────────┘│
│                                                                 │
│  ORGANIZATIONS BY STATUS                                        │
│  Trial 9 · Active 142 · PastDue 3 · Expired 1 · Suspended 1     │
│                                                                 │
│  RECENT ORGANIZATIONS                                           │
│  │ TechCorp Group  │ Enterprise │ 2026-11-25 │ Active │ 1,200 seats │
│  │ GreenLeaf Ltd   │ Starter    │ 2026-11-24 │ Trial  │   50 seats  │
│                                                                 │
│  RENEWALS DUE (next 30 days) · PAST-DUE LIST · SYSTEM HEALTH    │
└─────────────────────────────────────────────────────────────────┘
```

- Data: `GET /api/v1/superadmin/metrics` — runs in **platform scope**; the handler (in `Features/SuperAdmin`) aggregates across tenants with an explicit `IgnoreQueryFilters([Tenant])`. No tenant row data (names of employees etc.) appears on this dashboard.
- **Seats sold** = sum of `seat_limit` of current subscriptions; **seats used** = active employees across tenants.
- Actions: open organization (`/platform/organizations/{uuid}`) → subscription, modules, suspend/reactivate/cancel; **[Enter support mode]** → §19.3.

### 4.2 TenantAdmin Consolidated Dashboard (multi-company)

```
┌─────────────────────────────────────────────────────────────────┐
│  ACME GROUP — ORGANIZATION OVERVIEW        [All companies ▾]    │
├─────────────────────────────────────────────────────────────────┤
│  Plan: Professional · Seats 312/500 · Companies 2/3 · Active    │
│                                                                 │
│  │ Company                 │ Employees │ Present │ Payroll Nov │ │
│  │ Acme Industries Pvt Ltd │    248    │  89 %   │ Locked      │ │
│  │ Acme Logistics LLP      │     64    │  92 %   │ In Progress │ │
│                                                                 │
│  Pending approvals (all companies): Leave 11 · Expense 4 · Loan 1│
│  [Manage companies] [Users & access] [Subscription]             │
└─────────────────────────────────────────────────────────────────┘
```

- Shown only to users whose `AllowedCompanyIds` cover every company (TenantAdmin by default). Uses the default **Company** filter (all allowed companies) and groups by `company_id`.
- Clicking a company row calls the company switcher (§2.3) and opens the company dashboard.

### 4.3 Company Admin / HR Dashboard (active company)

```
┌─────────────────────────────────────────────────────────────────┐
│     COMPANY DASHBOARD — Acme Industries Pvt Ltd                 │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  TOP KPIs                                               │   │
│  │  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌─────────┐ │   │
│  │  │ Employees│  │ Present  │  │  On      │  │  Pending│ │   │
│  │  │   248    │  │   221    │  │  Leave   │  │ Approvals│ │   │
│  │  │          │  │          │  │   14     │  │   9     │ │   │
│  │  └──────────┘  └──────────┘  └──────────┘  └─────────┘ │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  ATTENDANCE SUMMARY                                      │   │
│  │  │  Present: 84%   ████████████████████               │ │   │
│  │  │  Absent: 8%     ████                               │ │   │
│  │  │  Leave: 7%      ███                                │ │   │
│  │  │  Late: 1%       █                                  │ │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  PENDING APPROVALS                                      │   │
│  │  │ • Leave Requests   │ 6 pending │ [View] [Approve]   │ │   │
│  │  │ • Expense Claims   │ 2 pending │ [View] [Approve]   │ │   │
│  │  │ • Loan Requests    │ 1 pending │ [View] [Approve]   │ │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  PAYROLL STATUS — November 2026 (this company only)     │   │
│  │  Status: In Progress · Processed: 200/248               │   │
│  │  [Continue] [View Details]                              │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

- Data: `GET /api/v1/dashboard/*`. Handlers add an explicit `Where(x => x.CompanyId == _tenant.CompanyId)` because this dashboard is about the **active** company, not all allowed companies.
- Widgets for unlicensed modules (e.g. Loans on Starter) are not rendered (`*hasModule`).

**Company Admin Actions:**
- Click "Employees" → Manage employee records
- Click "Attendance" → View/modify attendance
- Click "Payroll" → Process monthly payroll for the active company
- Click Pending Approval → Review and approve requests
- Click "Settings" → Configure company policies

### 4.4 Employee Dashboard (ESS)

```
┌─────────────────────────────────────────────────────────────────┐
│                 EMPLOYEE DASHBOARD (ESS)                        │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  TODAY'S ATTENDANCE                                     │   │
│  │  │  Shift: 09:00 - 18:00                              │ │   │
│  │  │  Status: ● Not Checked In                         │ │   │
│  │  │  [CHECK IN]                                        │ │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  LEAVE BALANCE                                          │   │
│  │  │ Annual 12/15 │ Sick 3/5 │ Casual 2/4 │               │   │
│  │  [Apply Leave]                                         │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  LATEST PAYSLIP — November 2026                         │   │
│  │  Net Pay: ₹45,230.00   [Download] [View Details]        │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  PENDING REQUESTS                                       │   │
│  │  │ • Leave Request (Nov 2026) │ Pending Manager       │ │   │
│  │  │ • Expense Claim            │ Pending Finance       │ │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  QUICK ACTIONS                                          │   │
│  │  [Punch In] [Apply Leave] [Claim Expense] [View Tasks]  │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

- All widgets call `/me` endpoints; the employee is resolved from the token user inside the tenant filter. An Employee user has access to exactly one company (their employee record's company), so there is no company switcher in ESS.

**Employee Actions:**
- Click "Check In" → Record attendance
- Click "Apply Leave" → Submit leave request
- Click "Download Payslip" → View/download payslip
- Click "Claim Expense" → Submit expense claim
- Click "AI Assistant" → Ask HR-related questions (answers limited to the employee's own tenant data)

---

## 5. Organization Module Logic

### 5.1 Complete Flow: Creating a New Branch

```
┌─────────────────────────────────────────────────────────────────┐
│              CREATE NEW BRANCH WORKFLOW                         │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  FRONTEND: Company Admin → Organization → Branches              │
│                                                                 │
│  1. USER CLICKS "ADD BRANCH"                                   │
│     ┌──────────────────────────────────────────────┐           │
│     │  Form opens with fields:                     │           │
│     │  - Branch Code: BR-001                      │           │
│     │  - Branch Name: Mumbai Office               │           │
│     │  - Address: 123, Andheri East               │           │
│     │  - City: Mumbai                             │           │
│     │  - State: Maharashtra                       │           │
│     │  - Pincode: 400093                          │           │
│     │  - GPS Coordinates (optional)               │           │
│     │  - Geofence Radius: 100m                    │           │
│     │  - Is Head Office: No                       │           │
│     │  [SAVE] [CANCEL]                            │           │
│     └──────────────────────────────────────────────┘           │
│                          │                                      │
│                          ▼                                      │
│  2. FRONTEND VALIDATION                                        │
│     ┌──────────────────────────────────────────────┐           │
│     │  Check required fields                       │           │
│     │  Validate pincode format                     │           │
│     │  Validate GPS coordinates if entered         │           │
│     │  Show inline validation errors               │           │
│     └──────────────────────────────────────────────┘           │
│                          │                                      │
│                          ▼                                      │
│  3. BACKEND PROCESSING                                          │
│     ┌──────────────────────────────────────────────┐           │
│     │  a. Authenticate user                        │           │
│     │  b. Verify user has BRANCH_CREATE permission │           │
│     │  c. Get tenant_id from context               │           │
│     │  d. Validate branch code uniqueness          │           │
│     │  e. Create branch record                     │           │
│     │  f. Stamp tenant_id automatically            │           │
│     │  g. Log audit entry                          │           │
│     │  h. Return created branch data               │           │
│     └──────────────────────────────────────────────┘           │
│                          │                                      │
│                          ▼                                      │
│  4. FRONTEND RESPONSE HANDLING                                 │
│     ┌──────────────────────────────────────────────┐           │
│     │  Success: Show toast notification            │           │
│     │  Refresh branch list                         │           │
│     │  Navigate to branch list                     │           │
│     │  Failure: Show error message                 │           │
│     └──────────────────────────────────────────────┘           │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- `company_id` = active company from the `cid` claim; `tenant_id` and `company_id` are stamped by `TenantStampingInterceptor`, never taken from the form.
- Branch code uniqueness is checked per company: unique `(company_id, code)`. The same code may exist in another company or tenant.
- Branch geofence and devices are visible only inside the owning company (Company filter).

### 5.2 Department Hierarchy Management

```
┌─────────────────────────────────────────────────────────────────┐
│              DEPARTMENT HIERARCHY WORKFLOW                      │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  FRONTEND: Company Admin → Organization → Departments           │
│                                                                 │
│  VIEW HIERARCHY:                                               │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  [Toggle Tree View] [List View]                         │   │
│  │                                                         │   │
│  │  ▼ ABC Technologies                                     │   │
│  │    ▼ Executive                                          │   │
│  │      ├── CEO Office                                     │   │
│  │      └── Board Secretariat                              │   │
│  │    ▼ Technology                                         │   │
│  │      ├── Engineering                                    │   │
│  │      │   ├── Backend                                    │   │
│  │      │   ├── Frontend                                   │   │
│  │      │   └── DevOps                                     │   │
│  │      ├── QA                                              │   │
│  │      └── IT Support                                      │   │
│  │    ▼ Operations                                          │   │
│  │      ├── HR                                              │   │
│  │      ├── Finance                                         │   │
│  │      └── Admin                                           │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  ACTIONS AVAILABLE:                                            │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  [Add Department] [Edit] [Delete] [Move] [Assign Head]  │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  ASSIGN DEPARTMENT HEAD:                                       │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Department: Engineering                                │   │
│  │  Current Head: None                                     │   │
│  │  Select Employee: [Dropdown: All Employees]            │   │
│  │  [ASSIGN HEAD]                                          │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Business Logic:**
- Departments can have child departments (unlimited nesting)
- Each department can have one head employee
- Department head gets manager permissions for that department
- Deleting a department: Check for child departments and employees first
- Moving a department: Update parent department ID

**Tenant scoping (backend):**
- Parent department and head employee are loaded by Uuid through the filtered context; a Uuid from another company/tenant returns **404**.
- The head-employee dropdown lists only employees of the active company.
- Department code unique per `(company_id, code)`.

---

## 6. Employee Management Module Logic

### 6.1 Complete Employee Onboarding Flow

```
┌─────────────────────────────────────────────────────────────────┐
│               EMPLOYEE ONBOARDING WORKFLOW                      │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  FRONTEND: HR Admin → Employee → Add Employee                   │
│                                                                 │
│  STEP 1: PERSONAL INFORMATION                                  │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Employee Code: EMP-2026-00142                         │   │
│  │  First Name: Priya                                     │   │
│  │  Last Name: Sharma                                     │   │
│  │  Email: priya.sharma@company.com                      │   │
│  │  Phone: +91-98765-43210                               │   │
│  │  DOB: 1990-05-15                                      │   │
│  │  Gender: Female                                       │   │
│  │  [NEXT]                                               │   │
│  └─────────────────────────────────────────────────────────┘   │
│                          │                                      │
│                          ▼                                      │
│  STEP 2: EMPLOYMENT DETAILS                                   │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Branch: Mumbai Office                                 │   │
│  │  Department: Engineering                               │   │
│  │  Designation: Senior Software Engineer                │   │
│  │  Manager: Rajesh Kumar                                │   │
│  │  Joining Date: 2026-09-01                             │   │
│  │  Employment Type: Full Time                           │   │
│  │  Probation Period: 6 months                           │   │
│  │  [NEXT]                                               │   │
│  └─────────────────────────────────────────────────────────┘   │
│                          │                                      │
│                          ▼                                      │
│  STEP 3: STATUTORY & BANK DETAILS                             │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  PAN: ABCDE1234F                                       │   │
│  │  Aadhaar: 1234-5678-9012                              │   │
│  │  UAN: 123456789012                                   │   │
│  │  Bank Name: HDFC Bank                                 │   │
│  │  Account Number: 12345678901                          │   │
│  │  IFSC: HDFC0001234                                   │   │
│  │  [NEXT]                                               │   │
│  └─────────────────────────────────────────────────────────┘   │
│                          │                                      │
│                          ▼                                      │
│  STEP 4: SALARY STRUCTURE                                     │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Basic: ₹30,000                                        │   │
│  │  HRA: ₹12,000                                          │   │
│  │  Special Allowance: ₹8,000                             │   │
│  │  Total CTC: ₹50,000                                    │   │
│  │  [SAVE & SEND INVITATION]                              │   │
│  └─────────────────────────────────────────────────────────┘   │
│                          │                                      │
│                          ▼                                      │
│  BACKEND PROCESSING:                                           │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  1. BEGIN TRANSACTION                                   │   │
│  │  2. Create Employee record                              │   │
│  │  3. Create User account                                 │   │
│  │  4. Create Tenant Membership                            │   │
│  │  5. Assign Employee role                                │   │
│  │  6. Create Salary Structure                             │   │
│  │  7. Generate Employee Code                              │   │
│  │  8. Send invitation email                               │   │
│  │  9. Log audit                                           │   │
│  │  10. COMMIT                                             │   │
│  └─────────────────────────────────────────────────────────┘   │
│                          │                                      │
│                          ▼                                      │
│  EMPLOYEE RECEIVES INVITATION:                                 │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  "Welcome to ABC Technologies!                        │   │
│  │  Please set your password: http://..."                │   │
│  │  [ACCEPT INVITATION]                                  │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- **Seat cap first:** count active employees across **all companies of the tenant** under `SELECT … FOR UPDATE` on the current subscription; over the limit → `422 PLAN_SEAT_CAP_EXCEEDED`.
- `company_id` = active company; department, designation (tenant-wide), branch, manager, shift and salary structure are all loaded through filters (foreign Uuid → 404).
- Employee code unique per company; employee email unique per tenant.
- The linked user account gets `tenant_id`, `user_type = Tenant`, role `Employee` and one `user_company_access` row (default) for this company.

### 6.2 Bulk Employee Import

```
┌─────────────────────────────────────────────────────────────────┐
│                  BULK EMPLOYEE IMPORT                           │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  1. DOWNLOAD TEMPLATE                                          │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  [Download Excel Template]                              ││
│     │                                                         ││
│     │  Template includes:                                     ││
│     │  - Employee Code, First Name, Last Name, Email         ││
│     │  - Department, Designation, Manager                   ││
│     │  - Date of Joining, Date of Birth                     ││
│     │  - PAN, Aadhaar, Bank Account, IFSC                  ││
│     │  - Basic, HRA, Allowances                             ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  2. UPLOAD FILE                                               │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Drag & Drop or Click to Upload                        ││
│     │  [Select File: employees_bulk.xlsx]                    ││
│     │  [UPLOAD]                                              ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  3. BACKEND VALIDATION & PREVIEW                              │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Valid Rows: 45  Invalid Rows: 3                       ││
│     │                                                         ││
│     │  Invalid Rows:                                          ││
│     │  Row 12: Invalid email format                          ││
│     │  Row 23: Duplicate employee code                       ││
│     │  Row 34: Invalid PAN format                            ││
│     │                                                         ││
│     │  [Fix Errors] [Import Valid Rows]                      ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  4. BACKGROUND PROCESSING                                     │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Create Import Job                                  ││
│     │  b. Process in batches of 50                          ││
│     │  c. Create employees                                   ││
│     │  d. Create user accounts                               ││
│     │  e. Send invitations                                   ││
│     │  f. Track progress in UI                               ││
│     │                                                         ││
│     │  Progress: ████████████░░░░░░ 67%                      ││
│     │  Processed: 30/45                                      ││
│     │  [Cancel Import]                                       ││
│     └─────────────────────────────────────────────────────────┘│
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- The **whole batch** is seat-checked before any insert; no partial import when it would exceed the seat limit.
- Every row is stamped with the active company; department/branch/designation codes in the file are resolved only within that company/tenant.
- Duplicate employee codes are checked per company, so codes used in another company of the tenant are allowed.

### 6.3 Employee Lifecycle States

```
┌─────────────────────────────────────────────────────────────────┐
│                  EMPLOYEE LIFECYCLE                             │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  ┌──────────────┐                                              │
│  │   INVITED    │ ← Invitation sent, not yet active           │
│  └──────┬───────┘                                              │
│         │                                                       │
│         ▼                                                       │
│  ┌──────────────┐                                              │
│  │  ONBOARDING  │ ← Completed forms, uploaded documents       │
│  └──────┬───────┘                                              │
│         │                                                       │
│         ▼                                                       │
│  ┌──────────────┐                                              │
│  │ PROBATION    │ ← Working, under probation period           │
│  └──────┬───────┘                                              │
│         │                                                       │
│         ▼                                                       │
│  ┌──────────────┐                                              │
│  │   ACTIVE     │ ← Confirmed, full employee                  │
│  └──────┬───────┘                                              │
│         │                                                       │
│    ┌────┴────┐                                                │
│    │         │                                                 │
│    ▼         ▼                                                 │
│  ┌──────────┐ ┌──────────────┐                                 │
│  │ ON LEAVE │ │ NOTICE PERIOD│ ← Resignation submitted        │
│  └────┬─────┘ └──────┬───────┘                                 │
│       │              │                                         │
│       ▼              ▼                                         │
│  ┌──────────┐ ┌──────────────┐                                 │
│  │ ACTIVE   │ │   EXITED     │ ← Last working day completed   │
│  │(Return)  │ └──────────────┘                                 │
│  └──────────┘                                                  │
│                                                                 │
│  STATE TRANSITIONS:                                            │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  INVITED → ONBOARDING (User sets password)              │   │
│  │  ONBOARDING → PROBATION (Joining date reached)         │   │
│  │  PROBATION → ACTIVE (Probation period completed)        │   │
│  │  ACTIVE → ON LEAVE (Leave approved)                    │   │
│  │  ON LEAVE → ACTIVE (Return from leave)                 │   │
│  │  ACTIVE → NOTICE PERIOD (Resignation approved)         │   │
│  │  NOTICE PERIOD → EXITED (Last working day passed)      │   │
│  │  ACTIVE → EXITED (Termination)                         │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- **Transfer to another company of the same organization = exit + rehire**: the employee is exited in company A (full & final there) and a new `Employee` row is created in company B with a new code, new statutory joining and `PreviousEmployeeId` pointing to the old record.
- Reactivating an exited employee counts against the seat cap again (`422 PLAN_SEAT_CAP_EXCEEDED`).
- Branch/department transfers inside one company are normal updates; `company_id` and `tenant_id` can never be changed on an existing row.

---

## 7. Attendance Module Logic

### 7.1 Complete Attendance Punch Flow

```
┌─────────────────────────────────────────────────────────────────┐
│                  ATTENDANCE PUNCH FLOW                          │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  FRONTEND: Employee → Dashboard → [Check In]                    │
│                                                                 │
│  1. USER CLICKS CHECK IN                                       │
│     ┌──────────────────────────────────────────────┐           │
│     │  Browser requests location permission        │           │
│     │  [Allow] [Block]                            │           │
│     └──────────────────────────────────────────────┘           │
│                          │                                      │
│                          ▼                                      │
│  2. FRONTEND CAPTURES GPS COORDINATES                          │
│     ┌──────────────────────────────────────────────┐           │
│     │  Latitude: 19.0760                           │           │
│     │  Longitude: 72.8777                         │           │
│     │  Accuracy: 15 meters                         │           │
│     └──────────────────────────────────────────────┘           │
│                          │                                      │
│                          ▼                                      │
│  3. FRONTEND SENDS PUNCH REQUEST                               │
│     ┌──────────────────────────────────────────────┐           │
│     │  POST /api/v1/me/attendance/punch-in        │           │
│     │  {                                           │           │
│     │    "latitude": 19.0760,                     │           │
│     │    "longitude": 72.8777,                    │           │
│     │    "deviceId": "browser-chrome-123",       │           │
│     │    "source": "Web"                          │           │
│     │  }                                           │           │
│     └──────────────────────────────────────────────┘           │
│                          │                                      │
│                          ▼                                      │
│  4. BACKEND PROCESSING                                          │
│     ┌──────────────────────────────────────────────┐           │
│     │  a. Authenticate user                        │           │
│     │  b. Get employee from session                │           │
│     │  c. Check employee is ACTIVE                │           │
│     │  d. Load today's shift                       │           │
│     │  e. Validate geo-fence (if enabled)         │           │
│     │  f. Check for duplicate punch               │           │
│     │  g. Create attendance event                  │           │
│     │  h. Create/update attendance session        │           │
│     │  i. Calculate late minutes                   │           │
│     │  j. Audit log                                │           │
│     │  k. Return success response                  │           │
│     └──────────────────────────────────────────────┘           │
│                          │                                      │
│                          ▼                                      │
│  5. FRONTEND UPDATES UI                                         │
│     ┌──────────────────────────────────────────────┐           │
│     │  ┌──────────────────────────────────────────┐ │           │
│     │  │  Checked In ✓                            │ │           │
│     │  │  09:07 AM                                │ │           │
│     │  │  Working: 02h 34m                        │ │           │
│     │  │  [CHECK OUT]                             │ │           │
│     │  └──────────────────────────────────────────┘ │           │
│     └──────────────────────────────────────────────┘           │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- Controller is gated by `[RequiresModule(ATTENDANCE)]`; Starter plans allow web punch only.
- The employee is resolved from the token user inside the tenant; the attendance record copies `tenant_id`/`company_id` from the employee.
- Biometric device pushes are anonymous: the device API key maps to `(tenant_id, company_id, branch_id)` and the handler sets the tenant context from the device before saving.

### 7.2 Geo-Fence Validation Logic

```
┌─────────────────────────────────────────────────────────────────┐
│                   GEO-FENCE VALIDATION                          │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  SCENARIO: Employee attempts to punch from outside office       │
│                                                                 │
│  1. EMPLOYEE PUNCHES FROM HOME                                 │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Location: 19.1136, 72.8697 (Home)                     ││
│     │  Office: 19.0760, 72.8777                             ││
│     │  Distance: 4.2 KM                                     ││
│     │  Geofence Radius: 100 meters                           ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  2. BACKEND VALIDATION                                         │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Calculate distance between points                  ││
│     │  b. Compare with office geofence radius                ││
│     │  c. Distance > Radius → Outside boundary               ││
│     │  d. Return error: OUTSIDE_GEOFENCE                    ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  3. FRONTEND HANDLES ERROR                                     │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  ❌ Cannot check in                                    ││
│     │  You are outside the office geofence area.             ││
│     │  Please move to office location or request             ││
│     │  permission for remote attendance.                     ││
│     │  [Request Remote Permission] [Retry]                   ││
│     └─────────────────────────────────────────────────────────┘│
│                                                                 │
│  MANAGER CAN OVERRIDE:                                         │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Remote Attendance Request                              │   │
│  │  Employee: Priya Sharma                                │   │
│  │  Date: 2026-08-26                                      │   │
│  │  Reason: Client meeting at client location             │   │
│  │  [APPROVE] [REJECT]                                    │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- The branch geofence is read from the employee's own branch through the Company filter; geofences of other companies are never considered.

### 7.3 Attendance Regularization Request

```
┌─────────────────────────────────────────────────────────────────┐
│              ATTENDANCE REGULARIZATION FLOW                     │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  SCENARIO: Employee forgot to punch in                         │
│                                                                 │
│  FRONTEND: Employee → Attendance → Regularization               │
│                                                                 │
│  1. EMPLOYEE REQUESTS CORRECTION                               │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Date: 2026-08-25                                      ││
│     │  Actual Time: 09:15 AM                                ││
│     │  Reason: Forgot to punch in                           ││
│     │  [SUBMIT REQUEST]                                     ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  2. BACKEND PROCESSES REQUEST                                  │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Create regularization record                       ││
│     │  b. Set status: PENDING_MANAGER                        ││
│     │  c. Notify manager                                     ││
│     │  d. Return success                                     ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  3. MANAGER RECEIVES NOTIFICATION                              │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Pending Attendance Regularization                     ││
│     │  Employee: Priya Sharma                               ││
│     │  Date: 2026-08-25                                      ││
│     │  Requested Time: 09:15 AM                             ││
│     │  Reason: Forgot to punch in                           ││
│     │  [APPROVE] [REJECT]                                   ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  4. MANAGER APPROVES                                           │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Update regularization status: APPROVED             ││
│     │  b. Update attendance record                           ││
│     │  c. Notify employee                                   ││
│     │  d. Log audit                                         ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  5. EMPLOYEE SEES UPDATE                                       │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  ✅ Regularization Approved                            ││
│     │  Punch-in updated to 09:15 AM on 2026-08-25          ││
│     └─────────────────────────────────────────────────────────┘│
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- The approver must belong to the same tenant and have access to the employee's company; the approval queue uses the Company filter.
- Approving a correction for a Uuid outside the approver's allowed companies returns **404**.

---

## 8. Leave Management Module Logic

### 8.1 Complete Leave Application Flow

```
┌─────────────────────────────────────────────────────────────────┐
│                  LEAVE APPLICATION FLOW                         │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  FRONTEND: Employee → Leaves → Apply Leave                      │
│                                                                 │
│  1. EMPLOYEE VIEWS LEAVE BALANCE                               │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Leave Balance Summary                                 ││
│     │  Annual Leave: 12/15 remaining                         ││
│     │  Sick Leave: 3/5 remaining                             ││
│     │  Casual Leave: 2/4 remaining                           ││
│     │  [APPLY LEAVE]                                         ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  2. EMPLOYEE FILLS APPLICATION                                │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Leave Type: Annual Leave                              ││
│     │  Start Date: 2026-09-15                                ││
│     │  End Date: 2026-09-17                                  ││
│     │  Days: 3                                               ││
│     │  Reason: Family vacation                               ││
│     │  [SUBMIT]                                              ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  3. BACKEND VALIDATION                                         │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Check leave type exists and active                 ││
│     │  b. Validate date range                                ││
│     │  c. Check for overlapping leaves                       ││
│     │  d. Check holiday/weekly off                           ││
│     │  e. Verify sufficient balance                          ││
│     │  f. Determine approval workflow                        ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  4. BACKEND CREATES REQUEST                                   │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Begin transaction                                  ││
│     │  b. Create leave request record                        ││
│     │  c. Set status based on workflow:                     ││
│     │     - If days > 3: PENDING_MANAGER                    ││
│     │     - If days ≤ 3: PENDING_HR                         ││
│     │  d. Reserve leave balance                             ││
│     │  e. Notify approvers                                   ││
│     │  f. Commit transaction                                 ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  5. MANAGER RECEIVES NOTIFICATION                              │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Pending Leave Request                                 ││
│     │  Employee: Priya Sharma                               ││
│     │  Leave Type: Annual Leave                              ││
│     │  Dates: 2026-09-15 to 2026-09-17 (3 days)            ││
│     │  Reason: Family vacation                              ││
│     │  [APPROVE] [REJECT]                                   ││
│     └─────────────────────────────────────────────────────────┘│
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- Leave type must belong to the employee's company (loaded through filters); leave balance rows carry `tenant_id`/`company_id`.
- Holidays and weekly-offs used for day counting are those of the employee's company/branch only.

### 8.2 Multi-Level Approval Logic

```
┌─────────────────────────────────────────────────────────────────┐
│              MULTI-LEVEL APPROVAL LOGIC                         │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  APPROVAL WORKFLOW CONFIGURATION:                               │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Leave Type: Annual Leave                               │   │
│  │  Level 1: Manager                                       │   │
│  │  Level 2: HR (if days > 3)                              │   │
│  │  Level 3: Department Head (if days > 10)                │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  SCENARIO A: 2 DAYS LEAVE                                      │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Employee Applies → Manager Approves → Approved        │   │
│  │                                                         │   │
│  │  1. PENDING_MANAGER                                     │   │
│  │  2. Manager approves → Approved                         │   │
│  │  3. Balance deducted                                    │   │
│  │  4. Notification sent to employee                       │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  SCENARIO B: 5 DAYS LEAVE                                      │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Employee Applies → Manager → HR → Approved            │   │
│  │                                                         │   │
│  │  1. PENDING_MANAGER                                     │   │
│  │  2. Manager approves → PENDING_HR                      │   │
│  │  3. HR approves → Approved                              │   │
│  │  4. Balance deducted                                    │   │
│  │  5. Notification sent to employee                       │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  SCENARIO C: 12 DAYS LEAVE (Personal LWP)                      │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Employee Applies → Manager → HR → Head → Approved     │   │
│  │                                                         │   │
│  │  1. PENDING_MANAGER                                     │   │
│  │  2. Manager approves → PENDING_HR                      │   │
│  │  3. HR approves → PENDING_HEAD                         │   │
│  │  4. Head approves → Approved                            │   │
│  │  5. Balance deducted (if applicable)                    │   │
│  │  6. Notification sent                                   │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  REJECTION FLOW:                                               │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Any Approver can Reject:                              │   │
│  │  1. Status changes to REJECTED                         │   │
│  │  2. Mandatory comment required                         │   │
│  │  3. Employee notified with rejection reason            │   │
│  │  4. Reserved balance restored                          │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- Approver queues show requests of the approver's allowed companies only; a TenantAdmin sees all companies.
- Every approve/reject loads the request by Uuid through filters; foreign Uuid → 404.

### 8.3 Leave Balance Calculation

```
┌─────────────────────────────────────────────────────────────────┐
│             LEAVE BALANCE CALCULATION LOGIC                     │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  ANNUAL LEAVE ACCRUAL:                                         │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Opening Balance: 15 days (at start of year)            │   │
│  │  Monthly Accrual: 1.25 days (15/12)                    │   │
│  │  Used: 3 days (approved leaves)                        │   │
│  │  Pending: 2 days (awaiting approval)                   │   │
│  │                                                         │   │
│  │  Available Balance = Opening + Accrued - Used          │   │
│  │  Available Balance = 15 + 7.5 - 3 = 19.5 days         │   │
│  │  (including pending)                                   │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  LEAVE TRANSACTIONS:                                           │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Transaction Log:                                      │   │
│  │  ┌─────────────────────────────────────────────────────┐│   │
│  │  │  Date      │ Type        │ Amount │ Balance       ││   │
│  │  ├─────────────────────────────────────────────────────┤│   │
│  │  │ 2026-04-01 │ Opening     │  15.0  │  15.0         ││   │
│  │  │ 2026-04-30 │ Accrual     │   1.25 │  16.25        ││   │
│  │  │ 2026-05-31 │ Accrual     │   1.25 │  17.5         ││   │
│  │  │ 2026-06-15 │ Approved    │  -3.0  │  14.5         ││   │
│  │  │ 2026-06-30 │ Accrual     │   1.25 │  15.75        ││   │
│  │  └─────────────────────────────────────────────────────┘│   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  CARRY FORWARD LOGIC:                                          │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Year End: March 31                                    │   │
│  │  Max Carry Forward: 5 days                             │   │
│  │  Closing Balance: 8 days                               │   │
│  │  Carry Forward: 5 days (capped)                       │   │
│  │  Encashment: 3 days (paid out)                         │   │
│  │  New Year Opening: 5 days                              │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- The nightly accrual job iterates tenants and runs **one tenant scope per tenant** (`ITenantContextSetter.Set`) — never one query across tenants.
- Accrual rules come from the company's leave types; carry-forward is per company fiscal year.

---

## 9. Payroll Module Logic

### 9.1 Complete Payroll Processing Flow

```
┌─────────────────────────────────────────────────────────────────┐
│                  PAYROLL PROCESSING FLOW                        │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  FRONTEND: HR/Finance → Payroll → Process Payroll               │
│                                                                 │
│  STEP 1: INITIATE PAYROLL RUN                                  │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Payroll Run: August 2026                              │   │
│  │  Company: ABC Technologies                             │   │
│  │  Employees: 342                                        │   │
│  │  Branch: All Branches                                  │   │
│  │  [INITIATE PAYROLL]                                    │   │
│  └─────────────────────────────────────────────────────────┘   │
│                          │                                      │
│                          ▼                                      │
│  STEP 2: BACKEND DATA COLLECTION                              │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  a. Load all active employees for the month            │   │
│  │  b. For each employee:                                 │   │
│  │     - Load current salary structure                    │   │
│  │     - Calculate attendance summary                     │   │
│  │     - Calculate LOP days                               │   │
│  │     - Calculate OT hours                               │   │
│  │     - Get approved leaves                              │   │
│  │     - Get active loans and EMI                         │   │
│  │     - Get approved expenses                            │   │
│  │     - Calculate statutory deductions                   │   │
│  │  c. Create payroll run record                          │   │
│  │  d. Set status: PROCESSING                             │   │
│  └─────────────────────────────────────────────────────────┘   │
│                          │                                      │
│                          ▼                                      │
│  STEP 3: PAYROLL CALCULATION                                  │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  For each employee:                                     │   │
│  │  ┌─────────────────────────────────────────────────────┐│   │
│  │  │  Gross Earnings:                                    ││   │
│  │  │  Basic: ₹30,000                                    ││   │
│  │  │  HRA: ₹12,000                                      ││   │
│  │  │  Special Allowance: ₹8,000                         ││   │
│  │  │  OT Pay: ₹2,500                                    ││   │
│  │  │  Expense Reimbursement: ₹1,500                     ││   │
│  │  │  Total Gross: ₹54,000                              ││   │
│  │  │                                                    ││   │
│  │  │  Deductions:                                        ││   │
│  │  │  Employee PF: ₹3,600 (12% of Basic)               ││   │
│  │  │  Employee ESI: ₹405 (0.75% of Gross)             ││   │
│  │  │  Professional Tax: ₹200                            ││   │
│  │  │  TDS: ₹2,500                                       ││   │
│  │  │  Loan EMI: ₹5,000                                  ││   │
│  │  │  Total Deductions: ₹11,705                         ││   │
│  │  │                                                    ││   │
│  │  │  Net Pay: ₹54,000 - ₹11,705 = ₹42,295            ││   │
│  │  └─────────────────────────────────────────────────────┘│   │
│  └─────────────────────────────────────────────────────────┘   │
│                          │                                      │
│                          ▼                                      │
│  STEP 4: VALIDATION & EXCEPTIONS                              │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Validating payroll...                                 │   │
│  │  ┌─────────────────────────────────────────────────────┐│   │
│  │  │  ✅ All employees have salary structure            ││   │
│  │  │  ✅ All bank details verified                      ││   │
│  │  │  ⚠️ 5 employees missing bank account              ││   │
│  │  │  ⚠️ 3 employees have negative net pay             ││   │
│  │  │  ✅ Statutory calculations verified                ││   │
│  │  └─────────────────────────────────────────────────────┘│   │
│  │  [Fix Issues] [Continue Anyway]                         │   │
│  └─────────────────────────────────────────────────────────┘   │
│                          │                                      │
│                          ▼                                      │
│  STEP 5: REVIEW & APPROVAL                                    │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Payroll Summary:                                      │   │
│  │  Total Employees: 342                                  │   │
│  │  Total Gross: ₹18,468,000                             │   │
│  │  Total Deductions: ₹4,003,110                         │   │
│  │  Total Net Payable: ₹14,464,890                       │   │
│  │                                                         │   │
│  │  [APPROVE] [REJECT] [REQUEST CHANGES]                  │   │
│  └─────────────────────────────────────────────────────────┘   │
│                          │                                      │
│                          ▼                                      │
│  STEP 6: LOCK & GENERATE PAYSLIPS                             │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  a. Lock payroll run (status: LOCKED)                  │   │
│  │  b. Generate PDF payslips for each employee            │   │
│  │  c. Store payslips securely                            │   │
│  │  d. Notify employees via email/in-app                  │   │
│  │  e. Generate bank file for disbursement                │   │
│  │  f. Update audit logs                                  │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- Gated by `[RequiresModule(PAYROLL)]`. Payroll is **per company** (legal entity): the run is unique on `(company_id, year, month)` and handlers add an explicit `Where(x => x.CompanyId == _tenant.CompanyId)`.
- A TenantAdmin with several companies switches company (§2.3) and runs payroll once per company.
- Loan EMIs, approved expenses, overtime and LOP are read only for employees of that company.
- Payslip PDFs are stored under `tenants/{tenantUuid}/companies/{companyUuid}/payroll/{yyyy}/{MM}/…` and downloaded through the API with a short-lived signed URL.

### 9.2 Statutory Computation Logic

```
┌─────────────────────────────────────────────────────────────────┐
│              STATUTORY COMPUTATION LOGIC                        │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  PROVIDENT FUND (PF) COMPUTATION:                              │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Basic + DA: ₹30,000                                   │   │
│  │  PF Cap: ₹15,000                                       │   │
│  │  Applicable Amount: ₹15,000 (capped)                   │   │
│  │                                                         │   │
│  │  Employee Contribution: 12% = ₹1,800                   │   │
│  │  Employer Contribution: 12% = ₹1,800                   │   │
│  │  ┌─────────────────────────────────────────────────────┐│   │
│  │  │  Employer Split:                                   ││   │
│  │  │  EPS: 8.33% = ₹1,249                              ││   │
│  │  │  EPF: 3.67% = ₹551                                 ││   │
│  │  │  EDLI: 0.5% = ₹75                                 ││   │
│  │  │  Admin: 0.5% = ₹75                                ││   │
│  │  └─────────────────────────────────────────────────────┘│   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  ESIC COMPUTATION:                                             │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Gross Wages: ₹54,000                                  │   │
│  │  ESIC Limit: ₹21,000                                   │   │
│  │  If Gross ≤ ₹21,000:                                   │   │
│  │    Employee: 0.75% = ₹157                              │   │
│  │    Employer: 3.25% = ₹682                              │   │
│  │  Else: Not Applicable                                  │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  PROFESSIONAL TAX (PT) COMPUTATION (Maharashtra):             │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Monthly Slabs:                                        │   │
│  │  ₹0 - ₹7,500: No Tax                                  │   │
│  │  ₹7,501 - ₹10,000: ₹175                               │   │
│  │  ₹10,001 - ₹15,000: ₹300                              │   │
│  │  > ₹15,000: ₹200                                       │   │
│  │                                                         │   │
│  │  For Gross ₹54,000 → PT = ₹200                         │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  TDS COMPUTATION:                                              │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Annual Projection:                                     │   │
│  │  Gross Salary: ₹54,000 × 12 = ₹648,000                │   │
│  │  Chapter VI-A Deductions: ₹50,000                     │   │
│  │  Taxable Income: ₹598,000                             │   │
│  │                                                         │   │
│  │  New Regime Tax:                                        │   │
│  │  ₹0-₹300,000: 0%                                       │   │
│  │  ₹300,001-₹600,000: 5% = ₹14,900                     │   │
│  │  ₹600,001-₹900,000: 10% = ₹0                           │   │
│  │  Total Tax: ₹14,900 + Cess (4%) = ₹15,496             │   │
│  │                                                         │   │
│  │  Monthly TDS: ₹15,496 / 12 = ₹1,291                   │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- Statutory computation uses the **company's** registrations (PF establishment code, ESIC code, PT state registration, TAN).
- A rehired person in another company of the same organization has separate PF/ESIC/TDS history per company (exit + rehire rule).

---

## 10. Expense Management Module Logic

### 10.1 Expense Claim Flow

```
┌─────────────────────────────────────────────────────────────────┐
│                  EXPENSE CLAIM FLOW                             │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  FRONTEND: Employee → Expenses → Submit Claim                   │
│                                                                 │
│  1. EMPLOYEE SUBMITS EXPENSE                                   │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Category: Travel                                      ││
│     │  Expense Date: 2026-08-25                              ││
│     │  Amount: ₹2,500                                        ││
│     │  Merchant: Indian Railways                            ││
│     │  Description: Train ticket for client meeting          ││
│     │  Receipt: [Upload File]                               ││
│     │  [SUBMIT]                                              ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  2. BACKEND PROCESSING                                         │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Validate expense amount                            ││
│     │  b. Verify receipt upload                              ││
│     │  c. Check expense policy limits                       ││
│     │  d. Create expense claim record                        ││
│     │  e. Set status: PENDING_MANAGER                        ││
│     │  f. Notify manager                                     ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  3. MANAGER APPROVES                                          │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Review expense details and receipt                 ││
│     │  b. Approve or reject with reason                      ││
│     │  c. If approved: status → PENDING_FINANCE             ││
│     │  d. Notify finance team                                ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  4. FINANCE APPROVES                                          │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Verify policy compliance                          ││
│     │  b. Check budget availability                          ││
│     │  c. Approve or reject with reason                      ││
│     │  d. If approved: status → REIMBURSEMENT_PENDING       ││
│     │  e. Add to next payroll reimbursement batch            ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  5. REIMBURSEMENT IN PAYROLL                                  │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Payroll run picks up approved claims               ││
│     │  b. Add to employee's earnings                         ││
│     │  c. Include in payslip as EXPENSE_REIMBURSEMENT       ││
│     │  d. Update claim status → REIMBURSED                  ││
│     │  e. Notify employee                                    ││
│     └─────────────────────────────────────────────────────────┘│
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- Gated by `[RequiresModule(EXPENSES)]`. The claim copies `tenant_id`/`company_id` from the employee.
- Receipts are stored under the tenant/company folder; approvers are limited to their allowed companies.
- Approved claims are picked up only by the payroll run of the same company.

---

## 11. Loan Management Module Logic

### 11.1 Loan Application & EMI Recovery

```
┌─────────────────────────────────────────────────────────────────┐
│                  LOAN MANAGEMENT FLOW                           │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  FRONTEND: Employee → Loans → Apply for Loan                    │
│                                                                 │
│  1. EMPLOYEE APPLIES FOR LOAN                                  │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Loan Type: Salary Advance                             ││
│     │  Amount: ₹50,000                                       ││
│     │  Tenure: 6 months                                      ││
│     │  Reason: Medical emergency                             ││
│     │  [SUBMIT]                                              ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  2. BACKEND PROCESSING                                         │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Check employee eligibility                         ││
│     │  b. Validate loan amount against policy                ││
│     │  c. Create loan application record                     ││
│     │  d. Set status: PENDING_HR                             ││
│     │  e. Generate amortization schedule                     ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  3. HR & FINANCE APPROVE                                      │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. HR approves → status: PENDING_FINANCE             ││
│     │  b. Finance approves → status: APPROVED                ││
│     │  c. Create loan account record                         ││
│     │  d. Set disbursement date                              ││
│     │  e. Notify employee                                    ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  4. EMI SCHEDULE GENERATION                                   │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Loan Amount: ₹50,000                                  ││
│     │  Tenure: 6 months                                      ││
│     │  Interest: 0% (Salary Advance)                         ││
│     │                                                         ││
│     │  EMI Schedule:                                         ││
│     │  ┌─────────────────────────────────────────────────────┐││
│     │  │  Month  │ EMI     │ Principal │ Balance            │││
│     │  ├─────────────────────────────────────────────────────┤││
│     │  │  Sep 26 │ ₹8,333  │ ₹8,333   │ ₹41,667            │││
│     │  │  Oct 26 │ ₹8,333  │ ₹8,333   │ ₹33,334            │││
│     │  │  Nov 26 │ ₹8,333  │ ₹8,333   │ ₹25,001            │││
│     │  │  Dec 26 │ ₹8,333  │ ₹8,333   │ ₹16,668            │││
│     │  │  Jan 27 │ ₹8,333  │ ₹8,333   │ ₹8,335             │││
│     │  │  Feb 27 │ ₹8,335  │ ₹8,335   │ ₹0                 │││
│     │  └─────────────────────────────────────────────────────┘││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  5. AUTOMATIC EMI RECOVERY                                    │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Payroll run queries active loans                   ││
│     │  b. Check EMI for current month                        ││
│     │  c. Add to deductions: LOAN_RECOVERY                   ││
│     │  d. Deduct from salary                                 ││
│     │  e. Update loan balance                                ││
│     │  f. Mark EMI as recovered                              ││
│     └─────────────────────────────────────────────────────────┘│
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- Gated by `[RequiresModule(LOANS)]`. Loan and every `loan_emi_schedules` row carry `tenant_id`/`company_id`.
- EMI recovery happens only in the payroll of the employee's company; on exit + rehire the outstanding balance is settled in the old company's full & final.

---

## 12. Asset Management Module Logic

### 12.1 Asset Allocation Flow

```
┌─────────────────────────────────────────────────────────────────┐
│                  ASSET ALLOCATION FLOW                          │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  FRONTEND: HR Admin → Assets → Allocate Asset                   │
│                                                                 │
│  1. HR SELECTS ASSET TO ALLOCATE                               │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Asset Code: LAP-2026-001                              ││
│     │  Asset Name: Dell XPS 13                              ││
│     │  Serial Number: XPS-12345-67890                       ││
│     │  Status: Available                                     ││
│     │  [ALLOCATE]                                            ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  2. HR ASSIGNS TO EMPLOYEE                                    │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Allocate to: Priya Sharma                            ││
│     │  Employee ID: EMP-2026-00142                          ││
│     │  Department: Engineering                              ││
│     │  Allocation Date: 2026-09-01                         ││
│     │  Expected Return: 2027-09-01                         ││
│     │  Condition: Good                                      ││
│     │  [CONFIRM ALLOCATION]                                  ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  3. BACKEND PROCESSING                                         │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Verify asset availability                          ││
│     │  b. Create asset allocation record                     ││
│     │  c. Update asset status → ASSIGNED                     ││
│     │  d. Update employee's asset list                       ││
│     │  e. Notify employee                                   ││
│     │  f. Log audit                                         ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  4. EMPLOYEE ACKNOWLEDGES                                     │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Asset Allocation Notification                        ││
│     │                                                         ││
│     │  Assigned to you:                                      ││
│     │  Dell XPS 13 (LAP-2026-001)                           ││
│     │  Serial: XPS-12345-67890                              ││
│     │  Condition: Good                                      ││
│     │  Date: 2026-09-01                                     ││
│     │                                                         ││
│     │  [ACKNOWLEDGE RECEIPT]                                 ││
│     └─────────────────────────────────────────────────────────┘│
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- Gated by `[RequiresModule(ASSETS)]`. Asset and employee must belong to the same company; both loaded through filters (foreign Uuid → 404).
- Asset tag unique per company.

### 12.2 Asset Return Flow (During Exit)

```
┌─────────────────────────────────────────────────────────────────┐
│                  ASSET RETURN FLOW                              │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  FRONTEND: HR Admin → Assets → Return Asset                     │
│                                                                 │
│  1. INITIATE ASSET RETURN                                      │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Employee: Priya Sharma (EMP-2026-00142)              ││
│     │  Action: Resignation / Termination                     ││
│     │  Assets to Return:                                     ││
│     │  ┌─────────────────────────────────────────────────────┐││
│     │  │  ✓ LAP-2026-001: Dell XPS 13                      ││
│     │  │  ✓ IDC-2026-001: Access Card                      ││
│     │  │  □ PHONE-2026-001: iPhone 13                     ││
│     │  └─────────────────────────────────────────────────────┘││
│     │  [PROCESS RETURN]                                      ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  2. BACKEND PROCESSES RETURN                                  │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Check all assets returned                          ││
│     │  b. Inspect asset condition                            ││
│     │  c. Update asset allocation status → RETURNED          ││
│     │  d. Update asset status → AVAILABLE                    ││
│     │  e. Update employee exit clearance                     ││
│     │  f. Log audit                                         ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  3. EXIT CLEARANCE UPDATE                                     │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Employee: Priya Sharma                               ││
│     │  Exit Clearance Progress:                              ││
│     │  ┌─────────────────────────────────────────────────────┐││
│     │  │  ✓ Asset Return                                    ││
│     │  │  ✓ Document Handover                              ││
│     │  │  ✓ Access Revoked                                 ││
│     │  │  □ F&F Settlement                                 ││
│     │  └─────────────────────────────────────────────────────┘││
│     └─────────────────────────────────────────────────────────┘│
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- Exit checklist lists only assets of the exiting employee's company; return is recorded in that company.

---

## 13. Performance Management Module Logic

### 13.1 Performance Review Cycle Flow

```
┌─────────────────────────────────────────────────────────────────┐
│              PERFORMANCE REVIEW CYCLE FLOW                      │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  FRONTEND: HR Admin → Performance → Create Review Cycle         │
│                                                                 │
│  STEP 1: HR CREATES REVIEW CYCLE                              │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Cycle Name: Q3 2026 Performance Review               │   │
│  │  Start Date: 2026-10-01                               │   │
│  │  End Date: 2026-10-31                                 │   │
│  │  Department: All                                       │   │
│  │  Type: Quarterly                                      │   │
│  │  [CREATE CYCLE]                                       │   │
│  └─────────────────────────────────────────────────────────┘   │
│                          │                                      │
│                          ▼                                      │
│  STEP 2: EMPLOYEE SETS GOALS                                  │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Goal 1: Complete project Alpha                        │   │
│  │  Type: OKR                                             │   │
│  │  Weightage: 40%                                        │   │
│  │  Target: 100% completion                               │   │
│  │                                                         │   │
│  │  Goal 2: Reduce bug count                              │   │
│  │  Type: KPI                                             │   │
│  │  Weightage: 30%                                        │   │
│  │  Target: < 5 critical bugs                             │   │
│  │                                                         │   │
│  │  Goal 3: Team collaboration                           │   │
│  │  Type: OKR                                             │   │
│  │  Weightage: 30%                                        │   │
│  │  Target: 4.5/5 peer rating                             │   │
│  │  [SUBMIT GOALS]                                        │   │
│  └─────────────────────────────────────────────────────────┘   │
│                          │                                      │
│                          ▼                                      │
│  STEP 3: EMPLOYEE SELF-REVIEW                                 │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Goal 1: Completed 95%                                 │   │
│  │  Self Rating: 4/5                                      │   │
│  │  Comments: Project mostly completed, delayed due...   │   │
│  │                                                         │   │
│  │  Goal 2: 3 critical bugs                               │   │
│  │  Self Rating: 5/5                                      │   │
│  │  Comments: All critical bugs resolved promptly...      │   │
│  │                                                         │   │
│  │  [SUBMIT SELF REVIEW]                                  │   │
│  └─────────────────────────────────────────────────────────┘   │
│                          │                                      │
│                          ▼                                      │
│  STEP 4: MANAGER REVIEWS                                      │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Employee: Priya Sharma                               │   │
│  │  Self Rating Average: 4.5/5                           │   │
│  │  Manager Assessment:                                   │   │
│  │  Goal 1 Rating: 4/5 (Achieved 95%)                    │   │
│  │  Goal 2 Rating: 5/5 (Exceeded target)                 │   │
│  │  Goal 3 Rating: 4/5 (Good collaboration)              │   │
│  │  Overall Rating: 4.3/5                                │   │
│  │  Comments: Highly motivated employee...                │   │
│  │  [SUBMIT REVIEW]                                       │   │
│  └─────────────────────────────────────────────────────────┘   │
│                          │                                      │
│                          ▼                                      │
│  STEP 5: HR FINALIZES                                         │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  a. Compile all reviews                                 │   │
│  │  b. Calibrate ratings across teams                     │   │
│  │  c. Apply bell curve (if configured)                   │   │
│  │  d. Finalize ratings                                   │   │
│  │  e. Determine increments (if any)                      │   │
│  │  f. Notify employees                                   │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- Gated by `[RequiresModule(PERFORMANCE)]`. Review cycles and appraisals are per company; reviewers and peers are limited to the same company.

---

## 14. Task Management Module Logic

### 14.1 Task Creation & Assignment Flow

```
┌─────────────────────────────────────────────────────────────────┐
│                  TASK MANAGEMENT FLOW                          │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  FRONTEND: Manager → Tasks → Create Task                        │
│                                                                 │
│  1. MANAGER CREATES TASK                                       │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Title: Update website homepage                       ││
│     │  Description: Redesign hero section with new images   ││
│     │  Assign To: Priya Sharma                             ││
│     │  Priority: High                                       ││
│     │  Due Date: 2026-09-10                                 ││
│     │  [CREATE TASK]                                        ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  2. BACKEND PROCESSING                                         │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Validate assignee exists                          ││
│     │  b. Create task record                                 ││
│     │  c. Set status: TODO                                   ││
│     │  d. Notify assignee                                    ││
│     │  e. Log audit                                         ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  3. EMPLOYEE VIEWS TASK                                       │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  My Tasks:                                              ││
│     │  ┌─────────────────────────────────────────────────────┐││
│     │  │  🔄 Update website homepage                       │││
│     │  │  Due: 2026-09-10 (High)                          │││
│     │  │  Status: TODO                                     │││
│     │  │  [START] [VIEW DETAILS]                           │││
│     │  └─────────────────────────────────────────────────────┘││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  4. TASK STATUS UPDATES                                       │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Status Flow:                                           ││
│     │  ┌─────────┐    ┌───────────┐    ┌───────────┐       ││
│     │  │  TODO   │ → │IN PROGRESS│ → │  REVIEW   │       ││
│     │  └─────────┘    └───────────┘    └─────┬─────┘       ││
│     │                                          │               ││
│     │                                   ┌──────▼──────┐       ││
│     │                                   │  COMPLETED │       ││
│     │                                   └─────────────┘       ││
│     │                                                         ││
│     │  If any issue: TODO → CANCELLED                        ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  5. COMPLETION & VERIFICATION                                  │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Employee marks task as COMPLETED                   ││
│     │  b. Manager reviews completion                         ││
│     │  c. Manager verifies task quality                      ││
│     │  d. Task marked as VERIFIED                           ││
│     │  e. Notification sent                                  ││
│     │  f. Update task history                                ││
│     └─────────────────────────────────────────────────────────┘│
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- Gated by `[RequiresModule(TASKS)]`. Assignees are chosen from employees of the active company; tasks are stamped with tenant/company.

---

## 15. Helpdesk Module Logic

### 15.1 Helpdesk Ticket Flow

```
┌─────────────────────────────────────────────────────────────────┐
│                  HELPDESK TICKET FLOW                           │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  FRONTEND: Employee → Helpdesk → Create Ticket                  │
│                                                                 │
│  1. EMPLOYEE RAISES TICKET                                     │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Category: Payroll                                     ││
│     │  Subject: Missing January 2026 payslip                ││
│     │  Priority: High                                        ││
│     │  Description: I cannot find my payslip for Jan 2026   ││
│     │  Attachment: [Screenshot]                             ││
│     │  [SUBMIT TICKET]                                       ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  2. BACKEND PROCESSING                                         │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Validate inputs                                    ││
│     │  b. Generate ticket number: TK-2026-0042              ││
│     │  c. Create ticket record                               ││
│     │  d. Set status: OPEN                                   ││
│     │  e. Notify helpdesk queue                              ││
│     │  f. Route to appropriate category                       ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  3. AGENT ASSIGNMENT                                          │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Helpdesk agent picks ticket                        ││
│     │  b. Set status: IN_PROGRESS                            ││
│     │  c. Assign to agent: Raj Finance                       ││
│     │  d. Notify employee                                    ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  4. AGENT INVESTIGATES & RESPONDS                            │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Agent: Raj Finance                                    ││
│     │  Comment: I see the payslip in the system.             ││
│     │  Was it generated? Let me check the payroll run.      ││
│     │  [ADD COMMENT]                                         ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  5. EMPLOYEE RESPONDS                                         │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Employee: Priya Sharma                               ││
│     │  Comment: Yes, please check. I can't access it.      ││
│     │  [ADD COMMENT]                                         ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  6. RESOLUTION                                                │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Agent resolves issue                               ││
│     │  b. Set status: RESOLVED                               ││
│     │  c. Add resolution notes                               ││
│     │  d. Notify employee                                    ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  7. EMPLOYEE VERIFIES & CLOSES                                │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Employee verifies resolution                       ││
│     │  b. If satisfied: Mark as CLOSED                       ││
│     │  c. If not satisfied: Reopen ticket                    ││
│     │  d. Customer satisfaction survey (optional)            ││
│     └─────────────────────────────────────────────────────────┘│
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- Gated by `[RequiresModule(HELPDESK)]`. Tickets and comments carry `tenant_id`/`company_id`; agents see tickets of their allowed companies (TenantAdmin: all).
- Attachments go to the tenant/company storage folder.

---

## 16. Document Management Module Logic

### 16.1 Document Upload & Verification Flow

```
┌─────────────────────────────────────────────────────────────────┐
│              DOCUMENT MANAGEMENT FLOW                           │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  FRONTEND: Employee/HR → Documents → Upload Document            │
│                                                                 │
│  1. EMPLOYEE UPLOADS DOCUMENT                                  │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Document Type: Aadhaar                                ││
│     │  Title: Aadhaar Card - Priya Sharma                  ││
│     │  File: aadhaar_priya.pdf (2.3 MB)                     ││
│     │  Expiry Date: 2036-05-15                              ││
│     │  [UPLOAD]                                              ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  2. BACKEND PROCESSING                                         │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Validate file type (PDF, JPG, PNG)                ││
│     │  b. Check file size (max 10 MB)                       ││
│     │  c. Scan for malware (if configured)                  ││
│     │  d. Generate unique file key                          ││
│     │  e. Upload to blob storage                             ││
│     │  f. Create document record                             ││
│     │  g. Set verification status: PENDING                   ││
│     │  h. Notify HR for verification                         ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  3. HR VERIFIES DOCUMENT                                      │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Document: Aadhaar Card                               ││
│     │  Employee: Priya Sharma                              ││
│     │  Status: PENDING VERIFICATION                        ││
│     │  [VERIFY] [REJECT]                                    ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  4. DOCUMENT EXPIRY MONITORING                                │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Daily Check:                                          ││
│     │  a. Query documents with expiry date in 30 days       ││
│     │  b. Send notifications to employee and HR             ││
│     │  c. Generate expiry report                            ││
│     │                                                         ││
│     │  Sample Notification:                                  ││
│     │  "Your Aadhaar document will expire in 30 days.       ││
│     │   Please upload a new copy."                           ││
│     └─────────────────────────────────────────────────────────┘│
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- Gated by `[RequiresModule(DOCUMENTS)]`. Files stored at `tenants/{tenantUuid}/companies/{companyUuid}/documents/{yyyy}/{MM}/{fileUuid}.{ext}`.
- Download = filtered lookup of the document record first, then a short-lived signed URL; a foreign Uuid returns 404.
- In support mode, document files are available only with `superadmin.tenant.sensitive`.

---

## 17. Compliance Module Logic

### 17.1 Statutory Filing Preparation Flow

```
┌─────────────────────────────────────────────────────────────────┐
│               STATUTORY FILING FLOW                             │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  FRONTEND: Finance → Compliance → Generate Reports              │
│                                                                 │
│  1. SELECT FILING TYPE                                         │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Select Report Type:                                   ││
│     │  ○ EPF ECR (Monthly)                                  ││
│     │  ○ ESIC Monthly Return                                ││
│     │  ○ Professional Tax Return                            ││
│     │  ○ TDS Quarterly Return                               ││
│     │  ○ Form 16 (Annual)                                   ││
│     │                                                         ││
│     │  Month: August 2026                                    ││
│     │  [GENERATE REPORT]                                     ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  2. BACKEND GENERATES EPF ECR                                 │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Query employees eligible for EPF                  ││
│     │  b. Calculate PF contributions                         ││
│     │  c. Group by establishment code                        ││
│     │  d. Format as per ECR specifications                   ││
│     │  e. Generate .txt file                                 ││
│     │  f. Validate against schema                            ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  3. PREVIEW & EXPORT                                          │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  EPF ECR Report - August 2026                         ││
│     │  ┌─────────────────────────────────────────────────────┐││
│     │  │  Employee │ EPF    │ EPS    │ EDLI  │ Admin       │││
│     │  ├─────────────────────────────────────────────────────┤││
│     │  │  Priya    │ 1,800  │ 1,249  │ 75    │ 75          │││
│     │  │  Raj      │ 2,500  │ 1,735  │ 104   │ 104         │││
│     │  │  ...      │ ...    │ ...    │ ...   │ ...         │││
│     │  │  Total    │ 45,000 │ 31,225 │ 1,875 │ 1,875       │││
│     │  └─────────────────────────────────────────────────────┘││
│     │  [DOWNLOAD .TXT] [VIEW DETAILS]                        ││
│     └─────────────────────────────────────────────────────────┘│
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- Gated by `[RequiresModule(COMPLIANCE)]`. EPF ECR, ESIC return, PT return and Form 16 are generated **per company** with that company's PF/ESIC/PT/TAN codes and an explicit `CompanyId == _tenant.CompanyId` filter.
- Export file names are prefixed with the company code.

---

## 18. Reporting Module Logic

### 18.1 Report Generation Flow

```
┌─────────────────────────────────────────────────────────────────┐
│                  REPORT GENERATION FLOW                         │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  FRONTEND: Any User → Reports → Select Report Type             │
│                                                                 │
│  1. SELECT REPORT TYPE                                         │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Report Categories:                                    ││
│     │  ○ Headcount Report                                    ││
│     │  ○ Attendance Report                                   ││
│     │  ○ Leave Utilization Report                            ││
│     │  ○ Payroll Cost Report                                 ││
│     │  ○ Attrition Report                                    ││
│     │  ○ Custom Report Builder                               ││
│     │                                                         ││
│     │  Date Range: 2026-07-01 to 2026-08-31                ││
│     │  [GENERATE REPORT]                                     ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  2. REPORT GENERATION PROCESS                                 │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  a. Create report job in background                   ││
│     │  b. Query data from relevant modules                   ││
│     │  c. Aggregate and transform data                       ││
│     │  d. Generate chart data (if applicable)               ││
│     │  e. Generate Excel file                                ││
│     │  f. Store in blob storage                              ││
│     │  g. Notify user when ready                             ││
│     └─────────────────────────────────────────────────────────┘│
│                          │                                      │
│                          ▼                                      │
│  3. NOTIFICATION & DOWNLOAD                                   │
│     ┌─────────────────────────────────────────────────────────┐│
│     │  Report Ready!                                         ││
│     │  Type: Payroll Cost Report                             ││
│     │  Period: July - August 2026                           ││
│     │  Size: 2.4 MB                                         ││
│     │  [DOWNLOAD] [VIEW DASHBOARD]                           ││
│     └─────────────────────────────────────────────────────────┘│
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- Reports run inside the tenant context; data is limited to the user's allowed companies.
- Consolidated (cross-company) reports are offered only to users whose access covers all selected companies; a selected company outside `AllowedCompanyIds` → 404.
- Heavy reports run as background jobs whose payload carries `TenantId`/`CompanyId`; files are stored in the tenant folder and named with the company code.

---

## 19. Cross-Cutting Workflows

### 19.1 Notification Engine Flow

```
┌─────────────────────────────────────────────────────────────────┐
│                  NOTIFICATION FLOW                              │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  EVENT TRIGGERS NOTIFICATION:                                  │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Events:                                                │   │
│  │  - Leave Approved/Rejected                              │   │
│  │  - Payroll Finalized                                    │   │
│  │  - Payslip Available                                    │   │
│  │  - Expense Approved/Rejected                            │   │
│  │  - Missed Punch Reminder                                │   │
│  │  - Document Expiry Alert                                │   │
│  │  - Task Assignment                                      │   │
│  │  - Ticket Resolution                                    │   │
│  └─────────────────────────────────────────────────────────┘   │
│                          │                                      │
│                          ▼                                      │
│  NOTIFICATION PROCESSING:                                      │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  a. Event received                                      │   │
│  │  b. Determine recipients                                │   │
│  │  c. Load notification template                          │   │
│  │  d. Personalize content                                 │   │
│  │  e. Create notification record                          │   │
│  │  f. Queue for delivery                                  │   │
│  └─────────────────────────────────────────────────────────┘   │
│                          │                                      │
│                          ▼                                      │
│  CHANNEL DELIVERY:                                             │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────────┐  │   │
│  │  │  In-App    │  │   Email    │  │   Push/SMS     │  │   │
│  │  ├─────────────┤  ├─────────────┤  ├─────────────────┤  │   │
│  │  │ ✓ System   │  │ ✓ Critical │  │ ✓ High Priority │  │   │
│  │  │ ✓ All users│  │ ✓ Document │  │ ✓ Field alerts  │  │   │
│  │  │ ✓ Real-time│  │ ✓ Payroll  │  │ ✓ Time-sensitive│  │   │
│  │  └─────────────┘  └─────────────┘  └─────────────────┘  │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- Notifications are tenant-scoped rows; platform broadcasts are fanned out per tenant.
- Emails use the company display name as from-name and the company HR email as reply-to; templates can be overridden per tenant (`system_settings.tenant_id`).
- Queued notification jobs carry `TenantId` and set the tenant context before rendering.

### 19.2 Audit Logging Flow

```
┌─────────────────────────────────────────────────────────────────┐
│                    AUDIT LOGGING FLOW                           │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  EVERY MUTATING ACTION IS LOGGED:                              │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  What is logged:                                        │   │
│  │  - Create: Employee created, user created               │   │
│  │  - Update: Salary changed, role changed                 │   │
│  │  - Delete: Employee terminated, asset retired           │   │
│  │  - Approve: Leave approved, payroll approved            │   │
│  │  - Login: Successful/failed attempts                    │   │
│  │  - Access: Document access, sensitive data view         │   │
│  └─────────────────────────────────────────────────────────┘   │
│                          │                                      │
│                          ▼                                      │
│  LOG STRUCTURE:                                               │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  {                                                      │   │
│  │    "Id": "audit-123",                                  │   │
│  │    "UserId": "user-456",                               │   │
│  │    "TenantId": "tenant-789",                           │   │
│  │    "Action": "EMPLOYEE_CREATED",                       │   │
│  │    "Entity": "Employee",                               │   │
│  │    "EntityId": "emp-101",                              │   │
│  │    "OldValues": null,                                  │   │
│  │    "NewValues": {                                      │   │
│  │      "email": "priya@company.com",                    │   │
│  │      "department": "Engineering"                       │   │
│  │    },                                                  │   │
│  │    "IPAddress": "192.168.1.100",                       │   │
│  │    "UserAgent": "Chrome/120...",                      │   │
│  │    "Timestamp": "2026-08-26T09:15:00Z"               │   │
│  │  }                                                      │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

**Tenant scoping (backend):**
- `audit_logs` carries `tenant_id` (NULL for platform events), `company_id` and `impersonated_by_user_id`.
- NLog scope adds `TenantId`, `CompanyId`, `UserId`, `SupportMode` to every log line.
- TenantAdmin can view audit logs of their tenant only; SuperAdmin views platform events and tenant events through platform handlers.

### 19.3 Support Mode Flow (replaces impersonation)

Platform users never log in **as** a tenant user and never receive a tenant user's token. Instead they act inside one organization in **support mode**, with their own identity, using request headers. Spec §7 is authoritative.

| Mode | How | Data visible | Writes |
|---|---|---|---|
| Platform scope | Platform user, no header | Platform tables; tenant aggregates only via `Features/SuperAdmin` handlers | Platform tables only |
| Support mode (read) | `X-Tenant-Id: <tenantUuid>` (+ optional `X-Company-Id`) with permission `superadmin.tenant.support` | Exactly what a TenantAdmin of that organization sees | Rejected `403 SUPPORT_MODE_READ_ONLY` |
| Support mode (write) | Same headers + `superadmin.tenant.write` + `X-Support-Reason` on every write | Same | Allowed; every write audited with `impersonated_by_user_id` and the reason |

```
┌─────────────────────────────────────────────────────────────────┐
│ ⚠️ SUPPORT MODE — Viewing as Acme Group › Acme Industries       │
│    Read-only · Reason: "Ticket #4812 payroll mismatch"  [EXIT]  │
└─────────────────────────────────────────────────────────────────┘
```

```mermaid
sequenceDiagram
    autonumber
    participant SA as SuperAdmin / PlatformSupport UI
    participant SM as useSupportModeStore (Zustand)
    participant API as Tenant API (e.g. GET /api/v1/payroll/runs)
    participant MW as TenantResolutionMiddleware
    participant H as Handler
    participant AU as audit_logs
    participant TA as TenantAdmin UI

    SA->>SM: Organizations → Acme Group → [Enter support mode] (reason, optional company)
    SM->>SM: store tenantUuid, companyUuid, reason; show banner
    SA->>API: Bearer (platform JWT) + X-Tenant-Id + X-Company-Id
    API->>MW: utype = platform, header present
    MW->>MW: require superadmin.tenant.support, load tenant, set ITenantContext (IsSupportMode = true, write allowed only with superadmin.tenant.write)
    MW->>AU: SupportAccess row (once per user/tenant per 30 min)
    MW->>H: same named filters as a TenantAdmin of Acme
    H-->>SA: Acme data only
    SA->>API: POST/PUT/DELETE …
    alt no superadmin.tenant.write
        API-->>SA: 403 SUPPORT_MODE_READ_ONLY
    else write allowed (X-Support-Reason required)
        H->>AU: audit row with impersonated_by_user_id + reason
        H-->>SA: 200
    end
    SA->>SM: [EXIT] → headers removed, back to platform scope
    TA->>API: GET /api/v1/tenant/support-access-log
    API-->>TA: who accessed, when, read/write, reason
```

**Rules:**
- Bank details and document files stay hidden in support mode unless the platform user also has `superadmin.tenant.sensitive`.
- Support mode never changes the platform user's token; ending it only removes the headers.
- `X-Tenant-Id` / `X-Company-Id` sent by a **tenant** user are ignored and logged as a security event.

### 19.4 Complete User Journey Summary

```
┌─────────────────────────────────────────────────────────────────┐
│                    USER JOURNEY SUMMARY                         │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  SUPER ADMIN JOURNEY:                                          │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Login → Platform Dashboard → Manage Organizations →    │   │
│  │  → Provision Organization → Subscription & Modules →    │   │
│  │  → Support Mode (audited, read-only) → Exit →           │   │
│  │  → Manage Plans → Platform Settings → Logout            │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  TENANT ADMIN JOURNEY:                                         │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Invite Email → Set Password → Login → Setup Wizard →   │   │
│  │  → Organization Overview (all companies) → Add Company →│   │
│  │  → Users & Company Access → Custom Roles →              │   │
│  │  → Switch Company → Subscription Status → Logout        │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  COMPANY ADMIN JOURNEY (active company):                       │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Login → Company Dashboard → Configure Organization →   │   │
│  │  → Manage Employees → Approve Requests → Run Payroll →   │   │
│  │  → View Reports → Company Settings → Logout             │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  HR ADMIN JOURNEY:                                             │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Login → HR Dashboard → Manage Employees →              │   │
│  │  → Process Attendance → Manage Leave →                  │   │
│  │  → Handle Compliance → Generate Reports → Logout         │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  MANAGER JOURNEY:                                              │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Login → Manager Dashboard → View Team →               │   │
│  │  → Approve Leave/Expenses → Assign Tasks →             │   │
│  │  → Performance Reviews → Team Reports → Logout          │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
│  EMPLOYEE JOURNEY:                                             │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  Login → ESS Dashboard → Punch In → Apply Leave →      │   │
│  │  → View Payslip → Submit Expense → Claim Loan →        │   │
│  │  → View Assets → Check Tasks → AI Assistant → Logout    │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

---

## Key Implementation Notes

These notes summarise spec §5 (isolation) and §17 (developer checklist). The spec is authoritative.

### Data Isolation Rules
1. **Every tenant-owned table carries `tenant_id` directly** (denormalised, even child tables); company-scoped tables also carry `company_id`. Filters never depend on joins.
2. **Four layers of isolation:** (L1) handlers never accept `tenantId` and validate any `companyId`/`companyUuid` against `ITenantContext.AllowedCompanyIds`; (L2) EF Core 10 **named query filters** `SoftDelete`, `Tenant`, `Company` applied by convention; (L3) `TenantStampingInterceptor` stamps `tenant_id`/`company_id` on insert and blocks any change to them; (L4) PostgreSQL Row-Level Security with `app.tenant_id` (hardening phase).
3. The default Company filter is **all allowed companies**; screens about the active company (payroll, statutory exports, company dashboard) add `CompanyId == _tenant.CompanyId` explicitly.
4. **Cross-tenant or not-allowed-company access returns 404**, never 403 — the caller must not learn the record exists.
5. Every foreign key in a command (department, designation, branch, manager, shift, leave type…) is loaded through the filtered context before use; raw ids are never copied into new entities.
6. `IgnoreQueryFilters` is allowed only in `Features/SuperAdmin`, `Features/Platform`, seeders, migrations and the login lookup.
7. Raw SQL must include a `tenant_id` predicate; bulk `ExecuteUpdate/Delete` must not touch `tenant_id`/`company_id`.
8. Cache keys are prefixed `t:{tenantUuid}:` automatically; files live under `tenants/{tenantUuid}/companies/{companyUuid}/…`; background jobs carry `TenantId` and set the context before running; logs carry `TenantId`/`CompanyId`.
9. SuperAdmin sees tenant data only through platform handlers or audited **support mode** (read-only by default).

### Authorization Rules
1. Order of checks: authenticated → tenant resolved & status allowed → module licensed (`[RequiresModule]`) → permission policy → handler.
2. Every API endpoint requires an explicit permission policy; frontend layout guards (`<RequirePermission>`, `<RequireModule>`, `<PlatformOnly>`) and access components (`<Can>`, `<HasModule>`) mirror it, but the backend is authoritative.
3. Module visibility comes from `/auth/me` `tenant.modules` + permissions, never hardcoded roles.
4. Platform permissions (`superadmin.*`, `platform.*`) can never be assigned to tenant roles (`PERMISSION_NOT_ASSIGNABLE`); the last TenantAdmin cannot be removed (`LAST_TENANT_ADMIN`).
5. Company access comes from `user_company_access`; switching company re-issues the token.
6. Employee self-service uses `/me` endpoints only.

### Business Logic Rules
1. Payroll becomes immutable after LOCKED status; payroll and statutory filings are per company.
2. Leave balance calculations use transaction history, not just current balance.
3. All financial operations and tenant provisioning use database transactions.
4. Approval workflows configurable per module.
5. Seat cap counts active employees across all companies of the tenant; company cap counts companies.
6. Moving an employee between companies of one organization is exit + rehire.

### Security Rules
1. All PII data encrypted at rest (AES-GCM).
2. Audit logs for all mutating operations, with `tenant_id`, `company_id` and `impersonated_by_user_id`.
3. Account lockout after 5 failed attempts.
4. Only Uuids leave the API (URLs, tokens, headers, screens); internal int ids never do.
5. Tokens carry a security stamp (`sv`); password, role, company-access changes and tenant suspension invalidate existing refresh tokens.
6. `TENANT_CONTEXT_MISSING` and `CROSS_TENANT_WRITE` are bugs or attacks: logged as security incidents and alerted.
7. Any confirmed cross-tenant leak is a Severity-1, release-blocking defect (isolation suite AC-MT-01…14).

### PR Checklist (data access) — from spec §17
- [ ] New entity classified in spec §3.1 with the right marker interface(s).
- [ ] No `TenantId` in any request DTO, query string or route.
- [ ] Any company input checked against `AllowedCompanyIds`.
- [ ] Referenced entities loaded through the filtered `DbContext`.
- [ ] Not-found and cross-tenant both return 404.
- [ ] No `IgnoreQueryFilters` outside allowed folders; raw SQL has a `tenant_id` predicate.
- [ ] Unique indexes include `tenant_id` or `company_id`.
- [ ] Cache keys via `ICacheService`, files via `IFileStorageService`, job payloads carry `TenantId`.
- [ ] Controller has `[RequiresModule(...)]`.
- [ ] Isolation test added for new list/get/update endpoints.
