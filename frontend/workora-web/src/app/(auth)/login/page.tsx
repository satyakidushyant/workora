import { Suspense } from 'react';
import { LoginForm } from '@workora/shared/components/auth/login-form';

export const metadata = { title: 'Sign in' };

export default function LoginPage() {
  return (
    <Suspense>
      <LoginForm home="/app/dashboard" subtitle="Use your work email." />
    </Suspense>
  );
}
