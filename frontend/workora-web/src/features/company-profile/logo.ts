import { CompanyProfileMessages as Msg } from './messages';

/** Largest logo the API accepts, in bytes. */
export const MAX_LOGO_BYTES = 1024 * 1024;
/** File types the API accepts as a logo. */
export const LOGO_TYPES = ['image/png', 'image/jpeg'];

/** Why the file cannot be a logo, or null when it can be sent (the API also checks the picture itself). */
export function logoFileError(file: { type: string; size: number }): string | null {
  if (!LOGO_TYPES.includes(file.type)) return Msg.LogoType;
  if (file.size > MAX_LOGO_BYTES) return Msg.LogoSize;
  return null;
}
