/** One company setting with its current value, default and bounds. */
export interface CompanySetting {
  key: string;
  label: string;
  description: string;
  unit: string;
  value: number;
  defaultValue: number;
  min: number;
  max: number;
  wholeNumber: boolean;
  isDefault: boolean;
  /** On (1) or off (0), shown as a checkbox. */
  isSwitch?: boolean;
  /** When set, 0 is allowed below the range and means this, e.g. "Off" or "Same as the overtime pay rate". */
  zeroText?: string | null;
}

export interface CompanySettingGroup {
  name: string;
  items: CompanySetting[];
}

export interface CompanySettings {
  groups: CompanySettingGroup[];
  canManage: boolean;
}

/** A value to save; null puts the setting back to its default. */
export interface CompanySettingValue {
  key: string;
  value: number | null;
}
