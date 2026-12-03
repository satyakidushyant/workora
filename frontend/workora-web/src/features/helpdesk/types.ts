export const TicketStatus = { 1: 'Waiting for an agent', 2: 'Assigned', 3: 'In progress', 4: 'Resolved', 5: 'Closed' } as const;
export type TicketStatusCode = 1 | 2 | 3 | 4 | 5;

export const TicketCategory = { 1: 'Payroll', 2: 'Attendance', 3: 'IT support', 4: 'Admin and facilities', 5: 'HR policy', 6: 'Other' } as const;
export type TicketCategoryCode = 1 | 2 | 3 | 4 | 5 | 6;

export const TicketPriority = { 1: 'Low', 2: 'Medium', 3: 'High', 4: 'Urgent' } as const;
export type TicketPriorityCode = 1 | 2 | 3 | 4;

/** What the signed-in user may do with a ticket now (worked out by the server). */
export interface TicketActions {
  assign: boolean;
  take: boolean;
  start: boolean;
  resolve: boolean;
  reopen: boolean;
  close: boolean;
  triage: boolean;
  reply: boolean;
  note: boolean;
}

export interface Ticket {
  id: number;
  ticketNumber: string;
  subject: string;
  description: string;
  category: TicketCategoryCode;
  priority: TicketPriorityCode;
  status: TicketStatusCode;
  raisedById: number;
  raisedByCode: string;
  raisedByName: string;
  assigneeId: number | null;
  assigneeName: string | null;
  resolutionNotes: string | null;
  createdAt: string;
  resolvedAt: string | null;
  closedAt: string | null;
  actions: TicketActions;
}

export interface TicketComment {
  id: number;
  /** 1 reply, 2 internal note, 3 activity line. */
  kind: 1 | 2 | 3;
  authorName: string;
  body: string;
  createdAt: string;
  isMine: boolean;
}

export interface TicketDetail {
  ticket: Ticket;
  comments: TicketComment[];
}

export interface TicketCounts {
  unassigned: number;
  open: number;
  assignedToMe: number;
}

export interface TicketPage {
  items: Ticket[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  counts: TicketCounts;
}

export interface TicketQuery {
  pageNumber: number;
  pageSize: number;
  status?: TicketStatusCode;
  openOnly?: boolean;
  unassignedOnly?: boolean;
  mineOnly?: boolean;
  category?: TicketCategoryCode;
  priority?: TicketPriorityCode;
  searchTerm?: string;
}

export interface TicketInput {
  category: TicketCategoryCode;
  priority: TicketPriorityCode;
  subject: string;
  description: string;
}

export type TicketMove = 'start' | 'resolve' | 'reopen' | 'close';
export type MyTicketsView = 'raised' | 'assigned';
