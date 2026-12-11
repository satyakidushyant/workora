import type { EmploymentHistory, Lookup } from './types';

/** "Engineering → Sales" for the parts of a history entry that changed. */
export function historyChanges(h: EmploymentHistory, names: { departments?: Lookup[]; designations?: Lookup[]; branches?: Lookup[] }) {
  // Ids are uuids (FR-AC.17): one that is no longer listed is not worth showing.
  const name = (list: Lookup[] | undefined, id: string | null) => (id == null ? '—' : list?.find((l) => l.id === id)?.name ?? 'a removed record');
  const parts: string[] = [];
  const pairs: [string, Lookup[] | undefined, string | null, string | null][] = [
    ['Department', names.departments, h.previousDepartmentId, h.newDepartmentId],
    ['Designation', names.designations, h.previousDesignationId, h.newDesignationId],
    ['Branch', names.branches, h.previousBranchId, h.newBranchId],
  ];
  for (const [label, list, from, to] of pairs) {
    if (from !== to) parts.push(`${label}: ${name(list, from)} → ${name(list, to)}`);
  }
  return parts;
}
