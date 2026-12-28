# Workora
## Functional Requirements Document (FRD)

*360° Human Resource Management & Payroll Platform — Multi-Tenant SaaS*

| | |
|---|---|
| **Document ID** | WRK-FRD |
| **Document Version** | 3.0 (Multi-Tenant Baseline) |
| **Date** | December 3, 2026 |
| **Status** | Baseline — For Stakeholder Approval |
| **Prepared By** | Workora Product & Architecture Team |
| **Prepared For** | Product, Engineering, QA and Security |
| **Classification** | Confidential |

---

## Document Control

### Document Information

| Field | Value |
|---|---|
| Project | Workora — 360° HRMS & Payroll SaaS |
| Document | Functional Requirements Document |
| Version | 3.0 |
| Filename | `backend/docs/Workora_FRD.md` |
| Date Created | May 10, 2026 |
| Last Modified | December 3, 2026 |
| Owner | Product Owner, Workora |
| Approval Authority | Product Owner and Backend Architecture lead |
| Authority on tenancy | `backend/docs/MultiTenancy_Architecture.md` (v1.0). Where this FRD and that specification disagree on tenancy, the specification wins and this FRD is a defect. |

### Source Documents

| # | Document | Version | Role in this FRD |
|---|---|---|---|
| S1 | `MultiTenancy_Architecture.md` — Multi-Tenancy Architecture Specification | 1.0 | **Authoritative** for tenant model, isolation, resolution, plans, lifecycle, error codes and acceptance tests AC-MT-01…14 |
| S2 | `TechnicalDocument.md` — Backend Technical Architecture & System Documentation | 2.x / 3.0 | Module architecture, schemas, endpoint catalogue |
| S3 | `CodeStructure.md` — Backend Code Structure Documentation | 1.x / 2.0 | Layering, CQRS conventions, code templates |
| S4 | `Workora_Full_Frontend_Backend_Logic.md` | — | End-to-end UI ↔ API flows |
| S5 | Tankhwa Patra public product documentation | — | Feature-parity reference for HRMS modules |
| S6 | Workora repository (`backend/src`, `frontend/workora-ui`) at commit `8494df4` | — | Tie-breaker for technology stack and as-built behaviour |

### Versioning Policy

| Rule | Description |
|---|---|
| Scheme | `MAJOR.MINOR` |
| MAJOR (x.0) | New approved baseline: scope change, new module, change in tenancy model or phase plan. Requires full sign-off. |
| MINOR (x.y) | Clarifications, corrected values, added acceptance criteria, resolved open items that do not change scope. Product Owner approval. |
| Drafts | Labelled `3.1-draft.N`; never used as a development baseline. |
| Change control | Every post-approval change is raised as a Change Request, impact-assessed and logged in the Revision History. |
| Requirement IDs | IDs are permanent. A removed requirement is marked **Withdrawn (vX.Y)**; its ID is never reused. A changed requirement is marked **Revised (vX.Y)**. |

### Revision History

| Version | Date | Author | Affected Sections | Summary of Change |
|---|---|---|---|---|
| 0.1 | 2026-05-10 | Solution Architecture Team | All | Initial architecture draft |
| 1.0 | 2026-07-02 | Solution Architecture Team | All | Baseline for development kickoff |
| 2.0 | 2026-08-25 | Solution Architecture Team | All | 360° HRMS transformation; 3-tier SaaS architecture |
| FRD 2.0 | 2026-08-26 | Product Team | All | Rewrite from Tankhwa Patra analysis + architecture consolidation |
| **3.0** | **2026-12-03** | **Product & Architecture Team** | **All** | **Multi-tenant alignment: Tenant → Companies model (a Tenant/"Organization" owns one or more legal-entity Companies); shared PostgreSQL database with `tenant_id` on every tenant-owned row, EF Core named query filters and save interceptor (RLS as later defence in depth); tenant resolved from JWT claims only (`tid`, `cid`); platform-unique email; Uuid-only external identifiers; TenantAdmin and platform roles; user company access and company switcher; SuperAdmin support mode via `X-Tenant-Id` (read-only by default, audited, visible to tenant); subscriptions with module licensing, seat cap and company cap; tenant lifecycle states and provisioning; per-module tenancy scope; new endpoints, headers and error codes; acceptance tests AC-MT-01…14; phased rollout P0–P5; stack corrected to .NET 10 / EF Core 10 / Next.js 15 + React 19.** |

---

## Table of Contents

1. [Introduction](#1-introduction)
2. [Product Overview](#2-product-overview)
3. [Functional Requirements — Platform, Tenancy & Core HRMS Modules](#3-functional-requirements--platform-tenancy--core-hrms-modules)
4. [Functional Requirements — Access Control, Tenancy & Navigation](#4-functional-requirements--access-control-tenancy--navigation)
5. [Cross-Cutting Requirement — Multi-Level Approval Engine](#5-cross-cutting-requirement--multi-level-approval-engine)
6. [Data Requirements Summary](#6-data-requirements-summary)
7. [External Interface Requirements](#7-external-interface-requirements)
8. [Non-Functional Requirements](#8-non-functional-requirements)
9. [Verification & Acceptance Plan](#9-verification--acceptance-plan)
10. [Appendix A — Requirement Priority Legend](#appendix-a--requirement-priority-legend)
11. [Appendix B — Complete Admin Navigation Reference](#appendix-b--complete-admin-navigation-reference)
12. [Appendix C — Open Items Carried Forward for Product Decision](#appendix-c--open-items-carried-forward-for-product-decision)
13. [Appendix D — Requirement Traceability to Multi-Tenancy Spec](#appendix-d--requirement-traceability-to-multi-tenancy-spec)

---

## 1. Introduction

### 1.1 Purpose

This document defines the functional and non-functional requirements of Workora, a multi-tenant, cloud-native 360° Human Resource Management and Payroll SaaS platform. It is the single reference for **what** the system must do, **who** may do it, **within which tenant and company boundary**, and **how** correctness is verified.

| Audience | Use |
|---|---|
| Product Owner | Approve scope; confirm business alignment |
| Project Manager | Plan releases against phases P0–P5 |
| Designers | Design screens that satisfy each requirement and tier |
| Backend / Frontend developers | Implement against numbered requirements |
| QA | Derive test cases from FRs and acceptance criteria (incl. AC-MT-xx) |
| Security reviewers | Verify isolation, authorization and audit requirements |

### 1.2 Product Summary

Workora is sold to **customer organizations** (tenants). Each organization may run **one or more legal-entity companies** (separate PAN, TAN, PF, ESIC, PT and GST registrations, separate payroll) under one subscription and one HR team. Workora is the system of record for workforce, time, leave, payroll and statutory compliance data for every company of every tenant, with strict data isolation between tenants.

### 1.3 Scope

**In scope (across all phases):**

- Platform governance: tenant (organization) provisioning, lifecycle, subscription plans, module licensing, seat and company caps, platform analytics, audited support mode.
- Tenant governance: organization profile, multiple companies (legal entities), users, custom roles, company access.
- Company-level HR: organization structure, employee master & lifecycle, recruitment & onboarding, attendance & rosters, leave, payroll, India statutory compliance, loans, expenses, field tracking, assets, tasks, performance, helpdesk, documents, policies, reports, notifications.
- Employee self-service (web and mobile-responsive).
- Permission-based access control (PBAC) and strict multi-tenant data isolation.
- Workora AI conversational assistant.

**Explicitly out of scope:**

| # | Out of scope | Note |
|---|---|---|
| OOS-1 | Payment-gateway collection of SaaS subscription fees | Subscription status is set by platform users; gateway integration is an open item (Appendix C). |
| OOS-2 | Native mobile app-store submissions | ESS is mobile-responsive web. |
| OOS-3 | Statutory payroll rules outside India | EPF / ESIC / PT / TDS / Gratuity / Bonus only. |
| OOS-4 | Database-per-tenant or dedicated-database tenants | Decision ADR-MT-02 (shared database). |
| OOS-5 | Subdomain-based tenant routing / tenant-branded login URL | Decision ADR-MT-03 (JWT claims only). |
| OOS-6 | Moving a company from one tenant to another | MT-H-02. |

### 1.4 Conventions

**Requirement ID format:** `FR-<NN>.<n>` for module functional requirements (`NN` = module number in §3), `FR-AC.<n>` for access-control/tenancy/navigation, `FR-APPR.<n>` for the approval engine, `NFR-<AREA>.<n>` for non-functional requirements, `AC-<n>` and `AC-MT-<nn>` for acceptance criteria. Rule IDs of the form `MT-x-nn` refer to `MultiTenancy_Architecture.md`.

**Priority (MoSCoW):**

| Priority | Meaning |
|---|---|
| **Must** | Release-blocking for the phase. |
| **Must — Critical** | Must, and a failure is a Severity-1 security/data-isolation defect. |
| **Should** | Important; may slip one release with Product Owner sign-off. |
| **Could** | Desirable; delivered if capacity allows. |

**Phase:** `P0`–`P5` as defined in §2.6.

**Language:** "shall" = mandatory; "should" = recommendation; "may" = option.

**Tenancy scope labels** (used in every module section):

| Label | Meaning |
|---|---|
| **Platform** | Global data with no tenant (e.g., plan catalogue, permission catalogue). |
| **Platform-or-Tenant** | Row may be global (`tenant_id` NULL) or owned by one tenant (e.g., roles, settings, audit logs). |
| **Tenant-wide** | Owned by one tenant and shared by all its companies (e.g., users, designations). |
| **Company-scoped** | Owned by one company of one tenant (e.g., employees, payroll runs). Visible only to users with access to that company. |

### 1.5 Definitions & Abbreviations

| Term | Definition |
|---|---|
| **Platform** | Workora itself, operated by the platform owner. |
| **Platform user** | A user with no tenant (`tenant_id` NULL): SuperAdmin, PlatformSupport, PlatformBilling. |
| **Tenant / Organization** | A customer organization holding one subscription; the root of data isolation. Called **Organization** in the UI and in `/superadmin/organizations` routes; class `Tenant` in code. |
| **Company** | A legal entity inside a tenant with its own statutory registrations, fiscal year and payroll. |
| **Active company** | The company a tenant user is currently working in (JWT claim `cid`), changed via the company switcher. |
| **Tenant user** | A user belonging to exactly one tenant, with access to one or more of its companies. |
| **TenantAdmin** | The tenant owner role: full tenant permissions plus company creation, user/company access and billing view. |
| **Support mode** | A platform user acting inside one tenant via the `X-Tenant-Id` header; read-only by default, always audited. |
| **Seat** | An active employee (`Active`, `Probation`, `NoticePeriod`) counted across all companies of a tenant. |
| **Module** | A licensable functional area identified by a module code (e.g., `PAYROLL`). |
| **Uuid** | The externally visible `Guid` identifier of a record. Internal `int` ids never leave the API. |
| HRMS / ESS | Human Resource Management System / Employee Self-Service |
| PBAC / RBAC | Permission-Based / Role-Based Access Control (`{module}.{action}` permission strings grouped into roles) |
| CQRS | Command Query Responsibility Segregation |
| LOP / EMI / CTC | Loss of Pay / Equated Monthly Installment / Cost to Company |
| ECR / TDS | EPF Electronic Challan-cum-Return / Tax Deducted at Source |
| FR / NFR / AC | Functional Requirement / Non-Functional Requirement / Acceptance Criterion |

### 1.6 References

- `MultiTenancy_Architecture.md` v1.0 (authority on tenancy)
- `TechnicalDocument.md`, `CodeStructure.md`, `Workora_Full_Frontend_Backend_Logic.md`
- Tankhwa Patra — business landing page and product feature documentation
- OWASP API Security Top 10 (2023)

---

## 2. Product Overview

### 2.1 Business Problem

Indian employers — especially groups with several legal entities, factories and field teams — run HR, attendance and payroll across disconnected spreadsheets and point tools. Statutory filings are per legal entity, while HR teams and policies are often shared across the group. They need one system that respects legal-entity boundaries for payroll and compliance but lets one HR team manage the whole organization.

### 2.2 Vision

A single, secure, multi-tenant platform where every customer organization runs its complete people operations — across all of its companies — with zero risk of its data being seen by any other customer.

### 2.3 Guiding Principles

| # | Principle | Meaning for requirements |
|---|---|---|
| GP-1 | Isolation first | Tenant isolation is enforced server-side in four layers (input rules, query filters, save interceptor, RLS); any leak is Severity-1. |
| GP-2 | Legal entity is the payroll unit | Payroll, statutory exports, fiscal years and employee codes are per company. |
| GP-3 | One organization, one subscription | Plan, seats, modules and billing are per tenant and shared by its companies. |
| GP-4 | Least privilege | PBAC on every endpoint; platform permissions can never be granted to tenant roles. |
| GP-5 | Transparent support | Platform staff access to tenant data is explicit, audited and visible to the tenant. |
| GP-6 | No guessable identifiers | Only Uuids appear in URLs, tokens and headers. |

### 2.4 The Three User Tiers

| Tier | Who | What they can do | Scope |
|---|---|---|---|
| **Level 1 — Platform** | SuperAdmin, PlatformSupport, PlatformBilling (platform users, no tenant) | Provision, suspend, reactivate and cancel organizations; manage plans, module licensing, seat/company limits and subscriptions; view platform analytics and platform audit; enter an organization in **support mode** for troubleshooting. | Platform tables; tenant data only through audited platform handlers or support mode. |
| **Level 2 — Tenant administration** | TenantAdmin, HRAdmin, FinanceManager, Manager, custom tenant roles | Manage the organization profile and companies (TenantAdmin); configure company structure, shifts, leave and payroll policy; manage employees end-to-end; approve workflows; run and lock payroll; view statutory reports. | Own tenant only; company data limited to the user's **allowed companies**; operational screens work on the **active company**. |
| **Level 3 — Employee (ESS)** | Every employee with a login | Punch attendance; apply for leave; view payslips; submit expenses and loan requests; view assets and tasks; acknowledge policies; use the AI assistant. | Own records in own company only. |

### 2.5 Business Objectives & Key Performance Indicators

| Objective | Target | Timeline |
|---|---|---|
| Organizations (tenants) live on the platform | 50+ | 6 months after P4 |
| Employees under management (seats in use) | 25,000+ | 12 months after P4 |
| Multi-company tenants | ≥ 20% of tenants run 2+ companies | 12 months after P4 |
| Trial → paid conversion | ≥ 25% | Ongoing |
| Cross-tenant data incidents | **0** | Always |
| Payroll run accuracy (no post-lock corrections) | ≥ 99.5% of runs | Ongoing |

| Group | KPIs |
|---|---|
| Platform | Active tenants by status; MRR; seats sold vs used; companies per tenant; churn; trial conversion |
| Product usage | Monthly payroll runs per company; ESS weekly active users; attendance capture rate; approval turnaround time |
| Quality & security | Isolation test pass rate (AC-MT suite = 100%); support-mode sessions per tenant; 5xx error rate; p95 API latency |

### 2.6 Phased Rollout

Phases follow the migration plan in `MultiTenancy_Architecture.md` §16. Module functionality (§3.7–3.37) already built continues to ship; each phase adds tenancy capability.

| Phase | Scope highlights | Exit criteria |
|---|---|---|
| **P0 — Documentation** | This FRD v3.0, Multi-Tenancy Spec, Technical Document, Code Structure, Logic document | Documents approved and merged |
| **P1 — Schema foundation** | `Tenant` and related entities; `tenant_id`/`company_id` columns on every scoped table; backfill one tenant per existing company; `NOT NULL` applied | Every tenant-owned row carries `tenant_id`; no functional change |
| **P2 — Context & filters** | `ITenantContext`, tenant resolution middleware, JWT `tid`/`cid`, named query filters, stamping interceptor; legacy `TenantResolutionService` removed | AC-MT-01…07 pass |
| **P3 — Identity** | TenantAdmin and platform roles, tenant custom roles, user company access, company switcher, `/auth/me` v3 contract, tenant-scoped unique keys | AC-MT-08 passes; company switcher live in UI |
| **P4 — Commercial** | Tenant subscriptions, plan modules, module gate, seat and company caps, lifecycle states, provisioning, support mode | AC-MT-09…12 pass |
| **P5 — Hardening** | Tenant-aware cache/files/jobs/logs, composite FKs, PostgreSQL RLS, architecture tests, tenant export and purge | AC-MT-13…14 and architecture tests pass; RLS enabled in staging |

### 2.7 Operating Environment

- **Backend:** .NET 10 / ASP.NET Core Web API, Clean Architecture (Domain, Application, Infrastructure, Persistence, Shared, API), CQRS with MediatR, FluentValidation, AutoMapper.
- **Data:** PostgreSQL (EF Core 10 with Npgsql, snake_case naming), Redis distributed cache, Cloudinary for files.
- **Frontend:** Next.js 15 (App Router) + React 19 + TypeScript + Tailwind CSS (same stack as the JaXmart frontend), consuming versioned REST APIs (`/api/v1/...`).
- **Identifiers:** `int` primary/foreign keys internally; `Guid Uuid` on every entity for all external use (routes, payloads, JWT claims, headers).
- **Logging:** NLog with per-request scope (CorrelationId, TenantId, CompanyId, UserId, SupportMode).

### 2.8 Assumptions

| # | Assumption |
|---|---|
| A-1 | Statutory payroll targets Indian regulations only in this release. |
| A-2 | Every tenant has at least one company; most tenants start with one. |
| A-3 | A person who works for two tenants uses two different email addresses (email is unique platform-wide). |
| A-4 | Subscription payments are collected outside the platform; platform users record plan and status changes. |
| A-5 | Existing single-company data is migrated by creating one tenant per existing company (P1 backfill). |

### 2.9 Constraints

| # | Constraint |
|---|---|
| C-1 | Shared database, shared schema; isolation must therefore be enforced in software on every query and write (release-blocking). |
| C-2 | Tenant identity comes only from the JWT; no client-supplied `tenantId` is ever trusted. |
| C-3 | A company never changes tenant; an employee never changes company (transfer across companies = exit + rehire). |
| C-4 | The `/auth/me` endpoint must return real database-derived identity and tenant context before any access-control requirement can be verified. |

---

## 3. Functional Requirements — Platform, Tenancy & Core HRMS Modules

Each subsection is one functional module. Every module states its **Tenancy scope**. Unless stated otherwise, all requirements in §3.7–§3.37 inherit the isolation rules of §4 (FR-AC.13–FR-AC.20): data is filtered to the caller's tenant and allowed companies, cross-tenant references return 404, and no tenant identifier is accepted from the client.

---

### 3.1 Platform Subscriptions, Plans & Module Licensing

**Primary Actor(s):** SuperAdmin, PlatformBilling
**Tenancy scope:** Platform (`subscription_plans`, `plan_modules`); Tenant-wide (`tenant_subscriptions`, `tenant_module_overrides`). **Module code:** `PLANS`.

*Defines subscription tiers (Starter, Professional, Enterprise, Custom), pricing, seat and company limits, trial length, and the modules each tier unlocks; assigns subscriptions to organizations.*

| FR ID | Requirement Description | Priority | Phase |
|---|---|---|---|
| FR-01.1 | **Revised (3.0)** The system shall allow a SuperAdmin to create, update and deactivate subscription plans, each with code, name, description, price, billing cycle, maximum employees (seats), maximum companies, trial days, public/private flag and a list of included module codes (`plan_modules`). | Must | P4 |
| FR-01.2 | The system shall prevent deletion of a plan while any tenant subscription (current or historical) references it; such plans may only be deactivated. | Must | P4 |
| FR-01.3 | The system shall allow platform users to list and inspect all plans with their module matrices. | Must | P4 |
| FR-01.4 | The system shall support tiered feature availability where modules are enabled per plan (module list in `TechnicalDocument.md` §6.2). | Must | P4 |
| FR-01.5 | **New (3.0)** Each tenant shall have exactly one *current* `TenantSubscription` (plan, status, start date, end date, grace-until date, seat limit, company limit). Previous subscriptions are kept as history. | Must | P4 |
| FR-01.6 | **New (3.0)** A SuperAdmin or PlatformBilling user shall be able to change a tenant's plan, raise its seat or company limit above the plan default, extend dates and record status changes (`Trial`, `Active`, `PastDue`, `Cancelled`, `Expired`). | Must | P4 |
| FR-01.7 | **New (3.0)** A SuperAdmin shall be able to add or remove individual modules for one tenant (module overrides). Effective modules = plan modules ∪ enabled overrides − disabled overrides. | Should | P4 |
| FR-01.8 | **New (3.0)** Every API controller belonging to a licensable module shall be guarded so that a request from a tenant whose effective modules exclude it fails with `403 MODULE_NOT_LICENSED`. | Must | P4 |
| FR-01.9 | **New (3.0)** The effective module list shall be returned by `/auth/me` so that the UI hides unlicensed modules. | Must | P4 |

**Acceptance criteria**

| AC | Scenario | Expected result |
|---|---|---|
| AC-01.1 | Delete a plan used by a tenant | Rejected; plan can only be deactivated |
| AC-01.2 | Tenant on Starter calls a `PERFORMANCE` endpoint | `403 MODULE_NOT_LICENSED`; sidebar does not show Performance |
| AC-01.3 | SuperAdmin enables `PERFORMANCE` override for that tenant | Endpoint works within 5 minutes (tenant cache TTL) or immediately after cache eviction |
| AC-01.4 | Plan change from Starter to Professional | New current subscription row; old row kept with `is_current = false` |

**As built (2026-12-10), plan management (FR-01.1, FR-01.2):** the admin app's Plans page lets a SuperAdmin create a plan, edit it, deactivate or activate it and delete it. The form takes name, code (letters, digits, - and _, up to 30, upper-cased, fixed once created), description, price, monthly or yearly billing, maximum employees and companies, trial days (0 to 365), public or private, and the optional modules; the 13 core modules are always included. Unknown modules are refused. Changing a plan's modules applies at once to organizations on it. An inactive plan cannot be given to a new organization, and the last active plan cannot be deactivated. A plan that any subscription, current or past, uses cannot be deleted.

---

### 3.2 Organizations (Tenants) & Multi-Tenant Management

**Primary Actor(s):** SuperAdmin, PlatformSupport, TenantAdmin
**Tenancy scope:** Platform (`tenants`). **Module code:** `TENANTS`.

*Provisions customer organizations, governs their lifecycle, enforces seat and company caps, and provides audited support access.*

| FR ID | Requirement Description | Priority | Phase |
|---|---|---|---|
| FR-02.1 | **Revised (3.0)** The system shall allow a SuperAdmin to register a new organization (tenant) with a unique tenant code, name, legal name, primary email, phone, country (default IN), time zone (default Asia/Kolkata), chosen plan, and the details of its first company and owner user. | Must | P4 |
| FR-02.2 | **Revised (3.0)** Registration shall run as one atomic provisioning transaction: create tenant (status `Provisioning`) → create current subscription (`Trial`) → create first company → seed company masters (current financial year, default leave types, General shift, weekly-off policy, national holidays of the year, default payheads) → create owner user with `TenantAdmin` role and default company access → set status `Trial`. Any failure rolls back everything. | Must | P4 |
| FR-02.3 | **Revised (3.0)** After successful provisioning the system shall email the owner a set-password invitation link. The platform shall never choose or see the owner's password. | Must | P4 |
| FR-02.4 | The system shall allow a SuperAdmin to update an organization's profile and to suspend, reactivate and cancel it, with a mandatory reason for suspend and cancel. | Must | P4 |
| FR-02.5 | Every tenant-owned record shall carry a mandatory `tenant_id` and be protected by server-side global query filters (see §4). | Must — Critical | P1–P2 |
| FR-02.6 | **Revised (3.0, was FR-02.3)** The system shall block creating, reactivating, converting (candidate → employee) or bulk-importing employees when the tenant's active seats across **all its companies** would exceed the subscription seat limit, returning `422 PLAN_SEAT_CAP_EXCEEDED` with `{ seatLimit, activeSeats, requested }`. Bulk imports are checked for the whole batch before any insert. Concurrent requests shall never exceed the cap. | Must | P4 |
| FR-02.7 | **New (3.0)** The system shall block creating a company when the tenant's companies would exceed its company limit, returning `422 PLAN_COMPANY_CAP_EXCEEDED`. | Must | P4 |
| FR-02.8 | **New (3.0)** Tenant lifecycle shall follow the states `Provisioning → Trial → Active ⇄ PastDue → Suspended → Cancelled → Purged` (plus `Expired` after an unconverted trial) with the access rules below. | Must | P4 |
| FR-02.9 | **New (3.0)** On cancellation the system shall revoke all sessions of the tenant, schedule a full data export (CSV + documents) available to platform users for 90 days, and schedule purge after 90 days. Purge hard-deletes tenant rows and keeps one platform audit record. | Should | P5 |
| FR-02.10 | **Revised (3.0, was FR-02.4)** The system shall expose tenant usage metrics to platform users: tenants by status, MRR, seats sold vs used, companies per tenant, module usage. | Should | P4 |
| FR-02.11 | **New (3.0)** A TenantAdmin shall be able to view and update the organization profile (`GET/PUT /api/v1/tenant`) and see plan, seat usage, company usage and licensed modules. | Must | P3 |
| FR-02.12 | **New (3.0)** Organization routes on the platform API shall identify tenants by Uuid (`/superadmin/organizations/{uuid}`), never by internal id. *As built (2026-12-10): the number-based organization routes are removed; plans are also named by uuid (edit, delete, registration, subscription change) and neither list returns the internal id. An architecture test refuses any `:int` route on the platform controllers.* | Must | P3 |

**Tenant status access rules (FR-02.8)**

| Status | Login | Read | Write | UI |
|---|---|---|---|---|
| Provisioning | No | No | No | — |
| Trial | Yes | Yes | Yes | Trial banner with days left |
| Active | Yes | Yes | Yes | — |
| PastDue | Yes | Yes | Yes until grace-until date, then `402 SUBSCRIPTION_EXPIRED` | Payment-due banner |
| Expired | TenantAdmin only | Yes | `402 SUBSCRIPTION_EXPIRED` | Upgrade banner |
| Suspended | TenantAdmin only (billing page) | `403 TENANT_SUSPENDED` | `403 TENANT_SUSPENDED` | Suspension notice |
| Cancelled | No (`401 TENANT_CANCELLED`) | No | No | — |
| Purged | — | — | — | — |

**Acceptance criteria**

| AC | Scenario | Expected result |
|---|---|---|
| AC-02.1 | Register organization with valid data | Tenant `Trial`, one company with seeded masters, owner with TenantAdmin, invitation email sent |
| AC-02.2 | Provisioning fails at step "seed masters" | No tenant, company, user or subscription row remains |
| AC-02.3 | Seat limit 10, 10 active employees, create 11th | `422 PLAN_SEAT_CAP_EXCEEDED` |
| AC-02.4 | Two HR users create the 10th employee simultaneously (limit 10, 9 active) | Exactly one succeeds |
| AC-02.5 | Suspend tenant | HR/Employee login fails; TenantAdmin can log in to billing page only; APIs return `403 TENANT_SUSPENDED` |
| AC-02.6 | Cancel tenant | All refresh tokens revoked; next refresh fails |

**As built (2026-12-10), admin Support view (FR-AC.5, 5a):** the Support view of an organization in the admin app has Employees, Users, Departments, Designations, Branches, Leave, Payroll, Companies and Support log tabs, read-only, with the company picker on the company tabs. Its entry box offers **Allow changes** to staff who hold `superadmin.tenant.write`; the view then shows Changes allowed and the Users tab offers, each after a confirmation: Unlock (for an account locked after wrong passwords, shown with a Locked badge), Send password link (emails the user a link to choose a new password, valid for 24 hours, so nobody else learns the password; refused for a deactivated account) and Deactivate or Activate (the organization's only active account cannot be deactivated). Every action is recorded as made by Workora support with the reason.

**As built (2026-12-10), support sessions in the portal (FR-AC.5, 5a, 5e):** on an organization's page in the admin app, **Open as organization** asks for a reason (5 to 500 characters, one line) and, for staff who hold `superadmin.tenant.write`, offers **Allow changes**. It opens the organization portal in a new tab, signed in as the staff member inside that organization, seeing every page the owner sees. An amber banner on every page names the organization, shows View only or Changes allowed and the reason, and has **Exit**, which ends the session and returns to the organization in the admin app. Support mode is read-only unless the session chose Allow changes and the account may write; every request is in the organization's support access log with the reason and whether changes were allowed. The admin app hands over with a one-time code that works once and for 60 seconds; the portal's support session lasts at most 8 hours. The reason is given once, when the organization is opened, not on each save.

**As built (2026-12-10), platform dashboard (FR-02.10, platform part of FR-AC.11):** the admin Dashboard shows monthly recurring revenue (active paid subscriptions of live organizations, yearly price ÷ 12), organizations by status, seats used against seats sold, organization users and Workora staff, a per-plan table (organizations, monthly revenue, seats), module use across live organizations (plan modules, always-included modules and overrides) and delivery health (emails and text messages waiting, failed in the last 7 days, oldest waiting email; healthy when nothing failed and no email waited over 15 minutes). Cancelled and expired organizations are left out of revenue, seats and modules. Organization users' set-password and reset-password emails now link to the portal's `/set-password` and `/reset-password` pages (they pointed to `/auth/...`, which does not exist).

**As built (2026-12-10), closed organizations (FR-02.9):** a cancelled organization's page in the admin app shows a Closed organization card with the cancellation date and the date its data is deleted automatically (90 days later), a Download data button (ZIP of CSV files) and Delete data now, which needs the organization's code typed again. After the purge the card shows the purge date; downloading is then refused (`409 TENANT_DATA_PURGED`) and the profile cannot be changed. The purge (manual and automatic) now orders its deletes by the database's own foreign keys as well as the model's, so the same-tenant composite keys added in migrations no longer make it fail.

**As built (2026-12-10), organization profile and status reasons (FR-02.4):** on an organization's page in the admin app, a SuperAdmin edits the name, legal name, email, phone, country (ISO two-letter code) and time zone (IANA id such as Asia/Kolkata). A cancelled organization can still be edited until its data is purged. Suspending or cancelling needs a reason of at least 5 characters, which the organization's admin sees; reactivating needs none. The Organizations list has one row per organization with its owner (its first user), current plan, status and employee count, and searches name, code, email and legal name.

---

### 3.3 Authentication & Session Management

**Primary Actor(s):** All users
**Tenancy scope:** Platform-or-Tenant (`refresh_tokens`, `password_reset_tokens`, `login_audit_logs` copy the user's `tenant_id`). **Module code:** `AUTH`.

*Authenticates users with a single platform-wide login, issues JWTs carrying the tenant and active company, manages sessions and passwords.*

| FR ID | Requirement Description | Priority | Phase |
|---|---|---|---|
| FR-03.1 | The system shall authenticate users via email/password on one platform-wide login page and issue a short-lived (15 min) JWT access token plus a 7-day rotating refresh token. | Must | — |
| FR-03.2 | The system shall hash passwords with BCrypt (work factor 12) and store only a SHA-256 hash of refresh tokens bound to a device fingerprint. | Must | — |
| FR-03.3 | The system shall support token refresh, logout (single session) and logout-all (all devices). | Must | — |
| FR-03.4 | The system shall support forgot-password, reset-password (one-time token) and authenticated change-password flows. Forgot-password shall respond identically whether or not the email exists. | Must | — |
| FR-03.5 | The system shall lock a user account for 15 minutes after 5 consecutive failed login attempts. | Must | — |
| FR-03.6 | The system shall let a user view and revoke their own active sessions/devices. | Should | — |
| FR-03.7 | **Revised (3.0)** `/auth/me` shall return database-derived `user`, `tenant` (uuid, name, code, status, plan, seat limit, active seats, modules), `activeCompany`, `companies` (allowed, with default flag), `roles`, `permissions`, `employee` (uuid, code, department, designation) and `supportMode` — never a hardcoded role set. Contract: `MultiTenancy_Architecture.md` §6.5. | Must — Critical | P3 |
| FR-03.8 | **New (3.0)** The access token shall carry claims `sub` (user Uuid), `tid` (tenant Uuid, tenant users only), `cid` (active company Uuid, tenant users only), `utype` (`platform`/`tenant`), roles, permissions and `sv` (security stamp). Only Uuids appear in claims. | Must | P2 |
| FR-03.9 | **New (3.0)** On login of a tenant user the system shall load the tenant and reject login when the tenant is `Cancelled` (`401 TENANT_CANCELLED`) or `Suspended`/`Expired` (`403 TENANT_SUSPENDED` / `402`), except a TenantAdmin of a Suspended/Expired tenant, who may log in to reach the billing page. | Must | P4 |
| FR-03.10 | **New (3.0)** On login the active company shall be the user's default allowed company. | Must | P3 |
| FR-03.11 | **New (3.0)** `POST /api/v1/auth/switch-company { companyUuid }` shall validate that the company is in the user's allowed companies and issue a new access/refresh token pair with the new `cid`. Company switching by header is not available to tenant users. | Must | P3 |
| FR-03.12 | **New (3.0)** The user's security stamp shall increase on password change, role change, company-access change, user deactivation and tenant suspension/cancellation; refresh with a token carrying an older `sv` shall fail and force re-login. | Must | P3 |
| FR-03.13 | **New (3.0)** Every login attempt shall be written to `login_audit_logs` with the user's `tenant_id` (NULL for platform users), outcome, IP and user agent. | Must | P2 |

**As built (2026-12-11), own sessions (FR-03.6):** a session is one sign-in on one device. Refreshing and switching company stay in the same session; signing in again, or opening a support session, starts a new one. A signed-in person, an organization user or Workora staff alike, can list their active sessions: each shows a short device name (for example Chrome on Windows, Safari on iPhone, Workora app, or Unknown device), the IP address and browser it was last used from, when they signed in, when it was last active and when it ends, with the newest activity first and this device marked as the current one. They can sign out any one of their own sessions, this one included (which signs this device out), or sign out every other device and stay signed in here. A signed-out device loses access at once, not only when its short sign-in token runs out; a session of another person is answered as not found. Sign out of all devices stays as it was. Sessions started before this change show as one session per sign-in token and keep working until they end. Behind the web apps' server, the address and browser recorded are the person's own, passed on by that server; the API believes those headers only from the servers it is told to trust (by default the same machine). On the web, both the portal and the admin panel have Signed-in devices in the account menu: each device with its name, address, when it signed in and was last active, This device on the current one, Sign out per device (with a confirmation) and Sign out other devices; signing out this device goes to the sign-in page. The sign-in server passes the browser's user agent and the address its nearest proxy saw, so sessions show the real device.

**As built (2026-12-04), sign-in history (FR-03.13):** Every sign-in attempt is recorded with the time, email, outcome (signed in, wrong password, no account with this email, account locked, organization not active), IP address and browser. The organization owner sees its own people's attempts on the Audit log page (Sign-ins tab) with the number that failed; attempts with an email that has no account belong to no organization and are not shown to any.

**Acceptance criteria**

| AC | Scenario | Expected result |
|---|---|---|
| AC-03.1 | HR user of Tenant A logs in | JWT contains `tid` = A's Uuid, `cid` = default company Uuid, no int ids |
| AC-03.2 | `/auth/me` for that user | Returns tenant, active company, companies list, real roles/permissions |
| AC-03.3 | Switch to a company not in allowed list | `403 COMPANY_ACCESS_DENIED`; tokens unchanged |
| AC-03.4 | Admin removes a role from a logged-in user | Next refresh fails; user must log in again |
| AC-03.5 | Platform SuperAdmin logs in | JWT has `utype=platform`, no `tid`/`cid` |

---

### 3.4 Users & Identity

**Primary Actor(s):** TenantAdmin, HRAdmin (tenant users); SuperAdmin (platform users)
**Tenancy scope:** Platform-or-Tenant (`users`); Tenant-wide (`user_company_access`). **Module code:** `USERS`.

*Manages login accounts, their tenant membership, role assignment and access to companies.*

| FR ID | Requirement Description | Priority | Phase |
|---|---|---|---|
| FR-04.1 | The system shall allow authorized tenant admins to provision, update, deactivate and reactivate user accounts **within their own tenant**. | Must | — |
| FR-04.2 | The system shall allow assignment of one or more roles to a user. Tenant admins may assign only system tenant roles and their own tenant's custom roles. | Must | P3 |
| FR-04.3 | The system shall allow an authorized admin to force-reset another user's password in the same tenant. | Should | — |
| FR-04.4 | **Revised (3.0)** Every user shall belong to exactly one tenant, except platform users, who belong to none. A user never moves between tenants. | Must | P1 |
| FR-04.5 | **New (3.0)** User email shall be unique across the whole platform. Creating a user with an email already used in any tenant shall fail with a generic "email already in use" validation error that does not reveal which tenant uses it. | Must | P3 |
| FR-04.6 | **New (3.0)** Each tenant user shall have at least one allowed company and exactly one default company (`user_company_access`). `PUT /api/v1/users/{uuid}/company-access` shall set the allowed companies and the default. | Must | P3 |
| FR-04.7 | **New (3.0)** TenantAdmin users shall automatically have access to every company of their tenant, including companies created later. | Must | P3 |
| FR-04.8 | **New (3.0)** A user linked to an employee record with only the `Employee` role shall have access exactly to that employee's company. | Must | P3 |
| FR-04.9 | **New (3.0)** Platform users (SuperAdmin, PlatformSupport, PlatformBilling) shall be created and managed only by a SuperAdmin through platform endpoints. | Must | P3 |
| FR-04.10 | **New (3.0)** Users shall be addressed externally by Uuid only. | Must | P3 |

**Acceptance criteria**

| AC | Scenario | Expected result |
|---|---|---|
| AC-04.1 | Tenant A HR creates a user with an email that exists in Tenant B | Validation error; no hint of Tenant B |
| AC-04.2 | Set company access with no default | Rejected |
| AC-04.3 | New company created in tenant | Every TenantAdmin can switch to it immediately; other users cannot until granted |
| AC-04.4 | Tenant A admin opens Tenant B user Uuid | 404 |

**As built (2026-12-09), Workora staff accounts (FR-04.9):** SuperAdmins manage Workora staff on the admin app's Staff page (`/users`), backed by `api/v1/superadmin/users` under a new `superadmin.users` permission that only SuperAdmin holds. They can list staff (search by name or email, filter by state), invite someone with one platform role (SuperAdmin, PlatformSupport or PlatformBilling), change the role, deactivate, reactivate and send a new invitation. An invited account has no organization and a random password; the email links to the admin app's set-password page and works for 7 days. Staff who use forgot-password also get an admin-app reset link (`App:AdminBaseUrl`, default `https://admin.workora.com`). Rules: an email already used anywhere, in any letter case, is refused; nobody changes or deactivates their own account there; the last active SuperAdmin keeps the role and stays active; a role change or deactivation signs the person out everywhere. Sign-in now refuses any deactivated account, in organizations too ("This account is deactivated"); before this, deactivation only blocked token refresh.

---

### 3.5 Roles & Permissions Catalog (PBAC)

**Primary Actor(s):** SuperAdmin (platform & system roles), TenantAdmin (custom roles)
**Tenancy scope:** Platform (`permissions`); Platform-or-Tenant (`roles`, `role_permissions`, `user_roles`). **Module code:** `ROLES`.

*Defines the global permission catalogue (`{module}.{action}`), the built-in roles shared by all tenants, and tenant-specific custom roles.*

| FR ID | Requirement Description | Priority | Phase |
|---|---|---|---|
| FR-05.1 | **Revised (3.0)** The system shall allow a TenantAdmin to create, update, delete and clone **custom roles owned by their tenant**. Custom roles are invisible to other tenants. | Must | P3 |
| FR-05.2 | The system shall allow an authorized admin to set the full permission matrix for a custom role in one operation. | Must | — |
| FR-05.3 | The system shall expose a read-only catalogue of permission strings for UI-driven assignment; tenant users see only tenant-assignable permissions. | Must | — |
| FR-05.4 | Every API endpoint shall be protected by a declarative `[Authorize(Policy = "{module}.{action}")]` permission check evaluated server-side. | Must | — |
| FR-05.5 | Module visibility shall be controlled by permissions **and** licensed modules (FR-01.9), never by hardcoded role checks. | Must | P4 |
| FR-05.6 | **New (3.0)** The system shall provide built-in roles: platform roles `SuperAdmin`, `PlatformSupport`, `PlatformBilling` (platform users only) and system tenant roles `TenantAdmin`, `HRAdmin`, `FinanceManager`, `Manager`, `Employee` (shared by all tenants, read-only, assignable). | Must | P3 |
| FR-05.7 | **New (3.0)** Platform permissions (`superadmin.*`, `platform.*`) shall never be assignable to a tenant role; attempts fail with `422 PERMISSION_NOT_ASSIGNABLE`. | Must — Critical | P3 |
| FR-05.8 | **New (3.0)** Role names shall be unique per tenant; a custom role shall not reuse a system role name. | Must | P3 |
| FR-05.9 | **New (3.0)** A tenant shall always keep at least one active TenantAdmin; removing or deactivating the last one fails with `422 LAST_TENANT_ADMIN`. | Must | P3 |

**Acceptance criteria**

| AC | Scenario | Expected result |
|---|---|---|
| AC-05.1 | Tenant A creates custom role "Plant HR" | Tenant B role list does not show it |
| AC-05.2 | Add `superadmin.access` to a custom role | `422 PERMISSION_NOT_ASSIGNABLE` |
| AC-05.3 | Edit the system role `HRAdmin` as TenantAdmin | Rejected (read-only) |
| AC-05.4 | Remove TenantAdmin role from the only TenantAdmin | `422 LAST_TENANT_ADMIN` |

---

### 3.6 Companies (Legal Entities) & Company Profile

**Primary Actor(s):** TenantAdmin (create companies), Company/HR Admin (profile)
**Tenancy scope:** Tenant-wide (`companies`). **Module code:** `COMPANY`.

*Each tenant runs one or more companies. A company holds the statutory identity, fiscal settings and branding used for payroll, compliance and documents.*

| FR ID | Requirement Description | Priority | Phase |
|---|---|---|---|
| FR-06.1 | **Revised (3.0)** The system shall allow an authorized user to view and update the **active company's** profile: legal name, short code, CIN, PAN, TAN, GSTIN, PF establishment code, ESIC code, PT registration number, state code, registered address, email, phone, website, currency (default INR) and fiscal-year start month (default April). | Must | P3 |
| FR-06.2 | The system shall allow upload/replacement of the company logo. | Should | — |
| FR-06.3 | **New (3.0)** A TenantAdmin with `company.create` shall be able to create additional companies (`POST /api/v1/companies`), subject to the company cap (FR-02.7). Creation seeds the same company masters as provisioning (FR-02.2) and grants every TenantAdmin access. | Must | P4 |
| FR-06.4 | **New (3.0)** `GET /api/v1/companies` shall return only companies of the caller's tenant — all companies for a TenantAdmin, otherwise the user's allowed companies. It shall accept no tenant or company filter from tenant users. | Must — Critical | P2 |
| FR-06.5 | **New (3.0)** Company code shall be unique within the tenant (not platform-wide). | Must | P3 |
| FR-06.6 | **New (3.0)** A company shall never be moved to another tenant. Deactivating a company requires that it has no active employees. | Must | P3 |
| FR-06.7 | **New (3.0)** Email notifications and generated documents (payslips, letters, Form 16) shall use the issuing company's name, logo and statutory identifiers. | Should | P5 |

**Acceptance criteria**

| AC | Scenario | Expected result |
|---|---|---|
| AC-06.1 | Tenant with company limit 2 creates a 3rd company | `422 PLAN_COMPANY_CAP_EXCEEDED` |
| AC-06.2 | Tenants A and B both create company code `HQ` | Both succeed |
| AC-06.3 | HR user with access to company A1 only calls `GET /companies` | Only A1 returned |
| AC-06.4 | Deactivate company with active employees | Rejected |

---

### 3.7 Branches & Regional Locations

**Primary Actor(s):** Company Admin
**Tenancy scope:** Company-scoped (`branches`).

*Manages physical/registered work locations, each with geofencing radius and timezone.*

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-07.1 | The system shall support CRUD operations on branches with address, GPS coordinates, geofence radius (metres), timezone and head-office flag. | Must |
| FR-07.2 | **Revised (3.0)** Branch queries shall be filtered server-side to the caller's tenant and allowed companies; branch management screens work on the active company. No client-supplied tenant or company scope is trusted. | Must — Critical |
| FR-07.3 | Each branch shall support location-specific holidays, shifts and payroll configuration. | Should |
| FR-07.4 | **New (3.0)** Branch code shall be unique within its company. | Must |

---

### 3.8 Departments & Organizational Hierarchy

**Primary Actor(s):** Company Admin
**Tenancy scope:** Company-scoped (`departments`). Parent department must belong to the same company.

*Maintains a self-referencing department tree with assigned department heads.*

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-08.1 | The system shall support CRUD operations on departments, including parent-child nesting within one company. | Must |
| FR-08.2 | The system shall allow assignment of an employee **of the same company** as department head. | Should |
| FR-08.3 | The system shall render the organization tree/chart for the active company on request; a TenantAdmin may view a combined tree of all companies. | Should |
| FR-08.4 | Departments shall be usable for attendance reports, payroll grouping and leave approvals. | Must |
| FR-08.5 | **New (3.0)** Department code shall be unique within its company. | Must |

**As built (2026-12-08), organization chart (FR-08.3, FR-13.4):** The Org chart page (People, Org chart) shows the active company's reporting lines: everyone who has not left, under their manager, with designation, department and branch, how many report to them and the size of their whole team. The biggest teams come first; people with no manager and nobody reporting to them are listed apart with a hint to set a manager. A second tab shows the department tree with each department's head and headcount, its own and with the departments below. Both trees open and close, can be opened or closed all at once, and have a search that opens the way to every match. An organization admin with more than one company can tick All companies to see every company's chart together, grouped by company; a manager in another company is not drawn as one. Anyone who may see the employee directory may see the chart; it shows no private details. A manager loop in old data (A reports to B and B to A) is cut so everyone appears once. An employee's page has a Show in org chart link that opens the chart at that person; it already showed employment history, the manager and direct reports.

---

### 3.9 Designations, Grades & Job Levels

**Primary Actor(s):** HR Admin
**Tenancy scope:** **Tenant-wide** (`designations`) — one set of titles, levels and grades shared by all companies of the tenant.

*Defines job titles, org levels (L1–L8) and salary compensation bands.*

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-09.1 | The system shall support CRUD operations on designations, each with a level, grade and min/max salary band. | Must |
| FR-09.2 | Designations shall be usable for organizational reporting and salary structure assignment in every company of the tenant. | Must |
| FR-09.3 | **New (3.0)** Designation title shall be unique within the tenant. | Must |

---

### 3.10 Financial Years & Fiscal Settings

**Primary Actor(s):** Finance/HR Admin
**Tenancy scope:** Company-scoped (`financial_years`) — each legal entity has its own fiscal calendar.

*Defines the fiscal calendar used for tax projection and leave-cycle resets.*

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-10.1 | The system shall allow configuration and closure of financial years (e.g., 1 Apr – 31 Mar) per company. | Must |
| FR-10.2 | The system shall expose the active financial year **of the employee's company** to all payroll and leave computations. | Must |
| FR-10.3 | **New (3.0)** Financial-year names shall be unique within a company; provisioning and company creation seed the current year. | Must |

**As built (2026-12-07), FR-10.2:** Each company chooses in Settings (Leave) whether its leave years follow its financial year; by default they stay January to December. With it on, leave years run like the financial year (for example April to March, named "2026-27"): yearly quotas are given at its start, monthly credits count from its first month, unused days carry forward at its end, and encashment limits apply per leave year. A leave may cross 31 December but not the end of the leave year. The choice can change only until someone in the company has applied for leave. Balance pages show the leave year by name. Payroll for a month in a closed financial year cannot be calculated, recalculated or cancelled until the year is reopened, and a year cannot be closed while its payroll for any month is waiting for approval.

**As built (2026-12-04):** HR and Finance see the company's financial years on the Financial years page (Company setup), newest first, each with its months and status (current, open, upcoming, ended, closed). They add a year (prefilled with the next one), change or remove an open year, make a year current, close a year once it has ended (oldest first; closing the current year moves current to the next year) and reopen the newest closed year. Each company has its own years and names; a new company starts with the year containing today. Payroll and leave use the company's financial year as the FR-10.2 note below describes; income tax keeps the April–March year set by law.

---

### 3.11 Holiday Calendars

**Primary Actor(s):** HR Admin
**Tenancy scope:** Company-scoped (`holidays`); optional branch narrows further.

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-11.1 | The system shall support CRUD and bulk import of holiday entries, scoped to a company or a specific branch of that company. | Must |
| FR-11.2 | **New (3.0)** Provisioning and company creation shall seed the national holidays of the current year for the new company. | Should |

**As built (2026-12-04):** HR adds, changes and removes holidays (public, optional or company) for the whole company or one branch, and imports a pasted list of up to 100 (date and name per line); a holiday that clashes with one already there for the same people is refused, or skipped and listed in an import. Everyone sees the year's calendar by month with the next holiday; employees see the company-wide holidays and their own branch's only. Holidays are not counted when leave days are worked out.

---

### 3.12 Weekly-Off Configurations

**Primary Actor(s):** HR Admin
**Tenancy scope:** Company-scoped (weekly-off policies).

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-12.1 | The system shall allow configuration of a weekly-off policy and its assignment to one or more branches of the same company. | Must |
| FR-12.2 | **New (3.0)** Provisioning and company creation shall seed a default weekly-off policy. | Should |

**As built (2026-12-04):** HR chooses the company's weekly days off (any days, at least one working day) and whether the 2nd and 4th Saturday are off too; leave does not count them. New companies start with Sunday. For weekly-off policies per branch (FR-12.1 assignment) see the next note.

**As built (2026-12-07), weekly-off policies per branch (FR-12.1):** On the Holidays page HR also keeps branch policies: each has a name, its weekly days off (with the 2nd and 4th Saturday option) and the branches that follow it. A branch follows one policy at a time, and choosing it for a policy takes it from another; branches without a policy, and branches whose policy is removed, follow the company's weekly days off. Employees see their own branch's days off on the calendar, HR sees a branch's when looking at it, and leave applied for from then on counts days off by the employee's branch.

---

### 3.13 Employee Master & 360° Profile

**Primary Actor(s):** HR Admin / Employee
**Tenancy scope:** Company-scoped (`employees` carries `tenant_id` and `company_id`). Seats are counted across all companies of the tenant (FR-02.6).

*The central record of personal, employment, statutory and banking data for every employee, plus the ESS self-profile.*

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-13.1 | The system shall allow HR to create and update the full employee record (personal, employment, statutory, banking, reporting hierarchy). | Must |
| FR-13.2 | The system shall allow an employee to view their own 360° profile and self-update limited fields (phone, address) via `/employees/me`. | Must |
| FR-13.3 | The system shall encrypt PAN, Aadhaar and bank account numbers at rest using AES-GCM before persistence. | Must |
| FR-13.4 | The system shall provide organization-chart, employment-history and direct-reports views for an employee. | Should |
| FR-13.5 | The system shall support bulk employee import and export (Excel/CSV); imports are seat-checked as a batch (FR-02.6). | Should |
| FR-13.6 | **Revised (3.0)** Employee list/search shall be filtered server-side to the caller's tenant and allowed companies, defaulting to the active company. An optional company filter (by Uuid) is honoured only if it is in the caller's allowed companies; otherwise the result is empty/404. A tenant identifier is never accepted. | Must — Critical |
| FR-13.7 | The employee record shall be the central record connecting attendance, leave, payroll, expenses, assets and performance. | Must |
| FR-13.8 | **New (3.0)** Every employee shall belong to exactly one company. Department, branch, manager, shift and salary structure referenced by an employee shall belong to the same company; designation shall belong to the same tenant. | Must — Critical |
| FR-13.9 | **New (3.0)** Employee code shall be unique within the company; employee email shall be unique within the tenant. | Must |

*As built (2026-12-11), employee import (FR-13.5, FR-02.6): Employees has an Import page. HR downloads a template (an Employees sheet with the 15 columns, an Instructions sheet, and the company's branches, departments and designations), fills it in Excel or as a CSV and uploads it (.xlsx or .csv, at most 2 MB and 1,000 rows). Every row is checked first and shown with its problems in plain words per column: required values, lengths, dates (day first, or Excel dates), gender, marital status and employment type, branch, department and designation by code or name, a manager who must already be an employee of the company, and emails and PANs already used or repeated in the file. Import is allowed only when every row is fine and the seats allow the whole file; then all rows are added together with codes EMP-year-number, or none are. The old `POST /employees/bulk-import` is deprecated (sunset 2027-06-30) in favour of `POST /employees/import`. Export was already available.*

---

### 3.14 Pre-Boarding, Offer Management & E-Sign

**Primary Actor(s):** Recruiter/HR Admin
**Tenancy scope:** Company-scoped. `job_postings` and `candidates` carry `company_id` (a candidate copies the posting's); `interviews`, `job_offers` and `candidate_notes` take the company of their candidate through same-tenant foreign keys.

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-14.1 | The system shall generate a PDF offer letter (issuing company branding) and deliver it via a secure, time-bound (7-day TTL) link. | Must |
| FR-14.2 | The system shall allow the candidate to accept or decline via an anonymous token-authenticated link; the token resolves the tenant and company from the offer record, not from the request. | Must |
| FR-14.3 | The system shall allow HR to resend an offer letter and list all issued offers with status. | Should |
| FR-14.4 | The system shall track document collection status (Aadhaar, PAN, Photo, Education, Bank) during pre-boarding. | Must |
| FR-14.5 | **New (3.0)** Converting an accepted candidate to an employee shall create the employee in the offer's company and is subject to the seat cap. | Must |

**As built (2026-12-03):** FR-14.2, FR-14.3 and FR-14.5 are in place, with job postings, the candidate pipeline and interview rounds with interviewer feedback in front of them. FR-14.1 delivers the 7-day link; since 2026-12-10 the candidate downloads the letter as a PDF under the company's letterhead while the link is valid, and HR downloads any offer's PDF, drafts included. FR-14.4 moves to Onboarding.

**As built (2026-12-28), offer letters keep their word (FR-14.1, FR-14.2):** a letter keeps what it said when it was sent: later edits to the job, department, candidate or company name do not change it, and a new link carries the same letter (to change the terms, withdraw the offer and make another). The letterhead's address and logo are the company's present ones. Once the link has expired it shows nothing of the letter, only that it expired; HR can still download the PDF. An offer is answered or withdrawn once: of two answers at the same moment the later is refused. Everyone who may make offers in the company is notified when the candidate accepts or declines, with the reason. Dates in the PDF are India's, and the rupee sign in the notes is written "Rs.". The PDF cannot yet show Hindi, Gujarati or other non-Latin text; it prints "?".

**As built (2026-12-04):** FR-14.4 is delivered by Onboarding (§3.15): checklist items can ask for a document (Aadhaar, PAN, photo, education certificates, bank proof or another), the joiner hands it in, and HR accepts it or sends it back with a reason.

---

### 3.15 Onboarding Checklists & Document Verification

**Primary Actor(s):** HR Admin
**Tenancy scope:** Company-scoped (`onboarding_checklists`, `onboardings`, `onboarding_items`).

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-15.1 | The system shall allow HR to define onboarding checklists per company and verify each item (ID card, email, laptop, document checks, policy acceptance, attendance setup). | Must |
| FR-15.2 | The system shall expose per-employee onboarding status and a list of pending onboardings for the active company. | Should |

**As built (2026-12-04):** FR-15.1 and FR-15.2 are in place. HR keeps one checklist per company (owner HR, IT, Admin, Manager or the employee; due days from joining; must-do or optional; an optional document to hand in), can start from the usual Indian joining items, and starts onboarding for a new joiner, which copies the checklist with due dates. Items are marked done, documents accepted or sent back, optional items waived, and extra items added for one joiner; the onboarding completes by itself and can be cancelled with a reason. HR sees the list with in-progress, late, to-check and completed-this-month counts, and an Onboarding card on the employee profile; the joiner works their own items under My onboarding.

---

### 3.16 Employee Lifecycle (Transfers, Promotions, Exit)

**Primary Actor(s):** HR Admin
**Tenancy scope:** Company-scoped.

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-16.1 | The system shall support transfer (department/branch **within the same company**) and promotion actions with full audit history on the employee record. | Must |
| FR-16.2 | The system shall support employee resignation, HR exit clearance, termination and reactivation of a previously terminated employee (reactivation is seat-checked). | Must |
| FR-16.3 | Exit clearance shall require asset return acknowledgment before finalization. | Should |
| FR-16.4 | **New (3.0)** Moving a person to another company of the same tenant shall be performed as **exit + rehire**: the old record is exited, a new employee record with a new employee code is created in the target company and linked through `PreviousEmployeeId`. Statutory joining (PF/ESIC) restarts in the new legal entity. | Must |

**As built (2026-12-04), resignation and exit clearance (FR-16.2, FR-16.3):** An employee resigns from My workspace → Resignation, asking for a last working day (today to 180 days ahead) and giving a reason, and can withdraw it until HR accepts it. HR and the manager are told. In People → Exits, HR accepts it with the agreed last working day, or starts an exit itself for a resignation received another way or a termination. Each exit has five clearance steps (handover, access removed, final settlement, exit interview, relieving letters); HR ticks them and finance can tick the settlement. The assets still with the employee are listed, and the exit can be completed only when every step is done, every asset is returned and the last working day has come; the employee then shows as resigned or terminated from that day. HR can withdraw an exit in progress, and the employee stays. Nobody handles their own exit. Leavers keep their sign-in to see payslips and documents.

**As built (2026-12-07), moving to another company (FR-16.4, FR-25.6):** On an employee's page, Actions → Move to another company (for people who can transfer employees and use both companies). HR picks the company, the first day there (within 60 days back and 30 ahead, in a month whose payroll is not yet approved in either company), the department, designation, branch and manager there, optionally the salary, and a reason. The record here ends the day before and a new record with a new employee code starts in the other company, linked to the old one; both pages show the person's records in other companies. Their sign-in, bank accounts, emergency contacts, PAN, UAN and ESIC number go with them, and their sign-in opens in the new company; leave balances, salary history and documents stay with the old record. An open loan or advance, an asset not returned, an exit or salary revision in progress, or people still reporting to them stop the move until dealt with. A record that was continued in another company cannot be rehired.

---

### 3.17 Attendance Core & Multi-Device Synchronization

**Primary Actor(s):** Employee / HR Admin
**Tenancy scope:** Company-scoped (`attendance_records`, punches copy `tenant_id` and `company_id` from the employee).

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-17.1 | The system shall allow an employee to self check-in and check-out via GPS-tagged, optionally selfie-verified, mobile or web punch. | Must |
| FR-17.2 | The system shall accept device-pushed biometric punch logs and bulk-imported punch sheets. | Must |
| FR-17.3 | The system shall compute total working hours, late, early-exit and overtime minutes per day from raw punches. | Must |
| FR-17.4 | The system shall provide a real-time live-presence dashboard (Present / Absent / On Leave / Late) to HR and managers for the active company. | Should |
| FR-17.5 | The system shall provide an employee's own today-status and historical punch log. | Must |
| FR-17.6 | The system shall support capture via face recognition, RFID, GPS, QR code, biometric and web punch. | Must |
| FR-17.7 | **New (3.0)** Each biometric device shall be registered to one tenant, company and branch with its own API key; the device push endpoint shall derive tenant and company from the device key, never from the payload, and reject punches for employees outside that company. | Must — Critical |

**As built (2026-12-09), attendance devices (FR-17.2, FR-17.3, FR-17.7):** HR registers each biometric, card or face device on Attendance, Devices, with a name, an optional serial number and an optional branch, and gets the device's key once (Workora keeps only a fingerprint of it). The device, or the program that reads it, sends punches (employee code and time) with that key; nobody signs in on it. The key alone says which organization and company the punches belong to, and a code is matched only to employees of that company, so two companies or organizations can use the same employee codes. Every punch is kept as received, with its result: counted, unknown code, before joining or after leaving, or too old (more than 31 days) or in the future; sending the same punches again changes nothing, so a device that was offline can simply send everything again. For each employee and day the earliest punch is the check-in and the latest the check-out (an earlier web or hand-entered check-in stays), and an early-morning punch after a night shift counts for the night before. The day's status becomes Present or Late, or a half day or absence by the shift's minimum hours; days on leave, holidays and weekly offs keep their status. Late minutes (from the shift start, once past the grace period) and early-exit minutes (before the shift end) are kept for every day, also for web check-ins and approved corrections, and the daily register shows them. HR can rename a device, issue a new key (the old one stops working at once), turn a device off and on, see every received punch with its result, and upload a device's export file (code and time per line) when a device cannot send by itself. Not built: QR and RFID capture on Workora's own check-in (FR-17.6); the devices themselves do the face, card or fingerprint matching. GPS and selfie check-in: see the next paragraph.

**As built (2026-12-09), location and selfie check-in (FR-17.1):** two company settings under Attendance, both off by default: **Record check-in location** and **Selfie with check-in**. With location on, checking in or out in Workora (the Today card) asks the browser for its location and sends it with its accuracy; a location rougher than 1 km is refused, and when the employee's branch has a place set (latitude and longitude on the branch, with a button to use the current location) the distance from it is kept. When the branch also has a radius (25 to 5000 m), a punch further away is refused with the distance (up to 100 m of the reported accuracy is allowed). With selfies on, the front camera opens first (or the phone's camera, or a photo, where the browser cannot open it); the photo is reduced to at most 960 px, its type is judged by its bytes (JPG, PNG or WEBP, at most 5 MB) and it is stored only after every other check passes; checking out again replaces the earlier selfie and deletes its file. Each check-in and check-out also records how it was made: web, device, by HR, corrected or imported. An HR or correction change to a time clears that time's place and selfie; a time left as it was keeps them. The attendance register shows under each time how it was made, the distance with a map link and a Selfie button. Employees can open the register, but colleagues' places and selfies are shown only to HR and managers (attendance.manage or attendance.approve); everyone can open their own selfie, and support access needs the sensitive-data permission. Not built: a native mobile app, address lookup of the place, and face matching of the selfie.

**As built (2026-12-11), QR punch (FR-17.6):** HR adds QR points on Attendance (a name such as "Main gate" and, optionally, a branch) and gets each point's display link once. A tablet at the gate opens that link; nobody signs in on it, and it shows a QR code that changes every 30 seconds with the point, branch and company name. An employee scans the code with their phone camera, which opens the portal (signed in): the first scan of the day checks them in and a later one checks them out, with the location and selfie when the company asks for them, recorded as "QR" with the point. A code works for 30 to 60 seconds, so a photo of it sent to someone at home is soon useless; a code of a point that is turned off, of another company, or (when the point has a branch) of another branch is refused. A second scan within 2 minutes of the last one changes nothing and says when they checked in or out, so a double scan cannot check someone out at once; after checking out the day is closed. Late, early-exit and overtime are worked out as for web check-in. HR can rename a point, change its branch, make a new link (the old link and its codes stop at once) and turn a point off and on, and sees when each point was last used. RFID capture on Workora's own check-in is still not built.

**As built (2026-12-11), my attendance month (FR-17.5):** an employee can ask for one month of their own attendance as a calendar: every day of the month with what it shows, their check-in and check-out time on their branch's clock, minutes worked once checked out, whether they were late, the holiday or leave type of the day, and totals (present, of which late, half day, absent, leave, field, holiday, weekly off). A day with an attendance record shows that record (present or late counts as present, a half day as half day, and so on). Otherwise approved leave comes first, then a holiday of their branch or the whole company, then their weekly day off (their rotating roster's off day where they are on one, else their branch's or the company's, the same rule leave and payroll use), then a field visit that day; a past working day with nothing is absent. Today and later days show nothing unless leave, a holiday or a day off is already known, and days before joining or after the last day show nothing. Any year from 2000 to 2100 can be asked for; someone without an employee record is told so. On My attendance the month opens as this calendar (Monday first, today ringed, a Calendar / List switch keeps the old list), with tiles for present, late, half days, absent, on leave, field visits, holidays and hours worked, and arrows to move between months; clicking a day with wrong times asks HR to fix it.

**As built (2026-12-11), punch screen (FR-17.1):** the Today card has Punch in and Punch out side by side (the next one is the main button). Either opens one screen with the live camera when a selfie is asked for, where the employee is (street address, coordinates, accuracy and a map link) and how far that is from their branch office, in green when within the branch's radius and in red when the punch will be refused; one button takes the photo and punches. The server still decides with the same rule. The street address comes from OpenStreetMap through Workora's server: only the position is sent, at most once a second, and nearby positions reuse the answer; without an answer the coordinates show.

---

### 3.18 Attendance Policies & Overtime Engine

**Primary Actor(s):** HR Admin / Manager
**Tenancy scope:** Company-scoped (`overtime_requests`, shift thresholds).

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-18.1 | The system shall allow configuration of grace-period minutes and half/full-day thresholds per shift. | Must |
| FR-18.2 | The system shall allow an employee to submit an OT request and a manager to approve or reject it. | Must |
| FR-18.3 | The system shall generate monthly OT pay registers per company from approved OT requests. | Should |
| FR-18.4 | OT calculation shall feed the payroll engine for OT pay inclusion. | Must |

**As built (2026-12-07), day thresholds per shift (FR-18.1):** Besides the grace period, each shift can have full-day and half-day hours (both optional, in quarter hours). When an employee checks out, a day with fewer hours between check-in and check-out than the full-day hours counts as a half day, and fewer than the half-day hours as absent; the check-out message tells them. The shifts list shows each shift's thresholds. Days marked by HR, corrected or imported are not changed, and shifts without thresholds work as before.

**As built (2026-12-07), overtime pay register (FR-18.3):** Payroll → Overtime register (for people who can see payroll) shows, for a month, every employee's approved overtime worked in it: the number of requests, hours, what payroll paid and in which month, and hours still waiting for the next payroll, with the month's totals. Clicking an employee lists each request. Requests still waiting for approval are counted in a note, not in the register; rejected and cancelled ones are left out. The register downloads as a CSV file.

**As built (2026-12-07), overtime slabs (FR-18.4):** Settings (Overtime) has three more values. "Hours a day at the overtime pay rate": after that many overtime hours in a day, the rest of the day's overtime is paid at "Rate after those hours" (single and double slabs). "Rate on days off and holidays": overtime on the employee's weekly day off or a company holiday is paid at that rate for every hour. All three start off, so overtime is paid at the overtime pay rate as before until the owner sets them. Payroll uses them when it calculates the month, and each overtime request shows what it was paid.

---

### 3.19 Attendance Regularization & Corrections

**Primary Actor(s):** Employee / Manager / HR Admin
**Tenancy scope:** Company-scoped (`attendance_corrections`).

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-19.1 | The system shall allow an employee to request a punch-time correction with a mandatory reason. | Must |
| FR-19.2 | The system shall route regularization requests through Manager, then optional HR, approval, updating the attendance record on approval. | Must |
| FR-19.3 | The system shall list pending regularizations for the current approver within the approver's allowed companies. | Must |

**As built (2026-12-07), manager then optional HR approval (FR-19.2, FR-19.3):** An employee's correction goes to their manager, who approves or rejects it. Each company chooses in Settings whether HR confirms corrections: when it does, the manager's approval sends the request to HR and the attendance changes only when HR approves; when it does not (the default), the manager's approval corrects the day. HR can decide any open request, also before the manager. Nobody decides their own request, and only the employee's own manager (or HR) can decide it. The Corrections page opens on Waiting for me: the requests the person can decide now. The employee is told at each step, the manager when a request arrives, and HR when one waits for them.

---

### 3.20 Shifts & Rotating Rosters

**Primary Actor(s):** HR Admin
**Tenancy scope:** Company-scoped (`shifts`, `employee_shift_assignments`, rosters).

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-20.1 | The system shall support CRUD on shift definitions, including midnight-spanning shifts. | Must |
| FR-20.2 | The system shall allow assignment of a monthly rotating roster to employees/branches and support shift-swap requests between employees **of the same company**. | Must |
| FR-20.3 | The system shall render the monthly roster in a grid. | Should |
| FR-20.4 | The system shall support A/B/C shift patterns and weekly-off planning for shift-based businesses. | Must |
| FR-20.5 | **New (3.0)** Provisioning and company creation shall seed a default "General" shift. | Should |

**As built (2026-12-07), shift swap requests (FR-20.2):** On Shifts → Swaps an employee asks a colleague of the same company to swap shifts on one day, from tomorrow up to 60 days ahead, giving a reason. The form shows their own shift that day and the colleagues on another shift. The colleague accepts or declines; an accepted swap goes to HR, who approves or rejects it. On approval the two employees work each other's shift that day only and the roster stays as it was on other days. Nobody can be in two open swaps for the same day, HR cannot decide a swap they are part of, an approval is refused when either roster changed after the request, and the employee who asked can withdraw it until it is decided. Everyone involved is told at each step.

**As built (2026-12-11), rotating rosters (FR-20.2, FR-20.3, FR-20.4):** On Shifts → Rotations HR builds a cycle of 1 to 56 days, each a shift or a day off (for example 2 mornings, a day off, 4 evenings), and puts people on it from a start date, choosing the cycle day each one starts on so teams take turns (all at once or a whole department, up to 500). Their shifts are filled 90 days ahead and a daily job keeps extending them, so check-in, devices, swaps and attendance read them as before. For someone on a rotation, days off come from the rotation instead of the branch weekly off: leave day counts and the all-days-off refusal, loss of pay, missed-punch reminders and the day-off overtime rate follow it; holidays still apply. Giving a fixed shift ends the rotation the day before; HR can also end it on a chosen day (before the start cancels it). Once anyone has worked a rotation its days can't change and it can't be deleted, only renamed, because past days off depend on them. Shifts → Roster now opens as a month grid: one row per person, a cell per day with the shift code, Off or nothing, holidays shaded (company holidays), filterable by department and name; the old list is one click away.

---

### 3.21 Leave Types & Accrual Policy Engine

**Primary Actor(s):** HR Admin
**Tenancy scope:** Company-scoped (`leave_types`).

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-21.1 | The system shall support CRUD on leave types (CL, PL, SL, Comp-Off, Maternity, Paternity, LWP) with quota, carry-forward and encashment settings. | Must |
| FR-21.2 | **Revised (3.0)** The scheduled monthly accrual job shall run **per tenant** (one tenant context at a time) and credit balances per each company's policy; it shall never process multiple tenants in one query. | Must |
| FR-21.3 | Leave types shall be configurable per company with specific accrual and carry-forward rules; leave-type code is unique within the company. | Must |

**As built (2026-12-07), leave encashment (FR-21.1):** HR can mark a leave type as encashable, with how many days each employee may encash in a year and how many must stay in the balance. Employees ask to encash days from Leave → Encashment, seeing what they can ask for now and roughly what it pays (basic salary ÷ 26 per day); the days are held while HR decides. HR approves or rejects with a note, never their own request, and the employee can withdraw while it waits; both sides are notified. Approved days count as used (and are shown as encashed on the balance) and are paid as "Leave encashment" in the next payroll run for a month ending after the approval; cancelling that run makes them payable again.

**As built (2026-12-07), accrual and carry forward (FR-21.1–21.3):** Each leave type is credited either all at the start of the year or month by month (a twelfth of the yearly days at the start of each month), and can carry up to a set number of unused days into the next year. A background job runs every six hours, one tenant at a time and one company at a time, crediting the new month and carrying last year's unused days (or, for someone with no balance last year, the whole year's days) up to the limit for employees who joined before the year began; it never credits or carries twice. HR can run it at once from the Leave types page. Balances show how many days were carried. Encashment is described above.

---

### 3.22 Leave Requests & Balance Management

**Primary Actor(s):** Employee / Manager / HR Admin
**Tenancy scope:** Company-scoped (`leave_requests`, `leave_balances`, `leave_approvals`).

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-22.1 | The system shall allow an employee to submit a leave request (including half-day) with reason and optional attachment, using only leave types of their own company. | Must |
| FR-22.2 | The system shall route leave requests through Manager approval, then HR when the duration exceeds the configured threshold (e.g., > 3 days). | Must |
| FR-22.3 | The system shall decrement the leave balance on final approval and restore it on cancellation. | Must |
| FR-22.4 | The system shall provide the caller's real-time balance and a team leave calendar for the active company. | Must |
| FR-22.5 | Unauthorized absences shall automatically be marked LOP for payroll. | Must |

**As built (2026-12-28), who decides leave (FR-22.2):** At the manager step, only the employee's own direct manager (with the approve-leave permission) or HR (manage-leave) can approve or reject; at the HR step only HR can. Nobody decides their own leave. Cancelling leave for someone else follows the same rule: their manager or HR. A request from someone without a manager who can approve goes to HR.

**As built (2026-12-07), loss of pay from absences (FR-22.5):** Days HR marks absent (a half day counts half) become loss-of-pay days in that month's payroll, unless an approved leave covers the day or it is a holiday or weekly day off. Days without any attendance record are not treated as absences, so companies that do not track attendance are not docked.

---

### 3.23 Salary Structures, Payheads & Templates

**Primary Actor(s):** Finance/HR Admin
**Tenancy scope:** Company-scoped (`salary_structures`, payheads, `employee_salary_assignments`).

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-23.1 | The system shall support CRUD on payheads with type (Earning/Deduction), category and calculation method (flat, % of basic, % of gross, formula). | Must |
| FR-23.2 | The system shall allow creation and assignment of a salary structure (CTC breakdown) to an employee of the same company with an effective-from date. | Must |
| FR-23.3 | Salary structures shall include Basic, HRA, Conveyance, Special Allowance, Bonus, Incentive and other earnings/deductions. | Must |
| FR-23.4 | **New (3.0)** Provisioning and company creation shall seed default payheads for the new company. | Should |

**As built (2026-12-07), PF and ESI wages (FR-23.1):** Each earning payhead and structure line says whether it counts towards PF wages and towards ESI wages. PF wages are the basic and the earnings ticked for PF (for example dearness allowance or a special allowance); ESI wages are the basic and the earnings ticked for ESI, which new earnings are unless they are reimbursements. A reimbursement cannot count towards either, and deductions never do. Deduction formulas can use them, such as `MIN(PF_WAGES * 0.12, 1800)` or `IF(ESI_WAGES > 21000, 0, ROUND(ESI_WAGES * 0.0075, 2))`. Payroll keeps both on every payslip; the compliance report, the employer's PF and ESI and the EPF and ESIC returns use them (payslips from before keep the basic as PF wages and gross less reimbursements as ESI wages).

**As built (2026-12-07), formula payheads (FR-23.1):** A payhead or a salary structure line can be worked out by a formula, such as `MIN(BASIC * 0.12, 1800)` for PF capped at the wage ceiling, `1600 * PAID_DAYS / MONTH_DAYS` for a prorated allowance, `MAX(0, 50000 * PAID_DAYS / MONTH_DAYS - BASIC - HRA - CONV)` for a special allowance that makes up a fixed CTC, or `IF(GROSS > 21000, 0, ROUND(GROSS * 0.0075, 2))` for ESI. Formulas use the basic, the paid and month days, the lines worked out before them and, in deductions, the gross, with + - * /, brackets, comparisons and MIN, MAX, ROUND, FLOOR, CEIL, ABS and IF. Earnings come first, then % of gross earnings, then deductions; a formula that uses a later line, an unknown name or its own code is refused with the reason, and a formula never pays below zero. The structure form shows the formula in the line and works its example out on the server; payroll and payslips use the same order.

**As built (2026-12-04), payheads (FR-23.1, FR-23.4):** Finance keeps the company's payheads on Payroll → Payheads: earnings and deductions with a code, a category (fixed, variable, reimbursement, statutory), a fixed amount or a % of basic or gross, and whether income tax applies. Each shows how many salary structures use it. A used payhead keeps its code and cannot be removed but can stop being offered; PF, ESI, PT and TDS must stay deductions because compliance returns read them. New companies start with ten usual payheads, and missing ones can be added back with one button. The salary structure form offers the payheads to add as lines; structures keep their own copy, so changing a payhead does not change structures already built. For formula payheads and for the earnings that count as PF and ESI wages see the notes on each.

---

### 3.24 Salary Revisions & Increment History

**Primary Actor(s):** HR Admin / Finance
**Tenancy scope:** Company-scoped.

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-24.1 | The system shall allow a percentage or flat salary revision with future or retrospective effective date, subject to approval. | Must |
| FR-24.2 | The system shall retain full revision history per employee. | Must |
| FR-24.3 | Revision workflow shall route Manager → HR → Finance. | Should |

**As built (2026-12-07), salary arrears (FR-24.1):** A raise can be dated up to twelve months back, into months whose payroll is already approved or paid; a cut still starts after the last paid month. When finance approves it, each month already paid at the old salary is worked out again at the new salary and structure for the days paid that month, and the difference is owed as arrears. The employee is told the amount, and the next payroll pays it as "Salary arrears" on the payslip. The revision shows each month's arrears and whether it was paid. Cancelling that payroll makes the arrears owed again; cancelling a month the arrears were worked out against drops them (the month is then paid at the new salary), and is refused once they have been paid.

**As built (2026-12-04), salary revisions (FR-24.1 to FR-24.3):** People → Salary revisions. A manager proposes a change to a direct report's monthly basic, as a percentage or an amount, from a date, with a reason and optionally a move to another salary structure; HR and finance can propose for anyone. HR reviews it and sends it to finance (HR's own proposals go straight to finance), and finance approves it; either can reject it with a reason at their step, and the proposer can withdraw it while it waits. On approval the old salary ends the day before and the new one starts, so payroll for that month onwards uses it. A cut may be dated in the past only while that month's payroll is not approved; a raise may reach back into paid months (see the salary arrears note). Nobody proposes or decides on their own salary, and an employee has one revision waiting at a time. Each step is notified. The revisions and the salary history (every salary with its dates) together are the employee's increment history. The module is in the Professional and Enterprise plans.

---

### 3.25 Loans, Advances & EMI Recovery Engine

**Primary Actor(s):** Employee / HR / Finance
**Tenancy scope:** Company-scoped (`loan_records`, `loan_emi_schedules`).

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-25.1 | The system shall allow an employee to apply for a salary advance or loan, and HR/Finance to approve, reject or disburse it. | Must |
| FR-25.2 | The system shall generate an amortization schedule visible to the employee and Finance. | Must |
| FR-25.3 | The system shall pull the active monthly EMI of any `Approved`/`Active` loan into the `LOAN_RECOVERY` deduction of the employee's company payroll run. | Must |
| FR-25.4 | The system shall support loan foreclosure. | Should |
| FR-25.5 | Loan approval workflow: Employee → HR → Finance. *As built (2026-12-10): HR (loans.review) sends a request to finance with an optional note or rejects it; finance (loans.approve) approves with the payout date or rejects it; the owner, holding both, approves in one step. The employee can withdraw at either step.* | Must |
| FR-25.6 | **New (3.0)** An open loan shall block the exit-and-rehire move to another company (FR-16.4) until settled or explicitly closed by Finance. | Should |

**As built (2026-12-07), closing a loan early (FR-25.4, FR-25.6):** On Loans, opening an active loan shows "Close loan early" to people who approve loans. They choose whether the employee paid off the balance or the company writes it off, the day it was settled (from the payout date to today) and a note such as the payment reference or the reason. The loan closes, its remaining instalments show as Settled, and payroll stops deducting them; a payroll already calculated for the month must be calculated again before approval. Nobody can close their own loan. The employee is notified and sees on My loans how much was paid off or written off and when. A closed loan no longer stops a move to another company.

---

### 3.26 Expense Claims & Reimbursements

**Primary Actor(s):** Employee / Manager / Finance
**Tenancy scope:** Company-scoped (`expense_claims`). Receipt files stored under the tenant/company folder.

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-26.1 | The system shall allow an employee to submit an expense claim with category, amount and a mandatory receipt file. *As built (2026-12-10): a claim without a receipt is refused, in the API and the portal form; travel-allowance claims made by the system are exempt.* | Must |
| FR-26.2 | The system shall route claims Manager → Finance before reimbursement eligibility. | Must |
| FR-26.3 | The system shall aggregate `FinanceApproved` claims into the `EXPENSE_REIMBURSEMENT` non-taxable earning of the current company payroll cycle. | Must |
| FR-26.4 | Expense workflow: Employee → Manager → Finance. | Must |

---

### 3.27 Field Employee Live GPS Tracking & Visit Logs

**Primary Actor(s):** Field Employee / Manager
**Tenancy scope:** Company-scoped (`field_visits`, `field_gps_pings`; pings partitioned by `tenant_id` when volume requires).

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-27.1 | The system shall accept periodic live GPS pings from field employees. | Must |
| FR-27.2 | The system shall allow check-in/out of a client visit with geotagged coordinates, notes and signature. | Must |
| FR-27.3 | The system shall compute distance travelled per visit and provide travel-allowance reports. | Should |
| FR-27.4 | The system shall provide managers a real-time map of field employees of their allowed companies. | Should |

**As built (2026-12-04):** Field employees check in when they reach a client (client, purpose, optional address; the phone's location is saved) and check out with notes; one visit is open at a time, and nobody can check in or out for someone else. While "share my location" is on and the page is open, the phone's location is sent every 2 minutes; locations that failed to send go with the next one (FR-27.1). Kilometres are worked out by Workora from the day's locations, leaving out inaccurate and impossible jumps, both for the day and for the way to each visit (FR-27.3, without travel-allowance claims yet). HR sees everyone in the company and a manager their direct reports on the Field team page: who is out today, online in the last 15 minutes, on which visit, last seen with a map link, visits, km and battery, each person's day with a route sketch, and a visit list with search and total km (FR-27.4; the live map is described below). For signatures and photos see the next note.

**As built (2026-12-08), signatures and photos (FR-27.2):** When checking out, the client can sign on the phone's screen (with a finger, pen or mouse) and the employee enters the signer's name; up to 5 photos (JPG, PNG or WEBP, 5 MB each) can be added at check-out or at any time during the visit, with where they were taken when the phone gives a location. Signing again replaces the signature. Only the person on the visit adds or removes them, and only while the visit is open or on the day of the check-out (India time); after that they are kept as they are. The signature and photos show under the visit on My field visits, on a person's day and in the visit list; whoever may see the visit (the employee, their manager, HR) can open them, and Workora support cannot without access to sensitive data. A file that is not really the image it claims to be is refused.

**As built (2026-12-08), travel allowance (FR-27.3):** A company can pay a travel allowance per kilometre (Settings, Field work; off until a rate of 0.50 to 100 per km is set). It is worked out from the kilometres Workora already computes on the way to each client visit. On My field visits an employee picks a month and sees its visits, kilometres and allowance at today's rate; once the month is over they claim it with one button. The claim is an ordinary Travel expense claim, dated the month's last day with the kilometres, rate and visits in its description, and is approved and paid with payroll like any other expense claim; it keeps the rate it was made at, so a later change of rate does not change it. A month can be claimed once while its claim is not rejected; after a rejection the employee sees the reason and can claim again. The largest expense claim setting also limits it. The Field team page has a Travel allowance tab for a month: each person's visits, kilometres, allowance and the state of their claim, with totals and an Excel download; HR sees everyone in the company, a manager their direct reports.

**As built (2026-12-08), live map (FR-27.4):** The Field team page has a Map tab showing where each person was last seen on the chosen day, on a street map: a green marker with their initials when they were online in the last 15 minutes, grey otherwise, and a label with when they were last seen and the client they are with. Clicking a marker opens their day. A person's day (from the board, the map or the visit list) and My field visits show the route on the map with check-ins, check-outs and the last place. The map can be dragged, zoomed and fitted back to everyone, and refreshes with the board every minute. Map images come from OpenStreetMap unless the installation names another tile server; it can also be turned off, and routes are then drawn as before without a map.

**As built (2026-12-11), all companies on the field board (FR-27.4):** The field board and its map can show every company the person may use at once (`allCompanies=true` on the board); without it they show the active company as before. Each company is judged by the same rule as the active one: someone who manages field work sees everyone there, a manager sees their own direct reports there (through their employee record in that company), and a company where neither holds is left out; companies of another organization are never included. Every person on the board now carries their company's name and id, with or without the flag. A person's day opens for anyone in a company the viewer may use, checked by the same rule in that person's company, so clicking someone of another company on the board or map works. On the web, a person with more than one company gets a This company / All my companies switch on the board and map; with all, the board has a Company column and map labels name the company.

---

### 3.28 Payroll Calculation Core & Disbursement

**Primary Actor(s):** Payroll Officer / Finance / HR Director
**Tenancy scope:** Company-scoped (`payroll_runs`). **Payroll is always run per company (legal entity)**; one run per company per month.

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-28.1 | **Revised (3.0)** The system shall allow a Payroll Officer to initialize a draft payroll run for the **active company** (optionally narrowed to a branch) and month. Only one regular run per company per month is allowed. | Must |
| FR-28.2 | The system shall compute per employee: payable days, LOP days, OT hours, gross earnings, statutory deductions, loan recovery, expense reimbursement and net salary. | Must |
| FR-28.3 | The system shall route the run through a configurable multi-level approval chain (HR → Finance → Leadership) before locking. | Must |
| FR-28.4 | The system shall generate PDF payslips (issuing company branding) and a bulk ZIP, and publish payslips to ESS on approval. | Must |
| FR-28.5 | The system shall export a bank-ready NEFT/RTGS file for an approved run. | Must |
| FR-28.6 | Locked runs shall not be editable; corrections use an off-cycle adjustment run. | Must |
| FR-28.7 | The engine shall pull data from Employee Master, Salary Structure, Attendance, Leave (LOP), OT, Bonus/Incentive, Loan EMI, Expense Reimbursement and Statutory Deductions **of the same company only**. | Must — Critical |
| FR-28.8 | **New (3.0)** A TenantAdmin/Finance user with access to several companies shall have a consolidated read-only payroll-cost view across those companies; processing remains per company. | Should |

**As built (2026-12-11), payroll per branch (FR-28.1):** A month's regular payroll is run either once for the whole company or separately for each branch, never both, so each employee is paid by one regular run a month. A branch run pays only the people of that branch who worked in the month (the same rule as before, narrowed to the branch); people outside every active branch can only be paid by a company-wide run. Payroll refuses, in plain words, a company-wide run when the month already has one or has branch runs (naming the branches), a branch run when the month is run for the whole company, a second run for the same branch, and a branch that is not an active branch of the company. Cancelled runs do not count, and a cancelled run of the same company or branch is calculated again instead of a new one; bringing a cancelled run back is refused when it would clash with the runs made since. Off-cycle runs stay company-wide and need one approved or paid regular run in the month. Runs show their branch, and a coverage view lists the active branches with their people and runs, so payroll can see which branches still need a run. Approvals, payslips, the bank file and the payslip ZIP work per run as before; notices name the branch. The statutory report and PF, ESI and PT returns add up every run of the month and are filed once every run is approved (the report links the run still waiting). Form 16, TDS statements, gratuity and bonus, reports and the consolidated view already add up payslips, and the dashboard shows the latest month's least advanced status and the month's cost from every regular run. On the web, Run payroll asks Who: the whole company or one branch, with each branch's head count. A choice the month no longer allows is greyed out with the reason, a branch that already has a run cannot be picked, and a box lists the month's runs so far with their status. The runs list has a Who column and a branch run's page names the branch.

**As built (2026-12-08), consolidated payroll (FR-28.8):** Payroll has an All companies tab for anyone who may see payroll. It shows the payroll cost of every company the user may see, month by month, from the start of the financial year (April) to the current month by default, or for any range of up to 24 months. Only approved and paid runs count; runs that are calculated but not approved are left out and counted, with a notice, and cancelled runs are ignored. Cost is gross pay plus the employer's PF and ESI, worked out from each payslip with the statutory rules (only where the employee paid PF or ESI). The page has totals for cost, gross, employer PF and ESI, and net pay; a table of each company's cost in each month with month and company totals (hovering a figure shows its gross, deductions, net and payslips; months with a run not approved are marked; an asterisk marks an off-cycle run); and a table per company over the period. It is read-only: payroll is still calculated, approved and paid in each company. A user limited to one company sees only that company.

**As built (2026-12-08), payroll approval chain (FR-28.3):** Payroll has an Approval levels page where someone who manages settings sets up to five levels for the active company, in order, each with a name (for example HR, Finance, Leadership) and the role whose holders sign it. Only roles that may approve payroll can be chosen; payroll staff and approvers see the levels but cannot change them. With levels, approving a calculated run signs the level waiting: levels sign in order, one person signs only one level of a run, and the last signature approves the run (and settles overtime, claims and loan instalments as before). The run page shows each level as signed (by whom and when), waiting or later, the history, and an Approve as <level> button that explains why it is not available to someone whose turn it is not. The people of the next level are notified. Anyone who signs a level can send a calculated run back with a reason: the signatures are cleared, the reason is kept in the history, and the payroll team is notified. Calculating the run again or cancelling it also clears the signatures. Changing a level's role means that level must be signed again; levels not changed keep their signatures. A role used by a level cannot be deleted. Without levels, one approval approves a run, as before. When a run is calculated (created, calculated again, or an off-cycle run added) with payslips, the holders of the first level's role are told it waits for them; without levels, everyone who may approve payroll is told it is ready for approval (added 2026-12-08). The person who calculated it is not told.

**As built (2026-12-08), payslip ZIP (FR-28.4, in part):** On an approved or paid run, someone who may export payroll downloads every payslip as a ZIP (`payslips-2026-11.zip`, or `payslips-2026-11-off-cycle-3f2a9c1e.zip` for an off-cycle run). It holds one HTML page per employee and `index.html`, which lists everyone with gross, deductions and net pay and their totals, linking to each page. A page carries the issuing company's name, address, contact details, tax and registration numbers and its logo (only a web address), the employee's code, designation, department, joining date, paid and loss-of-pay days, the earnings and deductions with their totals, net pay (in words, the Indian way, for rupees) and whether it is paid. Pages print on one A4 sheet from any browser, which also saves them as PDF; no PDF library is used. Leavers keep their pages. Every value is HTML-encoded. Runs not approved yet, cancelled runs and runs without payslips are refused with the reason. Since the PDF payslips below, the ZIP also holds each payslip as a PDF.

**As built (2026-12-08), PDF payslips (FR-28.4, complete):** Payslips are also real PDF files, made on the server. On an approved or paid run, anyone who may see payroll opens a payslip and takes Download PDF (`payslip-2026-11-e001-asha-rao.pdf`, with `-off-cycle-3f2a9c1e` for an off-cycle run). An employee does the same from My payslips, for their own payslips only; someone else's payslip, or one whose run is not approved yet, reads as not found. The PDF is one A4 page (more when there are many lines, each following page saying whose payslip it continues) with the same content as the printable page: the company and its details, the employee's facts, earnings and deductions side by side with totals, net pay with the amount in words for rupees, and whether it is paid. It uses the standard Helvetica fonts, so rupees are written "Rs.", and no logo is drawn. The run's ZIP holds each payslip as a page and as a PDF, and its index links both.

**As built (2026-12-07), off-cycle adjustment runs (FR-28.6):** Once a month's payroll is approved it cannot be calculated again; corrections are made with an off-cycle run from the Payroll page. Payroll staff choose the approved or paid month, give a reason, and enter adjustments per employee: amounts paid (arrears, a missed bonus) or recovered (excess pay), never leaving anyone's net below zero. Each employee gets a separate off-cycle payslip, which is approved, paid and exported to the bank like the month's payroll and shows in the employee's payslips marked Off-cycle. A month can have several off-cycle runs, and its payroll cannot be cancelled while any stand. Statutory deductions are not worked out on off-cycle payslips, and the monthly statutory returns cover the regular payroll only.

**As built (2026-12-07), payable and LOP days (FR-28.2):** Each leave type is paid or unpaid; Loss of Pay is unpaid. Every payslip records its paid days and loss-of-pay days: approved unpaid leave (working days only) and absences reduce the days paid, and basic and fixed pay are prorated by them. The run's payslip list shows paid days, and the payslip shows both figures. Leave approved after the payroll was calculated is included when it is calculated again.

---

### 3.29 Statutory & Compliance Engine (PF, ESIC, PT, TDS, Gratuity, Bonus)

**Primary Actor(s):** Finance / Compliance Officer
**Tenancy scope:** Company-scoped. All registrations (PF establishment code, ESIC code, PT registration, TAN) and exports are per company.

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-29.1 | The system shall compute EPF at 12% of (Basic + DA) subject to the wage ceiling, split into EPS (8.33%) and EPF (3.67%) employer contribution plus EDLI/admin charges. | Must |
| FR-29.2 | The system shall compute ESIC at 0.75% (employee) / 3.25% (employer) of gross wages for employees earning ≤ ₹21,000/month. | Must |
| FR-29.3 | The system shall compute Professional Tax per state slab schedules (Maharashtra, Karnataka, Gujarat, Tamil Nadu, West Bengal), using the company's/branch's state. | Must |
| FR-29.4 | The system shall compute monthly TDS by tax regime (Old vs New u/s 115BAC), Chapter VI-A deductions, HRA exemption and annualized projection. | Must |
| FR-29.5 | Employees shall submit tax-declaration proofs and Finance shall verify them. | Must |
| FR-29.6 | **Revised (3.0)** The system shall export EPF ECR (.txt), ESIC monthly return (.csv), PT state return and Form 16 Part A/B **for the active company**, using that company's registration numbers; exports are blocked with a validation error if the required registration is missing. | Must |
| FR-29.7 | The system shall compute gratuity provisions and statutory bonus (8.33%–20%). | Should |

**As built (2026-12-07), professional tax by state (FR-29.3):** Each branch can be given its Indian state. Payroll deducts professional tax on every payslip of an employee whose branch is in Maharashtra, Karnataka, Gujarat, Tamil Nadu, West Bengal, Andhra Pradesh or Telangana, from the month's wages (gross less reimbursements) by that state's slabs, including Maharashtra's limit for women and the higher February amount. A salary structure that already has its own PT component keeps it instead, and branches in other states (or with no state) deduct nothing. The amount shows on the payslip as "Professional tax" and in the compliance summary and PT return.

**As built (2026-12-07), TDS computation (FR-29.4):** For employees of a branch in India, payroll works out the month's income tax: it projects the year's income from what was already paid this financial year plus this month's pay for each month left, takes off the deductions of the employee's regime (the standard deduction; under the old regime also professional tax, 80C, 80D, home-loan interest, other deductions and the HRA exemption, from the employee's declaration), applies the current slabs, rebate, surcharge and cess, and deducts the year's tax less what was already deducted, spread over the months left. Without a declaration (or with a rejected one) the new regime applies. A salary structure with its own TDS component keeps it instead. The amount shows on the payslip as "Income tax (TDS)" and in the employee's TDS statement.

**As built (2026-12-28), tax amounts corrected (FR-29.4):** Pay from an earning marked "not taxable" is left out of taxable income under both regimes; HRA and LTA are never left out by the mark, because their exemption depends on the rent paid and on proof of travel. The HRA exemption counts 50% of basic when the employee declares they rent in Delhi, Mumbai, Kolkata or Chennai, and from 2026-27 also in Bengaluru, Hyderabad, Pune or Ahmedabad; elsewhere 40%. Just above each surcharge step (50 lakh, 1, 2 and 5 crore) the tax with surcharge grows by no more than the income (marginal relief). Under either regime an employee can declare the taxable salary and tax of an earlier employer in the year; pay and tax from another company of the organization, before a move, count by themselves. Months paid since April 2026 are counted the same way, so the months left correct the year's tax. HR can reopen a verified declaration (after reopening proof checking, if closed), which the employee is told; nobody reopens their own, and what it says counts until it is changed. Form 16 shows not-taxable pay and other employers' salary and tax on their own lines. A declaration made in the old company is not carried over on a move: until the employee declares again, the new regime applies.

**As built (2026-12-08), tax-declaration proofs (FR-29.5):** Under the old regime, an employee uploads proofs on My tax for the sections they declared (80C, 80D, rent, home-loan interest, other): the amount each shows, what it is, and a PDF, JPG or PNG of up to 5 MB (the type is checked from the file itself), at most 20 per declaration, for the current or next financial year. They see each proof's state and can take back one Finance has not checked. Someone who may manage compliance opens each proof from the declaration and verifies it or rejects it with a reason, which the employee is told in a notification; nobody checks their own. Each section shows what was declared, verified and still to check, and what tax uses. Once the declaration is verified and every proof checked, Finance closes proof checking: from then on payroll works out TDS from the verified proofs, never more than declared per section, and nothing more can be uploaded or decided. Checking can be reopened, which puts tax back on the declared amounts. The declarations list shows how many proofs wait. Proof files are not opened in support mode without access to sensitive data.

**As built (2026-12-28), tax without a PAN (FR-29.4):** An employee whose PAN is not on file pays 20% of taxable income, without cess, or the normal tax when that is higher. It applies above the tax-free slab (4 lakh in the new regime, 2.5 lakh in the old), also when the rebate would make the normal tax nil. Months already paid are not caught up. The payslip line says "Income tax (TDS) at 20%, no PAN"; the employee's page, the TDS statement and the tax form say the PAN is missing. Once HR adds it, later months in the year deduct less until the extra is used up; anything left is claimed in the employee's own return.

**As built (2026-12-28), No PAN warning (FR-29.4):** Until a payroll run is approved, its page lists everyone taxed at 20% because no PAN is on file, with the amount and a link to the employee. When the PAN has been added since, it says to calculate again. The approval dialog repeats the number of people. It does not stop the approval.

**As built (2026-12-28), addresses and signatory on the tax form (FR-29.6):** The company profile has the name and designation of the person who signs the tax certificates; both or neither. The tax form shows them with the employer's and employee's addresses and the day the copy was made, and says the copy is not signed. Anything missing reads "Not on file" or "Not set on the company profile".

**As built (2026-12-28), the tax form is a working copy (FR-29.6):** The PDF is titled Form 16 for 2025-26 and Form 130, with a Tax Year, from 2026-27. It says it is not the tax certificate, which the employer downloads from TRACES. Months in service without approved payroll are named. The balance or refund shows only once every month is paid. It says whether HR verified the declaration, has not yet, or sent it back, or that there is none. Years before 2025-26 are refused, because their tax rates were different. Workora support staff without access to sensitive data cannot download it or a payslip PDF.

**As built (2026-12-10), registrations and Form 16 (FR-29.6):** The EPF ECR, ESIC and PT exports are refused until the company's PF establishment code, ESIC employer code or PT registration number is on its profile, and the file names carry it. HR (with export rights) and the employee themself download Form 16 for a financial year as a PDF under the company's letterhead: Part A with the company's TAN and PAN, the employee's PAN, the period and each quarter's pay and tax deducted, and Part B with the salary and tax worked out by the same rules payroll uses. It is refused without the company's TAN and PAN; a year not yet over is marked year to date, and the PDF points to TRACES for the section 203 certificate.

**As built (2026-12-07), gratuity and statutory bonus (FR-29.7):** Compliance → Gratuity shows, for a chosen date, everyone in service with their service, the years that count (a part year over six months counts as one), monthly basic and gratuity (15 days' basic per year, at most 20,00,000), marking those with five years completed as payable, and the company's total provision. Compliance → Bonus shows the statutory bonus for a financial year at a rate from 8.33% to 20%, from the year's approved payroll: months with basic up to 21,000 count, on basic up to 7,000 a month; people whose basic was above 21,000 all year are counted as not eligible. Both are reports; paying gratuity or bonus is still done outside payroll.

---

### 3.30 Asset Management & Allocation Lifecycle

**Primary Actor(s):** HR Admin / Employee
**Tenancy scope:** Company-scoped (`assets`). An asset can be assigned only to an employee of the same company.

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-30.1 | The system shall support registration, update, assignment, return, maintenance logging and retirement of assets. | Must |
| FR-30.2 | Asset return acknowledgment shall be part of exit clearance. | Must |
| FR-30.3 | An employee shall see their own assigned assets. | Must |
| FR-30.4 | Asset types shall include Laptop, Mobile, Monitor, Vehicle, ID Card and other equipment. | Should |

**As built (2026-12-07), asset maintenance log (FR-30.1):** Sending an asset for repair asks for the day, what is wrong and, optionally, who repairs it; an asset taken back from an employee as needing repair starts a repair with the condition noted. When it comes back, HR enters the day, the cost, what was done and the repairer if not given before, and the asset returns to stock. Retiring an asset that is in repair records the repair as written off. Each asset's page lists its repairs with how long each took and the total spent, and Assets → Repair log lists the company's repairs, either those still open or those of a year, with how many are in repair now and what the listed ones cost.

---

### 3.31 Task Management & Operational SLAs

**Primary Actor(s):** Manager / Employee
**Tenancy scope:** Company-scoped (`task_items`). Assignee must belong to the task's company.

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-31.1 | The system shall support creation, assignment, status update (ToDo → InProgress → InReview → Completed/Cancelled) and deletion of tasks. | Must |
| FR-31.2 | The system shall provide "My Tasks" and "Team Tasks" views. | Must |

---

### 3.32 Performance Management (OKRs, KPIs & 360° Reviews)

**Primary Actor(s):** Manager / Employee / HR Admin
**Tenancy scope:** Company-scoped (`appraisals`, review cycles, goals).

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-32.1 | HR shall create review cycles per company; employees set weighted OKR/KPI goals within a cycle. | Must |
| FR-32.2 | Employees submit self-reviews and managers submit reviews against the same goals. | Must |
| FR-32.3 | HR/management finalize the rating, closing the cycle for that employee. | Must |

**As built (2026-12-04), Training:** there is no separate FR section for training; it ships with this module and needs the `PERFORMANCE` module. HR creates programs (category, classroom, online or external, trainer, place or link, dates, optional seat limit, whether employees may sign up themselves) as drafts and announces them. HR nominates anyone or a whole department, managers nominate their own reports, and employees sign up for open programs before the first day; people can withdraw before the first day. HR marks a program as held, which completes everyone still enrolled, and records single outcomes (completed with an optional 0–100 score, or not completed); the employee rates a completed program 1–5 once. HR sees Training under People and a Training card on the employee profile; employees see My training (their programs and the ones open for sign-up).

---

### 3.33 Helpdesk & Employee Ticketing

**Primary Actor(s):** Employee / Support Agent
**Tenancy scope:** Company-scoped (`helpdesk_tickets`, comments copy from ticket). Tenant helpdesk is internal to the tenant — distinct from platform support (§4.4).

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-33.1 | Any authenticated employee shall raise a ticket with category, priority and description. | Must |
| FR-33.2 | The system shall support assignment to an agent of the same tenant, threaded comments, resolution and closure. | Must |
| FR-33.3 | Employees see "My Tickets"; HR/IT see the company ticket queue for their allowed companies. | Must |
| FR-33.4 | Categories: Payroll, Attendance, IT, HR Policy, General. | Should |

---

### 3.34 Documents Hub & Compliance Expiry Engine

**Primary Actor(s):** HR Admin / Employee
**Tenancy scope:** Company-scoped (`documents`). Files stored under `tenants/{tenantUuid}/companies/{companyUuid}/…`.

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-34.1 | The system shall allow secure upload, metadata update and download of employee/company documents. | Must |
| FR-34.2 | The system shall list documents expiring within the next 30 days. | Should |
| FR-34.3 | Employee documents include Aadhaar, PAN, Photo, Education Certificates, Bank Details and others. | Must |
| FR-34.4 | **New (3.0)** Downloads shall be served only through the API after the document record passes tenant/company filters, via a short-lived signed URL; storage paths are never guessable across tenants. | Must — Critical |

**As built (2026-12-04):** HR uploads employees' documents (verified at once) and company documents, which can be shown to every employee (policies, holiday lists, forms) or kept to HR. Employees hand in their own documents; HR verifies them or sends them back with a reason, and the employee can upload a new file until it is verified. Each document has a category, optional issue and expiry dates; HR filters what expires within 30 days or has expired (FR-34.2). Files (PDF, JPG, PNG, WEBP, Word; at most 10 MB) are stored privately under the tenant/company folder and streamed through the API after the access check, rather than through a signed URL (FR-34.4). Managers do not see their reports' documents. Deleting hides a document; the file is kept.

---

### 3.35 Policies & Versioned Digital Acknowledgments

**Primary Actor(s):** HR Admin / Employee
**Tenancy scope:** Company-scoped (`policies`, versions, acknowledgments).

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-35.1 | HR shall create a policy for a company and publish successive versions. | Must |
| FR-35.2 | The system shall record employee digital acknowledgment of a published version. | Must |
| FR-35.3 | HR shall see an acknowledgment compliance report for the company. | Should |

**As built (2026-12-04):** HR writes a policy as a draft (text, an optional PDF or Word file, or both; a category, a summary, an effective date and a change note) and publishes it; later changes go into a new draft version copied from the one in force, so published versions never change and every version stays readable. Policies can be archived (hidden from employees) and restored; only never-published drafts are deleted. When a policy asks for acknowledgment, each employee confirms the version in force; every new version asks again. HR sees, for the version in force, who acknowledged and who has not, by department. Employees see published policies only, with those waiting for them marked. No IP address is recorded. Existing policies were imported as published version 1, category Other.

---

### 3.36 Workora AI Assistant & Dynamic Reports Engine

**Primary Actor(s):** All Users / HR Admin
**Tenancy scope:** Runs entirely inside the caller's tenant context; reports are per active company, with a TenantAdmin consolidated view across allowed companies.

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-36.1 | Any authenticated user shall ask natural-language questions (leave balance, policy lookup, payslip, attendance summary) and receive an intent-routed answer. | Must |
| FR-36.2 | The system shall provide standard reports: headcount, attrition, payroll cost trend, leave utilization — per company, and consolidated across allowed companies for TenantAdmin. | Should |
| FR-36.3 | The system shall provide a dynamic report builder with Excel export. | Could |
| FR-36.4 | All AI-triggered retrieval shall respect the same tenant, company and permission checks as the equivalent API call — the AI assistant is not a bypass path. | Must — Critical |
| FR-36.5 | The assistant shall support attendance, leave, payroll, policy, document and task queries with role-based access. | Should |
| FR-36.6 | **New (3.0)** Any context sent to an external AI model shall contain data of the caller's tenant only; no cross-tenant data or embeddings shall be shared. | Must — Critical |

**As built (2026-12-04), reports (FR-36.2, part of FR-36.3):** Reports has headcount (by status, department, branch, gender, employment type, with a 12-month trend), attrition (leavers over average headcount, by month and department, with the leavers), leave (approved days against days allocated, by leave type, department and month), attendance (a month by department) and payroll cost (approved payroll of up to 24 months, the latest month by department). HR and payroll see the active company, and people with more than one company can combine them; managers see their direct reports; payroll cost needs payroll access. Every report downloads as an Excel file. For the report builder (FR-36.3) see the next note.

**As built (2026-12-07), report builder (FR-36.3):** Reports has "Build your own": choose the data (employees, leave requests, attendance, overtime, or payslips for people who see payroll for the whole company), the columns, the period (up to a year), filters (is, is not, contains, more than, less than), a column to group by (with the number of rows and totals) and the order. The first 200 rows show on screen, and people who may export download every row (up to 50,000) as an Excel file with a summary of what was chosen. The same people see the same data as in the standard reports: HR and payroll the company (or every company they may combine), managers their team. A report can be saved, kept private or shared with the company; only the person who saved it can change or delete it.

**As built (2026-12-04), AI assistant (FR-36.1, FR-36.4 to FR-36.6):** "Ask Workora" answers questions about the person's leave balance, today's and this month's attendance, latest payslip, documents and open tasks, and the company's published policies and next holidays, with the figures behind each answer and a link to the page. It is in the Enterprise plan. A topic is offered only when the company's plan includes its module and the person may make the matching API call, and every answer is read through that same call, so the assistant can never show more than the person could see in the app. Workora's own question matching always works and sends nothing outside Workora. Adding an Anthropic API key in the settings turns on Claude, which reads the question (and the conversation so far) and uses the same lookups as the person; only the question, the conversation and what those lookups return are sent, never another person's or another tenant's data. If Claude declines, fails or is unreachable, Workora's own matching answers.

---

### 3.37 Notifications & Communication Engine

**Primary Actor(s):** System / All Users
**Tenancy scope:** Tenant-wide (`notifications`). Platform broadcasts are fanned out as one notification per recipient tenant.

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-37.1 | The system shall notify on Leave Approved/Rejected, Payroll Finalized, Payslip Available, Expense Approved/Rejected, Missed Punch Reminder, Document Expiry, Task Assignment, Ticket Resolution. | Must |
| FR-37.2 | Delivery channels: In-App, Email, Push, SMS. | Should |
| FR-37.3 | The system shall keep a notification log per user with read/unread status. | Must |
| FR-37.4 | **New (3.0)** Emails shall use the issuing company's display name and HR reply-to address; templates may be overridden per tenant. | Should |
| FR-37.5 | **New (3.0)** Platform users shall be able to send a broadcast (e.g., maintenance notice) to TenantAdmins of selected or all tenants. | Could |

**As built (2026-12-04), in-app notifications (FR-37.1 in part, FR-37.3):** A bell in the top bar shows how many notifications the person has not read and the latest ones; the Notifications page lists them all or only the unread ones, and opening one marks it read and goes to the page it is about. People are told when they need to act: a leave request to review (the employee's manager if they can approve leave, otherwise everyone who can), a leave request waiting for HR approval, a task or helpdesk ticket given to them. And when something of theirs changes: leave approved (or approved by the manager and now with HR) or not approved with the reason, salary paid and the payslip ready, an expense claim approved by the manager, approved by finance or rejected with the reason, a ticket resolved, a document verified or sent back with the reason. Nobody is told about their own action, nothing is sent when the action fails, and everyone sees only their own notifications. For email see the email note. Text messages, push notifications (FR-37.2) and platform broadcasts (FR-37.5) are described below; for the missed-punch and document-expiry reminders see the reminders note.

**As built (2026-12-07), reminders (FR-37.1):** Every morning from 9:00 (India time) employees are reminded of the day before when they checked in but did not check out, or when nothing was recorded for them on a working day (not a weekly day off or holiday of their branch, not on leave applied for, and only on days the company recorded anyone's attendance); someone who already asked for a correction for that day is not reminded. The reminder links to My attendance. Documents with an expiry date are reminded about 30 days before, 7 days before ("expires today" on the day) and once after they expire (if within the last 30 days): the employee is told about their own document with a link to My documents, and HR gets one summary on a day anything new comes up (how many documents expire within 30 days and how many expired) that opens the Documents page filtered to those expiring. A document reminded about at a later stage is not reminded about at an earlier one, and a renewed expiry date starts again. Every reminder is sent once. Both are on by default and can be turned off per company in Settings (Notifications); HR or the owner can also send the day's reminders at once.

**As built (2026-12-08), email (FR-37.2 email, FR-37.4):** Every notification is also emailed to each recipient who has an email address, unless the company turns off the Email notifications switch (Settings, Notifications; on by default). Offer letters, password resets and test emails go the same way. Emails wait in an outbox and are sent every 30 seconds; one that cannot be delivered is tried again after 1, 5, 15 and 60 minutes and marked failed after five tries. Company emails come from the company's name and reply to its contact email; on the new Email page (Settings, Email; for holders of settings.manage) HR may set another sender name and reply-to address, for example the HR mailbox, and send themselves a test email. HR may also word the notification email and the offer letter in the company's own words: subject and plain text with placeholders (name, title, message, link and company; candidate name, company, link and expiry date for offers), checked so that only known placeholders are used and the offer keeps its link, with a preview and a way back to Workora's wording. Password-reset, welcome and test emails keep Workora's wording. The page also lists every email from the company with its status, tries and last error; a failed email can be sent again. The text of an email is removed once it is sent and the record is deleted after 90 days. Until this Workora's mail server is set up, emails are recorded but not delivered, and the page says so.

**As built (2026-12-09), text messages (FR-37.2 SMS):** A company can turn on Text message notifications (Settings, Notifications; off by default). Then decisions on an employee's own requests (leave approved or not, expense claims approved or rejected, attendance corrections, shift swaps and leave encashment decided), a pay rise and a new payslip are also sent as a short text to the mobile number on the employee's record, starting with the company's name and at most two text parts long; requests waiting for an approver and other notifications are not texted. A 10-digit number is taken as an Indian number (+91); numbers of other countries need + and the country code, and numbers that cannot be a mobile number are skipped. On the new Text messages page (Settings, Text messages; for holders of settings.manage) HR sees whether texts are on, how many active employees have a mobile number and how texts leave, can send a test text to any number, and sees every text with its status, tries and last error; a failed one can be sent again. Texts are sent and retried like emails, their words are removed once sent and the record is deleted after 90 days. Workora hands texts to one text message service set up for the whole installation; until one is set up, texts are recorded but not delivered, and the page says so.

**As built (2026-12-09), push notifications (FR-37.2 push):** On their Notifications page anyone can turn on push notifications for the browser or phone they are using; the browser asks for permission first. From then on each of their notifications also appears there as a system notification, even when Workora is not open, and clicking it opens the page it is about. The card lists their devices (for example "Chrome on Windows", at most ten), marks the one in use, can send a test and can remove any device. A company can turn push off for everyone (Settings, Notifications, Push notifications; on by default). A browser belongs to the last person who turned push on in it, and signing out turns push off in that browser, so a shared computer does not show the previous person's notifications. Devices whose browser has dropped push are removed automatically. Push works in current Chrome, Edge, Firefox and Safari; on an iPhone or iPad Workora must first be added to the home screen. Push is best effort: a message still waiting when the server restarts is not sent, while the notification stays in the bell. Push is available once this Workora has its push keys; until then the card says it is not set up.

**As built (2026-12-08), platform broadcasts (FR-37.5):** Workora staff send a notice from Broadcasts in the admin panel: a title (also the email subject), a message of up to 1000 characters and its kind (information, maintenance or important), to every organization or to the ones they search and tick. Before sending, the page shows how many TenantAdmins in how many organizations it will reach and how many by email, and asks to confirm. Every active TenantAdmin of those organizations (cancelled ones are left out; suspended ones are included, since their admins can still sign in) gets a notification in the bell of their own organization, marked as maintenance or important where it is, and, unless turned off, an email from Workora. Other people in the organizations get nothing. A notice cannot be sent from support mode, and organizations cannot send one. The Broadcasts page lists what was sent, newest first: the notice, the organizations, how many admins and emails, and who sent it. Notices cannot be scheduled or taken back.

### 3.38 Company Settings

| ID | Requirement | Priority |
|---|---|---|
| FR-38.1 | **New (3.0)** The owner shall be able to change the company's limits and rates: overtime pay rate, how far back overtime may be asked for, the largest expense claim, the largest loan and longest repayment, and how long an offer link works. | Should |
| FR-38.2 | **New (3.0)** Each setting shall start at the usual value and shall be able to go back to it; values outside its bounds shall be refused and nothing saved. | Should |
| FR-38.3 | **New (3.0)** Each company's settings shall apply only to that company. | Must |

**As built (2026-12-04), company settings (FR-38.1 to FR-38.3):** Administration → Settings shows the settings in groups (payroll, overtime, expenses, loans, recruitment), each with what it does, its usual value and the allowed range. The owner changes a value, or puts it back to the usual one, and saves; only changed values are sent, and if one is wrong nothing is saved and the wrong one is marked. HR Admin and Finance Manager see the values but cannot change them; employees cannot open the page. The modules use the company's values at once: an expense or loan over the limit is refused with the company's figure, overtime older than the limit cannot be asked for, payroll pays overtime at the company's rate, and an offer link works for the company's days. The weekly days off stay on the Holidays page. For platform defaults see the next note.

**As built (2026-12-07), platform defaults:** In the admin panel, Settings lets Workora staff set the usual value of each company setting for every organization, within the same limits a company has, or put it back to Workora's built-in value. A company that has not chosen its own value uses the platform's at once, and sees it as the usual value; a company that chose its own keeps it, and going back to the usual value then follows the platform. Whether leave years follow the financial year is always each company's own choice. Organization owners and staff cannot see or change the platform defaults.

---

## 4. Functional Requirements — Access Control, Tenancy & Navigation

A tenant-isolation gap is a data-breach-class defect. These requirements implement `MultiTenancy_Architecture.md` §4–§7, §12 and §13.

### 4.1 Access Tiers & Identity

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-AC.1 | **Revised (3.0)** `/auth/me` shall be derived from the authenticated user's actual database roles, permissions, tenant, active company, allowed companies and employee link (contract in FR-03.7). Any hardcoded role behaviour is a defect. | Must — Critical |
| FR-AC.2 | The system shall define three access tiers — Platform (Level 1), Tenant administration (Level 2), Employee ESS (Level 3) — and every screen and API route shall map to at least one tier. | Must |
| FR-AC.3 | **Revised (3.0)** A tenant user shall only see and act on data of **their own tenant** and, for company-scoped data, of **their allowed companies**; operational screens default to the active company. Enforcement is server-side (query filters + save interceptor), not UI-only. | Must — Critical |
| FR-AC.4 | **Revised (3.0)** Only platform users shall access the platform console. Platform users see tenant data only through audited platform handlers (aggregates, tenant list) or support mode (FR-AC.5). | Must |

### 4.2 Support Mode (replaces the "Tenant Context Switcher")

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-AC.5 | **Revised (3.0)** A platform user with `superadmin.tenant.support` shall enter one tenant by sending `X-Tenant-Id: <tenantUuid>` (optionally `X-Company-Id: <companyUuid>`). In support mode they see exactly what that tenant's TenantAdmin sees. | Must |
| FR-AC.5a | **New (3.0)** Support mode shall be **read-only** by default; writes return `403 SUPPORT_MODE_READ_ONLY` unless the platform user also holds `superadmin.tenant.write` and sends `X-Support-Reason`. | Must — Critical |
| FR-AC.5b | **New (3.0)** Every support session shall write an audit record (`action = SupportAccess`) at least once per tenant per 30 minutes, and every support-mode write shall be audited with `impersonated_by_user_id` and the reason. | Must |
| FR-AC.5c | **New (3.0)** A TenantAdmin shall see the history of platform support access to their tenant (`GET /api/v1/tenant/support-access-log`). | Must |
| FR-AC.5d | **New (3.0)** Support mode shall not expose employee bank details or document files unless the platform user also holds `superadmin.tenant.sensitive`. | Must |
| FR-AC.5e | **New (3.0)** The UI shall show a persistent "Viewing as <Organization>" banner during support mode, with an Exit button. | Must |

**As built (2026-12-04), audit trail (NFR-DATA.3, FR-AC.5b):** Every record added, changed, deleted or restored by a person is recorded with who did it, when, from which IP address and browser, in which company, and the fields before and after (only the changed ones for a change). Passwords, tokens, PAN, Aadhaar and bank account numbers are never stored, only `***`. Changes made by Workora support are marked as support, next to the support access entries. The organization owner (and HR Admin) opens the Audit log page: filter by dates, record, action, person, text or the active company, open an entry to see each field before and after, show one record's whole history, and download the list as Excel (up to 10,000 entries). Each organization sees only its own trail. History on each record's own page and alerts on repeated failed sign-ins were added on 2026-12-08 (see the sign-in alerts note); for keeping and archiving the trail see the audit retention note.

**As built (2026-12-07), audit retention (NFR-DATA.3):** Each organization keeps its live audit trail and sign-in history for a set period, 24 months unless the owner chooses otherwise (12 to 96 months, on the audit log's Archive tab; the change is itself recorded). Every night, each whole month (India time) older than that is moved out of the live log into an archive: a zip of two CSV files, the audit trail and the sign-ins, stored with the organization's files. The rows leave the live log only once the archive is saved, and exactly the rows written are removed. The Archive tab shows the keep period, which day the live log starts from, how many months are due, and the archives with their entries, sign-ins, size and SHA-256; the owner can also archive the due months at once. Anyone who may see the audit log can download an archive, and an archive whose file no longer matches its SHA-256 is not served. Archived months no longer appear in the audit log's lists, filters or Excel export.

**As built (2026-12-08), sign-in alerts and record history (NFR-DATA.3, FR-AC.5b):** When a fifth wrong password in a row locks an account for 15 minutes, everyone in the organization who may read the audit log gets an alert (and an email when the company's email notifications are on) naming the person, the number of tries, when the lock ends (UTC) and the IP address and browser of the last try; it opens the Sign-ins tab of the audit log. The person gets Workora's own security email with the same facts and a link to choose a new password. Tries while locked and tries with unknown emails alert nobody, and a failure while alerting never stops the sign-in answer. A locked account's page shows Unlock to whoever may activate and deactivate users; unlocking clears the lock and the count, and is recorded in the audit trail (the lock and its count are now kept in the trail; sign-ins themselves stay in the sign-in history only). Users and employees show a History card on their own page, for people who may read the audit log: the latest ten changes with who and when, each opening its fields before and after, and a link to the record's whole history in the audit log.

### 4.3 Route Protection, Navigation & Dashboards

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-AC.6 | Every route shall be protected (Next.js `middleware.ts` + route-group layout guards) evaluating `requiredPermission`, `requiredAnyPermission`, `requiredRole`, `requiredAnyRole`, `requiredModule` or `platformOnly`. | Must |
| FR-AC.7 | A user navigating directly to an unauthorized route shall be redirected to their dashboard with a denial notice; no partial data is rendered. | Must |
| FR-AC.8 | The UI shall provide element-level access components (`<Can permission>`, `<HasRole>`, `<HasModule>`, `<PlatformOnly>`) so unauthorized controls are not rendered. | Must |
| FR-AC.9 | **Revised (3.0)** The sidebar shall render per tier, per permission and per licensed module (§4.5). | Must |
| FR-AC.10 | **Revised (3.0)** The topbar shall always show the organization name, the active company (with a **company switcher** listing allowed companies when more than one), and a colour-coded role badge. | Must |
| FR-AC.11 | **Revised (3.0)** Dashboards per tier: Platform — tenants by status, global seats, MRR, active subscriptions, system health; Tenant admin — active-company KPIs (headcount, attendance rate, payroll status, pending approvals, vacancies) plus, for TenantAdmin, an organization summary across companies and seat usage; Employee — punch clock, leave balances, latest payslip, pending requests. | Must |

**As built (2026-12-10), organization dashboard (tenant-admin part of FR-AC.11):** the portal Dashboard shows, for the active company, headcount, today's attendance rate (present out of those not on leave), the latest payroll period and its status, requests waiting for a decision (leave, expenses, loans, overtime, attendance corrections, tax declarations; each links to its list) and open vacancies. The owner also sees seats and companies used against the plan and every company side by side. HR, finance and managers see the company figures only. Employees no longer see company-wide figures; their own dashboard follows.

**As built (2026-12-10), employee dashboard (employee part of FR-AC.11):** every employee's Dashboard shows the punch clock, their latest payslip (net, gross, deductions, payment status, PDF), their leave balances and their own requests still waiting for a decision, each linking to their own list. Admin users who are also employees see the same under "Your day" below the organization dashboard.

**As built (2026-12-11), announcements and people on the employee dashboard (employee part of FR-AC.11):** HR (a new permission, Manage Announcements, given to HR Admin and the owner) posts announcements with a title, plain text, a start day, an optional end day, optionally one branch, and can pin them; they can change or delete them and see every announcement, past ones too, the latest first. Everyone signed in to the company sees the current ones (started, not ended, for the whole company or their own branch; someone without an employee record sees only company-wide ones), pinned first, then the latest, at most 10. The employee dashboard can now also show colleagues' birthdays and work anniversaries in the next 30 days (today included; the nearest first, at most 10 each; only the coming date is shown, never the year of birth or age; someone born on 29 February has the birthday on 28 February in other years; an anniversary needs at least one completed year), the next 5 holidays of their branch and the whole company with the weekday, up to 20 colleagues out today (on approved leave, with the leave type, or on a field visit that day, with its purpose and client; of their own branch, never themselves), their own last 5 leave requests and the current announcements. Only active employees of the active company are shown. Someone without an employee record still gets everything except their own leave, with company-wide holidays and announcements. Employees have no profile photo yet, so none is shown. The employee dashboard shows these as widgets (announcements, upcoming birthdays, work anniversaries, upcoming holidays, who is out today and my recent leaves), and HR posts, edits, pins and deletes announcements on People, Announcements.

**As built (2026-12-11), new look for the portal and admin panel (FR-AC.10, FR-AC.11):** both apps use frosted-glass panels on a soft colour background, the Outfit font, rounded cards, pill buttons and tabs, charcoal for main actions and honey yellow as the accent, with a matching dark theme. The menu is a floating glass sidebar whose groups fold (the group of the open page starts open; a drawer on phones), beside a rounded header with the organization, company switcher, bell, role and account. The organization dashboard now shows today's attendance as one strip (in today, on leave, not in yet), large figures for employees, requests waiting and open vacancies, an attendance ring, the latest payroll with open job postings, plan usage for the owner, and the requests waiting in one dark card. Only figures the dashboard already had are shown.

**As built (2026-12-11), glass component kit (FR-AC.10, FR-AC.11):** every building block both apps use is in the glass look: switches, radio buttons, check boxes, drop-downs, a segmented control, password (show/hide), search, number stepper, slider, one-time-code boxes, date range, type-to-find and multi-select pickers, a file drop zone; breadcrumbs, back link, pagination, a wizard stepper, in-page tabs and action menus; avatars, tooltips, popovers, accordions, a timeline, progress bars and rings, label/value lists and status dots; glass toasts and alerts (now with a success tone); bar, trend and donut charts with hover values, legends and a screen-reader table; a Ctrl K command menu and a drag-and-drop board. A UI kit page shows them all with sample data (portal /app/ui-kit, admin /ui-kit; not in the menu). Shop-only components (cart, checkout, wishlist) are not part of Workora.

**As built (2026-12-11), glass drop-downs and calendar (FR-AC.10):** on a computer every drop-down opens a frosted list (keyboard: arrows, Enter, Esc, typing the first letters) and every date field opens a glass calendar (Monday first, month and year jump, Clear and Today, days outside the allowed range greyed out); a date can still be typed. Phones and tablets keep their own pickers.

### 4.4 Data Isolation Requirements

| FR ID | Requirement Description | Priority |
|---|---|---|
| FR-AC.12 | **Revised (3.0)** List and search queries for every company-scoped resource shall be filtered server-side to the caller's tenant and allowed companies. An optional company filter is honoured only for allowed companies. Tenant users can never widen scope through parameters or headers. | Must — Critical |
| FR-AC.13 | **New (3.0)** No API shall accept a tenant identifier in route, query or body. A `CompanyId`/`companyUuid` input shall be validated against the caller's allowed companies. | Must — Critical |
| FR-AC.14 | **New (3.0)** Requesting, updating or deleting a record of another tenant (or a non-allowed company) shall return **404 Not Found**, never 403, so the caller cannot learn that the record exists. | Must — Critical |
| FR-AC.15 | **New (3.0)** Every record referenced in a command (department, designation, branch, manager, shift, leave type, etc.) shall be loaded through the tenant-filtered data context; a reference to another tenant's record fails as not found. | Must — Critical |
| FR-AC.16 | **New (3.0)** `X-Tenant-Id` / `X-Company-Id` headers sent by a tenant user shall be ignored and logged as a security event. | Must |
| FR-AC.17 | **New (3.0)** Only Uuids shall appear in URLs, payloads, JWT claims and headers; internal integer ids never leave the API. | Must |
| FR-AC.18 | **New (3.0)** Unique business keys shall be scoped per tenant or company (company code, employee code, department/branch code, designation title, role name, leave-type code, payroll month); only user email is platform-unique. | Must |
| FR-AC.19 | **New (3.0)** Background jobs, cached data, stored files, domain events and log entries shall carry and respect the tenant (and company) of the data they process. | Must — Critical |
| FR-AC.20 | **New (3.0)** Tenant status (FR-02.8) and module licensing (FR-01.8) shall be checked on every authenticated request in this order: authenticated → tenant resolved and status allows → module licensed → permission → handler. | Must |

**As built (2026-12-28), uuid ids step 6, the last (FR-AC.17, FR-04.10):** the audit log and its archives, the email and text message logs, notifications, push devices, saved reports, broadcasts and recent activity now use uuids only, so no screen, address or API answer shows an internal number any more, and an automated test keeps it that way. Two downloads keep internal numbers, because the records inside them refer to each other by them: the monthly audit archive and the full organization export.

**As built (2026-12-28), uuid ids step 5 (FR-AC.17, FR-04.10):** recruitment, onboarding, exits, performance, training, tasks, helpdesk, assets and policies are now known outside the API by their uuid only. Who may see and do what is unchanged. A task or ticket notification sent before this step opens a page that says the link is out of date, with a link to the list.

**As built (2026-12-28), uuid ids step 4 (FR-AC.17, FR-04.10):** payroll runs and payslips, salary structures, payheads, salary revisions, loans, expense claims, and tax declarations with their proofs are now known outside the API by their uuid only, and so is the payroll run shown as having paid overtime, a claim, an instalment, arrears or an encashment. Who may see and decide what is unchanged. A payroll notification sent before this step opens a page that says the link is out of date, with a link to the payroll list.

**As built (2026-12-28), uuid ids step 3 (FR-AC.17, FR-04.10):** attendance records and corrections, attendance devices and punches, leave types, requests, balances and encashments, shift rosters and swaps, overtime requests and field visits with their files are now known outside the API by their uuid only. Who may see and decide what is unchanged. A downloaded visit photo or signature is named after the employee's code and the visit's day instead of internal numbers.

**As built (2026-12-28), uuid ids step 2 (FR-AC.17, FR-04.10):** employees, users, roles, permissions and documents are now known outside the API by their uuid only, wherever they appear: as the person a record is about, a manager, an approver, a reviewer, an assignee or the user who made a change. Who may see and do what is unchanged, and an unknown person is never taken for "myself" or "nobody". Notification links keep working. An old bookmark with a number shows that nothing was found, with a link to the list. The audit log keeps its history and shows "A linked record" where a field points at another record. The archived audit files and the organization's own data export still contain internal numbers. Still to do in later steps: the records of leave, payroll, tasks, helpdesk, assets and the remaining modules.

**As built (2026-12-11), uuid ids step 1 (FR-AC.17, FR-04.10):** companies, branches, departments, designations, holidays (with weekly-off policies), financial years and shifts are now known outside the API by their uuid only. Their addresses, the data the API sends and the forms that refer to them, in every module and in the web and admin apps, use the uuid; the database is unchanged. A record that does not exist, or belongs to another organization or a company the user may not see, is reported as not found ("That branch doesn't exist." on a form). Still to do in later steps: employees, users, roles, leave, payroll runs and salary structures and the remaining modules' own records.

### 4.5 Navigation Map by Tier

| Tier | Sidebar sections visible |
|---|---|
| **Platform** | Platform Dashboard · Organizations (list, register, detail, subscription, modules, suspend/reactivate/cancel) · Plans & Modules · Platform Users · Platform Audit Trail · System Settings (platform defaults) · Permission Catalogue · Support Mode entry |
| **Tenant administration** | Dashboard · Organization (TenantAdmin: profile, companies, seats & plan, support-access log) · Company (profile, branches, departments, designations) · Employee · Recruitment/Pre-Boarding · Onboarding · Attendance · Shift & Roster · Leave · Payroll · Loans & Advances · Overtime · Expense · Compliance · Assets · Visit/Field · Performance · Tasks · Helpdesk · Documents · Reports · Notifications · AI Assistant · Settings (users & company access, roles, permissions, workflow, integrations, audit logs, tenant settings) — **each item shown only if licensed and permitted** |
| **Employee (ESS)** | Dashboard · My Attendance · My Leaves · My Salary · My Expenses · My Loans · My Documents · My Assets · My Tasks · Helpdesk · Policies · AI Assistant · Account Security |

**Acceptance criteria (§4)**

| AC | Scenario | Expected result |
|---|---|---|
| AC-AC.1 | Tenant HR calls `GET /employees/{uuidOfTenantB}` | 404 |
| AC-AC.2 | Tenant HR sends `X-Tenant-Id` of Tenant B | Header ignored; Tenant A data; security log entry |
| AC-AC.3 | SuperAdmin in support mode POSTs without write permission | `403 SUPPORT_MODE_READ_ONLY` |
| AC-AC.4 | TenantAdmin opens support-access log after a support session | Session listed with platform user, time and reason |
| AC-AC.5 | Starter-plan user opens `/performance` URL directly | Redirected with denial notice; sidebar never showed it |

---

## 5. Cross-Cutting Requirement — Multi-Level Approval Engine

Seven workflow types share one configurable state machine (Draft → Pending Level 1 → [Pending Level 2] → Approved / Rejected / Cancelled). Approval chains are configured **per company**; approvers must belong to the same tenant and have access to the record's company.

| Workflow Type | Level 1 Approver | Level 2 Approver | Effect on Approval |
|---|---|---|---|
| Leave Application | Direct Reporting Manager | HR Manager (if > 3 days) | Decrements leave balance; updates attendance |
| Attendance Regularization | Reporting Manager | HR Admin | Updates punch record from Absent/Missed to Present |
| Expense Reimbursement | Project/Dept Manager | Finance Approver | Queues claim into next company payroll |
| Salary Advance / Loan | HR Manager | Finance Director | Creates loan account and EMI schedule |
| Salary Revision / Increment | Department Head | Management / Finance | Updates salary structure from effective date |
| Monthly Payroll Batch Run | HR Director | Finance VP / CFO | Locks company payroll, generates payslips, publishes to ESS |
| Candidate Offer Letter | Recruiter | HR Manager | Sends offer; creates employee on acceptance (seat-checked) |

- **FR-APPR.1** — The system shall reject any approval action by a user lacking the permission mapped to that level, even if the user is the submitter.
- **FR-APPR.2** — Rejection at any level shall require a comment and notify the submitter. *As built (2026-12-10): leave and attendance-correction rejections now refuse an empty comment, in the API and the portal forms; expense, loan, salary-revision and the other rejections already did.*
- **FR-APPR.3** — A submitter may withdraw a Pending request, restoring any reserved balance. *As built (2026-12-10): expense claims (until finance approves), loan requests (until approved) and attendance corrections (until decided) can now be withdrawn by their owner from My expenses, My loans and My attendance; they show as Withdrawn and leave the approvers' lists. Leave, overtime, salary revisions, encashment and shift swaps already could.*
- **FR-APPR.4** — **New (3.0)** An approver shall act only on records of their tenant and allowed companies; pending-approval lists are filtered accordingly. Platform users in support mode cannot approve unless they hold `superadmin.tenant.write` (audited).

---

## 6. Data Requirements Summary

The full schema is maintained in `TechnicalDocument.md` §11; tenancy columns, scope classification and index rules are defined in `MultiTenancy_Architecture.md` §3 and §11.

- **DR-1 — Identifiers.** Every entity has an internal `int Id` (PK/FK) and an external `Guid Uuid`. Only Uuids leave the API.
- **DR-2 — Scope classification.** Every entity has exactly one scope: Platform, Platform-or-Tenant, Tenant-wide or Company-scoped (spec §3.1). New entities must be classified before merge.
- **DR-3 — Tenant column.** Every tenant-owned table carries `tenant_id` directly (denormalized on child tables); company-scoped tables also carry `company_id`. Filters never rely on joins.
- **DR-4 — Filters.** Named EF Core query filters `SoftDelete`, `Tenant` and `Company` apply to every scoped entity; bypassing them is allowed only in platform handlers, seeders and migrations.
- **DR-5 — Stamping.** `tenant_id`/`company_id` are set automatically on insert from the request context and can never be changed afterwards.
- **DR-6 — Audit & soft delete.** Every operational record is soft-deleted (`is_deleted`, `deleted_at`, `deleted_by`) and carries `created_at/by`, `updated_at/by`. Audit logs carry `tenant_id`, `company_id` and `impersonated_by_user_id`.
- **DR-7 — Concurrency.** Optimistic concurrency on PostgreSQL `xmin`; conflicts return `409 Conflict`.
- **DR-8 — PII.** PAN, Aadhaar and bank account numbers are encrypted at rest (AES-GCM) and never logged.
- **DR-9 — Unique keys.** Business keys are unique per tenant or company (FR-AC.18); first index column on every tenant table is `tenant_id`.
- **DR-10 — Retention.** Cancelled tenants' data is retained 90 days, then purged (FR-02.9).

**Core entity families**

| Family | Tables | Scope |
|---|---|---|
| Platform & commercial | `tenants`, `subscription_plans`, `plan_modules`, `tenant_subscriptions`, `tenant_module_overrides`, `permissions` | Platform / Tenant-wide |
| Identity | `users`, `roles`, `role_permissions`, `user_roles`, `user_company_access`, `refresh_tokens`, `password_reset_tokens`, `login_audit_logs` | Platform-or-Tenant / Tenant-wide |
| Organization | `companies` (tenant-wide); `branches`, `departments`, `financial_years`, `holidays` (company); `designations` (tenant-wide) | Mixed |
| Workforce | `employees` and employee child tables | Company |
| Time & leave | `shifts`, `employee_shift_assignments`, `attendance_records`, `attendance_corrections`, `overtime_requests`, `leave_types`, `leave_balances`, `leave_requests`, `leave_approvals` | Company |
| Compensation | `salary_structures`, `employee_salary_assignments`, `payroll_runs`, `loan_records`, `loan_emi_schedules`, `expense_claims` | Company |
| Operations | `field_visits`, `field_gps_pings`, `assets`, `task_items`, `helpdesk_tickets`, `helpdesk_ticket_comments`, `documents`, `policies`, `training_programs`, `appraisals`, recruitment tables | Company |
| Governance | `audit_logs`, `system_settings` (Platform-or-Tenant), `notifications` (Tenant-wide) | Mixed |

---

## 7. External Interface Requirements

### 7.1 API Response Contract

Every response is wrapped in the standard `ApiResponse<T>` envelope:

- Success: `{ success, data, message, errors: null, correlationId }`
- Paginated: `{ success, data: { items, pageNumber, pageSize, totalCount, totalPages }, correlationId }`
- Error: `{ success: false, data: null, message, errorCode, errors: [{ field, message }], correlationId }`

### 7.2 API Surface

Approximately 280+ versioned REST endpoints (`/api/v1/...`) grouped by module. The full catalogue is maintained in `TechnicalDocument.md` and the generated OpenAPI specification. Tenancy-related endpoints added or changed in v3.0:

| Area | Endpoint | Change |
|---|---|---|
| Auth | `POST /api/v1/auth/login` | Response adds `tenant`, `activeCompany`, `companies`; errors `TENANT_SUSPENDED`, `TENANT_CANCELLED` |
| Auth | `POST /api/v1/auth/switch-company` | **New** — reissue tokens for another allowed company |
| Auth | `GET /api/v1/auth/me` | v3 contract (FR-03.7) |
| Tenant | `GET /api/v1/tenant`, `PUT /api/v1/tenant` | **New** — organization profile, plan, seats, modules |
| Tenant | `GET /api/v1/tenant/support-access-log` | **New** — FR-AC.5c |
| Companies | `GET /api/v1/companies` | Caller's tenant only; no tenant/company filter params |
| Companies | `POST /api/v1/companies` | **New** — create legal entity (company cap) |
| Companies | `GET/PUT /api/v1/company` | Active company profile |
| Users | `PUT /api/v1/users/{uuid}/company-access` | **New** — allowed companies + default |
| Platform | `GET/POST /api/v1/superadmin/organizations` | Organization = Tenant; POST runs provisioning |
| Platform | `GET/PUT /api/v1/superadmin/organizations/{uuid}` | Route param changes from int id to Uuid |
| Platform | `PATCH …/organizations/{uuid}/suspend`, `/reactivate`, `/cancel` | Lifecycle (`cancel` new) |
| Platform | `GET/PUT …/organizations/{uuid}/subscription` | **New** — plan, limits, dates, status |
| Platform | `GET/PUT …/organizations/{uuid}/modules` | **New** — module overrides |
| Platform | `GET /api/v1/superadmin/metrics` | Adds MRR, tenants by status, seats sold vs used |

### 7.3 Request Headers

| Header | Who may send | Purpose |
|---|---|---|
| `Authorization: Bearer <jwt>` | Everyone | Identity, tenant (`tid`) and active company (`cid`) |
| `X-Tenant-Id` | Platform users only | Support-mode tenant Uuid (ignored and logged for tenant users) |
| `X-Company-Id` | Platform users in support mode | Company Uuid inside the support tenant |
| `X-Support-Reason` | Platform users writing in support mode | Mandatory justification |
| `X-Correlation-Id` | Optional, any client | Request tracing |

### 7.4 Exception-to-HTTP-Status Mapping

| Exception Type | HTTP Status | Client sees |
|---|---|---|
| Validation failure | 400 | Field-level error list |
| Unauthenticated / invalid token | 401 | Auth error |
| Subscription expired (write) | 402 | `SUBSCRIPTION_EXPIRED` |
| Forbidden (permission, module, tenant status, support read-only) | 403 | Error code + message |
| Not found **or cross-tenant / non-allowed company** | 404 | Entity-not-found message |
| Concurrency conflict | 409 | Conflict message |
| Business rule violation | 422 | Error code + message |
| Unhandled exception | 500 | Generic message + correlation ID |

### 7.5 Tenancy Error Codes

| Code | HTTP | When |
|---|---|---|
| `TENANT_NOT_FOUND` | 401 | `tid` claim points to no tenant |
| `TENANT_SUSPENDED` | 403 | Tenant suspended |
| `TENANT_CANCELLED` | 401 | Tenant cancelled |
| `SUBSCRIPTION_EXPIRED` | 402 | Trial expired / grace over (writes) |
| `MODULE_NOT_LICENSED` | 403 | Module not in effective plan |
| `PLAN_SEAT_CAP_EXCEEDED` | 422 | Active employees would exceed seat limit |
| `PLAN_COMPANY_CAP_EXCEEDED` | 422 | Companies would exceed company limit |
| `COMPANY_ACCESS_DENIED` | 403 | Token `cid` / switch target not allowed |
| `SUPPORT_MODE_READ_ONLY` | 403 | Platform user writes without write permission |
| `TENANT_CONTEXT_MISSING` | 500 | Tenant row saved without tenant context (defect) |
| `CROSS_TENANT_WRITE` | 500 | Attempt to write another tenant's id — security alert |
| `PERMISSION_NOT_ASSIGNABLE` | 422 | Platform permission added to tenant role |
| `LAST_TENANT_ADMIN` | 422 | Removing the last TenantAdmin |

---

## 8. Non-Functional Requirements

### 8.1 Security — OWASP API Top 10 Mapping

| ID | Risk | Required Mitigation |
|---|---|---|
| NFR-SEC.1 | Broken Object Level Auth (BOLA) | Named `Tenant` and `Company` query filters on every scoped entity; Uuid-only identifiers; cross-tenant access returns 404; referenced records loaded through filtered context; isolation suite AC-MT-01…07. |
| NFR-SEC.2 | Broken Authentication | 15-min JWT, hashed rotating refresh tokens, security-stamp invalidation, 5-attempt lockout, BCrypt(12). |
| NFR-SEC.3 | Broken Object Property Level Auth | DTO projections only; no `TenantId` property on any request DTO (architecture test); no mass-assignment of sensitive fields. |
| NFR-SEC.4 | Unrestricted Resource Consumption | Rate limiting partitioned per tenant (authenticated) and per IP (anonymous); page size capped at 100; uploads capped at 10 MB. |
| NFR-SEC.5 | Broken Function Level Auth (BFLA) | Permission policy on every endpoint; module gate; platform permissions not assignable to tenant roles. |
| NFR-SEC.6 | Unrestricted Access to Sensitive Flows | Payroll lock, offer-link TTL, step-up on bank-detail changes, support-mode read-only default with mandatory reason for writes. |
| NFR-SEC.7 | SSRF | No client-supplied URL fetched; outbound webhooks whitelisted. |
| NFR-SEC.8 | Security Misconfiguration | Swagger disabled in production; CORS restricted; HSTS / nosniff / frame-deny. |
| NFR-SEC.9 | Improper Inventory Management | `/api/v1/` versioning; `Sunset` header on deprecated endpoints (e.g., int-id organization routes). |
| NFR-SEC.10 | Unsafe Consumption of APIs | Retry with backoff and circuit breakers on email/SMS/storage/AI calls; AI context limited to caller's tenant. |

### 8.2 Data, Performance, Availability & Observability

| ID | Category | Requirement |
|---|---|---|
| NFR-DATA.1 | Data isolation | **Revised (3.0)** Shared database, shared schema; isolation enforced by (L1) input rules, (L2) EF Core named query filters, (L3) tenant-stamping save interceptor and (L4) PostgreSQL Row-Level Security from P5. **Any confirmed cross-tenant read or write is a Severity-1, release-blocking defect.** |
| NFR-DATA.2 | PII protection | Bank account, IFSC, Aadhaar and PAN encrypted at rest and stripped from logs. |
| NFR-DATA.3 | Auditability | Every create/update/delete/approve/finalize/login and every support-mode access writes an immutable audit entry with tenant, company, actor, impersonator, old/new values and source IP. |
| NFR-DATA.4 | Tenant data portability | **New (3.0)** A complete export of one tenant's data (CSV + documents) shall be producible on request and on cancellation. |
| NFR-PERF.1 | Payroll batch | A company payroll run of up to 5,000 employees completes within the agreed batch window; locking prevents concurrent payroll changes for the same company. |
| NFR-PERF.2 | API responsiveness | Paginated list endpoints meet the agreed p95 SLA; every tenant table has an index led by `tenant_id`. |
| NFR-PERF.3 | Tenant context overhead | **New (3.0)** Tenant resolution (status, plan, modules, allowed companies) is served from Redis (TTL 5 min, evicted on change) and adds no more than one cache round-trip per request. |
| NFR-PERF.4 | Noisy-neighbour protection | **New (3.0)** Per-tenant rate limits and per-tenant background-job scheduling ensure one tenant's load cannot starve others. |
| NFR-AVAIL.1 | Availability | API and database on redundant, autoscaled infrastructure with automated point-in-time backup. |
| NFR-CONC.1 | Concurrency | Optimistic concurrency returns `409 Conflict`; seat-cap check serialised per tenant. |
| NFR-OBS.1 | Observability | Every log entry carries CorrelationId, TenantId, CompanyId, UserId and SupportMode. Ignored `X-Tenant-Id` headers and `CROSS_TENANT_WRITE` events raise security alerts. |

**As built (2026-12-10), payroll run lock (NFR-SEC.6, NFR-PERF.1):** creating, calculating, approving, sending back, cancelling and paying a payroll run take a lock on that company's month for the length of the request. A second request for the same company and month meanwhile is refused at once with 409 and "Someone else is working on this month's payroll right now. Wait a moment and try again." Other months and companies are not blocked. The seat cap was already serialised per organization (NFR-CONC.1) by locking the subscription row.

**As built (2026-12-28), payroll lock per company (NFR-SEC.6, NFR-PERF.1, NFR-CONC.1):** the lock now covers the whole company's payroll, not one month, and also approving a salary revision and closing a financial year. The later request is refused at once with 409 and "Someone else is working on this company's payroll right now. Wait a moment and try again." Before, two months approved at the same moment could both pay one expense claim, a raise approved during payroll approval could lose that month's difference, and a payroll could be left open in a closed year. A claim, loan, overtime request, leave encashment or arrears changed while payroll settles it is saved once: the later of the two is refused with "Someone else changed this record after you opened it. Reload to see their changes, then make yours again." Other companies are not blocked.

**As built (2026-12-10), edit conflicts (NFR-CONC.1, DR-7):** the company profile, employee details and salary structures carry a version. The portal sends back the version it loaded; if someone else saved in between, the save is refused with 409 and "Someone else changed this record after you opened it. Reload to see their changes, then make yours again." A save that sends no version is not checked, so older clients keep working.

**As built (2026-12-10), step-up for bank details (NFR-SEC.6):** adding or editing an employee's bank account asks for the signed-in user's own password. An empty or wrong password saves nothing ("Enter your password to change bank details." / "That password is not correct."). Wrong passwords count towards the sign-in lockout, and a locked account cannot change bank details; the right password resets the count.

**As built (2026-12-28), one primary bank account (NFR-SEC.6, NFR-DATA.2):** salary goes to the primary account, and an employee now has only one: making an account primary takes that from the previous one (before, both stayed primary and the bank file used the older). An only account is always primary, and the primary one can't be unticked without choosing another. Editing an account that no longer exists says so instead of reporting it saved. Bank account numbers, IFSC, SWIFT, PAN, national ID, UAN and ESIC numbers are masked in the request log.

**As built (2026-12-28), encryption at rest (FR-13.3, DR-8, NFR-DATA.2):** bank account numbers, IFSC and SWIFT codes, national IDs, PAN, UAN and ESIC numbers are encrypted in the database with AES-256-GCM. Screens, payslips, bank files, statutory returns and the organization's own export show them as before. Employee search finds a national ID only when the whole number is typed. Workora does not start without the key, or with the wrong one. **If the key is lost, the numbers cannot be recovered**, so keep a copy apart from the database backups. National IDs, UAN and ESIC numbers used to be readable in the audit log; they are masked now, in old entries too. Backups and monthly audit archives made before this still hold the plain numbers. Aadhaar is not stored as a number, only as an uploaded document.

**As built (2026-12-11), retiring API endpoints (NFR-SEC.9):** an endpoint being retired is marked with its deprecation date, sunset date and replacement route. Until the sunset every response carries `Deprecation`, `Sunset` and a `Link` to the replacement, each call is logged as a warning, and Swagger shows it as deprecated. From the sunset date it answers 410 Gone with `ENDPOINT_RETIRED` and the date, to signed-in and signed-out callers alike. No endpoint is marked yet: the int-id organization routes cited above were already replaced by uuid routes; phase 6 (uuid-only routes) is the first planned use.

---

## 9. Verification & Acceptance Plan

Requirements are met only when automated checks and the scenarios below pass.

### 9.1 Functional Acceptance

| ID | Check | Pass Condition |
|---|---|---|
| AC-1 | Build & test | Backend builds cleanly; all unit, integration and architecture tests pass; frontend builds and lints with zero errors. |
| AC-2 | Platform login | SuperAdmin sees platform navigation only; organization list shows every tenant; entering support mode shows the banner and that tenant's data only. |
| AC-3 | Tenant admin login | HR Admin sees organization name, active company, company switcher (if > 1 allowed) and role badge; platform console absent and blocked; lists show only allowed companies of own tenant. |
| AC-4 | Employee (ESS) login | Only ESS navigation; admin routes hidden and blocked; dashboard shows punch card, leave balances, latest payslip. |
| AC-5 | Cross-tenant leakage | Fetching another tenant's employee, branch, payroll or document by Uuid returns **404**, never the record (superseded in detail by AC-MT-01…04). |
| AC-6 | Payroll pipeline integrity | For an employee with approved leave, OT, an active loan and an approved expense, the company payroll run reflects LOP, OT pay, EMI deduction and reimbursement correctly. |
| AC-7 | Employee lifecycle | Candidate → pre-boarding → onboarding → active → transfer → promotion → revision → exit completes with audit trail; cross-company move works as exit + rehire. |
| AC-8 | Attendance devices | Biometric, GPS and web punches reconcile into daily records; a device of company A1 cannot post punches for company A2 employees. |
| AC-9 | Provisioning | Registering an organization yields tenant, subscription, first company, seeded masters, TenantAdmin owner and invitation email in one transaction. |
| AC-10 | Multi-company | A TenantAdmin of a two-company tenant can switch companies; payroll and statutory exports are generated separately per company with each company's registrations. |

### 9.2 Multi-Tenancy Acceptance Suite (AC-MT)

Seed **Tenant A** (two companies) and **Tenant B** (one company) with identical employee codes and department names. Defined in `MultiTenancy_Architecture.md` §14.1.

| ID | Test | Expected |
|---|---|---|
| AC-MT-01 | Every `GET` list endpoint as Tenant A HR | No Tenant B rows |
| AC-MT-02 | Every `GET /{uuid}` with a Tenant B Uuid as Tenant A | 404 |
| AC-MT-03 | Every `PUT/PATCH/DELETE` with a Tenant B Uuid | 404; row unchanged |
| AC-MT-04 | `POST` referencing a foreign department/branch/designation Uuid | 404/422; nothing inserted |
| AC-MT-05 | Tenant user sends `X-Tenant-Id: B` | Header ignored; data still A; security log written |
| AC-MT-06 | User with access to company A1 only | No A2 rows |
| AC-MT-07 | Same `employee_code` in A and B | Both inserts succeed |
| AC-MT-08 | SuperAdmin without header | Platform endpoints work; tenant endpoints return no tenant data |
| AC-MT-09 | SuperAdmin support mode, read-only | GET works; POST → `403 SUPPORT_MODE_READ_ONLY` |
| AC-MT-10 | Suspended tenant | Login blocked for non-TenantAdmin; APIs `403 TENANT_SUSPENDED` |
| AC-MT-11 | Seat cap | N+1th employee → 422; concurrent creates never exceed cap |
| AC-MT-12 | Unlicensed module endpoint | `403 MODULE_NOT_LICENSED` |
| AC-MT-13 | Cache isolation | Tenant A cached item never returned to Tenant B |
| AC-MT-14 | Background job for Tenant A | Writes only Tenant A rows |

### 9.3 Automated Verification

- Backend: full build + unit, integration (PostgreSQL via Testcontainers) and architecture tests (NetArchTest — scope markers on every entity, no `TenantId` on request DTOs, `IgnoreQueryFilters` only in allowed folders, no unnamed `HasQueryFilter`).
- Frontend: production build and lint with zero type and lint errors.
- **Release gate:** any failing AC-MT test or confirmed cross-tenant leak blocks release (Severity-1).

---

## Appendix A — Requirement Priority Legend

| Priority | Meaning |
|---|---|
| Must — Critical | Release-blocking; failure is a Severity-1 security / data-isolation defect. |
| Must | Release-blocking for the phase. |
| Should | Important; may slip one release with explicit sign-off. |
| Could | Valuable enhancement; scheduled opportunistically. |

## Appendix B — Complete Admin Navigation Reference

Tenant administration navigation (each item shown only when the module is licensed for the tenant **and** the user holds the permission). Platform navigation is listed in §4.5.

```text
WORKORA TENANT ADMIN
│
├── Topbar: Organization name · Active company ▾ (switcher) · Role badge · [Viewing as … banner in support mode]
│
├── Dashboard
│   ├── KPIs: Employees, Present, Absent, Leave (active company)
│   ├── Organization summary across companies (TenantAdmin)
│   ├── Seat usage vs plan (TenantAdmin)
│   ├── Payroll Summary
│   ├── Attendance Overview
│   └── Pending Requests
│
├── Organization (TenantAdmin)
│   ├── Organization Profile
│   ├── Companies (list, add company)
│   ├── Plan, Seats & Modules
│   └── Support Access Log
│
├── Company
│   ├── Company Profile & Statutory Registrations
│   ├── Branches & Locations
│   ├── Departments
│   ├── Designations (tenant-wide)
│   └── Company Settings
│
├── Employee
│   ├── All Employees
│   ├── Add Employee
│   ├── Import Employees
│   ├── Employee Documents
│   ├── Employee History
│   └── Employee Lifecycle (incl. move to another company)
│
├── Recruitment / Pre-Boarding
│   ├── Candidates
│   ├── Offers
│   ├── Document Collection
│   └── Joining Checklist
│
├── Onboarding
│   ├── Pending
│   ├── In Progress
│   └── Completed
│
├── Attendance
│   ├── Live Attendance
│   ├── Daily Attendance
│   ├── Monthly Attendance
│   ├── Late Coming
│   ├── Early Going
│   ├── Absent
│   ├── Regularization
│   ├── Geo Tracking
│   └── Device Logs & Devices
│
├── Shift & Roster
│   ├── Shift Master
│   ├── Roster Management
│   ├── Weekly Off
│   └── Holiday Calendar
│
├── Leave
│   ├── Leave Types
│   ├── Policies
│   ├── Balances
│   ├── Requests
│   └── Leave Calendar
│
├── Payroll
│   ├── Salary Structure
│   ├── Payheads
│   ├── Salary Revision
│   ├── Payroll Processing (active company)
│   ├── Payroll Approval
│   ├── Payslips
│   ├── Payroll History
│   └── Consolidated Payroll Cost (multi-company)
│
├── Loans & Advances
│   ├── Requests
│   ├── Loans
│   ├── EMI Schedule
│   └── Recovery
│
├── Overtime
│   ├── OT Rules
│   ├── OT Requests
│   ├── OT Approval
│   └── OT Report
│
├── Expense
│   ├── Categories
│   ├── Claims
│   ├── Approval
│   ├── Reimbursement
│   └── Reports
│
├── Compliance (per company)
│   ├── PF
│   ├── ESIC
│   ├── PT
│   ├── TDS
│   ├── Gratuity
│   └── Statutory Reports
│
├── Assets
│   ├── Asset Master
│   ├── Allocation
│   ├── Return
│   └── Maintenance
│
├── Visit / Field
│   ├── Live Tracking
│   ├── Visits
│   ├── Routes
│   └── Travel Reports
│
├── Performance
│   ├── Goals
│   ├── KPI
│   ├── Reviews
│   └── Ratings
│
├── Tasks
│   ├── My Tasks
│   ├── Team Tasks
│   └── Reports
│
├── Helpdesk
│   ├── Tickets
│   ├── Categories
│   └── SLA
│
├── Documents
│   ├── HR Templates
│   ├── Policies
│   ├── Employee Documents
│   └── Letters
│
├── Reports
│   ├── HR Reports
│   ├── Attendance Reports
│   ├── Payroll Reports
│   ├── Leave Reports
│   ├── Expense Reports
│   ├── Compliance Reports
│   └── Organization (consolidated, TenantAdmin)
│
├── Notifications
│
├── AI Assistant
│
└── Settings
    ├── Users & Company Access
    ├── Roles (system + custom)
    ├── Permissions
    ├── Workflow
    ├── Integrations
    ├── Audit Logs
    └── Tenant Settings
```

## Appendix C — Open Items Carried Forward for Product Decision

| # | Open item | Notes |
|---|---|---|
| OI-1 | Whether HRAdmin, FinanceManager and Manager stay distinct roles or are consolidated | Review permission catalogue (FR-05.x) for role sprawl; TenantAdmin now covers "Company Admin". |
| OI-2 | Whether the AI assistant may perform write actions (e.g., "apply leave for me") | FR-36.4 applies either way. |
| OI-3 | **Billing gateway** for automatic subscription collection, invoices and dunning | Out of scope in v3.0 (OOS-1); status changes are manual. Candidate: Razorpay. |
| OI-4 | **Timing of PostgreSQL RLS** | Planned P5 (defence in depth); decide whether to pull forward for production go-live. |
| OI-5 | **Per-tenant branding** of the web app (logo, colours, custom login page) | Login is platform-wide (ADR-MT-03); branding after login only, or subdomains later? |
| OI-6 | **Self-service sign-up** (public trial registration) vs platform-only provisioning | v3.0 provisioning is by SuperAdmin; self sign-up needs anti-abuse controls. |
| OI-7 | **Shared employee identity across companies** | Today cross-company move is exit + rehire (FR-16.4); decide whether ESS should show a person's history across companies of the same tenant. |
| OI-8 | **Designation scope** | v3.0 makes designations tenant-wide; confirm no tenant needs per-company salary bands. |
| OI-9 | **Data residency / dedicated database** for large enterprise tenants | Rejected for now (ADR-MT-02); revisit on demand. |
| OI-10 | **Retention period** after cancellation | 90 days proposed; confirm against contracts and DPDP Act obligations. |

## Appendix D — Requirement Traceability to Multi-Tenancy Spec

| `MultiTenancy_Architecture.md` section | FRD requirements |
|---|---|
| §1 Terminology, §2 Hierarchy (MT-H-01…05) | §1.5, §2.4, FR-02.2, FR-06.6, FR-13.8, FR-16.4, FR-04.4 |
| §3 Data scope classification | Tenancy scope line in every §3.x module, §6 DR-2/DR-3 |
| §4 Tenant context & resolution | FR-03.8–FR-03.11, FR-AC.16, FR-AC.20 |
| §5 Isolation enforcement (MT-I-01…04) | FR-AC.3, FR-AC.12–FR-AC.15, DR-4, DR-5, NFR-DATA.1 |
| §6 Identity, roles, company access | FR-03.7, FR-03.12, FR-04.5–FR-04.9, FR-05.6–FR-05.9 |
| §7 Platform access & support mode (MT-P-01…03) | FR-AC.4, FR-AC.5, FR-AC.5a–5e |
| §8 Plans, modules, seat cap | FR-01.1–FR-01.9, FR-02.6, FR-02.7 |
| §9 Lifecycle & provisioning | FR-02.1–FR-02.4, FR-02.8, FR-02.9, FR-06.3 |
| §10 Tenant-aware infrastructure | FR-AC.19, FR-17.7, FR-21.2, FR-34.4, FR-36.6, FR-37.4, NFR-OBS.1 |
| §11 Schema & index rules | §6, FR-AC.18 |
| §12 API contract changes | §7.2, §7.3 |
| §13 Error codes | §7.5 |
| §14 Testing & verification | §9.2, §9.3 |
| §16 Migration plan | §2.6 |
