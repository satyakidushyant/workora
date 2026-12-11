import { LinkTabs } from '@workora/shared/components/ui/link-tabs';

export function ShiftTabs() {
  return <LinkTabs label="Shift pages" tabs={[{ href: '/app/shifts', label: 'Shifts' }, { href: '/app/shifts/roster', label: 'Roster' }, { href: '/app/shifts/rotations', label: 'Rotations' }, { href: '/app/shifts/swaps', label: 'Swaps' }]} />;
}
