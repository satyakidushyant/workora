import { describe, expect, it } from 'vitest';
import { documentStatusTone, expiryFromQuery, expiryLabel, expiryLevel, fileProblem, fileSizeLabel } from './format';
import { DocumentMessages } from './messages';

describe('documents format', () => {
  it('says when a document expires', () => {
    expect(expiryLabel(null)).toBeNull();
    expect(expiryLabel(-5)).toBe('Expired 5 days ago');
    expect(expiryLabel(-1)).toBe('Expired yesterday');
    expect(expiryLabel(0)).toBe('Expires today');
    expect(expiryLabel(1)).toBe('Expires tomorrow');
    expect(expiryLabel(45)).toBe('Expires in 45 days');
  });

  it('flags expired and expiring documents', () => {
    expect(expiryLevel(null)).toBeNull();
    expect(expiryLevel(-1)).toBe('expired');
    expect(expiryLevel(0)).toBe('soon');
    expect(expiryLevel(30)).toBe('soon');
    expect(expiryLevel(31)).toBeNull();
  });

  it('shows file sizes and status tones', () => {
    expect(fileSizeLabel(512)).toBe('512 B');
    expect(fileSizeLabel(820 * 1024)).toBe('820 KB');
    expect(fileSizeLabel(2.4 * 1024 * 1024)).toBe('2.4 MB');
    expect(fileSizeLabel(12 * 1024 * 1024)).toBe('12 MB');
    expect(documentStatusTone(1)).toBe('warning');
    expect(documentStatusTone(2)).toBe('success');
    expect(documentStatusTone(3)).toBe('danger');
  });

  it('checks a chosen file', () => {
    expect(fileProblem(null)).toBe(DocumentMessages.ChooseFile);
    expect(fileProblem({ name: 'pan.PDF', size: 2000 })).toBeNull();
    expect(fileProblem({ name: 'offer.docx', size: 2000 })).toBeNull();
    expect(fileProblem({ name: 'setup.exe', size: 2000 })).toBe(DocumentMessages.FileType);
    expect(fileProblem({ name: 'noext', size: 2000 })).toBe(DocumentMessages.FileType);
    expect(fileProblem({ name: 'a.png', size: 0 })).toBe(DocumentMessages.FileEmpty);
    expect(fileProblem({ name: 'a.png', size: 11 * 1024 * 1024 })).toBe(DocumentMessages.FileTooLarge);
  });
});

describe('expiryFromQuery', () => {
  it('takes only the known expiry filters from a link', () => {
    expect(expiryFromQuery('1')).toBe('1');
    expect(expiryFromQuery('2')).toBe('2');
    expect(expiryFromQuery('3')).toBe('');
    expect(expiryFromQuery(null)).toBe('');
  });
});
