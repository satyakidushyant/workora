import type { ReactNode } from 'react';
import { Logo } from '../brand/logo';

/** Centered card used by the sign-in and password pages of both apps. */
export function AuthFrame({ product, children }: { product: string; children: ReactNode }) {
  return (
    <div className="flex min-h-screen items-center justify-center px-4 py-12">
      <div className="w-full max-w-sm">
        <div className="mb-8 flex justify-center">
          <Logo size="lg" suffix={product.startsWith('Workora ') ? product.slice('Workora '.length) : undefined} />
        </div>
        <div className="glass-thick rounded-3xl p-7">{children}</div>
      </div>
    </div>
  );
}
