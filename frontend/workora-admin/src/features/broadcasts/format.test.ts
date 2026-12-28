import { describe, expect, it } from 'vitest';
import { audienceText, kindTone, noticeProblems, organizationsText } from './format';

const orgs = (n: number) => Array.from({ length: n }, (_, i) => ({ id: `org-${i + 1}`, name: `Org ${i + 1}` }));

describe('organizationsText', () => {
  it('shows all with the count', () => {
    expect(organizationsText({ allOrganizations: true, organizations: orgs(4) })).toBe('All (4)');
  });
  it('names a few and counts the rest', () => {
    expect(organizationsText({ allOrganizations: false, organizations: orgs(2) })).toBe('Org 1, Org 2');
    expect(organizationsText({ allOrganizations: false, organizations: orgs(5) })).toBe('Org 1, Org 2 and 3 more');
  });
});

describe('audienceText', () => {
  it('adds the emails only when emailing', () => {
    const a = { organizations: 2, admins: 3, withEmail: 2, withoutAdmins: 0 };
    expect(audienceText(a, true)).toBe('Goes to 3 admins in 2 organizations · 2 by email');
    expect(audienceText({ ...a, admins: 1, organizations: 1 }, false)).toBe('Goes to 1 admin in 1 organization');
  });
});

describe('noticeProblems', () => {
  it('asks for a title, message and organizations', () => {
    expect(noticeProblems({ title: ' ', message: '', allOrganizations: false, chosen: 0 })).toEqual({
      title: 'Enter a title.', message: 'Enter the message.', organizations: 'Choose at least one organization, or send to all.',
    });
    expect(noticeProblems({ title: 'x', message: 'y', allOrganizations: true, chosen: 0 })).toEqual({});
  });
});

describe('kindTone', () => {
  it('marks maintenance and important notices', () => {
    expect([kindTone(1), kindTone(2), kindTone(3)]).toEqual(['info', 'warning', 'danger']);
  });
});
