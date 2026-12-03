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
| **Status** | Approved target architecture — app in progress (F1–F3) |
| **Applies to** | `frontend/workora-web` (Next.js app). The Angular 19 app (`frontend/workora-ui`) has been removed. |
| **Related** | `backend/docs/MultiTenancy_Architecture.md` (tenancy authority), `backend/docs/Workora_Full_Frontend_Backend_Logic.md` (flows), `backend/docs/TechnicalDocument.md` (API catalog) |
| **Reference implementation** | JaXmart frontend (`jaxmart_monorepo/frontend`) — same stack and conventions |

### Revision History

| Version | Date | Description |
|---|---|---|
| 1.0 | 2026-08 | Angular Clean Architecture guide (NgRx, Angular Material). |
| 2.0 | 2026-12-03 | **Rewritten for React.** Next.js 15 App Router + React 19, same stack as JaXmart. Added multi-tenancy: session snapshot from `/auth/me`, company switcher, platform support mode, module licensing, tenant error handling. |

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

```text
frontend/workora-web/
├── public/
├── src/
│   ├── app/                              # Next.js App Router
│   │   ├── (auth)/                       # no session required
│   │   │   ├── login/page.tsx
│   │   │   ├── forgot-password/page.tsx
│   │   │   ├── reset-password/page.tsx
│   │   │   └── set-password/page.tsx     # invite link for new TenantAdmin / users
│   │   ├── (platform)/platform/          # platform users only (SuperAdmin, Support, Billing)
│   │   │   ├── layout.tsx                # <PlatformOnly> + platform sidebar
│   │   │   ├── dashboard/
│   │   │   ├── organizations/            # tenants: list, create (provisioning), detail, subscription, modules
│   │   │   ├── plans/
│   │   │   ├── audit/
│   │   │   └── settings/
│   │   ├── (app)/app/                    # tenant users (and platform users in support mode)
│   │   │   ├── layout.tsx                # <RequireTenantSession> + topbar (company switcher) + sidebar
│   │   │   ├── dashboard/
│   │   │   ├── organization/             # TenantAdmin: org profile, companies, billing status, support-access log
│   │   │   ├── company/                  # active company profile, branches, departments, designations
│   │   │   ├── employees/
│   │   │   ├── attendance/
│   │   │   ├── shifts/
│   │   │   ├── leave/
│   │   │   ├── payroll/
│   │   │   ├── compliance/
│   │   │   ├── loans/ expenses/ overtime/ assets/ tasks/ performance/ helpdesk/
│   │   │   ├── recruitment/ onboarding/ training/ documents/ policies/ reports/
│   │   │   ├── users/ roles/             # users, company access, custom roles
│   │   │   ├── my/                       # Employee Self-Service (attendance, leave, payslips, expenses…)
│   │   │   ├── billing-status/           # shown for PastDue / Expired / Suspended
│   │   │   └── not-licensed/             # "not in your plan" page
│   │   ├── api/session/                  # Route Handlers (BFF) for session cookies
│   │   │   ├── login/route.ts
│   │   │   ├── refresh/route.ts
│   │   │   ├── switch-company/route.ts
│   │   │   └── logout/route.ts
│   │   ├── layout.tsx                    # root: <Providers> (SWR, toasts, theme)
│   │   ├── not-found.tsx
│   │   └── error.tsx
│   ├── middleware.ts                     # edge redirect for missing session / wrong area
│   ├── components/
│   │   ├── ui/                           # Button, Input, Select, Modal, Table, Badge, Card, Skeleton, Toast
│   │   ├── layout/                       # AppShell, Sidebar, Topbar, CompanySwitcher, SupportModeBanner, SubscriptionBanner
│   │   ├── access/                       # Can, HasRole, HasModule, PlatformOnly, Require* guards
│   │   └── providers/                    # Providers.tsx (SWRConfig, ThemeProvider, Toaster)
│   ├── features/
│   │   ├── auth/                         # LoginForm, useLogin, session bootstrap
│   │   ├── platform-organizations/
│   │   ├── platform-plans/
│   │   ├── organization/                 # tenant profile, companies, support-access log
│   │   ├── employees/
│   │   │   ├── components/               # EmployeeTable, EmployeeForm, EmployeeCard
│   │   │   ├── hooks/                    # useEmployees, useEmployee, useCreateEmployee
│   │   │   ├── services/employees.service.ts
│   │   │   ├── schemas/employee.schema.ts
│   │   │   └── types.ts
│   │   └── attendance/ leave/ payroll/ … # same shape per module
│   ├── services/                         # cross-feature services (auth.service.ts, me.service.ts)
│   ├── lib/
│   │   ├── axios.ts                      # the only axios instance + interceptors
│   │   ├── api-error.ts                  # ApiResponse/ApiError types, error-code helpers
│   │   ├── swr-keys.ts                   # key builders (include company uuid)
│   │   ├── idempotency.ts
│   │   └── utils.ts                      # cn(), formatters
│   ├── store/
│   │   ├── session.store.ts              # useSessionStore (/auth/me snapshot + access token)
│   │   ├── support-mode.store.ts         # useSupportModeStore (platform users)
│   │   └── ui.store.ts                   # sidebar, theme
│   ├── hooks/                            # useDebounce, usePermission, useModule, usePagination
│   ├── constants/                        # module codes, permission codes, error codes, navigation
│   ├── types/                            # ApiResponse<T>, PagedResult<T>, Me, shared DTOs
│   └── validations/                      # shared zod schemas (PAN, IFSC, phone, email)
├── tailwind.config.ts
├── next.config.ts
├── tsconfig.json
├── .env.example
└── Dockerfile
```

Naming:

| Item | Convention | Example |
|---|---|---|
| Component file | PascalCase `.tsx` | `EmployeeTable.tsx` |
| Hook | `useXxx.ts` | `useEmployees.ts` |
| Service | `<area>.service.ts` | `leave.service.ts` |
| Zod schema | `<area>.schema.ts` | `employee.schema.ts` |
| Store | `<area>.store.ts` | `session.store.ts` |
| Route folder | kebab-case | `billing-status/` |

---

## 4. Routing & Route Groups

| Area | URL prefix | Who | Layout guard |
|---|---|---|---|
| Auth | `/login`, `/forgot-password`, `/reset-password`, `/set-password` | anyone | none (redirects home if already signed in) |
| Platform console | `/platform/*` | platform users (`utype = platform`) | `<PlatformOnly>` |
| Tenant app | `/app/*` | tenant users; platform users only in support mode | `<RequireTenantSession>` |
| Self-service | `/app/my/*` | any tenant user linked to an employee | `<RequireEmployee>` |

### 4.1 `middleware.ts`

Runs at the edge before every non-static request. It only checks the **presence and area** of the session; it does no permission checks.

```ts
// src/middleware.ts
import { NextResponse, type NextRequest } from 'next/server';

const AUTH_PAGES = ['/login', '/forgot-password', '/reset-password', '/set-password'];

export function middleware(req: NextRequest) {
  const session = req.cookies.get('wk_session')?.value;   // httpOnly, set by /api/session/*
  const area = req.cookies.get('wk_area')?.value;         // "platform" | "tenant"
  const { pathname, search } = req.nextUrl;
  const isAuthPage = AUTH_PAGES.some(p => pathname.startsWith(p));

  if (!session && !isAuthPage) {
    return NextResponse.redirect(new URL(`/login?redirect=${encodeURIComponent(pathname + search)}`, req.url));
  }
  if (session && pathname.startsWith('/platform') && area !== 'platform') {
    return NextResponse.redirect(new URL('/app/dashboard', req.url));
  }
  return NextResponse.next();
}

export const config = { matcher: ['/((?!_next|favicon.ico|images|api/session).*)'] };
```

Platform users may open `/app/*` only while support mode is active; `<RequireTenantSession>` checks that on the client.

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
| Refresh token (rotating) | **httpOnly, Secure, SameSite=Strict cookie** `wk_session`, set by the Next.js route handlers in `app/api/session/*` | JavaScript can never read it. |
| Area hint | cookie `wk_area` (`platform`/`tenant`, not httpOnly) | Lets `middleware.ts` route without decoding tokens. |

The route handlers proxy to the backend:

| Route handler | Backend call | Cookie effect |
|---|---|---|
| `POST /api/session/login` | `POST /api/v1/auth/login` | sets `wk_session`, `wk_area`; returns access token + `/auth/me` payload |
| `POST /api/session/refresh` | `POST /api/v1/auth/refresh` | rotates `wk_session`; returns new access token |
| `POST /api/session/switch-company` | `POST /api/v1/auth/switch-company` | rotates `wk_session`; returns new access token |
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
| `X-Tenant-Id` is for platform users only | The axios interceptor adds it only when `useSupportModeStore.active`. |

### 6.1 Topbar

Shows organization name, active company name + code, role badge (Super Admin / Tenant Admin / HR Admin / Finance Manager / Manager / Employee), notifications and user menu. In support mode a **red banner** shows "Viewing as <Organization> — read-only" (or "write enabled") with an **Exit** button.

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

### 6.3 Platform support mode

Platform users with `superadmin.tenant.support` open an organization from `/platform/organizations/[uuid]` and choose **"View as organization"**:

1. Enter a reason (required when write mode is chosen).
2. `useSupportModeStore.enter({ tenantUuid, tenantName, companyUuid?, write, reason })`.
3. The app navigates to `/app/dashboard`; the interceptor adds `X-Tenant-Id`, optional `X-Company-Id`, and `X-Support-Reason` on non-GET requests.
4. `GET /auth/me` is re-fetched so the shell shows the tenant's modules and companies.
5. **Exit** clears the store and the SWR cache and returns to `/platform/organizations`.

Support-mode state lives in `sessionStorage` only (gone when the tab closes), never `localStorage`.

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

### 8.2 The axios instance (`src/lib/axios.ts`)

Request interceptor:

1. `Authorization: Bearer <accessToken>` from `useSessionStore`.
2. If `useSupportModeStore.active`: `X-Tenant-Id`, optional `X-Company-Id`, and `X-Support-Reason` on non-GET requests.
3. `Idempotency-Key` when the caller passes `{ idempotent: true }` (payroll run, bulk import, loan disbursal).
4. Never adds tenant headers for tenant users.

Response interceptor:

| Status / code | Action |
|---|---|
| `401` (no tenant code) | One refresh via `/api/session/refresh` (a single in-flight promise shared by concurrent requests), then replay; on failure `clear()` and go to `/login?session_expired=true`. |
| `401 TENANT_CANCELLED`, `TENANT_NOT_FOUND` | Sign out with message. |
| `402 SUBSCRIPTION_EXPIRED` | Set subscription banner state; reject. |
| `403 TENANT_SUSPENDED` | See §6.4. |
| `403 MODULE_NOT_LICENSED` | `router.push('/app/not-licensed')`. |
| `403 SUPPORT_MODE_READ_ONLY` | Toast "Support mode is read-only". |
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
| Support mode | `useSupportModeStore` (Zustand + `sessionStorage`) |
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

Backend CORS (`Cors:AllowedOrigins`) must list the web origin (`http://localhost:3000` in development).

### 16.2 Docker

Multi-stage: `node:20-alpine` → `npm ci` → `next build` (`output: 'standalone'`) → run `node server.js` as a non-root user on port 3000. One image for all environments; route handlers read configuration from environment variables at runtime.

### 16.3 Scripts

| Script | Purpose |
|---|---|
| `npm run dev` | `next dev -p 3000` |
| `npm run build` | `next build` |
| `npm run start` | `next start -p 3000` |
| `npm run lint` | ESLint (`next/core-web-vitals` + TypeScript) |
| `npm run typecheck` | `tsc --noEmit` |
| `npm test` | Vitest |
| `npm run e2e` | Playwright |

---

## 17. Migration from Angular

| Step | Work | Done when |
|---|---|---|
| F0 | This document. | Merged. |
| F1 | Create `frontend/workora-web` (Next.js 15, Tailwind, lint, Docker), app shell, `/api/session/*`, `middleware.ts`, session store, axios instance, access components. | **Done 2026-12-03** (Docker file still to add). The switched company is kept in the httpOnly `wk_company` cookie and sent on every refresh. |
| F2 | Platform console (organizations, plans, metrics, support mode). | **Done 2026-12-03**: metrics, organizations (list, create, detail, subscription, module overrides, suspend/reactivate/cancel), plans (read-only), support-mode entry. Plan editing still to do. |
| F3 | Organization & company setup, users, roles, company switcher. | **Done 2026-12-03**: organization page, add company, company switcher, users (list, create, profile, activate/deactivate, set password), user roles and company access, roles (list, create, rename, clone, delete, permission matrix). |
| F4 | Employees, attendance, shifts, leave, ESS. | **Started**: employee list, create and detail. |
| F5 | Payroll, compliance, loans, expenses, overtime. | Payroll cycle ported. |
| F6 | Remaining modules (assets, tasks, performance, helpdesk, recruitment, onboarding, training, documents, policies, reports, AI assistant). | Feature parity. |
| F7 | Remove `frontend/workora-ui` (Angular). | Done 2026-12-03, ahead of feature parity: Angular screens are rebuilt from the docs, not ported. |

The order follows the backend tenancy phases: F3 needs backend P3 (`/auth/switch-company`, the new `/auth/me` contract); module gating screens need P4.

---

## 18. Rules for AI Coding Agents

When editing anything in `frontend/workora-web`:

1. Use the folder structure in §3; one feature = one folder in `src/features/`.
2. All HTTP through `src/lib/axios.ts` via a service. No `fetch`, no new axios instances.
3. Never send `tenantId`; never add `X-Tenant-Id` / `X-Company-Id` outside the support-mode path in the interceptor.
4. Use `uuid` in routes and requests; never show GUIDs or internal ids in text.
5. Identity, roles, permissions, modules and company only from `useSessionStore` (`/auth/me`).
6. Wrap new pages in the right layout guards; wrap action buttons in `<Can>`.
7. Every form: react-hook-form + a zod schema in the feature's `schemas/`.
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
