import Link from 'next/link';
import { CommonMessages } from '../../constants/messages';
import { EmptyState } from './feedback';

/** Shown for an address whose id is not a uuid, such as a bookmark from when records had numbers (FR-AC.17). */
export function LinkOutOfDate({ listHref, listLabel }: { listHref: string; listLabel: string }) {
  return (
    <EmptyState title={CommonMessages.NothingHere} description={CommonMessages.LinkOutOfDate}
      action={<Link href={listHref} className="text-sm font-medium text-brand-600 hover:underline">{listLabel}</Link>} />
  );
}
