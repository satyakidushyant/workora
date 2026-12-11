import { describe, expect, it } from 'vitest';
import { byMonth, nextHoliday, parseImport, policyBranchesText, weeklyDaysProblem, weeklyOffText } from './format';
import type { Holiday } from './types';

const h = (n: number, date: string, name = `H${n}`): Holiday => ({ id: `h-${n}`, name, date, type: 1, branchId: null, branchName: null, description: null });

describe('byMonth', () => {
  it('groups by month in date order', () => {
    expect(byMonth([h(1, '2027-03-22'), h(2, '2027-01-26'), h(3, '2027-01-14')]).map(([m, list]) => [m, list.map((x) => x.id)]))
      .toEqual([['January', ['h-3', 'h-2']], ['March', ['h-1']]]);
  });
});

describe('weeklyOffText', () => {
  it('reads Monday first', () => {
    expect(weeklyOffText({ days: [0], alternateSaturdays: false })).toBe('Sunday');
    expect(weeklyOffText({ days: [0, 6], alternateSaturdays: false })).toBe('Saturday and Sunday');
    expect(weeklyOffText({ days: [0, 5, 6], alternateSaturdays: false })).toBe('Friday, Saturday and Sunday');
    expect(weeklyOffText({ days: [0], alternateSaturdays: true })).toBe('Sunday, and the 2nd and 4th Saturday');
  });
});

describe('nextHoliday', () => {
  it('is the first one from today', () => {
    expect(nextHoliday([h(1, '2027-03-22'), h(2, '2027-01-26')], '2027-01-26')?.id).toBe('h-2');
    expect(nextHoliday([h(1, '2027-03-22')], '2027-04-01')).toBeNull();
  });
});

describe('parseImport', () => {
  it('reads dates, names and kinds and reports bad lines', () => {
    const r = parseImport('2027-01-26, Republic Day\n\n26/03/2027\tGood Friday\n2027-11-08, Diwali, optional\n2027-02-30, Nope\njust text');
    expect(r.items).toEqual([
      { date: '2027-01-26', name: 'Republic Day', type: 1 },
      { date: '2027-03-26', name: 'Good Friday', type: 1 },
      { date: '2027-11-08', name: 'Diwali', type: 2 },
    ]);
    expect(r.errors).toHaveLength(2);
    expect(r.errors[0]).toContain('Line 5');
  });
  it('keeps commas inside a name', () => {
    expect(parseImport('2027-08-15, Independence Day, India').items[0]?.name).toBe('Independence Day, India');
  });
});

describe('weekly-off policies', () => {
  it('lists branches by name', () => {
    expect(policyBranchesText([{ name: 'Pune' }, { name: 'Mumbai' }])).toBe('Mumbai, Pune');
    expect(policyBranchesText([])).toBe('No branches yet');
  });

  it('needs at least one day off and one working day', () => {
    expect(weeklyDaysProblem([])).toBe('Choose at least one day.');
    expect(weeklyDaysProblem([0, 1, 2, 3, 4, 5, 6])).toBe('At least one day a week must be a working day.');
    expect(weeklyDaysProblem([0, 6])).toBeNull();
  });
});
