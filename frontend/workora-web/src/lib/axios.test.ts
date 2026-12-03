import { AxiosError, AxiosHeaders, type AxiosAdapter, type InternalAxiosRequestConfig } from 'axios';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { useSessionStore } from '@/store/session.store';
import { useSupportModeStore } from '@/store/support-mode.store';
import { useToastStore } from '@/store/toast.store';
import { registerNavigator } from '@/lib/navigation';
import { ApiError } from '@/lib/api-error';
import { api } from './axios';

type Reply = { status: number; body?: unknown };

/** Fake transport: answers each call with the next reply and records the request. */
function transport(...replies: Reply[]) {
  const seen: InternalAxiosRequestConfig[] = [];
  const adapter: AxiosAdapter = async (config) => {
    seen.push(config);
    const reply = replies.shift() ?? { status: 200, body: { isSuccess: true, data: null } };
    const response = { data: reply.body, status: reply.status, statusText: '', headers: {}, config };
    if (reply.status >= 400) throw new AxiosError('fail', 'ERR', config, null, response);
    return response;
  };
  api.defaults.adapter = adapter;
  return seen;
}

const header = (c: InternalAxiosRequestConfig | undefined, name: string) => AxiosHeaders.from(c?.headers ?? {}).get(name);

beforeEach(() => {
  useSessionStore.getState().clear();
  useSupportModeStore.getState().exit();
  useToastStore.setState({ toasts: [] });
});
afterEach(() => vi.restoreAllMocks());

describe('axios instance', () => {
  it('sends the bearer token, and support headers only in support mode', async () => {
    useSessionStore.getState().setToken('tok');
    const seen = transport({ status: 200, body: {} }, { status: 200, body: {} });
    await api.get('/api/v1/employees');
    expect(header(seen[0], 'Authorization')).toBe('Bearer tok');
    expect(header(seen[0], 'X-Tenant-Id')).toBeFalsy();

    useSupportModeStore.getState().enter({ tenantUuid: 'tenant-1', tenantName: 'Acme', reason: 'Ticket 42 payroll check' });
    await api.get('/api/v1/employees');
    expect(header(seen[1], 'X-Tenant-Id')).toBe('tenant-1');
    expect(header(seen[1], 'X-Support-Reason')).toBe('Ticket 42 payroll check');
  });

  it('refreshes once on 401 and replays the request', async () => {
    useSessionStore.getState().setToken('old');
    const seen = transport(
      { status: 401, body: { isSuccess: false, message: 'expired' } },
      { status: 200, body: { isSuccess: true, data: { accessToken: 'new' } } },
      { status: 200, body: { isSuccess: true, data: 'ok' } },
    );
    const res = await api.get('/api/v1/employees');
    expect(res.data.data).toBe('ok');
    expect(seen[1]?.url).toBe('/api/session/refresh');
    expect(header(seen[2], 'Authorization')).toBe('Bearer new');
  });

  it('maps 402 to the read-only notice', async () => {
    transport({ status: 402, body: { isSuccess: false, message: 'expired', errorCode: 'SUBSCRIPTION_EXPIRED' } });
    await expect(api.post('/api/v1/employees', {})).rejects.toBeInstanceOf(ApiError);
    expect(useSessionStore.getState().readOnlyNotice).toBe(true);
    expect(useToastStore.getState().toasts[0]?.tone).toBe('warning');
  });

  it('sends MODULE_NOT_LICENSED to the not-licensed page', async () => {
    const go = vi.fn();
    registerNavigator(go);
    transport({ status: 403, body: { isSuccess: false, message: 'no', errorCode: 'MODULE_NOT_LICENSED' } });
    await expect(api.get('/api/v1/payroll')).rejects.toMatchObject({ status: 403, errorCode: 'MODULE_NOT_LICENSED' });
    expect(go).toHaveBeenCalledWith('/app/not-licensed');
  });

  it('keeps field errors and skips toasts for silent calls', async () => {
    transport({ status: 400, body: { isSuccess: false, message: 'Invalid', errors: [{ field: 'Email', message: 'Taken' }] } });
    const error = await api.post('/api/v1/employees', {}, { silent: true }).catch((e) => e);
    expect(error).toBeInstanceOf(ApiError);
    expect(error.fieldErrors).toEqual([{ field: 'Email', message: 'Taken' }]);
    expect(useToastStore.getState().toasts).toHaveLength(0);
  });
});
