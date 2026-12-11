/** Where the gate screen opens: the display key goes in the fragment, which browsers never send to a server. */
export const displayLink = (origin: string, displayKey: string) => `${origin}/qr-display#k=${encodeURIComponent(displayKey)}`;

/** What the QR holds: the scan page with the current code. */
export const scanUrl = (origin: string, code: string) => `${origin}/app/qr?c=${encodeURIComponent(code)}`;

/** The display key in a URL fragment such as "#k=wkq_...", or null. */
export function keyFromHash(hash: string): string | null {
  const k = new URLSearchParams(hash.replace(/^#/, '')).get('k');
  return k && /^wkq_[a-z0-9]+_[A-Za-z0-9_-]+$/.test(k) ? k : null;
}

/** Whole seconds until the code expires, never below zero. */
export const secondsLeft = (expiresAt: string, now: number) => Math.max(0, Math.ceil((Date.parse(expiresAt) - now) / 1000));
