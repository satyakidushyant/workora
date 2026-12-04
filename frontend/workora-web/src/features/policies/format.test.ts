import { describe, expect, it } from 'vitest';
import { ackLabel, ackPercent, policyFileProblem, policyStatusTone } from './format';
import { PolicyMessages } from './messages';

describe('policies format', () => {
  it('shows how many acknowledged', () => {
    expect(ackLabel(3, 4)).toBe('3 of 4 (75%)');
    expect(ackLabel(0, 4)).toBe('0 of 4 (0%)');
    expect(ackLabel(0, 0)).toBe('Nobody to ask yet');
    expect(ackPercent(1, 3)).toBe(33);
    expect(ackPercent(5, 4)).toBe(100);
    expect(ackPercent(1, 0)).toBe(0);
  });

  it('gives each status a tone', () => {
    expect(policyStatusTone(1)).toBe('info');
    expect(policyStatusTone(2)).toBe('success');
    expect(policyStatusTone(3)).toBe('neutral');
  });

  it('checks a chosen file', () => {
    expect(policyFileProblem(null)).toBe(PolicyMessages.ChooseFile);
    expect(policyFileProblem({ name: 'leave.PDF', size: 100 })).toBeNull();
    expect(policyFileProblem({ name: 'leave.docx', size: 100 })).toBeNull();
    expect(policyFileProblem({ name: 'leave.png', size: 100 })).toBe(PolicyMessages.FileType);
    expect(policyFileProblem({ name: 'leave.pdf', size: 0 })).toBe(PolicyMessages.FileEmpty);
    expect(policyFileProblem({ name: 'leave.pdf', size: 11 * 1024 * 1024 })).toBe(PolicyMessages.FileTooLarge);
  });
});
