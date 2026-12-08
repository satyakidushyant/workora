'use client';

import Link from 'next/link';
import { useMemo, useState } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Input } from '@workora/shared/components/ui/input';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { OrgChartMessages as Msg } from '../messages';
import { ancestors, forest, initials, openToLevel, search } from '../tree';
import type { OrgChart, OrgChartPerson } from '../types';
import { TreeView, useOpenNodes } from './tree-view';

type Node = OrgChartPerson & { parentId: number | null };

function PersonCard({ p, link }: { p: Node; link: boolean }) {
  const name = <span className="font-medium text-slate-900 dark:text-slate-100">{p.fullName}</span>;
  return (
    <div className="flex items-center gap-3 rounded-md border border-slate-200 bg-white px-3 py-2 dark:border-slate-800 dark:bg-slate-900">
      <span aria-hidden className="flex h-8 w-8 shrink-0 items-center justify-center rounded-full bg-brand-50 text-xs font-semibold text-brand-700 dark:bg-brand-950 dark:text-brand-300">
        {initials(p.fullName)}
      </span>
      <div className="min-w-0 flex-1 text-sm">
        {link ? <Link href={`/app/employees/${p.id}`} className="hover:underline">{name}</Link> : name}
        <span className="ml-2 text-xs text-slate-500">{p.employeeCode}</span>
        <span className="block truncate text-xs text-slate-500">{[p.designation, p.departmentName, p.branch].filter(Boolean).join(' · ')}</span>
      </div>
      {p.directReports > 0 && (
        <span className="hidden shrink-0 text-right text-xs text-slate-500 sm:block">
          {Msg.Reports(p.directReports)}<span className="block">{Msg.Team(p.teamSize)}</span>
        </span>
      )}
    </div>
  );
}

/** Reporting lines: biggest teams first, with people who are in no line listed apart. */
export function PeopleTree({ chart, focusId }: { chart: OrgChart; focusId: number | null }) {
  const [query, setQuery] = useState('');
  const term = useDebounce(query);
  const nodes = useMemo<Node[]>(() => chart.people.map((p) => ({ ...p, parentId: p.managerId })), [chart.people]);
  const { roots, children } = useMemo(() => forest(nodes), [nodes]);
  const tops = useMemo(() => roots.filter((r) => r.teamSize > 0).sort((a, b) => b.teamSize - a.teamSize), [roots]);
  const unplaced = useMemo(() => roots.filter((r) => r.teamSize === 0), [roots]);
  const found = useMemo(() => search(nodes, term, (p) => [p.fullName, p.employeeCode, p.designation, p.departmentName].join(' ')), [nodes, term]);
  const { shown, toggle, all, none } = useOpenNodes(() => {
    const start = openToLevel(nodes, 1);
    if (focusId !== null) for (const a of ancestors(focusId, new Map(nodes.map((n) => [n.id, n.parentId])))) start.add(a);
    return start;
  }, found.open);
  const companyName = new Map(chart.companies.map((c) => [c.id, c.name]));
  const link = !chart.allCompanies;

  if (nodes.length === 0) return <EmptyState title={Msg.NoPeople} />;

  const trees = (list: Node[], label: string) => (
    <TreeView label={label} roots={list} childrenOf={children} open={shown} onToggle={toggle} matches={found.matches} focusId={focusId}
      render={(p) => <PersonCard p={p} link={link} />} />
  );
  const companies = chart.allCompanies ? chart.companies.map((c) => c.id) : [null];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-end gap-3">
        <Field label={Msg.Search} htmlFor="oc-people-search">
          <Input id="oc-people-search" className="w-72" maxLength={100} placeholder={Msg.SearchPeople} value={query} onChange={(e) => setQuery(e.target.value)} />
        </Field>
        {term.trim() && <span className="pb-2 text-sm text-slate-500" role="status">{Msg.Found(found.matches.size)}</span>}
        <div className="ml-auto flex gap-2 pb-0.5">
          <Button variant="secondary" size="sm" onClick={() => all(children.keys())}>{Msg.ExpandAll}</Button>
          <Button variant="secondary" size="sm" onClick={none}>{Msg.CollapseAll}</Button>
        </div>
      </div>
      <p className="text-sm text-slate-500">{Msg.Summary(nodes.length, tops.length)}</p>
      {companies.map((companyId) => {
        const mine = (list: Node[]) => (companyId === null ? list : list.filter((n) => n.companyId === companyId));
        const companyTops = mine(tops);
        const companyUnplaced = mine(unplaced);
        if (companyId !== null && companyTops.length + companyUnplaced.length === 0) return null;
        return (
          <section key={companyId ?? 'one'} className="space-y-3">
            {companyId !== null && <h2 className="text-base font-semibold text-slate-900 dark:text-slate-100">{companyName.get(companyId)}</h2>}
            {companyTops.length > 0 && trees(companyTops, Msg.People)}
            {companyUnplaced.length > 0 && (
              <details className="rounded-md border border-dashed border-slate-300 p-3 dark:border-slate-700"
                open={companyTops.length === 0 || companyUnplaced.some((p) => found.matches.has(p.id) || p.id === focusId)}>
                <summary className="cursor-pointer text-sm font-medium text-slate-700 dark:text-slate-300">
                  {Msg.Unplaced(companyUnplaced.length)} <Badge className="ml-1">{Msg.UnplacedHint}</Badge>
                </summary>
                <div className="mt-2">{trees(companyUnplaced, Msg.Unplaced(companyUnplaced.length))}</div>
              </details>
            )}
          </section>
        );
      })}
    </div>
  );
}
