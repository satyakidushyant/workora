import { describe, expect, it } from 'vitest';
import { batches, readPunchFile, readPunchTime } from './punch-file';

const local = (y: number, m: number, d: number, h: number, min: number) =>
  new Date(y, m - 1, d, h, min).toISOString();

describe('readPunchTime', () => {
  it('reads year-first and day-first local times', () => {
    expect(new Date(readPunchTime('2027-03-02 09:05')!).toISOString()).toBe(local(2027, 3, 2, 9, 5));
    expect(new Date(readPunchTime('02/03/2027 18:10:30')!).toISOString()).toBe(new Date(2027, 2, 2, 18, 10, 30).toISOString());
    expect(new Date(readPunchTime('2-3-2027 7:00')!).toISOString()).toBe(local(2027, 3, 2, 7, 0));
  });

  it('keeps the moment of a time with an offset', () => {
    expect(new Date(readPunchTime('2027-03-02T09:05:00+05:30')!).toISOString()).toBe('2027-03-02T03:35:00.000Z');
    expect(new Date(readPunchTime('2027-03-02T03:35:00Z')!).toISOString()).toBe('2027-03-02T03:35:00.000Z');
  });

  it('refuses impossible and unknown times', () => {
    expect(readPunchTime('2027-02-30 09:00')).toBeNull();
    expect(readPunchTime('2027-03-02 25:00')).toBeNull();
    expect(readPunchTime('yesterday')).toBeNull();
    expect(readPunchTime('')).toBeNull();
  });
});

describe('readPunchFile', () => {
  it('skips a header and reads comma, semicolon and tab lines', () => {
    const { punches, errors } = readPunchFile('﻿Code,Time\r\nE1,2027-03-02 09:05\nE2;2027-03-02 09:10\n"E3"\t02/03/2027\t18:00\n\n');
    expect(errors).toEqual([]);
    expect(punches.map((p) => p.employeeCode)).toEqual(['E1', 'E2', 'E3']);
    expect(new Date(punches[2]!.punchedAt).toISOString()).toBe(local(2027, 3, 2, 18, 0));
  });

  it('names the lines it cannot read', () => {
    const { punches, errors } = readPunchFile('E1,2027-03-02 09:05\n,2027-03-02 09:06\nE2,soon');
    expect(punches).toHaveLength(1);
    expect(errors).toEqual(['Line 2: no employee code', 'Line 3: time "soon" not understood']);
  });
});

describe('batches', () => {
  it('splits into requests of at most the batch size', () => {
    expect(batches([1, 2, 3, 4, 5], 2)).toEqual([[1, 2], [3, 4], [5]]);
    expect(batches([], 2)).toEqual([]);
  });
});
