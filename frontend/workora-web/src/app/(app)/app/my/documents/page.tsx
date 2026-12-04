'use client';

import { Upload } from 'lucide-react';
import { useState } from 'react';
import { RequireModule } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader, PageHeader } from '@workora/shared/components/ui/card';
import { EmptyState, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { useSessionStore } from '@workora/shared/store/session.store';
import { DocumentList } from '@/features/documents/components/document-list';
import { DocumentModal } from '@/features/documents/components/document-modal';
import { useDocuments, useMyDocuments } from '@/features/documents/hooks/useDocuments';
import { NotLinked } from '@/features/my/components/not-linked';

function MyDocuments({ employeeId }: { employeeId: number }) {
  const { data, error, isLoading, mutate } = useMyDocuments(true);
  const { data: company } = useDocuments({ pageNumber: 1, pageSize: 50, companyOnly: true });
  const [uploading, setUploading] = useState(false);
  const header = (
    <PageHeader title="My documents" description="Your identity papers, certificates and letters, and the documents your company shares with everyone."
      actions={data?.canUpload && <Button onClick={() => setUploading(true)}><Upload className="h-4 w-4" aria-hidden /> Hand in a document</Button>} />
  );
  if (error) return <>{header}<ErrorState message={error.message} onRetry={() => mutate()} /></>;
  if (isLoading || !data) return <>{header}<Skeleton className="h-40" /></>;

  const sentBack = data.documents.filter((d) => d.status === 3).length;
  const shared = company?.items.filter((d) => d.isShared) ?? [];
  return (
    <>
      {header}
      <div className="grid gap-6 lg:grid-cols-3">
        <Card className="lg:col-span-2">
          <CardHeader title="Mine" description={sentBack > 0 ? `${sentBack} sent back by HR: upload a new file.` : 'HR checks what you hand in.'} />
          <CardBody>
            {data.documents.length === 0
              ? <EmptyState title="No documents yet" description="Hand in your PAN, Aadhaar, certificates or anything HR asks for." />
              : <DocumentList documents={data.documents} />}
          </CardBody>
        </Card>
        <Card className="self-start">
          <CardHeader title="From the company" />
          <CardBody>
            {!company ? <Skeleton className="h-10" />
              : shared.length === 0 ? <p className="text-sm text-slate-500">Nothing shared yet.</p>
              : <DocumentList documents={shared} showStatus={false} />}
          </CardBody>
        </Card>
      </div>
      <DocumentModal document={null} employeeId={employeeId} self open={uploading} onOpenChange={setUploading} />
    </>
  );
}

export default function Page() {
  const employeeId = useSessionStore((s) => s.me?.employeeId);
  return (
    <RequireModule module={ModuleCodes.Documents}>
      {employeeId != null ? <MyDocuments employeeId={employeeId} /> : <><PageHeader title="My documents" /><NotLinked /></>}
    </RequireModule>
  );
}
