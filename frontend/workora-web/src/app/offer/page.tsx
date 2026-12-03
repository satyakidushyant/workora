import { Suspense } from 'react';
import { OfferLetterPage } from '@/features/recruitment/components/offer-letter-page';

export const metadata = { title: 'Your offer', robots: { index: false, follow: false }, referrer: 'no-referrer' as const };

/** The candidate's offer link (no sign-in). */
export default function OfferPage() {
  return (
    <Suspense>
      <OfferLetterPage />
    </Suspense>
  );
}
