import type { Metadata } from 'next';
import type { ReactNode } from 'react';
import { Providers } from '@workora/shared/components/providers/providers';
import './globals.css';

export const metadata: Metadata = {
  title: { default: 'Workora', template: '%s · Workora' },
  description: 'HR and payroll for growing organizations',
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
