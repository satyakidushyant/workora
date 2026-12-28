import type { BadgeTone } from '@workora/shared/components/ui/badge';
import type { DeclarationStatusCode, StatutoryFile, TaxProofStatusCode } from './types';

export const PROOF_MAX_BYTES = 5 * 1024 * 1024;
export const PROOF_ACCEPT = '.pdf,.jpg,.jpeg,.png';
const PROOF_EXTENSIONS = ['pdf', 'jpg', 'jpeg', 'png'];

/** "2026-27" for the tax year that starts in April 2026. */
export function financialYearLabel(start: number): string {
  return `${start}-${String((start + 1) % 100).padStart(2, '0')}`;
}

/** The first tax year whose tax form can be downloaded; earlier years had other tax rates. */
export const TAX_FORM_FROM = 2025;

/** The salary tax certificate of a year: Form 130 took over from Form 16 in 2026-27. */
export function taxFormName(start: number): string {
  return start >= 2026 ? 'Form 130' : 'Form 16';
}

/** The tax year (April to March) that a yyyy-MM-dd date falls in. */
export function financialYearOf(date: string): number {
  const y = Number(date.slice(0, 4));
  const m = Number(date.slice(5, 7));
  return m >= 4 ? y : y - 1;
}

/** The month before a yyyy-MM value. */
export function previousMonth(value: string): string {
  const y = Number(value.slice(0, 4));
  const m = Number(value.slice(5, 7));
  return m === 1 ? `${y - 1}-12` : `${y}-${String(m - 1).padStart(2, '0')}`;
}

/** Tax years to offer in a picker: next year, this year and a few before, newest first. */
export function financialYearOptions(current: number, back = 4): number[] {
  return Array.from({ length: back + 2 }, (_, i) => current + 1 - i);
}

/** Why a proof file cannot be sent, or null when it is fine. */
export function proofProblem(file: { name: string; size: number } | null | undefined): string | null {
  if (!file) return 'Choose the proof file';
  const ext = file.name.split('.').pop()?.toLowerCase() ?? '';
  if (!PROOF_EXTENSIONS.includes(ext)) return 'Upload a PDF, JPG or PNG file';
  if (file.size === 0) return 'The file is empty';
  if (file.size > PROOF_MAX_BYTES) return 'The file can be at most 5 MB';
  return null;
}

export function proofTone(status: TaxProofStatusCode): BadgeTone {
  return status === 2 ? 'success' : status === 3 ? 'danger' : 'warning';
}

export function declarationTone(status: DeclarationStatusCode): BadgeTone {
  return status === 2 ? 'success' : status === 3 ? 'danger' : 'warning';
}

/** Decodes a base64 file from the API into its text. */
export function decodeFile(file: StatutoryFile): string {
  const bytes = Uint8Array.from(atob(file.fileContentBase64), (c) => c.charCodeAt(0));
  return new TextDecoder().decode(bytes);
}

/** Saves an API file in the browser. */
export function saveFile(file: StatutoryFile) {
  const url = URL.createObjectURL(new Blob([decodeFile(file)], { type: `${file.contentType};charset=utf-8` }));
  const a = document.createElement('a');
  a.href = url;
  a.download = file.fileName;
  a.click();
  URL.revokeObjectURL(url);
}

/** "PF 3, ESI 1" style list of missing numbers, or null when nothing is missing. */
export function missingIdsSummary(r: { missingUan: number; missingEsicNumber: number; missingPan: number }): string | null {
  const parts = [
    r.missingUan ? `${r.missingUan} without a UAN (PF)` : null,
    r.missingEsicNumber ? `${r.missingEsicNumber} without an ESIC number` : null,
    r.missingPan ? `${r.missingPan} without a PAN (TDS)` : null,
  ].filter(Boolean);
  return parts.length ? parts.join(', ') : null;
}

/** "5 yrs 6 mos" of service. */
export function serviceLabel(years: number, months: number): string {
  const y = years > 0 ? `${years} yr${years === 1 ? '' : 's'}` : '';
  const m = months > 0 || years === 0 ? `${months} mo${months === 1 ? '' : 's'}` : '';
  return [y, m].filter(Boolean).join(' ');
}

/** The bonus rate typed, or null when it is not 8.33 to 20. */
export function bonusRate(value: string): number | null {
  const n = Number(value);
  return value.trim() !== '' && Number.isFinite(n) && n >= 8.33 && n <= 20 ? n : null;
}
