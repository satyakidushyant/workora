'use client';

import Link from 'next/link';
import { useMemo, useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Input } from '@workora/shared/components/ui/input';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { OrgChartMessages as Msg } from '../messages';
import { forest, openToLevel, search } from '../tree';
import type { OrgChart, OrgChartDepartment } from '../types';
import { TreeView, useOpenNodes } from './tree-view';

type Node = OrgChartDepartment & { parentId: number | null };

function DepartmentCard({ d, link }: { d: Node; link: boolean }) {
  return (
    <div className="flex flex-wrap items-center gap-x-3 gap-y-1 rounded-md border border-slate-200 bg-white px-3 py-2 text-sm dark:border-slate-800 dark:bg-slate-900">
      <span className="font-medium text-slate-900 dark:text-slate-100">{d.name}</span>
      <span className="text-xs text-slate-500">{d.code}</span>
      <span className="text-xs text-slate-500">
        {Msg.Head}: {d.headEmployeeId && d.headName
          ? (link ? <Link href={`/app/employees/${d.headEmployeeId}`} className="text-brand-600 hover:underline">{d.headName}</Link> : d.headName)
          : Msg.NoHead}
      </span>
      <span className="ml-auto text-right text-xs text-slate-500">
        <span className="font-medium text-slate-700 dark:text-slate-300">{Msg.Headcount(d.headcount)}</span>
        {d.headcount !== d.people && <span className="block">{Msg.OwnPeople(d.people)}</span>}
      </span>
    </div>
  );
}

/** The department tree with heads and headcount (own and below). */
export function DepartmentTree({ chart }: { chart: OrgChart }) {
  const [query, setQuery] = useState('');
  const term = useDebounce(query);
  const nodes = useMemo<Node[]>(() => chart.departments, [chart.departments]);
  const { roots, children } = useMemo(() => forest(nodes), [nodes]);
  const found = useMemo(() => search(nodes, term, (d) => `${d.name} ${d.code}`), [nodes, term]);
  const { shown, toggle, all, none } = useOpenNodes(() => openToLevel(nodes, 2), found.open);
  const link = !chart.allCompanies;

  if (nodes.length === 0) return <EmptyState title={Msg.NoDepartments} />;
  const companies = chart.allCompanies ? chart.companies : [null];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-end gap-3">
        <Field label={Msg.Search} htmlFor="oc-dept-search">
          <Input id="oc-dept-search" className="w-72" maxLength={100} placeholder={Msg.SearchDepartments} value={query} onChange={(e) => setQuery(e.target.value)} />
        </Field>
        {term.trim() && <span className="pb-2 text-sm text-slate-500" role="status">{Msg.Found(found.matches.size)}</span>}
        <div className="ml-auto flex gap-2 pb-0.5">
          <Button variant="secondary" size="sm" onClick={() => all(children.keys())}>{Msg.ExpandAll}</Button>
          <Button variant="secondary" size="sm" onClick={none}>{Msg.CollapseAll}</Button>
        </div>
      </div>
      {companies.map((c) => {
        const mine = c === null ? roots : roots.filter((r) => r.companyId === c.id);
        if (mine.length === 0) return null;
        return (
          <section key={c?.id ?? 'one'} className="space-y-3">
            {c && <h2 className="text-base font-semibold text-slate-900 dark:text-slate-100">{c.name}</h2>}
            <TreeView label={Msg.Departments} roots={mine} childrenOf={children} open={shown} onToggle={toggle} matches={found.matches} focusId={null}
              render={(d) => <DepartmentCard d={d} link={link} />} />
          </section>
        );
      })}
    </div>
  );
}
