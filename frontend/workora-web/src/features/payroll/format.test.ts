import { describe, expect, it } from 'vitest';
import { wageText, componentErrorPath, componentValueText, currentSalary, disbursementCsv, estimatePay, formatMoney, hasFormula, lockedRuns, offCycleTotals, payDaysText, periodLabel } from './format';
import type { PayrollRun, SalaryAssignment } from './types';

describe('payroll format', () => {
  it('formats money and periods', () => {
    expect(formatMoney(123456.5)).toBe('1,23,456.50');
    expect(formatMoney(null)).toBe('—');
    expect(periodLabel(11, 2026)).toBe('November 2026');
  });

  it('estimates pay the same way as the server', () => {
    const pay = estimatePay(30000, [
      { type: 1, calculationType: 2, defaultValue: 40 },
      { type: 1, calculationType: 3, defaultValue: 10 },
      { type: 1, calculationType: 1, defaultValue: 1600 },
      { type: 2, calculationType: 2, defaultValue: 12 },
      { type: 2, calculationType: 1, defaultValue: 200 },
      { type: 2, calculationType: 3, defaultValue: 5 },
    ]);
    expect(pay).toEqual({ gross: 47960, deductions: 6198, net: 41762 });
    expect(estimatePay(1000, [{ type: 2, calculationType: 1, defaultValue: 5000 }]).net).toBe(0);
  });

  it('picks the salary in force, else the next one', () => {
    const a = (id: string, from: string, to: string | null) => ({ id, effectiveFrom: from, effectiveTo: to }) as SalaryAssignment;
    const history = [a('s-3', '2027-01-01', null), a('s-2', '2026-04-01', '2026-12-31'), a('s-1', '2025-01-01', '2026-03-31')];
    expect(currentSalary(history, '2026-12-03')?.id).toBe('s-2');
    expect(currentSalary(history, '2027-02-01')?.id).toBe('s-3');
    expect(currentSalary([a('s-9', '2027-01-01', null)], '2026-12-03')?.id).toBe('s-9');
    expect(currentSalary([], '2026-12-03')).toBeNull();
  });

  it('builds a CSV and quotes awkward values', () => {
    const csv = disbursementCsv({
      payrollRunId: 'r-1', periodMonth: 11, periodYear: 2026, totalAmount: 10, missingBankDetails: 1,
      rows: [
        { employeeCode: 'E1', employeeName: 'Rao, Asha', amount: 10, accountHolderName: 'A "R"', bankName: 'HDFC', accountNumber: '0012', branchCode: null },
      ],
    });
    expect(csv.split('\r\n')[1]).toBe('E1,"Rao, Asha",10.00,"A ""R""",HDFC,0012,');
  });

  it('describes the days paid and lost', () => {
    expect(payDaysText(28.5, 1.5)).toBe('28.5 days paid · 1.5 days loss of pay');
    expect(payDaysText(30, 0)).toBe('30 days paid');
    expect(payDaysText(29, 1)).toBe('29 days paid · 1 day loss of pay');
    expect(payDaysText(null, null)).toBeNull();
    expect(payDaysText(undefined, 2)).toBeNull();
  });

  it('totals off-cycle adjustments per employee', () => {
    const t = offCycleTotals([
      { employeeId: 'e-1', type: 1, amount: 2000 }, { employeeId: 'e-1', type: 2, amount: 500 },
      { employeeId: 'e-2', type: 1, amount: 100 }, { employeeId: 'e-2', type: 2, amount: 300 }, { employeeId: '', type: 1, amount: 9 },
    ]);
    expect(t).toEqual({ paid: 2100, recovered: 800, net: 1300, employees: 2, belowZero: ['e-2'] });
    expect(offCycleTotals([{ employeeId: 'e-3', type: 1, amount: Number.NaN }]).net).toBe(0);
  });

  it('offers approved or paid regular runs to correct, newest first', () => {
    const run = (id: string, month: number, year: number, status: 1 | 2 | 3 | 4 | 5, runType: 1 | 2 = 1) =>
      ({ id, periodMonth: month, periodYear: year, status, runType }) as PayrollRun;
    const out = lockedRuns([run('r-1', 1, 2027, 3), run('r-2', 2, 2027, 2), run('r-3', 12, 2026, 4), run('r-4', 3, 2027, 3, 2), run('r-5', 3, 2027, 5)]);
    expect(out.map((r) => r.id)).toEqual(['r-1', 'r-3']);
  });
});

describe('formula lines', () => {
  it('describes a line by how it is worked out', () => {
    expect(componentValueText({ calculationType: 2, defaultValue: 40, formula: null })).toBe('40% of basic');
    expect(componentValueText({ calculationType: 4, defaultValue: 0, formula: 'MIN(BASIC * 0.12, 1800)' })).toBe('MIN(BASIC * 0.12, 1800)');
  });

  it('knows when only the server can work the example out', () => {
    expect(hasFormula([{ calculationType: 1 }, { calculationType: 2 }])).toBe(false);
    expect(hasFormula([{ calculationType: 4 }])).toBe(true);
  });

  it('leaves formula lines out of the local estimate', () => {
    expect(estimatePay(30000, [{ type: 1, calculationType: 4, defaultValue: 0 }, { type: 2, calculationType: 4, defaultValue: 0 }]))
      .toEqual({ gross: 30000, deductions: 0, net: 30000 });
  });

  it('maps server line errors onto the form', () => {
    expect(componentErrorPath('Components[2].Formula')).toBe('components.2.formula');
    expect(componentErrorPath('components[0].DefaultValue')).toBe('components.0.defaultValue');
    expect(componentErrorPath('Name')).toBeNull();
    expect(componentErrorPath(null)).toBeNull();
  });
});

describe('wageText', () => {
  it('names the statutory wages an earning counts towards', () => {
    expect(wageText({ type: 1, isPfWage: true, isEsiWage: true })).toBe('PF and ESI wages');
    expect(wageText({ type: 1, isPfWage: true, isEsiWage: false })).toBe('PF wages');
    expect(wageText({ type: 1, isPfWage: false, isEsiWage: true })).toBe('ESI wages');
    expect(wageText({ type: 1, isPfWage: false, isEsiWage: false })).toBeNull();
    expect(wageText({ type: 2, isPfWage: true, isEsiWage: true })).toBeNull();
  });
});
