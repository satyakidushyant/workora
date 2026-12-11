'use client';

import * as Dialog from '@radix-ui/react-dialog';
import { CornerDownLeft, FileText, Search, UploadCloud, X } from 'lucide-react';
import { useEffect, useMemo, useRef, useState, type DragEvent, type ReactNode } from 'react';
import { cn } from '../../lib/utils';
import { Kbd } from './display';

/** "2.4 MB". */
export function formatBytes(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

/** Why a file can't be taken, or null when it can. */
export function fileProblem(file: { name: string; size: number }, accept: string[] | undefined, maxBytes: number | undefined): string | null {
  if (accept?.length && !accept.some((ext) => file.name.toLowerCase().endsWith(ext.toLowerCase()))) return `${file.name}: only ${accept.join(', ')} files`;
  if (maxBytes !== undefined && file.size > maxBytes) return `${file.name}: larger than ${formatBytes(maxBytes)}`;
  return null;
}

/** Drag files here or click to choose. Shows the chosen files with a remove button; refuses wrong types and sizes. */
export function FileDrop({ files, onChange, accept, maxBytes, multiple, label = 'Drop files here or click to choose', hint }: {
  files: File[]; onChange: (files: File[]) => void; accept?: string[]; maxBytes?: number; multiple?: boolean; label?: string; hint?: string;
}) {
  const input = useRef<HTMLInputElement>(null);
  const [over, setOver] = useState(false);
  const [problems, setProblems] = useState<string[]>([]);
  const take = (list: FileList | null) => {
    if (!list) return;
    const incoming = Array.from(list);
    const bad = incoming.map((f) => fileProblem(f, accept, maxBytes)).filter((p): p is string => p !== null);
    const good = incoming.filter((f) => fileProblem(f, accept, maxBytes) === null);
    setProblems(bad);
    onChange(multiple ? [...files, ...good] : good.slice(0, 1));
  };
  const onDrop = (e: DragEvent) => { e.preventDefault(); setOver(false); take(e.dataTransfer.files); };
  return (
    <div>
      <button type="button" onClick={() => input.current?.click()}
        onDragOver={(e) => { e.preventDefault(); setOver(true); }} onDragLeave={() => setOver(false)} onDrop={onDrop}
        className={cn('flex w-full flex-col items-center justify-center gap-2 rounded-3xl border-2 border-dashed px-6 py-8 text-center transition-colors',
          over ? 'border-brand-600 bg-brand-200/40 dark:bg-white/10' : 'border-slate-900/10 bg-white/40 hover:bg-white/60 dark:border-white/15 dark:bg-white/5')}>
        <UploadCloud className="h-7 w-7 text-slate-400" />
        <span className="text-sm font-medium text-slate-800 dark:text-slate-200">{label}</span>
        <span className="text-xs text-slate-500">{hint ?? [accept?.join(', '), maxBytes ? `up to ${formatBytes(maxBytes)}` : null].filter(Boolean).join(' · ')}</span>
      </button>
      <input ref={input} type="file" hidden multiple={multiple} accept={accept?.join(',')} onChange={(e) => { take(e.target.files); e.target.value = ''; }} />
      {problems.map((p) => <p key={p} role="alert" className="mt-2 text-xs text-red-600">{p}</p>)}
      {files.length > 0 && (
        <ul className="mt-3 space-y-2">
          {files.map((f, i) => (
            <li key={`${f.name}-${i}`} className="flex items-center gap-3 glass-thin rounded-2xl px-3 py-2 text-sm">
              <FileText className="h-4 w-4 shrink-0 text-slate-400" />
              <span className="min-w-0 flex-1 truncate text-slate-800 dark:text-slate-200">{f.name}</span>
              <span className="text-xs tabular-nums text-slate-500">{formatBytes(f.size)}</span>
              <button type="button" aria-label={`Remove ${f.name}`} onClick={() => onChange(files.filter((_, j) => j !== i))}
                className="rounded-full p-1 text-slate-400 hover:bg-slate-900/5 hover:text-slate-700"><X className="h-3.5 w-3.5" /></button>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

export interface Command { id: string; label: string; group: string; icon?: ReactNode; keywords?: string; run: () => void }

/** Commands that match every typed word, in label, group or keywords. */
export function matchCommands(commands: Command[], query: string): Command[] {
  const words = query.toLowerCase().split(/\s+/).filter(Boolean);
  return commands.filter((c) => {
    const hay = `${c.label} ${c.group} ${c.keywords ?? ''}`.toLowerCase();
    return words.every((w) => hay.includes(w));
  });
}

/** Ctrl K / ⌘ K opens a search over pages and actions; arrows move, Enter runs. */
export function CommandPalette({ commands, open, onOpenChange }: { commands: Command[]; open: boolean; onOpenChange: (open: boolean) => void }) {
  const [query, setQuery] = useState('');
  const [active, setActive] = useState(0);
  const list = useMemo(() => matchCommands(commands, query), [commands, query]);
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') { e.preventDefault(); onOpenChange(!open); }
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [open, onOpenChange]);
  useEffect(() => { if (open) { setQuery(''); setActive(0); } }, [open]);
  const run = (c: Command | undefined) => { if (!c) return; onOpenChange(false); c.run(); };
  let lastGroup = '';
  return (
    <Dialog.Root open={open} onOpenChange={onOpenChange}>
      <Dialog.Portal>
        <Dialog.Overlay className="fixed inset-0 z-40 bg-slate-950/25 backdrop-blur-sm" />
        <Dialog.Content className="fixed left-1/2 top-[15vh] z-50 w-[calc(100vw-2rem)] max-w-xl -translate-x-1/2 glass-thick overflow-hidden rounded-[1.75rem] focus:outline-none">
          <Dialog.Title className="sr-only">Search pages and actions</Dialog.Title>
          <Dialog.Description className="sr-only">Type to filter, use the arrow keys to move and Enter to open.</Dialog.Description>
          <div className="flex items-center gap-3 border-b border-slate-900/5 px-5 dark:border-white/10">
            <Search className="h-4 w-4 text-slate-400" />
            <input autoFocus value={query} placeholder="Search pages and actions" aria-label="Search pages and actions"
              onChange={(e) => { setQuery(e.target.value); setActive(0); }}
              onKeyDown={(e) => {
                if (e.key === 'ArrowDown') { e.preventDefault(); setActive((a) => Math.min(list.length - 1, a + 1)); }
                else if (e.key === 'ArrowUp') { e.preventDefault(); setActive((a) => Math.max(0, a - 1)); }
                else if (e.key === 'Enter') { e.preventDefault(); run(list[active]); }
              }}
              className="h-14 flex-1 bg-transparent text-base text-slate-900 placeholder:text-slate-400 focus:outline-none dark:text-slate-100" />
            <Kbd>Esc</Kbd>
          </div>
          <ul role="listbox" className="max-h-80 overflow-y-auto p-2">
            {list.length === 0 && <li className="px-3 py-8 text-center text-sm text-slate-500">Nothing matches “{query}”</li>}
            {list.map((c, i) => {
              const head = c.group !== lastGroup ? c.group : null;
              lastGroup = c.group;
              return (
                <li key={c.id} role="presentation">
                  {head && <p className="px-3 pb-1 pt-3 text-xs text-slate-400">{head}</p>}
                  <button type="button" role="option" aria-selected={i === active} onMouseEnter={() => setActive(i)} onClick={() => run(c)}
                    className={cn('flex w-full items-center gap-3 rounded-xl px-3 py-2.5 text-left text-sm', i === active ? 'bg-brand-200/60 text-slate-900 dark:bg-white/10 dark:text-slate-100' : 'text-slate-700 dark:text-slate-300')}>
                    <span className="flex h-4 w-4 items-center justify-center text-slate-500">{c.icon}</span>
                    <span className="flex-1">{c.label}</span>
                    {i === active && <CornerDownLeft className="h-3.5 w-3.5 text-slate-400" />}
                  </button>
                </li>
              );
            })}
          </ul>
        </Dialog.Content>
      </Dialog.Portal>
    </Dialog.Root>
  );
}

export interface KanbanCard { id: string; column: string; title: string; meta?: ReactNode }

/** Columns of cards that can be dragged between columns (e.g. hiring stages). Each card also has a keyboard move menu. */
export function Kanban({ columns, cards, onMove }: {
  columns: { id: string; title: string }[]; cards: KanbanCard[]; onMove: (cardId: string, toColumn: string) => void;
}) {
  const [dragging, setDragging] = useState<string | null>(null);
  const [over, setOver] = useState<string | null>(null);
  return (
    <div className="flex gap-4 overflow-x-auto pb-2">
      {columns.map((col) => {
        const mine = cards.filter((c) => c.column === col.id);
        return (
          <section key={col.id} aria-label={col.title}
            onDragOver={(e) => { e.preventDefault(); setOver(col.id); }} onDragLeave={() => setOver((o) => (o === col.id ? null : o))}
            onDrop={(e) => { e.preventDefault(); const id = e.dataTransfer.getData('text/plain'); if (id) onMove(id, col.id); setOver(null); setDragging(null); }}
            className={cn('flex w-64 shrink-0 flex-col rounded-3xl p-3 transition-colors', over === col.id ? 'bg-brand-200/50 dark:bg-white/10' : 'bg-slate-900/[0.03] dark:bg-white/[0.04]')}>
            <h3 className="mb-3 flex items-center justify-between px-1 text-sm font-medium text-slate-800 dark:text-slate-200">
              {col.title}<span className="rounded-full bg-white/70 px-2 text-xs tabular-nums text-slate-500 dark:bg-white/10">{mine.length}</span>
            </h3>
            <ul className="flex min-h-16 flex-col gap-2">
              {mine.map((card) => (
                <li key={card.id} draggable onDragStart={(e) => { e.dataTransfer.setData('text/plain', card.id); setDragging(card.id); }} onDragEnd={() => setDragging(null)}
                  className={cn('cursor-grab glass rounded-2xl p-3 text-sm active:cursor-grabbing', dragging === card.id && 'opacity-50')}>
                  <p className="text-slate-900 dark:text-slate-100">{card.title}</p>
                  {card.meta && <div className="mt-1 text-xs text-slate-500">{card.meta}</div>}
                  <label className="mt-2 flex items-center gap-1.5 text-xs text-slate-500">
                    <span className="sr-only">Move {card.title} to</span>
                    <select value={card.column} onChange={(e) => onMove(card.id, e.target.value)} className="rounded-full bg-transparent text-xs focus:outline-none" aria-label={`Move ${card.title} to`}>
                      {columns.map((c) => <option key={c.id} value={c.id}>{c.title}</option>)}
                    </select>
                  </label>
                </li>
              ))}
            </ul>
          </section>
        );
      })}
    </div>
  );
}
