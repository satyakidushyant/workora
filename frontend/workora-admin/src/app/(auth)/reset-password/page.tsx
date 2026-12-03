import { Suspense } from 'react';
import { ResetPasswordForm } from '@workora/shared/components/auth/reset-password-form';

export const metadata = { title: 'Set a new password' };

export default function ResetPasswordPage() {
  return (
    <Suspense>
      <ResetPasswordForm />
    </Suspense>
  );
}
