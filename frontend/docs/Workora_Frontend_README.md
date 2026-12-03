# Workora Frontend

> Next.js + React web app for the Workora multi-tenant HRMS & Payroll platform.

| | |
|---|---|
| **Version** | 2.0 (2026-12-03) — React rewrite, multi-tenant |
| **New app** | `frontend/workora-web` (Next.js 15, to be created) |
| **Legacy app** | `frontend/workora-ui` (Angular 19) — kept running until the port is complete, then removed |
| **Full guide** | [Workora_Frontend_Comprehensive_Docs.md](./Workora_Frontend_Comprehensive_Docs.md) |
| **Tenancy rules** | [../../backend/docs/MultiTenancy_Architecture.md](../../backend/docs/MultiTenancy_Architecture.md) |

## Overview

One web app serves three audiences:

| Area | URL | Users |
|---|---|---|
| Platform console | `/platform/*` | Workora platform users (SuperAdmin, Support, Billing) |
| Tenant app | `/app/*` | Organization users: TenantAdmin, HR, Finance, Managers |
| Self-service | `/app/my/*` | Every employee |

Each **Organization (tenant)** can own several **Companies (legal entities)**. The user works in one *active company* at a time and switches with the company switcher in the top bar. The app never sends a tenant id. The backend reads the tenant and company from the login token.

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
workora-web/src/
├── app/
│   ├── (auth)/                 # login, forgot/reset/set password
│   ├── (platform)/platform/    # platform console
│   ├── (app)/app/              # tenant app + my/ (self-service)
│   └── api/session/            # login / refresh / switch-company / logout route handlers
├── middleware.ts               # redirects for missing session / wrong area
├── components/                 # ui/, layout/, access/, providers/
├── features/                   # one folder per module: components, hooks, services, schemas, types
├── services/                   # cross-feature services (auth, me)
├── lib/                        # axios.ts, api-error.ts, swr-keys.ts, utils.ts
├── store/                      # session, support-mode, ui (Zustand)
├── hooks/                      # useDebounce, usePermission, useModule…
├── constants/                  # module, permission, error codes, navigation
├── types/                      # ApiResponse<T>, PagedResult<T>, Me
└── validations/                # shared zod rules (PAN, IFSC, phone…)
```

## Feature Folder

```text
features/employees/
├── components/      # EmployeeTable, EmployeeForm, EmployeeCard
├── hooks/           # useEmployees, useEmployee, useCreateEmployee (SWR)
├── services/        # employees.service.ts (axios)
├── schemas/         # employee.schema.ts (zod)
└── types.ts
```

Pages in `app/(app)/app/employees/` only compose these pieces.

## Key Rules

- All API calls go through `src/lib/axios.ts` via a service. No raw `fetch`.
- Identity, tenant, active company, roles, permissions and licensed modules come only from `GET /api/v1/auth/me` (`useSessionStore`).
- Never send `tenantId`. Only platform users in support mode send `X-Tenant-Id`.
- Use `uuid`s in routes and requests. Never show internal ids.
- Protect pages with layout guards (`<RequireModule>`, `<RequirePermission>`) and buttons with `<Can>`.
- Every SWR key includes the active company uuid. Switching company clears the SWR cache.
- Every form uses react-hook-form + zod. Server `errors[]` are mapped back to fields.
- Lists use server pagination (`pageSize` ≤ 100).

## Getting Started (once the app is created)

```powershell
cd frontend/workora-web
```

```powershell
npm install
```

```powershell
Copy-Item .env.example .env.local
```

```powershell
npm run dev
```

The app runs at `http://localhost:3000`. The backend must allow this origin in `Cors:AllowedOrigins`.

| Script | Purpose |
|---|---|
| `npm run dev` | Development server |
| `npm run build` / `npm run start` | Production build / serve |
| `npm run lint` | ESLint |
| `npm run typecheck` | TypeScript check |
| `npm test` | Unit and integration tests |
| `npm run e2e` | Playwright |

## Core Features

Platform console (organizations, plans, metrics, support mode) · Organization & companies · Users, roles & company access · Dashboard · Employees · Attendance & shifts · Leave · Payroll & compliance · Loans, expenses, overtime · Recruitment & onboarding · Performance & training · Assets, tasks, helpdesk · Documents & policies · Reports · Notifications · Workora AI · Employee self-service.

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
    ├── workora-web/   # Next.js app (new)
    └── workora-ui/    # Angular app (legacy, to be removed)
```

## Goal

Build a scalable, multi-tenant Next.js + React app that follows the same conventions as the JaXmart frontend and the Workora backend architecture.
