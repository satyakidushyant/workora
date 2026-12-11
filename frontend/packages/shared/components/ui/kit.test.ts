import { describe, expect, it } from 'vitest';
import { initials } from './display';
import { fileProblem, formatBytes, matchCommands, type Command } from './interactive';
import { pageWindow } from './navigation';

describe('pageWindow', () => {
  it('lists every page when there are seven or fewer', () => expect(pageWindow(2, 5)).toEqual([1, 2, 3, 4, 5]));
  it('keeps first and last with gaps around the current page', () => expect(pageWindow(6, 12)).toEqual([1, null, 5, 6, 7, null, 12]));
  it('has no leading gap near the start', () => expect(pageWindow(1, 12)).toEqual([1, 2, 3, 4, 5, null, 12]));
  it('has no trailing gap near the end', () => expect(pageWindow(12, 12)).toEqual([1, null, 8, 9, 10, 11, 12]));
});

describe('initials', () => {
  it('takes first and last name', () => expect(initials('Asha Devi Rao')).toBe('AR'));
  it('takes one letter for one name', () => expect(initials(' meena ')).toBe('M'));
  it('falls back for an empty name', () => expect(initials('')).toBe('?'));
});

describe('files', () => {
  it('formats sizes', () => { expect(formatBytes(512)).toBe('512 B'); expect(formatBytes(2048)).toBe('2.0 KB'); expect(formatBytes(3 * 1024 * 1024)).toBe('3.0 MB'); });
  it('refuses a wrong type', () => expect(fileProblem({ name: 'a.exe', size: 1 }, ['.pdf'], undefined)).toContain('only .pdf'));
  it('refuses a big file', () => expect(fileProblem({ name: 'a.PDF', size: 6 }, ['.pdf'], 5)).toContain('larger than'));
  it('takes a good file', () => expect(fileProblem({ name: 'a.PDF', size: 5 }, ['.pdf'], 5)).toBeNull());
});

describe('matchCommands', () => {
  const run = () => undefined;
  const cmds: Command[] = [
    { id: '1', label: 'Employees', group: 'Pages', run },
    { id: '2', label: 'Export attendance', group: 'Actions', keywords: 'csv excel', run },
  ];
  it('matches every word anywhere', () => expect(matchCommands(cmds, 'actions excel').map((c) => c.id)).toEqual(['2']));
  it('returns all for an empty query', () => expect(matchCommands(cmds, '  ')).toHaveLength(2));
  it('returns none when a word is missing', () => expect(matchCommands(cmds, 'employees csv')).toHaveLength(0));
});
