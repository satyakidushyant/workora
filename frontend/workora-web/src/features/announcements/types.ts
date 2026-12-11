/** A notice HR posts for the whole company or one branch, shown on dashboards between its dates. */
export interface Announcement {
  uuid: string;
  title: string;
  body: string;
  branchId: string | null;
  branchName: string | null;
  startsOn: string;
  endsOn: string | null;
  isPinned: boolean;
  isCurrent: boolean;
  createdAt: string;
  createdByName: string | null;
}

export interface AnnouncementInput {
  title: string;
  body: string;
  branchId: string | null;
  startsOn: string;
  endsOn: string | null;
  isPinned: boolean;
}
