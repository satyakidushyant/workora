import { useSessionStore } from '../store/session.store';

/** UI-only checks. Hiding a button is never security: the API enforces every rule. */
export function useHasPermission(...codes: string[]): boolean {
  const permissions = useSessionStore((s) => s.me?.permissions);
  if (!permissions) return false;
  return codes.every((c) => permissions.includes(c));
}

export function useHasAnyPermission(...codes: string[]): boolean {
  const permissions = useSessionStore((s) => s.me?.permissions);
  if (!permissions) return false;
  return codes.some((c) => permissions.includes(c));
}

export function useHasRole(...roles: string[]): boolean {
  const userRoles = useSessionStore((s) => s.me?.roles);
  return !!userRoles && roles.some((r) => userRoles.includes(r));
}
