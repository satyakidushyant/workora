/** Whether push can be used here (server PushConfigDto). */
export interface PushConfig {
  /** Push is set up on this Workora (VAPID keys). */
  available: boolean;
  /** The company has push notifications on. */
  companyEnabled: boolean;
  /** The key browsers subscribe with. */
  publicKey: string | null;
}

/** A device the signed-in person gets push notifications on. */
export interface PushDevice {
  id: number;
  label: string | null;
  endpoint: string;
  subscribedAt: string;
}

/** Where push stands on this browser. */
export type PushState = 'unsupported' | 'unavailable' | 'company-off' | 'denied' | 'on' | 'off';
