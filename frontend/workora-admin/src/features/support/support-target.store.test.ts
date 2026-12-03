import { beforeEach, describe, expect, it } from 'vitest';
import { useSupportTargets } from './support-target.store';

beforeEach(() => useSupportTargets.setState({ targets: {} }));

describe('support targets', () => {
  it('keeps one reason per organization and the chosen company', () => {
    const s = useSupportTargets.getState();
    s.open({ tenantUuid: 't1', tenantName: 'Acme', reason: 'Ticket 42 payroll check' });
    s.open({ tenantUuid: 't2', tenantName: 'Beta', reason: 'Ticket 43 login issue' });
    useSupportTargets.getState().setCompany('t1', 'c9');
    expect(useSupportTargets.getState().targets.t1).toMatchObject({ reason: 'Ticket 42 payroll check', companyUuid: 'c9' });
    expect(useSupportTargets.getState().targets.t2?.companyUuid).toBeUndefined();
  });

  it('forgets the reason when the support view ends', () => {
    useSupportTargets.getState().open({ tenantUuid: 't1', tenantName: 'Acme', reason: 'Ticket 42 payroll check' });
    useSupportTargets.getState().close('t1');
    expect(useSupportTargets.getState().targets.t1).toBeUndefined();
    // Setting a company without an open support view does nothing.
    useSupportTargets.getState().setCompany('t1', 'c9');
    expect(useSupportTargets.getState().targets.t1).toBeUndefined();
  });

  it('stores reasons in sessionStorage only', () => {
    useSupportTargets.getState().open({ tenantUuid: 't1', tenantName: 'Acme', reason: 'Ticket 42 payroll check' });
    expect(sessionStorage.getItem('wka-support')).toContain('Ticket 42');
    expect(localStorage.getItem('wka-support')).toBeNull();
  });
});
