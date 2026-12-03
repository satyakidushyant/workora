import { Suspense } from 'react';
import { ResetPasswordForm } from '../reset-password/reset-form';

export const metadata = { title: 'Set your password' };

/** Invitation links use the same token flow as password reset. */
export default function SetPasswordPage() {
  return (
    <Suspense>
      <ResetPasswordForm title="Set your password" />
    </Suspense>
  );
}
