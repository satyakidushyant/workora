'use client';

import { ArrowRight, SendHorizontal } from 'lucide-react';
import Link from 'next/link';
import { useEffect, useRef, useState, type KeyboardEvent } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Card } from '@workora/shared/components/ui/card';
import { Textarea } from '@workora/shared/components/ui/input';
import { cn } from '@workora/shared/lib/utils';
import { MAX_QUESTION_LENGTH } from '../format';
import { useConversation } from '../hooks/useAssistant';
import { AssistantMessages as Msg, TopicInfo } from '../messages';
import { AssistantSource, type AssistantAnswer, type AssistantTopicCode } from '../types';

function Answer({ answer }: { answer: AssistantAnswer }) {
  const topic = answer.topic != null ? TopicInfo[answer.topic] : null;
  return (
    <div className="max-w-2xl space-y-3">
      <p className="whitespace-pre-line text-sm text-slate-900 dark:text-slate-100">{answer.reply}</p>
      {answer.facts.length > 0 && (
        <dl className="divide-y divide-slate-100 rounded-md border border-slate-200 text-sm dark:divide-slate-800 dark:border-slate-700">
          {answer.facts.map((f, i) => (
            <div key={`${f.label}-${i}`} className="flex items-baseline justify-between gap-6 px-3 py-2">
              <dt className="text-slate-600 dark:text-slate-400">{f.label}</dt>
              <dd className="text-right font-medium tabular-nums text-slate-900 dark:text-slate-100">{f.value || '—'}</dd>
            </div>
          ))}
        </dl>
      )}
      <p className="flex flex-wrap items-center gap-x-3 text-xs text-slate-500">
        <span>{answer.source === AssistantSource.Claude ? Msg.ByClaude : Msg.BuiltIn}</span>
        {topic?.href && (
          <Link href={topic.href} className="inline-flex items-center gap-1 font-medium text-brand-700 hover:underline dark:text-brand-400">
            {Msg.Open} {topic.label} <ArrowRight className="h-3 w-3" aria-hidden />
          </Link>
        )}
      </p>
    </div>
  );
}

/** The conversation, the question box and sample questions for the topics the caller may ask about. */
export function AssistantChat({ topics }: { topics: AssistantTopicCode[] }) {
  const { entries, asking, ask, clear } = useConversation();
  const [question, setQuestion] = useState('');
  const end = useRef<HTMLDivElement>(null);
  const tooLong = question.length > MAX_QUESTION_LENGTH;

  useEffect(() => { end.current?.scrollIntoView({ block: 'nearest' }); }, [entries.length, asking]);

  const send = (text: string) => {
    if (!text.trim() || tooLong || asking) return;
    setQuestion('');
    void ask(text);
  };
  const onKey = (e: KeyboardEvent<HTMLTextAreaElement>) => {
    if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); send(question); }
  };

  return (
    <Card className="flex min-h-[28rem] flex-col">
      <div className="flex-1 space-y-5 p-5" aria-live="polite">
        {entries.length === 0 && <p className="text-sm text-slate-500">{Msg.Empty}</p>}
        {entries.map((e) => (
          <div key={e.id}>
            <p className="mb-1 text-xs font-medium text-slate-500">{e.kind === 'question' ? Msg.You : Msg.Assistant}</p>
            {e.kind === 'question' && <p className="max-w-2xl whitespace-pre-line text-sm text-slate-900 dark:text-slate-100">{e.text}</p>}
            {e.kind === 'answer' && <Answer answer={e.answer} />}
            {e.kind === 'error' && <p className="text-sm text-red-700 dark:text-red-400">{e.text}</p>}
          </div>
        ))}
        {asking && <p className="text-sm text-slate-500" role="status">…</p>}
        <div ref={end} />
      </div>

      <div className="space-y-3 border-t border-slate-200 p-4 dark:border-slate-800">
        {topics.length > 0 && (
          <div className="flex flex-wrap items-center gap-2">
            <span className="text-xs text-slate-500">{Msg.Try}</span>
            {topics.map((t) => (
              <button key={t} type="button" disabled={asking} onClick={() => send(TopicInfo[t].sample)}
                className="rounded-full border border-slate-200 px-3 py-1 text-xs text-slate-700 hover:border-slate-300 hover:bg-slate-50 disabled:opacity-50 dark:border-slate-700 dark:text-slate-300 dark:hover:bg-slate-800">
                {TopicInfo[t].sample}
              </button>
            ))}
          </div>
        )}
        <form className="flex items-end gap-2" onSubmit={(e) => { e.preventDefault(); send(question); }}>
          <div className="flex-1">
            <Textarea rows={2} value={question} onChange={(e) => setQuestion(e.target.value)} onKeyDown={onKey}
              placeholder={Msg.Placeholder} aria-label={Msg.Placeholder} aria-invalid={tooLong} className={cn('resize-none', tooLong && 'border-red-500')} />
            {tooLong && <p className="mt-1 text-xs text-red-700 dark:text-red-400">{Msg.TooLong}</p>}
          </div>
          <Button type="submit" loading={asking} disabled={!question.trim() || tooLong}>
            <SendHorizontal className="h-4 w-4" aria-hidden /> {Msg.Send}
          </Button>
          {entries.length > 0 && <Button type="button" variant="ghost" onClick={clear} disabled={asking}>{Msg.Clear}</Button>}
        </form>
      </div>
    </Card>
  );
}
