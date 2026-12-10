/** How each built-in role is named and coloured in the top bar, most senior first (FR-AC.10). */
const ROLES: { name: string; label: string; className: string }[] = [
  { name: 'SuperAdmin', label: 'Super admin', className: 'bg-red-50 text-red-700 ring-red-200 dark:bg-red-950 dark:text-red-300 dark:ring-red-900' },
  { name: 'PlatformSupport', label: 'Support', className: 'bg-sky-50 text-sky-700 ring-sky-200 dark:bg-sky-950 dark:text-sky-300 dark:ring-sky-900' },
  { name: 'PlatformBilling', label: 'Billing', className: 'bg-emerald-50 text-emerald-700 ring-emerald-200 dark:bg-emerald-950 dark:text-emerald-300 dark:ring-emerald-900' },
  { name: 'TenantAdmin', label: 'Owner', className: 'bg-violet-50 text-violet-700 ring-violet-200 dark:bg-violet-950 dark:text-violet-300 dark:ring-violet-900' },
  { name: 'HRAdmin', label: 'HR admin', className: 'bg-blue-50 text-blue-700 ring-blue-200 dark:bg-blue-950 dark:text-blue-300 dark:ring-blue-900' },
  { name: 'CompanyAdmin', label: 'Company admin', className: 'bg-indigo-50 text-indigo-700 ring-indigo-200 dark:bg-indigo-950 dark:text-indigo-300 dark:ring-indigo-900' },
  { name: 'FinanceManager', label: 'Finance', className: 'bg-emerald-50 text-emerald-700 ring-emerald-200 dark:bg-emerald-950 dark:text-emerald-300 dark:ring-emerald-900' },
  { name: 'Manager', label: 'Manager', className: 'bg-amber-50 text-amber-800 ring-amber-200 dark:bg-amber-950 dark:text-amber-300 dark:ring-amber-900' },
  { name: 'Employee', label: 'Employee', className: 'bg-slate-100 text-slate-700 ring-slate-200 dark:bg-slate-800 dark:text-slate-300 dark:ring-slate-700' },
];

/** Colour of a role the organization made itself. */
const CUSTOM = 'bg-teal-50 text-teal-700 ring-teal-200 dark:bg-teal-950 dark:text-teal-300 dark:ring-teal-900';

/** "Owner" for TenantAdmin, "HR admin" for HRAdmin; a custom role keeps its own name. */
export function roleLabel(name: string): string {
  return ROLES.find((r) => r.name === name)?.label ?? name;
}

/** The role the badge shows (the most senior built-in one, else the first custom one), its colour, and the others by label. */
export function primaryRole(roles: readonly string[]): { label: string; className: string; others: string[] } | null {
  const builtIn = ROLES.find((r) => roles.includes(r.name));
  const main = builtIn?.name ?? roles[0];
  if (main === undefined) return null;
  return {
    label: roleLabel(main),
    className: builtIn ? builtIn.className : CUSTOM,
    others: roles.filter((r) => r !== main).map(roleLabel),
  };
}
