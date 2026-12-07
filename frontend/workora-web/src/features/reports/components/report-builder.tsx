'use client';

import { Download, Play, Plus, Save, Trash2, X } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import useSWR from 'swr';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardHeader } from '@workora/shared/components/ui/card';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { Alert, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { localToday } from '@/lib/dates';
import { keys } from '@/lib/swr-keys';
import { cellText, keepSort, opsFor, outputColumns, rowsText, startDefinition, toggleColumn, toSend } from '../builder';
import { BuilderMessages as Msg } from '../messages';
import { reportService as svc } from '../services/report.service';
import type { BuilderFilter, ReportBuilderOptions, ReportBuilderResult, ReportDefinition, SavedReport } from '../types';
import { useReports } from './report-context';

/** Problems the server found, one per line; field errors first. */
function problemsOf(e: unknown): string[] {
  const err = ApiError.from(e);
  return err.fieldErrors.length ? [...new Set(err.fieldErrors.map((f) => f.message))] : [err.message || Msg.Failed];
}

/** Build a report: what to report on, the period, columns, filters, grouping and sort; run it, download it, save it. */
export function ReportBuilder() {
  const company = useActiveCompanyUuid();
  const { data: options, error, mutate } = useSWR(keys.reportBuilderOptions(company), () => svc.builderOptions());
  if (error) return <ErrorState message={error.message} onRetry={() => mutate()} />;
  if (!options) return <Skeleton className="h-96" />;
  if (!options.datasets.length) return <Alert tone="info" title={Msg.NothingToReport} />;
  return <Builder options={options} onSaved={() => mutate()} />;
}

function Builder({ options, onSaved }: { options: ReportBuilderOptions; onSaved: () => void }) {
  const { allCompanies } = useReports();
  const today = localToday();
  const [def, setDef] = useState<ReportDefinition>(() => startDefinition(options.datasets[0]!, today));
  const [loaded, setLoaded] = useState<SavedReport | null>(null);
  const [result, setResult] = useState<ReportBuilderResult | null>(null);
  const [problems, setProblems] = useState<string[]>([]);
  const [running, setRunning] = useState(false);
  const [downloading, setDownloading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [deleting, setDeleting] = useState(false);

  const dataset = options.datasets.find((d) => d.key === def.dataset) ?? options.datasets[0]!;
  const shown = useMemo(() => outputColumns(def, dataset), [def, dataset]);
  const change = (next: Partial<ReportDefinition>) => setDef((d) => keepSort({ ...d, ...next }, dataset));

  // A saved report that was deleted or changed elsewhere stops being the loaded one.
  useEffect(() => {
    if (loaded && !options.saved.some((s) => s.id === loaded.id)) setLoaded(null);
  }, [options.saved, loaded]);

  const pickDataset = (key: string) => {
    const next = options.datasets.find((d) => d.key === key);
    if (!next) return;
    setDef(startDefinition(next, today));
    setResult(null);
    setProblems([]);
  };

  const load = (id: string) => {
    const saved = options.saved.find((s) => String(s.id) === id);
    if (!saved) { setLoaded(null); return; }
    const ds = options.datasets.find((d) => d.key === saved.definition.dataset);
    if (!ds) { toast.error(Msg.CannotOpen); return; }
    setLoaded(saved);
    setDef({ ...startDefinition(ds, today), ...saved.definition, filters: saved.definition.filters ?? [] });
    setResult(null);
    setProblems([]);
  };

  const run = async () => {
    setRunning(true);
    setProblems([]);
    try {
      setResult(await svc.runBuilder(toSend(def, dataset), allCompanies));
    } catch (e) {
      setResult(null);
      setProblems(problemsOf(e));
    } finally {
      setRunning(false);
    }
  };

  const download = async () => {
    setDownloading(true);
    try {
      await svc.downloadBuilder(toSend(def, dataset), allCompanies, loaded?.name);
      toast.success(Msg.Downloaded);
    } catch (e) {
      setProblems(problemsOf(e));
    } finally {
      setDownloading(false);
    }
  };

  const filterColumns = dataset.columns;
  const setFilter = (i: number, f: Partial<BuilderFilter>) =>
    change({ filters: def.filters.map((x, j) => (j === i ? { ...x, ...f } : x)) });

  return (
    <div className="space-y-6">
      <Card>
        <CardHeader title={Msg.Title} description={Msg.Intro} />
        <div className="grid gap-5 p-5 lg:grid-cols-2">
          <div className="space-y-4">
            {options.saved.length > 0 && (
              <Field label={Msg.SavedReports} htmlFor="rb-saved">
                <div className="flex gap-2">
                  <Select id="rb-saved" value={loaded ? String(loaded.id) : ''} onChange={(e) => load(e.target.value)}>
                    <option value="">{Msg.NewReport}</option>
                    {options.saved.map((s) => (
                      <option key={s.id} value={s.id}>{s.isMine ? s.name : Msg.SharedBy(s.name, s.ownerName)}</option>
                    ))}
                  </Select>
                  {loaded?.isMine && (
                    <Button variant="ghost" size="icon" aria-label={Msg.Delete(loaded.name)} title={Msg.DeleteTitle} onClick={() => setDeleting(true)}>
                      <Trash2 className="h-4 w-4" aria-hidden />
                    </Button>
                  )}
                </div>
              </Field>
            )}
            <Field label={Msg.ReportOn} htmlFor="rb-dataset" hint={dataset.description}>
              <Select id="rb-dataset" value={def.dataset} onChange={(e) => pickDataset(e.target.value)}>
                {options.datasets.map((d) => <option key={d.key} value={d.key}>{d.label}</option>)}
              </Select>
            </Field>
            {dataset.hasDates && (
              <div className="grid grid-cols-2 gap-3">
                <Field label={Msg.From} htmlFor="rb-from"><Input id="rb-from" type="date" value={def.from ?? ''} onChange={(e) => change({ from: e.target.value || null })} /></Field>
                <Field label={Msg.To} htmlFor="rb-to" hint={Msg.AtMostDays(options.maxDays)}><Input id="rb-to" type="date" value={def.to ?? ''} onChange={(e) => change({ to: e.target.value || null })} /></Field>
              </div>
            )}
            <fieldset>
              <legend className="mb-2 text-sm font-medium text-slate-700 dark:text-slate-300">{Msg.Columns}</legend>
              <div className="grid grid-cols-2 gap-x-4 gap-y-1.5 sm:grid-cols-3">
                {dataset.columns.map((c) => (
                  <Checkbox key={c.key} id={`rb-col-${c.key}`} label={c.label} checked={def.columns.includes(c.key)}
                    onChange={(e) => setDef((d) => toggleColumn(d, dataset, c.key, e.target.checked))} />
                ))}
              </div>
            </fieldset>
          </div>

          <div className="space-y-4">
            <fieldset>
              <legend className="mb-2 text-sm font-medium text-slate-700 dark:text-slate-300">{Msg.Filters}</legend>
              {def.filters.length === 0 && <p className="mb-2 text-sm text-slate-500">{Msg.NoFilters}</p>}
              <ul className="space-y-2">
                {def.filters.map((f, i) => {
                  const column = filterColumns.find((c) => c.key === f.column);
                  const ops = opsFor(column?.type ?? 'text');
                  return (
                    <li key={i} className="flex flex-wrap items-center gap-2">
                      <Select aria-label={Msg.FilterColumn(i + 1)} className="w-40" value={f.column}
                        onChange={(e) => {
                          const next = filterColumns.find((c) => c.key === e.target.value);
                          setFilter(i, { column: e.target.value, op: opsFor(next?.type ?? 'text')[0]!.value, value: '' });
                        }}>
                        {filterColumns.map((c) => <option key={c.key} value={c.key}>{c.label}</option>)}
                      </Select>
                      <Select aria-label={Msg.FilterOp(i + 1)} className="w-28" value={f.op} onChange={(e) => setFilter(i, { op: e.target.value as BuilderFilter['op'] })}>
                        {ops.map((o) => <option key={o.value} value={o.value}>{o.label}</option>)}
                      </Select>
                      <Input aria-label={Msg.FilterValue(i + 1)} className="w-40 flex-1"
                        type={column?.type === 'date' ? 'date' : column?.type === 'number' ? 'number' : 'text'}
                        value={f.value} onChange={(e) => setFilter(i, { value: e.target.value })} />
                      <Button variant="ghost" size="icon" aria-label={Msg.RemoveFilter(i + 1)} onClick={() => change({ filters: def.filters.filter((_, j) => j !== i) })}>
                        <X className="h-4 w-4" aria-hidden />
                      </Button>
                    </li>
                  );
                })}
              </ul>
              {def.filters.length < 10 && (
                <Button variant="secondary" size="sm" className="mt-2"
                  onClick={() => change({ filters: [...def.filters, { column: filterColumns[0]!.key, op: opsFor(filterColumns[0]!.type)[0]!.value, value: '' }] })}>
                  <Plus className="h-4 w-4" aria-hidden /> {Msg.AddFilter}
                </Button>
              )}
            </fieldset>
            <div className="grid gap-3 sm:grid-cols-2">
              <Field label={Msg.GroupBy} htmlFor="rb-group" hint={Msg.GroupHint}>
                <Select id="rb-group" value={def.groupBy ?? ''} onChange={(e) => change({ groupBy: e.target.value || null })}>
                  <option value="">{Msg.NoGrouping}</option>
                  {dataset.columns.filter((c) => c.type !== 'number').map((c) => <option key={c.key} value={c.key}>{c.label}</option>)}
                </Select>
              </Field>
              <Field label={Msg.SortBy} htmlFor="rb-sort">
                <div className="flex gap-2">
                  <Select id="rb-sort" value={def.sortBy ?? ''} onChange={(e) => change({ sortBy: e.target.value || null })}>
                    <option value="">{Msg.FirstColumn}</option>
                    {shown.map((c) => <option key={c.key} value={c.key}>{c.label}</option>)}
                  </Select>
                  <Select aria-label={Msg.Direction} className="w-32" value={def.sortDescending ? 'desc' : 'asc'} onChange={(e) => change({ sortDescending: e.target.value === 'desc' })}>
                    <option value="asc">{Msg.Ascending}</option>
                    <option value="desc">{Msg.Descending}</option>
                  </Select>
                </div>
              </Field>
            </div>
          </div>
        </div>
        <div className="flex flex-wrap items-center gap-2 border-t border-slate-200 px-5 py-4 dark:border-slate-800">
          <Button loading={running} onClick={run}><Play className="h-4 w-4" aria-hidden /> {Msg.Run}</Button>
          {options.canExport && (
            <Button variant="secondary" loading={downloading} onClick={download}><Download className="h-4 w-4" aria-hidden /> Excel</Button>
          )}
          <Button variant="secondary" onClick={() => setSaving(true)}><Save className="h-4 w-4" aria-hidden /> {loaded?.isMine ? Msg.SaveChanges : Msg.Save}</Button>
          {loaded && <span className="text-sm text-slate-500">{loaded.isMine ? Msg.Editing(loaded.name) : Msg.Viewing(loaded.name, loaded.ownerName)}</span>}
        </div>
      </Card>

      {problems.length > 0 && (
        <Alert tone="danger" title={Msg.CheckReport}>
          <ul className="list-disc pl-5">{problems.map((p) => <li key={p}>{p}</li>)}</ul>
        </Alert>
      )}

      {result && <ResultTable result={result} />}

      <SaveModal open={saving} onOpenChange={setSaving} definition={toSend(def, dataset)} loaded={loaded?.isMine ? loaded : null}
        onSaved={(s) => { setLoaded(s); onSaved(); }} />
      <ConfirmModal open={deleting} onOpenChange={setDeleting} title={Msg.DeleteTitle} danger confirmLabel={Msg.DeleteConfirm}
        description={loaded ? Msg.DeleteText(loaded.name) : undefined}
        onConfirm={async () => {
          if (!loaded) return;
          await svc.deleteSaved(loaded.id);
          toast.success(Msg.Deleted);
          setLoaded(null);
          onSaved();
        }} />
    </div>
  );
}

function ResultTable({ result }: { result: ReportBuilderResult }) {
  return (
    <Card>
      <CardHeader title={Msg.Result} description={`${rowsText(result.rows.length, result.totalRows)} ${Msg.Covering(result.scopeLabel)}`} />
      {result.rows.length > 0 && (
        <div className="overflow-x-auto">
          <table className="w-full text-left text-sm">
            <thead className="border-b border-slate-200 text-xs text-slate-500 dark:border-slate-800">
              <tr>
                {result.columns.map((c) => (
                  <th key={c.key} scope="col" className={`whitespace-nowrap px-4 py-2 font-medium ${c.type === 'number' ? 'text-right' : ''}`}>{c.label}</th>
                ))}
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
              {result.rows.map((row, i) => (
                <tr key={i}>
                  {result.columns.map((c, j) => (
                    <td key={c.key} className={`whitespace-nowrap px-4 py-2 ${c.type === 'number' ? 'text-right tabular-nums' : ''}`}>{cellText(row[j], c.type)}</td>
                  ))}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </Card>
  );
}

function SaveModal({ open, onOpenChange, definition, loaded, onSaved }: {
  open: boolean; onOpenChange: (v: boolean) => void; definition: ReportDefinition; loaded: SavedReport | null; onSaved: (s: SavedReport) => void;
}) {
  const [name, setName] = useState('');
  const [shared, setShared] = useState(false);
  const [asNew, setAsNew] = useState(false);
  const [busy, setBusy] = useState(false);
  const [problem, setProblem] = useState<string | null>(null);

  useEffect(() => {
    if (!open) return;
    setName(loaded?.name ?? '');
    setShared(loaded?.isShared ?? false);
    setAsNew(!loaded);
    setProblem(null);
  }, [open, loaded]);

  const save = async () => {
    setBusy(true);
    setProblem(null);
    try {
      const body = { name, isShared: shared, definition };
      const saved = loaded && !asNew ? await svc.updateSaved(loaded.id, body) : await svc.save(body);
      toast.success(Msg.Saved);
      onSaved(saved);
      onOpenChange(false);
    } catch (e) {
      setProblem(problemsOf(e).join(' '));
    } finally {
      setBusy(false);
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={loaded && !asNew ? Msg.SaveChanges : Msg.SaveTitle} description={Msg.SaveIntro}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Cancel}</Button><Button loading={busy} onClick={save}>{Msg.Save}</Button></>}>
      <div className="space-y-4">
        {problem && <p role="alert" className="text-sm text-red-600">{problem}</p>}
        <Field label={Msg.Name} htmlFor="rb-name"><Input id="rb-name" maxLength={100} value={name} onChange={(e) => setName(e.target.value)} /></Field>
        <Checkbox id="rb-shared" label={Msg.Share} checked={shared} onChange={(e) => setShared(e.target.checked)} />
        {loaded && <Checkbox id="rb-asnew" label={Msg.SaveAsNew} checked={asNew} onChange={(e) => setAsNew(e.target.checked)} />}
      </div>
    </Modal>
  );
}
