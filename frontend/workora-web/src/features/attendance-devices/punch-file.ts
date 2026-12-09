import { format, isValid, parseISO } from 'date-fns';
import { DeviceMessages as Msg } from './messages';
import type { DevicePunch } from './types';

/** Most punches one file may hold; they are sent 1,000 at a time. */
export const MaxFilePunches = 20_000;
export const BatchSize = 1_000;

const withOffset = /^\d{4}-\d{2}-\d{2}T\d{1,2}:\d{2}(:\d{2}(\.\d+)?)?(Z|[+-]\d{2}:?\d{2})$/i;
const yearFirst = /^(\d{4})-(\d{1,2})-(\d{1,2})[ T](\d{1,2}):(\d{2})(?::(\d{2}))?$/;
const dayFirst = /^(\d{1,2})[/.-](\d{1,2})[/.-](\d{4})[ T](\d{1,2}):(\d{2})(?::(\d{2}))?$/;

/** A moment from a punch file as "2027-03-02T09:05:00+05:30", or null. Times without an offset are this browser's local time. */
export function readPunchTime(value: string): string | null {
  const text = value.trim();
  if (withOffset.test(text)) {
    const d = parseISO(text);
    return isValid(d) ? format(d, "yyyy-MM-dd'T'HH:mm:ssxxx") : null;
  }

  let parts: number[] | null = null;
  const y = yearFirst.exec(text);
  if (y) parts = [+y[1]!, +y[2]!, +y[3]!, +y[4]!, +y[5]!, +(y[6] ?? 0)];
  const d = dayFirst.exec(text);
  if (d) parts = [+d[3]!, +d[2]!, +d[1]!, +d[4]!, +d[5]!, +(d[6] ?? 0)];
  if (!parts) return null;

  const [year, month, day, hour, minute, second] = parts as [number, number, number, number, number, number];
  const local = new Date(year, month - 1, day, hour, minute, second);
  if (local.getFullYear() !== year || local.getMonth() !== month - 1 || local.getDate() !== day || hour > 23 || minute > 59 || second > 59) return null;
  return format(local, "yyyy-MM-dd'T'HH:mm:ssxxx");
}

/** Reads a punch file: one "code, time" per line. Returns the punches, or the lines that could not be read. */
export function readPunchFile(text: string): { punches: DevicePunch[]; errors: string[] } {
  const punches: DevicePunch[] = [];
  const errors: string[] = [];
  const lines = text.replace(/^﻿/, '').split(/\r?\n/);
  lines.forEach((raw, index) => {
    const line = raw.trim();
    if (!line) return;
    const cells = line.split(/[,;\t]/).map((c) => c.trim().replace(/^"(.*)"$/, '$1').trim());
    const code = cells[0] ?? '';
    const when = cells.slice(1).filter(Boolean).join(' ');
    const at = readPunchTime(when);
    if (index === 0 && !at && /[a-z]/i.test(when)) return; // a header line
    if (!code) errors.push(Msg.Line(index + 1, Msg.NoCode));
    else if (!at) errors.push(Msg.Line(index + 1, Msg.BadTime(when)));
    else punches.push({ employeeCode: code, punchedAt: at });
  });
  return { punches, errors };
}

/** Splits punches into batches the server takes in one request. */
export function batches<T>(items: T[], size = BatchSize): T[][] {
  const out: T[][] = [];
  for (let i = 0; i < items.length; i += size) out.push(items.slice(i, i + size));
  return out;
}
