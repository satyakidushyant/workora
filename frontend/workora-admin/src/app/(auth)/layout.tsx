import type { ReactNode } from 'react';
import { AuthFrame } from '@workora/shared/components/auth/auth-frame';

export default function AuthLayout({ children }: { children: ReactNode }) {
  return <AuthFrame product="Workora Admin">{children}</AuthFrame>;
}
