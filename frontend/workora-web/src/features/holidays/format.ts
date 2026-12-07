import { format, parseISO } from 'date-fns';
import { DayNames, HolidayMessages as Msg } from './messages';
import { HolidayType, type Holiday, type HolidayTypeCode, type WeeklyOff } from './types';

/** Holidays grouped by month, in date order: [["January", [...]], ...]. */
export function byMonth(holidays: Holiday[]): [string, Holiday[]][] {
  const groups = new Map<string, Holiday[]>();
  for (const h of [...holidays].sort((a, b) => a.date.localeCompare(b.date) || a.name.localeCompare(b.name))) {
    const month = format(parseISO(h.date), 'MMMM');
    groups.set(month, [...(groups.get(month) ?? []), h]);
  }
  return [...groups.entries()];
}

/** "Sunday", "Saturday and Sunday", "Sunday, and the 2nd and 4th Saturday" — Monday first. */
export function weeklyOffText(w: WeeklyOff): string {
  const days = [...w.days].sort((a, b) => ((a + 6) % 7) - ((b + 6) % 7)).map((d) => DayNames[d] ?? '');
  const list = days.length <= 1 ? days.join('') : `${days.slice(0, -1).join(', ')} and ${days[days.length - 1]}`;
  return w.alternateSaturdays ? `${list}, and the 2nd and 4th Saturday` : list;
}

/** The first holiday on or after today, if any. */
export function nextHoliday(holidays: Holiday[], today: string): Holiday | null {
  return [...holidays].sort((a, b) => a.date.localeCompare(b.date)).find((h) => h.date >= today) ?? null;
}

export interface ParsedImport {
  items: { date: string; name: string; type: HolidayTypeCode }[];
  errors: string[];
}

const kinds: Record<string, HolidayTypeCode> = { public: HolidayType.Public, optional: HolidayType.Optional, company: HolidayType.Company };

function isoDate(text: string): string | null {
  let y: number, m: number, d: number;
  let match = /^(\d{4})-(\d{1,2})-(\d{1,2})$/.exec(text);
  if (match) [y, m, d] = [Number(match[1]), Number(match[2]), Number(match[3])];
  else if ((match = /^(\d{1,2})[/.-](\d{1,2})[/.-](\d{4})$/.exec(text))) [d, m, y] = [Number(match[1]), Number(match[2]), Number(match[3])];
  else return null;
  const date = new Date(Date.UTC(y, m - 1, d));
  if (date.getUTCFullYear() !== y || date.getUTCMonth() !== m - 1 || date.getUTCDate() !== d) return null;
  return `${y}-${String(m).padStart(2, '0')}-${String(d).padStart(2, '0')}`;
}

/** Reads pasted lines "date, name[, kind]" (comma or tab); blank lines are ignored. */
export function parseImport(text: string): ParsedImport {
  const items: ParsedImport['items'] = [];
  const errors: string[] = [];
  text.split(/\r?\n/).forEach((raw, i) => {
    const line = raw.trim();
    if (!line) return;
    const parts = line.split(/\t|,/).map((p) => p.trim());
    const date = isoDate(parts[0] ?? '');
    const last = parts.length > 2 ? kinds[(parts[parts.length - 1] ?? '').toLowerCase()] : undefined;
    const name = (last ? parts.slice(1, -1) : parts.slice(1)).join(', ').trim();
    if (!date || !name) errors.push(Msg.ImportLineError(i + 1, line));
    else items.push({ date, name, type: last ?? HolidayType.Public });
  });
  return { items, errors };
}

/** "Mumbai, Pune" for a policy's branches by name, or a note when it has none. */
export function policyBranchesText(branches: { name: string }[]): string {
  return branches.length === 0 ? Msg.NoBranches : branches.map((b) => b.name).sort((a, b) => a.localeCompare(b)).join(', ');
}

/** What the days-off picker would refuse, or null. */
export function weeklyDaysProblem(days: number[]): string | null {
  return days.length === 0 ? Msg.ChooseOneDay : days.length === 7 ? Msg.NotEveryDay : null;
}
