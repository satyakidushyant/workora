'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import Link from 'next/link';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '../ui/button';
import { Alert } from '../ui/feedback';
import { Field, Input } from '../ui/input';
import { authService } from '../../services/auth.service';
import { forgotPasswordSchema, type ForgotPasswordValues } from '../../validations/auth';

export function ForgotPasswordForm() {
  const [sent, setSent] = useState(false);
  const { register, handleSubmit, formState: { errors, isSubmitting } } = useForm<ForgotPasswordValues>({ resolver: zodResolver(forgotPasswordSchema) });

  const onSubmit = async ({ email }: { email: string }) => {
    // Same answer whether or not the account exists.
    await authService.forgotPassword(email).catch(() => undefined);
    setSent(true);
  };

  return (
    <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
      <div>
        <h1 className="text-lg font-semibold">Reset your password</h1>
        <p className="text-sm text-slate-500">We&apos;ll email you a link to set a new one.</p>
      </div>
      {sent ? (
        <Alert tone="info" title="Check your email">If an account exists for that address, a reset link is on its way.</Alert>
      ) : (
        <>
          <Field label="Email" htmlFor="email" error={errors.email?.message}>
            <Input id="email" type="email" autoComplete="email" aria-invalid={!!errors.email} {...register('email')} />
          </Field>
          <Button type="submit" className="w-full" loading={isSubmitting}>Send reset link</Button>
        </>
      )}
      <p className="text-center text-sm"><Link href="/login" className="text-brand-600 hover:underline">Back to sign in</Link></p>
    </form>
  );
}
