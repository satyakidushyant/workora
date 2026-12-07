import { describe, expect, it } from 'vitest';
import { accrualSummary, creditText, encashText, encashmentActions, encashmentState, estimateDays, formatDays, formatLeaveRange, leaveTone, leaveYearChoices, leaveYearName, leaveYearOf } from './format';

describe('leave format', () => {
  it('formats day counts', () => {
    expect(formatDays(1)).toBe('1 day');
    expect(formatDays(0.5)).toBe('0.5 day');
    expect(formatDays(2.5)).toBe('2.5 days');
    expect(formatDays(3)).toBe('3 days');
  });

  it('formats ranges compactly', () => {
    expect(formatLeaveRange('2026-12-07', '2026-12-07')).toBe('07 Dec 2026');
    expect(formatLeaveRange('2026-12-07', '2026-12-09')).toBe('07 – 09 Dec 2026');
    expect(formatLeaveRange('2026-11-30', '2026-12-02')).toBe('30 Nov – 02 Dec 2026');
    expect(formatLeaveRange('2026-12-31', '2027-01-01')).toBe('31 Dec 2026 – 01 Jan 2027');
  });

  it('estimates days', () => {
    expect(estimateDays('2026-12-07', '2026-12-09', false)).toBe(3);
    expect(estimateDays('2026-12-07', '2026-12-07', true)).toBe(0.5);
    expect(estimateDays('2026-12-09', '2026-12-07', false)).toBe(0);
    expect(estimateDays('', '2026-12-07', false)).toBe(0);
  });

  it('colours statuses', () => {
    expect(leaveTone(1)).toBe('warning');
    expect(leaveTone(3)).toBe('success');
    expect(leaveTone(4)).toBe('danger');
  });

  it('describes how leave is credited and what a run did', () => {
    expect(creditText(1, 0)).toBe('Yearly');
    expect(creditText(2, 5)).toBe('Monthly · carries up to 5 days');
    expect(accrualSummary({ year: 2027, balancesCredited: 0, daysCredited: 0, balancesCarried: 0, daysCarried: 0 })).toBe('Everything was already credited; nothing changed.');
    expect(accrualSummary({ year: 2027, balancesCredited: 2, daysCredited: 2, balancesCarried: 1, daysCarried: 4.5 }))
      .toBe('2 days credited to 2 balances; 4.5 days carried into 2027 for 1 balance.');
  });

  it('describes encashment settings, states and actions', () => {
    expect(encashText({ isEncashable: false, encashMaxDaysPerYear: 0, encashMinBalance: 0 })).toBeNull();
    expect(encashText({ isEncashable: true, encashMaxDaysPerYear: 10, encashMinBalance: 5 })).toBe('Encash up to 10 days a year, keeping 5 days');
    expect(encashText({ isEncashable: true, encashMaxDaysPerYear: 1, encashMinBalance: 0 })).toBe('Encash up to 1 day a year');
    expect(encashmentState({ status: 2, paidAmount: null })).toEqual({ label: 'Approved, to be paid', tone: 'info' });
    expect(encashmentState({ status: 2, paidAmount: 6000 })).toEqual({ label: 'Paid', tone: 'success' });
    expect(encashmentState({ status: 1, paidAmount: null }).tone).toBe('warning');
    expect(encashmentState({ status: 4, paidAmount: null }).label).toBe('Withdrawn');
    expect(encashmentActions({ canApprove: true, canReject: true, canCancel: false })).toEqual(['reject', 'approve']);
    expect(encashmentActions({ canApprove: false, canReject: false, canCancel: true })).toEqual(['cancel']);
  });
});

describe('leave years', () => {
  it('follows the month leave years start in', () => {
    expect(leaveYearOf('2027-02-10', 1)).toBe(2027);
    expect(leaveYearOf('2027-02-10', 4)).toBe(2026);
    expect(leaveYearOf('2027-04-01', 4)).toBe(2027);
    expect(leaveYearName(2026, 1)).toBe('2026');
    expect(leaveYearName(2026, 4)).toBe('2026-27');
    expect(leaveYearName(2099, 4)).toBe('2099-00');
    expect(leaveYearChoices('2027-02-10', 4).map((c) => c.label)).toEqual(['2025-26', '2026-27', '2027-28']);
    expect(leaveYearChoices('2027-02-10', 1).map((c) => c.value)).toEqual([2026, 2027, 2028]);
  });
});
