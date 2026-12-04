'use client';

import { Card, CardBody, CardHeader } from '@workora/shared/components/ui/card';
import { Skeleton } from '@workora/shared/components/ui/feedback';
import { useEmployeeTraining } from '../hooks/useTraining';
import { TrainingRecords } from './training-records';

/** Training history of one employee, on their profile. Hidden when the caller may not see it. */
export function EmployeeTrainingCard({ employeeId, firstName }: { employeeId: number; firstName: string }) {
  const { data, error } = useEmployeeTraining(employeeId, true);
  if (error) return null;
  const completed = data?.filter((r) => r.enrollment.status === 2).length ?? 0;

  return (
    <Card>
      <CardHeader title="Training" description={data && data.length > 0 ? `${completed} completed of ${data.length}` : undefined} />
      <CardBody>
        {!data ? <Skeleton className="h-10" />
          : data.length === 0 ? <p className="text-sm text-slate-500">{firstName} has not been in any training yet.</p>
          : <TrainingRecords records={data} />}
      </CardBody>
    </Card>
  );
}
