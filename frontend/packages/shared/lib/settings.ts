import { SettingMessages as Msg } from '../constants/messages';
import type { CompanySetting, CompanySettingValue } from '../types/settings';

/** Indian digit grouping, as the API writes amounts: 5,00,000 and 1,500.5. */
export function amount(n: number): string {
  return n.toLocaleString('en-IN', { maximumFractionDigits: 2 });
}

/** A value with its unit: ₹5,00,000, 60 days, 2 × hourly basic; a switch is On or Off; 0 of a setting with a zero text is that text. */
export function valueText(s: Pick<CompanySetting, 'unit' | 'isSwitch' | 'zeroText'>, n: number): string {
  if (s.isSwitch) return n === 1 ? Msg.On : Msg.Off;
  if (n === 0 && s.zeroText) return s.zeroText;
  return s.unit === '₹' ? `₹${amount(n)}` : `${amount(n)} ${s.unit}`;
}

/** The problem with what was typed for a setting, or null — the same rules the API checks. */
export function draftProblem(s: CompanySetting, text: string): string | null {
  if (text.trim() === '') return Msg.EnterValue;
  const n = Number(text);
  if (!Number.isFinite(n)) return Msg.EnterValue;
  if (n === 0 && s.zeroText) return null;
  if (s.wholeNumber && !Number.isInteger(n)) return Msg.WholeNumber;
  if (n < s.min || n > s.max) {
    return s.zeroText ? Msg.OutOfRangeOrZero(s.zeroText.toLowerCase(), amount(s.min), amount(s.max)) : Msg.OutOfRange(amount(s.min), amount(s.max));
  }
  return null;
}

/**
 * The values to send: only settings whose draft differs from what is stored.
 * A draft equal to the usual value goes back to the default (null), so the setting follows the usual value again.
 */
export function changedValues(items: CompanySetting[], drafts: Record<string, string>): CompanySettingValue[] {
  const out: CompanySettingValue[] = [];
  for (const s of items) {
    const text = drafts[s.key];
    if (text === undefined) continue;
    const n = Number(text);
    if (n === s.value && !(s.isDefault === false && n === s.defaultValue)) continue;
    out.push({ key: s.key, value: n === s.defaultValue ? null : n });
  }
  return out;
}

/** The allowed values in words: "From 1 to 4", or "0 (off), or from 0.5 to 12". */
export function rangeText(s: Pick<CompanySetting, 'min' | 'max' | 'zeroText'>): string {
  const range = Msg.Range(amount(s.min), amount(s.max));
  return s.zeroText ? Msg.ZeroOr(s.zeroText.toLowerCase(), range.toLowerCase()) : range;
}
