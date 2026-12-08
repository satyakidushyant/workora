import { describe, expect, it } from 'vitest';
import { insertAt, orNull, placeholdersIn, statusTone, unknownPlaceholders } from './format';

describe('email format', () => {
  it('lists placeholders once, in order', () => {
    expect(placeholdersIn('Hi {{name}}, {{ company }} says {{name}} {{link}}')).toEqual(['name', 'company', 'link']);
  });

  it('finds placeholders the email does not know', () => {
    expect(unknownPlaceholders('{{title}}', 'Hi {{name}} {{salary}}', ['name', 'title'])).toEqual(['salary']);
    expect(unknownPlaceholders('Plain', 'text', [])).toEqual([]);
  });

  it('inserts a placeholder at the cursor or the end', () => {
    expect(insertAt('Hello !', 6, 6, 'name')).toEqual({ text: 'Hello {{name}}!', cursor: 14 });
    expect(insertAt('Hi ', null, null, 'name')).toEqual({ text: 'Hi {{name}}', cursor: 11 });
    expect(insertAt('Hi XX', 3, 5, 'name').text).toBe('Hi {{name}}');
  });

  it('colours status and blanks empty values', () => {
    expect(statusTone(2)).toBe('success');
    expect(statusTone(3)).toBe('danger');
    expect(statusTone(1)).toBe('warning');
    expect(orNull('  ')).toBeNull();
    expect(orNull(' hr@x.in ')).toBe('hr@x.in');
  });
});
