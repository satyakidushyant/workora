# Workora Frontend

> Next.js + React apps for the Workora multi-tenant HRMS & Payroll platform: a tenant portal and a separate admin panel.

| | |
|---|---|
| **Version** | 2.1 (2026-12-03) — two apps + shared package |
| **Apps** | `frontend/workora-web` (tenant portal, port 3000) · `frontend/workora-admin` (admin panel, port 3001) |
| **Shared code** | `frontend/packages/shared` (`@workora/shared`) |
| **Full guide** | [Workora_Frontend_Comprehensive_Docs.md](./Workora_Frontend_Comprehensive_Docs.md) |
| **Tenancy rules** | [../../backend/docs/MultiTenancy_Architecture.md](../../backend/docs/MultiTenancy_Architecture.md) |

## Overview

Organization users and Workora staff use **different apps**, each with its own sign-in and session cookies:

| App | URL (dev) | Users | Areas |
|---|---|---|---|
| Tenant portal (`workora-web`) | `http://localhost:3000` | Organization users: TenantAdmin, HR, Finance, Managers, employees | `/app/*`, self-service `/app/my/*` |
| Admin panel (`workora-admin`) | `http://localhost:3001` | Workora staff (SuperAdmin, Support, Billing) | `/dashboard`, `/organizations`, `/plans`, `/billing` |

Each app's login refuses the other kind of account. Staff look into an organization through a **read-only support view** in the admin panel; every request carries their reason and is recorded in the organization's support access log.

Each **Organization (tenant)** can own several **Companies (legal entities)**. In the tenant portal the user works in one *active company* at a time and switches with the company switcher in the top bar. The portal never sends a tenant id. The backend reads the tenant and company from the login token.

## Technology Stack

Same stack as the JaXmart frontend.

| Concern | Technology |
|---|---|
| Framework | Next.js 15 (App Router) |
| UI | React 19, TypeScript (strict) |
| Styling | Tailwind CSS, Radix UI primitives, lucide-react icons |
| Global state | Zustand |
| Server data | SWR |
| HTTP | axios (single instance with interceptors) |
| Forms | react-hook-form + zod |
| Tables / charts | TanStack Table / Recharts |
| Real-time | SignalR (`@microsoft/signalr`) |
| Auth | JWT access token in memory + rotating refresh token in httpOnly cookie (via Next.js route handlers) |
| Testing | Vitest + React Testing Library, MSW, Playwright |

## Project Structure

```text
frontend/
├── package.json            # npm workspaces: packages/*, workora-web, workora-admin
├── packages/shared/        # @workora/shared: ui, layout, access, auth forms, axios, session handlers, stores, types
├── workora-web/src/        # tenant portal
│   ├── app/(auth)/         # login, forgot/reset/set password
│   ├── app/(app)/app/      # tenant app (+ my/ self-service)
│   ├── app/api/session/    # login / refresh / switch-company / logout (cookies wk_*)
│   ├── middleware.ts
│   ├── features/           # employees, company-setup, users, roles, organization, dashboard
│   └── components/ hooks/ lib/ services/ constants/
└── workora-admin/src/      # admin panel
    ├── app/(auth)/         # login, forgot/reset/set password
    ├── app/(admin)/        # dashboard, organizations (+ support view), plans, billing
    ├── app/api/session/    # login / refresh / logout (cookie wka_session)
    ├── middleware.ts
    └── features/           # platform, support
```

## Feature Folder

```text
features/employees/
├── components/      # EmployeeTable, EmployeeForm, EmployeeCard
├── hooks/           # useEmployees, useEmployee, useCreateEmployee (SWR)
├── services/        # employees.service.ts (axios)
├── schemas/         # employee.schema.ts (zod)
├── messages.ts      # EmployeeMessages: every toast / validation text
└── types.ts
```

Pages in `app/(app)/app/employees/` only compose these pieces. Code that both apps need goes in `packages/shared` (relative imports inside the package; apps import `@workora/shared/...`).

## Key Rules

- All API calls go through `@workora/shared/lib/axios` via a service. No raw `fetch`.
- Identity, tenant, active company, roles, permissions and licensed modules come only from `GET /api/v1/auth/me` (`useSessionStore`).
- Never send `tenantId`. Only the admin panel's support view sends `X-Tenant-Id`, through the per-request `support` option.
- Use `uuid`s in routes and requests. Never show internal ids.
- Protect pages with layout guards (`<RequireModule>`, `<RequirePermission>`) and buttons with `<Can>`.
- Every SWR key includes the active company uuid. Switching company clears the SWR cache.
- Every form uses react-hook-form + zod. Server `errors[]` are mapped back to fields.
- Lists use server pagination (`pageSize` ≤ 100).

## Getting Started

Install once for all three packages:

```powershell
cd frontend
```

```powershell
npm install
```

```powershell
Copy-Item workora-web/.env.example workora-web/.env.local
```

```powershell
Copy-Item workora-admin/.env.example workora-admin/.env.local
```

```powershell
npm run dev:web
```

```powershell
npm run dev:admin
```

The tenant portal runs at `http://localhost:3000` and the admin panel at `http://localhost:3001`. The backend allows both origins in development (`Program.cs`, CORS policy `AllowWorkoraUI`).

| Script (in `frontend/`) | Purpose |
|---|---|
| `npm run dev:web` / `npm run dev:admin` | Development servers |
| `npm run build` | Production build of both apps |
| `npm run lint` | ESLint in every package |
| `npm run typecheck` | TypeScript check in every package |
| `npm test` | Unit tests in every package |

## Core Features

Admin panel (organizations, plans, metrics, read-only support view) · Organization & companies · Users, roles & company access · Departments, designations & branches · Dashboard · Employees · Attendance & shifts · Leave · Payroll & compliance · Loans, expenses, overtime · Recruitment & onboarding · Performance & training · Assets, tasks, helpdesk · Documents & policies · Reports · Notifications · Workora AI · Employee self-service.

## Repository Structure

```text
workora/
├── backend/
│   ├── docs/          # FRD, Technical Document, Code Structure, Logic flows, Multi-tenancy spec
│   ├── src/
│   └── tests/
└── frontend/
    ├── docs/
    │   ├── Workora_Frontend_Comprehensive_Docs.md
    │   └── Workora_Frontend_README.md
    ├── packages/shared/  # @workora/shared
    ├── workora-web/      # tenant portal (Next.js)
    └── workora-admin/    # admin panel (Next.js)
```

## Goal

Build scalable, multi-tenant Next.js + React apps that follows the same conventions as the JaXmart frontend and the Workora backend architecture.
