import type { ReactNode } from 'react';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';

/** Loading and error states around a report body. */
export function ReportFrame<T>({ data, error, onRetry, children }: {
  data: T | undefined; error: { message: string } | undefined; onRetry: () => void; children: (data: T) => ReactNode;
}) {
  if (error && !data) return <ErrorState message={error.message} onRetry={onRetry} />;
  if (!data) {
    return (
      <div className="space-y-6">
        <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">{[0, 1, 2, 3].map((i) => <Skeleton key={i} className="h-24" />)}</div>
        <Skeleton className="h-64" />
      </div>
    );
  }
  return <>{children(data)}</>;
}
