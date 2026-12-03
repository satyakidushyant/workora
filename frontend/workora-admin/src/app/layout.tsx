import type { Metadata } from 'next';
import type { ReactNode } from 'react';
import { Providers } from '@workora/shared/components/providers/providers';
import './globals.css';

export const metadata: Metadata = {
  title: { default: 'Workora Admin', template: '%s · Workora Admin' },
  description: 'Workora platform administration',
  robots: { index: false, follow: false },
};

export default function RootLayout({ children }: { children: ReactNode }) {
  return (
    <html lang="en" suppressHydrationWarning>
      <body>
        <Providers>{children}</Providers>
      </body>
    </html>
  );
}
