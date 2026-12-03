import { describe, expect, it } from 'vitest';
import { assetSchema, assignSchema, returnSchema } from './asset.schema';

describe('asset schemas', () => {
  const ok = { name: 'MacBook', assetTag: 'LAP-001', category: 'Laptop' };

  it('accepts a minimal asset and checks the tag', () => {
    expect(assetSchema.safeParse(ok).success).toBe(true);
    expect(assetSchema.safeParse({ ...ok, assetTag: 'IT/2026/7', purchaseCost: 1200, serialNumber: '' }).success).toBe(true);
    expect(assetSchema.safeParse({ ...ok, assetTag: 'has space' }).success).toBe(false);
    expect(assetSchema.safeParse({ ...ok, purchaseCost: -1 }).success).toBe(false);
  });

  it('needs an employee to assign', () => {
    expect(assignSchema.safeParse({ assignedDate: '2026-12-01' }).success).toBe(false);
    expect(assignSchema.safeParse({ employeeId: 3, assignedDate: '2026-12-01' }).success).toBe(true);
  });

  it('needs a note when returning for repair', () => {
    expect(returnSchema.safeParse({ returnedDate: '2026-12-01', needsRepair: true, condition: '' }).success).toBe(false);
    expect(returnSchema.safeParse({ returnedDate: '2026-12-01', needsRepair: true, condition: 'Cracked' }).success).toBe(true);
    expect(returnSchema.safeParse({ returnedDate: '2026-12-01', needsRepair: false }).success).toBe(true);
  });
});
