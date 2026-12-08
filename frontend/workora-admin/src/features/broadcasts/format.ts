import type { BadgeTone } from '@workora/shared/components/ui/badge';
import { BroadcastMessages as Msg } from './messages';
import type { Broadcast, BroadcastAudience, BroadcastKindCode } from './types';

export function kindTone(kind: BroadcastKindCode): BadgeTone {
  return kind === 2 ? 'warning' : kind === 3 ? 'danger' : 'info';
}

/** "Acme, Globex and 3 more", or "All (12)". */
export function organizationsText(b: Pick<Broadcast, 'allOrganizations' | 'organizations'>, shown = 2): string {
  if (b.allOrganizations) return Msg.AllCount(b.organizations.length);
  const names = b.organizations.slice(0, shown).map((o) => o.name).join(', ');
  return b.organizations.length > shown ? Msg.AndMore(names, b.organizations.length - shown) : names;
}

/** "Goes to 3 admins in 2 organizations · 2 by email". */
export function audienceText(a: BroadcastAudience, email: boolean): string {
  const base = Msg.Audience(a.admins, a.organizations);
  return email ? `${base} · ${Msg.AudienceEmails(a.withEmail)}` : base;
}

/** What is missing before a notice can be sent, by field. */
export function noticeProblems(input: { title: string; message: string; allOrganizations: boolean; chosen: number }): Record<string, string> {
  const problems: Record<string, string> = {};
  if (!input.title.trim()) problems.title = Msg.TitleRequired;
  if (!input.message.trim()) problems.message = Msg.MessageRequired;
  if (!input.allOrganizations && input.chosen === 0) problems.organizations = Msg.ChooseOrganizations;
  return problems;
}
