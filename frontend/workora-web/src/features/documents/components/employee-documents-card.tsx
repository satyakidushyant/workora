'use client';

import { Upload } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader } from '@workora/shared/components/ui/card';
import { Skeleton } from '@workora/shared/components/ui/feedback';
import { useEmployeeDocuments } from '../hooks/useDocuments';
import { DocumentList } from './document-list';
import { DocumentModal } from './document-modal';

/** One employee's documents, on their profile. Hidden when the caller may not see them. */
export function EmployeeDocumentsCard({ employeeId, firstName }: { employeeId: number; firstName: string }) {
  const { data, error } = useEmployeeDocuments(employeeId, true);
  const [uploading, setUploading] = useState(false);
  if (error) return null;
  const waiting = data?.documents.filter((d) => d.status === 1).length ?? 0;

  return (
    <Card>
      <CardHeader title="Documents" description={waiting > 0 ? `${waiting} waiting for a check` : undefined}
        actions={data?.canUpload && <Button size="sm" variant="secondary" onClick={() => setUploading(true)}><Upload className="h-4 w-4" aria-hidden /> Upload</Button>} />
      <CardBody>
        {!data ? <Skeleton className="h-10" />
          : data.documents.length === 0 ? <p className="text-sm text-slate-500">No documents for {firstName} yet.</p>
          : <DocumentList documents={data.documents} />}
      </CardBody>
      {data?.canUpload && <DocumentModal document={null} employeeId={employeeId} open={uploading} onOpenChange={setUploading} />}
    </Card>
  );
}
