import { Suspense } from 'react';
import { ResetPasswordForm } from '@workora/shared/components/auth/reset-password-form';

export const metadata = { title: 'Set your password' };

/** Invitation links use the same token flow as password reset. */
export default function SetPasswordPage() {
  return (
    <Suspense>
      <ResetPasswordForm title="Set your password" />
    </Suspense>
  );
}
