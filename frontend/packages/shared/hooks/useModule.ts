import { useSessionStore } from '../store/session.store';

/** True when the active tenant licenses the module (plan modules plus overrides, from /auth/me). */
export function useHasModule(code: string | undefined): boolean {
  const modules = useSessionStore((s) => s.me?.modules);
  if (!code) return true;
  return !!modules?.includes(code);
}
