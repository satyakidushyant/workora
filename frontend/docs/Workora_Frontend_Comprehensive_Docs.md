# Workora
## Frontend Architecture & Development Guide (Next.js + React)
### Version 2.0 — Multi-Tenant Edition

---

## Document Control

| Field | Value |
|---|---|
| **Project** | Workora — 360° HRMS & Payroll SaaS |
| **Document** | Frontend Architecture & Development Guide |
| **Version** | 2.0 |
| **Date** | 2026-12-03 |
| **Status** | Approved target architecture — apps in progress (F1–F4) |
| **Applies to** | `frontend/workora-web` (tenant portal), `frontend/workora-admin` (admin panel) and `frontend/packages/shared` (`@workora/shared`). The Angular 19 app (`frontend/workora-ui`) has been removed. |
| **Related** | `backend/docs/MultiTenancy_Architecture.md` (tenancy authority), `backend/docs/Workora_Full_Frontend_Backend_Logic.md` (flows), `backend/docs/TechnicalDocument.md` (API catalog) |
| **Reference implementation** | JaXmart frontend (`jaxmart_monorepo/frontend`) — same stack and conventions |

### Revision History

| Version | Date | Description |
|---|---|---|
| 1.0 | 2026-08 | Angular Clean Architecture guide (NgRx, Angular Material). |
| 2.0 | 2026-12-03 | **Rewritten for React.** Next.js 15 App Router + React 19, same stack as JaXmart. Added multi-tenancy: session snapshot from `/auth/me`, company switcher, platform support mode, module licensing, tenant error handling. |
| 2.1 | 2026-12-03 | Split into two apps: tenant portal (`workora-web`, port 3000) and admin panel (`workora-admin`, port 3001), with common code in `@workora/shared`. Support mode replaced by a read-only support view in the admin panel. Added departments, designations and branches. |

---

## Table of Contents

1. [Technology Stack](#1-technology-stack)
2. [Architecture Principles](#2-architecture-principles)
3. [Folder Structure](#3-folder-structure)
4. [Routing & Route Groups](#4-routing--route-groups)
5. [Authentication & Session](#5-authentication--session)
6. [Multi-Tenancy in the Frontend](#6-multi-tenancy-in-the-frontend)
7. [Access Control (Permissions, Roles, Modules)](#7-access-control-permissions-roles-modules)
8. [API Layer (axios, services, SWR)](#8-api-layer-axios-services-swr)
9. [State Management](#9-state-management)
10. [Forms & Validation](#10-forms--validation)
11. [Components & Styling](#11-components--styling)
12. [File Uploads](#12-file-uploads)
13. [Performance Standards](#13-performance-standards)
14. [Security Standards](#14-security-standards)
15. [Testing](#15-testing)
16. [Build & Deployment](#16-build--deployment)
17. [Migration from Angular](#17-migration-from-angular)
18. [Rules for AI Coding Agents](#18-rules-for-ai-coding-agents)
19. [Checklists](#19-checklists)

---

## 1. Technology Stack

| Concern | Choice | Version |
|---|---|---|
| Framework | **Next.js** (App Router) | 15.x |
| UI library | **React** | 19.x |
| Language | TypeScript (`strict: true`) | 5.x |
| Styling | Tailwind CSS + design tokens; `clsx` + `tailwind-merge` | 3.4 |
| UI primitives | Radix UI (Dialog, Dropdown, Select, Tabs, Popover) | 1.x / 2.x |
| Icons | `lucide-react` | — |
| Global state | **Zustand** | 5.x |
| Server data | **SWR** | 2.x |
| HTTP | **axios** (one instance, interceptors) | 1.x |
| Forms | **react-hook-form** + **zod** (`@hookform/resolvers`) | 7.x / 4.x |
| Tables | TanStack Table (headless) | 8.x |
| Charts | Recharts | 2.x |
| Dates | `date-fns` (+ `date-fns-tz`, default zone from tenant) | — |
| Real-time | `@microsoft/signalr` (notifications, live attendance) | 10.x |
| HTML sanitising | DOMPurify | — |
| Unit tests | Vitest + React Testing Library | — |
| E2E tests | Playwright | — |
| Package manager | npm (single app); pnpm if moved into a monorepo | — |

---

## 2. Architecture Principles

1. **Feature slices.** Business code lives in `src/features/<module>/` (components, hooks, services, schemas, types). Pages in `src/app/` are thin: they compose feature components.
2. **One way to call the API.** Every request goes through `src/lib/axios.ts` via a service in `src/services/` or `src/features/<module>/services/`. No raw `fetch`, no second axios instance.
3. **Backend is authoritative.** Permission, module and tenant checks in the UI only hide things; the API enforces them (`MultiTenancy_Architecture.md` §5).
4. **The session snapshot is the single source of identity.** User, tenant, active company, roles, permissions and modules come from `GET /api/v1/auth/me`, stored in `useSessionStore`. Never decode the JWT for authorisation decisions.
5. **No internal ids in the UI.** Routes, query strings and forms use `uuid` only (ADR-MT-05). Never display GUIDs to users either.
6. **Client components only where needed.** Most pages of a logged-in app are client components; still keep `'use client'` at the leaf where a part is static (layouts, headers, empty states).
7. **Dependency direction:** `app/` → `features/` → `components/`, `services/`, `lib/`, `store/`, `types/`. A feature never imports another feature's internals; shared pieces move to `components/` or `lib/`.

---

## 3. Folder Structure

The frontend is an **npm workspace** with two Next.js apps and one shared package. Organization users and Workora staff never use the same app.

| Package | Port | Users | Session cookies |
|---|---|---|---|
| `workora-web` — tenant portal | 3000 | organization users (`utype = tenant`) | `wk_session`, `wk_company` |
| `workora-admin` — admin panel | 3001 | Workora staff (`utype = platform`) | `wka_session` |
| `packages/shared` — `@workora/shared` | — | code used by both apps | — |

```text
frontend/
├── package.json                          # workspaces: packages/*, workora-web, workora-admin
├── packages/shared/                      # @workora/shared (no build step; apps use transpilePackages)
│   ├── components/
│   │   ├── ui/                           # Button, Input, Select, Modal, DataTable, Badge, Card, Checkbox, ConfirmModal, Toaster
│   │   ├── layout/                       # AppShell, Sidebar, UserMenu, nav-types
│   │   ├── access/                       # Can, Require*, RequireSession (checks the account type of the app)
│   │   ├── auth/                         # AuthFrame, LoginForm, ForgotPasswordForm, ResetPasswordForm
│   │   ├── support/                      # support access log columns (portal and admin)
│   │   └── providers/                    # Providers (SWRConfig, navigator and cache bridges, Toaster)
│   ├── lib/
│   │   ├── axios.ts                      # the only axios instance; configureApi() hooks; per-request `support` option
│   │   ├── api-error.ts  form-errors.ts  navigation.ts  utils.ts
│   │   └── server/                       # session route handler factory, middleware helper (server only)
│   ├── services/                         # auth.service.ts, session.ts (bootstrapSession, reloadMe)
│   ├── store/                            # session, toast, ui (Zustand)
│   ├── hooks/                            # useDebounce, usePermission, useModule
│   ├── constants/                        # module codes, permission codes, error codes, shared messages (AuthMessages, CommonMessages)
│   ├── types/                            # ApiResponse<T>, PagedResult<T>, Me, TenantProfile
│   └── validations/                      # shared zod rules (password)
├── workora-web/src/                      # tenant portal
│   ├── app/
│   │   ├── (auth)/                       # login, forgot/reset/set password (shared forms)
│   │   ├── (app)/app/                    # layout: RequireSession userType="tenant" + company switcher
│   │   │   ├── dashboard/ organization/ users/ roles/
│   │   │   ├── employees/ departments/ designations/ branches/
│   │   │   ├── my/                       # Employee Self-Service (planned)
│   │   │   ├── billing-status/           # shown for PastDue / Expired / Suspended
│   │   │   └── not-licensed/             # "not in your plan" page
│   │   └── api/session/                  # login, refresh, switch-company, logout (cookie prefix wk)
│   ├── middleware.ts                     # routeBySession(request, 'wk_session', '/app/dashboard')
│   ├── components/layout/                # CompanySwitcher, SubscriptionBanner
│   ├── features/                         # employees/, company-setup/, users/, roles/, organization/, dashboard/
│   ├── services/company.ts               # switchCompany
│   ├── hooks/  lib/swr-keys.ts  constants/navigation.ts
├── workora-admin/src/                    # admin panel
│   ├── app/
│   │   ├── (auth)/                       # login, forgot/reset/set password (shared forms)
│   │   ├── (admin)/                      # layout: RequireSession userType="platform"
│   │   │   ├── dashboard/ plans/ billing/
│   │   │   └── organizations/            # list, new, [uuid] (subscription, modules, status), [uuid]/support
│   │   └── api/session/                  # login, refresh, logout (cookie prefix wka)
│   ├── middleware.ts                     # routeBySession(request, 'wka_session', '/dashboard')
│   ├── features/platform/                # organizations, plans, metrics
│   ├── features/support/                 # read-only support view: reasons store, support.service
│   └── lib/swr-keys.ts  constants/navigation.ts
└── docs/
```

Imports: apps use `@/…` for their own files and `@workora/shared/<path>` for shared code. Files inside `packages/shared` use relative imports only. Each app's `tailwind.config.ts` scans `../packages/shared/**` too.

Naming:

| Item | Convention | Example |
|---|---|---|
| Component file | PascalCase `.tsx` | `EmployeeTable.tsx` |
| Hook | `useXxx.ts` | `useEmployees.ts` |
| Service | `<area>.service.ts` | `leave.service.ts` |
| Zod schema | `<area>.schema.ts` | `employee.schema.ts` |
| Messages | `features/<area>/messages.ts` | `EmployeeMessages.Promoted(fullName)` |
| Store | `<area>.store.ts` | `session.store.ts` |
| Route folder | kebab-case | `billing-status/` |

---

## 4. Routing & Route Groups

| App | Area | URL | Who | Guard |
|---|---|---|---|---|
| both | Auth | `/login`, `/forgot-password`, `/reset-password`, `/set-password` | anyone | none (signed-in users go home) |
| tenant portal | Tenant app | `/app/*` | organization users | `<RequireSession userType="tenant">` |
| tenant portal | Self-service | `/app/my/*` | users linked to an employee | `<RequireEmployee>` (planned) |
| admin panel | Platform | `/dashboard`, `/organizations/*`, `/plans`, `/billing` | Workora staff | `<RequireSession userType="platform">` |

An account of the wrong type is refused twice: the app's `/api/session/login` refuses it (403 `WRONG_APP`, and the issued refresh token is revoked), and `RequireSession` signs it out if it ever gets a session.

### 4.1 `middleware.ts`

Runs at the edge before every non-static request. It only checks that the app's own session cookie exists; it does no permission checks. Both apps use the shared helper:

```ts
// workora-web/src/middleware.ts
import { routeBySession } from '@workora/shared/lib/server/middleware';

export function middleware(request: NextRequest) {
  return routeBySession(request, 'wk_session', '/app/dashboard');   // admin: 'wka_session', '/dashboard'
}
```

No session → `/login?redirect=<path>`; signed in on `/` or `/login` → home.

### 4.2 Layout guards

```tsx
// src/app/(app)/app/payroll/layout.tsx
export default function PayrollLayout({ children }: { children: React.ReactNode }) {
  return (
    <RequireModule module={ModuleCodes.Payroll}>
      <RequirePermission anyOf={['payroll.view', 'payroll.manage']}>{children}</RequirePermission>
    </RequireModule>
  );
}
```

A failed check redirects to `/app/dashboard` (permission) or `/app/not-licensed` (module) and shows a toast. No partial data is rendered (FR-AC.7).

---

## 5. Authentication & Session

### 5.1 Token storage

| Token | Where | Why |
|---|---|---|
| Access token (JWT, short-lived) | Memory only (`useSessionStore`) | Sent as `Authorization: Bearer`; gone on reload, re-obtained by refresh. |
| Refresh token (rotating) | **httpOnly, Secure, SameSite=Strict cookie** `wk_session` (portal) or `wka_session` (admin), set by the app's route handlers in `app/api/session/*` | JavaScript can never read it. Different names because cookies are per host, not per port. |
| Active company (portal) | httpOnly cookie `wk_company` | Sent on every refresh so the session stays in the switched company. |

Both apps build their handlers with `createSessionHandlers({ cookiePrefix, userType, wrongAppMessage })` from `@workora/shared/lib/server/session`. They proxy to the backend:

| Route handler | Backend call | Cookie effect |
|---|---|---|
| `POST /api/session/login` | `POST /api/v1/auth/login` | refuses the other account type (403 `WRONG_APP`); sets the session cookie; returns the access token |
| `POST /api/session/refresh` | `POST /api/v1/auth/refresh` | rotates `wk_session`; returns new access token |
| `POST /api/session/switch-company` (portal only) | `POST /api/v1/auth/switch-company` | rotates `wk_session`, sets `wk_company`; returns new access token |
| `POST /api/session/logout` | `POST /api/v1/auth/logout` | clears cookies |

All other API calls go **directly** from the browser to the backend (`NEXT_PUBLIC_API_BASE_URL`) with the in-memory access token.

### 5.2 Boot sequence

```mermaid
sequenceDiagram
    autonumber
    participant B as Browser
    participant N as Next.js route handler
    participant API as Workora API
    B->>N: open /app/dashboard (cookie wk_session)
    N-->>B: page shell
    B->>N: POST /api/session/refresh
    N->>API: POST /auth/refresh (refresh token from cookie)
    API-->>N: access token + rotated refresh token
    N-->>B: access token (cookie rotated)
    B->>API: GET /auth/me (Bearer)
    API-->>B: user, tenant, activeCompany, companies, roles, permissions, modules
    B->>B: useSessionStore.setSession(...) then render shell
```

### 5.3 Session store

```ts
// src/store/session.store.ts
import { create } from 'zustand';
import type { Me } from '@/types/me';

interface SessionState {
  accessToken: string | null;
  me: Me | null;
  status: 'idle' | 'loading' | 'ready' | 'signed-out';
  setSession: (token: string, me: Me) => void;
  setToken: (token: string) => void;
  clear: () => void;
}

export const useSessionStore = create<SessionState>(set => ({
  accessToken: null,
  me: null,
  status: 'idle',
  setSession: (accessToken, me) => set({ accessToken, me, status: 'ready' }),
  setToken: accessToken => set({ accessToken }),
  clear: () => set({ accessToken: null, me: null, status: 'signed-out' }),
}));
```

`Me` mirrors the backend `/auth/me` contract (`MultiTenancy_Architecture.md` §6.5): `user`, `tenant` (`uuid`, `name`, `code`, `status`, `plan`, `seatLimit`, `activeSeats`, `modules[]`), `activeCompany`, `companies[]`, `roles[]`, `permissions[]`, `employee`, `supportMode`.

---

## 6. Multi-Tenancy in the Frontend

The frontend **never decides** which tenant it is in. It shows what `/auth/me` says and sends only the bearer token. Rules from `MultiTenancy_Architecture.md` the UI must respect:

| Rule | Frontend behaviour |
|---|---|
| Tenant comes from the JWT (`tid`) | Never put `tenantId` in any request body, query or route. |
| Active company comes from the JWT (`cid`) | Never send `companyId` to "switch" data; use the company switcher. |
| Only `uuid`s leave the API | Routes like `/app/employees/[uuid]`. |
| Cross-tenant access returns 404 | Treat 404 as plain "not found" — nothing that hints at another tenant. |
| `X-Tenant-Id` is for the admin panel only | Sent only on requests made with the `support` option (§6.3). The tenant portal never sends it. |

### 6.1 Topbar

Shows organization name, active company name + code, role badge (Super Admin / Tenant Admin / HR Admin / Finance Manager / Manager / Employee), notifications and user menu.

### 6.2 Company switcher

Visible when `me.companies.length > 1`.

```mermaid
sequenceDiagram
    autonumber
    participant U as User
    participant CS as CompanySwitcher
    participant N as /api/session/switch-company
    participant API as Workora API
    U->>CS: pick "Acme Logistics LLP"
    CS->>N: POST { companyUuid }
    N->>API: POST /auth/switch-company
    API-->>N: new tokens (cid = new company)
    N-->>CS: access token
    CS->>API: GET /auth/me
    CS->>CS: setSession() and clear the whole SWR cache
    CS->>U: router.replace('/app/dashboard') + toast
```

- The SWR cache is cleared on switch (`mutate(() => true, undefined, { revalidate: false })`), and every SWR key includes the active company uuid (`swr-keys.ts`), so data from the previous company can never render.
- Open forms with unsaved changes show a "discard changes?" confirm before switching.
- `TenantAdmin` additionally sees an "All companies" consolidated view on the organization dashboard (read-only aggregates from the API). It is a page, not a switcher option.

### 6.3 Support view (admin panel)

Staff with `superadmin.tenant.support` look into an organization from the admin panel, never from the tenant portal:

1. On `/organizations/[uuid]` choose **Support view** and enter a reason (at least 10 characters).
2. The reason is kept per organization in `useSupportTargets` (Zustand + `sessionStorage`, gone when the tab closes).
3. `/organizations/[uuid]/support` shows read-only tabs: **Employees** (with a company picker), **Users**, **Companies**, **Support log**.
4. Each call passes `{ support: { tenantUuid, reason, companyUuid? } }` to axios, which adds `X-Tenant-Id`, `X-Support-Reason` and optional `X-Company-Id`. The staff token and `/auth/me` never change.
5. **End support view** forgets the reason. Every request is in the organization's support access log, which the organization's admins also see.

### 6.4 Subscription and tenant status

| `me.tenant.status` / API error | UI |
|---|---|
| `Trial` | Small banner with days left (TenantAdmin only). |
| `PastDue` | Amber banner "Payment overdue — access will be limited on <graceUntil>". |
| `402 SUBSCRIPTION_EXPIRED` | Banner + write buttons disabled; TenantAdmin routed to `/app/billing-status`. |
| `403 TENANT_SUSPENDED` | Non-TenantAdmin: signed out with message. TenantAdmin: `/app/billing-status`. |
| `401 TENANT_CANCELLED` / `TENANT_NOT_FOUND` | Signed out with message. |
| `422 PLAN_SEAT_CAP_EXCEEDED` | Dialog "Your plan allows N active employees (M in use)"; TenantAdmin gets an "Upgrade" call-to-action. |
| `422 PLAN_COMPANY_CAP_EXCEEDED` | Same pattern for companies. |

---

## 7. Access Control (Permissions, Roles, Modules)

### 7.1 Hooks

```ts
// src/hooks/usePermission.ts
export function usePermission(code: string | string[], mode: 'all' | 'any' = 'any') {
  const perms = useSessionStore(s => s.me?.permissions ?? []);
  const codes = Array.isArray(code) ? code : [code];
  return mode === 'all' ? codes.every(c => perms.includes(c)) : codes.some(c => perms.includes(c));
}

// src/hooks/useModule.ts
export function useModule(module: ModuleCode) {
  return useSessionStore(s => s.me?.tenant?.modules.includes(module) ?? false);
}
```

### 7.2 Components

| Component | Purpose |
|---|---|
| `<Can permission="employee.manage">` / `anyOf` / `allOf` | Render children only if allowed; optional `fallback`. |
| `<HasRole role="TenantAdmin">` | Role check. |
| `<HasModule module="PAYROLL">` | Licensed-module check. |
| `<PlatformOnly>` | Platform users only. |
| `<RequirePermission>`, `<RequireModule>`, `<RequireTenantSession>`, `<RequireEmployee>` | Same checks used in layouts; redirect on failure. |

```tsx
<Can permission="employee.manage">
  <Button onClick={openCreate}>Add employee</Button>
</Can>
```

### 7.3 Sidebar

The sidebar is built from one config (`src/constants/navigation.ts`) where each item declares `module`, `anyPermission` and `area`. An item renders only if all checks pass, so unlicensed modules and forbidden pages disappear without extra code.

---

## 8. API Layer (axios, services, SWR)

### 8.1 Response types

```ts
// src/types/api.ts — mirrors Workora.Shared/Responses
export interface ApiResponse<T> {
  isSuccess: boolean;
  message: string;
  data: T | null;
  errorCode?: string;
  errors?: { field: string; message: string }[];
  traceId?: string;
}

export interface PagedResult<T> {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}
```

### 8.2 The axios instance (`@workora/shared/lib/axios`)

Request interceptor:

1. `Authorization: Bearer <accessToken>` from `useSessionStore`.
2. If the request has the `support` option (admin panel only): `X-Tenant-Id`, `X-Support-Reason` and optional `X-Company-Id`.
3. `Idempotency-Key` when the caller passes `{ idempotent: true }` (payroll run, bulk import, loan disbursal).
4. Never adds tenant headers for tenant users.

Response interceptor:

| Status / code | Action |
|---|---|
| `401` (no tenant code) | One refresh via `/api/session/refresh` (a single in-flight promise shared by concurrent requests), then replay; on failure `clear()` and go to `/login?session_expired=true`. |
| `401 TENANT_CANCELLED`, `TENANT_NOT_FOUND` | Sign out with message. |
| `402 SUBSCRIPTION_EXPIRED` | Set subscription banner state; reject. |
| `403 TENANT_SUSPENDED` | App hook `onTenantSuspended` (portal: TenantAdmin → `/app/billing-status`, others signed out). Toast only on support requests. |
| `403 MODULE_NOT_LICENSED` | App hook `onModuleNotLicensed` (portal: `/app/not-licensed`). Each app sets its hooks with `configureApi()`. |
| `403 SUPPORT_MODE_READ_ONLY` | Toast "Support access is read-only". |
| `409 RECORD_IN_USE` | The record is still referenced (e.g. a department with designations); pages show the reason. |
| `403` other | Toast "You don't have access to this action". |
| `404` | Reject; pages show their not-found state. |
| `400` / `422` with `errors[]` | Reject with a typed `ApiError`; forms map `errors[]` onto fields. |
| `5xx` | Toast with `traceId` for support. |

### 8.3 Services and hooks

```ts
// src/features/employees/services/employees.service.ts
export const employeesService = {
  list: (q: EmployeeListQuery) =>
    api.get<ApiResponse<PagedResult<EmployeeListItem>>>('/api/v1/employees', { params: q }),
  get: (uuid: string) => api.get<ApiResponse<EmployeeDetail>>(`/api/v1/employees/${uuid}`),
  create: (body: CreateEmployeeInput) => api.post<ApiResponse<string>>('/api/v1/employees', body),
};

// src/features/employees/hooks/useEmployees.ts
export function useEmployees(q: EmployeeListQuery) {
  const companyUuid = useSessionStore(s => s.me?.activeCompany?.uuid);
  return useSWR(
    companyUuid ? keys.employees(companyUuid, q) : null,
    () => employeesService.list(q).then(r => r.data.data!),
  );
}
```

- SWR keys always start with the active company uuid (`['c', companyUuid, 'employees', q]`).
- Mutations call the service, then `mutate()` the affected keys.
- List queries send `pageNumber` and `pageSize` (max 100, matching the backend clamp).

---

## 9. State Management

| Kind of state | Tool |
|---|---|
| Server data (lists, details, dashboards) | SWR |
| Identity, tenant, company, permissions, modules | `useSessionStore` (Zustand) |
| Support reasons (admin panel) | `useSupportTargets` (Zustand + `sessionStorage`) |
| UI preferences (sidebar, theme, table density) | `useUiStore` (Zustand + `localStorage`, wrapped in try/catch) |
| Form state | react-hook-form |
| Local widget state | `useState` / `useReducer` |
| URL state (filters, page, tab) | `useSearchParams`, so filtered views can be bookmarked |

Never copy server data into Zustand.

---

## 10. Forms & Validation

- Every form uses **react-hook-form** with a **zod** schema (`zodResolver`).
- Schemas live in `src/features/<module>/schemas/`; shared rules in `src/validations/` (PAN, IFSC, UAN, phone, email, pincode, masked Aadhaar).
- Client rules mirror backend FluentValidation rules; the backend is still the authority. `errors[]` from a `400`/`422` are mapped back to fields with `setError`.
- Submit buttons disable and show a spinner while submitting; high-value actions (run payroll, approve loan, bulk import) also send an `Idempotency-Key`.
- Forms never contain `tenantId`. A `companyUuid` field appears only in TenantAdmin screens that act on another company of the same tenant, and only lists `me.companies`.

---

## 11. Components & Styling

- **Tailwind CSS** with tokens in `tailwind.config.ts` (brand colours, radius, spacing scale). No component-level CSS files except for third-party overrides.
- **Radix UI** for accessible primitives (dialog, dropdown, select, tabs, popover), wrapped once in `components/ui/`.
- `cn()` (`clsx` + `tailwind-merge`) for conditional classes.
- Dark mode with `dark:` classes and the `class` strategy, toggled from `useUiStore`.
- Status badge colours: `Approved` green, `Pending` amber, `Rejected` rose, `Draft` slate, `Cancelled` gray.
- Data tables: TanStack Table with server-side sorting and pagination, sticky header, row-actions menu, empty and skeleton states.
- Accessibility: WCAG 2.1 AA — labels on every input, visible focus rings, keyboard-operable menus, `aria-live` for toasts.
- Presentational components receive props only; only feature containers call hooks that fetch data.

---

## 12. File Uploads

1. The user picks a file (`<input type="file">` or drop zone). Check type and size on the client (PDF/JPEG/PNG; 10 MB documents, 2 MB photos).
2. Send `multipart/form-data` through the feature service:
   ```ts
   const form = new FormData();
   form.append('file', file);
   await api.post(`/api/v1/employees/${employeeUuid}/documents`, form);
   ```
3. The backend checks magic bytes, stores the file in the tenant folder (`tenants/{tenantUuid}/companies/{companyUuid}/…`) and returns the record.
4. Downloads always go through the API, which returns a short-lived signed URL. Never store or share raw Cloudinary URLs.

---

## 13. Performance Standards

- Route-level code splitting is automatic; heavy widgets (charts, rich text, maps for field tracking) load with `next/dynamic`.
- Search inputs debounce 300 ms (`useDebounce`).
- Paginate every list; virtualise long lists (attendance punches, GPS pings).
- `next/image` for logos and avatars.
- SWR `dedupingInterval` 5 s; dashboards use `refreshInterval` only where live data matters (live attendance).
- Budget: first-load JS under 250 KB gzipped for `/app/dashboard`.

---

## 14. Security Standards

- Refresh token only in an httpOnly cookie; access token only in memory.
- Never `dangerouslySetInnerHTML` without DOMPurify (policy text, helpdesk comments).
- Strict Content-Security-Policy and security headers from `next.config.ts` `headers()`.
- No secrets in `NEXT_PUBLIC_*` variables.
- Support-mode state only in `sessionStorage`, cleared on exit and sign-out.
- Never log tokens, PAN, Aadhaar or bank details to the console or to error reporting.
- Mask sensitive fields by default (bank account `XXXX1234`, PAN `ABCXX1234X`) with a permission-gated "reveal".

---

## 15. Testing

| Level | Tool | Must cover |
|---|---|---|
| Unit | Vitest + RTL | access components (`Can`, `HasModule`), hooks, zod schemas, axios interceptor error mapping |
| Integration | Vitest + MSW | feature pages against a mocked API, including 402/403/404/422 tenant errors |
| E2E | Playwright | login per role, company switch clears data, support-mode banner + read-only, unlicensed module redirect, seat-cap dialog, ESS leave apply |

Tenancy E2E (mirrors backend AC-MT): sign in as Tenant A, open a Tenant B employee URL → not-found page; switch company → no rows from the previous company are visible.

---

## 16. Build & Deployment

### 16.1 Environment variables (`.env.example`)

| Variable | Example | Notes |
|---|---|---|
| `NEXT_PUBLIC_API_BASE_URL` | `https://api.workora.app` | Browser → API. |
| `API_INTERNAL_URL` | `http://workora-api:8080` | Route handlers → API inside the cluster. |
| `SESSION_COOKIE_DOMAIN` | `.workora.app` | |
| `NEXT_PUBLIC_SIGNALR_URL` | `https://api.workora.app/hubs/notifications` | |
| `NEXT_PUBLIC_MAP_TILE_URL` | `https://tile.openstreetmap.org/{z}/{x}/{y}.png` | Web app, field map tiles (`{z}`, `{x}`, `{y}`, optional `{s}`); `off` draws routes without a map. Default OpenStreetMap. |
| `NEXT_PUBLIC_MAP_ATTRIBUTION` | `© OpenStreetMap contributors` | Credit shown on the map; set it to match the tile server. |

Both apps use the same variables. Backend CORS must list both origins (`http://localhost:3000` and `http://localhost:3001` in development).

### 16.2 Docker

Multi-stage: `node:20-alpine` → `npm ci` → `next build` (`output: 'standalone'`) → run `node server.js` as a non-root user. One image per app (portal on 3000, admin on 3001) for all environments; route handlers read configuration from environment variables at runtime.

### 16.3 Scripts

Run `npm install` once in `frontend/`. From there:

| Script | Purpose |
|---|---|
| `npm run dev:web` / `npm run dev:admin` | Tenant portal on 3000 / admin panel on 3001 |
| `npm run build` | Builds both apps |
| `npm run lint` / `npm run typecheck` / `npm test` | Runs in every workspace |
| `npm run e2e` | Playwright (planned) |

Each app also has `dev`, `build`, `start`, `lint`, `typecheck` and `test` (`npm run dev -w workora-admin`).

---

## 17. Migration from Angular

| Step | Work | Done when |
|---|---|---|
| F0 | This document. | Merged. |
| F1 | Create `frontend/workora-web` (Next.js 15, Tailwind, lint, Docker), app shell, `/api/session/*`, `middleware.ts`, session store, axios instance, access components. | **Done 2026-12-03** (Docker file still to add). The switched company is kept in the httpOnly `wk_company` cookie and sent on every refresh. |
| F2 | Platform console (organizations, plans, metrics, support mode). | **Done 2026-12-03**: metrics, organizations (list, create, detail, subscription, module overrides, suspend/reactivate/cancel), plans (read-only). Moved to its own app `workora-admin` with a read-only support view (employees, users, companies, support log). Plan editing still to do. |
| F3 | Organization & company setup, users, roles, company switcher. | **Done 2026-12-03**: organization page, add company, company switcher, users (list, create, profile, activate/deactivate, set password), user roles and company access, roles (list, create, rename, clone, delete, permission matrix). |
| F3b | Company setup: departments, designations, branches. | **Done 2026-12-03**: list, search, create, edit, delete for each; designations filter by department; branch time zone and head office. |
| F4 | Employees, attendance, shifts, leave, ESS. | **Employees done 2026-12-03**: list (search, department, branch and status filters), create (with manager), profile (employment, personal, emergency contacts, bank accounts, direct reports, history), edit, transfer, promote, end employment, rehire. **Attendance and shifts done 2026-12-03**: shifts (add, edit, delete, night shifts, grace and break), monthly roster (assign to one employee or a whole department, end an assignment), daily attendance register with today's counts, manual marking by HR, an employee's month with summary, correction requests (approve, reject). **Leave done 2026-12-03**: requests (filter, approve, reject, cancel, HR applies for an employee), my leave (balance cards, apply, cancel), month calendar (approved and waiting), balances per employee and year (change allocation), leave types (add, edit, stop using). **Employee self-service done 2026-12-03**: My workspace nav group; my day (check in and out, this month's stats, leave balances), my attendance (month view, ask HR to fix a day, my correction requests), my profile (work and personal details, edit phone and address, change password); my leave reuses the leave screens. |
| F5 | Payroll, compliance, loans, expenses, overtime. | **Payroll done 2026-12-03**: payroll runs (run a month, status filter), run detail (payslips with search, payslip view, calculate again, approve, mark as paid, cancel, bank transfer CSV), salary structures (earnings and deductions as fixed, % of basic or % of gross, with an example), salary on the employee profile (history, set or change with a preview), my payslips in My workspace. **Compliance done 2026-12-03**: monthly returns (statutory dues from approved payroll with employer shares, missing-number alerts, EPF ECR / ESIC / PT downloads), declarations review (verify or send back with a comment), TDS statements (printable, April–March), statutory numbers card on the employee profile, My tax in My workspace (declaration form and own statement), hint in the structure editor about the PF/ESI/PT/TDS codes. **Loans and expenses done 2026-12-03**: Loans (Finance; status filter and search, review with payout date or rejection reason, repayment schedule), Expenses (Finance and managers; status and category filters, review with the actions the server allows, receipt viewing), My loans (ask for a loan with an instalment estimate, progress and schedule) and My expenses (claim with an optional PDF/image receipt, totals by stage) in My workspace; payroll payslips show `Expense reimbursement` and `Loan repayment` lines. **Overtime done 2026-12-03**: Overtime under People (pending by default, status, month and search filters, total hours; review with approve plus an optional comment, or reject with a reason) and My overtime in My workspace (request with live hours and next-day end, cancel while pending, totals waiting, to be paid and paid); payslips show an `Overtime` line. |
| F6 | Remaining modules (assets, tasks, performance, helpdesk, recruitment, onboarding, training, documents, policies, reports, AI assistant). | **Assets done 2026-12-03**: Assets under People (counts by status that filter the list, status, category and search by tag, name, serial or holder; add asset with category suggestions), asset page (details, who has it, hand-over history; assign, take back with condition or straight to repair, send to repair, back from repair, retire, edit), an Assets card on the employee profile, and My assets in My workspace (with you now, returned). **Tasks done 2026-12-03**: My tasks in My workspace (board To do / In progress / In review / Done, overdue cards in red, tabs Assigned to me / Assigned by me for managers, add a task), Tasks under People for managers and HR (open, waiting for review and overdue counts that filter the list, status, priority and search, overdue rows highlighted, new task with the employee picker), and the task page (status, priority, due, the buttons the user may use: start, hand in, mark done, send back with a reason, back to to do, reopen, edit or reassign, cancel; comments with the activity log). **Performance done 2026-12-03**: My performance in My workspace (own reviews with the step and final rating, own goals with progress), Performance under People (Reviews tab with cycle, status and search filters; Goals tab with progress, edit and cancel, set a goal for a report or anyone for HR), Review cycles for HR (progress per cycle, open a cycle), the cycle page (counts by step, add everyone or one employee, edit, close when all final) and the review page (self review, manager review and sign-off forms with 1–5 ratings, skip self review, return to manager, change reviewer, remove; the employee sees the outcome once final). **Helpdesk done 2026-12-03**: My tickets in My workspace (raised by me, assigned to me), the Helpdesk queue under People and the ticket page with replies, internal notes and the agent's buttons. **Recruitment done 2026-12-03**: Recruitment under People (counts, tabs Job postings / Candidates / Offers, new posting), the posting page (candidates by stage, add candidate, open, hold, close, reopen, edit), the candidate page (stage buttons, interview rounds with move, cancel and feedback, the offer with send, new link, withdraw and a one-time copyable link, hire into an employee record, notes and activity), My interviews in My workspace (feedback owed, coming up, done), and the public `/offer?token=` page (printable letter, accept, decline with a reason). **Onboarding done 2026-12-04**: Onboarding under People (in progress, late, documents to check and completed-this-month counts, status filter and search, start onboarding), the company checklist (add, edit, remove, add the usual items when empty), the onboarding page (items grouped by who does them with due or late labels; mark done, accept or send back a document with a reason, not needed with a reason, reopen, upload and view documents, add an extra item, cancel with a reason), an Onboarding card on the employee profile (progress, start or start again), and My onboarding in My workspace (documents to hand in, what was sent back and why). **Training done 2026-12-04** (shown with the Performance module): Training under People for HR (not started, running, drafts and held-this-year counts, current-and-upcoming by default, status, category and search, new program), the program page (who is in it with nominated-by, score and rating; announce, nominate people or a department, mark as held, edit, cancel with a reason; withdraw, outcome with score, rate it — each as the server allows; managers nominate and see only their reports), a Training card on the employee profile, and My training in My workspace (my programs with status, score and rate it; programs open for sign-up). **Documents done 2026-12-04**: Documents under People for HR (waiting-for-a-check, expiring-in-30-days, expired and total counts that filter the list; whose, status, expiry, category and search; upload an employee's or a company document, shown to everyone or HR only; verify, send back with a reason, new file, edit, delete — each as the server allows; files open in a new tab through the API), a Documents card on the employee profile, and My documents in My workspace (hand in a document, new file after it is sent back, the company's shared documents); everyone else opening Documents sees the shared company documents. **Policies done 2026-12-04**: Policies in My workspace for everyone. HR: published, drafts, archived and waiting-for-you counts that filter the list, category and search, new policy; policy page with the draft editor (text, file, change note, effective date; save, publish, discard), new version, edit, archive, restore, delete as the server allows, the version in force, who acknowledged it (pending first, by department) and the version history. Employees: published policies with those waiting for them marked; acknowledge the version in force, read older versions. **Reports done 2026-12-04**: Reports under Finance with tabs Headcount (tiles, 12-month column chart with the figures beside it, bars by company, department, branch, status, gender and employment type), Attrition (year; rate, leavers, joiners, leavers by month and department, who left), Leave (year; used %, by leave type, days by month and department), Attendance (month and year; rates by department, absent days) and Payroll cost (shown only with payroll access; 3–24 months, gross by month and department). An all-companies switch for people with more than one company, an Excel download with `reports.export`, and managers see their direct reports. Charts are plain HTML bars in one hue with tooltips; every figure is also printed. **AI assistant done 2026-12-04**: Ask Workora under My workspace (module `WORKORA_AI`): a conversation with sample questions for the topics the person may ask about, each answer with its figures, a link to the page and who answered (Workora or Claude); a note says whether anything leaves Workora. The conversation is kept only on the page. This completes F6. |
| F7 | Remove `frontend/workora-ui` (Angular). | Done 2026-12-03, ahead of feature parity: Angular screens are rebuilt from the docs, not ported. |
| F8 | Notifications. | **Done 2026-12-04**: a bell in the top bar (unread count, checked every minute; the latest eight when opened, mark all read, see all) and the Notifications page (All / Unread, a page of 20 at a time, mark all read). Opening a notification marks it read and follows its link; only `/app/...` links are followed. Polling, not SignalR, for now. |
| F9 | Holidays & weekly offs. | **Done 2026-12-04**: the Holidays page (My workspace): the year's holidays by month with year arrows, the next holiday and the weekly days off; HR filters by branch, adds, edits and removes holidays, imports a pasted list (date and name per line, optional kind; checked as you type, skipped ones listed after) and sets the weekly days off. |
| F10 | Field tracking. | **Done 2026-12-04**: My field visits (check in with the browser's location, check out with notes, the day's visits, km, route sketch and battery, a day picker, and "share my location" which sends the location every 2 minutes while the page is open and keeps unsent ones) and Field team (today's board with online dot, open visit, last seen and map link, visits, km and battery; each person's day in a dialog; a visit list by date range with search and total km). No map library: the route is an SVG sketch, links open OpenStreetMap. |
| F11 | Audit log. | **Done 2026-12-04**: the Audit log page (Administration, `audit.view`: the owner and HR Admin): Changes tab with date range, record, action, person, search and "this company only" filters, a page of entries (time, who, a Support badge, action, record, the changed fields), an entry dialog with each field before and after, IP and browser, and "show this record's history", and an Excel download; Sign-ins tab with dates, result and search, each attempt's outcome, reason, IP and browser, and the failed count. |
| F12 | Financial years. | **Done 2026-12-04**: the Financial years page (Company setup, `financialyears.view`; HR Admin and Finance manage): the company's years newest first with months and a status badge, make current, close (with a confirm), reopen, edit and remove as the API allows each year, an Add year modal prefilled with the suggested next year (dates checked as whole months, at most 15), and a side card with the current year and the start month. |
| F13 | Payheads. | **Done 2026-12-04**: Payroll → Payheads tab (`payroll.manage`): earnings and deductions side by side with code, category, value, taxable and how many structures use each; add and edit in a modal (the code is locked once a structure uses it), stop using / use again, remove an unused one, and "Add the usual payheads" when some are missing. The salary structure form gets an "Add a payhead…" picker that adds the payhead's line. |
| F14 | Company settings. | **Done 2026-12-04**: Administration → Settings (`settings.view`; changes need `settings.manage`): grouped cards with a number input per setting showing its unit, usual value and range, a button to put it back to the usual value, Discard and Save (only changed values are sent; the API's field errors are shown on the setting). Read-only for HR and Finance. The expense and loan forms now only check the outer bounds; the company's limits come back from the API as field errors. |
| F15 | Salary revisions. | **Done 2026-12-04**: People → Salary revisions (module `SALARY_REVISE`, `salary.propose`; managers see their direct reports', HR and finance everyone's): a status filter, counts waiting for HR and finance, and a table of current → new basic with the change, date and status. "Propose revision" offers the people the caller may propose for, with today's salary, a percentage or amount with the new basic shown as you type (rounded like the API), the date (no earlier than the first unpaid month) and an optional new structure. Clicking a revision shows its trail and, for whoever decides next, Send to finance / Approve / Reject with a note; the proposer can withdraw it. |
| F16 | Resignation and exit clearance. | **Done 2026-12-04**: My workspace → Resignation (`exits.self`): resign with a last working day (30 days ahead by default) and a reason, see the status and the clearance, and withdraw while HR has not accepted it. People → Exits (module `LIFECYCLE`, `exits.view`): a status filter, counts waiting and in clearance, and a table with the clearance progress and assets still out. Clicking an exit shows its trail, the checklist (ticked by HR; finance ticks the settlement), the assets still out, and Accept (with the agreed day), Withdraw (with a note) and Complete, disabled with the reason until the clearance is done, the assets are back and the day has come. "Start an exit" lets HR record a resignation or a termination. |
| F17 | Moving an employee to another company. | **Done 2026-12-07**: Employee page → Actions → Move to another company (module `LIFECYCLE`, `employees.transfer`). The dialog lists what stops the move, if anything; otherwise the companies the user can use, the first day there (bounded by the dates allowed), department, designation (of that department), branch, manager and an optional salary, and a reason. A "Records in other companies" card on the employee page links the person's records across companies once they have moved. |
| F18 | Closing a loan early. | **Done 2026-12-07**: Loans → open an active loan → Close loan early (`loans.approve`). The form takes how it ends (paid off by the employee or written off by the company), the day it was settled (between the payout date and today) and a note, and warns that a payroll already calculated needs calculating again. The loan summary shows what was paid off or written off and when, with the note, and the schedule marks the remaining instalments Settled; employees see the same on My loans. |
| F19 | Half-day and full-day hours per shift. | **Done 2026-12-07**: the shift form (Attendance → Shifts) has optional Full day and Half day hours, checked against the shift's length and each other; the shifts list has a Short days column ("Half day under 8 h · absent under 4 h"). The check-out toast on My day says when today counts as a half day or absent. |
| F20 | Overtime pay register. | **Done 2026-12-07**: `/app/overtime/register` (nav: Payroll → Overtime register; `payroll.view`, module `OVERTIME`; also linked from the Overtime page). A month picker (last month by default), totals (approved hours, paid by payroll, awaiting payroll), a note with the requests still waiting for approval, a table by employee, and a dialog with each request and the payroll month that paid it. Download CSV saves the register file. |
| F21 | Branch state for professional tax. | **Done 2026-12-07**: the branch form (Company setup → Branches) has a State select of Indian states and union territories (`features/company-setup/states.ts`), with a hint when payroll deducts that state's professional tax; the branch list shows the state and a PT badge. |
| F22 | Gratuity and statutory bonus reports. | **Done 2026-12-07**: two new Compliance tabs (`compliance.view`, module `COMPLIANCE`). `/app/compliance/gratuity`: an as-of date (today by default), totals (provision, payable, without salary) and a table with joining date, service, counted years, monthly basic, gratuity and a Payable / Under 5 yrs badge. `/app/compliance/bonus`: financial year and rate (8.33 to 20, checked as typed), totals and a table of months counted, bonus wages and bonus. Monthly TDS is now worked out by payroll; the declaration form says so. |
| F23 | Weekly-off policies per branch. | **Done 2026-12-07**: the Holidays page shows whose weekly days off apply (the company's, or a branch policy by name) and, for HR (`holidays.manage`), a Branch policies card listing each policy's days and branches with add, edit and remove. The policy dialog has a name, the days picker (shared with the company weekly-off dialog, `weekly-days-fields.tsx`) and branch checkboxes; `weeklyOffPolicySchema` checks it. The company days can only be changed when looking at the company's own days. |
| F24 | Loss of pay in payroll. | **Done 2026-12-07**: the leave-type dialog has a "Paid leave" checkbox (untick for loss of pay) and the leave types list a Pay column (Paid, or a Loss of pay badge). Payslips carry `paidDays` and `lopDays`: the payroll run's payslip table has a Paid days column (amber with a tooltip when days were lost) and the payslip dialog says e.g. "28.5 days paid · 1.5 days loss of pay" (`payDaysText`). |
| F25 | Leave accrual and carry forward. | **Done 2026-12-07**: the leave-type dialog has Credited (all at the start of the year, or month by month) and Carry forward up to; the leave types list a Credit column (`creditText`, e.g. "Monthly · carries up to 5 days"); HR has a Credit leave now button that runs the accrual and says what it did (`accrualSummary`). Balance cards and the balances table show days carried from last year, and balances not yet saved are marked "by policy". |
| F26 | Off-cycle payroll runs. | **Done 2026-12-07**: the Payroll page has an Off-cycle run button (payroll.manage) opening a dialog: the approved or paid month to correct (`lockedRuns`), a reason, and adjustment rows (employee from that month's payslips, what it is, paid or recovered, amount) with running totals (`offCycleTotals`); `offCycleSchema` refuses a net below zero. Off-cycle runs are badged in the runs list, the run page is titled Off-cycle payroll with its reason and has no Calculate again, and employees' payslips and the payslip dialog say Off-cycle. |
| F27 | Attendance corrections: manager then optional HR. | **Done 2026-12-07**: Attendance → Corrections opens on Waiting for me (`awaitingMe`), with All requests and each status (Waiting for HR added) in the same select; Approve and Reject show only on rows the viewer can decide (`canDecide`), the manager's note shows under Waiting for HR, and the decision dialog says what approving does (`approveEffect`) and toasts the API's message (corrected, or sent to HR). My attendance treats a request waiting for HR as still open (`isOpenCorrection`). Settings shows a switch (`isSwitch`) as a checkbox and On/Off: HR confirms corrections under Attendance. |
| F28 | Shift swap requests. | **Done 2026-12-07**: Shifts has a Swaps tab (`/app/shifts/swaps`, `shifts.view`). Employees ask for a swap in a dialog (day, their shift that day, a colleague on another shift from `swaps/options`, reason; `swapSchema`); the list shows the day, both people with their shifts (`slotText`), reason, status and notes, a status filter and how many wait for the viewer, and only the actions the viewer has (`swapActions`: withdraw, reject, decline, accept, approve), each confirmed in a dialog with an optional note (`swapNoteSchema`). An approval refreshes the roster. |
| F29 | Asset maintenance log. | **Done 2026-12-07**: on an asset's page "Send to repair" and "Back from repair" open dialogs (`SendToRepairModal`: day, issue, repairer, `sendToRepairSchema`; `RepairedModal`: day, cost, repairer, what was done, `repairedSchema`) instead of acting at once; a Repairs card lists each repair with its state (`repairState`: in repair, fixed, written off), dates and how long it took (`repairTook`), repairer, cost and notes, with the total spent. The retire confirmation says an open repair is written off. Assets has a Repair log link to `/app/assets/repairs` (`assets.view`): tiles for how many are in repair and the cost of the listed repairs, a year filter and an "only those in repair now" switch, rows open the asset. |
| F30 | Leave encashment. | **Done 2026-12-07**: the leave type dialog has "Can be encashed" with the days per year and the days to keep (`leaveTypeSchema` refine), and the types table shows them (`encashText`). Leave has an Encashment tab, `/app/leave/encashments` (`leave.apply`): a status filter, a "waiting for you" badge for HR, rows with the state (`encashmentState`: waiting, approved to be paid, paid with the amount, rejected, withdrawn) and the actions the API allows (`encashmentActions`). `AskEncashmentModal` (`encashmentSchema`) lists the leave that can be encashed now with the limit and an estimate of the pay; `EncashmentActionModal` approves or rejects with a note, or withdraws. Balance cards show the encashed days. |
| F31 | Salary arrears. | **Done 2026-12-07**: the propose dialog lets the date go back to `earliestDate` (12 months) and, when it falls before `arrearsBefore` (`reachesPaidMonths`), says the raise for paid months is paid as arrears. The revision dialog lists the arrears per month (paid and revised earnings, owed, paid or with the next payroll: `arrearState`) with the total, and the list's status column adds `arrearsText` (to be paid, paid, or part paid). Payslips show the `ARREAR` line like any earning. |
| F32 | Formula payheads. | **Done 2026-12-07**: `CalculationType` 4 "Formula". The payhead dialog swaps the usual value for a formula input with the names and functions it may use (`payheadSchema`: required when 4, at most 300); the payheads list shows `= formula` (`valueText`). In the structure dialog a formula line's Value cell is a formula input, picked payheads bring their formula, and server errors `Components[i].Formula` land on the line (`componentErrorPath`). With any formula line the example comes from `POST /payroll/structures/preview` (`useStructurePreview`, debounced) instead of `estimatePay`, which leaves formula lines out. Structure cards show each line through `componentValueText`. |
| F33 | PF and ESI wages. | **Done 2026-12-07**: the payhead dialog has "Counts towards PF wages" and "Counts towards ESI wages" for earnings (`payheadSchema` refuses them on a reimbursement), and the payheads list says which (`wageText`). The structure dialog adds PF and ESI columns of checkboxes for earning lines (a dash for deductions); new lines count towards ESI, picked payheads bring their flags, and with formula lines the example adds the PF and ESI wages from the preview. Structure cards and the compliance table ("PF / ESI wages") show them; formula help names `PF_WAGES` and `ESI_WAGES`. |
| F34 | Leave years and the financial year. | **Done 2026-12-07**: Settings shows the "Leave" switch `leave.followsFinancialYear` like other switches (the server refuses it once leave exists). Balance cards, the apply hint, the allocation dialog, the Today page and encashments show `yearName`. The My leave and Balances year pickers default to the current leave year (the server works it out) and name last, this and next year with `leaveYearChoices` (`leaveYearOf`, `leaveYearName`, from `yearStartMonth`). The apply dialog loads the balance of the leave year its start date falls in (`date=`); the client no longer checks crossing a year, and the server's error shows on the To field. |
| F35 | Overtime slabs. | **Done 2026-12-07**: the three new settings appear in the Overtime group of Settings. A setting with `zeroText` accepts 0 below its range: `valueText` shows the text for 0 ("Off", "Same as the overtime pay rate"), `draftProblem` allows it and otherwise says "Enter 0 (off) or a value from 0.5 to 12.", and the row's range reads `rangeText` ("0 (off), or from 0.5 to 12"). The overtime pages no longer say overtime is paid at twice the hourly rate; they refer to the company's overtime rates. |
| F36 | Report builder. | **Done 2026-12-07**: tab "Build your own" (`/app/reports/builder`, `ReportBuilder`) loads `builderOptions` (SWR `keys.reportBuilderOptions`): data set, columns (checkboxes, `toggleColumn`), period (first and last day, defaulting to this month: `startDefinition`), filters (`opsFor` by column type), group and sort (`keepSort`, `outputColumns`), and combine companies when allowed. Run shows the first rows (`cellText`, `rowsText`); Download sends the same `toSend(definition)` and saves the .xlsx (`saveFile`, field errors shown under the fields). Saved reports open, save, rename, share and delete (owner only, with a confirm). |
| F37 | Platform defaults. | **Done 2026-12-07**: the settings row, its rules and texts moved to `@workora/shared` (`components/settings/setting-row.tsx` with optional `labels`, `components/settings/settings-editor.tsx` with `useSettingsEditor` and `SettingGroups`, `lib/settings.ts`, `types/settings.ts`, `SettingMessages`), used by the tenant portal's Settings page and the admin panel's new Settings page (`/settings`, sidebar "Settings", `platformService.settings` / `saveSettings`, SWR `keys.settings`). The admin page names the usual value "Built in" and its reset "Use the built-in value". |
| F38 | Audit retention. | **Done 2026-12-07**: the audit log page (`app/(app)/app/audit/page.tsx`) has a third tab, Archive (`features/audit/components/retention-panel.tsx`, `useAuditRetention`, key `auditRetention`). It shows the keep period (a select of `keepChoices`: whole years, 18 months and the current value; disabled with `OwnerOnly` unless `canManage`), the day archiving starts from, the oldest entry and the months due, with Save and Archive now (confirmed; disabled while the select is unsaved). The archives table lists month, entries, sign-ins, size, a short SHA-256 (full in the title) and when, with a zip download. `auditService` gains `retention`, `saveRetention`, `runArchive` and `downloadArchive`; the Excel export and the zip share `saveFile`. |
| F39 | Reminders. | **Done 2026-12-07**: the reminders are notifications, shown by the bell and the Notifications page as before. The company Settings page shows the two new switches (group Notifications) without changes, as groups come from the API. The Documents page reads `?expiry=1` or `2` (`expiryFromQuery`, inside `Suspense` for `useSearchParams`) so HR's summary opens on the expiring documents. |
| F40 | Field visit signatures and photos. | **Done 2026-12-08**: the check-out modal has a signature pad (`SignaturePad`, a canvas drawn with pointer events, no package; it hands back a PNG after each stroke, Clear empties it), the signer's name and a photo picker (`photosProblem`: at most 5, JPG/PNG/WEBP, 5 MB). The signature and photos are sent before the check-out, each once, so trying again after an error does not send them twice. `VisitFiles` under each visit shows the signature with who signed and the photo thumbnails, fetched with the sign-in as blob URLs (`fieldService.fileUrl`) that open full size in a new tab; on My field visits it also adds and removes photos while `canChangeFiles` (open, or checked out on the same India day). |
| F41 | Email settings, wording and log. | **Done 2026-12-08**: `/app/settings/email` (module Notifications, `settings.manage`), linked from the Settings page header, with three tabs. Sender: sender name and reply-to with the company defaults as placeholders, Save and Discard, "Send me a test email" (then the Sent tab), and how mail is delivered. Wording: a card per editable email with subject, plain text, placeholder chips that insert at the cursor, a check for unknown placeholders and a missing `{{link}}` before saving, a preview modal (the server's HTML in an `iframe` with an empty `sandbox`) and going back to Workora's wording. Sent emails: status filter, search, pagination, status with next try or sent time, last error and "Send again" for failed ones. `features/emails` (types, messages, format with tests, `emailsService`, `useEmailSettings`, `useEmailTemplates`, `useEmails`; SWR keys `eml-*`). The new "Email notifications" switch appears in the Notifications group of the Settings page with no change there. |
| F42 | Organization chart. | **Done 2026-12-08**: `/app/org-chart` (module Employee, `employees.view`; sidebar People, after Employees) with two tabs. Reporting lines: a tree of person cards (initials, name linking to the employee, code, designation, department, branch, reports and team size), biggest teams first, people in no reporting line in a separate collapsible list, open/close per node and for all, and a search (name, code, designation, department) that marks matches and opens the way to them. Departments: the department tree with code, head and headcount (own and below). `?focus=<employeeId>` opens the chart at that person and scrolls to them; the employee page has a Show in org chart button. An organization admin with several companies gets an All companies switch that groups both trees by company (names are not links then). `features/org-chart` (types, messages, `tree.ts` helpers with tests, `orgChartService`, `useOrgChart`, `TreeView` with `useOpenNodes`, `PeopleTree`, `DepartmentTree`); SWR key `org-chart`. |
| F43 | Consolidated payroll across companies. | **Done 2026-12-08**: `/app/payroll/consolidated` (module Payroll, `payroll.view`), an All companies tab on the payroll pages. From and To month inputs (empty means April to this month; choosing one keeps the other as shown; a backwards range or more than 24 months is explained and not asked for) and a This financial year button. A notice when runs are not approved yet; tiles for payroll cost, gross pay (payslips), employer PF and ESI, and net pay; a month by company table of cost with totals (a figure's title gives gross, deductions, net and payslips; `*` marks an off-cycle run) and a per-company table over the period. Files: `features/payroll-consolidated` (types, messages, `range.ts` with tests, service, `useConsolidatedPayroll`); SWR key `payrollConsolidated` starts with `payroll-`, so payroll changes refresh it. |
| F44 | Payroll approval chain. | **Done 2026-12-08**: `/app/payroll/approvals` (module Payroll, `payroll.view`; tab Approval levels for payroll staff, approvers and settings managers) lists up to five levels with a name and a role (only roles that may approve payroll), with move up, move down, remove and add; editing and Save only with `settings.manage`, checked before saving (`levels.ts` with tests). The run page loads `GET runs/{id}/approvals`: an Approval card with each level (Signed with who and when, Waiting, Later), the history with send-back reasons, and Send back (reason) for anyone who signs a level. The Approve button reads Approve as <level>, is disabled with the reason shown when it is not the user's turn, and its confirmation says which level waits next. Files: `features/payroll-approvals`; SWR keys `payrollApprovalLevels` and `payrollRunApprovals` start with `payroll-`, so payroll actions refresh them. |
| F45 | Payslip ZIP. | **Done 2026-12-08**: the run page shows Payslips (ZIP) next to Bank file for an approved or paid run with payslips, with `payroll.export`. It downloads `GET runs/{id}/payslips/zip` as a blob and saves it under the server's file name (`payrollService.payslipsZip`); a JSON answer is shown as the reason. Each page in the ZIP prints on A4 or saves as PDF from the browser. |
| F46 | Sign-in alerts and record history. | **Done 2026-12-08**: a locked user's Account card shows Unlock (`users.deactivate`, `PATCH /users/{id}/unlock`). `RecordHistory` (`features/audit/components/record-history.tsx`, shown only with `audit.view`) adds a History card to the user and employee pages: the latest ten entries of `GET /audit-logs/history/{entity}/{id}`, each opening the entry modal, and Open in the audit log. The audit page reads `?tab=signins` (where lock alerts lead) and `?entity=&id=` (a record's history) from its address (`tabFromQuery`, `historyHref`, with tests). |
| F47 | PDF payslips. | **Done 2026-12-08**: the payslip modal takes an optional `onDownloadPdf` and then shows Download PDF beside Print, with its own busy state and a toast for success or the server's reason. The run page passes it for approved and paid runs (`payrollService.payslipPdf(runId, employeeId)`), My payslips always (`payrollService.myPayslipPdf(payslipId)`); both save the blob under the server's file name. |
| F48 | Tax-declaration proofs. | **Done 2026-12-08**: My tax shows a Proofs card under an old-regime declaration (`MyProofsCard`, `features/compliance/components/tax-proofs.tsx`): the per-section table (declared, verified, to check, used for tax), each proof with its state, Finance's reason when rejected and a link that opens the file in a new tab, Remove for unchecked ones, and an upload form (section among those declared, amount, what it is, file checked by `proofProblem`) while checking is open. The review modal on Compliance → Declarations is wider and shows `ProofChecks`: open, Verify, Reject with a reason, Close checking (only once the declaration is verified and nothing waits) and Reopen; it follows each answer without reopening. The list has a Proofs column ("n to check", Closed or the count). |
| F49 | Travel allowance. | **Done 2026-12-08**: `features/field/components/travel-allowance.tsx`. The Field team page has a third tab, Travel allowance (`TravelReport`): a month picker (last month by default), the rate, each person's visits, km, allowance and claim state (`ExpenseStatusBadge`), totals and Download Excel (`fieldService.travelExport`, saved under the server's file name); a notice when no rate is set. My field visits shows `MyTravelCard` under location sharing: the month's allowance, visits and km at the rate, Claim allowance when it can be claimed, otherwise the server's reason, the claim's state with a link to My expenses, and the reason of a rejected claim. Keys `fld-travel` and `fld-travel-me` refresh with the other field views; `splitMonth` and `monthBefore` in `features/field/format.ts` have tests. The rate is set on the Settings page, which lists the new Field work group from the server. |
| F50 | Platform broadcasts (admin panel). | **Done 2026-12-08**: Broadcasts in the admin sidebar (`/broadcasts`, `features/broadcasts`). New notice: title with a counter, kind, message (1000), All organizations or Chosen organizations with `OrganizationPicker` (search through the organizations list, tick, chosen ones shown as removable chips), Also send by email. The audience line (`useBroadcastAudience`, `POST /superadmin/broadcasts/audience`) says how many admins in how many organizations and by email, and warns when chosen organizations have no TenantAdmin; Send notice checks the fields (`noticeProblems`) and asks to confirm with that line. The Sent table: time, kind badge, title and message, organizations (`organizationsText`: "All (n)" or a few names and "n more"), admins, emails, sender, paged. `format.ts` has tests. The web app's email log names kinds 6 and 7. |
| F51 | Live field map. | **Done 2026-12-08**, no new package: `features/field/map.ts` (Web Mercator `project`, `fitView`, `toScreen`, `tilesFor`, `zoomBy`, `panBy`, `tileUrl`, with tests) and `TileMap` (`components/tile-map.tsx`): 256-pixel tiles as `<img>` from `NEXT_PUBLIC_MAP_TILE_URL`, an SVG route line, markers as buttons when they open something, drag to pan, zoom in/out and fit buttons, attribution, fitted again when what it shows or its width changes. `TeamMap` is the Field team page's Map tab (board data of the chosen date: initials, green online / grey offline, label with last seen and client; a marker opens `DayModal`). `RouteMap` replaces `RouteSketch` in `DayModal` and My field visits (check-in dots, check-out rings, last place) and falls back to the sketch when maps are off. The CSP already allows `https:` images. |

The order follows the backend tenancy phases: F3 needs backend P3 (`/auth/switch-company`, the new `/auth/me` contract); module gating screens need P4.

---

## 18. Rules for AI Coding Agents

When editing anything in `frontend/` (`workora-web`, `workora-admin`, `packages/shared`):

1. Use the folder structure in §3; one feature = one folder in the app's `src/features/`. Code both apps need goes in `packages/shared` with relative imports.
2. All HTTP through `@workora/shared/lib/axios` via a service. No `fetch`, no new axios instances.
3. Never send `tenantId`; tenant headers only through the `support` request option, and only in the admin panel.
4. Use `uuid` in routes and requests; never show GUIDs or internal ids in text.
5. Identity, roles, permissions, modules and company only from `useSessionStore` (`/auth/me`).
6. Wrap new pages in the right layout guards; wrap action buttons in `<Can>`.
7. Every form: react-hook-form + a zod schema in the feature's `schemas/`.
7a. No inline user-facing text: toasts, form errors and zod messages come from the feature's `messages.ts` (`<Feature>Messages`, PascalCase keys, `as const`; a message with values is an arrow function). Text both apps use lives in `packages/shared/constants/messages.ts`; the admin app uses `PlatformMessages`.
8. Every list: server pagination (`pageSize` ≤ 100) and an SWR key that includes the active company uuid.
9. Tailwind + `components/ui` primitives only; no new UI library.
10. Add a test for any new access rule or error mapping.

---

## 19. Checklists

### Pull request

- [ ] Page has a layout guard (module + permission) and a sidebar entry with the same rules.
- [ ] No `tenantId` anywhere; `companyUuid` only from `me.companies`.
- [ ] SWR keys include the active company uuid; mutations revalidate the right keys.
- [ ] Loading (skeleton), empty, error and not-found states exist.
- [ ] Forms show server `errors[]` on fields; submit disabled while pending.
- [ ] Sensitive data masked; nothing sensitive logged.
- [ ] Works at 375 px width and in dark mode.
- [ ] `npm run lint`, `typecheck` and `test` pass.

### New module

- [ ] `src/features/<module>/{components,hooks,services,schemas,types.ts}` created.
- [ ] Module code added to `src/constants/modules.ts` and to the navigation config.
- [ ] Routes under `src/app/(app)/app/<module>/` with `layout.tsx` guards.
- [ ] Playwright test for the main flow and for the not-licensed redirect.
