'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import Link from 'next/link';
import { useSearchParams } from 'next/navigation';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { z } from 'zod';
import { Button } from '@/components/ui/button';
import { Alert } from '@/components/ui/feedback';
import { Field, Input } from '@/components/ui/input';
import { ApiError } from '@/lib/api-error';
import { authService } from '@/services/auth.service';

const schema = z
  .object({
    newPassword: z.string().min(8, 'At least 8 characters').regex(/[A-Z]/, 'Add an upper-case letter').regex(/[a-z]/, 'Add a lower-case letter').regex(/\d/, 'Add a digit'),
    confirmPassword: z.string(),
  })
  .refine((v) => v.newPassword === v.confirmPassword, { path: ['confirmPassword'], message: 'Passwords do not match' });
type Values = z.infer<typeof schema>;

export function ResetPasswordForm({ title = 'Set a new password' }: { title?: string }) {
  const params = useSearchParams();
  const email = params.get('email') ?? '';
  const token = params.get('token') ?? '';
  const [done, setDone] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const { register, handleSubmit, formState: { errors, isSubmitting } } = useForm<Values>({ resolver: zodResolver(schema) });

  const onSubmit = async ({ newPassword }: Values) => {
    setError(null);
    try {
      await authService.resetPassword({ email, token, newPassword });
      setDone(true);
    } catch (e) {
      setError(ApiError.from(e).message);
    }
  };

  if (!email || !token) {
    return <Alert tone="danger" title="This link is incomplete">Open the link from your email again, or request a new one.</Alert>;
  }

  return (
    <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
      <h1 className="text-lg font-semibold">{title}</h1>
      {done ? (
        <Alert tone="info" title="Password updated">
          <Link href="/login" className="font-medium underline">Sign in</Link> with your new password.
        </Alert>
      ) : (
        <>
          {error && <Alert tone="danger" title={error} />}
          <Field label="New password" htmlFor="newPassword" error={errors.newPassword?.message}>
            <Input id="newPassword" type="password" autoComplete="new-password" aria-invalid={!!errors.newPassword} {...register('newPassword')} />
          </Field>
          <Field label="Confirm password" htmlFor="confirmPassword" error={errors.confirmPassword?.message}>
            <Input id="confirmPassword" type="password" autoComplete="new-password" aria-invalid={!!errors.confirmPassword} {...register('confirmPassword')} />
          </Field>
          <Button type="submit" className="w-full" loading={isSubmitting}>Save password</Button>
        </>
      )}
    </form>
  );
}
