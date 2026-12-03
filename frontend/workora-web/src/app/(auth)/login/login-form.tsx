'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import Link from 'next/link';
import { useRouter, useSearchParams } from 'next/navigation';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { z } from 'zod';
import { Button } from '@/components/ui/button';
import { Alert } from '@/components/ui/feedback';
import { Field, Input } from '@/components/ui/input';
import { ApiError } from '@/lib/api-error';
import { authService } from '@/services/auth.service';
import { useSessionStore } from '@/store/session.store';
import { useSupportModeStore } from '@/store/support-mode.store';

const schema = z.object({
  email: z.email('Enter a valid email'),
  password: z.string().min(1, 'Enter your password'),
});
type LoginValues = z.infer<typeof schema>;

/** Only same-app paths are allowed as a redirect target. */
function safeRedirect(value: string | null, area: 'platform' | 'tenant'): string {
  const home = area === 'platform' ? '/platform/dashboard' : '/app/dashboard';
  if (!value || !value.startsWith('/') || value.startsWith('//')) return home;
  if (area === 'tenant' && value.startsWith('/platform')) return home;
  if (area === 'platform' && value.startsWith('/app')) return home;
  return value;
}

export function LoginForm() {
  const router = useRouter();
  const params = useSearchParams();
  const [error, setError] = useState<string | null>(null);
  const { register, handleSubmit, formState: { errors, isSubmitting } } = useForm<LoginValues>({ resolver: zodResolver(schema) });

  const onSubmit = async ({ email, password }: LoginValues) => {
    setError(null);
    try {
      useSupportModeStore.getState().exit();
      const tokens = await authService.login(email, password);
      useSessionStore.getState().setToken(tokens.accessToken);
      const me = await authService.me();
      useSessionStore.getState().setSession(tokens.accessToken, me);
      router.replace(safeRedirect(params.get('redirect'), tokens.area));
    } catch (e) {
      const apiError = ApiError.from(e);
      setError(apiError.status === 429 ? 'Too many attempts. Please wait a minute and try again.' : apiError.message);
    }
  };

  const reason = params.get('reason');

  return (
    <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
      <div>
        <h1 className="text-lg font-semibold">Sign in</h1>
        <p className="text-sm text-slate-500">Use your work email.</p>
      </div>
      {reason && !error && <Alert tone="info" title={reason} />}
      {error && <Alert tone="danger" title={error} />}
      <Field label="Email" htmlFor="email" error={errors.email?.message}>
        <Input id="email" type="email" autoComplete="username" autoFocus aria-invalid={!!errors.email} {...register('email')} />
      </Field>
      <Field label="Password" htmlFor="password" error={errors.password?.message}>
        <Input id="password" type="password" autoComplete="current-password" aria-invalid={!!errors.password} {...register('password')} />
      </Field>
      <Button type="submit" className="w-full" loading={isSubmitting}>Sign in</Button>
      <p className="text-center text-sm">
        <Link href="/forgot-password" className="text-brand-600 hover:underline">Forgot password?</Link>
      </p>
    </form>
  );
}
