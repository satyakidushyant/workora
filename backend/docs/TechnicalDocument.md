# Workora
## 360° Human Resource Management & Payroll Platform
### Backend Technical Architecture & System Documentation — Version 3.0 (Multi-Tenant SaaS Aligned)

---

## Cover Page

| Field | Value |
|---|---|
| **Project Name** | Workora (Enterprise 360° HRMS & Payroll SaaS) |
| **Document Title** | Backend Technical Architecture & System Specification |
| **Version** | 3.0 (Multi-Tenant Architecture Aligned — Tenant → Companies, shared DB + `tenant_id`, JWT-claim resolution) |
| **Author** | Principal Solution Architecture Team |
| **Created Date** | July 2, 2026 |
| **Last Updated** | December 3, 2026 |
| **Classification** | Enterprise / Engineering Specification |
| **Status** | Approved target architecture — implementation in progress (see §6.0 status callout) |
| **Primary References** | `Workora_FRD.md` (Functional Requirements) · `MultiTenancy_Architecture.md` v1.0 (canonical tenancy spec — wins on any tenancy conflict) · `CodeStructure.md` |

### Revision History

| Version | Date | Author | Description |
|---|---|---|---|
| 0.1 | 2026-05-10 | Solution Architecture Team | Initial draft — Clean Architecture skeleton |
| 0.5 | 2026-05-28 | Solution Architecture Team | Added module architecture and DB design |
| 0.9 | 2026-06-18 | Solution Architecture Team | Added security, deployment, CI/CD |
| 1.0 | 2026-07-02 | Solution Architecture Team | Baseline release for development kickoff |
| 1.1 | 2026-07-15 | Solution Architecture Team | Full API audit across 30 modules — CRUD, `/me`, and lifecycle endpoints |
| 2.0 | 2026-08-25 | Solution Architecture Team | Major release: 360° HRMS transformation (Tankhwa Patra paradigm). Added 3-Tier SaaS Architecture, Dynamic Plan Licensing, India Statutory Compliance, Multi-Device Biometric/GPS Attendance, Rotating Rosters, Loans/Advances EMI Recovery, Expenses, Field GPS, Assets, Tasks, Helpdesk, Workora AI Assistant, and ~280+ CQRS API endpoints. |
| 2.0 (Rev) | 2026-08-26 | Solution Architecture Team | Comprehensive synchronization with `Workora_FRD.md` v2.0: Full traceability for all 37 functional modules (FR-01 to FR-37), Access Control & 3-Tier Navigation (FR-AC.1 to FR-AC.12), `/auth/me` real database context remediation, Server-side forced tenant/company query filters, Tenant Context Switcher, Multi-level Approval State Machine across 7 workflows, Complete PostgreSQL Entity Relational Schemas, Consolidated 280+ API Endpoint Catalog, OWASP Top 10 API Security Mitigations (NFR-SEC), and Verification Acceptance Criteria (AC-1 to AC-8). |
| 3.0 | 2026-12-03 | Backend Architecture | Multi-tenant realignment with `MultiTenancy_Architecture.md` v1.0: Tenant (Organization) → many Companies (legal entities) hierarchy; shared PostgreSQL schema with `tenant_id int` on every tenant-owned row and `company_id` on company-scoped rows; EF Core 10 named query filters (`SoftDelete`, `Tenant`, `Company`) + `TenantStampingInterceptor`, PostgreSQL RLS as Phase-5 defence in depth; `ITenantContext` + `TenantResolutionMiddleware` from JWT claims (`tid`, `cid`, `utype`, `sv`); SuperAdmin support mode via `X-Tenant-Id` (read-only default, audited); `TenantAdmin` and platform roles; `user_company_access` + `/auth/switch-company`; tenant subscriptions, module licensing, seat & company caps, tenant lifecycle; tenant-scoped unique indexes; Uuid-only routes for SuperAdmin; tenant-aware cache/files/jobs/logs; AC-MT-01…14 acceptance suite; migration phases P0–P5. Technology stack corrected to the actual code (.NET 10, EF Core 10, MediatR 14, FluentValidation 12, NLog, Cloudinary, Next.js 15 + React 19 + Tailwind). |

---

## Table of Contents

1. [Document Purpose & System Vision](#1-document-purpose--system-vision)
2. [Technology Stack](#2-technology-stack)
3. [System Architecture & Clean Architecture Principles](#3-system-architecture--clean-architecture-principles)
4. [Solution & Project Folder Structure](#4-solution--project-folder-structure)
5. [The Three-Tier Operational Model & Navigation Architecture](#5-the-three-tier-operational-model--navigation-architecture)
    - 5.1 [Level 1 — Super Admin (Platform Owner)](#51-level-1--super-admin-platform-owner)
    - 5.2 [Level 2 — Company Admin / HR / Finance / Managers](#52-level-2--company-admin--hr--finance--managers)
    - 5.3 [Level 3 — Employee Self-Service (ESS)](#53-level-3--employee-self-service-ess)
    - 5.4 [Complete Admin Navigation & Sidebar Information Architecture](#54-complete-admin-navigation--sidebar-information-architecture)
    - 5.5 [Navigation Map by Tier & Route Protection](#55-navigation-map-by-tier--route-protection)
    - 5.6 [Support Mode, Company Switcher & Tiered Dashboards](#56-support-mode-company-switcher--tiered-dashboards)
6. [Multi-Tenant SaaS Architecture & Plan Licensing](#6-multi-tenant-saas-architecture--plan-licensing)
    - 6.0 [Current Implementation Status](#60-current-implementation-status)
    - 6.1 [Tenancy Hierarchy](#61-tenancy-hierarchy)
    - 6.2 [Data Scope Classification](#62-data-scope-classification)
    - 6.3 [Tenant Context Resolution](#63-tenant-context-resolution-itenantcontext--tenantresolutionmiddleware)
    - 6.4 [Isolation Enforcement Layers (Named Filters, Interceptor, RLS)](#64-isolation-enforcement-layers)
    - 6.5 [Dynamic Tiered Plans & Module License Matrix](#65-dynamic-tiered-plans--module-license-matrix)
    - 6.6 [Seat Cap & Company Cap Enforcement](#66-seat-cap--company-cap-enforcement)
    - 6.7 [Tenant Provisioning](#67-tenant-provisioning-registerorganizationcommand)
    - 6.8 [Tenant Lifecycle & Status Gate](#68-tenant-lifecycle--status-gate)
    - 6.9 [Tenant-Aware Infrastructure](#69-tenant-aware-infrastructure-summary--detail-in-164)
7. [The Interconnected Core HRMS Data Flow](#7-the-interconnected-core-hrms-data-flow)
    - 7.1 [Cross-Module Synchronization Steps](#71-cross-module-synchronization-steps)
8. [Multi-Level Approval State Machine](#8-multi-level-approval-state-machine)
    - 8.1 [7 Core Workflow State Machines](#81-7-core-workflow-state-machines)
    - 8.2 [Transition Rules, Permissions & Rejection Comments](#82-transition-rules-permissions--rejection-comments)
9. [Identity, Authentication & Authorization (PBAC)](#9-identity-authentication--authorization-pbac)
    - 9.1 [JWT, Login & Rotating Refresh Token Architecture](#91-jwt-login--rotating-refresh-token-architecture)
    - 9.2 [Token Claims Payload & `/auth/me` Contract](#92-token-claims-payload--authme-contract)
    - 9.3 [Permission-Based Access Control (PBAC) Policy System](#93-permission-based-access-control-pbac-policy-system)
    - 9.4 [Frontend Route Protection & Element-Level Access (Next.js)](#94-frontend-route-protection--element-level-access-nextjs)
    - 9.5 [Account Lockout & Security Policies](#95-account-lockout--security-policies)
    - 9.6 [Roles, Tenant Ownership & Company Access](#96-roles-tenant-ownership--company-access)
10. [Database Architecture & Data Governance](#10-database-architecture--data-governance)
    - 10.1 [Schema Principles & Governance](#101-schema-principles--governance)
    - 10.2 [Entity Relational Diagrams](#102-entity-relational-diagrams)
11. [Detailed Entity Relational Schemas (All Tables & Columns)](#11-detailed-entity-relational-schemas-all-tables--columns)
    - 11.1 [Platform & Tenancy Tables](#111-platform--tenancy-tables)
    - 11.2 [Identity, PBAC & Security Tables](#112-identity-pbac--security-tables)
    - 11.3 [Organization Hierarchy & Master Tables](#113-organization-hierarchy--master-tables)
    - 11.4 [Employee Master & Lifecycle Tables](#114-employee-master--lifecycle-tables)
    - 11.5 [Recruitment, Pre-Boarding & Onboarding Tables](#115-recruitment-pre-boarding--onboarding-tables)
    - 11.6 [Time, Attendance & Roster Tables](#116-time-attendance--roster-tables)
    - 11.7 [Leave Management Tables](#117-leave-management-tables)
    - 11.8 [Payroll, Compensation & Statutory Tables](#118-payroll-compensation--statutory-tables)
    - 11.9 [Loans, Advances & Expense Tables](#119-loans-advances--expense-tables)
    - 11.10 [Field GPS & Live Tracking Tables](#1110-field-gps--live-tracking-tables)
    - 11.11 [Assets, Tasks & Performance Tables](#1111-assets-tasks--performance-tables)
    - 11.12 [Helpdesk, Documents, Policies & Governance Tables](#1112-helpdesk-documents-policies--governance-tables)
    - 11.13 [AI Assistant, Analytics & Communication Tables](#1113-ai-assistant-analytics--communication-tables)
    - 11.14 [Training & Development Tables](#1114-training--development-tables)
12. [Comprehensive Module Architecture (37 Modules)](#12-comprehensive-module-architecture-37-modules)
13. [API Standards & Response Contracts](#13-api-standards--response-contracts)
14. [Consolidated API Endpoint Catalog (~280+ Endpoints)](#14-consolidated-api-endpoint-catalog-280-endpoints)
15. [Security Architecture & OWASP API Top 10 Mitigation](#15-security-architecture--owasp-api-top-10-mitigation)
16. [Caching, Logging, Exception Handling & Observability](#16-caching-logging-exception-handling--observability)
17. [Cloud Infrastructure, Azure Deployment & Event Bus](#17-cloud-infrastructure-azure-deployment--event-bus)
18. [Phased Implementation Roadmap](#18-phased-implementation-roadmap)
19. [Appendix, Verification Acceptance Plan & Standards Compliance](#19-appendix-verification-acceptance-plan--standards-compliance)

---

## 1. Document Purpose & System Vision

### 1.1 Executive Summary
**Workora** is an enterprise-grade, cloud-native 360° Human Resource Management System (HRMS) and Payroll automation platform. Engineered on **.NET 10**, **Clean Architecture**, **Domain-Driven Design (DDD)**, and **CQRS (MediatR 14)** with a **PostgreSQL 16** shared multi-tenant data store (EF Core 10 + Npgsql) and a **Next.js 15 + React 19 + Tailwind CSS** frontend, Workora translates the functional requirements defined in `Workora_FRD.md` and the tenancy rules in `MultiTenancy_Architecture.md` into a secure, high-performance, and verifiable technical implementation.

Workora delivers an interconnected operational ecosystem where workforce management, time & attendance, leave accruals, statutory compliance, loan recovery, expense claims, and payroll computation operate as a synchronized engine.

```mermaid
flowchart TB
    subgraph SaaS_Platform["Level 1: Workora Platform & Super Admin (FRD Tier 1)"]
        Platform[Platform Owner Portal]
        Tenants[Organizations / Tenants]
        Subs[Subscriptions & Tiered Plans]
        ModLic[Module & License Matrix]
        PlatformConfig[Global Config & Platform Analytics]
        TenantSwitcher[Support Mode — X-Tenant-Id, audited]
    end

    subgraph Tenant_Company["Level 2: Company Admin / HR / Finance / Managers (FRD Tier 2)"]
        CompanySetup[Company Settings, Branches & Hierarchy]
        EmpLifecycle[Employee Master & 360° Lifecycle]
        AttShift[Biometric/GPS Attendance & Rotating Rosters]
        LeaveMgmt[Leave Management & Policy Engine]
        PayrollComp[Payroll, Payheads, Loans, Expenses & Compliance Engine]
        AdvHR[Recruitment, Assets, Tasks, Performance, Helpdesk]
        WorkoraAIAdmin[Workora AI Assistant Admin & Rules]
    end

    subgraph ESS_Layer["Level 3: Employee Self-Service (ESS Web & Mobile) (FRD Tier 3)"]
        ESSPunch[Self GPS/Face/Web Punch & Regularization]
        ESSLeave[Leave Balances, Applications & Approvals]
        ESSSalary[Current Salary, Payslips & Tax Declarations]
        ESSReimburse[Expense Claims & Receipts]
        ESSDesk[Helpdesk, Assets & Task Tracking]
        WorkoraAIESS[Workora AI Natural Language Assistant]
    end

    Platform --> Tenants
    Tenants -->|owns 1..n legal-entity Companies| Tenant_Company
    Tenant_Company --> ESS_Layer
    TenantSwitcher -.->|Audit/Support Context| Tenant_Company
```

### 1.2 Core Scope & System Invariants (FRD Traceability)
- **Scope (FRD 1.2)**: Multi-tenant SaaS governance (tenant onboarding and provisioning, subscriptions, module licensing, seat and company caps, tenant lifecycle); tenant-level HR, attendance, leave, payroll, statutory compliance (India), loans, expenses, field tracking, assets, tasks, performance, helpdesk, documents and policies across **one or more legal-entity companies per tenant**; employee self-service; PBAC access control; strict multi-tenant data isolation; Workora AI assistant.
- **Out of Scope (FRD 1.2)**: Payment gateway collection for SaaS billing (subscriptions are recorded by the platform team), native mobile app store submissions, non-India statutory payroll rules, subdomain-per-tenant routing, database-per-tenant hosting.
- **Tenancy Model (ADR-MT-01, `MultiTenancy_Architecture.md` §2)**: **Platform → Tenant (UI: "Organization", the subscription holder) → Company (legal entity: PAN/TAN/PF/ESIC/PT/GSTIN, own fiscal year and payroll) → Branch → Department → Employee.** A tenant always has at least one company; a company never changes tenant; an employee belongs to exactly one company; a user belongs to at most one tenant (platform users have none).
- **Isolation (ADR-MT-02, NFR-DATA.1)**: One shared PostgreSQL database and schema. Every tenant-owned table carries `tenant_id int NOT NULL` (denormalised onto child tables — filters never depend on joins); company-scoped tables also carry `company_id`. Enforced in four layers: L1 handler rules (no `TenantId` input, `CompanyId` input validated), L2 EF Core 10 **named global query filters**, L3 `TenantStampingInterceptor`, L4 PostgreSQL Row-Level Security (Phase 5). Cross-tenant data leakage is a **Severity-1, release-blocking** defect class.
- **Resolution (ADR-MT-03)**: The tenant comes **only from JWT claims** (`tid`, `cid`) via `TenantResolutionMiddleware` → `ITenantContext`. Email is unique platform-wide. Only platform users may send `X-Tenant-Id` (support mode); the header is ignored and logged for tenant users.
- **Identifiers (ADR-MT-05)**: Internal `int Id` is the PK/FK; only `Guid Uuid` leaves the API (routes, claims, headers). Cross-tenant lookups return **404**, never 403.
- **Identity (FR-03.7 / FR-AC.1)**: `/auth/me` returns database-derived user, tenant (plan, seats, licensed modules), active company, accessible companies, roles, permissions and employee context — no hardcoded roles.

> **Implementation status:** The tenancy model above is the approved target. The code at commit `8494df4` does not yet implement it (no `Tenant` entity, no `tenant_id` column, tenant derived from user → employee → department → company). See §6.0 and `MultiTenancy_Architecture.md` §15 (gap analysis) and §16 (migration plan).

## 2. Technology Stack

| Layer / Concern | Technology | Version | Status | Purpose |
|---|---|---|---|---|
| **Runtime** | .NET | 10.0 | In code | Backend execution framework (`net10.0` in every `.csproj`) |
| **Web API** | ASP.NET Core Web API + `Microsoft.AspNetCore.OpenApi` | 10.0 | In code | REST host, routing, filters, DI |
| **Architecture Style** | Clean Architecture + DDD + CQRS | — | In code | Six projects: Domain, Application, Infrastructure, Persistence, Shared, API |
| **CQRS Mediator** | MediatR | 14.x | In code | Controllers → handlers; pipeline behaviors (Validation, Logging, Transaction) |
| **Database** | PostgreSQL | 16.x | In code | Shared multi-tenant store (one schema, `tenant_id` on tenant rows); RLS in Phase 5 |
| **ORM** | EF Core + Npgsql provider | 10.0 | In code | Migrations, LINQ, interceptors; **named query filters** (`SoftDelete`, `Tenant`, `Company`) are an EF Core 10 feature |
| **Naming Conventions** | EFCore.NamingConventions | 10.0 | In code | `snake_case` table/column names |
| **Authentication** | JWT Bearer + `System.IdentityModel.Tokens.Jwt` | 10.0 / 8.x | In code | Signed access tokens carrying `sub`, `tid`, `cid`, `utype`, roles, permissions, `sv` |
| **Authorization** | ASP.NET Core policy authorization (`PermissionPolicyProvider`) | 10.0 | In code | PBAC `{module}.{action}` + module-licence handler (`[RequiresModule]`) |
| **Validation** | FluentValidation.DependencyInjectionExtensions | 12.x | In code | Validators run by `ValidationBehavior` |
| **Object Mapping** | AutoMapper | 16.x | In code | Entity → DTO profiles per feature |
| **Logging** | NLog.Web.AspNetCore (`nlog.config`) | 6.x | In code | Structured logs; `ScopeContext` carries `UserId`, `TenantId`, `CompanyId`, `SupportMode`, `CorrelationId` |
| **In-Memory Cache** | `Microsoft.Extensions.Caching.Memory` | 10.0 | In code | Fallback / hot reference data |
| **Distributed Cache** | Redis (`Microsoft.Extensions.Caching.StackExchangeRedis`) | 10.0 | In code | Tenant snapshot cache (`tenant:{uuid}`), user company access, tenant-prefixed keys |
| **File Storage** | Cloudinary (`CloudinaryDotNet`) | 1.27.x | In code | Logos, documents; folder `tenants/{tenantUuid}/companies/{companyUuid}/…` |
| **Password Hashing** | BCrypt.Net-Next | 4.x | In code | Password hashing (work factor 12) |
| **Input Sanitization** | HtmlSanitizer + `StringSanitizerJsonConverter` | 9.x | In code | Strips HTML/script from inbound JSON strings |
| **Health Checks** | AspNetCore.HealthChecks.NpgSql | 9.x | In code | `/health` database probe |
| **API Documentation** | Swashbuckle.AspNetCore | 10.x | In code | Swagger/OpenAPI (disabled in Production) |
| **Background Processing** | `BackgroundService` (Quartz.NET optional) | 10.0 | Planned | Tenant-iterating jobs: accruals, biometric sync, expiry alerts, tenant export/purge |
| **PDF Generation** | QuestPDF | — | Planned | Payslips, offer letters, Form 16 behind `IPdfGenerationService` |
| **Excel / CSV** | ClosedXML / CsvHelper | — | Planned | Bulk import/export (muster roll, ECR, bank files) |
| **Message Broker** | Outbox + Azure Service Bus | — | Planned | Integration events carrying `TenantId` header |
| **AI Engine** | Built-in question matching; optional Anthropic Claude (`Anthropic` SDK) | 13.16 | In code | Claude only when `Ai:Anthropic:ApiKey` is set (model `claude-opus-5-5` by default); every lookup runs as the caller inside `ITenantContext` |
| **Frontend** | Next.js (App Router) + React + TypeScript + Tailwind CSS; Zustand, SWR, axios, react-hook-form + zod, Radix UI | 15.x / 19.x / 5.x / 3.4 | In progress in `frontend/workora-web` (Angular app removed) | Web app for Platform console, tenant admin and ESS |
| **Email** | Outbox (`outbound_emails`) sent by `EmailOutboxHostedService` through `IEmailTransport` (System.Net.Mail SMTP, pickup folder or log) | — | In code | Transactional and notification email; per-company sender name, reply-to and wording |
| **SMS** | Outbox (`outbound_sms`) sent by `SmsOutboxHostedService` through `ISmsTransport` (HTTPS JSON to a text message service, folder or log) | — | In code | Notification texts (FR-37.2); one service per installation (`Sms:Delivery`) |
| **Web Push** | RFC 8291 encryption (aes128gcm) and VAPID (RFC 8292) with .NET's own P-256, HKDF and AES-GCM; no package | — | In code | Browser push notifications (FR-37.2); `Push:PublicKey`/`Push:PrivateKey` |
| **Column Encryption** | `System.Security.Cryptography` AES-GCM value converters; no package | — | In code | Bank account, PAN, Aadhaar at rest |
| **Containerization** | Docker (`backend/Dockerfile`, `docker-compose.yml`) | — | In code | Local and hosted runtime |


---

## 3. System Architecture & Clean Architecture Principles

Workora strictly enforces **Clean Architecture** (Robert C. Martin) and **Domain-Driven Design (DDD)** tactical patterns.

```mermaid
flowchart TB
    subgraph External["External Systems & Clients"]
        WebAdmin["Web Admin / HR Dashboard (Next.js + React)"]
        MobileApp["Mobile / ESS (responsive Next.js PWA)"]
        Biometric["Biometric Devices / GPS Loggers"]
        AzureSB["Azure Service Bus (Event Backbone)"]
    end

    subgraph Presentation["API Layer (src/Workora.API)"]
        Controllers["API Controllers (Thin Routers to MediatR)"]
        Middleware["GlobalException, TenantResolution, UserContext & SecurityHeaders Middleware"]
        Swagger["OpenAPI / Swagger Contracts"]
    end

    subgraph ApplicationLayer["Application Layer (src/Workora.Application)"]
        Commands["CQRS Commands & Handlers"]
        Queries["CQRS Queries & Handlers"]
        Validators["FluentValidation Validators"]
        Behaviors["Pipeline Behaviors (Validation, Logging, Tx, Cache)"]
        Interfaces["Service Interfaces (IEmail, IFile, IPdfGenerator, ITenantContext, ICurrentUserService)"]
    end

    subgraph DomainLayer["Domain Layer - Core (src/Workora.Domain)"]
        Entities["Aggregate Roots & Rich Domain Entities"]
        ValueObjects["Value Objects (Money, DateRange, Coordinates, Slabs)"]
        DomainEvents["Domain Events (EmployeeCreated, LeaveApproved, PayrollLocked)"]
        RepoInterfaces["Repository Interfaces (IEmployeeRepository, IPayrollRunRepository)"]
        Enums["Domain Enums (Strongly Typed Statuses & Categories)"]
    end

    subgraph InfrastructureLayer["Infrastructure Layer (src/Workora.Infrastructure)"]
        EmailSvc["Email outbox + SmtpEmailTransport"]
        PdfSvc["QuestPdfService"]
        FileStore["Cloudinary (tenant-folder paths)"]
        RedisSvc["RedisCacheService (t:{tenantUuid}: key prefix)"]
        EventBus["AzureServiceBusPublisher & OutboxProcessor"]
        AIService["WorkoraAiAssistantService"]
    end

    subgraph PersistenceLayer["Persistence Layer (src/Workora.Persistence)"]
        AppDb["AppDbContext & Configurations (IEntityTypeConfiguration)"]
        Repos["Repository Implementations (GenericRepository + Aggregates)"]
        Interceptors["TenantStamping, Auditable & PublishDomainEvents Interceptors + named query filters"]
        Migrations["EF Core PostgreSQL Migrations"]
    end

    External --> Presentation
    Presentation --> ApplicationLayer
    ApplicationLayer --> DomainLayer
    InfrastructureLayer --> ApplicationLayer
    PersistenceLayer --> DomainLayer
    PersistenceLayer --> ApplicationLayer
```

### 3.1 The Dependency Rule & Coding Invariants
- **`Workora.Domain`**: Has **zero** external package or project dependencies. Owns entity models, business invariants, domain events, domain exceptions, enums, value objects, and repository interfaces.
- **`Workora.Application`**: References only `Workora.Domain` and `Workora.Shared`. Contains MediatR Commands/Queries, handlers, validators, DTOs, AutoMapper profiles, and abstractions for external services.
- **`Workora.Persistence`**: References `Workora.Domain` and `Workora.Application`. Implements repository interfaces, manages `AppDbContext`, applies entity type configurations (`IEntityTypeConfiguration<T>`), runs migrations, and configures global query filters.
- **`Workora.Infrastructure`**: References `Workora.Application` and `Workora.Domain`. Implements non-database external services (SMTP email, QuestPDF rendering, Azure Blob storage, Redis caching, Azure Service Bus, AI connectors).
- **`Workora.API`**: The composition root. References `Workora.Application`, `Workora.Infrastructure`, `Workora.Persistence`, and `Workora.Shared`. Controllers only inject `IMediator` and never directly access `DbContext` or repositories.

---

## 4. Solution & Project Folder Structure

```
workora/
├── backend/
│   ├── Workora.slnx
│   ├── Directory.Build.props
│   ├── Directory.Packages.props
│   ├── src/
│   │   ├── Workora.Domain/
│   │   │   ├── Common/              (BaseEntity, AuditableEntity, IDomainEvent, ITenantEntity, ITenantOptional, ICompanyScoped)
│   │   │   ├── Entities/            (Employee, AttendanceRecord, LeaveRequest, PayrollRun, etc.)
│   │   │   ├── ValueObjects/        (Money, DateRange, Address, Coordinates, TaxSlab)
│   │   │   ├── Enums/               (EmploymentStatus, AttendanceStatus, LeaveStatus, LoanStatus, etc.)
│   │   │   ├── Events/              (EmployeeOnboardedEvent, PayrollApprovedEvent, etc.)
│   │   │   ├── Exceptions/          (DomainException, InvalidStateTransitionException, etc.)
│   │   │   └── Interfaces/          (IEmployeeRepository, IPayrollRunRepository, IGenericRepository)
│   │   │
│   │   ├── Workora.Application/
│   │   │   ├── Common/
│   │   │   │   ├── Behaviors/       (ValidationBehavior, LoggingBehavior, TransactionBehavior, CachingBehavior)
│   │   │   │   ├── Interfaces/      (ITenantContext, ITenantContextSetter, ICurrentUserService, ICacheService, IEmailService, IPdfGenerationService)
│   │   │   │   ├── Mappings/        (MappingProfile, Module-specific AutoMapper Profiles)
│   │   │   │   └── Models/          (ApiResponse, PagedResponse, ErrorResponse)
│   │   │   └── Features/            (Vertical Slices by 37 Functional Modules)
│   │   │       ├── SuperAdmin/      (Plans, Organizations = Tenants, Subscriptions, Module Overrides, Support Mode, Platform Metrics)
│   │   │       ├── Tenant/          (Organization profile for TenantAdmin, Support-access log)  [new]
│   │   │       ├── Authentication/  (Login, RefreshToken, SwitchCompany, Password Management, Me)
│   │   │       ├── Users/           (User Provisioning, Roles, Session Management)
│   │   │       ├── Roles/           (Role Management, PBAC Permission Matrix)
│   │   │       ├── Companies/       (Legal entities of the tenant: list/create, active company profile, statutory identifiers, logo)
│   │   │       ├── Branches/        (Branch Master, Geofencing, Timezones)
│   │   │       ├── Departments/     (Hierarchy Tree, Department Heads)
│   │   │       ├── Designations/    (Grades, Levels, Salary Bands)
│   │   │       ├── FinancialYears/  (Fiscal Setup, Year Closure)
│   │   │       ├── Holidays/        (Company/Branch Holiday Calendars)
│   │   │       ├── WeeklyOffs/      (Weekly-off Rules & Branch Assignments)
│   │   │       ├── Employees/       (360° Profile, Encrypted Bank Details, Org Chart)
│   │   │       ├── Recruitment/     (Job Postings, Candidates, Offer Letters, E-Sign)
│   │   │       ├── Onboarding/      (Checklists, Document Verification)
│   │   │       ├── Attendance/      (Punches, Multi-Device Logs, Regularization, Live Status)
│   │   │       ├── Shifts/          (Shift Master, Rotating Rosters, Swaps)
│   │   │       ├── Leave/           (Types, Balances, Accrual Job, Requests, Calendar)
│   │   │       ├── Payroll/         (Payheads, Salary Structures, Batch Run, Locking, Payslips)
│   │   │       ├── Compliance/      (EPF ECR, ESIC Return, PT Slabs, Form 16, Tax Declarations)
│   │   │       ├── Loans/           (Applications, Amortization Schedule, EMI Payroll Recovery)
│   │   │       ├── Expenses/        (Claims, Multi-level Approval, Payroll Reimbursement)
│   │   │       ├── FieldTracking/   (Live GPS Map, Client Visits, Distance KM Computation)
│   │   │       ├── Assets/          (Master, Allocation, Return on Offboarding, Maintenance)
│   │   │       ├── Tasks/           (Operational Boards, SLA Tracking, My Tasks)
│   │   │       ├── Performance/     (Cycles, OKR/KPI Goals, Self/Manager Reviews, Ratings)
│   │   │       ├── Helpdesk/        (Tickets, Categories, Threaded Comments, SLA Closure)
│   │   │       ├── Documents/       (Secure Upload, Category Tagging, Expiry Alerts)
│   │   │       ├── Policies/        (Versioned Publishing, Mandatory Digital E-Sign)
│   │   │       ├── Notifications/   (In-App, Push, Email, Log Center)
│   │   │       ├── WorkoraAI/       (Natural Language Assistant, Intent Routing, Scoped Retrieval)
│   │   │       ├── Reports/         (Headcount, Attrition, Payroll Cost, Dynamic Excel Export)
│   │   │       ├── AuditLogs/       (Immutable Audit Trail, Entity Change Diffs)
│   │   │       ├── Training/        (Training Programs, Course Enrollments)
│   │   │       └── Dashboard/       (3-Tier KPIs & Analytics)
│   │   │
│   │   ├── Workora.Infrastructure/
│   │   │   ├── Email/               (EmailDeliverySettings, SmtpEmailTransport, LogEmailTransport)
│   │   │   ├── FileStorage/         (LocalFileStorageService, AzureBlobStorageService)
│   │   │   ├── Pdf/                 (QuestPdfPayslipGenerator, QuestPdfOfferGenerator)
│   │   │   ├── Caching/             (MemoryCacheService, RedisCacheService)
│   │   │   ├── Messaging/           (AzureServiceBusPublisher, OutboxProcessorJob)
│   │   │   ├── AI/                  (WorkoraAiEngine, IntentClassifier, ContextRetriever)
│   │   │   └── BackgroundJobs/      (BiometricSyncJob, LeaveAccrualJob, PayrollBatchJob, ExpiryAlertJob)
│   │   │
│   │   ├── Workora.Persistence/
│   │   │   ├── AppDbContext.cs      (convention-based named filters: SoftDelete / Tenant / Company)
│   │   │   ├── QueryFilters.cs      (filter name constants)
│   │   │   ├── Configurations/      (IEntityTypeConfiguration<T> per entity)
│   │   │   ├── Repositories/        (GenericRepository, EmployeeRepository, PayrollRepository, etc.)
│   │   │   ├── Interceptors/        (TenantStampingInterceptor, AuditableEntityInterceptor, PublishDomainEventsInterceptor, TenantConnectionInterceptor [P5])
│   │   │   ├── Migrations/          (EF Core PostgreSQL migration snapshots)
│   │   │   └── Seeders/             (PermissionSeeder, RoleSeeder, StatutorySlabSeeder)
│   │   │
│   │   ├── Workora.Shared/
│   │   │   ├── Responses/           (ApiResponse<T>, PagedResponse<T>, ErrorResponse)
│   │   │   ├── Constants/           (Messages, Logging, Authorization, Errors, Infrastructure, Domain)
│   │   │   ├── Guards/              (Guard.AgainstNull, Guard.AgainstNegative)
│   │   │   └── Extensions/          (DateTimeExtensions, QueryableExtensions)
│   │   │
│   │   └── Workora.API/
│   │       ├── Controllers/v1/      (34+ Thin API Controllers)
│   │       ├── Middleware/          (GlobalExceptionMiddleware, TenantResolutionMiddleware, UserContextMiddleware, SecurityHeadersMiddleware, RequestResponseLoggingMiddleware)
│   │       ├── Program.cs           (Composition Root, DI Registrations, Pipeline Setup)
│   │       └── appsettings.json
│   │
│   └── tests/
│       ├── Workora.UnitTests/       (Handler, Validator, and Domain Invariant Tests)
│       ├── Workora.API.IntegrationTests/(End-to-end API tests; Tenancy/ isolation suite AC-MT-01…14)
│       └── Workora.ArchitectureTests/ (NetArchTest rules: entity scope markers, IgnoreQueryFilters usage, no TenantId in DTOs)
```

---

## 5. The Three-Tier Operational Model & Navigation Architecture

Workora enforces a strict three-tier operational hierarchy defined in FRD Section 2.2 and Section 4:

```mermaid
graph LR
    subgraph Level1["Level 1: Platform / Super Admin (FRD Tier 1)"]
        L1_1[Organization Onboarding]
        L1_2[Subscription & Plans]
        L1_3[Module Licensing]
        L1_4[Platform Analytics]
        L1_5[Support Mode — X-Tenant-Id]
    end

    subgraph Level2["Level 2: Company Admin / HR / Finance (FRD Tier 2)"]
        L2_1[Company & Branch Setup]
        L2_2[Employee Master & 360° Lifecycle]
        L2_3[Shift & Biometric Attendance]
        L2_4[Leave Policies & Approvals]
        L2_5[Payroll, Loans, Expenses & Compliance]
        L2_6[Assets, Tasks, Performance, Helpdesk]
    end

    subgraph Level3["Level 3: Employee Self-Service (ESS) (FRD Tier 3)"]
        L3_1[GPS / Face Self-Attendance]
        L3_2[Apply Leaves & Regularization]
        L3_3[View / Download Payslips]
        L3_4[Expense Claims & Receipts]
        L3_5[Loan / Advance Requests]
        L3_6[Workora AI Assistant]
    end

    Level1 --> Level2
    Level2 --> Level3
```

### 5.1 Level 1 — Super Admin (Platform Owner)
- **Actor (FRD 2.2)**: Workora platform owner/operator.
- **Responsibilities**: Onboard, suspend, and reactivate tenant organizations; define subscription plans and module licensing; view platform-wide analytics and audit logs; enter any tenant for support via **Support Mode** (`X-Tenant-Id` header, read-only by default, always audited — `FR-AC.5`, §5.6).
- **Authorization**: Governed by the `SuperAdmin` role and `superadmin.*` permissions. Only Global Super Admin accounts have platform-wide visibility across all tenant organizations (`FR-AC.4`).

### 5.2 Level 2 — Company Admin / HR / Finance / Managers
- **Actor (FRD 2.2)**: Tenant-side administrators and people managers.
- **Responsibilities**: Configure their own company (branches, departments, shifts, leave policy); manage employees end-to-end; approve leave, regularization, expense, loan, and payroll workflows; run and lock payroll; view statutory compliance reports.
- **Scoping (FR-AC.3 / FR-AC.12)**: Strictly scoped to their own tenant (`tid` claim) and to the companies granted in `user_company_access`; the **active company** (`cid` claim) drives company-level screens (payroll, statutory, dashboard). Enforced server-side by EF Core named query filters (`Tenant`, `Company`) and the `TenantStampingInterceptor`. Non-platform users can never view or mutate another tenant's data; cross-tenant lookups return 404.
- **Tenant owner**: Every tenant has at least one `TenantAdmin` (organization owner) who manages the organization profile, companies, user company access and sees plan/seat usage.

### 5.3 Level 3 — Employee Self-Service (ESS)
- **Actor (FRD 2.2)**: Every onboarded employee.
- **Responsibilities**: Self punch attendance (GPS geofenced / selfie / web); apply for and track leave; view/download payslips; submit expense claims and loan requests; view assigned assets and tasks; acknowledge policies; use the Workora AI assistant.
- **Scoping**: Restricted to `/api/v1/.../me` endpoints and records owned by the authenticated caller.

### 5.4 Complete Admin Navigation & Sidebar Information Architecture

The administration navigation blueprint strictly mirrors FRD Appendix B:

```text
WORKORA ENTERPRISE ADMIN NAVIGATION
│
├── 📊 1. Dashboard
│   ├── Real-time Workforce Presence (Present, Absent, On Leave, Late)
│   ├── Monthly Payroll Cost & Disbursal Metrics
│   ├── Actionable Pending Approvals (Leaves, Regularizations, Expenses, Loans)
│   └── Visual Attendance Trends & Shift Coverage
│
├── 🏢 2. Organization Master
│   ├── Company Profile & Statutory Identifiers (CIN, GSTIN, PAN, TAN)
│   ├── Branches & Regional Work Locations (Geofencing & Timezone)
│   ├── Departments & Sub-Departments (Hierarchy Tree)
│   ├── Designations, Job Bands & Salary Grades
│   └── Organization Settings & Fiscal Year
│
├── 👥 3. Employee Directory
│   ├── All Employees (Advanced Search, Filters, Org Chart)
│   ├── Add Employee (Single & Bulk Excel/CSV Import)
│   ├── Employee 360° Profile & Digital Files
│   ├── Employment History, Promotions & Transfers
│   └── Lifecycle Management (Probation, Confirmation, Notice, Exit)
│
├── 🎯 4. Recruitment & Pre-Boarding
│   ├── Job Postings & Open Requisitions
│   ├── Candidate Pipeline & Interview Schedules
│   ├── Digital Offer Letters (QuestPDF Generation + Link Delivery)
│   ├── Pre-boarding Portal (Document Upload: Aadhaar, PAN, Education)
│   └── Joining Checklists & Automated Workflows
│
├── 🚀 5. Onboarding
│   ├── Pending Verification (HR Document Review)
│   ├── In-Progress Asset/Account Allocation (IT, Email, ID Card)
│   └── Completed Joinings & Auto-Master Sync
│
├── ⏱️ 6. Attendance & Time Tracking
│   ├── Real-time Live Attendance Dashboard
│   ├── Daily Attendance Grid & Biometric Multi-Punch Logs
│   ├── Monthly Muster Roll & Attendance Registers
│   ├── Late Coming & Early Going Analytics
│   ├── Absence & Loss of Pay (LOP) Tracking
│   ├── Attendance Regularization Requests & Approvals
│   ├── Geo-Tracking & Geofenced Punch Radius
│   └── Biometric Hardware Devices & Integration Gateway
│
├── 🔄 7. Shifts & Rotating Rosters
│   ├── Shift Masters (Shift A, Shift B, Night Shift C, Flexible)
│   ├── Rotating Monthly Roster Planning (Factory & Office)
│   ├── Weekly Off Rules & Rotational Offs
│   └── Holiday Calendars (Company-wide & Branch-specific)
│
├── 🌴 8. Leave Management
│   ├── Leave Types Master (CL, PL, SL, Comp-Off, Maternity, LWP)
│   ├── Leave Accrual & Carryover Policy Engine
│   ├── Employee Leave Balances & Annual Ledgers
│   ├── Leave Applications & Multi-Tier Approvals
│   └── Team Leave Calendar & Availability Matrix
│
├── 💰 9. Payroll Core & Compensation
│   ├── Salary Structures & Customizable Payheads (Earnings & Deductions)
│   ├── CTC Calculator & Compensation Templates
│   ├── Salary Revisions, Increment History & Effective Dates
│   ├── Monthly Payroll Run Processing (Select Branch / Employees)
│   ├── Multi-Tier Payroll Approvals (HR -> Finance -> Leadership)
│   ├── Itemized Payslips (QuestPDF Generation & Batch ZIP Export)
│   ├── Bank Disbursement Files (NEFT / RTGS Formats)
│   └── Payroll Audit Registers & Historical Runs
│
├── 💳 10. Loans & Salary Advances
│   ├── Advance / Loan Applications
│   ├── HR & Finance Approval Chain
│   ├── Amortization Schedule & Monthly EMI Calculator
│   └── Automatic Monthly Payroll Recovery Ledger
│
├── ⌛ 11. Overtime (OT) Engine
│   ├── Overtime Calculation Rules (Single / Double Slabs)
│   ├── Employee OT Requests & Biometric Trigger Logs
│   ├── Manager OT Approval Chain
│   └── Monthly OT Pay Registers
│
├── 🧾 12. Expenses & Reimbursements
│   ├── Expense Categories (Travel, Lodging, Meals, Fuel, Stationery)
│   ├── Claim Submissions with Bill & Invoice Uploads
│   ├── Multi-Tier Approval (Manager -> Finance)
│   ├── Automated Payroll Reimbursement Settlement
│   └── Expense Utilization & Audit Reports
│
├── ⚖️ 13. Statutory Compliance (India Regulations)
│   ├── Employee Provident Fund (EPF / EPS / EDLI ECR `.txt` Export)
│   ├── Employee State Insurance (ESIC Monthly Return `.csv` Export)
│   ├── Professional Tax (PT Slabs & State-wise Statements)
│   ├── Income Tax TDS (Old vs New Regime u/s 115BAC)
│   ├── Tax Declaration Proofs & HRA Verification
│   ├── Gratuity Slabs & Provisions
│   └── Statutory Bonus Calculations (8.33% to 20%)
│
├── 💻 14. Asset Management
│   ├── Asset Master & Category Inventory (Hardware, Software, Vehicles)
│   ├── Employee Asset Allocation & Acknowledgment
│   ├── Return & Inspection during Offboarding
│   └── Maintenance & Depreciation Logs
│
├── 📍 15. Field Tracking & Client Visits
│   ├── Real-time Field Agent Live GPS Map
│   ├── Client Site Visits (Check-In, Geotag, Address)
│   ├── Check-Out with Travel Distance (KM), Notes & Signature
│   └── Travel Allowance & Route Reports
│
├── 📈 16. Performance Management
│   ├── Performance Cycles & Evaluation Periods
│   ├── OKR & KPI Goal Setting
│   ├── Self-Review & Manager Review Forms
│   └── 360° Ratings, Bell Curve Calibration & History
│
├── 📋 17. Task Management
│   ├── Operational Tasks Board (ToDo, InProgress, InReview, Done)
│   ├── My Tasks (Assigned to Authenticated Employee)
│   ├── Team Tasks & Delegated Assignments
│   └── SLA & Deadline Tracking
│
├── 🎫 18. HR & IT Helpdesk
│   ├── Support Ticket Creation (Payroll, Attendance, IT, HR Policy)
│   ├── Support Agent Assignment & Priority Management
│   ├── Discussion Threads & File Attachments
│   └── Resolution Verification & SLA Closure
│
├── 📁 19. Documents Hub
│   ├── Central HR Templates & Policy Documents
│   ├── Digital Letters (Appointment, Confirmation, Relieving)
│   ├── Employee Document Vault (KYC, Education, Experience)
│   └── Expiry Tracking Engine (Visas, Passports, Driving Licenses)
│
├── 📜 20. Policies & Governance
│   ├── Company Handbook & Code of Conduct
│   ├── Versioned Policy Publishing
│   ├── Employee Digital E-Sign Acknowledgments
│   └── Compliance Audit Reports
│
├── 📊 21. Reports & Analytics Engine
│   ├── Headcount, Gender Ratio & Attrition Reports
│   ├── Attendance Muster & Late-coming Reports
│   ├── Payroll Summary & Cost Trend Analysis
│   ├── Leave Utilization & Balance Reports
│   ├── Statutory Filing Reports
│   └── Dynamic Custom Report Builder & Excel Export
│
├── 🔔 22. Notifications Hub
│   ├── In-App Notification Center
│   ├── Push Notifications (Mobile ESS)
│   └── Email & SMS Notification Templates
│
├── 🤖 23. Workora AI Assistant
│   ├── Conversational Natural Language Assistant
│   ├── Attendance & Leave Balance Q&A
│   ├── Policy Inquiries & Payslip Retrieval
│   └── Intent-Based HR Action Triggering
│
└── ⚙️ 24. System Settings & Administration
    ├── User Accounts & Multi-Tenant Access
    ├── Roles & Permission Matrix (PBAC)
    ├── Multi-Level Approval Workflow Configurations
    ├── Third-Party Hardware & API Integrations
    ├── Immutable System Audit Logs (Who, What, When, IP)
    └── Global System Preferences
```

### 5.5 Navigation Map by Tier & Route Protection

Per FRD Section 4.1 (`FR-AC.6`, `FR-AC.9`):

| Tier | Sidebar Sections Visible | Route Guard Policy |
|---|---|---|
| **Super Admin** | SuperAdmin Console · Platform Users · Global Audit Trail · System Settings · Platform Roles · Plans & Modules · Support Mode picker | `superadmin.access` |
| **Company Admin / HR / Manager** | Dashboard · Organization · Employee · Recruitment/Pre-Boarding · Onboarding · Attendance · Shift & Roster · Leave · Payroll · Loans & Advances · Overtime · Expense · Compliance · Assets · Visit/Field · Performance · Tasks · Helpdesk · Documents · Reports · Notifications · AI Assistant · Settings | `{module}.{action}` policy checks |
| **Employee (ESS)** | Dashboard (Punch Clock, Leave Balance, Latest Payslip) · My Attendance · My Leaves · My Salary · My Expenses · My Loans · My Documents · My Assets · My Tasks · Helpdesk · Policies · AI Assistant · Account Security | `authenticated` / ESS policy |

- **FR-AC.7 Enforcement**: A user who attempts direct URL navigation to a route they are not authorized for is immediately redirected to their dashboard with a denial notification; no partial data is rendered.
- **FR-AC.8 Element-Level Access Components**: React wrapper components (`<Can permission="module.action">`, `<HasRole role="RoleName">`, `<HasModule module="PAYROLL">`, `<PlatformOnly>`) and hooks (`usePermission`, `useModule`) ensure unauthorized buttons and panels are completely removed from the DOM.

### 5.6 Support Mode, Company Switcher & Tiered Dashboards

- **Support Mode (FR-AC.5, spec §7)** — replaces the earlier "Tenant Context Switcher" / `X-Tenant-Override` design:

| Mode | How | Data visible | Writes |
|---|---|---|---|
| Platform scope | Platform user, no header | Platform tables; tenant data only via `Features/SuperAdmin` handlers that call `IgnoreQueryFilters([QueryFilters.Tenant])` explicitly (tenant list, aggregates) | Platform tables only |
| Support mode — read | `X-Tenant-Id: <tenantUuid>` (+ optional `X-Company-Id`) and permission `superadmin.tenant.support` | Exactly what that tenant's `TenantAdmin` sees | Rejected `403 SUPPORT_MODE_READ_ONLY` |
| Support mode — write | Same headers + `superadmin.tenant.write` + `X-Support-Reason: <text>` | Same | Allowed; each write audited with `impersonated_by_user_id` and reason |

  - Support access writes an `audit_logs` row (`action = SupportAccess`) once per tenant per 30 minutes plus one per write; the tenant's `TenantAdmin` can read it at `GET /api/v1/tenant/support-access-log`.
  - Bank details and document files stay hidden in support mode unless the platform user also holds `superadmin.tenant.sensitive`.
  - `X-Tenant-Id` / `X-Company-Id` sent by a **tenant** user are ignored and logged as a security event.
- **Company Switcher**: Tenant users with access to several companies switch with `POST /api/v1/auth/switch-company { companyUuid }`, which re-issues the token pair with a new `cid`. There is no header-based company switching for tenant users.
- **Topbar Indicator (FR-AC.10)**: Organization name, active company short code (with switcher when more than one), colour-coded role badge (`Super Admin`, `Tenant Admin`, `HR Admin`, `Finance Manager`, `Manager`, `Employee`) and, in support mode, a persistent "Viewing as <Organization> — read-only" banner.
- **Tiered Dashboard Landing Pages (FR-AC.11)**:
  - **Super Admin**: Platform KPIs — tenants by status, seats sold vs used, MRR, active subscriptions, trials expiring, system health.
  - **Tenant Admin / HR**: Active-company KPIs (headcount, today's attendance, payroll run status, pending approvals) with an "All companies" toggle for users who have access to more than one company; plan usage card (seats, companies, modules).
  - **Employee (ESS)**: Personal punch card, leave balance cards, latest payslip, assigned tasks, pending requests.

---

## 6. Multi-Tenant SaaS Architecture & Plan Licensing

> **Canonical source:** `MultiTenancy_Architecture.md` v1.0. This section summarises it for implementers; on any conflict the spec wins.

### 6.0 Current Implementation Status

> **The code at commit `8494df4` (2026-12-03) does not yet implement this section.** Today there is no `Tenant` entity and no `tenant_id` column; 17 of 53 entities carry `CompanyId` (`Employee` does not); `User` has no tenant/company link; `TenantResolutionService` derives the company by walking user → employee → department/branch → company and finally by **matching the company email domain**, returning `-1` when nothing matches; filters are soft-delete only; JWT carries no tenant claims; roles are global. The full gap list (G-01…G-16) is in spec §15 and the phased migration (P0–P5) in spec §16 and §18 below. Treat everything in this section as the **target** that every new PR must move towards.

### 6.1 Tenancy Hierarchy

```mermaid
flowchart TD
    P[Platform — Workora] --> T1[Tenant / Organization: Acme Group]
    P --> T2[Tenant / Organization: Beta Textiles]
    T1 --> S1[TenantSubscription → SubscriptionPlan + PlanModules]
    T1 --> C1[Company: Acme Industries Pvt Ltd]
    T1 --> C2[Company: Acme Logistics LLP]
    C1 --> B1[Branch] --> D1[Department] --> E1[Employee]
    T1 --> U1[Users — access C1, C2 or both via user_company_access]
    T2 --> C3[Company: Beta Textiles Pvt Ltd]
```

| Rule | Statement |
|---|---|
| MT-H-01 | Every tenant has at least one company (created during provisioning). |
| MT-H-02 | A company belongs to exactly one tenant for life. |
| MT-H-03 | An employee belongs to exactly one company. Moving between companies of a tenant = exit + rehire (new `Employee`, linked by `PreviousEmployeeId`) because PF/ESIC/TDS are per legal entity. |
| MT-H-04 | A user belongs to at most one tenant; platform users have `tenant_id = NULL`. |
| MT-H-05 | Subscription, seat limit, company limit and licensed modules are held at tenant level and shared by all its companies. |

### 6.2 Data Scope Classification

Every entity has exactly one scope (full per-entity table in spec §3.1; new entities must be added there and to the architecture-test allow-list).

| Scope | Marker interface(s) | Filter | Columns | Entities |
|---|---|---|---|---|
| **Platform** | — | soft delete | no `tenant_id` | `Tenant`, `SubscriptionPlan`, `PlanModule`, `Permission`, `PlatformSetting`, `PlatformBroadcast` |
| **Platform-or-Tenant** | `ITenantOptional` | `tenant_id IS NULL OR tenant_id = @tid` | `tenant_id NULL` | `SystemSetting`, `User`, `Role`, `RolePermission`, `UserRole` (platform roles), `RefreshToken`, `PasswordResetToken`, `AuditLog`, `LoginAuditLog` |
| **Tenant** | `ITenantEntity` | `tenant_id = @tid` | `tenant_id NOT NULL` | `TenantSubscription`, `TenantModuleOverride`, `Company`, `UserCompanyAccess`, `Notification`, `Designation` |
| **Company** | `ITenantEntity` + `ICompanyScoped` | `tenant_id = @tid AND company_id IN @allowedCompanies` | `tenant_id`, `company_id` NOT NULL | `Branch`, `Department`, `Employee`, `FinancialYear`, `Holiday`, `LeaveType`, `Shift`, `SalaryStructure`, `PayrollRun`, `Asset`, `Document`, `Policy`, `HelpdeskTicket`, `TaskItem`, `TrainingProgram`, `JobPosting`, `OnboardingChecklist`, `Appraisal`, `Candidate` (copies the posting's company), planned tables (`Payhead`, `WeeklyOffPolicy`, `SalaryRevision` and others listed in spec §3.1), and all employee-child tables (`AttendanceRecord`, `AttendanceCorrection`, `EmployeeBankDetail`, `EmployeeEmergencyContact`, `EmployeeEmploymentHistory`, `EmployeeOnboarding`, `EmployeeSalaryAssignment`, `EmployeeShiftAssignment`, `ExpenseClaim`, `FieldVisit`, `FieldGpsPing`, `LeaveBalance`, `LeaveRequest`, `LeaveApproval`, `LoanRecord`, `LoanEmiSchedule`, `OvertimeRequest`, `HelpdeskTicketComment`), and the candidate-child tables `Interview`, `JobOffer`, `CandidateNote` (company through the candidate, same-tenant FKs) |

**MT-S-01 — denormalise `tenant_id` (and `company_id`) onto child tables**, copied from the parent on insert. A filter must never need a join.

### 6.3 Tenant Context Resolution (`ITenantContext` + `TenantResolutionMiddleware`)

```csharp
// Workora.Application/Common/Interfaces/ITenantContext.cs
public interface ITenantContext
{
    int? TenantId { get; }                 // null for platform users outside support mode
    Guid? TenantUuid { get; }
    int? CompanyId { get; }                // active company (cid)
    Guid? CompanyUuid { get; }
    IReadOnlyCollection<int> AllowedCompanyIds { get; }
    TenantStatus? TenantStatus { get; }
    bool IsPlatformUser { get; }
    bool IsSupportMode { get; }
    bool IsSupportWriteAllowed { get; }
    bool HasTenant => TenantId.HasValue;
}
public interface ITenantContextSetter { void Set(TenantContextSnapshot snapshot); }  // middleware, job runner, tests only
```

`ITenantContext` **replaces** `ITenantResolutionService`; handlers read it and never compute the tenant themselves.

```mermaid
sequenceDiagram
    autonumber
    participant C as Next.js Client
    participant Auth as JwtBearer
    participant MW as TenantResolutionMiddleware
    participant Cache as Redis (tenant:{uuid}, user:{sub}:companies)
    participant DB as PostgreSQL
    participant H as MediatR Handler
    participant EF as AppDbContext (named filters)

    C->>Auth: Bearer JWT (+ X-Tenant-Id if platform user)
    Auth-->>MW: ClaimsPrincipal (sub, tid, cid, utype, sv)
    alt utype = tenant
        MW->>Cache: get tenant:{tid}
        Cache-->>MW: miss
        MW->>DB: tenant + current subscription + effective modules
        MW->>Cache: set (TTL 5 min)
        MW->>MW: cid ∈ allowed companies? else 403 COMPANY_ACCESS_DENIED
        MW->>MW: tenant status gate (§6.8)
    else utype = platform with X-Tenant-Id
        MW->>MW: require superadmin.tenant.support → support mode
    else platform without header
        MW->>MW: TenantId = null (platform scope)
    end
    MW->>MW: ITenantContextSetter.Set(...) + NLog ScopeContext(TenantId, CompanyId)
    MW->>H: continue (UseAuthorization → module + permission checks)
    H->>EF: query
    EF->>DB: ... WHERE tenant_id = @tid AND company_id = ANY(@allowed) AND NOT is_deleted
```

Pipeline order: `UseAuthentication()` → `TenantResolutionMiddleware` → `UseAuthorization()` → controllers. Rules MT-R-01…05 (spec §4.3): unknown `tid` → `401 TENANT_NOT_FOUND`; `cid` not allowed → `403 COMPANY_ACCESS_DENIED`; status gate; tenant-sent override headers ignored + logged; anonymous endpoints (`/auth/login`, `/auth/forgot-password`, `/health`, biometric push) set context themselves from the loaded record.

### 6.4 Isolation Enforcement Layers

| Layer | Mechanism | Project |
|---|---|---|
| **L1** | Handlers never accept `TenantId`; any `CompanyId`/`CompanyUuid` input is validated against `AllowedCompanyIds`; every referenced FK entity is loaded through the filtered context; not-found and cross-tenant both → **404**. | Application |
| **L2** | EF Core 10 **named global query filters** `SoftDelete`, `Tenant`, `Company`, applied by convention in `AppDbContext.OnModelCreating` from the marker interfaces. | Persistence |
| **L3** | `TenantStampingInterceptor` stamps and guards `tenant_id` / `company_id` on `SaveChanges`. | Persistence |
| **L4** | PostgreSQL Row-Level Security keyed on `app.tenant_id` session variable (Phase P5). | Database |

**L2 — named query filters**

```csharp
foreach (var et in modelBuilder.Model.GetEntityTypes())
{
    var t = et.ClrType;
    if (typeof(ISoftDeletable).IsAssignableFrom(t))
        modelBuilder.Entity(t).HasQueryFilter(QueryFilters.SoftDelete, BuildSoftDeleteFilter(t));
    if (typeof(ITenantEntity).IsAssignableFrom(t))
        modelBuilder.Entity(t).HasQueryFilter(QueryFilters.Tenant,
            BuildFilter<ITenantEntity>(t, e => _tenant.BypassTenantFilter || e.TenantId == _tenant.TenantId));
    if (typeof(ICompanyScoped).IsAssignableFrom(t))
        modelBuilder.Entity(t).HasQueryFilter(QueryFilters.Company,
            BuildFilter<ICompanyScoped>(t, e => _tenant.BypassCompanyFilter || _tenant.AllowedCompanyIds.Contains(e.CompanyId)));
    if (typeof(ITenantOptional).IsAssignableFrom(t))
        modelBuilder.Entity(t).HasQueryFilter(QueryFilters.Tenant,
            BuildFilter<ITenantOptional>(t, e => _tenant.BypassTenantFilter || e.TenantId == null || e.TenantId == _tenant.TenantId));
}
```

- The per-configuration `builder.HasQueryFilter(x => !x.IsDeleted)` calls that exist today are **removed** — an unnamed filter would replace the named ones.
- `BypassTenantFilter` is true only for a platform user **outside** support mode.
- `IgnoreQueryFilters([QueryFilters.Tenant])` is allowed only in `Features/SuperAdmin/**`, `Features/Platform/**`, seeders, migrations and the login handler (enforced by architecture test).
- The company filter admits **all allowed companies**. Handlers that operate on "the current company" (payroll run, statutory exports, company dashboard) add `.Where(x => x.CompanyId == _tenant.CompanyId)` explicitly.
- Raw SQL is not filtered by EF: it must include `tenant_id = {_tenant.TenantId}` and be reviewed. `ExecuteUpdate/ExecuteDelete` are filtered but bypass the interceptor and must never change `tenant_id`/`company_id`.

**L3 — `TenantStampingInterceptor`**

| Entry state | Condition | Action |
|---|---|---|
| Added | `ITenantEntity.TenantId == 0` | `AssignTenant(_tenant.TenantId)`; no tenant in context → `TenantContextMissingException` (500 `TENANT_CONTEXT_MISSING`) |
| Added | `TenantId != _tenant.TenantId` | `CrossTenantWriteException` (500 `CROSS_TENANT_WRITE`, security alert) |
| Added | `ICompanyScoped.CompanyId ∉ AllowedCompanyIds` | `ForbiddenException(COMPANY_ACCESS_DENIED)` |
| Modified | `TenantId`/`CompanyId` changed | `CrossTenantWriteException`; properties forced unmodified |
| Any | support mode without write permission | `ForbiddenException(SUPPORT_MODE_READ_ONLY)` |

Interceptor order: `TenantStampingInterceptor` → `AuditableEntityInterceptor` → `PublishDomainEventsInterceptor`. As built (2026-12-04): `PublishDomainEventsInterceptor` → `TenantStampingInterceptor` → `UserAccessCacheInterceptor` → `AuditTrailInterceptor` (stamps and timestamps are set in `AppDbContext.SaveChangesAsync`).

As built (2026-12-08), sign-in alerts: `LoginCommandHandler` calls `ISignInAlerts.AccountLockedAsync` when the attempt it records locks the account (`SignInLimits.MaxFailedAttempts` = 5, `LockoutMinutes` = 15), before the save. `SignInAlerts` (Application, `Features/AuditLogs/Common`) reads the watchers through `ISignInAlertReader` (Persistence; every query names the tenant, since sign-in runs as the system): active users of the tenant whose roles grant `audit.view`, the locked user left out, and the company (the user's employee's, else the tenant's first). It adds one `Alert` notification per watcher stamped with the tenant (link `/app/audit?tab=signins`), queues `EmailKind.Notification` emails when that company's `notifications.email` is on, and always queues `EmailKind.AccountLocked` (Workora's wording, not editable) to the user; outbox rows are stamped with the tenant. Errors are logged and swallowed. `AuditRules` no longer treats `User.FailedLoginAttempts` and `LockoutEnd` as noise, so an unlock or a password reset by a person is in the trail (sign-ins run as the system and are not audited).

**L4 — Row-Level Security (Phase P5)**

```sql
ALTER TABLE employees ENABLE ROW LEVEL SECURITY;
CREATE POLICY tenant_isolation ON employees
  USING (tenant_id = current_setting('app.tenant_id', true)::int)
  WITH CHECK (tenant_id = current_setting('app.tenant_id', true)::int);
```

`TenantConnectionInterceptor` runs `set_config('app.tenant_id', @tid, false)` on every `ConnectionOpened` (safe with pooling). The API connects as `workora_app` (RLS enforced); migrations and platform jobs use `workora_platform` (`BYPASSRLS`). See §17.

As built (2026-12-07): `AddTenantHardening` put the policy on every table that had `tenant_id` then. A table created later gets it from its own migration through `migrationBuilder.AddTenantIsolation("table")` (`TenantIsolationMigrations`, with `DropTenantIsolation` for `Down`); the architecture test `Every_tenant_table_gets_row_level_security` reads each later migration's operations and fails when a table created with `tenant_id` never gets a `tenant_isolation` policy. Eleven tables added between 2026-12-04 and 2026-12-07 had been left without it (`asset_repairs`, `employee_exit_items`, `employee_exits`, `leave_encashments`, `payheads`, `policy_versions`, `salary_arrears`, `salary_revisions`, `saved_reports`, `shift_swaps`, `weekly_off_policies`); migration `AddMissingRowLevelSecurity` adds it. The tenant query filters (L3) had kept tenants apart on them in the meantime.

### 6.5 Dynamic Tiered Plans & Module License Matrix

Evaluation chain per request (`FR-01.1` – `FR-01.4`):
$$\text{Authenticated} \rightarrow \text{Tenant resolved \& status OK} \rightarrow \text{Module licensed} \rightarrow \text{Permission policy} \rightarrow \text{Handler}$$

```mermaid
flowchart LR
    A[Incoming API Request] --> B{Authenticated?}
    B -->|No| C[401 Unauthorized]
    B -->|Yes| T{Tenant resolved & status allows?}
    T -->|Suspended| T1[403 TENANT_SUSPENDED]
    T -->|Expired / grace over, write| T2[402 SUBSCRIPTION_EXPIRED]
    T -->|Yes| H{Module in effective plan?}
    H -->|No| I[403 MODULE_NOT_LICENSED]
    H -->|Yes| D{Has permission policy?}
    D -->|No| E[403 Forbidden]
    D -->|Yes| J[MediatR pipeline → handler]
```

- **Model**: `subscription_plans` (catalogue, `max_employees`, `max_companies`, `trial_days`) → `plan_modules (plan_id, module_code)`; `tenant_subscriptions` (one `is_current` row per tenant: status, dates, `grace_until`, `seat_limit`, `company_limit`); `tenant_module_overrides (tenant_id, module_code, is_enabled)`.
- **Effective modules** = plan modules ∪ enabled overrides − disabled overrides; cached in the `tenant:{uuid}` snapshot and returned by `/auth/me` so the React (Next.js) sidebar hides unlicensed modules.
- **Enforcement**: controllers declare `[RequiresModule(ModuleCodes.Payroll)]` at class level; `ModuleLicenseAuthorizationHandler` returns `403 MODULE_NOT_LICENSED`. Module codes live in `Workora.Shared/Constants/ModuleCodes.cs`.

#### Plan Tiers & Module Availability Matrix (All 37 Modules)
| Module Code | Module Description | Starter Plan | Professional Plan | Enterprise Plan | Custom / Factory Plan |
|---|---|:---:|:---:|:---:|:---:|
| `TENANTS` | Platform Tenancy Governance (Organizations, Subscriptions, Support Mode) | SuperAdmin | SuperAdmin | SuperAdmin | SuperAdmin |
| `PLANS` | Subscription & Plan Config | SuperAdmin | SuperAdmin | SuperAdmin | SuperAdmin |
| `AUTH` | Authentication & Sessions | Yes | Yes | Yes | Yes |
| `USERS` | User Accounts & Security | Yes | Yes | Yes | Yes |
| `ROLES` | Roles & PBAC Permissions | Yes | Yes | Yes | Yes |
| `COMPANY` | Company Profile & Entities | Yes | Yes | Yes | Yes |
| `BRANCHES` | Regional Branches & Geofence | Yes | Yes | Yes | Yes |
| `DEPARTMENTS` | Department Tree Hierarchy | Yes | Yes | Yes | Yes |
| `DESIGNATIONS` | Designations & Salary Bands | Yes | Yes | Yes | Yes |
| `FINANCIAL_YEAR` | Fiscal Year Settings | Yes | Yes | Yes | Yes |
| `HOLIDAYS` | Company/Branch Holiday Lists | Yes | Yes | Yes | Yes |
| `WEEKLY_OFF` | Weekly-Off Policy Config | Yes | Yes | Yes | Yes |
| `EMPLOYEE` | Employee Master & 360° Profile| Yes | Yes | Yes | Yes |
| `RECRUITMENT` | Pre-Boarding & E-Sign Offers | — | Yes | Yes | Yes |
| `ONBOARDING` | Onboarding Checklists | — | Yes | Yes | Yes |
| `LIFECYCLE` | Transfers, Promotions & Exit | Yes | Yes | Yes | Yes |
| `ATTENDANCE` | Biometric/GPS Attendance Core | Web Only | Yes (Mobile/GPS) | Yes (All Devices) | Yes (All Devices) |
| `OVERTIME` | Overtime Policy Engine | — | Yes | Yes | Yes |
| `REGULARIZATION`| Attendance Regularization | Yes | Yes | Yes | Yes |
| `SHIFTS` | Shifts & Rotating Rosters | Standard Only | Standard | Yes (Rosters) | Yes (Factory A/B/C) |
| `LEAVE_TYPES` | Leave Accrual Policy Engine | Standard | Yes | Yes | Yes |
| `LEAVE_MGMT` | Leave Applications & Balances| Yes | Yes | Yes | Yes |
| `SALARY_STRUCT`| Salary Structure & Payheads | Yes | Yes | Yes | Yes |
| `SALARY_REVISE`| Salary Revision History | — | Yes | Yes | Yes |
| `LOANS` | Loans, Advances & EMI Recovery | — | Yes | Yes | Yes |
| `EXPENSES` | Expense Claims & Reimburse | — | Yes | Yes | Yes |
| `FIELD_TRACK` | Live GPS Tracking & Visits | — | — | Yes | Yes |
| `PAYROLL` | Core Payroll Calculation | Yes (Basic) | Yes (Standard) | Yes (Batch) | Yes (Batch/Shift) |
| `COMPLIANCE` | India Statutory (PF/ESIC/PT/TDS)| Optional | Yes | Yes | Yes |
| `ASSETS` | Asset Management Lifecycle | — | — | Yes | Yes |
| `TASKS` | Operational Tasks Board | — | Yes | Yes | Yes |
| `PERFORMANCE` | OKRs, KPIs & 360° Reviews | — | — | Yes | Yes |
| `HELPDESK` | HR & IT Employee Ticketing | — | — | Yes | Yes |
| `DOCUMENTS` | Documents Hub & Expiry Alerts| Basic | Yes | Yes | Yes |
| `POLICIES` | Policy Publishing & E-Sign | Basic | Yes | Yes | Yes |
| `WORKORA_AI` | Workora Conversational AI | — | Optional | Yes | Yes |
| `NOTIFICATIONS`| Notifications Engine | Yes | Yes | Yes | Yes |
| | *Company limit (`max_companies`)* | 1 | 3 | 10 | Custom |

> Modules marked "SuperAdmin" are platform modules and are never licensed to tenants. Per-tenant add-ons/removals are applied through `tenant_module_overrides`.

### 6.6 Seat Cap & Company Cap Enforcement
- **Seat** = an `Employee` with `employment_status` in `Active`, `Probation`, `NoticePeriod`, counted across **all companies of the tenant** (`FR-02.3`).
- Checked in `CreateEmployeeCommandHandler`, `ReactivateEmployeeCommandHandler`, `HireCandidateCommand` (sends `CreateEmployeeCommand`) and bulk import (whole batch checked before any insert):
$$\text{ActiveSeats}(T) + \text{Requested} > \text{tenant\_subscriptions.seat\_limit} \Rightarrow 422\ \texttt{PLAN\_SEAT\_CAP\_EXCEEDED}$$
- Race-safe: the handler locks the current `tenant_subscriptions` row (`SELECT … FOR UPDATE`) inside the `TransactionBehavior` transaction before counting.
- Error payload: `{ seatLimit, activeSeats, requested }`.
- **Company cap**: `CreateCompanyCommand` checks `company_limit` → `422 PLAN_COMPANY_CAP_EXCEEDED`.

### 6.7 Tenant Provisioning (`RegisterOrganizationCommand`)
Single transaction:
1. Create `Tenant` (`code` unique, status `Provisioning`).
2. Create `TenantSubscription` (chosen plan, status `Trial`, `trial_days` from plan).
3. Create the first `Company` (legal name, PAN, state, currency `INR`, fiscal start month 4).
4. Seed company masters from templates: current `FinancialYear`, default `LeaveType`s, `General` shift, weekly-off policy, national holidays, default payheads.
5. Create the owner `User` (tenant user), assign `TenantAdmin`, add default `UserCompanyAccess`.
6. Set tenant status `Trial`.
7. After commit raise `TenantProvisionedEvent` → invitation email with set-password link (the platform never chooses the password).

Additional companies: `POST /api/v1/companies` (TenantAdmin, `company.create`, company cap) runs steps 3–4 and grants every `TenantAdmin` access.

### 6.8 Tenant Lifecycle & Status Gate

```mermaid
stateDiagram-v2
    [*] --> Provisioning
    Provisioning --> Trial
    Trial --> Active: plan purchased
    Trial --> Expired: trial ended
    Active --> PastDue: renewal missed
    PastDue --> Active: payment recorded
    PastDue --> Suspended: grace over
    Active --> Suspended: SuperAdmin suspend
    Suspended --> Active: SuperAdmin reactivate
    Expired --> Active: plan purchased
    Active --> Cancelled
    Suspended --> Cancelled
    Cancelled --> Purged: 90-day retention over
```

| Status | Login | Read | Write |
|---|---|---|---|
| Provisioning | No | No | No |
| Trial / Active | Yes | Yes | Yes |
| PastDue | Yes | Yes | Yes until `grace_until`, then `402 SUBSCRIPTION_EXPIRED` |
| Expired | TenantAdmin only | Yes | `402` |
| Suspended | TenantAdmin only (billing page) | `403 TENANT_SUSPENDED` | `403` |
| Cancelled | No (`401 TENANT_CANCELLED`) | No | No |
| Purged | — | — | — (rows hard-deleted by `TenantPurgeJob`, platform audit row kept) |

Cancellation (`CancelTenantCommand`) bumps every user's `security_stamp` (all sessions die at next refresh), schedules `TenantDataExportJob` (CSV + documents ZIP) and `TenantPurgeJob` at +90 days.

### 6.9 Tenant-Aware Infrastructure (summary — detail in §16.4)
Cache keys auto-prefixed `t:{tenantUuid}:` (platform `p:`); file paths `tenants/{tenantUuid}/companies/{companyUuid}/{module}/{yyyy}/{MM}/{fileUuid}.{ext}`; background-job payloads carry `TenantId` and the runner sets `ITenantContext` per tenant; domain events carry `TenantId`; NLog scope carries `TenantId`/`CompanyId`/`SupportMode`; rate limiting partitioned by tenant for authenticated APIs.

---

## 7. The Interconnected Core HRMS Data Flow

Workora eliminates data silos by executing an automated data pipeline across workforce, time, leaves, loans, expenses, compliance, and payroll (`FR-13.7`, `FR-28.7`).

```mermaid
flowchart TD
    EM[Employee Master & Salary Template] --> Shift[Shift & Roster Configuration]
    Shift --> Att[Daily Attendance Engine: Biometric / GPS / Web]
    Leave[Approved Leaves & Comp-Off] --> Att
    
    Att --> Calc[Daily Work Hours, Late-in, Early-out, Overtime]
    Calc --> AttSummary[Monthly Attendance Summary]
    
    AttSummary --> LOP[Loss of Pay - LOP Days]
    AttSummary --> OT[Total Approved OT Hours]
    
    Loans[Loan & Advance EMI Schedules] --> Deductions[Payroll Deductions: LOAN_RECOVERY]
    Expenses[Approved Expense Reimbursements] --> Earnings[Payroll Earnings: EXPENSE_REIMBURSEMENT]
    
    EM --> SalaryGross[Base Salary & Fixed Payheads]
    SalaryGross --> PayrollEngine[Core Payroll Calculation Engine]
    OT --> PayrollEngine
    LOP --> PayrollEngine
    Deductions --> PayrollEngine
    Earnings --> PayrollEngine
    
    PayrollEngine --> Statutory[Statutory Compliance Engine: PF, ESIC, PT, TDS, Gratuity, Bonus]
    Statutory --> FinalCalc[Gross Pay - Total Deductions = Net Salary]
    
    FinalCalc --> ApprovalChain[Multi-Level Payroll Approval Chain]
    ApprovalChain --> PayslipGen[QuestPDF Payslip Generation]
    ApprovalChain --> BankFile[Bank NEFT/RTGS Disbursement Export]
    
    PayslipGen --> ESS[Employee ESS Portal & Mobile Push Notification]
```

### 7.1 Cross-Module Synchronization Steps
1. **Attendance $\rightarrow$ LOP & Overtime (`FR-17`, `FR-18`, `FR-22.5`)**:
   - For each calendar day, absence without an approved leave record is classified as `Absent`.
   - Monthly unexcused absences aggregate into `UnpaidLeaveDays (LOP)` to proportionally deduct earnings.
   - Manager-approved `OTRequest` instances accumulate into `PayableOTHours` for overtime pay calculation.
2. **Salary Advances $\rightarrow$ EMI Recovery (`FR-25.3`)**:
   - Active loans query the `loan_emi_schedules` table for the active month. The monthly EMI amount is injected into the deduction line item `LOAN_RECOVERY`.
3. **Expense Claims $\rightarrow$ Non-Taxable Reimbursements (`FR-26.3`)**:
   - Claims marked `FinanceApproved` in the current cycle aggregate into the non-taxable earnings line `EXPENSE_REIMBURSEMENT`.

**Loans and expenses in payroll (implemented 2026-12-03).** When a run is calculated, each payslip gets an earning line `REIMB` ("Expense reimbursement") with the employee's finance-approved, unpaid claims, and a deduction line `LOAN` ("Loan repayment") with their unpaid instalments due on or before the month's last day, oldest first, for as long as take-home pay (including the reimbursement) covers them; an instalment that does not fit stays due. Approving the run checks the claims and instalments are unchanged since calculation (otherwise: "Loans or expense claims changed since this payroll was calculated. Calculate it again."), then marks the claims `Reimbursed` and the instalments paid with the run's id, adding to the loan's repaid total and closing it when nothing is left. Cancelling an approved run reverses this. Statutory wages (ESI gross, returns) and the TDS statement's gross leave out `REIMB`.

**Overtime in payroll (implemented 2026-12-03).** Approved, unpaid overtime dated on or before the month's last day is added as the earning line `OT` ("Overtime") at twice the hourly rate: monthly basic ÷ 26 days ÷ 8 hours × 2 × hours, rounded to 2 decimals per request (26,000 basic × 3 h = 750). It is taxable and counts as statutory wages. It is added before loan instalments are fitted, so it can help cover them. Approving the run checks that overtime is unchanged since calculation, in the same way as claims and instalments ("Overtime, loans or expense claims changed since this payroll was calculated. Calculate it again."). It then records the run id and the amount paid on each request. Cancelling an approved run clears both.
4. **Indian Statutory Computations (`FR-29.1` – `FR-29.7`)**:
   - **EPF**: $12\%$ of $(\text{Basic} + \text{DA})$ subject to statutory ceiling ($\text{INR } 15,000$). Employer $12\%$ split into EPS ($8.33\%$) and EPF ($3.67\%$) plus EDLI and admin charges.
   - **ESIC**: $0.75\%$ (Employee) and $3.25\%$ (Employer) of Gross Wages for employees earning $\le \text{INR } 21,000/\text{month}$.
   - **Professional Tax (PT)**: Computed based on state-specific salary slab schedules (Maharashtra, Karnataka, Gujarat, Tamil Nadu, West Bengal).
   - **TDS**: Calculated monthly based on declared tax regime (Old vs. New Regime u/s 115BAC), Chapter VI-A deductions, HRA exemptions, and annualized tax projections.
   - **Gratuity & Statutory Bonus**: Gratuity provisions ($15/26 \times \text{Last Drawn Basic} \times \text{Years}$) and Bonus ($8.33\% \text{ to } 20\%$).

---

## 8. Multi-Level Approval State Machine

Workora implements a unified, configurable state machine supporting single-level and multi-level approval workflows (`FR-APPR.1` – `FR-APPR.3`):

```mermaid
stateDiagram-v2
    [*] --> Draft: Submitter creates request
    Draft --> PendingLevel1: Submit Request
    
    state "Pending Level 1 (Manager / Recruiter)" as PendingLevel1
    state "Pending Level 2 (HR / Finance / VP)" as PendingLevel2
    state "Approved & Locked" as Approved
    state "Rejected" as Rejected
    state "Cancelled / Withdrawn" as Cancelled

    PendingLevel1 --> PendingLevel2: Level 1 Approves (if multi-level configured)
    PendingLevel1 --> Approved: Level 1 Approves (if single-level)
    PendingLevel1 --> Rejected: Level 1 Rejects (Mandatory Comment)
    PendingLevel1 --> Cancelled: Submitter Withdraws

    PendingLevel2 --> Approved: Level 2 Approves
    PendingLevel2 --> Rejected: Level 2 Rejects (Mandatory Comment)
    PendingLevel2 --> Cancelled: Submitter Withdraws

    Approved --> [*]: Triggers Domain Event & Downstream Module Sync
    Rejected --> [*]: Notification sent to submitter
    Cancelled --> [*]: Balance / State Restored
```

### 8.1 7 Core Workflow State Machines

Per FRD Section 5:

| Workflow Type | Submitter | Level 1 Approver | Level 2 Approver | Effect on Approval |
|---|---|---|---|---|
| **1. Leave Application** | Employee | Direct Reporting Manager | HR Manager (if $>3$ days) | Decrements leave balance ledger; updates attendance sheet |
| **2. Attendance Regularization** | Employee | Reporting Manager | HR Admin | Updates punch record from `Absent`/`Missed` to `Present` |
| **3. Expense Reimbursement** | Employee | Project/Dept Manager | Finance Approver | Queues claim into next payroll reimbursement batch |
| **4. Salary Advance / Loan** | Employee | HR Manager | Finance Director | Generates loan account & monthly EMI deduction schedule |
| **5. Salary Revision / Increment**| Manager / HR | Department Head | Management / Finance | Updates salary structure with effective-from date |
| **6. Monthly Payroll Batch Run** | Payroll Officer | HR Director | Finance VP / CFO | Locks payroll records, generates immutable payslips, publishes to ESS |
| **7. Candidate Offer Letter** | Recruiter | HR Manager | — | Generates and sends offer letter; creates employee on acceptance |

### 8.2 Transition Rules, Permissions & Rejection Comments
- **FR-APPR.1**: Any approval action attempted by a user lacking the mapped level permission is rejected (`403 Forbidden`), even if that user is the record submitter.
- **FR-APPR.2**: Rejection at any level mandates a non-empty `comment` field and sends immediate notifications to the submitter.
- **FR-APPR.3**: Submitter can cancel/withdraw their request while in `Pending` state, immediately restoring provisionally reserved quotas (e.g., leave days).

---

## 9. Identity, Authentication & Authorization (PBAC)

### 9.1 JWT, Login & Rotating Refresh Token Architecture
Stateless signed access tokens with rotating refresh tokens (`FR-03.1` – `FR-03.3`, `NFR-SEC.2`). Login runs **without** a tenant context and establishes it (spec §6.4):

```mermaid
sequenceDiagram
    autonumber
    participant Client as Next.js Client
    participant AuthAPI as POST /api/v1/auth/login
    participant DB as PostgreSQL
    participant JWT as TokenService
    participant MW as TenantResolutionMiddleware

    Client->>AuthAPI: {email, password}
    AuthAPI->>DB: users by email — IgnoreQueryFilters([Tenant]) (email unique platform-wide)
    AuthAPI->>AuthAPI: BCrypt verify (work factor 12) · lockout check
    alt tenant user
        AuthAPI->>DB: tenant + current subscription
        AuthAPI->>AuthAPI: Suspended → only TenantAdmin (billing) · Cancelled → 401 TENANT_CANCELLED
        AuthAPI->>DB: default user_company_access → active company
    end
    AuthAPI->>DB: roles + permissions (system roles + tenant custom roles)
    AuthAPI->>JWT: access token (15 min) {sub, tid, cid, utype, role[], permission[], sv}
    AuthAPI->>DB: refresh token SHA-256 hash (tenant_id stamped) + login_audit_logs (tenant_id)
    AuthAPI-->>Client: 200 {accessToken, refreshToken, expiresIn, tenant, activeCompany, companies}

    Note over Client,MW: Subsequent requests
    Client->>MW: GET /api/v1/employees (Bearer)
    MW->>MW: resolve ITenantContext from claims (+ cached tenant snapshot)
    MW-->>Client: 200 (tenant + allowed-company scoped data)
```

- **Refresh** (`POST /auth/refresh-token`): rejects the token if the user's `security_stamp` no longer equals the `sv` it was issued with, or the tenant is `Suspended`/`Cancelled`; otherwise rotates and re-reads roles, permissions and company access.
- **Switch company** (`POST /auth/switch-company { companyUuid }`): validates `user_company_access`, revokes the current refresh token, issues a new pair with the new `cid`, writes an audit row.
- `security_stamp` is bumped on password change, role change, company-access change, tenant suspension/cancellation — old tokens die at next refresh.

### 9.2 Token Claims Payload & `/auth/me` Contract

#### JWT Claims Payload (Uuids only — ADR-MT-05)
| Claim | Type | Present for | Meaning |
|---|---|---|---|
| `sub` | Guid | all | `User.Uuid` |
| `tid` | Guid | tenant users | `Tenant.Uuid` |
| `cid` | Guid | tenant users | Active `Company.Uuid` |
| `utype` | string | all | `platform` or `tenant` |
| `role` | string[] | all | Role names |
| `permission` | string[] | all | Permission codes `{module}.{action}` |
| `sv` | int | all | Security-stamp version |
| `sid` | Guid | all (since 2026-12-11) | Sign-in session (`refresh_tokens.session_uuid`); a signed-out session is refused at once (FR-03.6, §12.3) |

```json
{
  "sub": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "email": "priya.sharma@acme.example",
  "tid": "8a1b2c3d-4e5f-6a7b-8c9d-0e1f2a3b4c5d",
  "cid": "5c6d7e8f-0a1b-4c2d-9e3f-4a5b6c7d8e9f",
  "utype": "tenant",
  "role": ["HRAdmin"],
  "permission": ["employee.view", "employee.manage", "attendance.approve", "leave.approve", "payroll.process"],
  "sv": 7,
  "jti": "d7b4c3a2-1e0f-4b8a-9c7d-6e5f4a3b2c1d",
  "iat": 1787654400,
  "exp": 1787655300
}
```

Internal integer ids (`tenant_id`, `company_id`, `employee_id`) never appear in the token; `TenantResolutionMiddleware` maps Uuids → ids through the cached tenant snapshot.

#### `/auth/me` Response Contract (`FR-03.7`, `FR-AC.1`, spec §6.5)
```json
{
  "success": true,
  "data": {
    "user": { "uuid": "3fa85f64-…", "fullName": "Priya Sharma", "email": "priya.sharma@acme.example", "userType": "tenant" },
    "tenant": { "uuid": "8a1b2c3d-…", "name": "Acme Group", "code": "ACME", "status": "Active",
                "plan": "Professional", "seatLimit": 500, "activeSeats": 312,
                "modules": ["EMPLOYEE", "ATTENDANCE", "LEAVE_MGMT", "PAYROLL"] },
    "activeCompany": { "uuid": "5c6d7e8f-…", "name": "Acme Industries Pvt Ltd", "code": "ACME-IND" },
    "companies": [
      { "uuid": "5c6d7e8f-…", "name": "Acme Industries Pvt Ltd", "code": "ACME-IND", "isDefault": true },
      { "uuid": "9a8b7c6d-…", "name": "Acme Logistics LLP", "code": "ACME-LOG", "isDefault": false }
    ],
    "roles": ["HRAdmin"],
    "permissions": ["employee.view", "employee.manage", "attendance.approve", "leave.approve", "payroll.process"],
    "employee": { "uuid": "…", "employeeCode": "EMP-2026-00142", "departmentName": "Human Resources", "designationTitle": "Senior HR Manager" },
    "supportMode": null
  },
  "message": "User context retrieved successfully.",
  "errors": null,
  "correlationId": "b3f1c2a4-7e8d-4f9a-8c1b-2d3e4f5a6b7c"
}
```

For a platform user `tenant`, `activeCompany`, `companies` and `employee` are `null`; in support mode `supportMode = { "tenantUuid": "…", "tenantName": "…", "writeAllowed": false }`.

### 9.3 Permission-Based Access Control (PBAC) Policy System
Endpoints are protected by discrete declarative permissions formatted as `{module}.{action}` (`FR-05.4`, `NFR-SEC.5`):
```csharp
[Authorize(Policy = "payroll.process")]
[HttpPost("{id:guid}/process")]
public async Task<ApiResponse<PayrollRunSummaryDto>> ProcessPayroll(Guid id)
    => await _mediator.Send(new ProcessPayrollRunCommand(id));
```

### 9.4 Frontend Route Protection & Element-Level Access (Next.js)
- `middleware.ts` (edge): redirects requests without the session cookie to `/login?redirect=<path>`; keeps `/platform/*` away from tenant sessions and tenant routes away from platform sessions (`utype`).
- `<RequirePermission permission | anyOf>` (used in route-group `layout.tsx`): evaluates permissions from the `/auth/me` snapshot in `useSessionStore`; on failure redirects to the dashboard with an access-denied toast.
- `<RequireRole role | anyOf>` and `<RequireModule module>`: same pattern for roles and licensed modules (`/auth/me` `tenant.modules`).
- `app/(platform)/layout.tsx` with `<PlatformOnly>`: restricted to Level 1 platform users.
- `<Can permission>`, `<HasModule>`, `<PlatformOnly>` components: do not render buttons and panels when the check fails (backend remains authoritative).

### 9.5 Account Lockout & Security Policies
- **Account Lockout (`FR-03.5`)**: Account is automatically locked for 15 minutes after 5 consecutive failed login attempts (`User.RecordFailedLogin`).
- **Password Policy (`FR-03.2`)**: Minimum 8 characters, at least 1 uppercase, 1 lowercase, 1 digit, 1 special character; hashed via BCrypt (work factor 12).
- **Session Management (`FR-03.3`, `FR-03.6`)**: Active sessions track device name, IP address, and last activity; users can revoke single sessions or execute `LogoutAllDevicesCommand`.

### 9.6 Roles, Tenant Ownership & Company Access

| Role | Scope (`roles.tenant_id`) | Created by | Tenant may edit | Notes |
|---|---|---|---|---|
| `SuperAdmin` | Platform (NULL, `utype=platform`) | Seeder | No | All `superadmin.*` / `platform.*` permissions |
| `PlatformSupport` | Platform | Seeder | No | `superadmin.tenant.support` (read-only support mode) |
| `PlatformBilling` | Platform | Seeder | No | Plans, subscriptions, metrics |
| `TenantAdmin` *(new)* | System role (NULL, `is_system_role`) | Seeder | Assign only | Organization owner: all tenant permissions + `tenant.manage`, `company.create`, `billing.view`; auto-access to every company; the last active TenantAdmin cannot be removed (`422 LAST_TENANT_ADMIN`) |
| `HRAdmin`, `FinanceManager`, `Manager`, `Employee` | System roles (NULL) | Seeder | Assign only | Exist today as global roles |
| Custom roles | Tenant (`tenant_id` set) | TenantAdmin | Yes | Unique per `(tenant_id, name)`; cannot reuse a system role name |

- Platform permissions (`superadmin.*`, `platform.*`) can never be granted to a tenant role (`422 PERMISSION_NOT_ASSIGNABLE`).
- **`user_company_access (tenant_id, user_id, company_id, is_default)`** — every tenant user has ≥ 1 row and exactly one default; `Employee` users get only their employee's company; `TenantAdmin` gets all companies (including new ones). `ITenantContext.AllowedCompanyIds` is read from this table (cache `t:{tid}:user:{uid}:companies`, evicted on change). Managed via `PUT /api/v1/users/{uuid}/company-access`.

---

## 10. Database Architecture & Data Governance

### 10.1 Schema Principles & Governance
- **Primary Keys**: Auto-incrementing 64-bit integers (`int` / `bigint`) for performant clustered index lookups + secondary immutable `UUID` (`uuid`) exposed externally across REST endpoints to prevent enumeration attacks.
- **Tenant Scoping (spec §3, §11)**: Every tenant-owned table carries `tenant_id int NOT NULL` (FK → `tenants.id`); company-scoped tables also carry `company_id int NOT NULL`; Platform-or-Tenant tables carry `tenant_id int NULL` (NULL = platform row). Child tables denormalise both columns from their parent at insert (MT-S-01). `tenant_id` is an **internal int**; the tenant's external identity is `tenants.uuid`.
- **Index rules (MT-DB-01…03)**: every tenant table has an index whose first column is `tenant_id`; business-key uniques are tenant- or company-scoped and partial on `NOT is_deleted` (see §11.0); key FKs are composite with `tenant_id` (`employees`, `payroll_runs`, `leave_requests` mandatory) so PostgreSQL itself rejects cross-tenant links.
- **Row-Level Security (Phase P5)**: `tenant_isolation` policy on every tenant table keyed on `current_setting('app.tenant_id')`; app role `workora_app` subject to RLS, `workora_platform` bypasses it.
- **Soft Deletion**: All operational records inherit from `AuditableEntity`, including `is_deleted boolean DEFAULT false`, `deleted_at timestamptz`, and `deleted_by uuid`.
- **Audit Interception**: `created_at`, `created_by`, `updated_at`, and `updated_by` are populated automatically by EF Core `SaveChangesInterceptor`.
- **Concurrency Token**: PostgreSQL `xmin` system column mapped as row version for optimistic concurrency detection (`409 Conflict`, `NFR-CONC.1`).
- **Data Protection**: PII and sensitive financial data (Bank Account Numbers, IFSC, Aadhaar Numbers, PAN) are encrypted at rest using `AesGcm` value converters before persistence (`FR-13.3`, `NFR-DATA.2`).
- **As built (2026-12-28), encryption at rest (FR-13.3, NFR-DATA.2)**, in `Workora.Persistence/Security`:
  - `EncryptedFields.All` lists the fields: `Employee.NationalId`, `Pan`, `Uan`, `EsicNumber`; `EmployeeBankDetail.AccountNumber`, `BranchCode`, `SwiftCode`. Columns are `varchar(600)` (migration `EncryptPrivateNumbers`). An architecture test fails when a new private number is left out.
  - `FieldCipher` stores `enc:{key id}:{base64 of nonce, tag, ciphertext}`. Encryption is deterministic per field (the nonce is an HMAC of field and value), so equality, `IN` and the unique index on `(tenant_id, national_id)` still work; `LIKE` does not. Someone with the database but no key can only see that two rows hold the same number. The field name is authenticated, so a value cannot be moved to another field.
  - Keys: `FieldEncryption:Key` (required, base64 of 32 bytes; `Workora.API --generate-encryption-key` prints one) and `FieldEncryption:PreviousKey`. Never put them in `appsettings.json`: use an environment variable, or `dotnet user-secrets` in development. The cipher travels in the `DbContextOptions` (`UseFieldEncryption`), and a context without it throws.
  - `FieldEncryptionUpgrade` runs after the migrations at every start: it encrypts plain values, moves values under the previous key to the current one and masks copies in old `audit_logs` entries, all in one transaction behind an advisory lock. A missing, malformed or wrong key stops the API (`FieldEncryptionException`).
  - First deployment: back up the database, stop every old instance (they would read the encrypted text and write plain numbers), set the key, start. Changing keys: set the old key as `PreviousKey` and the new one as `Key`, start once, then remove `PreviousKey`.
  - `TenantDataExporter` reads tables with plain SQL and decrypts these columns. The audit trail masks all seven fields.

### 10.2 Entity Relational Diagrams

```mermaid
erDiagram
    SUBSCRIPTION_PLAN ||--o{ PLAN_MODULE : includes
    SUBSCRIPTION_PLAN ||--o{ TENANT_SUBSCRIPTION : "used by"
    TENANT ||--o{ TENANT_SUBSCRIPTION : holds
    TENANT ||--o{ TENANT_MODULE_OVERRIDE : customises
    TENANT ||--o{ COMPANY : owns
    TENANT ||--o{ USER : "has tenant users"
    TENANT ||--o{ ROLE : "custom roles"
    TENANT ||--o{ DESIGNATION : "shared titles"
    USER ||--o{ USER_COMPANY_ACCESS : "may enter"
    COMPANY ||--o{ USER_COMPANY_ACCESS : grants
    COMPANY ||--o{ BRANCH : operates
    COMPANY ||--o{ DEPARTMENT : structures
    COMPANY ||--o{ FINANCIAL_YEAR : configures
    COMPANY ||--o{ HOLIDAY : schedules
    COMPANY ||--o{ WEEKLY_OFF_POLICY : establishes
    
    COMPANY ||--o{ EMPLOYEE : employs
    BRANCH ||--o{ EMPLOYEE : locates
    DEPARTMENT ||--o{ EMPLOYEE : assigns
    DESIGNATION ||--o{ EMPLOYEE : ranks
    EMPLOYEE ||--o| USER : authenticates
    
    USER ||--o{ USER_ROLE : assigned
    ROLE ||--o{ USER_ROLE : contains
    ROLE ||--o{ ROLE_PERMISSION : grants
    PERMISSION ||--o{ ROLE_PERMISSION : defines
    
    EMPLOYEE ||--o{ ATTENDANCE_RECORD : logs
    ATTENDANCE_RECORD ||--o{ ATTENDANCE_PUNCH : contains
    ATTENDANCE_RECORD ||--o{ ATTENDANCE_REGULARIZATION : requests
    
    EMPLOYEE ||--o{ LEAVE_REQUEST : applies
    LEAVE_TYPE ||--o{ LEAVE_REQUEST : categorizes
    EMPLOYEE ||--o{ LEAVE_BALANCE : tracks
    
    EMPLOYEE ||--o{ SALARY_STRUCTURE : assigned
    SALARY_STRUCTURE ||--o{ SALARY_STRUCTURE_ITEM : items
    PAYHEAD ||--o{ SALARY_STRUCTURE_ITEM : references
    
    COMPANY ||--o{ PAYROLL_RUN : executes
    PAYROLL_RUN ||--o{ PAYROLL_RUN_DETAIL : calculates
    EMPLOYEE ||--o{ PAYROLL_RUN_DETAIL : receives
    
    EMPLOYEE ||--o{ LOAN_RECORD : borrows
    LOAN_RECORD ||--o{ LOAN_EMI_SCHEDULE : amortizes
    
    EMPLOYEE ||--o{ EXPENSE_CLAIM : submits
    EMPLOYEE ||--o{ FIELD_VISIT : performs
    EMPLOYEE ||--o{ ASSET_ALLOCATION : holds
    COMPANY ||--o{ ASSET : owns
    
    EMPLOYEE ||--o{ TASK_ITEM : assigned
    EMPLOYEE ||--o{ HELPDESK_TICKET : raises
    HELPDESK_TICKET ||--o{ HELPDESK_TICKET_COMMENT : discusses
    
    COMPANY ||--o{ POLICY : publishes
    POLICY ||--o{ POLICY_VERSION : versions
    POLICY_VERSION ||--o{ POLICY_ACKNOWLEDGMENT : acknowledged
    
    EMPLOYEE ||--o{ DOCUMENT : stores
    USER ||--o{ NOTIFICATION : receives
    USER ||--o{ AUDIT_LOG : generates
```

---

## 11. Detailed Entity Relational Schemas (All Tables & Columns)

Every table inherits the standard identity and audit columns from `BaseEntity`/`AuditableEntity`: `id` int PK, `uuid` uuid UNIQUE, `is_active` bool, `created_at` timestamptz, `created_by` uuid, `updated_at` timestamptz, `updated_by` uuid, `is_deleted` bool, `deleted_at` timestamptz, `deleted_by` uuid.

**Tenancy columns are added by scope** (spec §3.1) and are not repeated under each table below:

| Scope | Columns added | Tables |
|---|---|---|
| Platform | none | `tenants`, `subscription_plans`, `plan_modules`, `permissions` |
| Platform-or-Tenant | `tenant_id int NULL` FK `tenants` | `system_settings`, `users`, `roles`, `role_permissions`, `user_roles`, `refresh_tokens`, `password_reset_tokens`, `audit_logs`, `login_audit_logs` |
| Tenant | `tenant_id int NOT NULL` FK `tenants` | `tenant_subscriptions`, `tenant_module_overrides`, `companies`, `user_company_access`, `notifications`, `designations` |
| Company | `tenant_id int NOT NULL`, `company_id int NOT NULL` FK `companies` | every other table in §11.3–§11.14 (masters, employees, all employee-child tables, recruitment, attendance, leave, payroll, loans, expenses, field, assets, tasks, performance, helpdesk, documents, policies, training) |

### 11.0 Tenant-Scoped Unique Indexes (MT-DB-02)

Where a column below is marked "UNIQUE", the uniqueness is **within the scope shown here**, never platform-wide (except `users.email`, `tenants.code`, `uuid` columns):

| Table | Unique key |
|---|---|
| `tenants` | `code`; `uuid` |
| `companies` | `(tenant_id, code) WHERE NOT is_deleted` |
| `employees` | `(company_id, employee_code) WHERE NOT is_deleted`; `(tenant_id, official_email) WHERE NOT is_deleted` |
| `departments`, `branches` | `(company_id, code) WHERE NOT is_deleted` |
| `designations` | `(tenant_id, title) WHERE NOT is_deleted` |
| `roles` | `(coalesce(tenant_id, 0), name)` |
| `leave_types` | `(company_id, code)` |
| `payroll_runs` | `(company_id, year, month) WHERE` regular, not cancelled and company-wide; `(company_id, year, month, branch_id) WHERE` regular, not cancelled and per branch (as built 2026-12-11, FR-28.1) |
| `financial_years` | `(company_id, name)` |
| `assets` | `(company_id, asset_tag)` |
| `helpdesk_tickets` | `(company_id, ticket_number)` |
| `job_offers` | `token_hash` (global, where not null — HMAC of the random link token) |
| `system_settings` | `(coalesce(tenant_id, 0), key)` |
| `tenant_subscriptions` | `(tenant_id) WHERE is_current` |
| `user_company_access` | PK `(user_id, company_id)`; `(user_id) WHERE is_default` |
| `users` | `email` (**global** — ADR-MT-03) |

Domain-specific columns are detailed below:

### 11.1 Platform & Tenancy Tables
#### `tenants` *(new — the Organization)*
- `code` (varchar(20), UNIQUE, NOT NULL) -- e.g. ACME
- `name` (varchar(200), NOT NULL)
- `legal_name` (varchar(200), NULL)
- `primary_email` (varchar(256), NOT NULL)
- `phone` (varchar(20), NULL)
- `country_code` (char(2), NOT NULL DEFAULT 'IN')
- `time_zone` (varchar(64), NOT NULL DEFAULT 'Asia/Kolkata')
- `status` (varchar(20), NOT NULL) -- Provisioning, Trial, Active, PastDue, Expired, Suspended, Cancelled, Purged
- `suspended_reason` (text, NULL)

#### `subscription_plans` *(exists — `SubscriptionPlan`; columns marked + are new)*
- `name` (varchar(100), NOT NULL)
- `code` (varchar(50), UNIQUE, NOT NULL) + -- STARTER, PRO, ENTERPRISE, FACTORY
- `description` (varchar(500), NOT NULL)
- `price` (numeric(12,2), NOT NULL) -- per employee per cycle
- `billing_cycle` (varchar(20), NOT NULL) -- `SubscriptionBillingCycle`
- `max_employees` (int, NOT NULL) -- default seat limit copied to subscription
- `max_companies` (int, NOT NULL DEFAULT 1) +
- `trial_days` (int, NOT NULL DEFAULT 14) +
- `is_public` (bool, NOT NULL DEFAULT true) +

#### `plan_modules` *(new)*
- `plan_id` (int, FK `subscription_plans`, PK part)
- `module_code` (varchar(40), PK part) -- `ModuleCodes` constant

#### `platform_broadcasts` (implemented 2026-12-08, FR-37.5)
Platform data, no `tenant_id` and no row-level security (in the architecture tests' platform list). Migration `AddPlatformBroadcasts`.
- `title` (varchar(150)), `message` (varchar(1000), as long as a notification), `kind` (int, `BroadcastKind`: 1 Info, 2 Maintenance, 3 Important)
- `all_organizations` (bool), `tenant_ids` (integer[]) -- the organizations reached (those with at least one TenantAdmin)
- `send_email` (bool), `recipient_count` (int), `email_count` (int)
- `sent_at` (timestamptz, indexed), `sent_by_user_id` (int, NULL), `sent_by_name` (varchar(200))

#### `tenant_subscriptions` *(new)*
- `tenant_id` (int, FK `tenants`, NOT NULL)
- `plan_id` (int, FK `subscription_plans`, NOT NULL)
- `status` (varchar(20), NOT NULL) -- Trial, Active, PastDue, Cancelled, Expired
- `start_date` (date, NOT NULL), `end_date` (date, NULL), `grace_until` (date, NULL)
- `seat_limit` (int, NOT NULL), `company_limit` (int, NOT NULL)
- `is_current` (bool, NOT NULL) -- one current row per tenant (partial unique)

#### `tenant_module_overrides` *(new)*
- `tenant_id` (int, FK `tenants`, PK part)
- `module_code` (varchar(40), PK part)
- `is_enabled` (bool, NOT NULL) -- true = add-on, false = removed from plan

#### `system_settings` *(Platform-or-Tenant; `tenant_id` replaces today's `company_id`)*
- `tenant_id` (int, FK `tenants`, NULL) -- NULL = platform default; non-NULL = tenant override
- `key` (varchar(100), NOT NULL)
- `value` (varchar(1000), NOT NULL)
- `description` (varchar(500), NULL)
- `is_encrypted` (bool, NOT NULL DEFAULT false)

As built (2026-12-04). Still company-scoped (`company_id`), not yet `tenant_id`, and there are no platform default rows: a setting's default lives in code (`CompanySettingCatalog`) and a row exists only when a company changes it. Rows written by the settings page: `payroll.overtimeRate`, `overtime.maxDaysBack`, `overtime.firstRateHours`, `overtime.higherRate`, `overtime.dayOffRate`, `expenses.maxClaimAmount`, `loans.maxAmount`, `loans.maxTenureMonths`, `recruitment.offerLinkDays` (values stored as invariant numbers). `WeeklyOffPolicy` is the holidays page's row (see Holidays). No migration: the table was unchanged.

### 11.2 Identity, PBAC & Security Tables
#### `users`
- `tenant_id` (int, FK to `tenants`, NULL) -- NULL = platform user
- `user_type` (varchar(20), NOT NULL) -- Platform | Tenant (must agree with tenant_id)
- `security_stamp` (int, NOT NULL DEFAULT 1) -- JWT `sv` claim
- `employee_id` (int, FK to `employees`, NULL)
- `email` (varchar(150), UNIQUE **platform-wide**, NOT NULL)
- `password_hash` (varchar(255), NOT NULL)
- `failed_login_attempts` (int, NOT NULL DEFAULT 0)
- `lockout_end` (timestamptz, NULL)
- `last_login_at` (timestamptz, NULL)
- `status` (varchar(30), NOT NULL DEFAULT 'Active') -- Active, Inactive, Locked

#### `roles`
- `tenant_id` (int, FK to `tenants`, NULL) -- NULL = platform or system role; set = tenant custom role
- `name` (varchar(100), NOT NULL) -- unique per (tenant, name)
- `code` (varchar(50), NOT NULL)
- `description` (varchar(250), NULL)
- `is_system_role` (bool, NOT NULL DEFAULT false)

#### `permissions`
- `code` (varchar(100), UNIQUE, NOT NULL) -- e.g. 'employees.create', 'payroll.process'
- `module` (varchar(50), NOT NULL)
- `action` (varchar(50), NOT NULL)
- `description` (varchar(250), NOT NULL)

#### `role_permissions`
- `role_id` (int, FK to `roles`, NOT NULL)
- `permission_id` (int, FK to `permissions`, NOT NULL)

#### `user_roles`
- `tenant_id` (int, FK to `tenants`, NULL) -- copied from user
- `user_id` (int, FK to `users`, NOT NULL)
- `role_id` (int, FK to `roles`, NOT NULL)

#### `user_company_access` *(new)*
- `tenant_id` (int, FK to `tenants`, NOT NULL)
- `user_id` (int, FK to `users`, NOT NULL) -- PK part
- `company_id` (int, FK to `companies`, NOT NULL) -- PK part
- `is_default` (bool, NOT NULL DEFAULT false) -- exactly one per user

#### `refresh_tokens`
- `user_id` (int, FK to `users`, NOT NULL)
- `token_hash` (varchar(255), NOT NULL)
- `device_fingerprint` (varchar(200), NULL)
- `expiry_date` (timestamptz, NOT NULL)
- `is_revoked` (bool, NOT NULL DEFAULT false)
- `revoked_at` (timestamptz, NULL)

As built (2026-12-11), sessions (FR-03.6): `session_uuid` (uuid, NOT NULL, index `ix_refresh_tokens_session_uuid`) and `session_started_at` (timestamptz, NOT NULL), both carried over on rotation; `created_at` is when the token was issued (last activity of the session). Migration `AddRefreshTokenSessions` backfills old rows from `uuid` and `created_at`. See §12.3.

#### `password_reset_tokens`
- `user_id` (int, FK to `users`, NOT NULL)
- `token_hash` (varchar(255), NOT NULL)
- `expiry_date` (timestamptz, NOT NULL)
- `is_used` (bool, NOT NULL DEFAULT false)

#### `login_audit_logs`
- `tenant_id` (int, FK to `tenants`, NULL)
- `user_id` (int, FK to `users`, NULL)
- `email` (varchar(150), NOT NULL)
- `login_time` (timestamptz, NOT NULL)
- `ip_address` (varchar(50), NOT NULL)
- `user_agent` (varchar(300), NOT NULL)
- `is_successful` (bool, NOT NULL)
- `failure_reason` (varchar(200), NULL)

As built (2026-12-04). Columns are `email`, `is_success`, `ip_address` varchar(50), `user_agent` varchar(500), `details` varchar(200) (the outcome in words: Signed in, Wrong password, No account with this email, Account locked, Organization not active), `user_id` (NULL for an unknown email), `created_at` (the attempt time); indexes `email` and `(tenant_id, created_at)`. Written by `LoginCommandHandler` for every attempt with a well-formed email; an unknown email has no tenant, so only the platform can see it. The refresh token now stores the real client IP and browser (`IClientInfo`) instead of a fixed placeholder.

### 11.3 Organization Hierarchy & Master Tables
#### `companies` *(legal entity of a tenant)*
- `tenant_id` (int, FK to `tenants`, NOT NULL)
- `name` (varchar(250), NOT NULL)
- `legal_name` (varchar(250), NOT NULL)
- `code` (varchar(50), NOT NULL) -- unique per tenant
- `pf_establishment_code` (varchar(30), NULL)
- `esic_code` (varchar(30), NULL)
- `pt_registration_no` (varchar(30), NULL)
- `state_code` (varchar(5), NULL) -- drives PT slab
- `currency` (char(3), NOT NULL DEFAULT 'INR')
- `cin_number` (varchar(50), NULL)
- `pan_number` (varchar(20), NULL)
- `tan_number` (varchar(20), NULL)
- `gstin` (varchar(20), NULL)
- `logo_url` (varchar(500), NULL)
- `website` (varchar(200), NULL)
- `financial_year_start_month` (int, NOT NULL DEFAULT 4) -- 4 for April

#### `branches`
- `company_id` (int, FK to `companies`, NOT NULL)
- `code` (varchar(50), NOT NULL)
- `name` (varchar(150), NOT NULL)
- `address_line1` (varchar(250), NOT NULL)
- `address_line2` (varchar(250), NULL)
- `city` (varchar(100), NOT NULL)
- `state` (varchar(100), NOT NULL)
- `country` (varchar(100), NOT NULL DEFAULT 'India')
- `pincode` (varchar(20), NOT NULL)
- `latitude` (numeric(10,8), NULL)
- `longitude` (numeric(11,8), NULL)
- `geofence_radius_meters` (int, NOT NULL DEFAULT 100)
- `timezone` (varchar(50), NOT NULL DEFAULT 'Asia/Kolkata')
- `is_head_office` (bool, NOT NULL DEFAULT false)

#### `departments`
- `company_id` (int, FK to `companies`, NOT NULL)
- `parent_department_id` (int, FK to `departments`, NULL)
- `code` (varchar(50), NOT NULL)
- `name` (varchar(150), NOT NULL)
- `head_employee_id` (int, FK to `employees`, NULL)

#### `designations` *(Tenant scope — shared across the tenant's companies)*
- `tenant_id` (int, FK to `tenants`, NOT NULL)
- `code` (varchar(50), NOT NULL)
- `title` (varchar(150), NOT NULL)
- `level` (int, NOT NULL DEFAULT 1)
- `grade` (varchar(20), NOT NULL DEFAULT 'L1')
- `min_salary` (numeric(12,2), NULL)
- `max_salary` (numeric(12,2), NULL)

#### `financial_years`
- `company_id` (int, FK to `companies`, NOT NULL)
- `name` (varchar(50), NOT NULL) -- 'FY 2026-2027'
- `start_date` (date, NOT NULL)
- `end_date` (date, NOT NULL)
- `is_current` (bool, NOT NULL DEFAULT false)
- `is_closed` (bool, NOT NULL DEFAULT false)

As built (2026-12-04). Company-scoped (`company_id`, same-tenant FK `fk_financial_years_company_id_same_tenant`); before this the table was tenant-wide. Indexes: `(company_id, name)` UNIQUE where not deleted, `company_id` UNIQUE where `is_current` and not deleted (`ix_financial_years_company_id_current`: at most one current year per company), `(company_id, start_date)`. Names are like `FY 2026-27` (`FY 2026` for a calendar year). Migration `MakeFinancialYearsCompanyScoped` moved each tenant's years to its first company, copied them to its other companies, dropped the rows of tenants with no company, and fixed duplicate current years and names. Provisioning and company creation seed the year containing today, from the company's `financial_year_start_month`, as current.

#### `holidays`
- `company_id` (int, FK to `companies`, NOT NULL)
- `branch_id` (int, FK to `branches`, NULL) -- NULL indicates company-wide
- `name` (varchar(150), NOT NULL)
- `holiday_date` (date, NOT NULL)
- `holiday_type` (varchar(30), NOT NULL DEFAULT 'Mandatory') -- Mandatory, Floating, Optional
- `description` (varchar(300), NULL)

#### `weekly_off_policies`
- `company_id` (int, FK to `companies`, NOT NULL)
- `name` (varchar(100), NOT NULL)
- `policy_type` (varchar(50), NOT NULL) -- FiveDayWeek, SixDayWeek, AlternateSaturdays
- `rules_json` (jsonb, NOT NULL) -- Configured day array and Saturday pattern

As built (2026-12-04). `holidays`: company-scoped, optional `branch_id` (SET NULL when the branch goes), `name` varchar(150), date, type (1 Public, 2 Optional, 3 Company), `description` varchar(500). No unique index: the handler refuses a clash (same date and the same people: a company-wide holiday clashes with any holiday that day, a branch holiday with a company-wide one or one of the same branch). There is no `weekly_off_policies` table: the company's weekly days off are the `system_settings` value `WeeklyOffPolicy`, e.g. `Sunday` or `Saturday,Sunday` or `Sunday,AlternateSaturday` (2nd and 4th Saturday), written and read by `WeeklyOff`; one policy per company, no per-branch policy yet.

### 11.4 Employee Master & Lifecycle Tables
#### `employees`
- `company_id` (int, FK to `companies`, NOT NULL)
- `branch_id` (int, FK to `branches`, NOT NULL)
- `department_id` (int, FK to `departments`, NOT NULL)
- `designation_id` (int, FK to `designations`, NOT NULL)
- `manager_id` (int, FK to `employees`, NULL)
- `tenant_id` (int, FK to `tenants`, NOT NULL) -- composite FK target `(tenant_id, id)`
- `previous_employee_id` (int, FK to `employees`, NULL) -- rehire link across companies (MT-H-03)
- `employee_code` (varchar(50), NOT NULL) -- unique per company
- `first_name` (varchar(100), NOT NULL)
- `middle_name` (varchar(100), NULL)
- `last_name` (varchar(100), NOT NULL)
- `gender` (varchar(20), NOT NULL)
- `date_of_birth` (date, NOT NULL)
- `date_of_joining` (date, NOT NULL)
- `confirmation_date` (date, NULL)
- `employment_type` (varchar(30), NOT NULL DEFAULT 'FullTime') -- FullTime, PartTime, Contractor, Intern, Trainee
- `employment_status` (varchar(30), NOT NULL DEFAULT 'Active') -- Active, Probation, NoticePeriod, Terminated, Resigned
- `official_email` (varchar(150), NOT NULL) -- unique per tenant
- `personal_email` (varchar(150), NULL)
- `phone_number` (varchar(20), NOT NULL)
- `pan` (varchar(10), NULL) -- implemented 2026-12-03: upper-cased, unique per tenant (checked in the handler), masked when the viewer cannot see sensitive data
- `aadhaar_encrypted` (varchar(255), NULL)
- `uan` (varchar(12), NULL) -- 12 digits, unique per tenant
- `esic_number` (varchar(17), NULL) -- 10-digit IP number (or 17-digit), unique per tenant
- `avatar_url` (varchar(500), NULL)
- `probation_period_months` (int, NOT NULL DEFAULT 6)
- `notice_period_days` (int, NOT NULL DEFAULT 30)
- `resignation_date` (date, NULL)
- `last_working_date` (date, NULL)
- `termination_date` (date, NULL)
- `termination_reason` (varchar(500), NULL)

#### `employee_bank_details`
- `employee_id` (int, FK to `employees`, NOT NULL)
- `bank_name` (varchar(150), NOT NULL)
- `account_number_encrypted` (varchar(255), NOT NULL)
- `ifsc_code` (varchar(20), NOT NULL)
- `account_holder_name` (varchar(150), NOT NULL)
- `branch_name` (varchar(150), NULL)
- `is_primary` (bool, NOT NULL DEFAULT true)

#### `employee_emergency_contacts`
- `employee_id` (int, FK to `employees`, NOT NULL)
- `contact_name` (varchar(150), NOT NULL)
- `relationship` (varchar(50), NOT NULL)
- `phone_number` (varchar(20), NOT NULL)
- `address` (varchar(250), NULL)

#### `employee_employment_histories`
- `employee_id` (int, FK to `employees`, NOT NULL)
- `action_type` (varchar(50), NOT NULL) -- Joined, Transfer, Promotion, Increment, ProbationConfirmed, Exit
- `action_date` (date, NOT NULL)
- `previous_value` (varchar(500), NULL)
- `new_value` (varchar(500), NULL)
- `remarks` (varchar(500), NULL)

### 11.5 Recruitment, Pre-Boarding & Onboarding Tables
#### `job_postings`
- `company_id` (int, FK to `companies`, NOT NULL, same tenant)
- `department_id` (int, FK to `departments`, NOT NULL, same tenant)
- `title` (varchar(200), NOT NULL)
- `description`, `requirements` (text, NOT NULL; up to 4000 characters)
- `employment_type` (int, NOT NULL)
- `location` (varchar(150), NOT NULL)
- `experience_years_min`, `experience_years_max` (int, NOT NULL)
- `salary_min`, `salary_max` (numeric(18,2), NULL)
- `openings` (int, NOT NULL DEFAULT 1) -- 1 to 500
- `closing_date` (date, NULL)
- `status` (int, NOT NULL) -- 1 Draft, 2 Published (open), 3 Closed, 4 OnHold

#### `candidates`
- `company_id` (int, FK to `companies`, NOT NULL, same tenant) -- the posting's company
- `job_posting_id` (int, FK to `job_postings`, NOT NULL, same tenant)
- `first_name`, `last_name` (varchar(100), NOT NULL)
- `email` (varchar(255), NOT NULL) -- one application per email per posting (case-insensitive)
- `phone` (varchar(50), NULL)
- `source` (varchar(100), NULL)
- `resume_url` (varchar(500), NULL) -- http(s) only
- `stage` (int, NOT NULL) -- 1 Applied, 2 Screening, 3 Interview, 4 Offered, 5 Hired, 6 Rejected, 7 Withdrawn
- `rejection_reason` (varchar(500), NULL) -- also the reason for a withdrawal
- `applied_date` (timestamptz, NOT NULL)
- `employee_id` (int, FK to `employees`, NULL, same tenant), `hired_at` (timestamptz, NULL) -- set on hire

#### `interviews`
- `candidate_id` (int, FK to `candidates`, NOT NULL, same tenant) -- company through the candidate
- `round` (int, NOT NULL) -- 1, 2, … per candidate; cancelled rounds do not count
- `interviewer_employee_id` (int, FK to `employees`, NOT NULL, same tenant)
- `scheduled_at` (timestamptz, NOT NULL, stored in UTC)
- `location_or_link` (varchar(500), NOT NULL)
- `status` (int, NOT NULL) -- 1 Scheduled, 2 Completed, 3 Cancelled
- `result` (int, NULL) -- 1 Passed, 2 Failed, 3 OnHold
- `rating` (int, NULL) -- 1 to 5
- `feedback` (varchar(2000), NULL), `conducted_at` (timestamptz, NULL)

#### `job_offers`
- `candidate_id` (int, FK to `candidates`, NOT NULL, same tenant) -- company through the candidate
- `designation_id` (int, FK to `designations`, NULL, same tenant)
- `offered_salary` (numeric(18,2), NOT NULL) -- yearly
- `joining_date` (date, NOT NULL)
- `notes` (varchar(2000), NULL) -- shown in the letter
- `status` (int, NOT NULL) -- 1 Draft, 2 Sent, 3 Accepted, 4 Declined, 5 Withdrawn (6 Expired is shown, not stored: Sent past `link_expires_at`)
- `token_hash` (varchar(128), NULL, UNIQUE where not null) -- HMAC of the random link token; the raw token is only in the email; cleared on withdraw
- `letter_terms` (jsonb, NULL) -- what the letter said when it was sent
- `sent_at`, `link_expires_at` (timestamptz, NULL) -- link valid 7 days from each send or resend
- `responded_at` (timestamptz, NULL), `decline_reason` (varchar(500), NULL)

#### `candidate_notes`
- `candidate_id` (int, FK to `candidates`, NOT NULL, same tenant), RLS `tenant_isolation`
- `kind` (int, NOT NULL) -- 1 note, 2 activity line
- `author_user_id` (int, NULL), `author_name` (varchar(150), NOT NULL)
- `body` (varchar(2000), NOT NULL)

#### `onboarding_checklists` (the company template)
- `company_id` (int, FK to `companies`, NOT NULL; same-tenant composite FK)
- `title` (varchar(150), NOT NULL), `description` (varchar(1000), NULL)
- `owner` (int, NOT NULL) -- 1 HR, 2 IT, 3 Admin, 4 Manager, 5 Employee
- `is_mandatory` (bool, NOT NULL DEFAULT true)
- `due_days` (int, NOT NULL) -- days from the joining date, -30 to 90
- `document_type` (int, NULL) -- 1 Aadhaar, 2 PAN, 3 Photo, 4 Education, 5 Bank proof, 6 Other (FR-14.4)
- `sort_order` (int, NOT NULL); index (`company_id`, `sort_order`)

#### `onboardings` (one per new joiner)
- `company_id`, `employee_id` (int, NOT NULL; same-tenant composite FKs)
- `start_date` (date, NOT NULL) -- joining date; due dates count from it
- `status` (int, NOT NULL) -- 1 In progress, 2 Completed, 3 Cancelled; unique on `employee_id` where `status <> 3`
- `completed_at` (timestamptz, NULL), `cancel_reason` (varchar(500), NULL)
- RLS on `tenant_id`

#### `onboarding_items` (the joiner's copy of the checklist, plus extra items)
- `onboarding_id` (int, FK to `onboardings`, cascade), `checklist_id` (int, NULL, FK restrict) -- NULL for an extra item
- `title`, `description`, `owner`, `is_mandatory`, `document_type`, `sort_order` -- copied when the onboarding starts
- `due_date` (date, NOT NULL)
- `status` (int, NOT NULL) -- 1 Pending, 2 Submitted (document handed in, to check), 3 Done, 4 Waived
- `file_key` (varchar(500)), `file_name` (varchar(255)), `content_type` (varchar(100)), `submitted_at` -- the handed-in document, stored privately under the tenant folder
- `note` (varchar(500), NULL) -- why it was sent back or waived
- `completed_by_name` (varchar(200)), `completed_at` (timestamptz)
- RLS on `tenant_id`

### 11.6 Time, Attendance & Roster Tables
#### `shifts`
- `company_id` (int, FK to `companies`, NOT NULL)
- `branch_id` (int, FK to `branches`, NULL)
- `code` (varchar(50), NOT NULL)
- `name` (varchar(100), NOT NULL)
- `start_time` (time, NOT NULL)
- `end_time` (time, NOT NULL)
- `grace_period_minutes` (int, NOT NULL DEFAULT 15)
- `half_day_hours` (numeric(4,2), NOT NULL DEFAULT 4.5)
- `full_day_hours` (numeric(4,2), NOT NULL DEFAULT 8.0)
- `spans_midnight` (bool, NOT NULL DEFAULT false)
- `is_rotational` (bool, NOT NULL DEFAULT false)

#### `employee_shift_assignments`
- `employee_id` (int, FK to `employees`, NOT NULL)
- `shift_id` (int, FK to `shifts`, NOT NULL)
- `effective_from` (date, NOT NULL)
- `effective_to` (date, NULL)

#### `attendance_records`
- `employee_id` (int, FK to `employees`, NOT NULL)
- `shift_id` (int, FK to `shifts`, NOT NULL)
- `attendance_date` (date, NOT NULL)
- `first_punch_in` (timestamptz, NULL)
- `last_punch_out` (timestamptz, NULL)
- `punch_source` (varchar(30), NOT NULL DEFAULT 'Web') -- Web, MobileGPS, FaceDevice, BiometricFinger, QR
- `punch_in_latitude` (numeric(10,8), NULL)
- `punch_in_longitude` (numeric(11,8), NULL)
- `punch_in_address` (varchar(300), NULL)
- `punch_in_selfie_url` (varchar(500), NULL)
- `total_working_hours` (numeric(5,2), NOT NULL DEFAULT 0.0)
- `late_minutes` (int, NOT NULL DEFAULT 0)
- `early_exit_minutes` (int, NOT NULL DEFAULT 0)
- `overtime_minutes` (int, NOT NULL DEFAULT 0)
- `status` (varchar(30), NOT NULL) -- Present, Absent, HalfDay, Late, OnLeave, Holiday, WeeklyOff
- `is_regularized` (bool, NOT NULL DEFAULT false)

#### `attendance_punches` (Raw Logs)
- `attendance_record_id` (int, FK to `attendance_records`, NOT NULL)
- `employee_id` (int, FK to `employees`, NOT NULL)
- `punch_time` (timestamptz, NOT NULL)
- `punch_type` (varchar(10), NOT NULL) -- IN, OUT
- `device_id` (varchar(100), NULL)
- `latitude` (numeric(10,8), NULL)
- `longitude` (numeric(11,8), NULL)

#### `attendance_regularizations`
- `attendance_record_id` (int, FK to `attendance_records`, NOT NULL)
- `employee_id` (int, FK to `employees`, NOT NULL)
- `requested_punch_in` (timestamptz, NOT NULL)
- `requested_punch_out` (timestamptz, NOT NULL)
- `reason` (varchar(500), NOT NULL)
- `status` (varchar(30), NOT NULL DEFAULT 'Pending') -- Pending, Approved, Rejected
- `reviewed_by_employee_id` (int, FK to `employees`, NULL)
- `reviewed_at` (timestamptz, NULL)
- `review_comments` (varchar(500), NULL)

### 11.7 Leave Management Tables
#### `leave_types`
- `company_id` (int, FK to `companies`, NOT NULL)
- `name` (varchar(100), NOT NULL)
- `code` (varchar(20), NOT NULL) -- CL, PL, SL, COMP_OFF, LWP, MATERNITY, PATERNITY
- `annual_quota` (numeric(5,2), NOT NULL)
- `is_carry_forward_allowed` (bool, NOT NULL DEFAULT false)
- `max_carry_forward_days` (numeric(5,2), NOT NULL DEFAULT 0.0)
- `is_encashable` (bool, NOT NULL DEFAULT false)
- `requires_document_proof` (bool, NOT NULL DEFAULT false)
- `proof_required_after_days` (int, NOT NULL DEFAULT 2)
- `is_paid` (bool, NOT NULL DEFAULT true)

#### `leave_balances`
- `employee_id` (int, FK to `employees`, NOT NULL)
- `leave_type_id` (int, FK to `leave_types`, NOT NULL)
- `year` (int, NOT NULL)
- `opening_balance` (numeric(5,2), NOT NULL DEFAULT 0.0)
- `accrued` (numeric(5,2), NOT NULL DEFAULT 0.0)
- `taken` (numeric(5,2), NOT NULL DEFAULT 0.0)
- `pending_approval` (numeric(5,2), NOT NULL DEFAULT 0.0)
- `closing_balance` (numeric(5,2), NOT NULL DEFAULT 0.0)

#### `leave_encashments`
As built (2026-12-07). An employee's request to be paid for unused days of an encashable leave type in a year. FKs (restrict) to `employees`, `leave_types` and `payroll_runs`, plus `fk_leave_encashments_company_id_same_tenant`; indexes `(company_id, status)`, `(employee_id, year)` and `payroll_run_id`. As built, `leave_types` has `is_encashable`, `encash_max_days_per_year` and `encash_min_balance` (numeric(5,2)) and `leave_balances` has `encashed_days` (numeric(5,2), part of the used days).
- `company_id`, `employee_id`, `leave_type_id` (int, NOT NULL), `year` (int, NOT NULL), `days` (numeric(5,2), NOT NULL)
- `reason` (varchar(500), NULL), `status` (int, NOT NULL) -- 1 Pending, 2 Approved, 3 Rejected, 4 Cancelled; `requested_at` (timestamptz, NOT NULL)
- `decided_by_name` (varchar(150), NULL), `decided_at` (timestamptz, NULL), `decision_note` (varchar(500), NULL)
- `payroll_run_id` (int, NULL), `paid_amount` (numeric(18,2), NULL) -- set when the approving payroll run is approved

Rules: while pending the days are held as pending in that year's balance; approval moves them to used and to `encashed_days`, rejecting or withdrawing releases them. One pending request per employee and type; approved plus pending days stay within the type's yearly limit, and the balance left must not fall below the days to keep.

#### `leave_requests`
- `employee_id` (int, FK to `employees`, NOT NULL)
- `leave_type_id` (int, FK to `leave_types`, NOT NULL)
- `start_date` (date, NOT NULL)
- `end_date` (date, NOT NULL)
- `is_half_day` (bool, NOT NULL DEFAULT false)
- `half_day_session` (varchar(20), NULL) -- FirstHalf, SecondHalf
- `total_days` (numeric(4,2), NOT NULL)
- `reason` (varchar(500), NOT NULL)
- `attachment_url` (varchar(500), NULL)
- `status` (varchar(30), NOT NULL DEFAULT 'PendingManager') -- PendingManager, PendingHR, Approved, Rejected, Cancelled

#### `leave_approvals`
- `leave_request_id` (int, FK to `leave_requests`, NOT NULL)
- `approver_employee_id` (int, FK to `employees`, NOT NULL)
- `level` (int, NOT NULL DEFAULT 1)
- `status` (varchar(30), NOT NULL) -- Approved, Rejected
- `action_at` (timestamptz, NOT NULL)
- `comments` (varchar(500), NULL)

### 11.8 Payroll, Compensation & Statutory Tables
#### `payheads`
- `company_id` (int, FK to `companies`, NOT NULL)
- `code` (varchar(50), NOT NULL) -- BASIC, HRA, DA, SPECIAL_ALLOW, CONVEYANCE, BONUS, PF_EMPLOYEE, ESIC_EMPLOYEE, PT, TDS
- `name` (varchar(100), NOT NULL)
- `type` (varchar(20), NOT NULL) -- Earning, Deduction
- `category` (varchar(30), NOT NULL) -- Fixed, Variable, Statutory, Reimbursement
- `calculation_type` (varchar(30), NOT NULL) -- FlatAmount, PercentageOfBasic, PercentageOfGross, Formula
- `calculation_formula` (varchar(200), NULL)
- `is_taxable` (bool, NOT NULL DEFAULT true)
- `is_part_of_epf` (bool, NOT NULL DEFAULT true)
- `is_part_of_esic` (bool, NOT NULL DEFAULT true)

As built (2026-12-04). Company-scoped, same-tenant FK `fk_payheads_company_id_same_tenant`. Columns: `code` varchar(20) (capitals, letters, digits and underscores, never `BASIC`), `name` varchar(100), `type` (1 Earning, 2 Deduction), `category` (1 Fixed, 2 Variable, 3 Reimbursement, 4 Statutory), `calculation_type` (1 fixed amount, 2 % of basic, 3 % of gross, 4 formula), `default_value` numeric(14,2), `formula` varchar(300) (only when 4; see the formula payheads note), `is_taxable`, `is_active` (offered for new structures). Index `(company_id, code)` UNIQUE where not deleted. `is_pf_wage` and `is_esi_wage` (see the PF and ESI wages note) stand for `is_part_of_epf` / `is_part_of_esic`. There is no `salary_structure_items` link table: a structure keeps its own lines in `salary_components` (copied from a payhead when picked), and a payhead's use is counted by its code in the company's structures. Provisioning and company creation seed ten usual payheads (HRA 40% of basic, conveyance 1600, medical 1250, special, bonus, LTA, and the statutory PF 12% of basic, ESI 0.75% of gross, PT 200, TDS); migration `AddPayheads` added them to every existing company.

#### `salary_structures`
- `employee_id` (int, FK to `employees`, NOT NULL)
- `effective_from` (date, NOT NULL)
- `annual_ctc` (numeric(14,2), NOT NULL)
- `monthly_gross` (numeric(14,2), NOT NULL)
- `status` (varchar(20), NOT NULL DEFAULT 'Active') -- Draft, Active, Superseded

#### `salary_structure_items`
- `salary_structure_id` (int, FK to `salary_structures`, NOT NULL)
- `payhead_id` (int, FK to `payheads`, NOT NULL)
- `monthly_amount` (numeric(12,2), NOT NULL)
- `annual_amount` (numeric(14,2), NOT NULL)

#### `payroll_runs`
- `company_id` (int, FK to `companies`, NOT NULL)
- `month` (int, NOT NULL)
- `year` (int, NOT NULL)
- `processing_date` (date, NOT NULL)
- `total_employees_count` (int, NOT NULL DEFAULT 0)
- `total_gross_wages` (numeric(16,2), NOT NULL DEFAULT 0.0)
- `total_deductions` (numeric(16,2), NOT NULL DEFAULT 0.0)
- `total_net_payable` (numeric(16,2), NOT NULL DEFAULT 0.0)
- `status` (varchar(30), NOT NULL DEFAULT 'Draft') -- Draft, Processing, Processed, Approved, Locked, Paid
- `approved_by_user_id` (int, FK to `users`, NULL)
- `approved_at` (timestamptz, NULL)

#### `payroll_run_details`
- `payroll_run_id` (int, FK to `payroll_runs`, NOT NULL)
- `employee_id` (int, FK to `employees`, NOT NULL)
- `total_calendar_days` (int, NOT NULL)
- `payable_days` (numeric(4,2), NOT NULL)
- `lop_days` (numeric(4,2), NOT NULL DEFAULT 0.0)
- `ot_hours` (numeric(5,2), NOT NULL DEFAULT 0.0)
- `basic_pay` (numeric(12,2), NOT NULL)
- `gross_earnings` (numeric(12,2), NOT NULL)
- `epf_employee` (numeric(10,2), NOT NULL DEFAULT 0.0)
- `epf_employer` (numeric(10,2), NOT NULL DEFAULT 0.0)
- `esic_employee` (numeric(10,2), NOT NULL DEFAULT 0.0)
- `esic_employer` (numeric(10,2), NOT NULL DEFAULT 0.0)
- `professional_tax` (numeric(10,2), NOT NULL DEFAULT 0.0)
- `tds_amount` (numeric(10,2), NOT NULL DEFAULT 0.0)
- `loan_recovery` (numeric(10,2), NOT NULL DEFAULT 0.0)
- `other_deductions` (numeric(10,2), NOT NULL DEFAULT 0.0)
- `total_deductions` (numeric(12,2), NOT NULL)
- `net_salary` (numeric(12,2), NOT NULL)
- `earnings_json` (jsonb, NOT NULL)
- `deductions_json` (jsonb, NOT NULL)
- `payslip_pdf_url` (varchar(500), NULL)
- `disbursement_status` (varchar(30), NOT NULL DEFAULT 'Pending')

#### `tax_declarations` (implemented 2026-12-03)
- `tenant_id` (int, NOT NULL) -- RLS `tenant_isolation`; composite same-tenant FKs to `employees` and `companies`
- `company_id` (int, FK to `companies`, NOT NULL)
- `employee_id` (int, FK to `employees`, NOT NULL, ON DELETE RESTRICT)
- `financial_year_start` (int, NOT NULL) -- the April it starts in; unique with `employee_id`
- `regime` (int, NOT NULL) -- 1 Old, 2 New (new regime stores zero deductions)
- `section80c`, `section80d`, `rent_paid_annual`, `home_loan_interest`, `other_deductions` (numeric(18,2), NOT NULL) -- caps 1,50,000 / 1,00,000 / — / 2,00,000 / —
- `status` (int, NOT NULL) -- 1 Submitted, 2 Verified (locked), 3 Rejected (sent back with a comment)
- `reviewer_comments` (varchar(500), NULL), `submitted_at` (timestamptz), `reviewed_at` (timestamptz, NULL), `reviewed_by_user_id` (int, NULL)
- Index `(company_id, financial_year_start, status)`

#### `tax_declaration_proofs` (implemented 2026-12-08, FR-29.5)
- `tenant_id` (int, NOT NULL) -- RLS `tenant_isolation`; same-tenant FK `fk_tax_declaration_proofs_company_id_same_tenant` to `companies`
- `company_id` (int, NOT NULL), `tax_declaration_id` (int, FK to `tax_declarations`, ON DELETE CASCADE, indexed)
- `section` (int, NOT NULL) -- `TaxProofSection`: 1 80C, 2 80D, 3 rent, 4 home-loan interest, 5 other
- `amount` (numeric(18,2)), `description` (varchar(200), NULL)
- `file_key` (varchar(500); storage folder `tax-proofs`), `file_name` (varchar(255)), `content_type` (varchar(100)), `size_bytes` (bigint), `uploaded_at` (timestamptz)
- `status` (int) -- `TaxProofStatus`: 1 Pending, 2 Verified, 3 Rejected; `reviewer_comments` (varchar(500), NULL), `reviewed_at`, `reviewed_by_user_id`
- `tax_declarations` gained `proofs_closed_at` (timestamptz, NULL) and `proofs_closed_by_user_id` (int, NULL). Migration `AddTaxDeclarationProofs`.

**Statutory lines (implemented 2026-12-03).** Salary structure lines with the codes `PF`, `ESI`, `PT` and `TDS` are the employee's statutory deductions; returns read them from payslips of approved or paid runs only. EPF wages are the payslip's `pf_wages` (the `BASIC` line on payslips from before it was kept). Employer PF = 12% of EPF wages, split into EPS = 8.33% of min(EPF wages, 15,000) and the rest to EPF; employer ESI = 3.25% of the payslip's `esi_wages` (gross less reimbursements on older payslips) when the employee has an ESI line, and the ESIC return's wages are the same. See the PF and ESI wages note. Amounts in files are whole rupees, halves away from zero.

### 11.9 Loans, Advances & Expense Tables
Both `loan_records` and `expense_claims` are company-scoped (`company_id` NOT NULL, same-tenant FK to `companies`, index `(company_id, status)`).

#### `loan_records`
- `company_id` (int, FK to `companies`, NOT NULL)
- `employee_id` (int, FK to `employees`, NOT NULL)
- `loan_type` (int, NOT NULL) -- 1 SalaryAdvance, 2 PersonalLoan, 3 EmergencyLoan
- `principal_amount` (numeric(12,2), NOT NULL)
- `tenure_months` (int, NOT NULL)
- `monthly_emi` (numeric(10,2), NOT NULL)
- `total_repaid` (numeric(12,2), NOT NULL DEFAULT 0.0)
- `remaining_balance` (numeric(12,2), NOT NULL)
- `disbursement_date` (date, NOT NULL) -- the request date until approved, then the payout date
- `status` (int, NOT NULL) -- 1 PendingApproval, 2 Active, 3 Closed, 4 Rejected
- `reason`, `rejection_reason` (varchar(500))
- `approved_by_user_id` (int, NULL), `approved_at` (timestamptz, NULL)

#### `loan_emi_schedules`
Built on approval: one row per month, due on the last day of each month from the month after the payout; the last instalment takes the rounding.
- `loan_record_id` (int, FK to `loan_records`, NOT NULL)
- `installment_number` (int, NOT NULL)
- `due_date` (date, NOT NULL)
- `emi_amount`, `principal_component`, `interest_component` (numeric(10,2), NOT NULL)
- `is_paid` (bool, NOT NULL DEFAULT false), `paid_at` (timestamptz, NULL)
- `payroll_run_id` (int, NULL) -- the run that recovered it

#### `expense_claims`
- `company_id` (int, FK to `companies`, NOT NULL)
- `employee_id` (int, FK to `employees`, NOT NULL)
- `category` (varchar(50), NOT NULL) -- Travel, Lodging, Meals, ClientMeeting, Fuel, Stationery
- `expense_date` (date, NOT NULL)
- `amount` (numeric(10,2), NOT NULL)
- `merchant_name` (varchar(150), NULL)
- `description` (varchar(500), NOT NULL)
- `receipt_url` (varchar(500), NULL) -- storage id of the receipt (Cloudinary, or `local/...` with `Storage:Provider=Local`)
- `receipt_file_name` (varchar(255), NULL), `receipt_content_type` (varchar(100), NULL) -- PDF, JPG, PNG or WEBP up to 5 MB
- `status` (int, NOT NULL) -- 1 Submitted, 2 ManagerApproved, 3 FinanceApproved, 4 Reimbursed, 5 Rejected
- `rejection_reason` (varchar(500), NULL)
- `payroll_run_id` (int, NULL, indexed) -- the run that paid it
- `travel_month` (date, NULL) -- first day of the month a travel-allowance claim is for (FR-27.3); NULL for other claims
- `travel_km` (numeric(10,1), NULL), `travel_rate_per_km` (numeric(10,2), NULL) -- what a travel-allowance claim was worked out from
- Unique index `ux_expense_claims_employee_travel_month` on `(employee_id, travel_month)` filtered to `travel_month IS NOT NULL AND status <> 5`: one open travel-allowance claim per person and month; the plain `employee_id` index stays. Migration `AddTravelAllowanceClaims` (2026-12-08).

Review rules: nobody acts on their own claim; the claimant's reporting manager (`expenses.approve`) approves or rejects `Submitted` claims of direct reports; finance (`expenses.finance`) approves `Submitted` or `ManagerApproved` claims and can reject until paid. The claims list shows finance every claim and a manager only their direct reports' claims. Loan requests are reviewed with `loans.approve`; an employee can have one pending request at a time.

#### `overtime_requests`
Company-scoped (`company_id` NOT NULL, same-tenant FK to `companies`). Indexes: `(employee_id, overtime_date)`, `(company_id, status)`, `overtime_date`, `payroll_run_id`.
- `employee_id` (int, FK to `employees`, NOT NULL)
- `overtime_date` (date, NOT NULL); `start_time`, `end_time` (time, NOT NULL) -- an end at or before the start is the next day
- `hours_requested` (numeric, NOT NULL) -- 0.5 to 12, worked out from the times
- `reason` (varchar(500), NOT NULL)
- `status` (int, NOT NULL) -- 1 Pending, 3 Approved, 4 Rejected, 5 Cancelled (2 is no longer used; old rows were moved to 1)
- `reviewed_by_user_id` (int, NULL), `reviewed_at` (timestamptz, NULL), `review_comments` (varchar(500), NULL) -- needed when rejecting
- `payroll_run_id` (int, NULL), `paid_amount` (numeric(12,2), NULL) -- set when the run that pays it is approved

Rules: a request is for a date within the last 60 days or the next 30, on or after joining and not after the last working day, and at most one pending or approved request per employee per day. Review is a single step: the employee's reporting manager (`overtime.approve`) or HR (`overtime.manage`) approves or rejects. Nobody reviews their own request. The employee can cancel only while it is pending. Managers see their direct reports' requests; HR sees the whole company.

### 11.10 Field GPS & Live Tracking Tables
#### `field_visits`
- `employee_id` (int, FK to `employees`, NOT NULL)
- `client_name` (varchar(150), NOT NULL)
- `visit_purpose` (varchar(250), NOT NULL)
- `check_in_time` (timestamptz, NOT NULL)
- `check_in_latitude` (numeric(10,8), NOT NULL)
- `check_in_longitude` (numeric(11,8), NOT NULL)
- `check_in_address` (varchar(300), NOT NULL)
- `check_out_time` (timestamptz, NULL)
- `check_out_latitude` (numeric(10,8), NULL)
- `check_out_longitude` (numeric(11,8), NULL)
- `distance_traveled_km` (numeric(6,2), NOT NULL DEFAULT 0.0)
- `meeting_notes` (varchar(1000), NULL)
- `signature_url` (varchar(500), NULL)

#### `field_gps_pings`
- `employee_id` (int, FK to `employees`, NOT NULL)
- `ping_time` (timestamptz, NOT NULL)
- `latitude` (numeric(10,8), NOT NULL)
- `longitude` (numeric(11,8), NOT NULL)
- `accuracy_meters` (numeric(6,2), NULL)
- `battery_percentage` (int, NULL)

As built (2026-12-04). Both tables are company-scoped (`company_id`, the employee's company, same-tenant FK to `companies`; migration `AddFieldTrackingCompany` filled it from the employee). `field_visits`: indexes `(company_id, check_in_time)` and `(employee_id, check_in_time)`; `check_in_address` is empty when none was given; `distance_traveled_km` is the kilometres travelled to reach the visit, worked out by the server; `signature_url` is not used yet. `field_gps_pings`: the time column is `recorded_at` (the phone's time), `accuracy_meters` numeric(8,2) NOT NULL (0 when unknown), `battery_percentage` nullable; indexes `(company_id, recorded_at)` and `(employee_id, recorded_at)`. Pings are kept; there is no retention job or partitioning yet.

### 11.11 Assets, Tasks & Performance Tables
#### `assets`
As built (2026-12-03). Company-scoped, same-tenant FK to `companies`; indexes `(company_id, asset_tag)` UNIQUE and `(company_id, status)`.
- `company_id` (int, FK to `companies`, NOT NULL)
- `name` (varchar(150), NOT NULL)
- `asset_tag` (varchar(50), NOT NULL, UNIQUE per company) -- stored upper case; letters, digits, `.`, `_`, `/`, `-`
- `category` (varchar(100), NOT NULL) -- free text (Laptop, Phone, Vehicle...); the form suggests the ones in use
- `serial_number` (varchar(100), NULL)
- `purchase_cost` (numeric(18,2), NULL), `purchase_date` (date, NULL, not in the future)
- `notes` (varchar(500), NULL)
- `status` (int, NOT NULL) -- 1 Available, 2 Assigned, 3 InRepair, 4 Retired

#### `asset_assignments`
One row per hand-over; the open one (`returned_date` NULL) is who has the asset now. Same-tenant FKs to `assets` and `employees`; index `(employee_id, returned_date)`.
- `asset_id` (int, FK to `assets`, NOT NULL), `employee_id` (int, FK to `employees`, NOT NULL, restrict on delete)
- `assigned_date` (date, NOT NULL), `notes` (varchar(500), NULL), `assigned_by_user_id` (int, NULL)
- `returned_date` (date, NULL), `return_condition` (varchar(500), NULL), `returned_by_user_id` (int, NULL)

Rules: only an Available asset is assigned, to an employee of the asset's company who has not left, on a day that is not in the future, not before they joined and not before the asset last came back. Taking it back (on or after the hand-over day, not in the future) makes it Available, or InRepair when it needs repair (a note is then required). Available assets can go to repair; InRepair comes back to Available; Available or InRepair assets can be retired, which is final.

#### `asset_repairs`
As built (2026-12-07). One row per trip of an asset to repair or maintenance; the open one (`returned_date` NULL) is the repair it is in now. FK to `assets` (cascade); indexes `(asset_id, returned_date)` and `(tenant_id, sent_date)`.
- `asset_id` (int, FK to `assets`, NOT NULL)
- `sent_date` (date, NOT NULL), `issue` (varchar(500), NOT NULL), `vendor` (varchar(150), NULL), `sent_by_user_id` (int, NULL)
- `returned_date` (date, NULL), `cost` (numeric(18,2), NULL), `outcome` (int, NULL) -- 1 Fixed, 2 WrittenOff; `return_notes` (varchar(500), NULL), `closed_by_user_id` (int, NULL)

Rules: sending opens a repair (an Available asset, a day not in the future and not before it last came back from an employee or from repair); taking an asset back with "needs repair" opens one with the return condition as the issue. Coming back (not before it was sent, not in the future) closes it as Fixed with an optional cost, note and vendor; retiring an asset in repair closes it as WrittenOff on that day. The migration `AddAssetRepairs` opened a repair for every asset already in repair, dated the day it last came back from an employee.

#### `task_items`
As built (2026-12-03). Company-scoped; same-tenant FKs to `companies` and `employees`; indexes `(company_id, status)`, `(assigned_to_employee_id, status)` and `created_by`.
- `company_id` (int, FK to `companies`, NOT NULL)
- `title` (varchar(200), NOT NULL), `description` (varchar(2000), NULL)
- `assigned_to_employee_id` (int, FK to `employees`, NOT NULL) -- who does the work
- `created_by_employee_id` (int, FK to `employees`, NULL), `created_by_name` (varchar(150), NOT NULL) -- who gave it, kept as shown at the time
- `created_by` (uuid, NULL) -- the giving user; decides who may review, edit, reassign, cancel and reopen
- `priority` (int, NOT NULL) -- 1 Low, 2 Medium, 3 High, 4 Urgent
- `due_date` (date, NOT NULL), `completed_at` (timestamptz, NULL)
- `status` (int, NOT NULL) -- 1 ToDo, 2 InProgress, 3 InReview, 4 Completed, 5 Cancelled

#### `task_comments`
Comments and the activity log of a task, oldest first. Same-tenant FK to `task_items` (cascade delete); index `(task_item_id, created_at)`; row-level security.
- `task_item_id` (int, FK to `task_items`, NOT NULL)
- `kind` (int, NOT NULL) -- 1 Comment, 2 Activity (written by the system: created, started, handed in, sent back, done, reopened, cancelled, reassigned, edited)
- `author_user_id` (int, NULL), `author_name` (varchar(150), NOT NULL), `body` (varchar(2000), NOT NULL), `created_at` (timestamptz, NOT NULL)

Rules: anyone may add a task for themselves; a manager (`tasks.create`) may give tasks to their direct reports; HR (`tasks.manage`) to any current employee of the active company. The assignee starts work, can move it back to To do, and hands it in for review; the person who gave it (or HR) marks it done or sends it back with a comment, and can edit, reassign (back to To do) or cancel it while open and reopen it when done. A task someone set for themselves has no review step: they mark it done directly. Nobody approves their own work. Due dates cannot be in the past; an open task past its due date (IST) is overdue. Managers see their reports' tasks and the tasks they gave; HR sees all; the assignee sees their own.

#### `performance_cycles`
As built (2026-12-03). Company-scoped; same-tenant FK to `companies`; `(company_id, name)` UNIQUE; row-level security.
- `company_id` (int, FK to `companies`, NOT NULL)
- `name` (varchar(100), NOT NULL, UNIQUE per company) -- e.g. "H1 2026"
- `period_start`, `period_end` (date, NOT NULL) -- the period being reviewed; the end is not before the start
- `due_date` (date, NOT NULL) -- reviews due; not before the period starts
- `status` (int, NOT NULL) -- 1 Open, 2 Closed; `closed_at` (timestamptz, NULL)

#### `appraisals`
One review per employee per cycle. Same-tenant FKs to `companies`, `performance_cycles` and `employees` (employee and reviewer); indexes `(cycle_id, employee_id)` UNIQUE, `(reviewer_employee_id, status)` and `(company_id, status)`.
- `company_id` (int, NOT NULL), `cycle_id` (int, FK to `performance_cycles`, NOT NULL), `employee_id` (int, FK to `employees`, NOT NULL)
- `reviewer_employee_id` (int, FK to `employees`, NULL) -- the manager who writes the manager review; NULL means HR writes it
- `status` (int, NOT NULL) -- 2 PendingSelfReview, 3 PendingManagerReview, 5 ReadyToFinalize, 4 Finalized
- `self_review_rating` (int 1–5, NULL), `self_review_comments` (varchar(4000), NULL), `self_reviewed_at` (timestamptz, NULL), `self_review_skipped` (bool)
- `manager_review_rating` (int 1–5, NULL), `manager_review_comments` (varchar(4000), NULL), `manager_reviewed_at` (timestamptz, NULL), `manager_reviewed_by_name` (varchar(150), NULL)
- `final_rating` (int 1–5, NULL), `final_comments` (varchar(4000), NULL), `finalized_at` (timestamptz, NULL), `finalized_by_name` (varchar(150), NULL)

#### `goals`
Company-scoped; same-tenant FKs to `companies` and `employees`; indexes `(employee_id, status)` and `(company_id, status)`.
- `company_id` (int, NOT NULL), `employee_id` (int, FK to `employees`, NOT NULL)
- `title` (varchar(200), NOT NULL), `description` (varchar(2000), NULL), `target_date` (date, NOT NULL, not in the past when set)
- `progress_percentage` (int 0–100, NOT NULL), `progress_note` (varchar(500), NULL), `progress_updated_at` (timestamptz, NULL)
- `status` (int, NOT NULL) -- 1 InProgress, 2 Completed (progress 100), 3 Cancelled; `completed_at` (timestamptz, NULL)
- `set_by_name` (varchar(150), NOT NULL) -- who set the goal, as shown at the time

Rules: HR (`performance.manage`) opens a cycle and adds everyone (current employees who joined by the end of the period) or chosen employees; the reviewer is the employee's manager at that moment, or HR when they have none. The employee writes a self review (rating 1–5 with comments), then the reviewer writes the manager review, then HR signs off the final rating (starts at the manager's rating). The employee sees the manager review and final rating only once final. HR can skip a self review, return a review to the manager, change the reviewer before the manager review, and remove an unfinished review. Nobody reviews or signs off their own review. A cycle closes only when every review in it is final; a closed cycle is read-only. Goals: anyone sets their own; a manager (`performance.view`) sets and updates goals for direct reports; HR for any current employee. Progress 100 completes a goal, a lower value reopens it; cancelled goals do not move. The migration `AddPerformanceCycles` turned old period/year rows into cycles and carried old scores over as final ratings.

### 11.12 Helpdesk, Documents, Policies & Governance Tables
#### `helpdesk_tickets`
- `company_id` (int, FK to `companies`, NOT NULL)
- `ticket_number` (varchar(50), UNIQUE per company, NOT NULL)
- `raised_by_employee_id` (int, FK to `employees`, NOT NULL)
- `assigned_to_employee_id` (int, FK to `employees`, NULL)
- `category` (varchar(50), NOT NULL) -- Payroll, Attendance, ITSupport, Admin, HRPolicy
- `subject` (varchar(200), NOT NULL)
- `description` (varchar(2000), NOT NULL)
- `priority` (varchar(20), NOT NULL DEFAULT 'Medium')
- `status` (varchar(30), NOT NULL DEFAULT 'Open') -- Open, Assigned, InProgress, Resolved, Closed
- `resolution_notes` (varchar(2000), NULL)
- `resolved_at`, `closed_at` (timestamptz, NULL)

#### `helpdesk_ticket_comments`
- `ticket_id` (int, FK to `helpdesk_tickets`, NOT NULL, same tenant)
- `kind` (int, NOT NULL) -- 1 reply, 2 internal note, 3 activity
- `author_user_id` (int, NULL)
- `author_name` (varchar(150), NOT NULL)
- `body` (varchar(2000), NOT NULL)

#### `documents`
- `company_id` (int, FK to `companies`, NOT NULL; same-tenant composite FK)
- `employee_id` (int, FK to `employees` (restrict), NULL; same-tenant composite FK) -- NULL for a company document; index (`company_id`, `employee_id`)
- `title` (varchar(200), NOT NULL)
- `category` (int, NOT NULL) -- 1 Aadhaar, 2 PAN, 3 Passport, 4 Photo, 5 Education, 6 Experience, 7 Bank proof, 8 Contract, 9 Visa, 10 Licence, 11 Certificate, 12 Insurance, 13 Other
- `issue_date` (date, NULL), `expiry_date` (date, NULL) -- expiry never before issue; index (`company_id`, `expiry_date`)
- `is_shared` (bool, NOT NULL) -- a company document every employee may see; only when `employee_id` is NULL
- `file_key` (varchar(500), NOT NULL) -- storage key, never a public URL; `file_name` (varchar(255)), `content_type` (varchar(100)), `file_size_bytes` (bigint) -- PDF, JPG, PNG, WEBP, DOC or DOCX, at most 10 MB
- `status` (int, NOT NULL DEFAULT 2) -- 1 Submitted (waits for HR), 2 Verified, 3 Rejected
- `uploaded_by_name` (varchar(200), NULL), `uploaded_at` (timestamptz, NOT NULL) -- of the current file
- `reviewed_by_name` (varchar(200), NULL), `reviewed_at` (timestamptz, NULL), `reject_reason` (varchar(500), NULL)
- Soft delete (`is_deleted`, `deleted_at`); the file is kept. RLS on `tenant_id`

#### `policies`
- `company_id` (int, FK to `companies`, NOT NULL; same-tenant composite FK); index (`company_id`, `status`)
- `title` (varchar(200), NOT NULL), `summary` (varchar(1000), NULL)
- `category` (int, NOT NULL DEFAULT 8) -- 1 People, 2 Leave and attendance, 3 Conduct, 4 IT and security, 5 Health and safety, 6 Travel and expenses, 7 Pay and benefits, 8 Other
- `requires_acknowledgment` (bool, NOT NULL) -- every employee confirms each published version
- `status` (int, NOT NULL DEFAULT 1) -- 1 Draft (never published), 2 Published, 3 Archived (hidden from employees)
- `current_version_number` (int, NOT NULL) -- the version in force; 0 until first published
- Soft delete (only a never-published draft). Principal of `ak_policies_tenant_id_id`. RLS on `tenant_id`

#### `policy_versions`
- `company_id` (int, NOT NULL), `policy_id` (int, FK to `policies` (cascade), NOT NULL) -- same-tenant composite FKs; unique (`policy_id`, `number`)
- `number` (int, NOT NULL) -- 1, 2, 3…; at most one unpublished draft per policy
- `is_published` (bool, NOT NULL) -- a published version never changes
- `content` (text, NULL) -- the policy text, at most 100,000 characters
- `file_key` (varchar(500), NULL), `file_name` (varchar(255)), `content_type` (varchar(100)), `file_size_bytes` (bigint) -- optional PDF or Word file, at most 10 MB, served only through the API; text or a file is required to publish
- `change_note` (varchar(1000), NULL), `effective_date` (date, NOT NULL)
- `published_by_name` (varchar(200), NULL), `published_at` (timestamptz, NULL). RLS on `tenant_id`

#### `policy_acknowledgments`
- `company_id`, `policy_id` (cascade), `policy_version_id` (restrict), `employee_id` (restrict) -- all same-tenant composite FKs; unique (`policy_version_id`, `employee_id`); index (`policy_id`, `employee_id`)
- `acknowledged_at` (timestamptz, NOT NULL) -- one per employee per version; a new version asks again. No IP address is stored. RLS on `tenant_id`

#### `audit_logs`
- `tenant_id` (int, FK to `tenants`, NULL) -- NULL = platform event
- `company_id` (int, FK to `companies`, NULL)
- `impersonated_by_user_id` (int, FK to `users`, NULL) -- platform user in support mode
- `user_id` (int, FK to `users`, NOT NULL)
- `user_email` (varchar(150), NOT NULL)
- `entity_name` (varchar(100), NOT NULL)
- `entity_id` (varchar(100), NOT NULL)
- `action` (varchar(50), NOT NULL) -- Create, Update, Delete, Approve, Finalize, Login, SupportAccess, TenantSuspended, CompanySwitched
- `old_values_json` (jsonb, NULL)
- `new_values_json` (jsonb, NULL)
- `ip_address` (varchar(50), NOT NULL)
- `user_agent` (varchar(300), NOT NULL)
- `reason` (varchar(500), NULL) -- also holds `X-Support-Reason` for support-mode writes

As built (2026-12-04). Columns are `user_id` and `actor_email` (both NULL for system changes), `action` (Created, Updated, Deleted, Restored, SupportAccess, SupportWrite), `entity_name` (the record's class name), `entity_id` (the key, `a:b` for two-part keys), `old_values` / `new_values` (text holding a JSON object of field → value as text), `ip_address`, `user_agent` varchar(500), `timestamp`, `company_id` (the record's company, else the caller's active one; NULL for organization-wide rows), `via_support` (bool; migration `AddAuditTrail` set it on the existing support rows). There is no `impersonated_by_user_id` or `reason` column: in support mode `user_id` is the platform user and `via_support` is true, and the support reason is in `new_values` of the `SupportAccess`/`SupportWrite` row. Indexes `(tenant_id, timestamp)` and `(tenant_id, entity_name, entity_id)`. Rows are written by `AuditTrailInterceptor` (§12.38) and `SupportAccessAuditor`, never updated.

### 11.13 AI Assistant, Analytics & Communication Tables
#### `notifications` *(Tenant scope; platform broadcasts are fanned out per tenant)*
- `user_id` (int, FK to `users`, NOT NULL)
- `title` (varchar(200), NOT NULL)
- `message` (varchar(1000), NOT NULL)
- `type` (int, NOT NULL) -- 1 Info, 2 Warning, 3 Success, 4 Alert (decides the icon; what happened is in the title)
- `is_read` (bool, NOT NULL DEFAULT false)
- `read_at` (timestamptz, NULL)
- `action_url` (varchar(500), NULL) -- a portal path such as `/app/leave/my`; the web app follows only `/app/...` links
- `created_at` (timestamptz, NOT NULL); index (`user_id`, `is_read`)

#### `announcements` *(Company scope; as built 2026-12-11)*
- `company_id` (int, FK to `companies`, restrict; same-tenant key `(tenant_id, company_id)`)
- `branch_id` (int, NULL, FK to `branches`, restrict; same-tenant key `(tenant_id, branch_id)`) -- NULL: the whole company
- `title` (varchar(150), NOT NULL) -- 2 to 150 characters, trimmed
- `body` (varchar(2000), NOT NULL) -- plain text, 1 to 2000 characters, trimmed
- `starts_on` (date, NOT NULL), `ends_on` (date, NULL; not before `starts_on`; NULL: no end)
- `is_pinned` (bool, NOT NULL)
- `created_by_name` (varchar(150), NOT NULL) -- the poster's name when posted; `created_by` holds their user uuid
- `uuid` (unique), audit and soft-delete columns, `tenant_id`; `ak_announcements_tenant_id_id`; indexes (`company_id`, `starts_on`), `branch_id`, `tenant_id`; row-level security `tenant_isolation`

### 11.14 Training & Development Tables
#### `training_programs`
- `company_id` (int, FK to `companies`, NOT NULL; same-tenant composite FK)
- `title` (varchar(200), NOT NULL), `description` (varchar(2000), NULL)
- `category` (int, NOT NULL) -- 1 Technical, 2 Soft skills, 3 Compliance, 4 Safety, 5 Induction, 6 Leadership, 7 Other
- `mode` (int, NOT NULL) -- 1 Classroom, 2 Online, 3 External
- `trainer_name` (varchar(150), NOT NULL), `location` (varchar(300), NULL) -- room, address or meeting link
- `start_date`, `end_date` (date, NOT NULL) -- at most 366 days
- `capacity` (int, NULL) -- seats, 1–1000; NULL is no limit; never below the people enrolled
- `allow_self_enrol` (bool, NOT NULL) -- employees may sign up until the first day
- `status` (int, NOT NULL) -- 1 Draft, 2 Open, 3 Completed, 4 Cancelled; index (`company_id`, `status`, `start_date`)
- `completed_at` (timestamptz, NULL), `cancel_reason` (varchar(500), NULL)
- RLS on `tenant_id`

#### `training_enrollments`
- `company_id`, `training_program_id` (cascade), `employee_id` (restrict) (int, NOT NULL; same-tenant composite FKs); unique (`training_program_id`, `employee_id`), index (`company_id`, `employee_id`)
- `status` (int, NOT NULL) -- 1 Enrolled, 2 Completed, 3 Not completed, 4 Withdrawn (a withdrawn row is reused when the person joins again)
- `nominated_by_name` (varchar(200), NULL) -- NULL when the employee signed up themselves; `enrolled_at` (timestamptz, NOT NULL)
- `completed_at` (timestamptz, NULL), `score` (int, NULL) -- 0–100, only when completed
- `rating` (int, NULL) -- 1–5, given once by the employee after completing; `feedback` (varchar(1000), NULL), `feedback_at` (timestamptz, NULL)
- RLS on `tenant_id`

---

## 12. Comprehensive Module Architecture (37 Modules)

Every functional module is implemented as an isolated MediatR vertical slice mapped to FRD requirements (`FR-01` through `FR-37`).

> **Tenancy invariants for every module below** (spec §5, §17): entities carry the scope markers from §6.2; commands never take `TenantId`; any `companyUuid` input is validated against `ITenantContext.AllowedCompanyIds`; referenced entities are loaded through the filtered context (cross-tenant → 404); controllers carry `[RequiresModule(ModuleCodes.X)]`; "current company" operations (payroll run, statutory exports, company dashboard, holiday calendar) add `CompanyId == _tenant.CompanyId`; background jobs run per tenant; every new list/get/update endpoint gets an isolation test.

```
Workora.Application/Features/{Module}/
├── Commands/{Action}/
│   ├── {Action}Command.cs
│   ├── {Action}CommandHandler.cs
│   └── {Action}CommandValidator.cs
├── Queries/{Action}/
│   ├── {Action}Query.cs
│   ├── {Action}QueryHandler.cs
│   └── {Action}QueryValidator.cs
└── DTOs/
    └── {Entity}Dto.cs
```

### 12.1 Platform Subscriptions & Tiered Plans [FR-01]
- **Primary Actor**: Super Admin (Level 1)
- **Traceability**: `FR-01.1` to `FR-01.4`
- **Commands**: `CreateSubscriptionPlanCommand`, `UpdateSubscriptionPlanCommand`, `DeleteSubscriptionPlanCommand`, `SetPlanModulesCommand` *(new)*
- **Queries**: `GetSubscriptionPlanByIdQuery`, `ListSubscriptionPlansQuery`
- **Invariants**: Plan deletion is blocked while any `tenant_subscriptions` row with `is_current` references it (`FR-01.2`). Plan tables are Platform scope (no `tenant_id`). Changing a plan's modules evicts every `tenant:{uuid}` cache entry on that plan.

- **As built (2026-12-10), plan management (FR-01.1, FR-01.2)**: `CreateSubscriptionPlanCommandValidator` and `UpdateSubscriptionPlanCommandValidator` apply `PlanLimits` (name 100, code 30 matching `^[A-Za-z0-9_-]+$`, description 500, price up to 10,000,000, employees 1 to 1,000,000, companies 1 to 1,000, trial 0 to 365), a known billing cycle and `ModuleCodes.IsKnown` for each module. `UpdateSubscriptionPlanCommandHandler` refuses to deactivate the last active plan (`ISubscriptionRepository.AnyOtherActivePlanAsync`). `IsPlanInUseAsync` now counts past subscriptions too, so a plan used before cannot be deleted. Admin app: `app/(admin)/plans/page.tsx` with `features/platform/components/plan-modal.tsx`; module names and the core list are in `packages/shared/constants/modules.ts`.

### 12.2 Organizations & Multi-Tenant Management [FR-02]
- **As built (2026-12-10), top bar (FR-AC.10)**: the portal's header shows the organization name before the company switcher (`components/layout/organization-name.tsx`). `AppShell` (shared by portal and admin) shows `RoleBadge`: the most senior built-in role by `lib/roles.ts` (`primaryRole`, `roleLabel`: Owner, HR admin, Company admin, Finance, Manager, Employee; Super admin, Support, Billing), else the first custom role in teal, with "+N" and the other roles on hover. The account menu lists roles by the same labels.
- **As built (2026-12-11), visual theme (FR-AC.10, FR-AC.11)**: `packages/shared/tailwind.preset.ts` is the one Tailwind preset of both apps (brand scale with `brand-600`/`brand-700` as CSS variables: charcoal in light, honey in dark; `honey`, `ink`, `bg-hatch`, larger radii, `--font-sans` = Outfit via `next/font/google` in each root layout). Each app's `globals.css` holds the colour-field background and the glass materials `glass` (cards, header), `glass-thick` (sidebar, menus, dialogs, sign-in), `glass-thin` (round buttons, pills, tabs, secondary buttons) and `glass-dark` (the dark accent card), each with a dark variant and a near-solid fallback without `backdrop-filter` or under `prefers-reduced-transparency`; `.on-brand` flips text on primary backgrounds to dark in the dark theme. `AppShell` = floating `Sidebar` (folding groups, `use-visible-nav.ts` filters by module and permission and picks the most specific active item) + sticky glass header (`headerStart`, else the home label). Shared `Card`, `DarkCard`, `CardArrow`, `PageHeader`, `Stat`, `Button`, `Badge`, inputs, `DataTable`, `LinkTabs` and `Modal` carry the look, so every page follows. Portal dashboard: `features/dashboard/components/organization-dashboard.tsx` (`HeadlineFigures`, `AttendanceStrip` from the tested `strip.ts`, `AttendanceRingCard`, `PayrollCard`, `PlanCard`, `PendingCard`, `OrganizationCard`) on the existing `GET /api/v1/dashboard/overview`; no API change.
- **As built (2026-12-11), glass component kit (FR-AC.10, FR-AC.11)**: new in `packages/shared/components/ui`: `controls.tsx` (`Switch`, `RadioGroup`, `SegmentedControl`, `PasswordInput`, `SearchInput`, `NumberStepper`, `Slider`, `OtpInput`, `DateRangeInput`, `MultiSelect`, `Combobox`), `navigation.tsx` (`Breadcrumbs`, `BackLink`, `Pagination` with `pageWindow`, `Stepper`, `Menu` on Radix dropdown, `Tabs`), `display.tsx` (`Avatar`/`AvatarGroup` with `initials`, `Divider`, `ProgressBar`, `ProgressRing`, `Tooltip`, `Popover`, `Accordion`, `Timeline`, `KeyValueList`, `StatusDot`, `Kbd`), `charts.tsx` (`BarChart`, `Sparkline`, `DonutChart`; categorical colours `SERIES_STROKE`/`SERIES_DOT` in fixed order, checked for colour-blind separation on the cream and dark surfaces; every multi-colour chart has a legend with values and an `sr-only` table), `interactive.tsx` (`FileDrop` with `fileProblem`/`formatBytes`, `CommandPalette` (Ctrl/⌘ K) with `matchCommands`, `Kanban` with HTML5 drag and a per-card move select). Restyled: `Checkbox` (glass box), `Select` (own chevron), `Toaster` (`glass-thick`), `Alert` (`success` tone). `components/ui-kit/ui-kit.tsx` shows them all, routed at `/app/ui-kit` (portal) and `/ui-kit` (admin). No new packages. Tests: `ui/kit.test.ts`, `ui-kit/ui-kit.test.tsx`.
- **As built (2026-12-11), glass drop-downs and calendar (FR-AC.10)**: `packages/shared/components/ui/pickers.tsx`. The shared `Select` keeps the real `<select>` (label, value, react-hook-form, arrow keys) and only replaces its pop-up: `useGlassSelect` prevents the native list on mouse-down/Enter/Space/F4/Alt+Arrow and opens a listbox read from the select's own options (optgroups, disabled). `Input type="date"` hides the native indicator and `useGlassDate` opens `DateCalendar` on click (focus stays in the field for typing) or Alt+Down/F4 (focus moves into the grid). A pick is written with the native value setter plus bubbling `input`/`change` events (`setNativeValue`), so every form sees it as typing. Panels float in a non-modal Radix dialog, portaled and fixed to the field, so they work inside modal dialogs. Off on coarse pointers (`useCoarsePointer`) and for multiple/size>1 selects. Tests: `ui/pickers.test.tsx`.
- **As built (2026-12-10), organization dashboard (FR-AC.11)**: `GET /api/v1/dashboard/overview` (`Dashboard.View`) returns `DashboardOverviewDto`. `IAnalyticsRepository.GetCompanyKpisAsync(companyId, today)` reads `CompanyKpiData`: active headcount, distinct active employees present (not absent) and on approved leave today, the latest regular payroll run that was not cancelled, waiting leave (manager/HR), expenses (submitted/manager-approved), loans (pending/HR-reviewed), overtime (manager/HR), attendance corrections (pending/manager-approved) and submitted tax declarations, and published jobs with their openings. `AttendanceRate` is present / (headcount - on leave), one decimal, capped at 100, null when nobody is expected. `GetDashboardOverviewQueryHandler` adds `OrganizationSummaryDto` only for the owner (TenantAdmin, not a platform support session): seats and companies used against the plan (`ITenantSubscriptionReader`) and a row per company (active first, the current one marked). The Employee role no longer holds `dashboard.view`, and login no longer adds it to every user's baseline permissions; employees get their own dashboard. The portal Dashboard (menu item now shown to everyone) shows five tiles, "Waiting for a decision" with links to each list, and for the owner an Organization card with usage bars (amber from 80%, red when full) and the company table; `features/dashboard/format.ts` holds the formatting.
- **As built (2026-12-10), employee dashboard (FR-AC.11)**: `GET /api/v1/dashboard/me` (`MyDashboardController`, `[Authorize]` plus the core Reports module gate, no `dashboard.view`) resolves the caller with `ISelfServiceEmployeeResolver` (not linked: a failed response with its message) and reads `IAnalyticsRepository.GetEmployeeDashboardAsync(employeeId)`: the latest payslip of an approved or disbursed run (by period, then id) and the caller's own waiting leave, expenses, loans, overtime, attendance corrections and submitted tax declaration, returned as `MyDashboardDto` (`MyLatestPayslipDto`, `PendingApprovalsDto`). The portal Dashboard shows `EmployeeDashboard` (punch clock `CheckInCard`, latest payslip with PDF, leave `BalanceCards`, "My requests waiting" linking to the employee's own lists; `features/dashboard/my-requests.ts` hides kinds whose module is off unless something is waiting) to everyone without `dashboard.view`, and under "Your day" below the organization dashboard for the admin tier when they are linked to an employee.
- **As built (2026-12-11), employee dashboard people widgets (FR-AC.11)**: `GET /api/v1/dashboard/me/people` (`MyDashboardController`, same `[Authorize]` and Reports module gate) runs `GetMyPeopleQuery` (`GetMyPeopleQueryHandler`). The company is the active one (`ITenantContext`; none: `DashboardMessages.NoCompany`); the caller's employee comes from `ISelfServiceEmployeeResolver` and counts only when it belongs to that company. "Today" is India time. Reads go through `IMyPeopleReader` (`MyPeopleReader`, no tracking, one bounded query each; active = `is_active` and not Resigned or Terminated): `PeopleDatesAsync` (active employees whose birth or joining month is one of the months the 30-day window touches, `PeopleDates.MonthsOf`; projected to uuid, names, designation, dates), `OutTodayAsync` (one row per person: approved leave covering today with the leave type, then, for those not on leave, a field visit checked in during today's field day (`FieldDay.Bounds`) with the latest visit's purpose and client; same branch when the caller has one, never the caller, by name, at most 20), `UpcomingHolidaysAsync` (from today, company-wide plus the caller's branch; company-wide only without a branch; 5) and `RecentLeavesAsync` (the caller's requests by first day, latest first, 5). Announcements come from `IAnnouncementRepository.GetCurrentAsync` as in `announcements/current`. `PeopleDates` (pure) works out the next occurrence (29 February is 28 February outside leap years), days away (window `DashboardLimits.PeopleWindowDays` = 30, today being day 0, so 0 to 29), years for anniversaries (at least 1), the order (nearest, then name) and the caps (10 each). Returns `MyPeopleDto { birthdays: [{employeeUuid, name, designation, photoUrl, date, daysAway, isToday}], anniversaries: [{employeeUuid, name, designation, photoUrl, date, years, daysAway, isToday}], holidays: [{date, name, type (HolidayType number), dayOfWeek}], outToday: [{employeeUuid, name, designation, reason: "leave"|"field", detail}], recentLeaves: [{id, uuid, leaveTypeCode, leaveTypeName, fromDate, toDate, days, status (LeaveRequestStatus number)}], announcements: [AnnouncementDto] }`; the birth year never leaves the server and `photoUrl` is always null (employees have no photo). Without an employee record of the company: no own leave, company-wide holidays and announcements, and birthdays, anniversaries and who is out across the company. Web: `features/dashboard/people.ts` and `components/people-widgets.tsx` on the employee dashboard; `features/announcements` and `/app/announcements` (People group, `announcements.manage`).
- **As built (2026-12-10), payroll run lock (NFR-SEC.6, NFR-PERF.1)**: `PayrollRunLockBehavior` (MediatR, registered after `TransactionBehavior`) runs for commands marked `IPayrollRunCommand` (process, approve, send back, cancel, disburse; `LockedRunId`) or `IPayrollPeriodCommand` (create, off-cycle; `LockedCompanyId` or the active company). `IPayrollRunLock` (Persistence `PayrollRunLock`) begins the command transaction and calls `pg_try_advisory_xact_lock(companyId, -(year*100+month))` (`PayrollLockKey`); if it is taken it throws `ConflictException(PAYROLL_RUN_BUSY)`, which `GlobalExceptionMiddleware` answers with 409. The lock ends with the transaction (commit or rollback).
- **As built (2026-12-28), payroll lock per company (NFR-SEC.6, NFR-PERF.1, NFR-CONC.1)**: replaces the month key above. `PayrollLockKey.For(companyId)` is `(companyId, -1)`, so all payroll commands of a company exclude each other whatever their month: two months approved together both settled the same expense claim. `IPayrollPeriodCommand` is now `IPayrollCompanyCommand` (`LockedCompanyId` only) and also marks `ApproveSalaryRevisionCommand` (a month approved at the same moment was paid at the old salary with no arrears) and `CloseFinancialYearCommand` (a run created at the same moment stayed open in the closed year). `ExpenseClaim`, `LoanRecord`, `OvertimeRequest`, `LeaveEncashment` and `SalaryArrear` have `uint Version` on `xmin` (migration `PayrollSettlementRowVersions`, model only), so rejecting a claim or closing a loan while payroll settles it fails for the later save with 409 `RECORD_CHANGED`. `PayrollSettlementTests` fails when a new entity with a nullable `PayrollRunId` has no row version.
- **As built (2026-12-10), edit conflicts (NFR-CONC.1, DR-7)**: `Company`, `Employee` and `SalaryStructure` have `uint Version` mapped with `IsRowVersion()` to PostgreSQL `xmin` (migration `AddRowVersionConcurrency` changes only the model; no column is created). Their DTOs return `Version`; the update commands take an optional `Version`, and handlers call `IUnitOfWork.ExpectVersion(entity, version)`, which sets the original value EF compares in the UPDATE. A mismatch raises `DbUpdateConcurrencyException`, which `GlobalExceptionMiddleware` answers with 409 `RECORD_CHANGED`. Null skips the check.
- **As built (2026-12-10), bank-details step-up (NFR-SEC.6)**: `UpsertBankDetailsCommand` takes `CurrentPassword` (required by the validator). The handler loads the signed-in user (`ICurrentUserService.UserId`, tenant user or platform user), refuses a locked account, verifies with `IPasswordHasher`, and on a wrong password calls `User.RecordFailedLogin()` and returns a `CurrentPassword` field error without saving the account; a right password calls `ResetFailedLogin()`. The portal bank dialog has a password field.
- **As built (2026-12-28), one primary bank account (NFR-SEC.6, NFR-DATA.2)**: `UpsertBankDetailsCommandHandler` calls `EmployeeBankDetail.StopBeingPrimary()` on the other accounts when one is saved as primary, makes an only account primary, and refuses an unknown account id or unticking the sole primary. Accounts saved as primary twice before this stay so until one is saved again; the bank file uses the oldest. `HttpLogRedaction.SecretFields` masks `accountNumber`, `branchCode`, `ifsc`, `swiftCode`, `pan`, `employeePan`, `aadhaar`, `nationalId`, `taxId`, `uan` and `esicNumber` in logged bodies.
- **As built (2026-12-11), endpoint deprecation (NFR-SEC.9)**: `[Deprecated(since, sunset, successor?)]` (`Workora.API.Filters`, dates `yyyy-MM-dd`, sunset must be after since) is endpoint metadata. `DeprecationMiddleware` runs after CORS and before authentication: before the sunset it adds `Deprecation: @<unix>` (RFC 9745), `Sunset: <HTTP date>` (RFC 8594) and `Link: <successor>; rel="successor-version"` via `Response.OnStarting` (so 401s and error responses carry them) and logs a warning; from the sunset (`IDateTimeProvider`) it answers 410 `ENDPOINT_RETIRED`. CORS exposes the three headers; `DeprecatedOperationFilter` marks the Swagger operation deprecated; the shared axios client warns once per route in development. Architecture tests check successors start with `/api/`.
- **As built (2026-12-11), employee import (FR-13.5, FR-02.6)**: `Common/Import/SpreadsheetReader` reads the first sheet of an `.xlsx` (ZipArchive, parts as `XDocument` with DTDs prohibited, at most 32 MB a part; shared and inline strings, booleans, numbers) or a `.csv` (RFC 4180, BOM stripped, Latin-1 fallback, `;` detected) into `SpreadsheetTable` (headers, rows with their sheet row numbers, blank rows skipped); no spreadsheet library. `Features/Employees/Import`: `EmployeeImportColumns` (15 columns with aliases, date parsing day-first and Excel serials, gender, marital status, employment type) and the scoped `EmployeeImportPlanner` (`MaxFileBytes` 2 MB, `MaxRows` 1000) which checks every row, resolves active branches, departments and designations by code or name, finds duplicates in the file and against `IEmployeeRepository.FindByEmailsAsync` / `GetTakenNationalIdsAsync`, requires managers from the same company and, when all rows pass, checks the seats (`TenantAccessException` becomes the plan's problem). `GET /api/v1/employees/import/template` (4-sheet xlsx by `XlsxWriter`), `POST import/preview` (always 200 with `EmployeeImportPreviewDto`: total, ready, with problems, rows with problems) and `POST import` (multipart `EmployeeImportForm`, `Employees.Create`; refused with field errors `Row N: Column` if any row has problems, else `EnsureSeatsAvailableAsync(count)` and one save). `POST bulk-import` carries `[Deprecated("2026-12-11", "2027-06-30", "/api/v1/employees/import")]`. Messages in `ImportMessages`. Web: `features/employees/import` and `/app/employees/import`.
- **As built (2026-12-11), rotating rosters (FR-20.2, FR-20.3, FR-20.4)**: tables `shift_rosters` (`ShiftRoster`, company-scoped, audited: `name` unique per company among non-deleted, `description`, `cycle_days` 1..56), `shift_roster_days` (`ShiftRosterDay`: `day_index` 0-based unique per roster, `shift_id` null = off) and `employee_rosters` (`EmployeeRoster`, company-scoped, audited: `employee_id`, `shift_roster_id`, `start_date`, `start_day_index`, `end_date`, `filled_until`, `is_active`; indexes `(company_id, employee_id)`, `(company_id, shift_roster_id)`, `(is_active, filled_until)`), with same-tenant FKs and row-level security; migration `AddShiftRosters` (adds the `(tenant_id, id)` key on `shifts`). `RosterCycle` (pure) gives the cycle day and shift for a date and merges runs; `RosterFiller` starts (ends or cancels the employee's open assignments and other rosters from the start date), fills runs as `EmployeeShiftAssignment` rows up to `RosterLimits.FillAheadDays` (90) and ends (cancels or shortens rows after the end; ending before the start cancels: `IsActive` false). `ShiftPlacement.PlaceAsync` (single and bulk fixed shifts) ends any roster running from the new shift's start at the day before; one-day swaps don't. `ShiftRosterHostedService` runs 5 minutes after start-up and then daily per running tenant and extends rosters whose `FilledUntil` is under today + 90. `IEmployeeDaysOff` answers per employee and day: on an active roster the roster's day decides, otherwise the branch weekly off (`WeeklyOffResolver`); `LeaveDays`, `ApplyLeaveCommandHandler`, `LossOfPay` and both `LossOfPayReader` entry points (so `ReminderSender` and `PayrollRunBuilder`) use it. `ShiftRostersController` (`api/v1/shift-rosters`, `Shifts.View`/`Shifts.Manage`): list, get, create, update (days refused once `EverUsedAsync`), delete (soft, same rule), `POST {uuid}/assign` (`employeeIds` 1..500, `startDate` up to 31 days back and 1 year ahead, `startDay` 1-based; every working shift checked with `CheckEligible`; all or none), `GET {uuid}/employees`, `POST assignments/{id}/end`; `GET api/v1/shifts/roster/grid` (month, optional department; cells `shift`/`off`/`none`, company holidays). Messages in `ShiftRosterMessages`. Web: `features/shifts/rotation.ts` (blocks, summary, cycle position; tested), `rotation-dialogs.tsx`, `rotation-chips.tsx`, `roster-grid.tsx`, `/app/shifts/rotations` and the grid view on `/app/shifts/roster`.
- **As built (2026-12-28), tax amounts (FR-29.4)**: `PayrollCalculator` returns `NonTaxable` (earnings where `IncomeTax.IsLeftOut`), kept as `payslips.non_taxable_pay`; migration `TaxDeclarationEarlierPay` fills it for regular runs from April 2026 by the structure in force. `StatutoryRules.TaxPay(payslip)` is the one reading of a payslip for tax (payroll and Form 16). `tax_declarations` has `rent_city` (`RentCity`; `IncomeTax.HraRate(city, year)`), `previous_employer_income` and `previous_employer_tax`. `IPayrollRepository.GetEarlierRecordPayslipsAsync` follows `Employee.PreviousEmployeeId` with only the company filter lifted. `POST compliance/declarations/{id}/reopen` (Compliance.Manage) puts a verified declaration back to submitted.
- **As built (2026-12-28), addresses and signatory on the tax form (FR-29.6)**: `companies.tax_signatory_name` (150) and `tax_signatory_designation` (100), migration `CompanyTaxSignatory`; set together through `PUT companies/current`. `Form16Pdf` wraps the employer's and the employee's address and names the signatory and the day the copy was made; the copy is marked not signed.
- **As built (2026-12-28), No PAN warning on a run (FR-29.4)**: `GET payroll/runs/{id}` returns `taxedWithoutPan` (`NoPanTaxDto`: employee, tax, `panAdded`) while the run is Draft or Calculated, read from the payslip line named `IncomeTax.NoPanName`; `IEmployeeRepository.GetIdsWithPanAsync` tells who has a PAN by now. The portal shows it in `NoPanAlert` and in the approve dialog. It informs and does not block approval.
- **As built (2026-12-28), tax without a PAN (FR-29.4)**: `PayrollRunBuilder` calls `IncomeTax.MonthlyWithoutPan` for an employee whose `Pan` is empty: 20% (`NoPanRate`, no cess) of the month's share of the year's taxable income when the normal tax is a lower share, only above the regime's first slab, never past 20% over the year, earlier months not caught up. The payslip line keeps code `TDS` and is named `IncomeTax.NoPanName`. With a PAN, `Monthly` nets off what was deducted, so the extra comes back through later months; approved months never change. A salary structure with its own TDS component is not affected. `TdsStatementDto.Pan` is now `[SensitiveData]`; before, support staff saw it in full.
- **As built (2026-12-28), tax form as a working copy (FR-29.6, MT-P-03)**: `Form16Pdf.FormName(year)` is Form 16 up to 2025-26 and Form 130 (Tax Year, no 1961 Act section numbers) from 2026-27; the same endpoints serve both. `DownloadForm16QueryHandler` refuses years before `IncomeTax.FirstYear` (2025: the slabs held are for 2025-26 on), names months in service without an approved regular payslip (`MissingMonths`), and passes the declaration's status. Tax payable, balance and refund lines appear only when `Form16Data.Complete`. `ITenantContext.RequireSensitiveData(message)` (`SensitiveDataGuard`) answers 403 `SENSITIVE_DATA_RESTRICTED` in support mode without `superadmin.tenant.sensitive`; it guards this file, one payslip PDF and the payslips ZIP. Before it, a PlatformSupport session could download a payslip PDF. Payslip JSON still shows pay in support mode; only the marked fields are masked.
- **As built (2026-12-10), statutory registrations and Form 16 (FR-29.6)**: `ExportStatutoryReturnQueryHandler` refuses EPF ECR, ESIC and PT exports without the company's `PfEstablishmentCode`, `EsicEmployerCode` or `PtRegistrationNumber` and puts the registration in the file name. `IncomeTax.Compute` returns the year's `Computation` line by line (`Taxable`/`AnnualTax` delegate to it; `IncomeTax.For(declaration)` is shared with payroll's monthly TDS). `GET compliance/form16/{employeeId}` (Compliance.Export) and `GET compliance/form16/mine` (Payroll.Self) return `Form16Pdf`: Part A (TAN, PANs, period, quarters) and Part B (salary computation), refused without the company's TAN and PAN or approved payroll in the year; a partial year is marked year to date. Part A notes that the section 203 certificate comes from TRACES. Portal: Form 16 button on Compliance → TDS and My tax.
- **As built (2026-12-10), offer letter PDF (FR-14.1)**: `Companies/Common/CompanyLetterhead` draws the shared top of company documents (logo, name, address, contacts, `PayslipArchive.IdLines`) for payslips and offer letters. `Recruitment/Common/OfferLetterPdf` builds the letter from `OfferLetterDto` (terms box, notes wrapped across pages, a closing line per `OfferStatus`). `POST offer-letters/pdf {token}` (anonymous; refused when the link is invalid, expired or the offer withdrawn) and `GET recruitment/offers/{id}/pdf` (Recruitment.Offer policy, `RecruitmentActor.SeesOffers`, drafts included). Portal: Download PDF on the candidate's page while the link is valid; a PDF button on each offer.
- **As built (2026-12-28), sent offer letters (FR-14.1, FR-14.2, NFR-CONC.1)**: `job_offers.letter_terms` (jsonb, null for a draft; `OfferLetterTerms`: company, candidate, job title, department, designation, location, employment type, currency) is written by `JobOffer.Send` and read by `OfferLetterDto.From`; migration `OfferLetterTerms` fills it for letters already sent. `JobOffer.Version` is `xmin`, so a second answer or a withdrawal at the same moment gets 409 `RECORD_CHANGED`. `OfferLetterHandlers.Closed` refuses view and PDF after `link_expires_at`. `TellAsync` makes the offer's tenant and company the active scope before notifying the holders of `recruitment.offer`; in system scope the lookup would cross tenants. `SimplePdf` writes the rupee sign as "Rs. " in every PDF.
- **As built (2026-12-10), company logo (FR-06.2, FR-06.7)**: `Company.LogoFileKey` (migration `AddCompanyLogoFile`; the old `LogoUrl` column stays but is no longer set, and the URL-only `UploadCompanyLogoCommand` is removed). `POST/DELETE/GET companies/current/logo` (multipart, PNG or JPEG up to 1 MB and 2000 x 2000; `CompanyLimits`). `Common/Pdf/PdfImage` reads JPEG frames and decodes non-interlaced PNGs (transparency as an SMask); `SimplePdf.Image` places it, no new package. `ICompanyLogoStore` loads the file. Payslip PDF and ZIP pages show the logo (data URI in HTML) and `PayslipArchive.IdLines`: CIN/PAN/TAN and GSTIN/PF/ESIC for INR companies, wrapped at separators in the PDF. Emails carry `EmailTemplateCatalog.LogoTag` (cid:company-logo); `EmailDispatcher` attaches the current logo as an inline image or drops the tag; the wording preview swaps in a data URI. Portal: Logo card on Company profile.
- **As built (2026-12-10), company profile (FR-06.1, FR-06.4, FR-06.6)**: `Company` gains `Tan`, `Gstin`, `PfEstablishmentCode`, `EsicEmployerCode`, `PtRegistrationNumber`, `StateCode` (migration `AddCompanyStatutoryIds`); `RegistrationNumber` is the CIN and `TaxId` the PAN for INR companies. `CompanyStatutoryIds` holds the formats, GST state codes and the GSTIN-contains-PAN / GSTIN-matches-state checks (mirrored in the portal `features/company-profile`). `PUT companies/current` saves the active company (was: the organization's first company). `POST companies/{uuid}/deactivate|reactivate` (`company.create`, owner only) refuses the active company, the last active one, and one with current employees. `GET companies` lists every company for the owner, allowed active ones for others. HRAdmin no longer holds `company.create`. Portal: Company setup → Company profile page; Organization → Companies has Deactivate/Reactivate.
- **As built (2026-12-10), HR permissions**: `PermissionAuthorizationHandler` no longer lets HRAdmin (or CompanyAdmin) pass every tenant policy; only SuperAdmin, `auth.*` and TenantAdmin bypass, everyone else needs the permission claim. HRAdmin gains `expenses.submit`, `loans.apply`, `payroll.self`, `roles.view`, `permissions.view`. `TenantAdminGuard.EnsureCallerMayChangeOwnerRole` (error `OWNER_ROLE_OWNER_ONLY`): only a TenantAdmin or platform support gives or takes away TenantAdmin, in `AssignUserRolesCommandHandler` and `CreateUserCommandHandler` (which now also refuses platform and unknown roles). Tests: `ArchitectureTests/PermissionAuthorizationTests.cs`, `Features/Users/OwnerRoleTests.cs`.
- **As built (2026-12-10), approvals A3 (FR-25.5)**: `LoanStatus.HrReviewed = 6`; `LoanRecord.SendToFinance` with `HrReviewedByUserId`, `HrReviewedAt`, `HrNote` (migration `AddLoanHrReview`). New permission `loans.review` (HRAdmin gets `loans.view` + `loans.review`; FinanceManager keeps the other `loans.*`). `POST loans/{id}/forward` (`loans.review`); reject moved to `loans.view` with the step checked in the handler. Because the HRAdmin role passes every endpoint policy, approve and settle also check `loans.approve` in the handler via `ICurrentUserService.HasPermission`. Tests: `Features/Approvals/LoanTwoStepApprovalTests.cs`, `LoanSettlementTests`.
- **As built (2026-12-10), employee logins**: `CreateUserCommand.EmployeeId` and `UpdateUserCommand.EmployeeId` are checked by `Features/Users/Common/EmployeeLoginRules` (employee of this organization, not resigned or terminated, no other login; refusals carry the `employeeId` field). Changing the link on update unlinks the previous employee (`Employee.UnlinkUser`). Portal: Employee picker on Add user and on the user page, Create login / Open login on the employee profile (`EmployeeDto.userId`). Tests: `Features/Users/EmployeeLoginLinkTests.cs`.
- **As built (2026-12-10), approvals A2 (FR-APPR.3)**: new statuses `ExpenseStatus.Withdrawn = 6`, `LoanStatus.Withdrawn = 5`, `CorrectionStatus.Withdrawn = 5` (stored as ints; no migration). `POST expenses/me/{id}/withdraw` (`expenses.submit`), `POST loans/me/{id}/withdraw` (`loans.apply`), `POST attendance/corrections/mine/{id}/withdraw` (`attendance.self`); each handler resolves the signed-in employee with `ISelfServiceEmployeeResolver` and refuses someone else's or a decided request. `ExpenseClaim.IsClosedUnpaid` (rejected or withdrawn) replaces the rejected-only checks in the travel allowance. Tests: `Features/Approvals/WithdrawRequestTests.cs`.
- **As built (2026-12-10), approvals A1 (FR-APPR.2, FR-26.1)**: `RejectLeaveCommandValidator` requires `Comments` and `RejectAttendanceCorrectionCommandValidator` requires `Remarks` (both `GiveRejectionReason`); `SubmitExpenseClaimCommandValidator` requires `Receipt` (`ExpenseMessages.AttachReceipt`). The portal's leave decision modal, correction decision form and expense claim form check the same before sending. Tests: `Features/Approvals/RejectionAndReceiptRulesTests.cs`.
- **As built (2026-12-10), uuid-only platform routes (FR-02.12)**: `GET/PUT organizations/{id:int}` and `PATCH .../{id:int}/suspend|reactivate` with their commands are removed; `PUT/DELETE plans/{uuid:guid}`; `RegisterOrganizationCommand.PlanUuid`, `ChangeTenantSubscriptionCommand.PlanUuid`; `SubscriptionPlanDto.Uuid` replaces `Id`, `TenantSubscriptionDto.PlanUuid` replaces `PlanId`, `OrganizationDto.Id` is gone. `TenancyArchitectureTests.Platform_routes_name_organizations_and_plans_by_uuid` keeps it so.
- **As built (2026-12-10), admin Support view (FR-AC.5)**: `POST users/{id}/send-password-link` (`users.manage`, `SendPasswordLinkCommand`) stores a `PasswordResetToken` valid 24 hours (`SupportLimits.AdminPasswordLinkLifetime`) whose event emails the portal `/reset-password` link; the user is read through the organization's filter. `UserDto.IsLockedOut` moved up from `UserDetailDto`, so the user list shows locks. The admin Support view sends `X-Support-Write: true` when opened with Allow changes (`SupportTarget.allowChanges`); tabs in `features/support/components/support-tabs.tsx`.
- **As built (2026-12-10), support sessions in the portal (FR-AC.5)**: `POST support-sessions/handoff` (`superadmin.tenant.support`; `allowChanges` needs `superadmin.tenant.write`) stores a `SupportHandoff` (hash only, 60 s, single use via a conditional `ExecuteUpdate` in `SupportHandoffStore.RedeemAsync`). `POST auth/support-session` (anonymous, login rate limit) redeems it, re-reads the permissions and issues a platform token pair (refresh token 1 day). The portal's `/api/session/support` route keeps it as `wk_session` plus an httpOnly `wk_support` cookie (organization, reason, allowChanges, company; 8 h); refresh and company switch keep the support session, and the browser sends `X-Tenant-Id`, `X-Support-Reason`, `X-Company-Id` and, when changes are allowed, `X-Support-Write: true` on every API call. `TenantResolutionMiddleware` allows support writes only with `superadmin.tenant.write` and that header. `GetMyProfileQueryHandler` loads the staff account with `IUserRepository.GetPlatformUserAsync` in support mode (the organization's filter hid it, so `/auth/me` failed in support mode before). Migration `AddSupportHandoffs`.
- **As built (2026-12-10), platform dashboard (FR-02.10, FR-AC.11)**: `GET superadmin/metrics` returns `SuperAdminMetricsDto`. `IPlatformMetricsReader` (Persistence `PlatformMetricsReader`) reads raw figures with a fixed number of grouped queries across tenants (filters ignored); `GetSuperAdminMetricsQueryHandler` works out revenue, seats, per-plan rows, module use and health, so the rules are unit-tested. Thresholds in `PlatformMetricsLimits` (7-day failure window, 15-minute stuck email). `AppLinkBuilder.SetPassword`/`ResetPassword` build `{FrontendBaseUrl}/set-password` and `/reset-password`.
- **As built (2026-12-10), closed organizations (FR-02.9)**: `TenantProfileDto` has `CancelledAt`, `PurgeDueAt` and `DataPurgedAt`. `ExportTenantDataQuery` throws `TenantAccessException(409, TENANT_DATA_PURGED)` once the data is purged. `TenantDataPurger` builds its delete order from `TenantTableCatalog.From(model, ReadDatabaseKeysAsync(db))`: the PostgreSQL catalog's foreign keys (tenant column of same-tenant composite keys dropped) are added to the EF model's, because the `fk_*_same_tenant` keys from migrations are not in the model and companies were deleted before financial years. Admin app: `features/platform/components/closed-organization.tsx`.
- **As built (2026-12-10), organization profile (FR-02.4)**: `PUT /api/v1/superadmin/organizations/{uuid}` sends `UpdateOrganizationProfileCommand` to `TenantAdministrationHandler` (refused once the data is purged; clears the tenant cache). `UpdateOrganizationProfileCommandValidator` uses `OrganizationLimits` and accepts IANA time zones only (`TimeZoneInfo.TryConvertIanaIdToWindowsId`, or `UTC`). `ChangeTenantStatusCommandValidator` needs a reason of 5 to 500 characters to suspend or cancel. `GetOrganizationsQueryHandler` now lists tenants, not companies: owner = first user of the tenant, plan and employee count from `ITenantSubscriptionReader`. The old `PUT organizations/{id:int}` (edits a company) remains until the uuid-only routes step.
- **Primary Actor**: Super Admin (Level 1)
- **Traceability**: `FR-02.1` to `FR-02.5`
- **Commands**: `RegisterOrganizationCommand` (full provisioning, §6.7), `UpdateOrganizationCommand`, `SuspendOrganizationCommand`, `ReactivateOrganizationCommand`, `CancelTenantCommand` *(new)*, `ChangeTenantSubscriptionCommand` *(new)*, `SetTenantModuleOverridesCommand` *(new)*
- **Queries**: `GetOrganizationByIdQuery`, `ListOrganizationsQuery`, `GetTenantUsageMetricsQuery`, `GetSuperAdminMetricsQuery`
- **Tenant-side (Features/Tenant, new)**: `GetMyTenantQuery`, `UpdateMyTenantCommand`, `GetSupportAccessLogQuery`
- **Invariants**: "Organization" in the API/UI = `Tenant` in code. Routes use `{uuid:guid}`. Only these handlers may call `IgnoreQueryFilters([QueryFilters.Tenant])`. Seat cap across all companies of the tenant (`FR-02.3`, §6.6). Tenant isolation through named filters + interceptor (`FR-02.5`, §6.4). Suspension/cancellation bumps all users' `security_stamp` and evicts the tenant cache.

### 12.3 Authentication & Session Management [FR-03]
- **Primary Actor**: All Users
- **Traceability**: `FR-03.1` to `FR-03.7`
- **Commands**: `LoginCommand`, `RefreshTokenCommand`, `SwitchCompanyCommand` *(new)*, `LogoutCommand`, `LogoutAllDevicesCommand`, `ForgotPasswordCommand`, `ResetPasswordCommand`, `ChangePasswordCommand`
- **Queries**: `GetMyProfileQuery` (`/auth/me`, contract §9.2), `ListMyActiveSessionsQuery`
- **Invariants**: Login/forgot-password run without tenant context and set it from the loaded user; tenant status checked at login and refresh; tokens carry `tid`/`cid`/`utype`/`sv` (§9.1–9.2). 5-attempt / 15-minute lockout (`FR-03.5`).
- **As built (2026-12-11), own sessions (FR-03.6)**: `refresh_tokens` has `session_uuid` (uuid, indexed `ix_refresh_tokens_session_uuid`) and `session_started_at` (timestamptz), migration `AddRefreshTokenSessions` (existing rows: `session_uuid = uuid`, `session_started_at = created_at`). `RefreshToken.Create` starts a session (login, support session); `RefreshToken.Rotate` revokes the token and returns the next one with the same session (refresh, and switch-company, which goes through `RefreshTokenCommand`). A token's `created_at` is when it was issued, so the newest active token of a session gives `lastActiveAt`. The access token carries claim `sid` (`TenancyClaims.SessionId`) = the session uuid; `ICurrentUserService.SessionId` reads it (also under the mapped `ClaimTypes.Sid`). `MySessionHandlers` (list, `RevokeMySessionCommand`, `RevokeOtherSessionsCommand`, policy `auth.sessions` = any signed-in user) run in the system scope and always filter by the caller's user id, so organization users, Workora staff and staff in support mode see their own tokens; another user's session gives `404` (`AuthMessages.SessionNotFound`). Each sign-out is logged (`AuthLogMessages`); refresh tokens are not in the audit trail, like logout. `GET /auth/sessions` returns `id` (session uuid), `createdByIp`, `createdByUserAgent`, `expiresAt` (names kept from before), `device` (`DeviceDescription`, a small parser: browser Edge, Opera, Samsung Internet, Firefox, Chrome, Safari; system iPhone, iPad, Android, Windows, ChromeOS, macOS, Linux; "Workora" in the user agent = Workora app; else Unknown device), `signedInAt`, `lastActiveAt`, `isCurrent`; at most `SessionLimits.MaxListed` (100). Revoke answers `{ sessions, currentSessionSignedOut }`; a token without `sid` cannot tell its own session, so revoke-others then signs out every session and says `currentSessionSignedOut: true`. Immediate effect: `TenantResolutionMiddleware` (after the `sv` check, for platform and tenant users) calls `SessionRevocationCheck` with the `sid` claim; `ISessionStateProvider` (`SessionStateProvider`, own system-scope context like `TenantSnapshotProvider`) answers whether the session has an active refresh token, cached as `p:session:{uuid}` for `SessionLimits.StateCacheSeconds` (60 s), and `SessionStateCacheInterceptor` drops the entry whenever a refresh token's `is_revoked` changes (revoke, logout, logout-all, rotation). A revoked session gets `401 SESSION_REVOKED`. Tokens without `sid` (issued before this change) are not checked and work until they expire (15 minutes). With the in-memory cache and several API instances, another instance may accept the token until its cached entry expires (at most 60 s). Client address: `ClientInfo` uses `ClientAddressResolver`: when the connection's address is in `ClientInfo:TrustedProxies` (addresses or CIDR networks; empty = loopback `127.0.0.0/8` and `::1`), the IP is the first valid `X-Forwarded-For` address and the user agent is `X-Client-User-Agent`; from anyone else both headers are ignored. Values are cut to `AuditLimits.MaxIpLength` / `MaxUserAgentLength`. Used for refresh tokens, sign-in history, sign-in alerts and the support access log. Rate limiting still partitions by the connection address, so these headers cannot move a caller to another rate-limit bucket. Web: `packages/shared/components/account/sessions-card.tsx` (`SessionsCard`, `sessionsService`) on `/app/sessions` (portal) and `/sessions` (admin), linked from `UserMenu` via `AppShell`'s `sessionsHref`; the BFF (`lib/server/session.ts` `backend()`) sends `X-Client-User-Agent` and only the last `X-Forwarded-For` entry, and no bearer on refresh.

### 12.4 Users & Identity [FR-04]
- **Primary Actor**: HR / Admin (Level 2)
- **Traceability**: `FR-04.1` to `FR-04.4`
- **Commands**: `CreateUserCommand` (user stamped with caller's tenant; email unique platform-wide), `UpdateUserCommand`, `DeactivateUserCommand`, `ActivateUserCommand`, `AssignRolesCommand`, `SetUserCompanyAccessCommand` *(new)*, `AdminResetPasswordCommand`
- **Queries**: `GetUserByIdQuery`, `ListUsersQuery` (tenant users only), `GetMyUserQuery`
- **Invariants**: Role/company-access changes bump `security_stamp` and evict `t:{tid}:user:{uid}:companies`.
- **As built (2026-12-09), Workora staff accounts (FR-04.9)**: `PlatformUsersController` (`api/v1/superadmin/users`, policy `superadmin.users`, held only by SuperAdmin; exempt from module gating like `SuperAdminController`): `GET` (search, isActive), `POST` invite, `PUT {uuid}/role`, `PATCH {uuid}/deactivate|activate`, `POST {uuid}/invitation`. `PlatformUserHandlers` (`Features/PlatformUsers`) and `IPlatformUserRepository` (staff = `tenant_id IS NULL` with a platform role, tenant filter set aside; search runs in memory because `Email` is a value object; email uniqueness is a case-insensitive SQL count over all users, deleted included; invited emails are stored lowercase). Each account has exactly one platform role (`PlatformRoles`). Guards: no change to your own account, the last active SuperAdmin cannot be demoted or deactivated, the same role or state again is refused, no invitation for a deactivated account. A role change bumps `SecurityVersion`; `User.Deactivate` already does. Invitations reuse `password_reset_tokens` (7 days) with `IAppLinkBuilder.AdminSetPassword`; `ForgotPasswordCommandHandler` sends tenantless users `AdminResetPassword`. `LoginCommandHandler` now refuses inactive users after the password check (`AuthMessages.AccountDeactivated`, audit `SignInDeactivated`). Admin app: `features/staff`, page `app/(admin)/users`, nav item "Staff" shown only with `superadmin.users`. No migration: the permission is seeded at startup.

### 12.5 Roles & Permissions Catalog (PBAC) [FR-05]
- **Primary Actor**: Super Admin / HR Admin
- **Traceability**: `FR-05.1` to `FR-05.5`
- **Commands**: `CreateRoleCommand`, `UpdateRoleCommand`, `DeleteRoleCommand`, `SetRolePermissionsCommand`, `CloneRoleCommand`
- **Queries**: `ListRolesQuery` (system roles + caller's tenant custom roles), `GetRoleByIdQuery`, `ListPermissionsQuery` (tenant-assignable permissions only for tenant users)
- **Invariants**: System and platform roles are read-only to tenants; custom roles are tenant-scoped; `superadmin.*`/`platform.*` never assignable to tenant roles (`PERMISSION_NOT_ASSIGNABLE`); last `TenantAdmin` protected (§9.6).

### 12.6 Company Profile & Legal Entities [FR-06]
- **Primary Actor**: Company Admin (Level 2)
- **Traceability**: `FR-06.1`, `FR-06.2`
- **Commands**: `CreateCompanyCommand` *(new — TenantAdmin, `company.create`, company cap, seeds masters)*, `UpdateCompanyProfileCommand` (active company), `UploadCompanyLogoCommand`
- **Queries**: `GetCompanyProfileQuery` (active company `cid`), `ListCompaniesQuery` (companies of the caller's tenant: all for TenantAdmin, allowed ones otherwise — no `companyId` parameter for tenant users)
- **Invariants**: A company is a legal entity holding PAN/TAN/PF/ESIC/PT/GSTIN and its own fiscal year; it never changes tenant (MT-H-02).

### 12.7 Branches & Regional Locations [FR-07]
- **Primary Actor**: Company Admin (Level 2)
- **Traceability**: `FR-07.1` to `FR-07.3`
- **Commands**: `CreateBranchCommand`, `UpdateBranchCommand`, `DeleteBranchCommand`
- **Queries**: `GetBranchByIdQuery`, `ListBranchesQuery` (scoped by the `Company` named filter to allowed companies; optional `companyUuid` filter validated against `AllowedCompanyIds`)

### 12.8 Departments & Organizational Hierarchy [FR-08]
- **Primary Actor**: Company Admin (Level 2)
- **Traceability**: `FR-08.1` to `FR-08.4`
- **Commands**: `CreateDepartmentCommand`, `UpdateDepartmentCommand`, `DeleteDepartmentCommand`, `AssignDepartmentHeadCommand`
- **Queries**: `GetDepartmentByIdQuery`, `ListDepartmentsQuery`, `GetDepartmentOrgTreeQuery`
- **As built (2026-12-08), organization chart (FR-08.3)**: no new table. `GetOrgChartQuery(AllCompanies)` (`Features/OrgChart`) reads through `IOrgChartReader` (`OrgChartReader`, no tracking): the companies, their employees who have not left (`is_active` and status not Resigned or Terminated: id, company, code, name, designation title, department, manager, branch name) and their active departments (code, name, parent, head). `OrgChartBuilder` (pure) drops links to a manager or parent department that is missing, the node itself or in another company; cuts every loop where it closes (lowest id first); and works out each person's level, direct reports and team size (everyone below) and each department's level, own people and headcount with the departments below, and a head only when on the chart. People and departments are ordered by name. The active company by default; `AllCompanies` uses every allowed company and is refused (`OrgChartMessages.AllCompaniesAdminOnly`) for anyone but a TenantAdmin; `CanSeeAllCompanies` tells the web whether to offer it (TenantAdmin with more than one company). `GET /api/v1/org-chart` (module `EMPLOYEE`, `employees.view`).

### 12.9 Designations, Grades & Job Levels [FR-09]
- **Primary Actor**: HR Admin (Level 2)
- **Traceability**: `FR-09.1`, `FR-09.2`
- **Commands**: `CreateDesignationCommand`, `UpdateDesignationCommand`, `DeleteDesignationCommand`
- **Queries**: `GetDesignationByIdQuery`, `ListDesignationsQuery`

### 12.10 Financial Years & Fiscal Settings [FR-10]
- **Primary Actor**: Finance / HR Admin
- **Traceability**: `FR-10.1`, `FR-10.2`
- **Commands**: `ConfigureFinancialYearCommand`, `CloseFinancialYearCommand`
- **Queries**: `GetCurrentFinancialYearQuery`, `ListFinancialYearsQuery`
- **As built (2026-12-04)**: `CreateFinancialYearCommand` (name optional, the usual name is used when empty; `makeCurrent`), `UpdateFinancialYearCommand`, `MakeFinancialYearCurrentCommand`, `CloseFinancialYearCommand`, `ReopenFinancialYearCommand`, `DeleteFinancialYearCommand`; queries `GetFinancialYearsQuery` (the years with their status and allowed actions, the current year, a suggested next year, the start month and `canManage`) and `GetCurrentFinancialYearQuery` (the current year and the one containing today). The company is always the active one. Rules (`FinancialYearRules`): a year starts on the 1st and ends on the last day of a month, at most 15 months, never overlaps another, and its name is unique in the company (case ignored); one year is current at a time (the old one is unset and saved first); the first year added becomes current; a year closes only after its last day and after every earlier year is closed, and closing the current year needs the next year added (it becomes current); a year reopens only when no later year is closed; a closed year cannot be changed, and the current or a closed year cannot be removed. Permissions `financialyears.view` and `financialyears.manage` (HR Admin and Finance). Payroll and leave use the company's financial year as described in the FR-10.2 note below; income tax keeps the statutory April–March year. The old handlers and AutoMapper profile were removed.
- **As built (2026-12-07), financial year in payroll and leave (FR-10.2)**: company setting `leave.followsFinancialYear` (`CompanySettingCatalog.LeaveFollowsFinancialYear`, group "Leave", a switch, off by default so existing companies keep calendar leave years). It can change only while the company has no leave request (`SystemSettingMessages.LeaveYearFixed`), because `leave_balances.year` and `leave_encashments.year` hold the year a leave year starts in and would change meaning. `ILeaveYears` (`LeaveYears`, scoped, cached per company) gives a `LeaveYear(StartMonth, FollowsFinancialYear)`: with the setting on, the start month of the current financial year, else of the latest, else April; otherwise January. `KeyOf(day)`, `Start`/`End(key)`, `Name(key)` ("2026" or "2026-27") and `MonthsCredited` are used by `LeaveAccrual` (opening balance, monthly credit counted from the leave year's first month), `LeaveAccrualProcessor` (year end carry-forward), applying, approving, rejecting and cancelling leave (the balance of the leave year the start date falls in), allocations and encashment. A leave cannot run past the end of its leave year (`LeaveMessages.LeaveCannotCrossLeaveYearFormat`, field `endDate`); one across 31 December inside a financial leave year is allowed and counts both years' holidays. `LeaveBalanceDto` carries `yearName` and `yearStartMonth`, `LeaveEncashmentDto` and the encashment options `yearName`. `GET /leave/balances/me` and `/leave/balances/{employeeId}` take `year` (0: current) or `date` (the leave year that day falls in). Payroll: `IPayrollRepository.GetClosedFinancialYearNameAsync` finds a closed financial year containing a payroll month; creating, processing or cancelling a regular or off-cycle run for such a month is refused (`PayrollMessages.FinancialYearClosedFormat`). Closing a financial year is refused while a draft or calculated run falls in it (`FinancialYearMessages.PayrollWaitingFormat`). Months with no financial year are not blocked. No new tables.

### 12.11 Holiday Calendars (Company & Branch-wise) [FR-11]
- **Primary Actor**: HR Admin (Level 2)
- **Traceability**: `FR-11.1`
- **Commands**: `CreateHolidayCommand`, `UpdateHolidayCommand`, `DeleteHolidayCommand`, `ImportHolidayCalendarCommand`
- **Queries**: `GetHolidayByIdQuery`, `ListHolidaysQuery`
- **As built (2026-12-04)**: `CreateHolidayCommand`, `UpdateHolidayCommand`, `DeleteHolidayCommand`, `ImportHolidaysCommand` (1–100 at a time; a branch not of the company fails the whole import; clashes and lines listed twice are skipped and returned with the reason); queries `GetHolidaysQuery` (`year`, `branchId`; returns the holidays, the weekly days off and `canManage`), `GetHolidayQuery`. The company is always the active one (`ITenantContext`), never taken from the request; a branch must belong to it. Without `holidays.manage` a person sees the company-wide holidays and their own branch's only. Holidays and weekly offs are skipped when leave days are counted. The old handlers, AutoMapper profile and the list that took a company id from the query were removed.

### 12.12 Weekly-Off Configurations [FR-12]
- **Primary Actor**: HR Admin (Level 2)
- **Traceability**: `FR-12.1`
- **Commands**: `ConfigureWeeklyOffPolicyCommand`, `AssignWeeklyOffToBranchCommand`
- **Queries**: `GetWeeklyOffPolicyQuery`
- **As built (2026-12-04)**: `GetWeeklyOffQuery` and `UpdateWeeklyOffCommand` (1–6 distinct days, 0 Sunday to 6 Saturday, and `alternateSaturdays` for the 2nd and 4th Saturday, not together with Saturday). One policy for the whole company (see `holidays` in §11); assigning policies to branches is not built.
- **As built (2026-12-07), weekly-off policies per branch (FR-12.1)**: table `weekly_off_policies` (company-scoped; `name` unique in the company among live rows, `days` in the same form as the company setting, e.g. `Saturday,Sunday` or `Sunday,AlternateSaturday`; `ak_weekly_off_policies_tenant_id_id`, same-tenant FK to `companies`) and `branches.weekly_off_policy_id` (nullable, set null when the policy is removed; same-tenant FK `fk_branches_weekly_off_policy_id_same_tenant`); migration `AddWeeklyOffPolicies`. `GetWeeklyOffPoliciesQuery` returns the company's weekly days off and its policies with their branches; `CreateWeeklyOffPolicyCommand` and `UpdateWeeklyOffPolicyCommand` (name, 1–6 distinct days, alternate Saturdays, branch ids of the active company; the name rules and day rules match the company setting) assign the chosen branches to the policy, taking them from any other, and on update return branches left out to the company's days; `DeleteWeeklyOffPolicyCommand` frees its branches and removes it. `WeeklyOffResolver` picks the days that apply: the branch's policy if it has one (and it is the company's), otherwise the company setting. Leave (`ApplyLeaveCommandHandler`) counts days with the employee's branch policy, and the holiday calendar returns the branch's days (`WeeklyOffDto.PolicyName`, null for the company's) for the branch asked for or, for employees, their own branch.

### 12.13 Employee Master & 360° Profile [FR-13]
- **Primary Actor**: HR Admin / Employee (Level 2/3)
- **Traceability**: `FR-13.1` to `FR-13.7`
- **Commands**: `CreateEmployeeCommand`, `UpdateEmployeeCommand`, `UpdateMyProfileCommand`, `UpsertBankDetailsCommand`, `UpsertEmergencyContactsCommand`
- **Queries**: `GetEmployeeByIdQuery`, `ListEmployeesQuery` (server-side forced `companyId`), `GetMyEmployeeProfileQuery`, `GetOrgChartQuery`, `GetEmploymentHistoryQuery`, `GetDirectReportsQuery`, `ExportEmployeesQuery`
- **Security**: AES-GCM encryption on PAN, Aadhaar, and Bank Account (`FR-13.3`).

### 12.14 Pre-Boarding, Offer Management & E-Sign [FR-14]
- **Primary Actor**: Recruiter / HR Admin
- **Traceability**: `FR-14.1` to `FR-14.4`
- **Commands**: `GenerateOfferLetterCommand`, `AcceptOfferLetterCommand` (Token), `DeclineOfferLetterCommand` (Token), `ResendOfferLetterCommand`
- **Queries**: `GetOfferLetterByIdQuery`, `ListOfferLettersQuery`, `DownloadOfferLetterPdfQuery`
- **As built (2026-12-03)**: postings — `CreateJobPostingCommand`, `UpdateJobPostingCommand`, `MoveJobPostingCommand` (publish, hold, close, reopen); candidates — `AddCandidateCommand`, `UpdateCandidateCommand`, `MoveCandidateCommand` (screen, shortlist, reject with a reason, withdraw, reconsider), `AddCandidateNoteCommand`; interview rounds — `ScheduleInterviewCommand`, `RescheduleInterviewCommand`, `CancelInterviewCommand`, `SubmitInterviewFeedbackCommand` (verdict, 1–5 rating, feedback; the interviewer only, once); offers — `CreateOfferCommand`, `UpdateOfferCommand` (draft only), `MoveOfferCommand` (send, resend, withdraw), `RespondToOfferCommand` (anonymous accept or decline), `HireCandidateCommand`; queries `GetJobPostingsQuery` (with open postings, candidates in the running, upcoming interviews and offers out), `GetJobPostingQuery` (with its candidates), `GetCandidatesQuery`, `GetCandidateQuery`, `GetOffersQuery`, `GetMyInterviewsQuery`, `GetOfferLetterQuery`. Flow: Applied → Screening → Interview (scheduling a round shortlists) → Offered (offer sent) → Hired; Rejected and Withdrawn can be reconsidered. One live offer at a time; sending creates a random token, stores only its HMAC, emails the link `{app}/offer?token=` valid 7 days, and shows it once to the sender; resend makes a new token; withdrawing kills the link and puts the candidate back to Interview, and rejecting the candidate kills it too. A declined offer withdraws the candidate. The offer link finds the tenant and company from the offer (`ITenantContextSetter.SetSystem()`, then the offer's tenant), never from the request. Hire turns an accepted offer into an employee through `CreateEmployeeCommand` (seat cap applies), in the posting's department and the offer's designation, joining on the offer's date. Permissions: `recruitment.view` (postings, candidates, rounds and notes), `recruitment.create` (postings), `recruitment.manage` (candidates, rounds, notes), `recruitment.offer` (offers and hiring), `recruitment.interview` (own rounds and feedback; interviewers see only their rounds of a candidate, no offers or notes). Every posting, candidate, round and offer carries the actions the caller may take (`RecruitmentActor`). The letter is a print-friendly web page; PDF generation and document collection (`FR-14.4`) move to Onboarding. See §11.5.

### 12.15 Onboarding Checklists & Document Verification [FR-15]
- **Primary Actor**: HR Admin (Level 2)
- **Traceability**: `FR-15.1`, `FR-15.2`
- **Commands**: `CreateOnboardingChecklistCommand`, `VerifyOnboardingItemCommand`, `CompleteOnboardingCommand`
- **Queries**: `GetEmployeeOnboardingStatusQuery`, `ListPendingOnboardingsQuery`
- **As built (2026-12-04)**: checklist — `CreateChecklistItemCommand`, `UpdateChecklistItemCommand`, `RemoveChecklistItemCommand`, `AddSuggestedChecklistCommand` (12 usual joining items: Aadhaar, PAN, photo, education certificates and bank proof to hand in, read the policies, work email, laptop, ID card, attendance setup, salary bank details, meet the team; only the missing ones are added); onboardings — `StartOnboardingCommand` (copies the checklist; due dates = joining date + `due_days`; the hire date when no date is given; one live onboarding per employee), `AddOnboardingItemCommand` (an extra item for this joiner only), `CancelOnboardingCommand` (reason; frozen afterwards; a new one may be started); items — `MoveOnboardingItemCommand` (complete, send back with a reason, waive with a reason (optional items only), reopen), `UploadOnboardingDocumentCommand` (the joiner, or HR for them; PDF/JPG/PNG/WEBP by extension, at most 5 MB; stored privately under the tenant folder; goes to Submitted, and a new upload replaces the file); queries `GetChecklistQuery`, `GetOnboardingsQuery` (status, `overdueOnly`, search; counts in progress, overdue, documents to check, completed this month), `GetOnboardingQuery`, `GetEmployeeOnboardingQuery` (with `canStart`), `GetMyOnboardingQuery`, `GetOnboardingDocumentQuery`. The onboarding completes by itself when every item is done or waived and goes back to In progress when one is reopened. Document collection (`FR-14.4`) is the document items: the joiner hands them in, HR accepts or sends back. Permissions: `onboarding.view` (list, checklist, any onboarding), `onboarding.manage` (checklist, start, extra items, cancel, send back, waive, reopen); the joiner sees and works their own onboarding without a permission, and the manager completes Manager items of their reports (`OnboardingActor`). Every onboarding and item carries the actions the caller may take. See §11.5.

### 12.16 Employee Lifecycle (Transfers, Promotions, Exit & Offboarding) [FR-16]
- **Primary Actor**: HR Admin / Manager
- **Traceability**: `FR-16.1` to `FR-16.3`
- **Commands**: `TransferEmployeeCommand`, `PromoteEmployeeCommand`, `SubmitResignationCommand`, `ProcessExitClearanceCommand`, `TerminateEmployeeCommand`, `ReactivateEmployeeCommand`
- **Queries**: `GetExitClearanceStatusQuery`, `ListResignationsQuery`
- **As built (2026-12-04), resignation and exit clearance (FR-16.2, FR-16.3)**: tables `employee_exits` (company-scoped, same-tenant FK `fk_employee_exits_company_id_same_tenant`; `employee_id`, `type` (1 resignation, 2 termination), `status` (1 waiting for HR, 2 in clearance, 3 completed, 4 withdrawn), `requested_last_day`, `last_working_day`, `reason`, who submitted, accepted and closed it and when, `hr_note`; a unique partial index `ix_employee_exits_employee_id_open` keeps one exit in progress per employee, and `(company_id, status)` serves the list) and `employee_exit_items` (the clearance steps: `area` 1 manager, 2 IT, 3 finance, 4 HR, `title`, `sort_order`, `is_done`, who ticked it and when, `note`). Every exit gets five steps: work handed over, sign-in and system access removed, final settlement worked out, exit interview held, relieving and experience letters issued. In `Features/Exits`: `ResignCommand`, `WithdrawMyResignationCommand`, `StartExitCommand`, `AcceptExitCommand`, `WithdrawExitCommand`, `MarkExitItemCommand`, `CompleteExitCommand`, `GetExitsQuery`, `GetExitQuery`, `GetExitCandidatesQuery` and `GetMyExitQuery`, module `LIFECYCLE`. Permissions: `exits.self` (resign; every role), `exits.view` (see every exit; finance, which also ticks the finance step when it holds `payroll.manage`), `exits.manage` (HR: accept, start, tick, withdraw, complete). An employee resigns with a last working day from today up to 180 days ahead and may withdraw it until HR accepts it; HR accepts it with the agreed day (it may differ from the one asked for) or starts an exit itself, which goes straight to clearance (a past day is allowed for HR, never before joining). The assets still assigned are read live from `asset_assignments`. Completing needs every step done, no asset out and today on or after the last working day; it calls the new `Employee.Resign` (status Resigned, a "Resignation" history entry) or `Employee.Terminate`. Nobody handles their own exit. HR and the employee's manager are told of a resignation, the employee when it is accepted or HR withdraws it. Leavers keep their sign-in; the direct `PATCH /employees/{id}/terminate` stays for immediate terminations. FR-16.4 is built separately (below).
- **As built (2026-12-07), moving to another company (FR-16.4, FR-25.6)**: `employees.previous_employee_id` (nullable, same-tenant FK `fk_employees_previous_employee_id_same_tenant`, unique where set) links a record to the one it continues. The unique indexes on `(tenant_id, email)` and `(tenant_id, national_id)` now apply only to people still employed (`employment_status NOT IN (4, 5) AND is_deleted = false`), so the new record keeps the person's email and national ID; creating an employee still refuses an email or national ID used by anyone, past or present. In `Features/CompanyMoves`: `MoveEmployeeToCompanyCommand`, `GetCompanyMoveOptionsQuery` and `GetEmployeeRecordsQuery`, `CompanyMovesController` (module `LIFECYCLE`; `employees.transfer` to move, `employees.view` for records). The employee must be in the active company and the target another company the caller can use. The move date is after joining, at most 60 days back and 30 ahead, and in a month whose payroll is not approved in either company. Open loans or advances (FR-25.6), assets not returned, an exit or salary revision in progress, direct reports still employed, or moving oneself stop it. In one transaction: the old record ends the day before (`Employee.MoveOut`: status Resigned, a "Moved to another company" history entry, the sign-in unlinked), then a new record is created in the target company with a new `EMP-year-sequence` code, the placement given, the same personal details, PAN, UAN and ESIC number (`Employee.ContinueFrom`, a "Joined from another company" history entry), the bank accounts and emergency contacts copied, optionally a salary from the move date, and the person's user linked to it. The user is given the target company and it becomes their default; their old company access stays. Leave balances, payroll and documents are not carried over. Rehiring a record that was continued elsewhere is refused. The person is notified. A move counts as a leaver in the old company's attrition report.

### 12.17 Attendance Core & Multi-Device Synchronization [FR-17]
- **Primary Actor**: Employee / HR Admin (Level 2/3)
- **Traceability**: `FR-17.1` to `FR-17.6`
- **Commands**: `CheckInCommand` (GPS/Selfie/Web), `CheckOutCommand`, `RecordDevicePunchLogCommand`, `BulkImportAttendanceCommand`
- **Queries**: `GetAttendanceHistoryQuery`, `GetTodayMyAttendanceQuery`, `GetAttendanceSummaryQuery`, `GetLiveAttendanceStatusQuery`
- **As built (2026-12-11), my attendance month (FR-17.5)**: `GET /api/v1/attendance/me/calendar?year=&month=` (`attendance.self`) runs `GetMyAttendanceCalendarQuery` (validator: year 2000 to 2100, month 1 to 12, field errors `Year` and `Month`; no employee: `EmployeeMessages.NoEmployeeLinkedToUser`). `GetMyAttendanceCalendarQueryHandler` reads the month's records (`IAttendanceRepository.GetHistoryAsync`), approved leave overlapping it with its type (`ILeaveRequestRepository.GetApprovedForEmployeeAsync`, new), the branch's and company-wide holidays (`IHolidayRepository.GetHolidaysAsync`), the weekly days off from `IEmployeeDaysOff` (the roster's off day, else the branch's or company's weekly off, as leave and payroll use) and the field visits (`IFieldVisitRepository.GetVisitsAsync`, dated on the field day by `FieldDay.DateOf`). `AttendanceCalendar.Build` (pure) gives one `AttendanceCalendarDayDto {date, status, checkIn, checkOut, workedMinutes, isLate, holidayName, leaveTypeName, isToday, isFuture}` per day. Status (`AttendanceDayStatus`, sent camel case): a record wins (Present and Late give `present`, HalfDay `halfDay`, Absent `absent`, OnLeave `leave`, Holiday `holiday`, Weekend `weeklyOff`); else outside employment (before `hire_date`, after `termination_date`) `none`; else approved leave `leave`, holiday `holiday`, weekly off `weeklyOff`, field visit `field`; else a day before today `absent`, otherwise `none`. `isLate` is set on worked days whose record is Late or has late minutes. Times are "HH:mm" on the branch clock (`AttendanceClock.Local` with the branch time zone), `workedMinutes` = working hours × 60 once checked out, today is the branch's today. `AttendanceCalendarTotalsDto {present, late, halfDay, absent, leave, field, holiday, weeklyOff}` counts the days by status, `late` among `present`. `GET me/summary` is unchanged (it counts records only, `presentDays` without late days). Web: `features/my/calendar.ts` (`calendarWeeks` Monday-first, `addMonths`, `dayDetail`, status styles; tested), `components/attendance-calendar.tsx`, `components/month-nav.tsx`; My attendance has Calendar / List views and status tiles.

### 12.18 Attendance Policies & Overtime Engine [FR-18]
- **Primary Actor**: HR Admin / Manager
- **Traceability**: `FR-18.1` to `FR-18.4`
- **Commands**: `ConfigureAttendancePolicyCommand`, `SubmitOTRequestCommand`, `ApproveOTRequestCommand`, `RejectOTRequestCommand`
- **Queries**: `GetAttendancePolicyQuery`, `ListOTRequestsQuery`, `GetOTReportQuery`
- **As built (2026-12-03)**: overtime requests only, with `CreateOvertimeCommand`, `CancelOvertimeCommand`, `ReviewOvertimeCommand` (approve or reject), `GetOvertimeListQuery` and `GetMyOvertimeQuery`. Pay goes through payroll at the company's overtime rates (see the overtime slabs note below). See `overtime_requests` in §11.9.
- **As built (2026-12-07), day thresholds per shift (FR-18.1)**: the grace period was already per shift. `shifts.half_day_hours` and `shifts.full_day_hours` (nullable `numeric(4,2)`, migration `AddShiftDayThresholds`) are set on `CreateShiftCommand` / `UpdateShiftCommand`: each optional, more than 0, the half day shorter than the shift, the full day no longer than it, the half day fewer than the full day. At check-out (`CheckOutCommandHandler`), `AttendanceRecord.ApplyDayThresholds` compares the hours between check-in and check-out with the record's shift (`Shift.ShortDayStatus`): a day counted Present or Late becomes Absent below the half-day hours and HalfDay below the full-day hours, and the check-out message says so. Shifts without thresholds, days without a check-out, manual marking, corrections and imports are unchanged.
- **As built (2026-12-07), overtime pay register (FR-18.3)**: `GetOvertimeRegisterQuery` and `ExportOvertimeRegisterQuery` (`year`, `month`; `payroll.view`, module `OVERTIME`) for the active company. The register holds approved overtime worked in the month (`IOvertimeRequestRepository.GetApprovedBetweenAsync`), grouped by employee (`OvertimeRegister.Build`): hours, hours paid and the amount paid by an approved payroll (`overtime_requests.payroll_run_id` / `paid_amount`, with the run's month and year), and hours still waiting for a payroll run; plus the month's totals and how many requests still wait for approval (not in the register). Rejected and cancelled requests are left out. The export is a CSV (one line per request with status and the payroll month, a total line; fields quoted, formula signs neutralised) returned base64 like the statutory files. No new tables.
- **As built (2026-12-07), overtime slabs (FR-18.4)**: three company settings in group "Overtime" (`CompanySettingCatalog.OvertimeFirstRateHours` `overtime.firstRateHours`, 0.5 to 12 hours; `OvertimeHigherRate` `overtime.higherRate` and `OvertimeDayOffRate` `overtime.dayOffRate`, 1 to 4 times the hourly basic). Each defaults to 0, which `CompanySetting.ZeroText` allows below the range and names ("Off", "Same as the overtime pay rate", "Same as other days"); so companies that change nothing are paid as before. `CompanySettingDto.zeroText` carries it and out-of-range values get `SystemSettingMessages.RangeOrZeroFormat`. Payroll (`PayrollRunBuilder`) builds `PayrollAdjustments.OvertimeRules(Rate, FirstRateHours, HigherRate, DayOffRate)` from these and `payroll.overtimeRate`; `PayrollAdjustments.OvertimeAmounts` prices each request at the hourly basic (basic ÷ 26 ÷ 8): on a weekly day off or holiday of the employee's branch every hour at the day-off rate when it is set; otherwise the first `FirstRateHours` of the day at the overtime pay rate and the rest at the higher rate (a day's requests share the first hours in id order; an employee has one request a day); with no slab every hour at the overtime pay rate. `PayableOvertime` gained `Date` and `DayOff`; `ILossOfPayReader.DaysOffAsync` finds the days off and holidays (read only when a day-off rate is set). The amount per request is kept in `overtime_requests.paid_amount` as before. No new tables.

### 12.19 Attendance Regularization & Corrections [FR-19]
- **Primary Actor**: Employee / Manager / HR Admin
- **Traceability**: `FR-19.1` to `FR-19.3`
- **Commands**: `RequestAttendanceCorrectionCommand`, `ApproveAttendanceCorrectionCommand`, `RejectAttendanceCorrectionCommand`
- **Queries**: `ListPendingRegularizationsQuery`, `GetRegularizationByIdQuery`
- **As built (2026-12-07), manager then optional HR approval (FR-19.2, FR-19.3)**: `CorrectionStatus.ManagerApproved` (4) and `attendance_corrections.manager_employee_id`, `manager_approved_at`, `manager_remarks` (varchar(500)); migration `AddCorrectionManagerApproval`. `CorrectionReviewer` (resolved by `ICorrectionReviewerResolver` from the caller's employee record and permissions): the employee's direct manager with `attendance.approve` decides a pending request; HR (`attendance.manage`, the owner included) decides any open request (pending or approved by the manager); nobody decides their own, and someone with `attendance.approve` who is not the employee's manager is refused (before this, any holder could approve). The company setting `attendance.hrConfirmsCorrections` (a switch, `CompanySetting.IsSwitch`, off by default) decides what a manager's approval does: off, the attendance is corrected at once; on, the request becomes ManagerApproved and the attendance changes only when HR approves. HR may reject after the manager approved. Approve and reject check the correction's company is among the caller's allowed companies and refuse a decided request (the entity throws too). `GetAttendanceCorrectionsListQuery.AwaitingMe` lists only what the caller can decide now (`CorrectionQueue`: pending requests of direct reports for a manager, every open request for HR, never their own), and every row carries `CanDecide`. A second request for a day is refused while one is open. Notifications: the manager (or the approvers when there is none) on a request, HR when a manager's approval waits for them, and the employee at each decision.

### 12.20 Shifts & Rotating Rosters (Factory & Office) [FR-20]
- **Primary Actor**: HR Admin (Level 2)
- **Traceability**: `FR-20.1` to `FR-20.4`
- **Commands**: `CreateShiftCommand`, `UpdateShiftCommand`, `DeleteShiftCommand`, `AssignShiftRosterCommand`, `SwapEmployeeShiftCommand`
- **Queries**: `ListShiftsQuery`, `GetShiftByIdQuery`, `GetMonthlyRosterQuery`
- **As built (2026-12-07), shift swap requests between employees (FR-20.2)**: table `shift_swaps` (company-scoped, same-tenant FK `fk_shift_swaps_company_id_same_tenant`; `requester_id`, `colleague_id`, `swap_date`, `requester_shift_id` and `colleague_shift_id` (the shifts each worked that day when asked), `reason` (500), `status` (`ShiftSwapStatus`: 1 with the colleague, 2 waiting for HR, 3 approved, 4 declined, 5 rejected, 6 withdrawn), `requested_at`, `colleague_answered_at`, `colleague_note`, `decided_by_name`, `decided_at`, `decision_note`; indexes on company and status, company and day); migration `AddShiftSwaps`. `ShiftSwapHandlers`: `RequestShiftSwapCommand` (the signed-in employee; a colleague of the same company who has not left; a day after today and at most 60 days ahead; both on a shift that day, different ones; neither in another open swap that day), `AnswerShiftSwapCommand` (only the colleague, while it waits for them), `ApproveShiftSwapCommand` (HR, `shifts.manage`, not one of the two; refused once the day has passed or when either roster changed since the request), `RejectShiftSwapCommand` (HR, any open swap they are not part of), `CancelShiftSwapCommand` (the requester, while open); `GetShiftSwapsQuery` (HR: the company's; others: those they asked or were asked; each row says what the caller may do, and the list how many wait for them) and `GetShiftSwapOptionsQuery` (the caller's shift on a day and the colleagues on another shift without an open swap). Approval calls `ShiftPlacement.PlaceForDayAsync` for both: the assignment covering the day ends the day before (or is cancelled when it starts that day), a one-day assignment of the other shift is added and the original resumes the day after, so the rest of the roster is unchanged. Notifications: the colleague on a request and a withdrawal, the requester on an answer, HR when one waits for them, and both on HR's decision. The older `roster/swap` endpoint (HR swaps two employees from a day on) is unchanged.

### 12.21 Leave Types & Accrual Policy Engine [FR-21]
- **Primary Actor**: HR Admin (Level 2)
- **Traceability**: `FR-21.1` to `FR-21.3`
- **Commands**: `CreateLeaveTypeCommand`, `UpdateLeaveTypeCommand`, `DeleteLeaveTypeCommand`, `RunMonthlyLeaveAccrualJobCommand`
- **Queries**: `ListLeaveTypesQuery`, `GetLeaveTypeByIdQuery`

### 12.22 Leave Requests & Balance Management [FR-22]
- **Primary Actor**: Employee / Manager / HR Admin
- **Traceability**: `FR-22.1` to `FR-22.5`
- **Commands**: `SubmitLeaveRequestCommand`, `ApproveLeaveRequestCommand`, `RejectLeaveRequestCommand`, `CancelLeaveRequestCommand`
- **Queries**: `GetLeaveBalancesQuery`, `GetMyLeaveBalancesQuery`, `ListLeaveRequestsQuery`, `GetLeaveCalendarQuery`
- **As built (2026-12-28), who decides leave (FR-22.2)**: `Features/Leave/Common/LeaveReviewer` holds the rule for approve, reject, cancel and the request list, like `OvertimeReviewer`: `leave.manage` (HR) decides at both steps, `leave.approve` only for direct reports and only while `PendingManagerApproval`; never the caller's own. Refusals are `LeaveMessages.OnlyTheirManagerOrHr` and `OnlyHrCanDecideNow`. `GET leave/requests` rows carry `canDecide` and `canCancel`, which the portal uses for its buttons. A new request notifies the manager if they hold `leave.approve`, otherwise the holders of `leave.manage` (`NotificationRecipients.FallbackPermission`); the HR step notifies the holders of `leave.manage`.

### 12.23 Salary Structures, Payheads & Templates [FR-23]
- **Primary Actor**: Finance / HR Admin
- **Traceability**: `FR-23.1` to `FR-23.3`
- **Commands**: `CreatePayheadCommand`, `UpdatePayheadCommand`, `CreateSalaryStructureCommand`, `AssignSalaryTemplateCommand`
- **Queries**: `ListPayheadsQuery`, `GetSalaryStructureByEmployeeQuery`
- **As built (2026-12-04), payheads**: `CreatePayheadCommand`, `UpdatePayheadCommand`, `SetPayheadActiveCommand`, `DeletePayheadCommand`, `AddDefaultPayheadsCommand` (adds the usual payheads whose code and name are both free) and `GetPayheadsQuery` (the payheads with how many structures use each, `canManage` and the number of usual payheads missing), in `Features/Payheads`. The company is always the active one. Rules (`PayheadRules`): codes and names are unique in the company (case ignored); PF, ESI, PT and TDS, the codes compliance returns read, must be deductions; a reimbursement must be an earning; percentages are at most 100; a code used by a structure cannot change and such a payhead cannot be removed (it can stop being offered). Structures copy a payhead's line, so changing a payhead does not change structures already built. Permission `payroll.manage` (Finance), module `PAYROLL`. The old endpoints, which wrote lines into any structure id with no company check, were removed.
- **As built (2026-12-07), formula payheads (FR-23.1, calculation method incl. formula)**: `CalculationType.Formula` (4) on payheads and structure lines; column `formula` varchar(`PayFormulaLimits.MaxLength`, 300) on `payheads` and `salary_components` (migration `AddPayFormulas`), kept only on formula lines (the default value is then 0). `Features/Payroll/Common/PayFormula` parses and works out a formula: numbers, `+ - * /`, brackets, comparisons (`> < >= <= = <>`, true is 1), `MIN`/`MAX` (1-20 values), `ROUND` (1-2), `FLOOR`, `CEIL`, `ABS` and `IF(condition, then, else)`, over the names `BASIC` (the basic paid this month), `MONTHLY_BASIC`, `PAID_DAYS`, `MONTH_DAYS`, the codes of earlier lines and, in deductions only, `GROSS`. Division by zero is 0 and a formula line never pays below 0. Order (`PayFormula.StructureProblems`, the same order `PayrollCalculator` works lines out in): fixed and % of basic earnings, formula earnings in their order, % of gross earnings, then `GROSS`, other deductions, formula deductions in their order; a formula may use only names worked out before it and never its own code. Structures without formula lines are worked out as before. Errors (`PayFormulaMessages`) name the token or name at fault and go to `formula` (payheads) or `Components[i].Formula` (structures). A payhead's formula may use the codes of the company's other payheads; the order is checked when it is put in a structure. `PlainTextJsonConverter` reads `formula` trimmed but not HTML-sanitized (the API's sanitizer would encode `<` and `>`), which is safe because only formulas the grammar accepts are kept. `PreviewSalaryStructureQuery` (`POST /payroll/structures/preview`) works a structure's lines out for a monthly basic over a full 30-day month without saving anything (`SalaryPreviewDto`: lines, gross, deductions, net).
- **As built (2026-12-07), PF and ESI wages (FR-23.1, FR-29.1, FR-29.2)**: payheads and structure lines have `is_pf_wage` and `is_esi_wage` (bool; always false on deductions; migration `AddStatutoryWageFlags`, which sets `is_esi_wage` on existing earnings other than reimbursement payheads, so returns stay as they were). A new payhead counts towards ESI unless it is a reimbursement and towards PF only when asked (`Payhead.UsualEsiWage`; the usual HRA, conveyance, medical, special and bonus count towards ESI); a reimbursement may not count towards either (`PayheadMessages.ReimbursementNotWages`, field `isPfWage` or `isEsiWage`). The commands and `CreateSalaryComponentDto` take `isPfWage` / `isEsiWage` as optional (null: no for PF, the usual for ESI; structure lines default to ESI). `PayrollCalculator` works out PF wages (the basic and flagged earnings) and ESI wages (the basic and flagged earnings) after the gross, and deduction formulas may use them as `PF_WAGES` and `ESI_WAGES` (`PayFormula.DeductionOnly`), e.g. `MIN(PF_WAGES * 0.12, 1800)`. `PayrollRunBuilder` keeps them on the payslip (`payslips.pf_wages`, `esi_wages` numeric(18,2), null on older payslips); overtime, arrears, encashment and other payroll lines are added to ESI wages, reimbursements are not. `StatutoryRules.PfWages` / `EsiWages` read them, falling back to the basic and to gross less reimbursements; `StatutoryRowDto.esiWages` (0 without ESI) feeds employer ESI and the ESIC return. The structure preview returns `pfWages` and `esiWages`.

### 12.24 Salary Revisions & Increment History [FR-24]
- **Primary Actor**: HR Admin / Finance
- **Traceability**: `FR-24.1` to `FR-24.3`
- **Commands**: `ReviseSalaryCommand`, `ApproveSalaryRevisionCommand`
- **Queries**: `GetSalaryRevisionHistoryQuery`
- **As built (2026-12-04)**: table `salary_revisions` (company-scoped, same-tenant FK `fk_salary_revisions_company_id_same_tenant`; `employee_id`, `kind` (1 percentage, 2 amount), `value`, `current_salary` and `current_structure_id` as in force on the date when proposed, `new_salary`, `new_structure_id` (null keeps the structure), `effective_from`, `reason`, `status` (1 waiting for HR, 2 waiting for finance, 3 approved, 4 rejected, 5 withdrawn), the proposer (user, employee, name, time), HR's review (name, time, note) and the decision (name, time, note); indexes `(company_id, status)` and `(employee_id, effective_from)`). In `Features/SalaryRevisions`: `ProposeSalaryRevisionCommand`, `ForwardSalaryRevisionCommand`, `ApproveSalaryRevisionCommand`, `RejectSalaryRevisionCommand`, `CancelSalaryRevisionCommand`, `GetSalaryRevisionsQuery` and `GetSalaryRevisionOptionsQuery`, module `SALARY_REVISE`. Permissions: `salary.propose` (managers, for their direct reports; HR and finance for anyone), `salary.review` (HR: sends it to finance or rejects it), `salary.manage` (finance: approves or rejects), `salary.view` (sees every revision). A proposal by someone with `salary.review` skips the HR step. Nobody proposes or decides on their own salary; only the proposer withdraws. A percentage is rounded to whole rupees. Rules checked when proposed and again when approved: the employee is still employed then, the date is not before joining, at most 365 days ahead, not in a month whose payroll is approved or paid (back-dating into an unpaid month is allowed; for paid months see the salary arrears note), no salary starts on or after it, and a salary is in force on it; one open revision per employee. Approval ends the salary in force the day before and adds an `employee_salary_assignments` row with the new basic (and structure); it is refused if the salary changed since the proposal. HR and finance are notified when it waits for them, the employee and the proposer when it is approved, the proposer when it is rejected. `ApprovePayrollRunCommand` now also recalculates each payslip's gross and deductions, so payroll calculated before a salary change must be calculated again. The employee's increment history is `GET /payroll/structures/history/{employeeId}` plus the revisions filtered by employee.
- **As built (2026-12-07), salary arrears (FR-24.1, retrospective revisions)**: a raise may now start in a month whose payroll is approved or paid, up to `SalaryRevisionLimits.MaxArrearMonths` (12) months back from the first of this month (`TooFarBackFormat`); a cut still cannot (`PayrollPaidFormat`, checked on proposal and again on approval). On approval `SalaryRevisionHandlers` takes the employee's payslips of approved or paid regular runs from the revision's month on and, per month, works out the salary earnings (basic and the structure's earnings for the payslip's paid days, `PayrollCalculator`) at the old and the revised salary and structure (`SalaryRevisionRules.Arrears`); months where the revision adds something become rows of table `salary_arrears` (company-scoped, same-tenant FK `fk_salary_arrears_company_id_same_tenant`; `salary_revision_id` FK cascade, `employee_id` and `payroll_run_id` FK restrict; `period_year`, `period_month`, `paid_days` numeric(5,2), `paid_gross`, `revised_gross`, `amount` numeric(18,2), `approved_at`; indexes `(company_id, payroll_run_id)`, `(company_id, period_year, period_month)`, `payroll_run_id`; migration `AddSalaryArrears`). A whole month is owed however late in it the revision starts, as payroll pays a month at the salary in force on its last day. The employee is notified (`SalaryArrears`). `SalaryRevisionDto` carries `arrears` (`SalaryArrearDto`) and `arrearsTotal`; `SalaryRevisionOptionsDto.earliestDate` is now the earliest day allowed and `arrearsBefore` the first unpaid day. Payroll: `PayrollRunBuilder` pays unpaid arrears of earlier months approved before the run's month ended as earning `ARREAR` ("Salary arrears", `PayrollAdjustments.ArrearsCode`, taxed like other earnings); approving the run records it on them, cancelling it makes them owed again. Cancelling an approved month removes its unpaid arrears (calculated again, the month pays the revised salary) and is refused once any of them is paid (`PayrollMessages.ArrearsAlreadyPaid`). Arrears of someone who has left are paid only if they are in a later run.

### 12.25 Loans, Advances & EMI Recovery Engine [FR-25]
- **Primary Actor**: Employee / HR / Finance
- **Traceability**: `FR-25.1` to `FR-25.6`
- **Commands**: `ApplyForLoanCommand`, `ApproveLoanCommand`, `DisburseLoanCommand`, `ForecloseLoanCommand`
- **Queries**: `GetLoanDetailsQuery`, `ListMyLoansQuery`, `ListCompanyLoansQuery`, `GetLoanEmiScheduleQuery`
- **As built (2026-12-07), closing a loan early (FR-25.4, FR-25.6)**: `SettleLoanCommand` (`POST /loans/{id}/settle`, `loans.approve`) closes an active loan as paid off (the employee repaid the balance in one go) or written off (the company waives it). The loan must be in the active company and not the caller's own; the settled day is between the payout date and today, and a note (receipt, reference or reason) is required. `LoanRecord.Settle` moves what is left into `settled_amount`, sets the balance to 0, the status to Closed and `closure_kind` (new enum `LoanClosureKind`: PaidOff 1, WrittenOff 2), `closed_on`, `closed_by_user_id` and `closure_note`; every instalment not yet recovered gets `loan_emi_schedules.settled_on`, and `GetDueEmisAsync` skips those, so payroll stops deducting them. A payroll run already calculated for the month is refused at approval until it is calculated again (the existing staleness check). Repayment and reversal now compute the balance as principal − repaid − settled, so cancelling an earlier payroll after closing reopens the loan for just that instalment. The employee is notified ("Your loan is closed"). A closed loan no longer blocks a move to another company (FR-25.6). Migration `AddLoanSettlement` (new columns only).

### 12.26 Expense Claims & Reimbursements [FR-26]
- **Primary Actor**: Employee / Manager / Finance
- **Traceability**: `FR-26.1` to `FR-26.4`
- **Commands**: `SubmitExpenseClaimCommand`, `ApproveExpenseClaimByManagerCommand`, `ApproveExpenseClaimByFinanceCommand`, `RejectExpenseClaimCommand`, `ProcessReimbursementBatchCommand`
- **Queries**: `ListExpenseClaimsQuery`, `GetExpenseClaimByIdQuery`, `ListMyExpensesQuery`

### 12.27 Field Employee Live GPS Tracking & Visit Logs [FR-27]
- **Primary Actor**: Field Employee / Manager
- **Traceability**: `FR-27.1` to `FR-27.4`
- **Commands**: `RecordLiveGpsLocationCommand`, `CheckInClientVisitCommand`, `CheckOutClientVisitCommand`
- **Queries**: `GetFieldEmployeeLiveLocationsQuery`, `GetEmployeeVisitHistoryQuery`, `GetTravelDistanceReportQuery`
- **As built (2026-12-04)**: `CheckInCommand` (client, purpose, location, accuracy, optional address; refused while the employee has an open visit), `CheckOutCommand` (own open visit only; notes and an optional location), `RecordPingsCommand` (1–100 locations, each with an optional phone time, accuracy and battery; older than 24 hours or more than 5 minutes ahead are skipped and counted); queries `GetMyFieldDayQuery`, `GetFieldDayQuery`, `GetFieldBoardQuery` (everyone with a visit or location on the day: last seen, online within 15 minutes, open visit, visits, km, battery; totals) and `GetFieldVisitsQuery` (paged, at most 92 days, search on client, purpose, name or code, with the km of every match). Visits and locations are always the signed-in employee's own (`ISelfServiceEmployeeResolver`); the client never sends an employee id. Who sees what is `FieldActor`: `field.manage` everyone in the active company, `field.view` the caller's direct reports, everyone their own. Kilometres come from `FieldRoute` (pure, haversine): points in time order, points less accurate than 200 m left out, hops faster than 150 km/h skipped as bad fixes, hops under 25 m treated as jitter; a visit's km is the route from the last check-out that day (or the start of the day) to the check-in. Days run on India time (`FieldDay`). The old handlers (which took the employee id from the request and let anyone check out any visit), the AutoMapper profile and the client-supplied distance were removed. Not built: a live map tile layer (the web shows a route sketch and links to OpenStreetMap), geofences, travel-allowance claims from the km, and a ping retention job; signatures and photos: see the next note.
- **As built (2026-12-08), signatures and photos (FR-27.2)**: table `field_visit_files` (company-scoped, same-tenant FK `fk_field_visit_files_company_id_same_tenant`, row-level security, cascade from `field_visits`; `kind` (`FieldVisitFileKind`: 1 signature, 2 photo), `file_key` (storage folder `field-visits`), `content_type`, `size_bytes`, `signed_by` (signature only, 150), `taken_at`, optional `latitude`/`longitude`; migration `AddFieldVisitFiles`). `FieldVisit.AddFile` keeps one signature (a new one replaces it) and at most `FieldLimits.MaxPhotos` 5 photos; `FieldVisitDto.Files` lists the signature first, then the photos as taken. `AddFieldVisitFileCommand` (own visit only, `FieldFileRules.CanChange`: open or the India day of the check-out; validator: `.png` up to 512 KB with `signedBy` for a signature, `.jpg/.jpeg/.png/.webp` up to 5 MB for a photo, both or neither of the coordinates) reads the file and takes the type from its bytes (`FieldFileRules.Sniff`: PNG, JPEG, WEBP; a signature must be PNG). `DeleteFieldVisitFileCommand` follows the same rules. `GetFieldVisitFileQuery` checks `CanViewSensitiveData` (support mode without it: 403 `SensitiveDataRestricted`) and `FieldActor.CanSee`, then streams the file as `visit-{employee code}-{date}-signature.png` or `visit-{employee code}-{date}-photo-{n}.{ext}`. A replaced or removed file stays in storage, as document files do. The visit queries include the files.
- **As built (2026-12-08), travel allowance (FR-27.3)**: company setting `field.travelRatePerKm` (`CompanySettingCatalog.TravelRatePerKm`, group Field work, 0 = off, 0.5 to 100). `TravelAllowance` (`Features/FieldTracking/Common`): `Km` sums the month's `DistanceTraveledKm` to 0.1 km, `Amount` is km x rate to the paisa, `WhyNot` (off, month not over, already claimed, no km), `Standing` (the newest claim that is not rejected, else the newest rejected one), `Description`, `ClaimLabel`. `TravelAllowanceHandlers`: `GetTravelAllowanceReportQuery` (visits of the month by `FieldActor.ListScope`, with each person's claim from `IExpenseClaimRepository.GetTravelClaimsAsync`), `ExportTravelAllowanceQuery` (XLSX `travel-allowance-YYYY-MM.xlsx`: code, employee, visits, km, rate, allowance, claim, claimed, total row), `GetMyTravelAllowanceQuery` and `ClaimMyTravelAllowanceCommand` (own month only; refused before joining or above `expenses.maxClaimAmount`; `ExpenseClaim.CreateTravelAllowance`: category Travel, Submitted, dated the month's last day, no receipt). Year 2000 to 2100 and month 1 to 12 are validated (`FieldLimits.MinTravelYear`/`MaxTravelYear`).
- **As built (2026-12-11), field board across companies (FR-27.4)**: no new table. `GET api/v1/field/board?date=&allCompanies=true` (`field.view`; `GetFieldBoardQuery(Date, AllCompanies)`): with the flag `IFieldActorResolver.ResolveForCompaniesAsync(ITenantContext.AllowedCompanyIds)` builds a `FieldActor` per company (the same `field.manage` / `field.view` permissions, and the caller's own employee record in that company from `IEmployeeRepository.GetAllByUserIdAsync`, preferring one still employed), `FieldBoardScope.For` keeps the companies where `FieldActor.ListScope()` allows (everyone with `field.manage`, else the caller's direct reports there), and visits and pings are read per company (`IFieldVisitRepository.GetVisitsAsync` / `GetPingsAsync`, company query filters and row-level security keep them to the tenant's allowed companies). Without the flag the board is the active company's as before. `FieldPersonDto` gained `companyUuid` and `companyName` (always filled, from `ICompanyRepository.GetAllCompaniesAsync`). `GET api/v1/field/days/{employeeId}` now accepts a person of any company in `AllowedCompanyIds` (else `EmployeeNotFound`); for a company other than the active one the per-company actor decides (`ActionNotAllowed`). Web: `useFieldBoard(date, allCompanies)` (SWR key includes the flag); the Field team page shows the switch only when the session has more than one company.

### 12.28 Payroll Calculation Core & Disbursement [FR-28]
- **Primary Actor**: Payroll Officer / Finance / CFO
- **Traceability**: `FR-28.1` to `FR-28.7`
- **Commands**: `CreatePayrollRunCommand`, `ProcessPayrollRunCommand`, `ApprovePayrollRunCommand`, `LockPayrollRunCommand`, `CreateAdjustmentRunCommand`
- **Queries**: `ListPayrollRunsQuery`, `GetPayrollRunByIdQuery`, `DownloadPayslipPdfQuery`, `DownloadBulkPayslipsZipQuery`, `ExportBankDisbursementFileQuery`, `GetMyPayslipsQuery`
- **As built (2026-12-08), consolidated payroll (FR-28.8)**: no new table. `GetConsolidatedPayrollQuery(From, To)` (months as `yyyy-MM`; `GetConsolidatedPayrollQueryValidator`: format, not backwards, at most `ConsolidatedPayrollLimits.MaxMonths` = 24) covers `ITenantContext.AllowedCompanyIds`, not only the active company. By default it runs from April of the financial year containing the current month (India time) to that month (`ConsolidatedPayroll.Range`). `IConsolidatedPayrollReader` (`ConsolidatedPayrollReader`, no tracking, under the tenant filter) reads the companies, the runs in range that are not cancelled, and the payslips of Approved and Disbursed runs only, with the BASIC, REIMB, PF and ESI item sums. `ConsolidatedPayroll.Figures` adds the employer's PF (`StatutoryRules.EmployerPf` on `pf_wages`, or BASIC for older payslips) when the employee's PF line is above zero and the employer's ESI (`StatutoryRules.EmployerEsi` on `esi_wages`, or gross less REIMB) when the employee's ESI line is above zero; cost = gross + both. `ConsolidatedPayroll.Build` gives every month a cell per company (zero where there was no payroll), the count of runs not approved, an off-cycle flag, and totals per month, per company and overall. Messages in `ConsolidatedPayrollMessages`.
- **As built (2026-12-08), payroll approval chain (FR-28.3)**: tables `payroll_approval_levels` (company-scoped: `level` unique per company, `name`, `role_id` FK restrict to `roles`) and `payroll_run_approvals` (company-scoped, FK cascade to `payroll_runs`, FK to `users`: `round`, `action` 1 Approved / 2 SentBack, `level`, `level_name`, `role_id` at the time, `user_id`, `acted_at`, `comment`), both with same-tenant company FKs and tenant isolation; `payroll_runs.approval_round` (int, 0). `PayrollRun.SetPayslips`, `Cancel` and `SendBack` start a new round, so earlier signatures stop counting without loading them. `PayrollApprovalChain`: a signature counts in the current round while its level still has the same role; the next level is the first unsigned; a user signs when they hold its role and have not signed another level of the run. `ApprovePayrollRunCommand` with levels adds a signature and, unless it is the last, saves and notifies `NotificationRecipients.RoleHolders(role, payroll.approve, company)` (new: `INotificationRepository.GetUserIdsWithRoleAsync`); the last signature runs the existing approval. `SendBackPayrollRunCommand` (reason, at most 500) for a Calculated run by a holder of any level's role records the send-back, starts a new round and notifies `payroll.manage` holders. `GetPayrollRunApprovalsQuery` (`PayrollApprovalView`): steps Signed / Waiting / Later (for approved runs, as signed), waiting level, `canApprove`, `canSendBack`, `cannotApproveReason`, history newest first. `Get`/`SavePayrollApprovalLevelsQuery/Command` (active company; at most `PayrollApprovalLimits.MaxLevels` = 5; names unique, at most 50; roles must grant `payroll.approve`; levels changed in place). `DeleteRoleCommand` refuses a role a level uses (`RoleMessages.UsedByPayrollApproval`). Messages in `PayrollApprovalMessages`.
- **As built (2026-12-08), payslip ZIP (FR-28.4, in part)**: `GET /payroll/runs/{id}/payslips/zip` (`payroll.export`) answers `application/zip` for an Approved or Disbursed run. `IPayslipArchiveReader` (Persistence) reads the run with its company and the payslips with their lines; employees are looked up past the query filters so leavers stay in. `PayslipArchive` (Application, `Features/Payroll/Common`) writes one HTML page per payslip (A4 print CSS, values through `WebUtility.HtmlEncode`, logo only for an http(s) address) and `index.html` with totals, named from the employee code and name as a slug (`-2` for a repeat). `AmountInWords` writes rupees with crore, lakh and thousand. Other states answer the reason with `isSuccess: false`. The placeholder `GET runs/{id}/payslips/bulk` and its query were removed.
- **As built (2026-12-08), approval notices (FR-28.3)**: `IPayrollApprovalNotices` (Application, `Features/Payroll/Common`) is called after a run is calculated by `CreatePayrollRunCommandHandler` and `CreateOffCycleRunCommandHandler` (after the first save, so the link has the run's id) and `ProcessPayrollRunCommandHandler`. With levels it notifies `RoleHolders(first level's role, payroll.approve, company)` (`WaitingFormat`); without, `PermissionHolders(payroll.approve, company)` (`ReadyFormat`). Runs not calculated, without payslips or not saved yet notify nobody. `ApprovePayrollRunCommandHandler` uses its `LevelWaitingAsync` for the next level.
- **As built (2026-12-08), PDF payslips (FR-28.4)**: no new table and no library. `SimplePdf` (Application, `Common/Pdf`) writes PDF 1.4 by hand: A4 pages, the standard Helvetica and Helvetica-Bold fonts with WinAnsiEncoding (their widths are in the class, for right-aligning and `Fit`, which cuts with "..."), text, lines and gray fills, content streams compressed with `ZLibStream`, and a cross-reference table. Characters outside Windows-1252 become `?`. `PayslipPdf` (`Features/Payroll/Common`) lays out one payslip, breaking pages between lines. `GET /payroll/runs/{id}/payslips/{empId}/pdf` (`payroll.view`, `DownloadPayslipPdfQuery`) answers `application/pdf` for an Approved or Disbursed run; `GET /payroll/my-payslips/{payslipId}/pdf` (`payroll.self`, `DownloadMyPayslipPdfQuery`) only for the caller's linked employee and a released run, otherwise "payslip not found". `IPayslipArchiveReader.PayslipsAsync` takes an optional employee. `PayslipArchive.Build` adds `{stem}.pdf` beside each page.
- **As built (2026-12-11), payroll per branch (FR-28.1)**: `payroll_runs.branch_id` (int, null = company-wide; FK `fk_payroll_runs_branches_branch_id` restrict, index `ix_payroll_runs_branch_id`, plus `fk_payroll_runs_branch_id_same_tenant` `(tenant_id, branch_id)` and `fk_payroll_runs_branch_id_same_company` `(company_id, branch_id)` → `branches`, which gains `ak_branches_company_id_id UNIQUE (company_id, id)`; check `ck_payroll_runs_branch_regular_only` keeps off-cycle runs company-wide). The unique index `(company_id, period_month, period_year) WHERE run_type = 1` is replaced by `ix_payroll_runs_company_id_period_year_period_month` (unique, `WHERE run_type = 1 AND status <> 5 AND branch_id IS NULL`) and `ix_payroll_runs_company_id_period_year_period_month_branch_id` (unique, `WHERE run_type = 1 AND status <> 5 AND branch_id IS NOT NULL`); migration `AddPayrollRunBranch` (Down refuses while branch runs exist). That a month is not run both ways is checked by `PayrollRunScope.Conflict` in `CreatePayrollRunCommandHandler` and `ProcessPayrollRunCommandHandler` (reviving a cancelled run) under the existing payroll month advisory lock (`IPayrollPeriodCommand` / `IPayrollRunCommand`, one key per company and month), so concurrent creates cannot both pass. `CreatePayrollRunCommand` takes optional `branchId` (validator: > 0; handler: an active branch of the command's company, else field `BranchId` `ChooseActiveBranch`); month clashes use field `PeriodMonth` for a company-wide request and `BranchId` for a branch request, with `PayrollMessages.MonthRunForCompanyFormat`, `MonthRunByBranchesFormat`, `MonthRunForCompanyNotBranchFormat`, `BranchAlreadyRunFormat` (approved or paid company-wide runs keep the old texts). A cancelled run of the same scope is reused. `PayrollRunBuilder` reads `GetExportListAsync(branchId, companyId)` and keeps `PayrollRunScope.Members` (same company, and the run's branch when set). `PayrollRunDto` / `PayrollRunDetailDto` gained `branchId`, `branchName`. New `GET api/v1/payroll/runs/coverage?year=&month=` (`payroll.view`, `GetPayrollCoverageQuery`, validator month 1..12 and year 2000..2100) → `PayrollCoverageDto { year, month, mode: none|company|branches, companyRun: { runId, uuid, status }?, branches: [{ branchId, branchName, employeeCount, run? }], employeesWithoutBranch }` (`PayrollCoverage.Build`: active branches plus any branch with a live run; people employed in the month; cancelled runs left out). `IPayrollRepository.GetByPeriodAsync` became `GetRegularRunsForPeriodAsync` (list, with branch, read only) and `GetForStatutoryAsync` returns the month's non-cancelled regular runs; `StatutoryRules.BuildReport` / `IsFinal` take the list (rows once every run is approved or paid; `payrollRunId` is the first run still waiting). Off-cycle creation needs any approved or paid regular run in the month. `AnalyticsRepository` KPIs show the latest month's least advanced status and sum the month's regular runs for payroll cost. `PayrollApprovalView.MonthName` adds the branch (`RunOfBranchFormat`) to notices. Web: `features/payroll/coverage.ts` (`scopeChoices`, `branchesLeft`, `scopeLabel`) drives `run-payroll-modal.tsx` from `payrollService.coverage` (SWR key `payrollCoverage`); `createRun` sends `branchId`.

### 12.29 Statutory & Compliance Engine (PF, ESIC, PT, TDS, Gratuity, Bonus) [FR-29]
- **Primary Actor**: Finance / Compliance Officer
- **Traceability**: `FR-29.1` to `FR-29.7`
- **Commands (implemented 2026-12-03)**: `SetStatutoryIdsCommand` (PAN/UAN/ESIC on the employee), `SubmitMyTaxDeclarationCommand` (current or next tax year; locked once verified), `ReviewTaxDeclarationCommand` (verify, or send back with a comment)
- **Queries (implemented 2026-12-03)**: `GetStatutoryReportQuery` (per-employee PF/ESI/PT/TDS with employer shares and missing-number counts), `ExportStatutoryReturnQuery` (EPF ECR 2.0 text, ESIC monthly CSV, PT register CSV; refused until payroll is approved, and when a member lacks a UAN/ESIC number), `GetMyTaxDeclarationQuery`, `GetTaxDeclarationsListQuery`, `GetTdsStatementQuery` (April–March salary and TDS by month, with the declaration)
- **As built (2026-12-07), professional tax by state (FR-29.3)**: `branches.state` (nullable, a two-letter Indian state or union territory code, validated against `ProfessionalTax.States`; migration `AddBranchState`) is set on branch create/update and returned on `BranchDto`. `PayrollRunBuilder` adds a `PT` deduction line ("Professional tax") to each payslip when the employee's branch is in a state with slabs and the salary structure has no `PT` component of its own; the amount is `ProfessionalTax.Monthly(state, gender, gross - reimbursement, month)`: Maharashtra (men 0 up to 7,500, 175 up to 10,000, then 200; women 0 up to 25,000, then 200; 300 in February), Karnataka (200 from 25,000; 300 in February), Gujarat (200 from 12,000), West Bengal (110/130/150/200 above 10,000/15,000/25,000/40,000), Andhra Pradesh and Telangana (150 above 15,000, 200 above 20,000) and Tamil Nadu (the half-yearly slab on six months' wages, spread over six months). Other states deduct nothing. The line is recalculated with the run, so the PT return and compliance summary pick it up from the payslips as before.
- **As built (2026-12-07), TDS computation (FR-29.4)**: for an employee whose branch has an Indian state and whose salary structure has no `TDS` component, `PayrollRunBuilder` adds a `TDS` deduction line ("Income tax (TDS)") computed by `IncomeTax.Monthly`: the financial year's pay is projected as the wages, basic, HRA and PT of the year's earlier approved or disbursed payslips (`IPayrollRepository.GetEmployeePayslipsForPeriodAsync`) plus this month's for each month left (April 12 ... March 1); taxable income is that less 75,000 (new regime) or, under the old regime, less 50,000, PT paid, 80C (up to 1,50,000), 80D (up to 1,00,000), home-loan interest (up to 2,00,000), other deductions and the HRA exemption (least of HRA, rent less 10% of basic, 40% of basic). The year's tax uses FY 2025-26 slabs (new: 0/5/10/15/20/25/30% at 4/8/12/16/20/24 lakh; old: 0/5/20/30% at 2.5/5/10 lakh), the section 87A rebate (12 lakh new with marginal relief, 5 lakh old), surcharge (10/15/25%, 37% old above 5 crore) and 4% cess; this month deducts the year's tax less the TDS already deducted, over the months left. The regime and amounts come from the employee's declaration for the year (`ITaxDeclarationRepository`) unless it was rejected; with none, the new regime. The TDS statement and compliance summary read the line from the payslips as before. No new tables.
- **As built (2026-12-08), tax-declaration proofs (FR-29.5)**: `TaxDeclaration` owns its proofs: `AddProof` (old regime, a declared section, at most `TaxDeclarationLimits.MaxProofs` 20, not after closing), `RemoveProof` (pending only), `ReviewProof`, `CloseProofs` (declaration Verified and nothing pending) and `ReopenProofs`; `AllowedFor(section)` is the declared amount, or once closed the lesser of declared and verified. `PayrollRunBuilder` passes `AllowedFor` for each section to `IncomeTax.Declared`. `TaxProofHandlers` (`Features/Compliance`): `AddMyTaxProofCommand` (multipart `TaxProofForm`; current or next financial year; validator: `.pdf/.jpg/.jpeg/.png` up to 5 MB, amount above 0, description up to 200; `TaxProofRules.Sniff` takes the type from the bytes: PDF, PNG, JPEG), `DeleteMyTaxProofCommand`, `ReviewTaxProofCommand` (a reason to reject; refused for the reviewer's own declaration; a rejection notifies the employee, `NotificationTexts.TaxProofRejected`, link `/app/my/tax`), `SetTaxProofsClosedCommand`, `GetTaxProofFileQuery` and `GetMyTaxProofFileQuery` (both 403 `SensitiveDataRestricted` in support mode without `superadmin.tenant.sensitive`; someone else's proof reads as not found; file named `proof-{first 8 characters of its uuid}-{section}.{ext}`). `TaxDeclarationDto` gained `Proofs`, `Sections` (declared, verified, pending, allowed per section), `ProofsPending` and `ProofsClosedAt`. A removed proof's file stays in storage.
- **As built (2026-12-07), loss of pay (FR-22.5, FR-28.2)**: `leave_types.is_paid` (default true; migration `AddLeavePaidAndPayslipDays` sets it false for codes `LOP` and `LWP`, and new companies get Loss of Pay unpaid) and `payslips.paid_days` / `payslips.lop_days` (numeric(5,2), null on payslips calculated earlier). `CreateLeaveTypeCommand` takes `IsPaid` (default true) and `UpdateLeaveTypeCommand` an optional `IsPaid` (left out keeps it); `LeaveTypeDto.IsPaid` and `PayslipDto.PaidDays`/`LopDays` return them. `LossOfPay.Days` counts, within the days employed in the month, the working days (holidays and weekly days off excluded, a half-day leave 0.5) of approved leave whose type is unpaid, plus attendance marked `Absent` (1) or `HalfDay` (0.5) on working days no approved leave covers; days with no attendance record are not loss of pay. `LossOfPayReader` reads the month's approved leave (`ILeaveRequestRepository.GetCalendarListAsync`), absences (`IAttendanceRepository.GetAbsencesAsync`), and each branch's holidays and weekly days off (`WeeklyOffResolver`). `PayrollRunBuilder` pays `days employed − loss-of-pay days` (never below 0): `PayrollCalculator.Calculate` now takes decimal paid days, so basic and fixed components are prorated by it, and the payslip keeps both figures. Leave approved after a run is calculated counts once the run is calculated again. Statutory rows (`StatutoryRules.BuildRow`) use the payslip's paid days, rounded down, when it kept them.
- **As built (2026-12-07), leave accrual and carry forward (FR-21.1–21.3)**: `leave_types.accrual_method` (`LeaveAccrualMethod`: 1 yearly, the whole quota for the year; 2 monthly, a twelfth at the start of each month; default 1) and `leave_types.carry_forward_limit` (numeric(5,2), default 0 = none); `leave_balances.accrued_through_month` (default 12) and `leave_balances.carried_forward_days` (numeric(5,2), null until worked out); migration `AddLeaveAccrualAndCarryForward`. `Create/UpdateLeaveTypeCommand` take `AccrualMethod` and `CarryForwardLimit` (0–366; left out on update keeps them). `LeaveAccrual` holds the rules: months credited (all of a past year, none of a future one, up to the current month this year), the opening credit a new balance starts with (used by `ApplyLeaveCommandHandler` and the balance views instead of the full quota), the monthly top-up, and the carry forward (last year's unused days, or the whole year's quota when the employee had no balance, up to the limit). `LeaveAccrualProcessor.RunAsync(companyId, today)` tops up the company's monthly balances for months not yet credited and, for types with a limit, gives each employee hired before 1 January their carry forward once (`CarriedForwardDays` set, creating this year's balance if needed); running it again changes nothing. `LeaveAccrualHostedService` runs it two minutes after start-up and every six hours: it lists running tenants through `ITenantDirectory` (trial, active, past due), then for each tenant opens a scope, sets the tenant context to that tenant and its active companies only, and processes one company at a time (FR-21.2). HR can run it for the active company with `RunLeaveAccrualCommand`. `LeaveBalanceDto.CarriedForwardDays` shows what was carried. Setting a carry-forward limit on a type later in the year carries last year's unused days at the next run. Encashment is in the next note.
- **As built (2026-12-07), leave encashment (FR-21.1)**: table `leave_encashments` (§ leave tables) and the encashment settings on `leave_types` (`LeaveType.SetEncashmentPolicy`: off clears the limits). `Create/UpdateLeaveTypeCommand` take `IsEncashable`, `EncashMaxDaysPerYear` (0–365, above 0 when encashable) and `EncashMinBalance` (0–366); left out on update keeps them. `AskLeaveEncashmentCommand` (employees: `leaveTypeId`, whole or half `days`, `reason`) holds the days in this year's balance (IST year) and notifies `leave.manage` holders; `Approve`/`RejectLeaveEncashmentCommand` (`leave.manage`, not one's own; optional note) and `CancelLeaveEncashmentCommand` (the employee, while pending) decide it, notifying the employee. `GetLeaveEncashmentsQuery` lists the company's requests for HR and one's own for everyone else (status filter, at most 500, `waitingForMe`); `GetLeaveEncashmentOptionsQuery` lists the caller's encashable types with what can be asked now and the pay per day. Payroll: `PayrollRunBuilder` pays approved, unpaid encashments approved before the run's month ended as earning `LENC` (basic ÷ 26 × days, `PayrollAdjustments.EncashmentAmount`); approving the run marks them paid with the run and amount, cancelling it makes them payable again. Limits in `LeaveEncashmentLimits`, texts in `LeaveEncashmentMessages`. Migration `AddLeaveEncashment`.
- **As built (2026-12-07), off-cycle payroll runs (FR-28.6)**: `payroll_runs.run_type` (`PayrollRunType`: 1 regular, 2 off-cycle; default 1) and `payroll_runs.reason` (varchar(500)); the unique index on company, month and year is now filtered to regular runs (`run_type = 1`), so a month has one regular run and any number of off-cycle runs; migration `AddOffCyclePayrollRuns`. `CreateOffCycleRunCommand` (month, year, reason, lines of employee, name, earning or deduction, amount) is accepted only when the month's regular run is approved or paid; every employee must belong to the active company and no employee's net may go below zero. It makes one payslip per employee from the lines (codes `ADJUSTMENT` and `RECOVERY`) and leaves the run calculated. Approval of an off-cycle run settles nothing (no overtime, claims or instalments) and `ProcessPayrollRunCommand` refuses to recalculate it; it is paid and cancelled like any run. A regular run cannot be cancelled while the month has off-cycle runs that are not cancelled. `GetByPeriodAsync` and `GetForStatutoryAsync` read regular runs only, so the monthly statutory returns (ECR, ESI, PT) are unchanged; off-cycle payslips of approved runs count in the TDS projection, the TDS statement and the bonus report, which read payslips by period. No statutory deduction is worked out on off-cycle payslips. `PayrollRunDto` and `PayrollRunDetailDto` carry `RunType` and `Reason`, and `PayslipDto.IsOffCycle` marks its payslips.
- **As built (2026-12-07), gratuity and statutory bonus (FR-29.7)**: `GetGratuityReportQuery` (`asOf`, default today in IST) lists everyone of the active company in service on the date (`GratuityRules`): completed years and months from the hire date, counted years (a part year of more than six months counts), the monthly basic of the salary in force on the date, gratuity = basic x 15 / 26 x counted years capped at 20,00,000, and payable once five years are completed; the total provision, how many are payable and how many have no salary. `GetBonusReportQuery` (`financialYear`, `rate` 8.33 to 20) reads the year's payslips of approved or disbursed runs (`IPayrollRepository.GetCompanyPayslipsForPeriodAsync`); a month counts when the basic paid is at most 21,000, its bonus wages are that basic up to 7,000, and the bonus is the rate of the year's bonus wages (`BonusRules`), with totals, how many were paid with no month counting and how many months had payroll. Both are reports (`compliance.view`); nothing is stored and no payment is made.
- **Form 16 / Form 130**: a working copy only (see the FR-29.6 notes); the certificate itself comes from TRACES.

### 12.30 Asset Management & Allocation Lifecycle [FR-30]
- **Primary Actor**: HR Admin / Employee
- **Traceability**: `FR-30.1` to `FR-30.4`
- **Commands**: `RegisterAssetCommand`, `UpdateAssetCommand`, `AssignAssetCommand`, `ReturnAssetCommand`, `LogAssetMaintenanceCommand`, `RetireAssetCommand`
- **Queries**: `ListAssetsQuery`, `GetAssetByIdQuery`, `GetMyAssignedAssetsQuery`
- **As built (2026-12-03)**: `CreateAssetCommand`, `UpdateAssetCommand`, `AssignAssetCommand`, `ReturnAssetCommand` (optionally straight to repair), `ChangeAssetStatusCommand` (repair, repaired, retire); `GetAssetsQuery` (with counts by status), `GetAssetQuery` (with hand-over history), `GetAssetCategoriesQuery`, `GetMyAssetsQuery`. Maintenance is a status, not a log; there is no employee acknowledgement and no exit check yet. See `assets` and `asset_assignments` in §11.11.
- **As built (2026-12-07), asset maintenance log (FR-30.1)**: table `asset_repairs` (§11.11). `ChangeAssetStatusCommand` and the `AssetStatusChange` enum are replaced by `SendAssetToRepairCommand` (`sentDate`, `issue`, optional `vendor`), `CompleteAssetRepairCommand` (`returnedDate`, optional `vendor`, `cost` 0 to 10,00,00,000, `notes`) and `RetireAssetCommand`; `Asset.SendToRepair`, `BackFromRepair` and `Retire` keep the repair record in step with the status, and `TakeBack` with `needsRepair` opens one. `AssetDetailDto` now carries `repairs` (newest first) and `repairCost`. `GetAssetRepairsQuery` is the company's repair log (open only, or sent in a year; open first, then newest; at most 500) with how many are open and what the listed ones cost. Limits in `AssetRepairLimits`. Maintenance is now a log as well as a status.

### 12.31 Task Management & Operational SLAs [FR-31]
- **Primary Actor**: Manager / Employee
- **Traceability**: `FR-31.1`, `FR-31.2`
- **Commands**: `CreateTaskCommand`, `UpdateTaskStatusCommand`, `AssignTaskCommand`, `DeleteTaskCommand`
- **Queries**: `ListMyTasksQuery`, `ListTeamTasksQuery`, `GetTaskByIdQuery`
- **As built (2026-12-03)**: `CreateTaskCommand`, `UpdateTaskCommand` (edit and reassign), `MoveTaskCommand` (start, pause, submit, complete, send back with a required comment, reopen, cancel), `AddTaskCommentCommand`; `GetTeamTasksQuery` (with open, in-review and overdue counts), `GetMyTasksQuery` (assigned to me / given by me), `GetTaskQuery` (with comments and activity). Every task carries the actions the caller may take (`TaskActor`). Tasks are cancelled, not deleted. See `task_items` and `task_comments` in §11.11.

### 12.32 Performance Management (OKRs, KPIs & 360° Reviews) [FR-32]
- **Primary Actor**: Manager / Employee / HR Admin
- **Traceability**: `FR-32.1` to `FR-32.3`
- **Commands**: `CreateReviewCycleCommand`, `SetEmployeeGoalsCommand`, `SubmitSelfReviewCommand`, `SubmitManagerReviewCommand`, `FinalizeAppraisalCommand`
- **Queries**: `ListReviewCyclesQuery`, `GetMyPerformanceReviewsQuery`, `GetTeamReviewListQuery`
- **As built (2026-12-03)**: `CreateCycleCommand`, `UpdateCycleCommand`, `AddParticipantsCommand` (everyone or chosen employees), `CloseCycleCommand`; `RateAppraisalCommand` (self review, manager review, sign-off), `MoveAppraisalCommand` (skip self review, return to manager), `ChangeReviewerCommand`, `RemoveAppraisalCommand`; `CreateGoalCommand`, `UpdateGoalCommand`, `UpdateGoalProgressCommand`, `CancelGoalCommand`; `GetCyclesQuery` and `GetCycleQuery` (with counts by step), `GetAppraisalsQuery`, `GetMyAppraisalsQuery`, `GetAppraisalQuery`, `GetGoalsQuery`, `GetMyGoalsQuery`. Every review and goal carries the actions the caller may take (`PerformanceActor`); review outcomes are hidden from the employee until final. See `performance_cycles`, `appraisals` and `goals` in §11.11.

#### Training (no FR section; ships with Performance)
- **Primary Actor**: HR Admin / Manager / Employee
- **Gate**: `[RequiresModule(PERFORMANCE)]`; there is no `TRAINING` module code, so training comes with the plans that have Performance.
- **As built (2026-12-04)**: programs — `CreateTrainingProgramCommand` (a draft), `UpdateTrainingProgramCommand` (draft or open; seats never below the people enrolled), `MoveTrainingProgramCommand` (publish a draft; complete once it has started, which marks everyone still enrolled as completed; cancel a draft or open program with a reason); enrolments — `NominateForTrainingCommand` (HR: chosen employees and/or a whole department; a manager: their own reports only; people who left and people already enrolled are skipped; seats are checked), `EnrolInTrainingCommand` (self sign-up while open, before the first day, when the program allows it), `WithdrawFromTrainingCommand` (HR any time while open; the employee or their manager before the first day), `RecordTrainingOutcomeCommand` (HR: completed with an optional 0–100 score, or not completed, which clears the score and feedback), `GiveTrainingFeedbackCommand` (the employee rates a completed program 1–5 once, with an optional comment); queries `GetTrainingProgramsQuery` (status, category, `upcomingOnly`, search; counts not started, running today, drafts, held this year), `GetTrainingProgramQuery`, `GetTrainingNomineesQuery` (whom the caller may nominate), `GetMyTrainingQuery` (own records and programs open for sign-up), `GetEmployeeTrainingQuery`. Permissions: `training.manage` sees and does everything, including drafts and every seat; `training.view` (held by every Employee) lists and opens announced programs and sees only their own seat; managers nominate and withdraw their reports and see only their reports' seats; comments on feedback are shown only to HR and the author. Every program and enrolment carries the actions the caller may take (`TrainingActor`). See §11.14.

### 12.33 Helpdesk & Employee Ticketing [FR-33]
- **Primary Actor**: Employee / Support Agent
- **Traceability**: `FR-33.1` to `FR-33.4`
- **Commands**: `CreateTicketCommand`, `AssignTicketCommand`, `ResolveTicketCommand`, `CloseTicketCommand`, `AddTicketCommentCommand`
- **Queries**: `ListMyTicketsQuery`, `ListHelpdeskTicketsQuery`, `GetTicketByIdQuery`
- **As built (2026-12-03)**: `CreateTicketCommand`, `TriageTicketCommand` (category and priority), `AssignTicketCommand` (assign, or take with no agent), `MoveTicketCommand` (start, resolve with the resolution, reopen with a reason, close or withdraw), `AddTicketCommentCommand` (reply or internal note); `GetTicketQueueQuery` (with unassigned, open and with-me counts), `GetMyTicketsQuery` (raised by me / assigned to me), `GetTicketQuery` (with the thread). Flow: Open → Assigned → In progress → Resolved → Closed; a resolved ticket goes back to its agent when reopened. `helpdesk.manage` works the whole queue; an employee given a ticket handles that ticket only; nobody handles their own ticket. Every ticket carries the actions the caller may take (`HelpdeskActor`). The thread holds replies, internal notes and activity lines. See `helpdesk_tickets` and `helpdesk_ticket_comments` in §11.12.

### 12.34 Documents Hub & Compliance Expiry Engine [FR-34]
- **Primary Actor**: HR Admin / Employee
- **Traceability**: `FR-34.1` to `FR-34.4`
- **Gate**: `[RequiresModule(DOCUMENTS)]` (every plan).
- **As built (2026-12-04)**: `UploadDocumentCommand` (multipart: an employee's document, or a company document with `employeeId` empty; HR's uploads are verified at once, an employee's own upload waits for HR as Submitted), `UpdateDocumentCommand` (details; an employee's change goes back to Submitted), `ReplaceDocumentFileCommand` (new file; the old one is kept), `ReviewDocumentCommand` (verify, or reject a Submitted document with a reason; HR cannot check their own), `DeleteDocumentCommand` (soft delete; the file is kept). Queries: `GetDocumentsQuery` (paged; `employeeId`, `companyOnly`, `category`, `status`, `expiry` 1 = within 30 days / 2 = expired, `searchTerm`; counts to verify, expiring, expired and total for `documents.manage`), `GetDocumentQuery`, `GetDocumentFileQuery` (streams the file through the API after the access check; refused in support mode without sensitive-data access), `GetEmployeeDocumentsQuery`, `GetMyDocumentsQuery`. Who sees what (`DocumentActor`): `documents.manage` sees everything; an employee sees their own documents and the company documents marked as shared (`documents.view`, held by every role); managers do not see their reports' documents. The employee edits, replaces or deletes their own until it is verified. Old rows were mapped to category Other and status Verified by the `AddDocumentsHub` migration.

### 12.35 Policies & Versioned Digital Acknowledgments [FR-35]
- **Primary Actor**: HR Admin / Employee
- **Traceability**: `FR-35.1` to `FR-35.3`
- **Commands**: `CreatePolicyCommand`, `PublishPolicyVersionCommand`, `AcknowledgePolicyCommand`
- **Queries**: `ListPublishedPoliciesQuery`, `GetPolicyByIdQuery`, `GetPolicyComplianceReportQuery`
- **Gate**: `[RequiresModule(POLICIES)]`; `policies.view` to read, `policies.manage` to write.
- **As built (2026-12-04)**: `CreatePolicyCommand` (title, category, summary, whether acknowledgment is asked, first draft text), `UpdatePolicyCommand` (details), `SavePolicyDraftCommand` (draft text, change note, effective date), `StartPolicyVersionCommand` (a new draft copied from the version in force; only when published with no draft), `SetPolicyDraftFileCommand` (attach or remove the draft's PDF or Word file), `MovePolicyCommand` (publish the draft, archive, restore, discard a draft of a published policy), `DeletePolicyCommand` (never-published drafts only), `AcknowledgePolicyCommand` (the caller's linked employee confirms the version in force; refused when a newer one is published or already acknowledged). Queries: `GetPoliciesQuery` (paged; status, category, search, `toAcknowledge`, with counts; without `policies.manage` only published policies), `GetPolicyQuery` (with the version in force, the draft for HR, published history, the caller's acknowledgment and the allowed actions), `GetPolicyVersionQuery`, `GetPolicyFileQuery` (streamed; a draft's file for HR only), `GetPolicyAcknowledgmentsQuery` (HR: current employees with acknowledged or pending for the version in force, by department and search). Rules live in `Policy`, `PolicyVersion` and `PolicyAcknowledgment`; who may do what in `PolicyActor`. Migration `AddPolicyVersions` imports each old policy as published version 1, category Other, with its acknowledgments linked to it; its Down keeps only the version in force.

### 12.36 Workora AI Assistant & Dynamic Reports Engine [FR-36]
- **Primary Actor**: All Users / HR Admin
- **Traceability**: `FR-36.1` to `FR-36.5`
- **Commands**: `AskAssistantCommand` (question and earlier messages); **Queries**: `GetAssistantOptionsQuery`
- **Queries**: `ExecuteDynamicReportQuery`, `ExportReportToExcelQuery`, `GetHeadcountReportQuery`, `GetAttritionReportQuery`, `GetPayrollCostSummaryQuery`
- **Invariants**: AI retrieval strictly respects tenant-scoping and permission policies (`FR-36.4`).
- **As built (2026-12-04), reports**: `GetReportOptionsQuery`, `GetHeadcountReportQuery`, `GetAttritionReportQuery` (`year`), `GetLeaveReportQuery` (`year`), `GetAttendanceReportQuery` (`year`, `month`), `GetPayrollReportQuery` (`months`), each with `allCompanies`, and `ExportReportQuery` (the same report as an Excel file, written by `XlsxWriter` with no third-party library; text is written as inline strings, never formulas). Who sees what is `ReportActor` and `ReportScopeResolver`: with `employees.update` or `payroll.view` the active company, or with `allCompanies` every company the caller may use (only when they have more than one); otherwise (a manager) their direct reports in the active company. Payroll cost needs `payroll.view`, is never shown for a team, and is refused in support mode without sensitive-data access; leavers' reasons are hidden there. The figures are worked out by `ReportCalculator` (pure) from rows `IReportRepository` reads: someone is in the headcount at the end of a day when they joined on or before it and have not left by it; a leaver's exit date is their termination date, or the day their record last changed. Attrition is leavers over the average of opening and closing headcount; leave allocated counts stored balances, else the active type's annual quota, for people in place; the attendance rate is days attended (a half day counts half) over days to be worked; only approved or disbursed payroll counts. The old report handlers (which fell back to company 1) and the stub custom export were removed. For the dynamic report builder see the next note.
- **As built (2026-12-07), report builder (FR-36.3)**: a fixed catalog of data sets and columns (`ReportBuilderCatalog`), never free-form queries: `employees` (no period), `leave`, `attendance`, `overtime` and `payslips`, each column a `ReportColumn` (key, label, `ReportColumnType` text/number/date). `payslips` and overtime's `paidAmount` need payroll for the whole company (`payroll.view`, no team scope, and sensitive-data access in support mode); others are refused with `ReportBuilderMessages.PayrollNotAllowed`. `IReportRepository` reads the rows (`GetEmployeeRowsAsync`, `GetLeaveRowsAsync`, `GetAttendanceRowsAsync`, `GetOvertimeRowsAsync`, `GetPayslipRowsAsync`; payslips only from approved or disbursed runs) for the same scope as the standard reports (`ReportScopeResolver`: the active company, every allowed company with `allCompanies`, or a manager's direct reports). `ReportBuilderEngine` (pure) checks the definition (`Problems`: known data set and columns, a period of at most `MaxDays` 366 days where the data set has dates, up to 10 filters with operators `is`, `isNot`, `contains` (text), `gt`, `lt` (numbers and dates), group and sort columns) as field errors, then filters, groups (rows and the total of each number column per group, blanks as "(blank)") and sorts (blanks last). The screen shows the first `PreviewRows` (200); more than `MaxRows` (50,000) is refused. The Excel file (`XlsxWriter`) has a Summary sheet (report, data, scope, period, filters, grouping, rows, generated) and a Data sheet. Saved reports are table `saved_reports` (company-scoped, same-tenant FK `fk_saved_reports_company_id_same_tenant`; `owner_user_id` FK restrict to users, `name` (100), `dataset` (30), `definition` jsonb, `is_shared`; indexes `(company_id, owner_user_id)`, `(company_id, is_shared)`; migration `AddSavedReports`): a person sees their own and those shared in the company, names are unique per owner (case ignored), and only the owner may change or delete one (`NotYours`).
- **As built (2026-12-04), AI assistant**: `GetAssistantOptionsQuery` and `AskAssistantCommand` (`AssistantHandlers`). Eight topics (`AssistantTopic`): leave balance, attendance today, attendance this month, latest payslip, published policies (with a search), my documents, my open tasks and the next holidays. Each topic is an `AssistantToolInfo` naming the module and the permission of the matching API call; `AssistantTools` checks the tenant's plan (as `RequiresModule` does) and the permission (as the controller's policy does), then sends the same query the API sends (`GetMyLeaveBalancesQuery`, `GetMyAttendanceQuery`, `GetMyAttendanceSummaryQuery`, `GetMyPayslipsQuery`, `GetPoliciesQuery` with published only, `GetMyDocumentsQuery`, `GetMyTasksQuery`, `GetHolidaysQuery`), so the handlers' own tenant, company and employee checks apply too (`FR-36.4`). `AssistantAnswers` (pure) turns the result into a reply and figures. Built-in matching (`AssistantIntentMatcher`, pure, words in `AssistantKeywords`) always works and sends nothing anywhere. When `Ai:Anthropic:ApiKey` is set, `ClaudeAssistantModel` (Infrastructure, official `Anthropic` SDK, Messages API with tool use, server-side refusal fallback) offers Claude only the caller's topics as tools and runs each tool call through `AssistantTools` as the caller, up to five rounds; Claude sees the question, the earlier messages and what those lookups return, nothing else, so only the caller's tenant data leaves Workora (`FR-36.6`). A refusal, an empty answer, an error or too many rounds falls back to built-in matching. Settings: `Ai:Anthropic` `ApiKey` (empty = off), `Model` (`claude-opus-5-5`), `MaxTokens` (8000), `Effort` (`low`), `BaseUrl`, `TimeoutSeconds` (60). The old stub, which returned made-up balances and policy text, was removed.

### 12.37 Notifications & Communication Engine [FR-37]
- **Primary Actor**: System / All Users
- **Traceability**: `FR-37.1` to `FR-37.3`
- **Commands**: `MarkNotificationReadCommand`, `MarkAllNotificationsReadCommand`
- **Queries**: `GetNotificationsQuery`, `GetUnreadNotificationCountQuery`
- **As built (2026-12-04)**: in-app notifications only. `INotifier` (`Notifier`) is called by a module's handler before its own `SaveChanges`, so a notification is stored only with the action it tells about and a refused action tells nobody; recipients are resolved from `NotificationRecipients` (employees' sign-ins through `users.employee_id` or `employees.user_id`; users whose roles grant a permission in the company, where a user with no `user_company_access` rows counts for every company; or, for approvals, the employee's manager when the manager holds the permission, otherwise every holder). The person acting is never notified of their own action, and a failure finding recipients is logged and never fails the action. Text comes from `NotificationTexts` (words in `NotificationMessages`, links and lengths in `NotificationLimits`; over-long text is cut). Sent on: leave applied (to the approvers, `leave.approve`), approved by the manager (to the employee, and to the approvers when HR approval follows), approved or rejected with the reason (to the employee); payroll run paid (`DisbursePayrollRunCommand`, to each employee in it); expense claim approved by the manager, approved by finance, rejected with the reason (to the claimant); task given or reassigned (to the assignee); helpdesk ticket assigned (to the agent) and resolved (to the raiser); document verified or sent back with the reason (to the employee). `NotificationHandlers`: a page (at most 50, newest first) with the unread count, the unread count, mark one read (another user's notification is not found; the first read time is kept), mark all read; every user sees only their own, whatever their role. The old handlers, AutoMapper profile and the mark-read that did not check the owner were removed. Email: see the email note. Not built: push and SMS (`FR-37.2`) and platform broadcasts (`FR-37.5`); reminders: see the next note.
- **As built (2026-12-07), reminders (FR-37.1)**: table `sent_reminders` (company-scoped, same-tenant FK `fk_sent_reminders_company_id_same_tenant`, row-level security; `kind` (`ReminderKind`: 1 missed punch, subject the employee; 2 document expiry, subject the document; 3 HR's document summary, subject 0), `subject_id`, `key` varchar(40) (the day `yyyy-MM-dd`, or `month|week|expired:yyyy-MM-dd` with the expiry date), `sent_at`; unique `(company_id, kind, key, subject_id)`; migration `AddSentReminders`; not written to the audit trail). `ReminderRules` (pure, India days): `DueNow` from `ReminderLimits.SendFromHour` 9; `Missed` (a check-in without check-out counts; no record counts when not on leave, not a day off and the company recorded attendance that day; an open correction excuses both); `Stage` (30 days ahead to 8: Month, 7 to 0: Week, 1 to 30 days ago: Expired); `CoveringKeys` (a later stage's key stands for the earlier ones). `ReminderSender.SendDueAsync(companyId, now)` reads through `IReminderRepository` (employees employed yesterday, yesterday's attendance, leave approved or pending, open corrections, documents not rejected expiring from 30 days ago to 30 days ahead whose employee has not left) and `ILossOfPayReader.DaysOffAsync`; it notifies the employee (`NotificationTexts.MissedCheckOut`, `NoAttendance`, `DocumentExpiry`) and, when any document reached a new stage, the `documents.manage` holders once a day (`DocumentsSummary`, link `/app/documents?expiry=1`), adding a `SentReminder` for each; notifications and rows are saved together. `NotificationRecipients.IncludeActor` keeps the person running it among the recipients. Company settings `notifications.missedPunchReminders` and `notifications.documentExpiryReminders` (switches, on by default, group Notifications) turn each part off. `ReminderHostedService` runs every running tenant's companies hourly (3 minutes after start-up), sending only from 9:00 India time; `Reminders:Enabled` false turns the job off (for example on all but one instance). `RunRemindersCommand` sends the active company's due reminders at once.
- **As built (2026-12-08), email (FR-37.2 email, FR-37.4)**: table `outbound_emails` (`OutboundEmail`, `TenantOptionalEntity`: `company_id` nullable for platform mail such as password resets; `kind` (`EmailKind`: 1 password reset, 2 welcome, 3 offer letter, 4 notification, 5 test), `to_address`, `to_name`, `from_name`, `reply_to`, `subject`, `html_body`, `text_body`, `status` (`EmailStatus`: 1 pending, 2 sent, 3 failed), `attempts`, `queued_at`, `next_attempt_at`, `sent_at`, `last_error`; indexes `(status, next_attempt_at)` and `(company_id, queued_at)`; same-tenant FK to companies; row-level security whose `WITH CHECK` also lets a row without tenant be written; not audited (`AuditRules.SkippedRecords`)) and `email_templates` (`EmailTemplate`, company-scoped: `kind`, `subject`, `body`, `updated_at`; unique `(company_id, kind)`; same-tenant FK; `AddTenantIsolation`); migration `AddEmailOutbox`. `EmailTemplateCatalog` holds every kind's Workora wording, placeholders with sample values, whether a company may change it (notification, offer letter) and whether it must keep `{{link}}` (offer letter, password reset); `Fill`, `Subject` (one line) and `Body` (the text plus HTML with every value escaped, links made clickable and line breaks kept). `IEmailOutbox` (`EmailOutbox`) works out the sender (settings `email.fromName` and `email.replyTo`, else the company's name and email, else `Workora`), renders the company's wording or Workora's and adds an `OutboundEmail` without saving, so an email is queued only with the action that causes it; `QueuedEmailService` (`IEmailService`) queues and saves password-reset, welcome and offer emails. `Notifier` also queues an email per recipient with an address (`INotificationRepository.GetContactsAsync`) when the company setting `notifications.email` (switch, on by default) is on, linking to `IAppLinkBuilder.App(actionUrl)`. `IEmailDispatcher.SendDueAsync` sends due emails (`EmailLimits.BatchSize` 50 a run) through `IEmailTransport`, saving after each: sent clears both bodies; a failure keeps them, records the error (500 characters) and waits 1, 5, 15 or 60 minutes, failing after 5 tries; then it deletes emails older than 90 days. `EmailOutboxHostedService` runs it in system scope every `Email:SendIntervalSeconds` (30; 10 seconds after start-up); `Email:Outbox:Enabled` false turns it off. Section `Email` (`EmailDeliverySettings`): `Delivery` `Log` (default: not delivered, only logged without text), `Smtp` (`Smtp:Host`, `Port` 587, `UserName`, `Password`, `EnableSsl`, `TimeoutSeconds`) or `Pickup` (`PickupDirectory`, .eml files for testing); `FromAddress`. `SmtpEmailTransport` sends the text with an HTML alternative and an `X-Workora-Kind` header. No email text or link is logged. The old `SmtpEmailService`, which wrote the reset link to the log, is removed.
- **As built (2026-12-09), text messages (FR-37.2 SMS)**: table `outbound_sms` (`OutboundSms`, `TenantOptionalEntity` stamped with the company's tenant by `SmsOutbox` so texts queued in system scope still belong to it: `company_id`, `kind` (`SmsKind`: 1 notification, 2 test), `to_number` (international form), `to_name`, `title` (the notification's title, for the log), `body` (at most 306 characters, emptied once sent), `status` (`SmsStatus`: 1 pending, 2 sent, 3 failed), `attempts`, `queued_at`, `next_attempt_at`, `sent_at`, `last_error`; indexes `(status, next_attempt_at)` and `(company_id, queued_at)`; same-tenant FK to companies; `AddTenantIsolation`; not audited); migration `AddOutboundSms`. `NotificationContent` has `Text`; `NotificationTexts` marks the decisions on an employee's own requests, `SalaryRevised` and `PayslipReady` with it. `Notifier` then also queues a text per recipient (`INotificationRepository.GetMobilesAsync`: the phone on the active employee record in that company of each active user), once per number, when the company setting `notifications.sms` (switch, default off) is on. `SmsText.Number` puts a number in international form (+ and 8 to 15 digits; a 10-digit or 0-prefixed local number gets +91, `SmsLimits.DefaultCountryCode`) or refuses it; `SmsText.Compose` writes "Company: Title. Message" cut to two parts. `SmsDispatcher` (run by `SmsOutboxHostedService` every `Sms:SendIntervalSeconds`, default 30; off with `Sms:Outbox:Enabled=false`) sends due texts in batches of 50, retries after 1, 5, 15 and 60 minutes, gives up after five tries and deletes sent and failed texts after 90 days; logs show only the last four digits. `Sms:Delivery` picks the transport: `Http` posts `{"to","from","text","reference"}` as JSON to `Sms:Http:Url` (HTTPS, or a loopback address) with `Sms:Http:ApiKey` as a bearer token and `Sms:Http:From` as sender, any 2xx counting as sent, so a provider is reached directly or through a small relay; `Folder` writes one file per text to `Sms:FolderDirectory` (testing); otherwise `Log`. `TextMessagesController` (`api/v1/text-messages`, Notifications module, `settings.manage`): `GET status`, `POST test` (`{to}`), `GET` (status, search on number, name or title, paging up to 100) and `POST {id}/retry`. Web: Settings, Text messages (`features/text-messages`).
- **As built (2026-12-09), push notifications (FR-37.2 push)**: table `push_subscriptions` (`PushSubscription`, `TenantOptionalEntity`: `user_id` (FK to users, cascade), `endpoint`, `p256dh`, `auth`, `label`, `subscribed_at`; unique `(user_id, endpoint)`, index `endpoint`; row-level security like `outbound_emails` (a row without tenant may be written); not audited); migration `AddPushSubscriptions`. `NotificationsController` `push/*` (any signed-in person, Notifications module): `GET config` (`Available` when VAPID keys are set, `CompanyEnabled` from setting `notifications.push`, default on, and the public key), `GET devices`, `POST devices` (subscribe: endpoint, p256dh, auth, label; the endpoint must pass `IPushSender.AcceptsEndpoint`; rows of other people with the same endpoint are deleted, so a browser belongs to the last person; at most 10 per person; re-subscribing renews keys), `DELETE devices/{id}`, `POST unsubscribe` (`{endpoint}`) and `POST test`. `Notifier` queues one `PushJob` per notification for all devices of its recipients (`PushPayload`: title ≤ 120, body ≤ 400, a relative `url`, a `tag`) when push is set up and the company has not turned it off. `IPushQueue` (`PushQueue`) is an in-memory bounded channel (2000, oldest dropped), so push is best effort; `PushHostedService` sends each job with `WebPushSender` and deletes devices the push service answers 404/410 for (system scope). `WebPushSender` posts with `Content-Encoding: aes128gcm`, `TTL: 86400`, `Urgency: normal` and `Authorization: vapid t=<ES256 JWT for the endpoint's origin, 12 h>, k=<public key>`; `WebPushCrypto` does the encryption (a new server key and salt per message, record size 4096), the token, key checks and key generation. Settings `Push`: `PublicKey`, `PrivateKey` (generate with `dotnet run --project backend/src/Workora.API -- --generate-push-keys` from the repository, or `dotnet Workora.API.dll --generate-push-keys` in a folder with the built API; it prints `Push__PublicKey=` and `Push__PrivateKey=` lines and stops; one pair per installation, kept, since new keys make every device turn push on again; the private key belongs in an environment variable, not a committed file), `Subject` (mailto:/https:), `AllowedHosts` (the browsers' push services: fcm.googleapis.com, *.push.services.mozilla.com hosts, *.notify.windows.com, web.push.apple.com, *.push.apple.com; HTTPS on the default port only, so a subscription cannot make the server call another address), `AllowLoopback` (testing only) and `TimeoutSeconds`. Web: `public/push-sw.js` (shows each message, opens its `url` on click; excluded from the session middleware), `features/push` (`PushCard` on the Notifications page) and `signOut` in the shared axios module, which unsubscribes the browser first.
- **As built (2026-12-09), attendance devices (FR-17.2, FR-17.3, FR-17.7)**: tables `attendance_devices` (`AttendanceDevice`, `TenantAuditableEntity`, company-scoped: `name` unique per company, `serial_number`, `branch_id`, `key_prefix` (unique across tenants), `key_hash` (SHA-256 hex, masked in the audit trail), `key_issued_at`, `last_seen_at`, `last_punch_at`) and `attendance_punches` (`AttendancePunch`, `TenantEntity`, company-scoped, not audited: `device_id`, `employee_id`, `employee_code`, `punched_at` (UTC, whole seconds; unique with company and code), `received_at`, `source` Device/Upload, `outcome` Applied/UnknownEmployee/NotEmployed/OutOfRange, `attendance_date`); both with a same-tenant key to `companies` and row-level security; `attendance_records` gains `late_minutes` and `early_exit_minutes`; migration `AddAttendanceDevices`. Keys are `wkd_<8-character lookup part>_<32 random bytes, base64url>`; `DeviceKeys` issues them and compares hashes in constant time. `DeviceController` (`api/v1/device`, anonymous, key in the `X-Device-Key` header, the anonymous rate limit applies): `GET hello` and `POST punches` (`{punches: [{employeeCode, punchedAt}]}`, at most 1,000). `DeviceGate` finds the device by the lookup part in system scope, checks the hash, that the device is on and that the organization may sign in, is not read-only, has the Attendance module and the company is active, then scopes the request to that tenant and company only. `PunchProcessor` keeps each new punch, matches codes within the company, puts each punch on the branch's local day (before shift end + 4 h after a night shift that started the day before it belongs to that day) and rebuilds the day from all its counted punches with `ApplyCorrection`, `ApplyDayThresholds` and `ShiftTiming` (late and early-exit minutes on the branch clock; check-in, check-out and correction approval use it too). `AttendanceDevicesController` (`api/v1/attendance-devices`, `attendance.manage`): list, register (returns the key once), update, `rotate-key`, `deactivate`, `activate`, `GET punches` (device, result, day, paged) and `POST punches/upload`; `POST attendance/device-punches` now goes through the same processor for the active company. Web: `features/attendance-devices` (devices, key dialog, punch log, file upload read in the browser and sent 1,000 at a time) on `/app/attendance/devices`, and late and early-exit minutes in the daily register.
- **As built (2026-12-09), location and selfie check-in (FR-17.1)**: `attendance_records` gains, for each of check-in and check-out, `*_method` (`PunchMethod`: Web 1, Device 2, Manual 3, Correction 4, Import 5), `*_latitude` numeric(10,8), `*_longitude` numeric(11,8), `*_accuracy_meters`, `*_distance_meters`, `*_selfie_key` varchar(500) and `*_selfie_type` varchar(50) (migration `AddPunchCapture`); `branches` gains `latitude`, `longitude` and `geofence_radius_meters` (`Branch.SetGeofence`; a radius needs a place). Company settings `attendance.recordLocation` and `attendance.selfie` (switches, default 0). `IPunchCaptureService` (`Features/Attendance/Common/PunchCaptureService.cs`) runs last in the check-in and check-out handlers: it checks the location (needed when on, at most 1000 m accuracy, haversine distance to the branch, refused beyond the radius plus at most 100 m of accuracy) and stores the selfie (type sniffed from the bytes, storage module `attendance-selfies`). `AttendanceRecord.CaptureCheckIn/Out` keep it; `ApplyCorrection(..., method)` replaces the capture only of a time that changes (devices pass Device, approved corrections Correction, HR marking Manual; HR imports record Import). Endpoints: `POST /api/v1/attendance/check-in` and `check-out` take `{ remarks, latitude, longitude, accuracy }`; `POST .../check-in/form` and `check-out/form` take the same as multipart with `selfie`; `GET /api/v1/attendance/check-in-options`; `GET /api/v1/attendance/records/{id}/selfie/{in|out}`. `PunchPrivacy` blanks places and selfie flags in the daily register and an employee's history unless the caller has `attendance.manage` or `attendance.approve`; the selfie endpoint also lets the employee open their own, and refuses support mode without the sensitive-data permission. Selfie keys are never returned. Web: `features/attendance/punch.ts`, `components/punch-details.tsx`, `features/my/components/selfie-camera.tsx`, the Today card and the branch form (Check-in place).
- **As built (2026-12-11), QR punch (FR-17.6)**: table `qr_points` (`QrPoint`, `TenantAuditableEntity`, company-scoped: `name` 2-100 characters, unique per company among non-deleted rows; optional `branch_id`; `key_prefix` (unique across tenants), `key_hash` (SHA-256 hex, masked in the audit trail), `key_issued_at`, `key_version`; unique `uuid`), with `ak_qr_points_tenant_id_id`, same-tenant keys to `companies` and `branches`, and row-level security; `attendance_records` gains `check_in_qr_point_id` and `check_out_qr_point_id` (restrict, same-tenant keys to `qr_points`); `PunchMethod.Qr = 6`; migration `AddQrPoints`. Display keys are `wkq_<8-character lookup part>_<32 random bytes, base64url>`, issued by `QrPointKeys` on the shared `PrefixedKeys` (`DeviceKeys` uses it too). Codes (`QrCodes`, pure) are `<point uuid, 16 bytes big-endian, base64url (22)>.<window>.<mac>`, window = Unix seconds / 30, mac = the first 16 bytes of HMAC-SHA256 over `"{uuid}.{window}"` (uuid lowercase `D` form) with the point's code key, base64url; a code is taken in its window and one window back (`QrPointLimits.AcceptedPastWindows`), never from a later one, and compared in constant time. Nothing secret is stored per point: `IQrCodeKeys` (`Infrastructure/Security/QrCodeKeys`) derives the code key as HMAC-SHA256(appKey, `"{uuid}:{keyVersion}"`), appKey = HMAC-SHA256(`QrPunch:SigningSecret`, or `JwtSettings:Secret` when that is not set, `"workora:qr-punch:code-key:v1"`); a new link raises `key_version`, so the old link and its codes stop at once. `QrPointsController` (`api/v1/qr-points`, `attendance.manage`): list (with branch name and `lastUsedAt`, the latest check-in or check-out made at the point), create and `POST {uuid}/new-link` (return `{point, displayKey}`, the key shown once), `PUT {uuid}` (name, branch), `POST {uuid}/deactivate`, `POST {uuid}/activate`; and anonymous `GET display/code` with the key in `X-QR-Point-Key` (`QrPointGate` finds the point by lookup part in system scope, checks the hash, that it is on and that the organization may sign in, is not read-only, has Attendance and the company is active, then scopes the request to that company; the anonymous per-IP rate limit applies) returning `{pointName, branchName, companyName, code, expiresAt, refreshSeconds}` (`refreshSeconds` = seconds to the next code, at most 10). `POST api/v1/attendance/qr-punch` (`attendance.self`, multipart `code`, `latitude`, `longitude`, `accuracy`, `selfie`): `QrPunchCommandHandler` refuses a malformed, forged or out-of-window code (`CodeExpired`), a point not visible, off or of another company (`OtherCompany`), and a point of another branch when the point has one; then a scan less than 2 minutes after the day's last punch changes nothing (`action: "none"`, "Already checked in at 09:02."), an open day is checked out (also a night shift begun the day before), a closed day is refused, otherwise it checks in (joining and leaving dates as web check-in). Status, worked and overtime hours, day thresholds and late and early-exit minutes come from `PunchRecorder` (`Features/Attendance/Common`), now shared with web check-in and check-out; location and selfie go through `IPunchCaptureService` exactly as web check-in, recorded with method Qr and the point id. Returns `{action: "checkIn"|"checkOut"|"none", record: AttendanceRecordDto, pointName}`. Web: `features/qr-points` (`qr.ts`: `displayLink` puts the key in the URL fragment, `scanUrl`, `keyFromHash`, `secondsLeft`; tested), Attendance → QR points tab (`/app/attendance/qr-points`, `attendance.manage`), the public gate screen `/qr-display` (in the middleware's public pages; keeps the key in `localStorage`, removes it from the address bar, draws the QR with the `qrcode` package, renews before expiry, asks for a screen wake lock) and the scan page `/app/qr` (`attendance.self`, outside the attendance layout so employees without `attendance.view` can use it; location and selfie as on the Today card). Punch method 6 shows as "QR code". An inactive point answers `ScanPointOff`.
- **As built (2026-12-11), punch screen and street address (FR-17.1)**: `CheckInOptionsDto` also carries `branchLatitude`/`branchLongitude`. `GET /api/v1/attendance/place?latitude=&longitude=` (`attendance.self`, `GetPlaceQuery`) returns `{address}` (null when not found; off-map positions refused with `PositionInvalid`) from `IPlaceLookup`, implemented by `Infrastructure/Geo/OpenStreetMapPlaceLookup` (section `PlaceLookup`: `Enabled` default true, `Url` default Nominatim reverse; generic user agent, one request a second, answers remembered per ~11 m up to 5000, 5 s timeout, failures give null). Web: `features/my/components/punch-dialog.tsx` (live camera, position, address, `rangeCheck` mirroring the server's allowance rule in `features/attendance/punch.ts`, one Capture & punch button) replaces the selfie dialog on the Today card; Punch in and Punch out sit side by side.
- **As built (2026-12-11), announcements (FR-37, FR-AC.11)**: table `announcements` (`Announcement`, `TenantAuditableEntity`, company-scoped; see §11.13), migration `AddAnnouncements` (same-tenant keys to `companies` and `branches`, row-level security). `Announcement.Create/Update` trim and check the title (2-150), text (1-2000) and that `endsOn` is not before `startsOn` (`DomainException` with `AnnouncementMessages`); `Delete` soft-deletes. `Announcement.CurrentFor` is the one current rule (`starts_on <= today`, `ends_on` empty or `>= today`, `branch_id` empty or the person's branch; pinned first, then the latest start, then the latest id), run in the database by `AnnouncementRepository.GetCurrentAsync` and on lists in the tests. `AnnouncementsController` (`api/v1/announcements`, module `NOTIFICATIONS`): `GET` (`announcements.manage`; paged with `pageNumber`/`pageSize`, past ones included, the latest start first), `POST` and `PUT {uuid}` (`announcements.manage`; body `{title, body, branchId, startsOn, endsOn, isPinned}`; validators on `IAnnouncementFields`; field errors `Title`, `Body`, `BranchId`, `StartsOn`, `EndsOn`; a branch of another company is a `BranchId` field error), `DELETE {uuid}` (`announcements.manage`) and `GET current` (any signed-in user of the company; their employee's branch when they have one in this company, else company-wide only; India today; at most 10). All return `AnnouncementDto {uuid, title, body, branchId, branchName, startsOn, endsOn, isPinned, isCurrent, createdAt, createdByName}` (`isCurrent` by date only); the poster's name is kept on the row (`created_by_name`) because the poster may not be an employee. Permission `announcements.manage` ("Manage Announcements", group Announcements) is seeded for HR Admin and Super Admin; the owner has it like every tenant permission.
- **As built (2026-12-08), platform broadcasts (FR-37.5)**: `BroadcastHandlers` (`Features/Broadcasts`) run in platform scope, which sees every organization. `SendBroadcastCommand` is refused in support mode (`BroadcastMessages.LeaveSupportMode`); `IPlatformBroadcastRepository.GetTenantsAsync` takes all organizations not cancelled or purged, or the chosen uuids (an unknown or cancelled one refuses the whole send), and `GetTenantAdminsAsync` the active users with the `TenantAdmin` role in them. Each admin gets `Notification.Create` with `AssignTenant(admin's tenant)`, so it shows only in that organization (no action link; type and title prefix from `BroadcastRules`: Maintenance a Warning titled "Maintenance: ...", Important an Alert titled "Important: ..."), and, when `sendEmail`, an `EmailKind.PlatformBroadcast` email with no company (Workora's sender, not the company's email switch or wording; template "Workora notice", not editable) to those with an address. `PlatformBroadcast.Send` records it in the same save. `GetBroadcastAudienceQuery` counts organizations with admins, admins, admins with email and chosen organizations without admins. Validation: title up to 150, message up to 1000, kind 1 to 3, all or 1 to 500 organizations, pages of at most 50.

---

### 12.38 Audit Trail & Sign-in History [NFR-DATA.3, FR-03.13, FR-AC.5b]
- **Primary Actor**: Tenant owner and HR Admin (`audit.view`, seeded for both); Platform Support in support mode
- **Traceability**: `NFR-DATA.3`, `FR-03.13`, `FR-AC.5b`
- **As built (2026-12-04)**: `AuditTrailInterceptor` (Persistence, after `TenantStampingInterceptor`) records every save made for a person: each record added, changed, deleted or restored (a soft delete is Deleted, undoing one is Restored), by whom (`ICurrentUserService` → user id and email), from where (`IClientInfo`: IP and user agent), in which company and whether in support mode. A change records only the fields that changed, before and after; a new record its values, a deleted one its last values. `AuditRules` (pure) decides what is left out and how values are written: the logs themselves, refresh and reset tokens, notifications, location pings and platform tables (tenants, plans, modules, permissions) are not recorded; keys, `tenant_id`, `uuid` and the created/updated stamps are left out, and so are the sign-in counters on users; passwords, tokens, secrets, keys, hashes, PAN, Aadhaar, bank account numbers and OTPs are stored as `***`; dates are ISO, enums by name, numbers without culture, long values cut at 500 characters. The system scope (sign-in, seeding, background jobs) is not recorded. The rows are saved right after the change; if that fails it is logged and the change stands. Sign-ins: `LoginCommandHandler` writes a `login_audit_logs` row for every attempt (signed in, wrong password, unknown email, locked, organization not active) with the user's tenant. Queries (`AuditLogQueryHandlers`): `GetAuditLogsQuery` (paged, at most 100; India dates, record kind and id, action, person, search in the email, record and values, `currentCompanyOnly` = the active company plus organization-wide rows), `GetAuditLogQuery`, `GetAuditOptionsQuery` (record kinds, actions and people found), `GetRecordHistoryQuery` (one record, at most 200), `ExportAuditLogsQuery` (Excel by `XlsxWriter`, at most 10,000 rows, refused above), `GetSignInsQuery` (paged; dates, success, search in email or IP; with the failed count). Every query reads only the current tenant's rows (`tenant_id = @tid` on top of the query filter) and is refused without a tenant. The old handlers, AutoMapper profile and the dashboard's recent activity (which read every tenant's rows) were replaced; recent activity now reads the current tenant only. Not built: field-level history inside other pages, and alerts on repeated failed sign-ins (retention and archiving: see the next note).
- **As built (2026-12-07), audit retention (NFR-DATA.3)**: `tenants.audit_keep_months` (int, default 24; `Tenant.AuditKeepMonthsMin` 12, `AuditKeepMonthsMax` 96, `SetAuditKeepMonths`) and table `audit_archives` (tenant-scoped, row-level security; `period_year`, `period_month`, `entries`, `sign_ins`, `file_path` varchar(500), `size_bytes` bigint, `sha256` varchar(64), `archived_at`; unique `(tenant_id, period_year, period_month)`; migration `AddAuditArchives`). `AuditRetention` (pure) works in India months: the live log keeps the current month and `audit_keep_months` months before it (`ArchiveBefore`), and every month from the oldest entry up to that day is due (`DueMonths`, at most `MaxMonthsPerRun` 24 per run). `AuditArchiver` takes one month at a time: it counts the month's `audit_logs` and `login_audit_logs` rows (an empty month is skipped, a month already archived is logged and skipped), writes them in id order, `BatchSize` 2000 at a time, to a temporary zip of `audit-trail-YYYY-MM.csv` and `sign-ins-YYYY-MM.csv` (UTF-8 with BOM, RFC 4180, times in India time, a cell starting with `=`, `+`, `-` or `@` prefixed with an apostrophe), hashes it (SHA-256), stores it as `audit-YYYY-MM.zip` in module `audit-archives`, and then in one transaction deletes the month's rows up to the last ids written (`IAuditLogRepository.DeleteArchivedAsync`, `ExecuteDelete`), refusing if the counts differ from those written, and saves the `AuditArchive`. On any failure the transaction is rolled back and the stored file deleted. `AuditArchiveHostedService` runs it for each running tenant (`ITenantDirectory.GetRunningTenantIdsAsync`), in its own scope with only that tenant in context, ten minutes after start-up and then daily. The download (`DownloadAuditArchiveQuery`) hashes the stored file again and refuses one that no longer matches (`AuditLogMessages.ArchiveChanged`). Changing the keep period writes an `AuditRetention` entry (`Updated`, `{"KeepMonths":n}` before and after) by hand, as tenants are platform rows the interceptor does not record.

### 12.39 Company Settings [FR-38]
- **Primary Actor**: Tenant owner (`settings.manage`); HR Admin and Finance Manager read them (`settings.view`)
- **Traceability**: `FR-38.1` to `FR-38.3`
- **As built (2026-12-04)**: a typed catalogue (`Features/SystemSettings/Common/CompanySettingCatalog`) of six per-company settings, each with a key, group, label, description, unit, default, bounds and whether it is a whole number: overtime pay rate (2 × hourly basic, 1 to 4), ask for overtime within (60 days, 1 to 365), largest expense claim (₹5,00,000, 1 to 1,00,00,000), largest loan (₹10,00,000, 1 to 1,00,00,000), longest repayment (60 months, 1 to 120) and offer link works for (7 days, 1 to 60). The defaults are the rules that were hard-coded before, so a company that changes nothing behaves as before. `ICompanySettings.GetAsync(companyId, setting)` reads a company's value (an unreadable or out-of-range stored value reads as the default) and is used by the overtime request handler, the payroll run builder (once per run; a run calculated at an old rate must be calculated again before approval), the expense claim and loan application handlers (field errors on `amount`, `principalAmount`, `tenureMonths`) and sending an offer. The validators keep only the catalogue's outer bounds. `GetCompanySettingsQuery` returns the groups with each value, default, bounds, `isDefault` and `canManage`; `UpdateCompanySettingsCommand` checks every value first (unknown key, listed twice, whole number, range; field errors keyed by setting key) and saves all or none; a null value removes the row so the setting follows the default again. Only catalogue keys are written, so other rows such as `WeeklyOffPolicy` are never touched. No module gate (`SystemSettings` is on the allow-list). For platform defaults see the next note.
- **As built (2026-12-07), platform defaults**: Workora staff set a platform default for each company setting with `CompanySetting.PlatformDefault` (every setting except the leave year, which changes how balances are kept and stays each company's own choice). Table `platform_settings` (platform data, no `tenant_id`: `key` varchar(100) unique, `value` varchar(30) null, audit columns; migration `AddPlatformSettings`; `PlatformSetting` is on the architecture test's platform list). A company's value is resolved as its own row in `system_settings`, else the platform value, else the built-in default (`CompanySetting.Usual`; an unreadable or out-of-range value at either level is skipped), so `ICompanySettings` and every module that reads it follow a new platform default at once for companies that have not chosen their own. On the company page `defaultValue` is now that usual value and a reset follows it. `GetPlatformSettingsQuery` and `UpdatePlatformSettingsCommand` (`PlatformSettingHandlers`) list and save the platform values with the same checks as a company (`CompanySettingRules.Check`; a company-only setting is refused with `NoPlatformDefaultFormat`), all or none; a reset keeps the row with no value. Platform rows are not tenant data, so they are not in a tenant's audit trail; `updated_by` and `updated_at` record the last change.

## 13. API Standards & Response Contracts

### 13.1 Envelope Standards (FRD 7.1)
All MediatR handlers return data wrapped inside `ApiResponse<T>` or `PagedResponse<T>` (`FRD 7.1`):

#### Standard Success Response
```json
{
  "success": true,
  "data": {
    "id": 142,
    "uuid": "e900a1b2-5717-4562-b3fc-2c963f66afa6",
    "employeeCode": "EMP-2026-00142",
    "fullName": "Arjun Mehta",
    "status": "Active"
  },
  "message": "Employee record created successfully.",
  "errors": null,
  "correlationId": "b3f1c2a4-7e8d-4f9a-8c1b-2d3e4f5a6b7c"
}
```

#### Standard Paginated Response
```json
{
  "success": true,
  "data": {
    "items": [ /* array of DTOs */ ],
    "pageNumber": 1,
    "pageSize": 25,
    "totalCount": 248,
    "totalPages": 10
  },
  "message": null,
  "errors": null,
  "correlationId": "b3f1c2a4-7e8d-4f9a-8c1b-2d3e4f5a6b7c"
}
```

#### Standard Error Response (Validation / Business Rule)
```json
{
  "success": false,
  "data": null,
  "message": "One or more validation failures occurred.",
  "errors": [
    {
      "field": "dateOfBirth",
      "message": "Employee must be at least 18 years of age."
    },
    {
      "field": "panNumber",
      "message": "Invalid PAN card format. Expected pattern: [A-Z]{5}[0-9]{4}[A-Z]{1}"
    }
  ],
  "correlationId": "b3f1c2a4-7e8d-4f9a-8c1b-2d3e4f5a6b7c"
}
```

### 13.2 Exception-to-HTTP-Status Mapping (FRD 7.3)

| Exception Type | HTTP Status | Client Response Payload | Server Action |
|---|:---:|---|---|
| `FluentValidation.ValidationException` | `400 Bad Request` | List of field-level validation errors | Logged at `Debug` level |
| `NotFoundException` | `404 Not Found` | Entity-not-found message | Logged at `Information` level |
| `ForbiddenException` | `403 Forbidden` | Access-denied message | Logged at `Warning` level |
| `BusinessRuleException` | `422 Unprocessable`| Machine-readable `errorCode` + message | Logged at `Warning` level |
| `DbUpdateConcurrencyException` | `409 Conflict` | Conflict-detected message | Logged at `Warning` level |
| `TenantContextMissingException` / `CrossTenantWriteException` | `500 Server Error` | Generic message + `correlationId` (`errorCode` `TENANT_CONTEXT_MISSING` / `CROSS_TENANT_WRITE`) | Logged at `Critical` as a security incident |
| `Exception` (Unhandled) | `500 Server Error` | Generic error message + `correlationId` | Full stack trace logged at `Fatal` level |

> Cross-tenant and cross-company lookups raise `NotFoundException` (**404**), never `ForbiddenException`, so the caller cannot learn that a record exists in another tenant (MT-I-01).

### 13.3 Tenancy Headers

| Header | Who may send | Purpose |
|---|---|---|
| `Authorization: Bearer <jwt>` | everyone | Identity + tenant claims (`tid`, `cid`) |
| `X-Tenant-Id: <tenantUuid>` | platform users only (`superadmin.tenant.support`) | Enter support mode for that tenant |
| `X-Company-Id: <companyUuid>` | platform users in support mode only | Company inside the support tenant |
| `X-Support-Reason: <text>` | platform users writing in support mode (`superadmin.tenant.write`) | Mandatory justification, stored in `audit_logs.reason` |

Tenant users' `X-Tenant-Id` / `X-Company-Id` are ignored and logged as security events. No endpoint accepts `tenantId` in body, query or route.

### 13.4 Tenancy Error Codes

| `errorCode` | HTTP | When |
|---|:---:|---|
| `TENANT_NOT_FOUND` | 401 | `tid` claim points to no tenant |
| `TENANT_SUSPENDED` | 403 | Tenant suspended |
| `TENANT_CANCELLED` | 401 | Tenant cancelled |
| `SUBSCRIPTION_EXPIRED` | 402 | Trial expired / grace over (writes) |
| `MODULE_NOT_LICENSED` | 403 | Module not in effective plan |
| `PLAN_SEAT_CAP_EXCEEDED` | 422 | Active employees would exceed seat limit |
| `PLAN_COMPANY_CAP_EXCEEDED` | 422 | Companies would exceed company limit |
| `COMPANY_ACCESS_DENIED` | 403 | Token `cid` not allowed (data lookups return 404 instead) |
| `SUPPORT_MODE_READ_ONLY` | 403 | Platform user writes without `superadmin.tenant.write` |
| `TENANT_CONTEXT_MISSING` | 500 | Tenant entity saved without tenant context (bug) |
| `CROSS_TENANT_WRITE` | 500 | Attempt to write another tenant's id — security alert |
| `PERMISSION_NOT_ASSIGNABLE` | 422 | Platform permission added to a tenant role |
| `LAST_TENANT_ADMIN` | 422 | Removing the last TenantAdmin |

### 13.5 Uuids at the boundary (FR-AC.17, FR-04.10)

Entities keep their `int` primary keys and `int` foreign keys inside the API and the database; only the `uuid` column (`BaseEntity.Uuid`) is shown outside. A module is converted in one go, backend and frontend together, with no period where both a number and a uuid are accepted.

- **Resolver.** `IEntityIdResolver` (Application, `Common/Interfaces`; implemented by `Persistence/Services/EntityIdResolver`, scoped) turns uuids into ids and back for any `BaseEntity`: `FindIdsAsync<T>(uuids)` and `FindUuidsAsync<T>(ids)` read `Id` and `Uuid` only (`AsNoTracking`, one `IN` query per batch) through the normal context, so the tenant, company and soft-delete filters apply and a record of another tenant or a company the caller may not see is simply not found. Results are cached for the request. `EntityIdResolverExtensions` (`Common/Identifiers`) add `ExistsAsync`, `AllExistAsync`, `FindIdAsync`, `RequireIdAsync` (throws `NotFoundException`), `RequireIdsAsync`, `FilterIdAsync` (null stays null; an unknown uuid becomes `EntityIdResolverExtensions.NoMatch`, `-1`, so a filter by it returns nothing), `IdOrNoMatchAsync` / `IdsOrNoMatchAsync` (the same for a required reference or a list), `RequireIdOrKeepHiddenAsync` and `FindUuidAsync`. `TenantContextExtensions.ResolveCompanyIdAsync` does the same for the optional `companyId` filter of list queries and then applies the allowed-company rule.
- **Routes.** Controllers of converted modules take `Guid id` with `{id:guid}`; a number in the route does not match and returns 404. Handlers load by uuid (`GetByUuidAsync`, `GetDetailAsync(Guid)`), and not found and not allowed to see both return the module's `...NotFound` message.
- **DTOs.** The JSON names do not change (`id`, `companyId`, `branchId`, `departmentId`, ...); the values are the uuid. A converted entity's own DTO has `Guid Id` and no separate `Uuid`. DTOs map with static `From(...)` methods that read `entity.Uuid` and the navigation's `Uuid` (`b.Company.Uuid`, `d.ParentDepartment?.Uuid`); where a DTO is built from an `int` foreign key without the navigation loaded, the handler fills the uuids with one `FindUuidsAsync` call per page (for example `PayrollUuids.WithUuidsAsync`, `LeaveTypeCompanyUuids.FillAsync`, `EmploymentHistoryUuids.FillAsync`). Every DTO of any module that exposes a converted entity's id does this, not only the module's own.
- **Requests.** Commands and queries take `Guid`/`Guid?` for converted references and resolve them in the handler or with `ExistsAsync` in the validator. An unknown uuid in a body is a validation failure on the PascalCase field (`BranchId`) with the plain `ReferenceMessages` text ("That branch doesn't exist."); an unknown uuid in the route is not found. A number where a uuid is expected fails model binding (400). Internal records (payroll locks, import plans, notification recipients) keep `int`s.
- **"Mine", "nobody" and unknown.** Null often has a meaning of its own: leave for myself, take the ticket myself, a company document, no manager. An unknown uuid must never turn into that null, so handlers with such rules resolve with `FilterIdAsync` / `IdOrNoMatchAsync` and compare the resolved id with the actor's: `-1` is nobody, so it is refused or not found. `UuidAccessTests` holds these cases.
- **References the caller may not see.** A manager, department head or linked employee outside the caller's companies is sent as null. When null comes back on a save, `RequireIdOrKeepHiddenAsync` keeps the hidden value; it only clears a reference the caller could see.
- **Audit log.** The trail keeps the internal keys (old entries included), and `AuditIds` translates them when they are read, through `IAuditRecordIds` (`Persistence/Services/AuditRecordIds`): the record's id, who did it, and field values that point at a converted record. `entityId` is the uuid for converted records, still a number for the others, and null when the record is gone. Filters take the same form. The nightly archive files and the organization's data export keep the internal keys: archives are checked against their stored hash, and the export joins its tables by them.
- **Guard test.** `Workora.ArchitectureTests/UuidBoundaryTests` scans the whole API: it fails when any route has an `{id:int}`, when any action takes an int named like an id (`id`, `branchId`, `departmentIds`, `managerId`, `approvedBy`), when any DTO, command, query or API model has such a property, or when an audited entity has a key the audit trail cannot turn into a uuid. Three internal metric rows are the only named exceptions, and the test checks that no action returns them. New modules are covered without being listed.
- **Frontend.** Types use `string` for converted ids (no separate `uuid` field), selects keep the option value as the uuid string (no `Number(...)`, `valueAsNumber` or `setValueAs: toNumber`), the empty option is `''` or `null`, and schemas use `uuidRef(message)` / `optionalUuidRef` from `@workora/shared/validations/ids` (`z.guid()`), so a number is rejected on the client too. SWR keys and services pass the uuid string through.

**As built (2026-12-28), uuid ids step 6, the last (FR-AC.17, FR-04.10):** audit entries, sign-ins and audit archives, the email and text message logs, notifications, push devices, saved reports, broadcasts with their organizations, and the dashboard's recent activity are addressed by uuid. Each is looked up by uuid in the repository method that already limits it to the user, company or organization. The audit trail covers every audited entity and no longer falls back to the number: a record it cannot find shows no id, and a number in the record filter or history address finds nothing. Other places a number got out are closed too: the reference sent to the SMS gateway is `sms-{uuid}`, "Organization not found" no longer names the key, and an organization removed from Workora shows on old broadcasts as "Removed organization". Two files keep internal numbers on purpose, since the records inside them refer to each other by key: the monthly audit archive ZIP and the full organization export. No migration was needed.

**As built (2026-12-28), uuid ids step 5 (FR-AC.17, FR-04.10):** job postings, candidates with their notes, interviews and offers, onboarding checklists, onboardings and their items, exits and their steps, review cycles, appraisals, goals, training programs and enrolments, tasks, helpdesk tickets, assets with their assignments and repairs, and policies with their versions are addressed by uuid end to end (`/recruitment/candidates/{id:guid}/hire`, `/onboarding/items/{itemId:guid}/document`, `/exits/{id:guid}/items/{itemId:guid}`, `/policies/{id:guid}/versions/{versionId:guid}` and the like), in the web app and in Postman. Handlers resolve ids through `IEntityIdResolver`; an unknown job posting or cycle in a list filter matches nothing instead of dropping the filter. Task and ticket notifications link to `/app/tasks/{uuid}` and `/app/helpdesk/{uuid}`; one sent before this step, or an old bookmark with a number, shows "Nothing found here" with a link to the list. `AuditRecordIds` and `UuidBoundaryTests` cover the new records. No migration was needed.

**As built (2026-12-28), uuid ids step 4 (FR-AC.17, FR-04.10):** payroll runs with their payslips and lines, salary structures and components, salary assignments, payheads, salary revisions with their arrears, loans, expense claims, and tax declarations with their proofs are addressed by uuid end to end (`/payroll/runs/{id:guid}/approve`, `/payroll/my-payslips/{payslipId:guid}/pdf`, `/compliance/declarations/{id:guid}/proofs/{proofId:guid}/file` and the like), in the web and admin apps and in Postman. The separate `uuid` on runs, payslips, structures and the month's coverage is gone. `IPayrollRunCommand.LockedRunId` is a uuid: `PayrollRunLockBehavior` resolves it before taking the month lock, and an unknown run takes none and is refused by its handler. Overtime, claims, loan instalments, arrears and encashments hold only the run's key; `PayrollRunUuids.FindRunUuidsAsync` looks the runs up in one query per response, and `PaidBy` gives a null `payrollRunId` only for a row not paid yet (a run that is not found gives an empty uuid, so a paid row never reads as unpaid). An unknown `newStructureId` on a salary revision, or `salaryStructureId` on a company move, is a field error. Also on uuids now: the claim in the travel allowance report, the latest payslip and the upcoming leaves on the dashboard. The ZIP and PDF of an off-cycle run and a downloaded tax proof carry the first 8 characters of the uuid in their name instead of the number. Payroll notifications link to `/app/payroll/runs/{uuid}`; one sent before this step, or an old bookmark with a number, shows "Nothing found here" with a link to the list. `AuditRecordIds` and `UuidBoundaryTests` cover the new records. No migration was needed.

**As built (2026-12-28), uuid ids step 3 (FR-AC.17, FR-04.10):** attendance records, corrections, devices and punches, leave types, requests, approvals, balances and encashments, shift assignments, roster assignments, shift swaps, overtime requests and field visits with their files are addressed by uuid end to end (`/leave/requests/{id:guid}/approve`, `/attendance/records/{recordId:guid}/selfie/{side}`, `/field/visits/{id:guid}/files/{fileId:guid}` and the like), in the web and admin apps and in Postman. Handlers resolve the route or body uuid with `IdOrNoMatchAsync`, so an unknown one takes the module's own not-found path; the punch log's `deviceId` filter and the punch upload use `FilterIdAsync`, so an unknown device is never read as "no device". A leave balance with nothing stored has a null `id` (it was 0). `checkInQrPointId` and `checkOutQrPointId` are no longer sent with an attendance record: they were internal numbers that matched nothing in the API; `checkInMethod` still says a punch was made by QR. QR points and shift rosters were already known by uuid only and keep the name `uuid`. A visit file downloads as `visit-{employee code}-{date}-signature.png` or `-photo-{n}.jpg`. `AuditRecordIds` and `UuidBoundaryTests` cover the new records. No migration was needed.

**As built (2026-12-28), uuid ids step 2 (FR-AC.17, FR-04.10):** employees (with emergency contacts, bank details and employment history), users, roles with permissions, and documents are addressed by uuid end to end: their routes, their DTOs, and every reference to them in other modules under any name (reporting manager, department head, approver, assignee, reviewer, interviewer, colleague, `approvedBy`, `createdByEmployeeId`), in the web and admin apps and in Postman. `/employees/{id}/...`, `/attendance/employees/...`, `/payroll/runs/{id:int}/payslips/{empId:guid}` and the like take the employee's uuid. Other notable changes: the separate `uuid` / `employeeUuid` next to these ids is gone; an approver without an employee record has a null `approverEmployeeId` (it was 0); an unknown manager, head or permission is now a field error. No migration was needed. Stored notification links never held these ids, so they keep working; an old bookmark with a number (`/app/employees/5`) shows "Nothing found here" with a link to the list, and an audit link with one shows no entries. The apps never print a uuid: the audit log shows "A linked record" for such values. Still on numbers: leave requests, payroll runs, salary structures, tasks, tickets, assets and every other module's own ids.

**As built (2026-12-11), uuid ids step 1 (FR-AC.17, FR-04.10):** companies, branches, departments, designations, holidays with weekly-off policies, financial years and shifts are addressed by uuid end to end: their routes (`{id:guid}`), their DTOs, every DTO and command of other modules that refers to them (employees, recruitment, company moves, announcements, attendance and devices, QR points, shift rosters, leave types, payroll runs and salary structures, consolidated payroll, org chart, audit log, users, profile, training nomination, bulk import), the `companyId`/`departmentId`/`branchId` query filters of every controller, and the web and admin apps. No migration was needed. Still on numbers: employees, users, roles, leave requests and balances, payroll runs, salary structures and every other module's own ids; they follow in later steps using the pattern above.

---

## 14. Consolidated API Endpoint Catalog (~280+ Endpoints)

| Module | Route | Verb | Policy / Auth | Description |
|---|---|:---:|---|---|
| **Platform / Plans** | `/api/v1/superadmin/plans` | GET | `superadmin.access` | List subscription plans |
| | `/api/v1/superadmin/plans` | POST | `superadmin.access` | Create subscription plan |
| | `/api/v1/superadmin/plans/{uuid}` | PUT | `superadmin.access` | Update subscription plan |
| | `/api/v1/superadmin/plans/{uuid}` | DELETE | `superadmin.access` | Delete plan (blocked while in use) |
| | `/api/v1/superadmin/plans/{uuid}/modules` | PUT | `superadmin.access` | Set modules included in plan *(new)* |
| **Organizations (Tenants)** | `/api/v1/superadmin/organizations` | GET | `superadmin.access` | List tenants (status, plan, seats) |
| | `/api/v1/superadmin/organizations` | POST | `superadmin.access` | Register + provision tenant (first company, TenantAdmin, masters) |
| | `/api/v1/superadmin/organizations/{uuid}` | GET | `superadmin.access` | Tenant details incl. companies & usage |
| | `/api/v1/superadmin/organizations/{uuid}` | PUT | `superadmin.access` | Update tenant profile |
| | `/api/v1/superadmin/organizations/{uuid}/suspend` | PATCH | `superadmin.access` | Suspend tenant |
| | `/api/v1/superadmin/organizations/{uuid}/reactivate` | PATCH | `superadmin.access` | Reactivate tenant |
| | `/api/v1/superadmin/organizations/{uuid}/cancel` | PATCH | `superadmin.access` | Cancel tenant (90-day retention) *(new)* |
| | `/api/v1/superadmin/organizations/{uuid}/subscription` | GET | `superadmin.access` | Current + historical subscriptions *(new)* |
| | `/api/v1/superadmin/organizations/{uuid}/subscription` | PUT | `superadmin.access` | Change plan, seat/company limit, dates *(new)* |
| | `/api/v1/superadmin/organizations/{uuid}/modules` | GET | `superadmin.access` | Effective modules + overrides *(new)* |
| | `/api/v1/superadmin/organizations/{uuid}/modules` | PUT | `superadmin.access` | Set module overrides *(new)* |
| | `/api/v1/superadmin/metrics` | GET | `superadmin.access` | Platform metrics: tenants by status, MRR, seats sold vs used |
| **Platform / Broadcasts** | `/api/v1/superadmin/broadcasts` | GET | `superadmin.access` | Sent notices to TenantAdmins, newest first (`pageNumber`, `pageSize` up to 50) |
| | `/api/v1/superadmin/broadcasts/audience` | POST | `superadmin.access` | Whom a notice would reach (`allOrganizations`, `organizationUuids`) |
| | `/api/v1/superadmin/broadcasts` | POST | `superadmin.access` | Send a notice (`title`, `message`, `kind`, `allOrganizations`, `organizationUuids`, `sendEmail`); not in support mode |
| **Platform / Settings** | `/api/v1/superadmin/settings` | GET | `superadmin.access` | Platform defaults of the company settings in groups, each with its value, built-in default and bounds (the leave year is not listed) |
| | `/api/v1/superadmin/settings` | PUT | `superadmin.access` | Save platform defaults (`values: [{key, value}]`; null goes back to the built-in default); all or none. Companies without their own value use them at once |
| **Tenant (Organization)** | `/api/v1/tenant` | GET | `tenant.view` | Current organization profile, plan, seats, modules *(new)* |
| | `/api/v1/tenant` | PUT | `tenant.manage` | TenantAdmin updates organization profile *(new)* |
| | `/api/v1/tenant/support-access-log` | GET | `tenant.manage` | Platform support access history *(new)* |
| **Auth** | `/api/v1/auth/login` | POST | Anonymous | Authenticate & issue tokens |
| | `/api/v1/auth/refresh-token` | POST | Anonymous | Rotate refresh token |
| | `/api/v1/auth/logout` | POST | Authenticated | Revoke refresh token |
| | `/api/v1/auth/logout-all` | POST | Authenticated | Revoke all user sessions |
| | `/api/v1/auth/forgot-password` | POST | Anonymous | Issue password reset link |
| | `/api/v1/auth/reset-password` | POST | Anonymous | Reset password with token |
| | `/api/v1/auth/change-password` | POST | Authenticated | Change the signed-in user's password (no user id in the body; a wrong current password is a field error, not 401) |
| | `/api/v1/auth/me` | GET | Authenticated | User, tenant, active company, companies, roles, permissions (§9.2) |
| | `/api/v1/auth/switch-company` | POST | Authenticated | Re-issue tokens for another allowed company *(new)* |
| | `/api/v1/auth/sessions` | GET | Authenticated | The caller's active sessions, one per sign-in, newest activity first, current one marked (FR-03.6) |
| | `/api/v1/auth/sessions/{uuid}` | DELETE | Authenticated | Sign out one of the caller's sessions (this one included); another user's session is 404 (FR-03.6) |
| | `/api/v1/auth/sessions/revoke-others` | POST | Authenticated | Sign out every session of the caller except the current one (FR-03.6) |
| **Users** | `/api/v1/users` | GET | `users.view` | List tenant users (paged) |
| | `/api/v1/users/{id}` | GET | `users.view` | Get user details |
| | `/api/v1/users` | POST | `users.create` | Provision new user account |
| | `/api/v1/users/{id}` | PUT | `users.update` | Update user profile |
| | `/api/v1/users/{id}/deactivate` | PATCH | `users.deactivate` | Deactivate user account |
| | `/api/v1/users/{id}/activate` | PATCH | `users.deactivate` | Reactivate user account |
| | `/api/v1/users/{id}/unlock` | PATCH | `users.deactivate` | Unlock an account locked after wrong passwords; clears the failed count |
| | `/api/v1/users/{id}/roles` | POST | `users.assign-roles` | Assign security roles |
| | `/api/v1/users/{uuid}/company-access` | PUT | `users.assign-roles` | Set allowed companies + default *(new)* |
| | `/api/v1/users/{id}/reset-password` | POST | `users.manage` | Admin password reset |
| **Roles & Permissions** | `/api/v1/roles` | GET | `roles.view` | List defined roles |
| | `/api/v1/roles/{id}` | GET | `roles.view` | Get role & permissions |
| | `/api/v1/roles` | POST | `roles.create` | Create custom role |
| | `/api/v1/roles/{id}` | PUT | `roles.update` | Update role metadata |
| | `/api/v1/roles/{id}` | DELETE | `roles.delete` | Delete role |
| | `/api/v1/roles/{id}/permissions` | PUT | `roles.manage-permissions` | Set permission matrix |
| | `/api/v1/roles/{id}/clone` | POST | `roles.create` | Clone existing role |
| | `/api/v1/permissions` | GET | `permissions.view` | List all catalog permissions |
| **Company & Branches** | `/api/v1/companies` | GET | `company.view` | List companies of caller's tenant (allowed ones) |
| | `/api/v1/companies` | POST | `company.create` | Create additional legal entity (company cap) *(new)* |
| | `/api/v1/company` | GET | `company.view` | Get active company profile |
| | `/api/v1/company` | PUT | `company.manage` | Update active company profile |
| | `/api/v1/company/logo` | POST | `company.manage` | Upload company logo |
| | `/api/v1/branches` | GET | `branches.view` | List branch offices (scoped) |
| | `/api/v1/branches/{id}` | GET | `branches.view` | Get branch office detail |
| | `/api/v1/branches` | POST | `branches.manage` | Create branch office (optional `state`, a two-letter Indian state code that decides professional tax) |
| | `/api/v1/branches/{id}` | PUT | `branches.manage` | Update branch office (including its `state`) |
| | `/api/v1/branches/{id}` | DELETE | `branches.manage` | Delete branch office |
| **Departments & Designations** | `/api/v1/departments` | GET | `departments.view` | List departments |
| | `/api/v1/departments/{id}` | GET | `departments.view` | Get department details |
| | `/api/v1/departments` | POST | `departments.create` | Create department |
| | `/api/v1/departments/{id}` | PUT | `departments.update` | Update department |
| | `/api/v1/departments/{id}` | DELETE | `departments.delete` | Delete department |
| | `/api/v1/departments/{id}/assign-head`| PATCH | `departments.update` | Assign department head |
| | `/api/v1/designations` | GET | `designations.view` | List designations |
| | `/api/v1/designations/{id}` | GET | `designations.view` | Get designation detail |
| | `/api/v1/designations` | POST | `designations.create` | Create designation |
| | `/api/v1/designations/{id}` | PUT | `designations.update` | Update designation |
| | `/api/v1/designations/{id}` | DELETE | `designations.delete` | Delete designation |
| **Financial Years** | `/api/v1/financial-years` | GET | `financialyears.view` | The active company's years with status and actions, the current year and a suggested next year |
| | `/api/v1/financial-years/current` | GET | `financialyears.view` | The current year and the year containing today |
| | `/api/v1/financial-years` | POST | `financialyears.manage` | Add a year (`makeCurrent` optional) |
| | `/api/v1/financial-years/{id}` | PUT | `financialyears.manage` | Change an open year's name and dates |
| | `/api/v1/financial-years/{id}/current` | PATCH | `financialyears.manage` | Make a year current |
| | `/api/v1/financial-years/{id}/close` | PATCH | `financialyears.manage` | Close a year that has ended, oldest first |
| | `/api/v1/financial-years/{id}/reopen` | PATCH | `financialyears.manage` | Reopen the newest closed year |
| | `/api/v1/financial-years/{id}` | DELETE | `financialyears.manage` | Remove a year that is neither current nor closed |
| **Holidays & Weekly Offs** | `/api/v1/holidays` | GET | `holidays.view` | The year's holidays (`year`, `branchId`) with the weekly days off; without `holidays.manage` company-wide and own branch only |
| | `/api/v1/holidays/{id}` | GET | `holidays.view` | Get holiday details |
| | `/api/v1/holidays` | POST | `holidays.manage` | Create holiday |
| | `/api/v1/holidays/{id}` | PUT | `holidays.manage` | Update holiday |
| | `/api/v1/holidays/{id}` | DELETE | `holidays.manage` | Delete holiday |
| | `/api/v1/holidays/import` | POST | `holidays.manage` | Import up to 100 holidays; clashes are skipped and listed |
| | `/api/v1/weekly-offs` | GET | `holidays.view` | Get the weekly days off |
| | `/api/v1/weekly-offs` | PUT | `holidays.manage` | Set the weekly days off |
| | `/api/v1/weekly-off-policies` | GET | `holidays.view` | The company's weekly days off and its weekly-off policies with their branches |
| | `/api/v1/weekly-off-policies` | POST | `holidays.manage` | Add a weekly-off policy and assign it to branches |
| | `/api/v1/weekly-off-policies/{id}` | PUT | `holidays.manage` | Change a policy's name, days and branches (branches left out follow the company's days) |
| | `/api/v1/weekly-off-policies/{id}` | DELETE | `holidays.manage` | Remove a policy; its branches follow the company's days |
| **Employees Master** | `/api/v1/employees` | GET | `employees.view` | List employees (forced `companyId`)|
| | `/api/v1/employees/{id}` | GET | `employees.view` | Get employee 360° detail |
| | `/api/v1/employees` | POST | `employees.create` | Onboard new employee |
| | `/api/v1/employees/{id}` | PUT | `employees.update` | Update employee profile |
| | `/api/v1/employees/me` | GET | Authenticated | Get caller's own ESS profile |
| | `/api/v1/employees/me` | PUT | Authenticated | Self-update phone/address |
| | `/api/v1/employees/{id}/transfer` | PATCH | `employees.transfer` | Transfer branch/dept |
| | `/api/v1/employees/{id}/promote` | PATCH | `employees.update` | Promote employee |
| | `/api/v1/employees/{id}/terminate` | PATCH | `employees.terminate` | Terminate employment |
| | `/api/v1/employees/{id}/move-options` | GET | `employees.transfer` | Companies the employee may move to, with placements, salary structures, dates allowed and what stops the move (module `LIFECYCLE`) |
| | `/api/v1/employees/{id}/move-company` | POST | `employees.transfer` | Move to another company (`targetCompanyId`, `moveDate`, `departmentId`, `designationId`, `branchId`, `managerId`, `salaryStructureId`, `baseSalary`, `reason`): exit here, linked rehire there (module `LIFECYCLE`) |
| | `/api/v1/employees/{id}/records` | GET | `employees.view` | The person's records across the companies the caller can see, oldest first (module `LIFECYCLE`) |
| | `/api/v1/employees/{id}/reactivate` | PATCH | `employees.update` | Rehire terminated employee |
| | `/api/v1/employees/{id}/org-chart` | GET | `employees.view` | The employee and their direct reports (one level; the whole chart is `/api/v1/org-chart`) |
| | `/api/v1/employees/{id}/history` | GET | `employees.view` | Promotion/transfer history |
| | `/api/v1/employees/{id}/direct-reports`| GET | `employees.view` | Direct reporting subordinates |
| | `/api/v1/org-chart` | GET | `employees.view` | The organization chart: people who have not left with manager, level, direct reports and team size, and departments with parent, head, own people and headcount; `allCompanies=true` (TenantAdmin) for every company |
| | `/api/v1/employees/{id}/bank-details` | PUT | `employees.update` | Update encrypted bank info |
| | `/api/v1/employees/{id}/emergency` | POST | `employees.update` | Upsert emergency contact |
| | `/api/v1/employees/export` | GET | `employees.view` | Export employee master (Excel) |
| | `/api/v1/employees/bulk-import` | POST | `employees.create` | Bulk upload employee records |
| **Recruitment & Offers** (module `RECRUITMENT`) | `/api/v1/recruitment/jobs` | GET | `recruitment.view` | Postings: `status`, `departmentId`, `searchTerm`; counts by stage per posting, and open postings, candidates in the running, upcoming interviews, offers out |
| | `/api/v1/recruitment/jobs/{id}` | GET | `recruitment.view` | Posting with its candidates |
| | `/api/v1/recruitment/jobs` · `/{id}` | POST · PUT | `recruitment.create` | Write a posting (saved as a draft) or change it (not once closed) |
| | `/api/v1/recruitment/jobs/{id}/publish` · `/hold` · `/close` · `/reopen` | POST | `recruitment.create` | Open (from draft or on hold), pause, close, reopen |
| | `/api/v1/recruitment/candidates` | GET | `recruitment.view` | Candidates: `jobPostingId`, `stage`, `activeOnly`, `searchTerm` |
| | `/api/v1/recruitment/candidates/{id}` | GET | Authenticated | Candidate with rounds, offers and notes for the hiring team; an interviewer gets only their own rounds |
| | `/api/v1/recruitment/candidates` · `/{id}` | POST · PUT | `recruitment.manage` | Add a candidate to an open posting (`jobPostingId`, names, `email` unique per posting, `phone`, `source`, `resumeUrl` http(s)); correct details |
| | `/api/v1/recruitment/candidates/{id}/screen` · `/shortlist` · `/reject` · `/withdraw` · `/reconsider` | POST | `recruitment.manage` | Move the candidate (`reason`: required to reject); rejecting withdraws a sent offer |
| | `/api/v1/recruitment/candidates/{id}/notes` | POST | `recruitment.manage` | Note for the hiring team (`body`) |
| | `/api/v1/recruitment/candidates/{id}/interviews` | POST | `recruitment.manage` | Schedule a round (`interviewerEmployeeId`, `scheduledAt`, `locationOrLink`); numbered per candidate |
| | `/api/v1/recruitment/interviews/{id}` · `/{id}/cancel` | PUT · POST | `recruitment.manage` | Move or cancel a scheduled round |
| | `/api/v1/recruitment/interviews/me` | GET | `recruitment.interview` | Rounds given to the caller |
| | `/api/v1/recruitment/interviews/{id}/feedback` | POST | `recruitment.interview` | The interviewer's `result`, `rating` 1–5 and `feedback`, once |
| | `/api/v1/recruitment/offers` | GET | `recruitment.offer` | Offers: `status` (`Expired` = sent and past the link's expiry) |
| | `/api/v1/recruitment/candidates/{id}/offers` · `/offers/{id}` | POST · PUT | `recruitment.offer` | Draft an offer (`designationId`, `offeredSalary` yearly, `joiningDate`, `notes`) for a candidate at Interview; change the draft |
| | `/api/v1/recruitment/offers/{id}/send` · `/resend` · `/withdraw` | POST | `recruitment.offer` | Send (or send a new link): emails the 7-day link and returns it once; withdraw kills the link |
| | `/api/v1/recruitment/candidates/{id}/hire` | POST | `recruitment.offer` | Accepted offer → employee (`branchId`, `managerId`, `employmentType`, `nationalId`, `dateOfBirth`, `gender`, `maritalStatus`, `address`); seat cap applies |
| | `/api/v1/offer-letters/view` · `/accept` · `/decline` | POST | Anonymous (token in the body) | The candidate reads the letter, accepts, or declines (`reason`); the offer decides the tenant |
| **Onboarding** | `/api/v1/onboarding/checklist` | GET · POST | `onboarding.view` · `onboarding.manage` | The company checklist; add an item (`title`, `description`, `owner`, `isMandatory`, `dueDays` −30…90, `documentType`) |
| | `/api/v1/onboarding/checklist/{id}` | PUT · DELETE | `onboarding.manage` | Change or remove a checklist item (running onboardings keep their copy) |
| | `/api/v1/onboarding/checklist/suggested` | POST | `onboarding.manage` | Add the usual joining items |
| | `/api/v1/onboarding` | GET · POST | `onboarding.view` · `onboarding.manage` | Onboardings (`status`, `overdueOnly`, `searchTerm`, with counts); start one (`employeeId`, optional `startDate`) |
| | `/api/v1/onboarding/{id}` | GET | Signed in (actor decides) | One onboarding with its items and the caller's actions |
| | `/api/v1/onboarding/employee/{employeeId}` · `/me` | GET | Signed in (actor decides) | An employee's latest onboarding with `canStart`; the caller's own |
| | `/api/v1/onboarding/{id}/items` · `/{id}/cancel` | POST | `onboarding.manage` | Extra item for this joiner (`dueDate`); cancel with a `reason` |
| | `/api/v1/onboarding/items/{itemId}/complete` | POST | Signed in (actor decides) | Mark done, or accept a handed-in document |
| | `/api/v1/onboarding/items/{itemId}/send-back` · `/waive` · `/reopen` | POST | `onboarding.manage` | Send a document back or waive an optional item (`note` required); reopen |
| | `/api/v1/onboarding/items/{itemId}/document` | POST · GET | Signed in (actor decides) | Hand in a document (multipart `file`); download it |
| **Attendance Engine** | `/api/v1/attendance/check-in` | POST | `attendance.self` | Self clock-in (GPS/Selfie/Web). "Today" and lateness use the branch timezone; refused before the joining date or after employment ends |
| | `/api/v1/attendance/check-out` | POST | `attendance.self` | Self clock-out (GPS/Web). Closes yesterday's open night-shift record the next morning |
| | `/api/v1/attendance/today` | GET | `attendance.self` | Get today's punch status (branch timezone) |
| | `/api/v1/attendance/me` | GET | `attendance.self` | My records for a date range (up to 366 days) *(new)* |
| | `/api/v1/attendance/me/summary` | GET | `attendance.self` | My monthly summary *(new)* |
| | `/api/v1/attendance/me/calendar` | GET | `attendance.self` | My month (`year`, `month`): every day's status, local check-in/out times, worked minutes, late, holiday and leave, with totals *(2026-12-11)* |
| | `/api/v1/attendance/corrections/mine` | GET | `attendance.self` | My correction requests, paged *(new)* |
| | `/api/v1/attendance/corrections` | GET | `attendance.view` | Correction requests of the active company, paged; `status` filters (4 = approved by the manager, waiting for HR) and `awaitingMe=true` lists only what the caller can decide now; each row has `canDecide` |
| | `/api/v1/attendance/corrections/{id}/approve` · `/reject` | PATCH | `attendance.approve` | The employee's manager decides a pending request (with the HR step on, approving sends it to HR); HR (`attendance.manage`) decides any open one; optional `remarks` (up to 500) |
| | `/api/v1/attendance/history/{id}` | GET | `attendance.view` | Get employee punch history |
| | `/api/v1/attendance/summary` | GET | `attendance.view` | Monthly attendance report |
| | `/api/v1/attendance/live-status` | GET | `attendance.view` | Real-time presence dashboard |
| | `/api/v1/attendance/device-punches` | POST | `attendance.manage` | Push biometric device logs |
| | `/api/v1/attendance/bulk-import` | POST | `attendance.manage` | Bulk upload punch sheets |
| | `/api/v1/attendance/regularize` | POST | `attendance.self` | Submit regularization |
| | `/api/v1/attendance/regularizations`| GET | `attendance.view` | List pending regularizations |
| | `/api/v1/attendance/regularizations/{id}/approve` | PATCH | `attendance.approve` | Approve regularization |
| | `/api/v1/attendance/regularizations/{id}/reject` | PATCH | `attendance.approve` | Reject regularization |
| **Overtime** | `/api/v1/overtime` | GET | `overtime.view` | Requests the caller may see: HR all, managers their direct reports (status, `fromDate`/`toDate`, search; returns total hours, leaving out rejected and cancelled unless filtered by status) |
| | `/api/v1/overtime/{id}/approve` | POST | `overtime.view` | Approve (`comments` optional); the reporting manager with `overtime.approve` or HR with `overtime.manage`, never one's own |
| | `/api/v1/overtime/{id}/reject` | POST | `overtime.view` | Reject (`comments` required); same reviewers |
| | `/api/v1/overtime/me` | GET | `overtime.self` | Caller's requests |
| | `/api/v1/overtime/me` | POST | `overtime.self` | Ask for overtime (`overtimeDate`, `startTime`, `endTime`, `reason`) |
| | `/api/v1/overtime/me/{id}/cancel` | POST | `overtime.self` | Cancel own pending request |
| | `/api/v1/overtime/register` | GET | `payroll.view` | Approved overtime worked in `month`/`year` by employee, with hours and amount paid by payroll (and in which month), hours awaiting payroll and pending requests (module `OVERTIME`) |
| | `/api/v1/overtime/register/export` | GET | `payroll.view` | The same register as a CSV file, one line per request (module `OVERTIME`) |
| **Shifts & Rosters** | `/api/v1/shifts` | GET | `shifts.view` | List shift definitions |
| | `/api/v1/shifts/{id}` | GET | `shifts.view` | Get shift details |
| | `/api/v1/shifts` | POST | `shifts.manage` | Create shift definition (optional `halfDayHours`, `fullDayHours`) |
| | `/api/v1/shifts/{id}` | PUT | `shifts.manage` | Update shift (optional `halfDayHours`, `fullDayHours`) |
| | `/api/v1/shifts/{id}` | DELETE | `shifts.manage` | Delete shift |
| | `/api/v1/shifts/roster` | GET | `shifts.view` | Get monthly shift roster |
| | `/api/v1/shifts/roster/assign` | POST | `shifts.manage` | Assign rotational roster |
| | `/api/v1/shifts/roster/swap` | POST | `shifts.manage` | Swap employee shifts |
| | `/api/v1/shifts/swaps` | GET | `shifts.view` | Shift swap requests the caller sees (HR: all of the company); `status` filters; `canManage`, `canAsk`, `waitingForMe` |
| | `/api/v1/shifts/swaps/options` | GET | `shifts.view` | `date`: the caller's shift that day and colleagues on another shift, with the days allowed |
| | `/api/v1/shifts/swaps` | POST | `shifts.view` | An employee asks a colleague to swap on a day (`colleagueId`, `swapDate`, `reason`) |
| | `/api/v1/shifts/swaps/{id}/accept` · `/decline` | POST | `shifts.view` | The colleague answers (optional `note`) |
| | `/api/v1/shifts/swaps/{id}/approve` · `/reject` | POST | `shifts.manage` | HR decides; approving swaps both rosters for that day only |
| | `/api/v1/shifts/swaps/{id}/cancel` | POST | `shifts.view` | The requester withdraws an open swap |
| **Leave Management** | `/api/v1/leave/types` | GET | `leave.view` | List configured leave types |
| | `/api/v1/leave/types` | POST | `leave.manage` | Create leave type policy |
| | `/api/v1/leave/types/{id}` | PUT | `leave.manage` | Update leave type policy |
| | `/api/v1/leave/accrual/run` | POST | `leave.manage` | Credit the active company's monthly leave and carry unused days into this year now (also runs every six hours) |
| | `/api/v1/leave/encashments` | GET | `leave.apply` | Encashment requests (HR: the company's; others: their own); `status` filter |
| | `/api/v1/leave/encashments/options` | GET | `leave.apply` | The caller's encashable leave, what can be asked now and the pay per day |
| | `/api/v1/leave/encashments` | POST | `leave.apply` | Ask to encash days (`leaveTypeId`, `days`, `reason`); the days are held |
| | `/api/v1/leave/encashments/{id}/approve` · `/reject` | POST | `leave.manage` | Decide a pending request (`note`); approved days are paid by the next payroll |
| | `/api/v1/leave/encashments/{id}/cancel` | POST | `leave.apply` | Withdraw one's own pending request |
| | `/api/v1/leave/balances/{id}` | GET | `leave.view` | Get employee leave balances |
| | `/api/v1/leave/balances/{employeeId}/{leaveTypeId}` | PUT | `leave.manage` | Set an employee's allocated days for a year (not below days already used or pending) |
| | `/api/v1/leave/balances/me` | GET | Authenticated | Get caller's leave balance (one row per active leave type; types without a stored balance show the annual quota) |
| | `/api/v1/leave/requests` | GET | `leave.view` | List leave applications |
| | `/api/v1/leave/requests/mine` | GET | `leave.apply` | Caller's own leave applications |
| | `/api/v1/leave/requests` | POST | `leave.apply` | Submit leave application. The server counts the days, skipping the company's weekly offs (`WeeklyOffPolicy`; alternate Saturday = 2nd and 4th) and holidays; half day = 0.5. Pending or approved overlaps and ranges across years are refused. `employeeId` (apply for someone else) needs `leave.manage` |
| | `/api/v1/leave/requests/{id}/approve`| PATCH | `leave.approve` | Approve leave application (not your own; types with HR approval need two approvals) |
| | `/api/v1/leave/requests/{id}/reject` | PATCH | `leave.approve` | Reject leave application |
| | `/api/v1/leave/requests/{id}/cancel` | PATCH | `leave.apply` | Cancel leave application: the employee for their own pending leave or approved leave not yet started; approvers for any. Days go back to the balance |
| | `/api/v1/leave/calendar` | GET | `leave.view` | Leave calendar of the active company (`includePending` adds requests waiting for approval) |
| **Salary Structure** | `/api/v1/payroll/structures` | GET | `payroll.manage` | Salary structures of the active company, with their lines |
| | `/api/v1/payroll/structures/{id}` | GET | `payroll.manage` | One structure |
| | `/api/v1/payroll/structures` | POST | `payroll.manage` | Add a structure. Names are unique per company; line codes are unique and `BASIC` is reserved; percentages are at most 100; formula lines may use only lines worked out before them |
| | `/api/v1/payroll/structures/preview` | POST | `payroll.manage` | Work out lines (`monthlyBasic`, `components`) for a full month without saving: each line's amount, gross, deductions, net, PF wages and ESI wages |
| | `/api/v1/payroll/structures/{id}` | PUT | `payroll.manage` | Replace a structure's name and lines (payslips already worked out keep their amounts) |
| | `/api/v1/payroll/assign-structure` | POST | `payroll.manage` | Set an employee's salary (structure + monthly basic) from a date. The previous salary ends the day before. Refused before joining, after leaving, for another company's structure, or when a salary already starts on/after the date |
| | `/api/v1/payroll/structures/history/{employeeId}` | GET | `payroll.view` | Every salary of an employee, newest first |
| **Exits** (module `LIFECYCLE`) | `/api/v1/exits/me` | GET | `exits.self` | The caller's latest exit and whether they may resign or withdraw |
| | `/api/v1/exits/me` | POST | `exits.self` | Resign (`lastWorkingDay`, `reason`) |
| | `/api/v1/exits/me/withdraw` | POST | `exits.self` | Withdraw one's resignation before HR accepts it |
| | `/api/v1/exits` | GET | `exits.view` | The company's exits (`status`) with clearance, assets out and counts waiting and in clearance |
| | `/api/v1/exits/candidates` | GET | `exits.manage` | Employees HR may start an exit for |
| | `/api/v1/exits/{id}` | GET | `exits.view` | One exit |
| | `/api/v1/exits` | POST | `exits.manage` | Start an exit (`employeeId`, `type`, `lastWorkingDay`, `reason`), straight into clearance |
| | `/api/v1/exits/{id}/accept` | POST | `exits.manage` | Accept a resignation (`lastWorkingDay`, `note`) |
| | `/api/v1/exits/{id}/withdraw` | POST | `exits.manage` | Withdraw an exit in progress (`note`); the employee stays |
| | `/api/v1/exits/{id}/items/{itemId}` | PATCH | `exits.view` | Tick or untick a clearance step (`done`, `note`); finance only the finance step |
| | `/api/v1/exits/{id}/complete` | POST | `exits.manage` | Complete it: the employment ends on the last working day |
| **Salary revisions** (module `SALARY_REVISE`) | `/api/v1/salary-revisions` | GET | `salary.propose` | Revisions the caller sees (`status`, `employeeId`), with what the caller may do and how many wait for HR and finance |
| | `/api/v1/salary-revisions/options` | GET | `salary.propose` | Employees the caller may propose for, with today's salary, the structures, the earliest date allowed and `arrearsBefore` (earlier raises are paid as arrears) |
| | `/api/v1/salary-revisions` | POST | `salary.propose` | Propose a revision (`employeeId`, `kind`, `value`, `effectiveFrom`, `reason`, `newStructureId`) |
| | `/api/v1/salary-revisions/{id}/forward` | POST | `salary.review` | HR sends it to finance (`note`) |
| | `/api/v1/salary-revisions/{id}/approve` | POST | `salary.manage` | Finance approves; the new salary applies from its date (`note`); months already paid get arrears, paid by the next payroll |
| | `/api/v1/salary-revisions/{id}/reject` | POST | `salary.propose` | HR or finance rejects it, at their step (`reason`) |
| | `/api/v1/salary-revisions/{id}/cancel` | POST | `salary.propose` | The proposer withdraws it |
| **Payheads** | `/api/v1/payheads` | GET | `payroll.manage` | The active company's payheads with how many structures use each and the number of usual payheads missing |
| | `/api/v1/payheads` | POST | `payroll.manage` | Add a payhead (`calculationType` 4 with a `formula`; `isPfWage` and `isEsiWage` for earnings) |
| | `/api/v1/payheads/defaults` | POST | `payroll.manage` | Add the usual payheads the company does not have |
| | `/api/v1/payheads/{id}` | PUT | `payroll.manage` | Change a payhead (the code only while no structure uses it) |
| | `/api/v1/payheads/{id}/active` | PATCH | `payroll.manage` | Offer it for new structures, or stop (`isActive`) |
| | `/api/v1/payheads/{id}` | DELETE | `payroll.manage` | Remove a payhead no structure uses |
| **Loans & Advances** | `/api/v1/loans` | GET | `loans.view` | List the company's loans (status filter, search) |
| | `/api/v1/loans/{id}` | GET | `loans.view` | Loan with its repayment schedule |
| | `/api/v1/loans/me` | GET | `loans.apply` | Caller's loans with schedules |
| | `/api/v1/loans/me` | POST | `loans.apply` | Ask for a loan or advance (`loanType`, `principalAmount` ≤ 10,00,000, `tenureMonths` 1–60, `reason`) |
| | `/api/v1/loans/{id}/approve` | POST | `loans.approve` | Approve with `disbursementDate` (1 month before to 6 months after the request); builds the schedule |
| | `/api/v1/loans/{id}/reject` | POST | `loans.approve` | Reject with `reason` |
| | `/api/v1/loans/{id}/settle` | POST | `loans.approve` | Close an active loan early (`kind` 1 paid off / 2 written off, `settledOn` from the payout date to today, `note`); payroll stops deducting it. Not one's own loan; the loan's company must be active |
| **Expenses** | `/api/v1/expenses` | GET | `expenses.view` | Claims the caller reviews (finance: all; manager: direct reports), with `canManagerApprove` / `canFinanceApprove` / `canReject` |
| | `/api/v1/expenses/{id}` | GET | `expenses.view` | One claim the caller may see |
| | `/api/v1/expenses/me` | GET | `expenses.submit` | Caller's claims |
| | `/api/v1/expenses/me` | POST | `expenses.submit` | Submit a claim (multipart: `category`, `expenseDate`, `amount` ≤ 5,00,000, `merchantName`, `description`, optional `receipt` file) |
| | `/api/v1/expenses/{id}/receipt` | GET | Authenticated (claimant, their manager, finance) | Receipt file |
| | `/api/v1/expenses/{id}/approve` | POST | `expenses.approve` | Reporting manager approves |
| | `/api/v1/expenses/{id}/finance-approve` | POST | `expenses.finance` | Finance approves for payment in the next payroll |
| | `/api/v1/expenses/{id}/reject` | POST | `expenses.view` (+ manager or finance rule) | Reject with `reason` |
| **Field GPS & Visits** | `/api/v1/field/me` | GET | `field.track` | My field day (`date`): visits, open visit, route, km |
| | `/api/v1/field/visits` | POST | `field.track` | Check in at a client (own; one open visit at a time) |
| | `/api/v1/field/visits/{id}/check-out` | POST | `field.track` | Check out of own open visit with notes |
| | `/api/v1/field/pings` | POST | `field.track` | Send up to 100 own locations |
| | `/api/v1/field/visits/{id}/files` | POST | `field.track` | Add the client's signature (multipart: `kind` 1, PNG, `signedBy`) or a photo (`kind` 2, JPG/PNG/WEBP) to one's own visit, open or checked out today |
| | `/api/v1/field/visits/{id}/files/{fileId}` | DELETE | `field.track` | Remove the signature or a photo from one's own visit while it may change |
| | `/api/v1/field/visits/{id}/files/{fileId}` | GET | Authenticated (who may see the visit) | Open the signature or a photo |
| | `/api/v1/field/board` | GET | `field.view` | Who is out on a day (`date`); `field.manage` everyone, else direct reports |
| | `/api/v1/field/days/{employeeId}` | GET | `field.view` | One person's day, when visible to the caller |
| | `/api/v1/field/visits` | GET | `field.view` | Visits between dates (at most 92 days), search, page, total km |
| | `/api/v1/field/travel-allowance` | GET | `field.view` | A month's (`year`, `month`) travel allowance by person with claims; `field.manage` everyone, else direct reports |
| | `/api/v1/field/travel-allowance/export` | GET | `field.view` | The same month as an Excel file |
| | `/api/v1/field/travel-allowance/mine` | GET | `field.track` | Own month: visits, km, allowance, claim, whether it can be claimed |
| | `/api/v1/field/travel-allowance/mine/claim` | POST | `field.track` | Claim a finished month as a Travel expense claim (`{year, month}`) |
| **Payroll Processing**| `/api/v1/payroll/runs` | GET | `payroll.view` | Runs of the active company, newest month first, with payslip counts |
| | `/api/v1/payroll/runs` | POST | `payroll.manage` | Calculate a month (not a future one). Everyone employed in the month with a salary gets a payslip; basic and fixed earnings are prorated for joining/leaving mid-month. A calculated or cancelled month is recalculated; an approved or paid month is refused. Returns `employeesWithoutSalary` |
| | `/api/v1/payroll/runs/off-cycle` | POST | `payroll.manage` | Add an off-cycle adjustment run correcting an approved or paid month (payslips from the lines entered) |
| | `/api/v1/payroll/consolidated` | GET | `payroll.view` | Payroll cost of every company the user may see, month by month (`from`, `to` as yyyy-MM; default April to this month): approved and paid runs only, with employer PF and ESI, runs not approved counted |
| | `/api/v1/payroll/approval-levels` | GET | `payroll.view` | The active company's payroll approval levels and the roles that may sign one |
| | `/api/v1/payroll/approval-levels` | PUT | `settings.manage` | Set the levels in order (`levels`: name and roleId; at most 5; empty removes them) |
| | `/api/v1/payroll/runs/{id}/approvals` | GET | `payroll.view` | Where a run stands in the chain, what the caller may do, and its history |
| | `/api/v1/payroll/runs/{id}/send-back` | POST | `payroll.approve` | Send a calculated run back with a reason (caller holds a level's role); signatures are cleared |
| | `/api/v1/payroll/runs/{id}/process` | POST | `payroll.process` | Calculate a run again (not once approved) |
| | `/api/v1/payroll/runs/{id}` | GET | `payroll.view` | Run with its payslips and lines |
| | `/api/v1/payroll/runs/{id}/approve` | POST | `payroll.approve` | Approve a calculated run with payslips. Employees see their payslips from now |
| | `/api/v1/payroll/runs/{id}/disburse` | POST | `payroll.disburse` | Mark an approved run and its payslips as paid |
| | `/api/v1/payroll/runs/{id}/cancel` | POST | `payroll.manage` | Cancel a run that is not paid; the month can then be run again *(new)* |
| | `/api/v1/payroll/runs/{id}/payslips/{empId}`| GET | `payroll.view` | One employee's payslip in a run |
| | `/api/v1/payroll/runs/{id}/payslips/zip` | GET | `payroll.export` | Every payslip of an approved or paid run as print-ready HTML pages and PDFs with an index, in a ZIP |
| | `/api/v1/payroll/runs/{id}/payslips/{empId}/pdf` | GET | `payroll.view` | One employee's payslip of an approved or paid run as a PDF |
| | `/api/v1/payroll/payslips/{id}` | GET | `payroll.view` | One payslip |
| | `/api/v1/payroll/runs/{id}/disbursement`| GET | `payroll.export` | Bank transfer rows of an approved or paid run (primary bank account per employee; `missingBankDetails` counts the gaps). The portal turns it into a CSV |
| | `/api/v1/payroll/my-payslips?year=` | GET | `payroll.self` | The caller's payslips of approved and paid runs |
| | `/api/v1/payroll/my-payslips/{payslipId}/pdf` | GET | `payroll.self` | One of the caller's own released payslips as a PDF |
| **Statutory Compliance**| `/api/v1/compliance/summary` | GET | `compliance.view` | Monthly statutory summary |
| | `/api/v1/compliance/epf/ecr` | GET | `compliance.export` | Export EPF ECR text file |
| | `/api/v1/compliance/esic/monthly-return` | GET | `compliance.export` | Export ESIC monthly return |
| | `/api/v1/compliance/pt/return` | GET | `compliance.export` | Export PT register |
| | `/api/v1/compliance/declarations` | GET | `compliance.view` | List investment declarations (tax year, status, search) |
| | `/api/v1/compliance/declarations/{id}/verify` · `/reject` | POST | `compliance.manage` | Verify or send back a declaration |
| | `/api/v1/compliance/declarations/mine` | GET, PUT | `payroll.self` | Own declaration |
| | `/api/v1/compliance/declarations/mine/proofs` | POST (multipart) | `payroll.self` | Upload a proof for a declared section |
| | `/api/v1/compliance/declarations/mine/proofs/{proofId}` | DELETE | `payroll.self` | Take back an unchecked proof |
| | `/api/v1/compliance/declarations/mine/proofs/{proofId}/file` | GET | `payroll.self` | Own proof file |
| | `/api/v1/compliance/declarations/{id}/proofs/{proofId}/file` | GET | `compliance.view` | A proof file |
| | `/api/v1/compliance/declarations/{id}/proofs/{proofId}/verify` · `/reject` | POST | `compliance.manage` | Check a proof (a reason to reject) |
| | `/api/v1/compliance/declarations/{id}/proofs/close` · `/reopen` | POST | `compliance.manage` | Close or reopen proof checking |
| | `/api/v1/compliance/tds-statement/{employeeId}` | GET | `compliance.view` | Yearly salary and TDS statement |
| | `/api/v1/compliance/gratuity` | GET | `compliance.view` | Gratuity provision on `asOf` (default today): service, counted years, basic, amount and whether payable, per employee |
| | `/api/v1/compliance/bonus` | GET | `compliance.view` | Statutory bonus for `financialYear` at `rate` (8.33 to 20) from approved payslips, per employee |
| | `/api/v1/compliance/tds-statement/mine` | GET | `payroll.self` | Own TDS statement |
| | `/api/v1/employees/{id}/statutory-ids` | PUT | `employees.update` | Set PAN, UAN, ESIC number |
| **Assets** (module `ASSETS`) | `/api/v1/assets` | GET | `assets.view` | Company assets (`status`, `category`, `employeeId` = current holder, `searchTerm` on tag, name, serial or holder) with counts by status |
| | `/api/v1/assets/categories` | GET | `assets.view` | Categories in use |
| | `/api/v1/assets/{id}` | GET | `assets.view` | Asset with its hand-over history |
| | `/api/v1/assets` | POST | `assets.manage` | Register (`name`, `assetTag`, `category`, optional `serialNumber`, `purchaseCost`, `purchaseDate`, `notes`) |
| | `/api/v1/assets/{id}` | PUT | `assets.manage` | Change details |
| | `/api/v1/assets/{id}/assign` | POST | `assets.manage` | Hand over (`employeeId`, `assignedDate`, `notes`) |
| | `/api/v1/assets/{id}/return` | POST | `assets.manage` | Take back (`returnedDate`, `condition`, `needsRepair`) |
| | `/api/v1/assets/{id}/repair` | POST | `assets.manage` | Send for repair (`sentDate`, `issue`, optional `vendor`); opens a repair record |
| | `/api/v1/assets/{id}/repaired` | POST | `assets.manage` | Back from repair into stock (`returnedDate`, optional `vendor`, `cost`, `notes`) |
| | `/api/v1/assets/{id}/retire` | POST | `assets.manage` | Retire; an open repair is closed as written off |
| | `/api/v1/assets/repairs` | GET | `assets.view` | Repair log: `openOnly`, `year`; items with their asset, `openCount`, `totalCost` |
| | `/api/v1/assets/me` | GET | `assets.self` | Caller's assets, current and returned |
| **Tasks** (module `TASKS`) | `/api/v1/tasks` | GET | `tasks.create` | Team tasks (reports' and given by the caller; all for `tasks.manage`): `status`, `openOnly`, `overdueOnly`, `priority`, `assigneeId`, `searchTerm` on title or employee; counts open, in review, overdue |
| | `/api/v1/tasks/me?view=1\|2` | GET | `tasks.view` | Tasks given to the caller (1) or given by the caller to others (2) |
| | `/api/v1/tasks/{id}` | GET | `tasks.view` | Task with comments and activity, if the caller may see it |
| | `/api/v1/tasks` | POST | `tasks.view` | New task (`title`, `description`, `priority`, `dueDate`, `assigneeId` empty for self) |
| | `/api/v1/tasks/{id}` | PUT | `tasks.view` | Edit or reassign (giver or HR; own tasks by their owner) |
| | `/api/v1/tasks/{id}/start` · `/pause` · `/submit` · `/complete` · `/send-back` · `/reopen` · `/cancel` | POST | `tasks.view` | Move the task (`comment` optional; required to send back); refused when not allowed for the caller |
| | `/api/v1/tasks/{id}/comments` | POST | `tasks.view` | Add a comment (`body`) |
| **Performance** (module `PERFORMANCE`) | `/api/v1/performance/cycles` | GET | `performance.manage` | Review cycles with counts by step |
| | `/api/v1/performance/cycles/{id}` | GET | `performance.manage` | Cycle with its reviews |
| | `/api/v1/performance/cycles` · `/{id}` | POST · PUT | `performance.manage` | Open or edit a cycle (`name`, `periodStart`, `periodEnd`, `dueDate`) |
| | `/api/v1/performance/cycles/{id}/participants` | POST | `performance.manage` | Add `everyone` or `employeeIds` |
| | `/api/v1/performance/cycles/{id}/close` | POST | `performance.manage` | Close (every review must be final) |
| | `/api/v1/performance/appraisals` | GET | `performance.view` | Reviews the caller writes (all for HR): `cycleId`, `status`, `searchTerm` |
| | `/api/v1/performance/appraisals/me` · `/{id}` | GET | `performance.self` | Own reviews; one review if the caller may see it |
| | `/api/v1/performance/appraisals/{id}/self-review` · `/manager-review` | POST | `performance.self` | Rate (`rating` 1–5, `comments`); refused when not the caller's step |
| | `/api/v1/performance/appraisals/{id}/finalize` · `/skip-self-review` · `/return-to-manager` | POST | `performance.manage` | Sign off, skip the self review, return to the manager |
| | `/api/v1/performance/appraisals/{id}/reviewer` · `/{id}` | PUT · DELETE | `performance.manage` | Change the reviewer; remove an unfinished review |
| | `/api/v1/performance/goals/me` · `/goals` | GET | `performance.self` · `performance.view` | Own goals; team goals (reports', all for HR) with `status`, `searchTerm` |
| | `/api/v1/performance/goals` · `/{id}` | POST · PUT | `performance.self` | Set a goal (`employeeId` empty for self) or edit it |
| | `/api/v1/performance/goals/{id}/progress` · `/cancel` | POST | `performance.self` | Update progress (`progress`, `note`); cancel |
| **Helpdesk** (module `HELPDESK`) | `/api/v1/helpdesk/tickets` | GET | `helpdesk.manage` | Company queue: `status`, `openOnly`, `unassignedOnly`, `mineOnly`, `category`, `priority`, `assigneeId`, `searchTerm` on number, subject or employee; counts unassigned, open, with me |
| | `/api/v1/helpdesk/tickets/me?view=1\|2` | GET | `helpdesk.view` | Tickets the caller raised (1) or was given to handle (2) |
| | `/api/v1/helpdesk/tickets/{id}` | GET | `helpdesk.view` | Ticket with its thread, if the caller raised, handles or works the queue; internal notes only for those handling it |
| | `/api/v1/helpdesk/tickets` | POST | `helpdesk.create` | Raise a ticket for the caller's employee record (`category`, `priority`, `subject`, `description`); number `TKT-yyyy-nnnn` per company |
| | `/api/v1/helpdesk/tickets/{id}` | PUT | `helpdesk.view` | Change `category` and `priority` (those handling it) |
| | `/api/v1/helpdesk/tickets/{id}/assign` | POST | `helpdesk.view` | Give to an employee of the company (`assigneeId`, agents only) or take it (empty body); never to the raiser |
| | `/api/v1/helpdesk/tickets/{id}/start` · `/resolve` · `/reopen` · `/close` | POST | `helpdesk.view` | Move the ticket (`comment`: required to resolve and reopen); close confirms a resolution or withdraws an open ticket |
| | `/api/v1/helpdesk/tickets/{id}/comments` | POST | `helpdesk.view` | Reply (`body`), or internal note (`internal: true`, those handling it) |
| **Documents Hub** (module `DOCUMENTS`) | `/api/v1/documents` | GET · POST | `documents.view` · Signed in (actor decides) | Documents (`employeeId`, `companyOnly`, `category`, `status`, `expiry`, `searchTerm`, with counts for `documents.manage`; others get the shared company documents only); upload (multipart: `employeeId`, `title`, `category`, `issueDate`, `expiryDate`, `isShared`, `file`; HR for anyone or the company, an employee for themselves) |
| | `/api/v1/documents/{id}` | GET · PUT · DELETE | Signed in (actor decides) | One document with the caller's actions; change the details; delete (soft) |
| | `/api/v1/documents/{id}/file` | GET · POST | Signed in (actor decides) | Download the file (streamed through the API); upload a new file (multipart `file`) |
| | `/api/v1/documents/{id}/verify` · `/reject` | POST | `documents.manage` | Verify; send back with a `reason` |
| | `/api/v1/documents/me` · `/employee/{employeeId}` | GET | Signed in (actor decides) | The caller's documents; an employee's documents (HR or themselves), with whether the caller may upload |
| **Policies** (module `POLICIES`) | `/api/v1/policies` | GET · POST | `policies.view` · `policies.manage` | Policies (`status`, `category`, `searchTerm`, `toAcknowledge`, with counts; only published ones without `policies.manage`); create a policy with its first draft |
| | `/api/v1/policies/{id}` | GET · PUT · DELETE | `policies.view` · `policies.manage` | One policy with the version in force, draft, history and the caller's actions; change the details; delete a never-published draft |
| | `/api/v1/policies/{id}/publish` · `/archive` · `/restore` | POST | `policies.manage` | Publish the draft; archive; restore |
| | `/api/v1/policies/{id}/acknowledge` | POST | `policies.view` | The caller confirms `versionNumber` (the version in force) |
| | `/api/v1/policies/{id}/acknowledgments` | GET | `policies.manage` | Who acknowledged the version in force (`filter`, `departmentId`, `searchTerm`, paged) |
| | `/api/v1/policies/{id}/versions` · `/versions/{versionId}` | POST · GET | `policies.manage` · `policies.view` | Start a new version; read one version |
| | `/api/v1/policies/{id}/draft` · `/draft/file` | PUT · DELETE · POST | `policies.manage` | Save or discard the draft; attach (multipart `file`) or remove the draft's file |
| | `/api/v1/policies/versions/{versionId}/file` | GET | `policies.view` | Download a version's file (streamed through the API) |
| **Notifications** (module `NOTIFICATIONS`, every plan) | `/api/v1/notifications` | GET | Authenticated | The caller's own notifications, newest first: `unreadOnly`, `pageNumber`, `pageSize` (≤ 50); returns the page and `unreadCount` |
| | `/api/v1/notifications/unread-count` | GET | Authenticated | The caller's unread count, for the bell |
| | `/api/v1/notifications/{id}/read` | PATCH | Authenticated | Mark one of the caller's notifications read (anyone else's is not found) |
| | `/api/v1/notifications/read-all` | PATCH | Authenticated | Mark all of the caller's notifications read |
| | `/api/v1/notifications/reminders/run` | POST | `settings.manage` | Send the active company's due reminders now (missed punches of yesterday, expiring documents); each is sent once, as by the hourly job |
| **Announcements** (module `NOTIFICATIONS`) | `/api/v1/announcements` | GET | `announcements.manage` | The active company's announcements, paged, past ones included, the latest start first |
| | `/api/v1/announcements` | POST | `announcements.manage` | Post one: `{title, body, branchId, startsOn, endsOn, isPinned}` |
| | `/api/v1/announcements/{uuid}` | PUT | `announcements.manage` | Change one (same body) |
| | `/api/v1/announcements/{uuid}` | DELETE | `announcements.manage` | Delete one (soft) |
| | `/api/v1/announcements/current` | GET | Authenticated | The caller's current ones: company-wide and their branch's, pinned first, at most 10 |
| **Employee dashboard** (module `REPORTS`) | `/api/v1/dashboard/me` | GET | Authenticated | The caller's latest payslip and their own waiting requests |
| | `/api/v1/dashboard/me/people` | GET | Authenticated | Birthdays and work anniversaries (30 days), next 5 holidays, who is out today, own last 5 leave requests, current announcements |
| **Email** (module `NOTIFICATIONS`) | `/api/v1/emails/settings` | GET | `settings.manage` | The active company's sender name and reply-to (null: the default), the defaults and how mail leaves this Workora (`Smtp`, `Pickup`, `Log`) |
| | `/api/v1/emails/settings` | PUT | `settings.manage` | Set `fromName` (150) and `replyTo` (an address); empty for the default |
| | `/api/v1/emails/test` | POST | `settings.manage` | Queue a test email from the company to the caller |
| | `/api/v1/emails/templates` | GET | `settings.manage` | The emails the company may word (3 offer letter, 4 notification): wording now, Workora's wording, placeholders, whether `{{link}}` is required |
| | `/api/v1/emails/templates/{kind}` | PUT | `settings.manage` | Save the company's `subject` (200) and plain-text `body` (5000); only known placeholders; the offer keeps `{{link}}` |
| | `/api/v1/emails/templates/{kind}` | DELETE | `settings.manage` | Back to Workora's wording |
| | `/api/v1/emails/templates/{kind}/preview` | POST | `settings.manage` | The wording filled with sample values: subject, HTML, text, sender |
| | `/api/v1/emails` | GET | `settings.manage` | The company's emails, newest first, without text: `status` (1 waiting, 2 sent, 3 failed), `searchTerm` (address, name, subject), page (size up to 100) |
| | `/api/v1/emails/{id}/retry` | POST | `settings.manage` | Send a failed email again |
| **Workora AI** (module `WORKORA_AI`, Enterprise plan) | `/api/v1/ai/options` | GET | Authenticated | Topics the caller may ask about (plan + the matching API permission) and whether Claude answers |
| | `/api/v1/ai/ask` | POST | Authenticated | Answer a question from the caller's own data: `question` (≤ 1,000 characters) and, for Claude, up to 10 earlier messages (`history`) |
| **Reports** (module `REPORTS`, every plan) | `/api/v1/reports/options` | GET | `reports.view` | What the caller sees: team only, payroll, export, all companies |
| | `/api/v1/reports/headcount` | GET | `reports.view` | People in place today by status, department, branch, gender, employment type (and company); 12-month trend (`allCompanies`) |
| | `/api/v1/reports/attrition` | GET | `reports.view` | Leavers of a `year` over average headcount, by month, department (and company), with the leavers |
| | `/api/v1/reports/leave` | GET | `reports.view` | Approved days against days allocated in a `year`, by leave type, department, month (and company) |
| | `/api/v1/reports/attendance` | GET | `reports.view` | Attendance of a `year`/`month` by department (and company) |
| | `/api/v1/reports/builder/options` | GET | `reports.view` | Data sets and columns the caller may use, their saved and shared reports, whether they may export, the scope and the limits |
| | `/api/v1/reports/builder/run` | POST | `reports.view` | Runs a `definition` (data set, columns, period, filters, group, sort; `allCompanies`): the first 200 rows and the total |
| | `/api/v1/reports/builder/export` | POST | `reports.export` | The same report, every row, as an .xlsx file (`name` gives the file name) |
| | `/api/v1/reports/builder/saved` | POST | `reports.view` | Saves a report (`name`, `isShared`, `definition`) |
| | `/api/v1/reports/builder/saved/{id}` | PUT, DELETE | `reports.view` | The owner changes or deletes a saved report |
| | `/api/v1/reports/payroll` | GET | `reports.view` + `payroll.view` | Approved payroll of the last `months` (1–24), latest month by department |
| | `/api/v1/reports/{kind}/export` | GET | `reports.export` | The report as an .xlsx file (`headcount`, `attrition`, `leave`, `attendance`, `payroll`; same choices) |
| **Settings** | `/api/v1/settings` | GET | `settings.view` | The active company's settings in groups, each with its value, usual value (the platform default, else the built-in one) and bounds, and `canManage` |
| | `/api/v1/settings` | PUT | `settings.manage` | Save settings (`values: [{key, value}]`; a null value goes back to the usual value); all or none |
| **Audit Logs** | `/api/v1/audit-logs` | GET | `audit.view` | Page of the organization's audit entries (`from`, `to`, `entityName`, `entityId`, `action`, `userId`, `searchTerm`, `currentCompanyOnly`, page) with the changed fields |
| | `/api/v1/audit-logs/{id}` | GET | `audit.view` | One entry |
| | `/api/v1/audit-logs/options` | GET | `audit.view` | Record kinds, actions and people for the filters |
| | `/api/v1/audit-logs/history/{entityName}/{entityId}` | GET | `audit.view` | One record's history (at most 200) |
| | `/api/v1/audit-logs/export` | GET | `audit.view` | The matching entries as Excel (at most 10,000) |
| | `/api/v1/audit-logs/sign-ins` | GET | `audit.view` | Page of sign-in attempts (`from`, `to`, `success`, `searchTerm`) with the failed count |
| | `/api/v1/audit-logs/retention` | GET | `audit.view` | Keep period and its range, `archiveBefore`, `oldestEntry`, `dueMonths`, the archives, and `canManage` |
| | `/api/v1/audit-logs/retention` | PUT | `tenant.manage` | Owner sets `keepMonths` (12 to 96); recorded in the audit trail |
| | `/api/v1/audit-logs/archives/run` | POST | `tenant.manage` | Archives every due month now (otherwise nightly) |
| | `/api/v1/audit-logs/archives/{id}/download` | GET | `audit.view` | One archive's zip, refused if its SHA-256 no longer matches |
| **Training** (module `PERFORMANCE`) | `/api/v1/training/programs` | GET · POST | `training.view` · `training.manage` | Programs (`status`, `category`, `upcomingOnly`, `searchTerm`, with counts; drafts only for `training.manage`); create a draft (`title`, `description`, `category`, `mode`, `trainerName`, `location`, `startDate`, `endDate`, `capacity`, `allowSelfEnrol`) |
| | `/api/v1/training/programs/{id}` | GET · PUT | Signed in (actor decides) · `training.manage` | One program with the seats the caller may see and their actions; change a draft or open program |
| | `/api/v1/training/programs/{id}/publish` · `/complete` · `/cancel` | POST | `training.manage` | Announce; mark as held (once started); cancel with a `reason` |
| | `/api/v1/training/programs/{id}/nominees` | GET | Signed in (actor decides) | Whom the caller may nominate (`search`; anyone for HR, their reports for a manager) |
| | `/api/v1/training/programs/{id}/nominate` | POST | Signed in (actor decides) | Nominate `employeeIds` and/or a `departmentId` (department for HR only) |
| | `/api/v1/training/programs/{id}/enrol` | POST | Signed in (actor decides) | Sign the caller up |
| | `/api/v1/training/enrollments/{enrollmentId}/withdraw` | POST | Signed in (actor decides) | Give up a seat |
| | `/api/v1/training/enrollments/{enrollmentId}/outcome` | POST | `training.manage` | `completed` and an optional `score` 0–100 |
| | `/api/v1/training/enrollments/{enrollmentId}/feedback` | POST | Signed in (actor decides) | The employee's `rating` 1–5 and optional `comment`, once |
| | `/api/v1/training/me` · `/employee/{employeeId}` | GET | Signed in (actor decides) | The caller's records and open sign-ups; an employee's history (HR, their manager, themselves) |

---

## 15. Security Architecture & OWASP API Top 10 Mitigation

Direct alignment with FRD Section 8.1 (`NFR-SEC.1` to `NFR-SEC.10`):

| OWASP API Security Risk | FRD ID | Architectural Mitigation Strategy in Workora |
|---|---|---|
| **API1: Broken Object Level Auth (BOLA)** | `NFR-SEC.1` | Four tenancy layers (§6.4): **L1** handlers never accept `TenantId`, validate any `companyUuid` against `AllowedCompanyIds`, load every FK through the filtered context and return 404 on cross-tenant access; **L2** EF Core named filters `Tenant` + `Company` + `SoftDelete` on every scoped entity; **L3** `TenantStampingInterceptor` stamps/guards `tenant_id`/`company_id` on write; **L4** PostgreSQL RLS (`app.tenant_id`, Phase P5). Only Uuids are exposed (no enumerable ids). Self-service handlers additionally verify ownership (`employee.UserId == currentUser`) or elevated permissions. Verified by AC-MT-01…07. |
| **API2: Broken Authentication** | `NFR-SEC.2` | Short-lived JWTs (15 min), cryptographically hashed refresh tokens (SHA-256) rotated on every use, account lockout after 5 consecutive failures, and BCrypt (work factor 12) password hashing. |
| **API3: Broken Object Property Level Auth** | `NFR-SEC.3` | Strict DTO projections via AutoMapper; endpoints never expose raw domain entities or accept mass-assignment fields (e.g., `is_admin`, `salary`). |
| **API4: Unrestricted Resource Consumption** | `NFR-SEC.4` | ASP.NET Core rate limiting partitioned per **tenant** for authenticated APIs (one tenant cannot starve others) and per IP for anonymous endpoints, mandatory pagination (`pageSize` max capped at 100), and max file upload limits (10MB). |
| **API5: Broken Function Level Auth (BFLA)** | `NFR-SEC.5` | Declarative `[Authorize(Policy = "{module}.{action}")]` on all endpoints plus `[RequiresModule]` licence check; platform permissions (`superadmin.*`) can never be assigned to tenant roles; support mode is read-only unless `superadmin.tenant.write` + `X-Support-Reason`. |
| **API6: Unrestricted Access to Sensitive Flows** | `NFR-SEC.6` | Application-level locking on payroll execution (a PostgreSQL advisory lock per company), offer letter 7-day TTL expiry, and step-up verification on bank-detail updates. |
| **API7: Server-Side Request Forgery (SSRF)** | `NFR-SEC.7` | API does not fetch external client-supplied URLs; all webhook integrations use strictly whitelisted endpoints. |
| **API8: Security Misconfiguration** | `NFR-SEC.8` | Tenant override headers from tenant users are ignored and logged; Swagger UI disabled in Production; CORS locked down to configured client origins; security headers (`HSTS`, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`) enforced. |
| **API9: Improper Inventory Management** | `NFR-SEC.9` | Clean URL versioning (`/api/v1/`); legacy APIs deprecated with formal `Sunset` headers. |
| **API10: Unsafe Consumption of APIs** | `NFR-SEC.10` | Outbound SMTP, SMS, and Azure Service Bus calls utilize Polly retry policies with exponential backoff and circuit breakers. |

---

## 16. Caching, Logging, Exception Handling & Observability

### 16.1 Data Isolation & PII Protection (FRD NFR-DATA)
- **Data Isolation (`NFR-DATA.1`)**: Shared database, shared schema; `tenant_id` on every tenant row; EF Core 10 named filters + stamping interceptor now, PostgreSQL RLS in Phase P5 (§6.4). Zero cross-tenant data leakage is a Severity-1 release-blocking defect.
- **PII Protection (`NFR-DATA.2`)**: Bank accounts, IFSC, Aadhaar, and PAN are stripped from the request log. They are encrypted at rest with AES-256-GCM (see the as-built note under `FR-13.3`).
- **Auditability (`NFR-DATA.3`)**: Every create, update, delete, approve, finalize, login, company switch and support-mode access writes an immutable audit entry capturing `tenant_id`, `company_id`, actor, `impersonated_by_user_id`, timestamp, entity diffs and client IP.

### 16.2 Performance SLAs (FRD NFR-PERF)
- **Payroll Batch Performance (`NFR-PERF.1`)**: Monthly payroll runs for up to 5,000 employees execute within an acceptable batch processing window with a PostgreSQL advisory lock per company (`PayrollRunLock`) to prevent concurrent double-runs.
- **API Responsiveness (`NFR-PERF.2`)**: Paginated list endpoints return within $<250\text{ ms}$ under normal load; hot reference data (permissions, holiday calendars, weekly-off policies) is cached in-process (`IMemoryCache`).

### 16.3 High Availability & Observability (FRD NFR-AVAIL, NFR-OBS)
- **Availability (`NFR-AVAIL.1`)**: Core API and PostgreSQL Flexible Server run on zone-redundant, autoscaled managed Azure infrastructure with automated point-in-time backups.
- **Structured Logging (`NFR-OBS.1`)**: NLog (`nlog.config`). `UserContextMiddleware` pushes `UserId` today; after Phase P2 it also pushes `TenantId`, `CompanyId` and `SupportMode` into `ScopeContext`, so every log line carries them, plus `CorrelationId`, `ClientIp` and `MachineName`.

### 16.4 Tenant-Aware Infrastructure (spec §10)

| Concern | Rule |
|---|---|
| **Cache keys** | `ICacheService` prefixes every key with `t:{tenantUuid}:` when `ITenantContext.HasTenant`; platform keys use `p:`. Tenant snapshot `tenant:{uuid}` (status, plan, seat/company limit, effective modules, TTL 5 min) and `t:{tid}:user:{uid}:companies` are evicted on change. |
| **File storage (Cloudinary)** | Folder `tenants/{tenantUuid}/companies/{companyUuid}/{module}/{yyyy}/{MM}/{fileUuid}.{ext}`. Downloads go through the API, which loads the record through the filters and returns a short-lived signed URL. |
| **Background jobs** | Payload carries `TenantId` (+ `CompanyId`). The runner calls `ITenantContextSetter.Set(...)` before the handler. Platform-wide jobs (accrual, expiry alerts) iterate tenants and open one scope per tenant — never one query across tenants. Jobs: `TenantDataExportJob`, `TenantPurgeJob`, trial/grace expiry job. |
| **Domain events** | `IDomainEvent` carries `TenantId`; out-of-process (future bus) events carry it as a header. |
| **Email** | From-name = company display name; reply-to = company HR email; per-tenant template overrides via `system_settings`. |
| **Rate limiting** | Partition = `tenantUuid` (authenticated) / client IP (anonymous). |
| **Reports / exports** | Run inside tenant context; file names prefixed with company code. |
| **Biometric devices** | Device API key maps to `(tenant_id, company_id, branch_id)`; the push endpoint sets the tenant context from the device record. |

---

## 17. Cloud Infrastructure, Azure Deployment & Event Bus

```mermaid
graph TD
    Client[Web & Mobile Clients] --> AFD[Azure Front Door / WAF]
    AFD --> AppService[Azure App Service - Workora.API Containers]
    
    subgraph Compute_Tier
        AppService --> AKS[AKS Background Worker Nodes]
    end

    subgraph Data_Tier
        AppService --> Redis[Azure Cache for Redis]
        AKS --> Redis
        AppService --> PgDb[(Azure Database for PostgreSQL Flexible Server)]
        AKS --> PgDb
    end

    subgraph Messaging_Tier
        AppService --> ASB[Azure Service Bus - Topics & Subscriptions]
        ASB --> AKS
    end

    subgraph Storage_Tier
        AppService --> Blob[Azure Blob Storage - Encrypted Documents]
    end

    subgraph Observability
        AppService --> AppInsights[Azure Application Insights & Seq]
        AKS --> AppInsights
    end
```

- **Azure App Service (Web App for Containers)**: Hosts stateless `Workora.API` instances with autoscaling.
- **Azure Kubernetes Service (AKS)**: Hosts background workers running the Outbox Processor, Biometric device sync listeners, scheduled leave accruals, and bulk payslip PDF renderers.
- **Azure Database for PostgreSQL (Flexible Server)**: Zone-redundant high availability, automatic point-in-time backups, and SSD storage.
- **Database roles (multi-tenancy, Phase P5)**: `workora_app` — used by the API and tenant-scoped workers, subject to Row-Level Security; `workora_platform` — `BYPASSRLS`, used only by EF Core migrations, seeders, the tenant export/purge jobs and platform aggregate queries. Connection strings for each role are separate secrets. `TenantConnectionInterceptor` sets `app.tenant_id` on every opened connection.
- **Current hosting**: `backend/Dockerfile` + `docker-compose.yml` (API, PostgreSQL, Redis) for local and single-host deployments; the Azure topology above is the scale-out target.
- **Azure Service Bus**: Handles asynchronous Integration Events (e.g., `EmployeeTerminatedIntegrationEvent`, `PayrollApprovedIntegrationEvent`) decoupled via the transactional Outbox pattern.

---

## 18. Phased Implementation Roadmap

### 18.1 Multi-Tenancy Migration (precedes further module work)

The current code is single-company-in-practice (gap list G-01…G-16 in `MultiTenancy_Architecture.md` §15). Each phase is one PR series; the application stays deployable after every phase.

| Phase | Scope | Key work | Exit criteria |
|---|---|---|---|
| **P0** | Documentation | `MultiTenancy_Architecture.md`, FRD, this document, `CodeStructure.md`, logic doc aligned. | Docs merged. |
| **P1** | Schema foundation | Domain markers (`ITenantEntity`, `ITenantOptional`, `ICompanyScoped`); `Tenant`, `TenantSubscription`, `PlanModule`, `TenantModuleOverride`, `UserCompanyAccess`; nullable `tenant_id`/`company_id` columns; backfill — one tenant per existing company, rows stamped via parent joins, users linked via employee (no email-domain guessing, unlinked users reported); then `NOT NULL`. | Every tenant row has `tenant_id`; behaviour unchanged. |
| **P2** | Context & filters | `ITenantContext`, `TenantResolutionMiddleware`, JWT claims `tid`/`cid`/`utype`/`sv`, named filters, `TenantStampingInterceptor`; delete `TenantResolutionService` and per-handler company resolution. | AC-MT-01…07 green. |
| **P3** | Identity | `TenantAdmin` + platform roles, tenant custom roles, `user_company_access`, `/auth/switch-company`, `/auth/me` contract, tenant-scoped unique indexes, `{uuid}` routes. | AC-MT-08 green; Next.js company switcher live. |
| **P4** | Commercial | Tenant subscriptions, plan modules, `[RequiresModule]`, seat & company caps, lifecycle/status gate, full provisioning, support mode. | AC-MT-09…12 green. |
| **P5** | Hardening | Tenant-aware cache/files/jobs/logs, composite FKs, PostgreSQL RLS with `workora_app`/`workora_platform`, architecture tests, tenant export & purge jobs. | AC-MT-13…14 + architecture tests green; RLS on in staging. |

### 18.2 Functional Module Roadmap

Functional phases below run on top of the tenancy foundation: no new module ships on a table without `tenant_id` after P1.

```mermaid
gantt
    title Workora 360° HRMS Implementation Roadmap
    dateFormat  YYYY-MM-DD
    section Phase 1: Core HRMS
    Organization & Branch Setup       :done, p1_1, 2026-09-01, 30d
    Employee Master & User Roles      :done, p1_2, 2026-09-15, 30d
    Attendance (Web/GPS) & Shifts     :active, p1_3, 2026-10-01, 30d
    Leave Management & Balances       :active, p1_4, 2026-10-15, 30d
    section Phase 2: Payroll Engine
    Salary Templates & Payheads       :p2_1, 2026-11-01, 30d
    Statutory Engine (PF/ESIC/PT/TDS) :p2_2, 2026-11-15, 30d
    Loans, Advances & Reimbursements  :p2_3, 2026-12-01, 30d
    Payroll Run & Payslip Generation  :p2_4, 2026-12-15, 30d
    section Phase 3: Employee ESS
    ESS Web & Mobile API Slices       :p3_1, 2027-01-01, 30d
    Self Punch, Leave & Claims        :p3_2, 2027-01-15, 30d
    Push Notifications & Documents    :p3_3, 2027-02-01, 30d
    section Phase 4: Workforce & Field
    Biometric Hardware Sync Gateway   :p4_1, 2027-02-15, 30d
    Live GPS Field & Client Visits    :p4_2, 2027-03-01, 30d
    Asset Management Lifecycle        :p4_3, 2027-03-15, 30d
    section Phase 5: Advanced HR
    Recruitment & Pre-boarding Portal :p5_1, 2027-04-01, 30d
    Performance OKR/KPI & Helpdesk    :p5_2, 2027-04-15, 30d
    section Phase 6: Intelligence
    Workora AI Conversational Engine  :p6_1, 2027-05-01, 30d
    Dynamic Reporting & Forecasting   :p6_2, 2027-05-15, 30d
```

---

## 19. Appendix, Verification Acceptance Plan & Standards Compliance

### 19.1 Verification & Acceptance Criteria (FRD Section 9)

Requirements are verified against the following quality gates:

| ID | Verification Check | Pass Condition |
|---|---|---|
| **AC-1** | Solution Build & Test | Backend solution builds with zero warnings/errors; all unit and integration tests pass. Frontend builds with zero TypeScript errors and zero lint violations. |
| **AC-2** | Super Admin Login | Super Admin login exposes Platform Governance sidebar and Super Admin badge; SuperAdmin console lists all tenants; support mode (`X-Tenant-Id`) shows one tenant read-only with a banner and is audited. |
| **AC-3** | Tenant Admin / HR Login | Tenant user login exposes the tenant sidebar (only licensed modules) with role badge and company switcher; SuperAdmin console is hidden/blocked; employee, branch and department lists show only the caller's tenant and allowed companies. |
| **AC-4** | Employee (ESS) Login | Employee login exposes only ESS routes (My Leaves, My Payslips, Punch Clock, Policies, AI Assistant); Admin routes are blocked; dashboard renders punch card and balance widgets. |
| **AC-5** | Cross-Tenant Leakage Test | Direct API requests attempting to query or mutate another tenant's records by Uuid return `404 Not Found`, never another tenant's data (detailed by AC-MT-01…14 in §19.2). |
| **AC-6** | Payroll Pipeline Integrity | For an employee with approved leaves, approved OT, active loan, and approved expenses, processed payroll accurately reflects LOP deduction, OT earning, loan EMI recovery, and reimbursement credit in generated payslips. |
| **AC-7** | Lifecycle Audit Trail | Full candidate $\rightarrow$ offer $\rightarrow$ onboarding $\rightarrow$ transfer $\rightarrow$ promotion $\rightarrow$ salary revision $\rightarrow$ offboarding lifecycle preserves immutable audit history in `audit_logs` and `employee_employment_histories`. |
| **AC-8** | Multi-Device Attendance Sync| Biometric device punch logs, GPS mobile punches, and web clock-ins reconcile into single daily attendance records with correct shift and grace-period calculations. |

### 19.2 Multi-Tenancy Acceptance Suite (`Workora.API.IntegrationTests/Tenancy`)

Seed **Tenant A** (2 companies) and **Tenant B** (1 company) with identical employee codes and department names.

| ID | Test | Expected |
|---|---|---|
| AC-MT-01 | Every `GET` list endpoint as Tenant A HR | No Tenant B rows |
| AC-MT-02 | Every `GET /{uuid}` with a Tenant B uuid as Tenant A | 404 |
| AC-MT-03 | Every `PUT/PATCH/DELETE` with a Tenant B uuid | 404, row unchanged |
| AC-MT-04 | `POST` referencing a foreign department/branch/designation uuid | 404/422, nothing inserted |
| AC-MT-05 | Tenant user sends `X-Tenant-Id: B` | Header ignored, data still A, security log written |
| AC-MT-06 | User with access to company A1 only | No A2 rows |
| AC-MT-07 | Same `employee_code` in A and B | Both inserts succeed |
| AC-MT-08 | SuperAdmin without header | Platform endpoints work; tenant endpoints return no tenant data |
| AC-MT-09 | SuperAdmin support mode, read-only | GET works; POST → 403 `SUPPORT_MODE_READ_ONLY` |
| AC-MT-10 | Suspended tenant | Login blocked except TenantAdmin; API 403 `TENANT_SUSPENDED` |
| AC-MT-11 | Seat cap | N+1th employee → 422; concurrent creates never exceed cap |
| AC-MT-12 | Unlicensed module endpoint | 403 `MODULE_NOT_LICENSED` |
| AC-MT-13 | Cache key isolation | Tenant A cached item never returned to B |
| AC-MT-14 | Background job for tenant A | Writes only Tenant A rows |

**Architecture tests (`Workora.ArchitectureTests`)**: every entity has exactly one scope marker or is on the Platform allow-list; every `ICompanyScoped` entity is also `ITenantEntity`; `IgnoreQueryFilters` used only in allowed folders; no request DTO has a `TenantId` property; no configuration calls unnamed `HasQueryFilter`. Any failure or confirmed leak is **Severity-1, release-blocking**.

### 19.3 Coding & Architectural Invariants
1. **Controllers**: Must be thin routers injecting only `IMediator`. No direct `DbContext`, repository, or infrastructure service injection is permitted.
2. **DTO Encapsulation**: Domain entities are never returned directly across APIs. Mapping must pass through AutoMapper profiles.
3. **Response Envelope**: Every handler returns payload wrapped in `ApiResponse<T>.Success()`, `ApiResponse<T>.Fail()`, or `PagedResponse<T>`.
4. **Domain Events**: Cross-module side effects (welcome email, asset allocation, statutory queuing) are raised via `AddDomainEvent(...)` and handled asynchronously.
5. **Mandatory XML Documentation**: All public classes, interfaces, records, methods, and configurations must include descriptive XML documentation comments.
6. **Strongly Typed Enums**: Categorical and status fields must use C# enums placed in `Workora.Domain.Enums`.
7. **Tenancy**: Follow the developer checklist in `MultiTenancy_Architecture.md` §17 on every PR that touches data access.

---

*End of Workora — 360° Human Resource Management & Payroll Platform Technical Architecture Document v2.0 (FRD 2.0 Aligned)*