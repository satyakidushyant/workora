/**
 * Bridges non-React code (axios interceptors) to the Next.js router and the SWR cache.
 * Providers register the real implementations on mount.
 */
type Navigate = (path: string) => void;

let navigateImpl: Navigate = (path) => {
  if (typeof window !== 'undefined') window.location.assign(path);
};
let clearCacheImpl: () => void = () => {};

export function registerNavigator(fn: Navigate) {
  navigateImpl = fn;
}

export function registerCacheClearer(fn: () => void) {
  clearCacheImpl = fn;
}

export function navigate(path: string) {
  navigateImpl(path);
}

/** Drops every cached SWR entry without revalidating (company switch, support mode, sign-out). */
export function clearDataCache() {
  clearCacheImpl();
}
