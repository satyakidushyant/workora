import { describe, expect, it } from 'vitest';
import { isUuid } from './ids';

describe('isUuid', () => {
  it('accepts uuids only', () => {
    expect(isUuid('4b3dc240-2f7f-4788-8f5c-1805306d17f3')).toBe(true);
    expect(isUuid('4B3DC240-2F7F-4788-8F5C-1805306D17F3')).toBe(true);
    for (const v of ['5', '', 'undefined', '../4b3dc240-2f7f-4788-8f5c-1805306d17f3', '4b3dc240-2f7f-4788-8f5c-1805306d17f3/x', null, undefined]) expect(isUuid(v)).toBe(false);
  });
});
