'use client';

import { Bell, Copy, Download, Pencil, Plus, Search as SearchIcon, Settings, Trash2, Users } from 'lucide-react';
import { useState, type ReactNode } from 'react';
import { toast } from '../../store/toast.store';
import { Badge } from '../ui/badge';
import { Button } from '../ui/button';
import { Card, CardBody, CardHeader, DarkCard, PageHeader, Stat } from '../ui/card';
import { BarChart, DonutChart, Sparkline } from '../ui/charts';
import { Checkbox } from '../ui/checkbox';
import { ConfirmModal } from '../ui/confirm-modal';
import {
  Combobox, DateRangeInput, MultiSelect, NumberStepper, OtpInput, PasswordInput, RadioGroup, SearchInput, SegmentedControl, Slider, Switch,
} from '../ui/controls';
import { DataTable, type Column } from '../ui/data-table';
import {
  Accordion, Avatar, AvatarGroup, Divider, KeyValueList, Kbd, Popover, ProgressBar, ProgressRing, StatusDot, Timeline, Tooltip,
} from '../ui/display';
import { Alert, EmptyState, ErrorState, Skeleton, Spinner } from '../ui/feedback';
import { Field, Input, Label, Select, Textarea } from '../ui/input';
import { CommandPalette, FileDrop, Kanban, type Command, type KanbanCard } from '../ui/interactive';
import { Modal } from '../ui/modal';
import { BackLink, Breadcrumbs, Menu, Pagination, Stepper, Tabs } from '../ui/navigation';

const people = ['Asha Rao', 'Ravi Kumar', 'Meena Iyer', 'Kiran Shah', 'Farah Khan', 'Dev Patel', 'Lina Joseph'];
const peopleOptions = people.map((p, i) => ({ value: String(i + 1), label: p, hint: ['Operations', 'Finance', 'HR'][i % 3] }));
const week = [{ label: 'Mon', value: 42 }, { label: 'Tue', value: 45 }, { label: 'Wed', value: 39 }, { label: 'Thu', value: 47 }, { label: 'Fri', value: 44 }, { label: 'Sat', value: 18 }, { label: 'Sun', value: 6 }];
const mix = [{ label: 'Full time', value: 38 }, { label: 'Part time', value: 6 }, { label: 'Contract', value: 4 }, { label: 'Intern', value: 2 }];
type Row = { id: string; name: string; dept: string; status: 'Present' | 'On leave' | 'Absent' };
const rows: Row[] = people.slice(0, 4).map((n, i) => ({ id: String(i), name: n, dept: ['Operations', 'Finance', 'HR', 'Operations'][i]!, status: (['Present', 'On leave', 'Present', 'Absent'] as const)[i]! }));
const columns: Column<Row>[] = [
  { key: 'name', header: 'Employee', cell: (r) => <span className="flex items-center gap-2.5"><Avatar name={r.name} size="sm" />{r.name}</span> },
  { key: 'dept', header: 'Department', cell: (r) => r.dept },
  { key: 'status', header: 'Today', cell: (r) => <StatusDot tone={r.status === 'Present' ? 'success' : r.status === 'On leave' ? 'warning' : 'danger'}>{r.status}</StatusDot> },
];

function Section({ id, title, children }: { id: string; title: string; children: ReactNode }) {
  return (
    <section id={id} className="scroll-mt-24">
      <h2 className="mb-4 mt-10 text-2xl font-light tracking-tight text-slate-900 dark:text-slate-50">{title}</h2>
      <div className="grid gap-5 lg:grid-cols-2">{children}</div>
    </section>
  );
}

function Demo({ title, children, wide }: { title: string; children: ReactNode; wide?: boolean }) {
  return (
    <Card className={wide ? 'lg:col-span-2' : undefined}>
      <CardHeader title={title} />
      <CardBody className="space-y-4">{children}</CardBody>
    </Card>
  );
}

const sections = [['basic', 'Basics'], ['forms', 'Forms'], ['nav', 'Navigation'], ['content', 'Content'], ['feedback', 'Feedback'], ['data', 'Data and charts'], ['advanced', 'Advanced']] as const;

/** Every shared component in the glass look, with working sample state. Sample data only. */
export function UiKit({ commands = [] }: { commands?: Command[] }) {
  const [sw, setSw] = useState(true);
  const [radio, setRadio] = useState<'month' | 'week' | 'day'>('month');
  const [seg, setSeg] = useState<'grid' | 'list'>('grid');
  const [pwd, setPwd] = useState('');
  const [q, setQ] = useState('');
  const [days, setDays] = useState(2);
  const [pct, setPct] = useState(40);
  const [otp, setOtp] = useState('');
  const [range, setRange] = useState({ from: '', to: '' });
  const [multi, setMulti] = useState<string[]>(['1', '3']);
  const [one, setOne] = useState<string | null>(null);
  const [files, setFiles] = useState<File[]>([]);
  const [page, setPage] = useState(3);
  const [step, setStep] = useState(1);
  const [tab, setTab] = useState<'details' | 'leave' | 'docs'>('details');
  const [modal, setModal] = useState(false);
  const [confirm, setConfirm] = useState(false);
  const [palette, setPalette] = useState(false);
  const [cards, setCards] = useState<KanbanCard[]>([
    { id: 'c1', column: 'applied', title: 'Kiran Shah', meta: 'Operator · 2 days ago' },
    { id: 'c2', column: 'applied', title: 'Farah Khan', meta: 'Accountant · today' },
    { id: 'c3', column: 'interview', title: 'Dev Patel', meta: 'Supervisor · Thu 11:00' },
    { id: 'c4', column: 'offer', title: 'Lina Joseph', meta: 'HR executive' },
  ]);
  const demoCommands: Command[] = commands.length ? commands : [
    { id: 'emp', label: 'Employees', group: 'Pages', icon: <Users className="h-4 w-4" />, run: () => toast.info('Would open Employees') },
    { id: 'set', label: 'Settings', group: 'Pages', icon: <Settings className="h-4 w-4" />, run: () => toast.info('Would open Settings') },
    { id: 'add', label: 'Add an employee', group: 'Actions', icon: <Plus className="h-4 w-4" />, keywords: 'new hire', run: () => toast.success('Would start adding an employee') },
    { id: 'exp', label: 'Export attendance', group: 'Actions', icon: <Download className="h-4 w-4" />, keywords: 'csv excel', run: () => toast.info('Would export attendance') },
  ];

  return (
    <div>
      <PageHeader title="UI kit" description="Every Workora component in the glass look. All names and figures here are samples." />
      <nav aria-label="Sections" className="flex flex-wrap gap-2">
        {sections.map(([id, label]) => <a key={id} href={`#${id}`} className="glass-thin rounded-full px-4 py-1.5 text-sm text-slate-700 hover:bg-white dark:text-slate-200 dark:hover:bg-white/10">{label}</a>)}
      </nav>

      <Section id="basic" title="Basics">
        <Demo title="Buttons">
          <div className="flex flex-wrap gap-2">
            <Button>Primary</Button><Button variant="secondary">Secondary</Button><Button variant="ghost">Ghost</Button>
            <Button variant="danger">Delete</Button><Button loading>Saving</Button><Button disabled>Disabled</Button>
          </div>
          <div className="flex flex-wrap items-center gap-2">
            <Button size="sm"><Plus className="h-4 w-4" />Small</Button>
            <Button size="icon" variant="secondary" aria-label="Notifications"><Bell className="h-4 w-4" /></Button>
            <Menu label="More actions" trigger={<Button variant="secondary" size="sm">Actions</Button>} items={[
              { label: 'Edit', icon: <Pencil className="h-4 w-4" />, onSelect: () => toast.info('Edit') },
              { label: 'Duplicate', icon: <Copy className="h-4 w-4" />, onSelect: () => toast.info('Duplicate') },
              'separator',
              { label: 'Delete', icon: <Trash2 className="h-4 w-4" />, danger: true, onSelect: () => setConfirm(true) },
            ]} />
          </div>
        </Demo>
        <Demo title="Checkboxes, switches and radios">
          <Checkbox id="kit-cb1" label="Send a reminder" hint="One day before" defaultChecked />
          <Checkbox id="kit-cb2" label="Disabled option" disabled />
          <Switch label="Late marks count towards loss of pay" hint="After three in a month" checked={sw} onChange={(e) => setSw(e.target.checked)} />
          <RadioGroup name="kit-period" label="Period" inline value={radio} onChange={setRadio}
            options={[{ value: 'month', label: 'Month' }, { value: 'week', label: 'Week' }, { value: 'day', label: 'Day' }]} />
        </Demo>
        <Demo title="Dropdowns and segmented control">
          <Field label="Department" htmlFor="kit-dept"><Select id="kit-dept"><option>Operations</option><option>Finance</option><option>HR</option></Select></Field>
          <SegmentedControl label="View" value={seg} onChange={setSeg} options={[{ value: 'grid', label: 'Grid' }, { value: 'list', label: 'List' }]} />
        </Demo>
        <Demo title="Badges and status">
          <div className="flex flex-wrap gap-2">
            <Badge>Draft</Badge><Badge tone="success">Approved</Badge><Badge tone="warning">Pending</Badge><Badge tone="danger">Rejected</Badge><Badge tone="info">Trial</Badge>
          </div>
          <div className="flex flex-wrap gap-4">
            <StatusDot tone="success">Present</StatusDot><StatusDot tone="warning">On leave</StatusDot><StatusDot tone="danger">Absent</StatusDot><StatusDot>Day off</StatusDot>
          </div>
        </Demo>
      </Section>

      <Section id="forms" title="Forms">
        <Demo title="Text fields">
          <Field label="Full name" htmlFor="kit-name"><Input id="kit-name" placeholder="Asha Rao" /></Field>
          <Field label="Work email" htmlFor="kit-email" error="Enter a valid email address."><Input id="kit-email" type="email" defaultValue="asha@" aria-invalid /></Field>
          <Field label="Phone" htmlFor="kit-phone" hint="With country code"><Input id="kit-phone" type="tel" inputMode="tel" placeholder="+91 98765 43210" /></Field>
          <Field label="Password" htmlFor="kit-pwd"><PasswordInput id="kit-pwd" value={pwd} onChange={(e) => setPwd(e.target.value)} autoComplete="new-password" /></Field>
          <Field label="Reason" htmlFor="kit-reason"><Textarea id="kit-reason" placeholder="Why you need the day off" /></Field>
        </Demo>
        <Demo title="Numbers, dates and times">
          <div><Label>Notice days</Label><NumberStepper label="days" value={days} onChange={setDays} min={0} max={90} suffix="days" /></div>
          <Slider label="Overtime rate" value={pct} onChange={setPct} min={0} max={200} step={5} format={(n) => `${n}%`} />
          <div><Label>Leave dates</Label><DateRangeInput from={range.from} to={range.to} onChange={setRange} /></div>
          <div className="grid grid-cols-2 gap-3">
            <Field label="Date" htmlFor="kit-date"><Input id="kit-date" type="date" /></Field>
            <Field label="Time" htmlFor="kit-time"><Input id="kit-time" type="time" defaultValue="09:30" /></Field>
          </div>
        </Demo>
        <Demo title="Search, autocomplete and multi-select">
          <SearchInput value={q} onChange={setQ} placeholder="Search employees" />
          <div><Label>Manager</Label><Combobox label="Manager" options={peopleOptions} value={one} onChange={setOne} /></div>
          <div><Label>Approvers</Label><MultiSelect label="Approvers" options={peopleOptions} value={multi} onChange={setMulti} max={4} /></div>
        </Demo>
        <Demo title="One-time code and file upload">
          <div><Label>Code sent to your phone</Label><OtpInput value={otp} onChange={setOtp} /></div>
          <FileDrop files={files} onChange={setFiles} accept={['.pdf', '.png', '.jpg']} maxBytes={5 * 1024 * 1024} multiple label="Drop documents here or click to choose" />
        </Demo>
      </Section>

      <Section id="nav" title="Navigation">
        <Demo title="Breadcrumbs, back link and pagination">
          <Breadcrumbs items={[{ label: 'Home', href: '#' }, { label: 'Employees', href: '#' }, { label: 'Asha Rao' }]} />
          <BackLink href="#">Back to employees</BackLink>
          <div><Pagination page={page} pages={12} onPage={setPage} /></div>
        </Demo>
        <Demo title="Stepper (multi-step wizard)">
          <Stepper steps={['Details', 'Job', 'Pay', 'Review']} current={step} onStep={setStep} />
          <div className="flex gap-2">
            <Button variant="secondary" size="sm" disabled={step === 0} onClick={() => setStep((s) => s - 1)}>Back</Button>
            <Button size="sm" disabled={step === 3} onClick={() => setStep((s) => s + 1)}>Next</Button>
          </div>
        </Demo>
        <Demo title="In-page tabs" wide>
          <Tabs label="Employee" value={tab} onChange={setTab} tabs={[{ value: 'details', label: 'Details' }, { value: 'leave', label: 'Leave', count: 3 }, { value: 'docs', label: 'Documents', count: 5 }]}>
            {tab === 'details' && <KeyValueList columns={3} items={[{ label: 'Employee code', value: 'EMP-0042' }, { label: 'Department', value: 'Operations' }, { label: 'Joined', value: '6 Jan 2020' }, { label: 'Manager', value: 'Ravi Kumar' }, { label: 'Shift', value: 'Morning' }, { label: 'Location', value: 'Pune plant' }]} />}
            {tab === 'leave' && <p className="text-sm text-slate-500">Three leave requests this year.</p>}
            {tab === 'docs' && <p className="text-sm text-slate-500">Five documents on file.</p>}
          </Tabs>
        </Demo>
      </Section>

      <Section id="content" title="Content">
        <Demo title="Avatars, tooltip and popover">
          <div className="flex items-center gap-4">
            <Avatar name="Asha Rao" size="lg" /><Avatar name="Ravi Kumar" /><Avatar name="Meena" size="sm" />
            <AvatarGroup names={people} max={4} />
          </div>
          <div className="flex flex-wrap items-center gap-3">
            <Tooltip content="Counts working days only"><Button variant="secondary" size="sm">Hover me</Button></Tooltip>
            <Popover label="Quick filter" trigger={({ toggle }) => <Button variant="secondary" size="sm" onClick={toggle}>Open popover</Button>}>
              <p className="mb-3 text-sm font-medium">Quick filter</p>
              <Checkbox id="kit-pf1" label="Only my team" />
              <Checkbox id="kit-pf2" label="Include contractors" className="mt-2" />
            </Popover>
            <span className="text-sm text-slate-500">Open the command menu with <Kbd>Ctrl</Kbd> <Kbd>K</Kbd></span>
          </div>
        </Demo>
        <Demo title="Accordion">
          <Accordion defaultOpen={['a']} items={[
            { id: 'a', title: 'How is leave counted?', content: 'Working days only; days off and holidays are skipped.' },
            { id: 'b', title: 'When is payroll run?', content: 'On the last working day of the month, after attendance is locked.' },
            { id: 'c', title: 'Who approves overtime?', content: 'The employee’s manager, then HR.' },
          ]} />
        </Demo>
        <Demo title="Timeline (activity feed)">
          <Timeline items={[
            { id: '1', title: 'Leave approved', time: '10:42', body: 'Ravi Kumar approved 2 days for Asha Rao.', tone: 'success' },
            { id: '2', title: 'Shift changed', time: 'Yesterday', body: 'Meena Iyer moved to the evening rotation.' },
            { id: '3', title: 'Missed punch', time: 'Mon', body: 'Kiran Shah has no check-out.', tone: 'warning' },
          ]} />
        </Demo>
        <Demo title="Progress, dividers and cards">
          <ProgressBar label="Onboarding checklist" value={pct / 2} />
          <ProgressBar label="Leave used" value={82} tone="warning" />
          <Divider label="or" />
          <div className="flex items-center gap-6">
            <ProgressRing value={68} label="Attendance today" />
            <DarkCard className="flex-1 p-5"><p className="text-sm opacity-70">Dark card</p><p className="mt-1 text-3xl font-extralight">12 pending</p></DarkCard>
          </div>
        </Demo>
      </Section>

      <Section id="feedback" title="Feedback">
        <Demo title="Alerts">
          <Alert tone="success" title="Payroll for November is locked">Payslips have been sent.</Alert>
          <Alert tone="info" title="Trial ends in 9 days" action={<Button size="sm">Choose a plan</Button>} />
          <Alert tone="warning" title="3 people have no shift next week" />
          <Alert tone="danger" title="Bank file was rejected">Two account numbers are invalid.</Alert>
        </Demo>
        <Demo title="Toasts, dialogs and loading">
          <div className="flex flex-wrap gap-2">
            <Button variant="secondary" size="sm" onClick={() => toast.success('Leave approved', 'Asha has been told.')}>Success toast</Button>
            <Button variant="secondary" size="sm" onClick={() => toast.warning('Check-in is 12 minutes late')}>Warning toast</Button>
            <Button variant="secondary" size="sm" onClick={() => toast.error('Couldn’t save', 'Try again in a moment.')}>Error toast</Button>
          </div>
          <div className="flex flex-wrap gap-2">
            <Button variant="secondary" size="sm" onClick={() => setModal(true)}>Open dialog</Button>
            <Button variant="danger" size="sm" onClick={() => setConfirm(true)}>Confirm delete</Button>
          </div>
          <div className="flex items-center gap-4"><Spinner /><Skeleton className="h-4 w-40" /><Skeleton className="h-10 w-10 rounded-full" /></div>
        </Demo>
        <Demo title="Empty and error states" wide>
          <div className="grid gap-4 md:grid-cols-2">
            <div className="glass-thin rounded-3xl"><EmptyState title="No leave requests" description="Requests people send will show here." action={<Button size="sm">Apply leave</Button>} /></div>
            <div className="glass-thin rounded-3xl"><ErrorState message="The server didn’t answer." onRetry={() => toast.info('Retrying')} /></div>
          </div>
        </Demo>
      </Section>

      <Section id="data" title="Data and charts">
        <Demo title="KPI cards">
          <div className="grid grid-cols-2 gap-4">
            <Stat label="Headcount" value="50" hint="+2 this month" />
            <div><Stat label="Present this week" value="44" /><Sparkline title="Present per day" data={week} /></div>
          </div>
        </Demo>
        <Demo title="Headcount by type (sample)">
          <DonutChart title="Headcount by employment type" data={mix} centerLabel="People" />
        </Demo>
        <Demo title="Check-ins per day (sample)" wide>
          <BarChart title="Check-ins per day this week" data={week} unit="people" />
        </Demo>
        <Demo title="Data table with filter toolbar" wide>
          <div className="flex flex-wrap items-center gap-2">
            <SearchInput value={q} onChange={setQ} placeholder="Filter by name" className="w-56" />
            <Select aria-label="Department" className="w-44"><option>All departments</option><option>Operations</option></Select>
            <DateRangeInput from={range.from} to={range.to} onChange={setRange} />
          </div>
          <div className="-mx-6"><DataTable columns={columns} rows={rows.filter((r) => r.name.toLowerCase().includes(q.toLowerCase()))} rowKey={(r) => r.id} /></div>
        </Demo>
      </Section>

      <Section id="advanced" title="Advanced">
        <Demo title="Command menu">
          <p className="text-sm text-slate-500">Press <Kbd>Ctrl</Kbd> <Kbd>K</Kbd> anywhere on this page, or:</p>
          <Button variant="secondary" onClick={() => setPalette(true)}><SearchIcon className="h-4 w-4" />Search pages and actions</Button>
        </Demo>
        <Demo title="Kanban board (drag and drop)" wide>
          <Kanban columns={[{ id: 'applied', title: 'Applied' }, { id: 'interview', title: 'Interview' }, { id: 'offer', title: 'Offer' }, { id: 'hired', title: 'Hired' }]}
            cards={cards} onMove={(id, col) => setCards((cs) => cs.map((c) => (c.id === id ? { ...c, column: col } : c)))} />
        </Demo>
      </Section>

      <Modal open={modal} onOpenChange={setModal} title="Edit shift" description="Changes apply from the next day."
        footer={<><Button variant="secondary" onClick={() => setModal(false)}>Cancel</Button><Button onClick={() => { setModal(false); toast.success('Shift saved'); }}>Save</Button></>}>
        <Field label="Name" htmlFor="kit-m-name"><Input id="kit-m-name" defaultValue="Morning" /></Field>
      </Modal>
      <ConfirmModal open={confirm} onOpenChange={setConfirm} title="Delete this shift?" description="People on it keep their past attendance." confirmLabel="Delete" danger
        onConfirm={async () => { setConfirm(false); toast.success("Shift deleted"); }} />
      <CommandPalette commands={demoCommands} open={palette} onOpenChange={setPalette} />
    </div>
  );
}
