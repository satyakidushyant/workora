'use client';

import { useRouter } from 'next/navigation';
import { useEffect, type ReactNode } from 'react';
import { SWRConfig, useSWRConfig } from 'swr';
import { Toaster } from '@/components/ui/toaster';
import { registerCacheClearer, registerNavigator } from '@/lib/navigation';
import { useUiStore } from '@/store/ui.store';

function Bridges() {
  const router = useRouter();
  const { mutate } = useSWRConfig();
  const theme = useUiStore((s) => s.theme);

  useEffect(() => {
    registerNavigator((path) => router.push(path));
    registerCacheClearer(() => void mutate(() => true, undefined, { revalidate: false }));
  }, [router, mutate]);

  useEffect(() => {
    document.documentElement.classList.toggle('dark', theme === 'dark');
  }, [theme]);

  return null;
}

export function Providers({ children }: { children: ReactNode }) {
  return (
    <SWRConfig value={{ revalidateOnFocus: false, shouldRetryOnError: false }}>
      <Bridges />
      {children}
      <Toaster />
    </SWRConfig>
  );
}
