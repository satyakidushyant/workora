'use client';

import { ChevronRight } from 'lucide-react';
import { type ReactNode, useEffect, useMemo, useRef, useState } from 'react';
import { cn } from '@workora/shared/lib/utils';
import { OrgChartMessages as Msg } from '../messages';
import type { NodeId, TreeNode } from '../tree';

/**
 * Which nodes are open: the ones opened by hand plus the ones a search opens, minus the ones closed by hand. Open all and close all reset it; a search still opens the way to its matches.
 */
export function useOpenNodes(initial: () => Set<NodeId>, forced: Set<NodeId>) {
  const [open, setOpen] = useState(initial);
  const [closed, setClosed] = useState<Set<NodeId>>(() => new Set());
  const shown = useMemo(() => new Set([...open, ...forced].filter((id) => !closed.has(id))), [open, forced, closed]);
  const toggle = (id: NodeId) => {
    const close = shown.has(id);
    setOpen((s) => { const n = new Set(s); if (close) n.delete(id); else n.add(id); return n; });
    setClosed((s) => { const n = new Set(s); if (close) n.add(id); else n.delete(id); return n; });
  };
  const all = (ids: Iterable<NodeId>) => { setOpen(new Set(ids)); setClosed(new Set()); };
  const none = () => { setOpen(new Set()); setClosed(new Set()); };
  return { shown, toggle, all, none };
}

/** A keyboard-friendly nested list: each node with children has an open/close button; matches are marked and the focused node is scrolled to. */
export function TreeView<T extends TreeNode>({ roots, childrenOf, open, onToggle, render, matches, focusId, label }: {
  roots: T[]; childrenOf: Map<NodeId, T[]>; open: Set<NodeId>; onToggle: (id: NodeId) => void; render: (node: T) => ReactNode;
  matches: Set<NodeId>; focusId: NodeId | null; label: string;
}) {
  const focused = useRef<HTMLDivElement | null>(null);
  useEffect(() => { focused.current?.scrollIntoView({ block: 'center', behavior: 'smooth' }); }, [focusId]);

  const branch = (nodes: T[], level: number): ReactNode => (
    <ul role={level === 1 ? 'tree' : 'group'} aria-label={level === 1 ? label : undefined}
      className={cn(level > 1 && 'ml-4 border-l border-slate-200 pl-3 dark:border-slate-800')}>
      {nodes.map((n) => {
        const kids = childrenOf.get(n.id) ?? [];
        const isOpen = open.has(n.id);
        return (
          <li key={n.id} role="treeitem" aria-level={level} aria-expanded={kids.length ? isOpen : undefined} aria-selected={matches.has(n.id)}>
            <div ref={focusId === n.id ? focused : undefined}
              className={cn('my-1 flex items-start gap-1 rounded-md',
                matches.has(n.id) && 'bg-amber-50 ring-1 ring-amber-300 dark:bg-amber-950 dark:ring-amber-700',
                focusId === n.id && 'ring-2 ring-brand-500')}>
              {kids.length > 0 ? (
                <button type="button" onClick={() => onToggle(n.id)} aria-label={isOpen ? Msg.Close : Msg.Open}
                  className="mt-2 rounded p-0.5 text-slate-500 hover:bg-slate-100 dark:hover:bg-slate-800">
                  <ChevronRight className={cn('h-4 w-4 transition-transform', isOpen && 'rotate-90')} aria-hidden />
                </button>
              ) : <span className="w-5 shrink-0" aria-hidden />}
              <div className="min-w-0 flex-1">{render(n)}</div>
            </div>
            {kids.length > 0 && isOpen && branch(kids, level + 1)}
          </li>
        );
      })}
    </ul>
  );

  return <>{branch(roots, 1)}</>;
}
