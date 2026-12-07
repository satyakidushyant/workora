import { LinkTabs } from '@workora/shared/components/ui/link-tabs';

export function ComplianceTabs() {
  return (
    <LinkTabs
      label="Compliance pages"
      tabs={[
        { href: '/app/compliance', label: 'Monthly returns' },
        { href: '/app/compliance/declarations', label: 'Declarations' },
        { href: '/app/compliance/tds', label: 'TDS statements' },
        { href: '/app/compliance/gratuity', label: 'Gratuity' },
        { href: '/app/compliance/bonus', label: 'Bonus' },
      ]}
    />
  );
}
