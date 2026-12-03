import { Badge } from '@workora/shared/components/ui/badge';
import { priorityTone, statusTone } from '../format';
import { TicketPriority, TicketStatus, type TicketPriorityCode, type TicketStatusCode } from '../types';

export function TicketStatusBadge({ status }: { status: TicketStatusCode }) {
  return <Badge tone={statusTone(status)}>{TicketStatus[status]}</Badge>;
}

export function TicketPriorityBadge({ priority }: { priority: TicketPriorityCode }) {
  return <Badge tone={priorityTone(priority)}>{TicketPriority[priority]}</Badge>;
}
