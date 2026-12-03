import type { EmploymentHistory, Lookup } from './types';

/** "Engineering → Sales" for the parts of a history entry that changed. */
export function historyChanges(h: EmploymentHistory, names: { departments?: Lookup[]; designations?: Lookup[]; branches?: Lookup[] }) {
  const name = (list: Lookup[] | undefined, id: number | null) => (id == null ? '—' : list?.find((l) => l.id === id)?.name ?? `#${id}`);
  const parts: string[] = [];
  const pairs: [string, Lookup[] | undefined, number | null, number | null][] = [
    ['Department', names.departments, h.previousDepartmentId, h.newDepartmentId],
    ['Designation', names.designations, h.previousDesignationId, h.newDesignationId],
    ['Branch', names.branches, h.previousBranchId, h.newBranchId],
  ];
  for (const [label, list, from, to] of pairs) {
    if (from !== to) parts.push(`${label}: ${name(list, from)} → ${name(list, to)}`);
  }
  return parts;
}
