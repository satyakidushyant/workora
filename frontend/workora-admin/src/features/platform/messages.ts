/** Field limits of a plan; they match the API (PlanLimits). */
export const PlanLimits = { NameMax: 100, CodeMax: 30, DescriptionMax: 500, PriceMax: 10_000_000, EmployeesMax: 1_000_000, CompaniesMax: 1_000, TrialDaysMax: 365 } as const;

/** Text of the Plans page and its forms (FR-01.1). */
export const PlanMessages = {
  Title: 'Plans',
  Description: 'Subscription plans: what each costs, how many employees and companies it allows, and which modules it includes.',
  NewPlan: 'New plan',
  NewPlanTitle: 'New plan',
  EditPlanTitle: (name: string) => `Edit ${name}`,
  PlanText: 'Organizations on this plan get its modules at once. Their own employee and company limits stay as set on their subscription.',
  Plan: 'Plan', Price: 'Price', Employees: 'Employees', Companies: 'Companies', Modules: 'Modules', Trial: 'Trial', Status: 'Status', Actions: 'Actions',
  Active: 'Active', Inactive: 'Inactive', Private: 'Private', Days: (n: number) => `${n} days`, NoTrial: 'No trial',
  Name: 'Name', Code: 'Code', CodeHint: 'Letters, digits, - and _. Left empty, it is made from the name. It cannot be changed later.',
  PlanDescription: 'Description', BillingCycle: 'Billed every', Month: 'Month', Year: 'Year',
  MaxEmployees: 'Max employees', MaxCompanies: 'Max companies', TrialDays: 'Free trial (days)',
  IsPublic: 'Public', IsPublicHint: 'Offered to new organizations. A private plan is only given by a SuperAdmin.',
  CoreModules: 'Always included', CoreModulesHint: 'Every organization has these, whatever its plan.',
  OptionalModules: 'Included modules', SelectAll: 'Select all', SelectNone: 'Clear',
  Edit: 'Edit', Deactivate: 'Deactivate', Activate: 'Activate', Delete: 'Delete', Cancel: 'Cancel', Save: 'Save', Create: 'Create plan',
  DeactivateTitle: (name: string) => `Deactivate ${name}?`,
  DeactivateText: 'New organizations can no longer be given this plan. Organizations already on it keep it and its modules.',
  ActivateTitle: (name: string) => `Activate ${name}?`,
  ActivateText: 'The plan can be given to organizations again.',
  DeleteTitle: (name: string) => `Delete ${name}?`,
  DeleteText: 'The plan is removed for good. A plan that any organization uses or has used cannot be deleted; deactivate it instead.',
  Done: 'Done',
  Required: 'Required', WholeNumber: 'Enter a whole number', Number: 'Enter a number',
  NameMax: 'At most 100 characters', CodeRule: 'Letters, digits, - and _ only, up to 30', DescriptionMax: 'At most 500 characters',
  PriceRange: 'Between 0 and 10,000,000', EmployeesRange: 'Between 1 and 1,000,000', CompaniesRange: 'Between 1 and 1,000', TrialRange: 'Between 0 and 365',
} as const;

/** Field limits of an organization's profile; they match the API (OrganizationLimits). */
export const OrganizationLimits = { NameMax: 150, LegalNameMax: 200, EmailMax: 150, PhoneMax: 30, ReasonMin: 5, ReasonMax: 500 } as const;

/** Text of the organization profile form (FR-02.4). */
export const OrganizationProfileMessages = {
  Edit: 'Edit',
  Title: (name: string) => `Edit ${name}`,
  Text: 'The organization\'s owner can also change the name, email, phone and legal name in their own settings.',
  Name: 'Name', LegalName: 'Legal name', Email: 'Email', Phone: 'Phone', Country: 'Country', TimeZone: 'Time zone',
  CountryHint: 'Two-letter code, for example IN, AE or US.',
  Cancel: 'Cancel', Save: 'Save', Saved: 'Organization updated.',
  Required: 'Required', NameMax: 'At most 150 characters', LegalNameMax: 'At most 200 characters', PhoneMax: 'At most 30 characters',
  EmailInvalid: 'Enter a valid email', CountryInvalid: 'Two letters, for example IN', TimeZoneRequired: 'Choose a time zone',
  ReasonLabel: 'Reason (shown to the organization admin)', ReasonRequired: 'Give a reason of at least 5 characters', ReasonMax: 'At most 500 characters',
} as const;

/** Text of a cancelled organization's data card (FR-02.9). */
export const ClosedOrganizationMessages = {
  Title: 'Closed organization',
  Text: (days: number) => `A cancelled organization's data is kept for ${days} days so it can be downloaded, then deleted automatically. Only the organization's code, name and dates stay as a record.`,
  CancelledOn: 'Cancelled on', DeletedOn: 'Data will be deleted on', PurgedOn: 'Data deleted on',
  Purged: 'The data of this organization has been deleted.',
  Download: 'Download data', Downloading: 'Preparing the file…', Downloaded: 'Download started.',
  Delete: 'Delete data now',
  DeleteTitle: (name: string) => `Delete ${name}'s data now?`,
  DeleteText: 'Every employee, payroll, attendance, document and user record of this organization is removed for good. This cannot be undone. Download the data first if anyone may need it.',
  ConfirmLabel: (code: string) => `Type the organization code ${code} to confirm`,
  CodeMismatch: 'The code does not match',
  Cancel: 'Back',
  Deleted: (rows: number) => `Data deleted: ${rows.toLocaleString('en-IN')} records removed.`,
} as const;

/** How long a cancelled organization's data is kept (the API's Tenant.PurgeAfterDays). */
export const PurgeAfterDays = 90;

/** Text of the platform dashboard (FR-02.10, FR-AC.11). */
export const DashboardMessages = {
  Title: 'Platform overview',
  Description: 'Organizations, revenue, seats and module use across Workora. Cancelled and expired organizations are left out of revenue, seats and modules.',
  Mrr: 'Monthly recurring revenue', MrrHint: (paying: number) => `${paying} paying organization${paying === 1 ? '' : 's'}; yearly plans counted as a twelfth`,
  Organizations: 'Organizations', OrganizationsHint: (active: number, trial: number) => `${active} can use Workora, ${trial} on trial`,
  Seats: 'Seats used', SeatsHint: (sold: number) => `of ${sold.toLocaleString('en-IN')} sold`,
  Users: 'Organization users', UsersHint: (staff: number) => `${staff} Workora staff`,
  ByStatus: 'Organizations by status', NoOrganizations: 'No organizations yet.',
  ByPlan: 'By plan', Plan: 'Plan', PlanOrgs: 'Organizations', PlanMrr: 'Monthly revenue', PlanSeats: 'Seats used / sold', NoPlans: 'No live organizations yet.',
  Modules: 'Module use', ModulesHint: 'Live organizations that have each module, from their plan, the always-included modules and overrides.',
  ShowAll: (n: number) => `Show all ${n}`, ShowFewer: 'Show fewer',
  Health: 'Delivery health', Healthy: 'Healthy', NeedsAttention: 'Needs attention',
  EmailsPending: 'Emails waiting', EmailsFailed: 'Emails failed (7 days)', SmsPending: 'Text messages waiting', SmsFailed: 'Text messages failed (7 days)',
  OldestEmail: 'Oldest waiting email', Minutes: (n: number) => `${n} min`, None: '—',
  HealthHint: 'Healthy when nothing failed in the last 7 days and no email has waited more than 15 minutes.',
  Refresh: 'Refresh',
} as const;

/** User-facing platform messages: toasts and form validation. */
export const PlatformMessages = {
  EnterOrganizationName: 'Enter the organization name',
  LettersDigitsAndOnly: 'Letters, digits, - and _ only',
  AtLeast2Characters: 'At least 2 characters',
  EnterValidEmail: 'Enter a valid email',
  ChoosePlan: 'Choose a plan',
  EnterOwnerEmail: 'Enter the owner email',
  Required: 'Required',
  DescribeWhyYouNeedAccess: 'Describe why you need access (at least 10 characters)',
  WholeNumber: 'Whole number',
  Organization: (action: string) => `Organization ${action}`,
  SubscriptionUpdated: 'Subscription updated',
  OrganizationCreated: 'Organization created',
  InvitationWasSentTo: (ownerEmail: string) => `An invitation was sent to ${ownerEmail}.`,
  ModuleEnabled: (code: string) => `${code} enabled`,
  ModuleDisabled: (code: string) => `${code} disabled`,
  SettingsTitle: 'Platform defaults',
  SettingsDescription: 'The usual value of each company setting for every organization. Companies that chose their own value keep it; the leave year is chosen by each company.',
  SettingsSaved: 'Platform defaults saved. Companies that have not chosen their own value use them now.',
  BuiltIn: (text: string) => `Built in: ${text}`,
  UseBuiltIn: 'Use the built-in value',
} as const;
