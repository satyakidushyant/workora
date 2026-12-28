import { describe, expect, it } from 'vitest';
import { assetSchema, assignSchema, repairedSchema, returnSchema, sendToRepairSchema } from './asset.schema';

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
    expect(assignSchema.safeParse({ employeeId: '4b3dc240-2f7f-4788-8f5c-1805306d17f3', assignedDate: '2026-12-01' }).success).toBe(true);
  });

  it('needs a note when returning for repair', () => {
    expect(returnSchema.safeParse({ returnedDate: '2026-12-01', needsRepair: true, condition: '' }).success).toBe(false);
    expect(returnSchema.safeParse({ returnedDate: '2026-12-01', needsRepair: true, condition: 'Cracked' }).success).toBe(true);
    expect(returnSchema.safeParse({ returnedDate: '2026-12-01', needsRepair: false }).success).toBe(true);
  });

  it('sending for repair needs a day and what is wrong', () => {
    expect(sendToRepairSchema.safeParse({ sentDate: '2026-11-01', issue: 'Fan noise' }).success).toBe(true);
    expect(sendToRepairSchema.safeParse({ sentDate: '2026-11-01', issue: '  ' }).success).toBe(false);
    expect(sendToRepairSchema.safeParse({ sentDate: '', issue: 'Fan noise' }).success).toBe(false);
    expect(sendToRepairSchema.safeParse({ sentDate: '2026-11-01', issue: 'Fan', vendor: 'x'.repeat(151) }).success).toBe(false);
  });

  it('coming back takes an optional cost that cannot be negative', () => {
    expect(repairedSchema.safeParse({ returnedDate: '2026-11-03' }).success).toBe(true);
    expect(repairedSchema.safeParse({ returnedDate: '2026-11-03', cost: 4500, vendor: 'iCare', notes: 'New battery' }).success).toBe(true);
    expect(repairedSchema.safeParse({ returnedDate: '2026-11-03', cost: -1 }).success).toBe(false);
    expect(repairedSchema.safeParse({ returnedDate: '2026-11-03', cost: 100_000_001 }).success).toBe(false);
  });
});
