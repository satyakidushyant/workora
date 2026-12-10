import { describe, expect, it } from 'vitest';
import { logoFileError, MAX_LOGO_BYTES } from './logo';
import { CompanyProfileMessages as Msg } from './messages';

describe('logo file check', () => {
  it('accepts a PNG or JPEG up to 1 MB', () => {
    expect(logoFileError({ type: 'image/png', size: 2000 })).toBeNull();
    expect(logoFileError({ type: 'image/jpeg', size: MAX_LOGO_BYTES })).toBeNull();
  });

  it('refuses other types and larger files', () => {
    expect(logoFileError({ type: 'image/svg+xml', size: 10 })).toBe(Msg.LogoType);
    expect(logoFileError({ type: 'image/gif', size: 10 })).toBe(Msg.LogoType);
    expect(logoFileError({ type: 'image/png', size: MAX_LOGO_BYTES + 1 })).toBe(Msg.LogoSize);
  });
});
