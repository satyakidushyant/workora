'use client';

import { PageHeader } from '@workora/shared/components/ui/card';
import { Alert, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { ApiError } from '@workora/shared/lib/api-error';
import { AssistantChat } from '@/features/assistant/components/assistant-chat';
import { useAssistantOptions } from '@/features/assistant/hooks/useAssistant';
import { AssistantMessages as Msg } from '@/features/assistant/messages';

export default function AssistantPage() {
  const { data, error, isLoading, mutate } = useAssistantOptions();
  return (
    <div className="space-y-6">
      <PageHeader title={Msg.Title} description={Msg.Description} />
      {error ? <ErrorState message={ApiError.from(error).message} onRetry={() => mutate()} />
        : isLoading || !data ? <Skeleton className="h-96" />
        : (
          <>
            <p className="text-xs text-slate-500">{data.claudeEnabled ? Msg.ClaudeNote : Msg.BuiltInNote}</p>
            {data.topics.length === 0 ? <Alert tone="info" title={Msg.NoTopics} /> : <AssistantChat topics={data.topics} />}
          </>
        )}
    </div>
  );
}
