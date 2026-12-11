import type { ReactNode } from 'react';

/** Centered card used by the sign-in and password pages of both apps. */
export function AuthFrame({ product, children }: { product: string; children: ReactNode }) {
  return (
    <div className="flex min-h-screen items-center justify-center px-4 py-12">
      <div className="w-full max-w-sm">
        <div className="mb-8 flex justify-center">
          <span className="rounded-full border border-slate-900/70 px-5 py-1.5 text-2xl font-normal tracking-tight text-slate-900 dark:border-slate-200/70 dark:text-slate-50">{product}</span>
        </div>
        <div className="glass-thick rounded-3xl p-7">{children}</div>
      </div>
    </div>
  );
}
