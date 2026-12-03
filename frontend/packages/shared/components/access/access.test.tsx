import { render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import { useSessionStore } from '../../store/session.store';
import type { Me } from '../../types/me';
import { Can, HasModule, RequireModule, RequirePermission } from './access';

const me = (over: Partial<Me> = {}): Me => ({
  id: 'u1', email: 'hr@acme.test', firstName: 'Asha', lastName: 'Rao', employeeId: null,
  roles: ['HR'], permissions: ['employees.view'], userType: 'tenant',
  tenant: { uuid: 't1', code: 'ACME', name: 'Acme', status: 'Active' },
  activeCompany: { uuid: 'c1', code: 'ACME', name: 'Acme India', isDefault: true }, companies: [],
  supportMode: false, supportWriteAllowed: false, modules: ['EMPLOYEE'], subscription: null, ...over,
});

afterEach(() => useSessionStore.getState().clear());

describe('access components', () => {
  it('Can shows children only with every permission', () => {
    useSessionStore.getState().setSession('t', me());
    render(<><span><Can permission="employees.view">view</Can></span><span><Can permission={["employees.view", "employees.create"]} fallback="no">create</Can></span></>);
    expect(screen.getByText('view')).toBeInTheDocument();
    expect(screen.queryByText('create')).toBeNull();
    expect(screen.getByText('no')).toBeInTheDocument();
  });

  it('Can with anyOf needs one of the permissions', () => {
    useSessionStore.getState().setSession('t', me());
    render(<Can anyOf={['payroll.view', 'employees.view']}>either</Can>);
    expect(screen.getByText('either')).toBeInTheDocument();
  });

  it('HasModule and RequireModule follow the licensed modules', () => {
    useSessionStore.getState().setSession('t', me());
    render(<><HasModule module="EMPLOYEE">emp</HasModule><RequireModule module="PAYROLL">payroll page</RequireModule></>);
    expect(screen.getByText('emp')).toBeInTheDocument();
    expect(screen.queryByText('payroll page')).toBeNull();
    expect(screen.getByText(/isn't part of your plan/)).toBeInTheDocument();
  });

  it('RequirePermission shows the forbidden view without the permission', () => {
    useSessionStore.getState().setSession('t', me({ permissions: [] }));
    render(<RequirePermission permission="employees.view">list</RequirePermission>);
    expect(screen.queryByText('list')).toBeNull();
    expect(screen.getByText(/don't have access/)).toBeInTheDocument();
  });

  it('shows nothing before the session is loaded', () => {
    render(<Can permission="employees.view">view</Can>);
    expect(screen.queryByText('view')).toBeNull();
  });
});
