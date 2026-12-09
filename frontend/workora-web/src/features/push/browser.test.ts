import { describe, expect, it } from 'vitest';
import { deviceLabel, keyBytes } from './browser';

describe('push browser helpers', () => {
  it('decodes a base64url key', () => {
    expect(Array.from(keyBytes('BAEC_-8'))).toEqual([4, 1, 2, 255, 239]);
    expect(keyBytes('BAEC_-8=').length).toBe(5);
  });

  it('names the device from its browser', () => {
    expect(deviceLabel('Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0 Safari/537.36')).toBe('Chrome on Windows');
    expect(deviceLabel('Mozilla/5.0 (Windows NT 10.0) AppleWebKit/537.36 Chrome/130.0 Safari/537.36 Edg/130.0')).toBe('Edge on Windows');
    expect(deviceLabel('Mozilla/5.0 (Linux; Android 14) AppleWebKit/537.36 Chrome/130.0 Mobile Safari/537.36')).toBe('Chrome on Android');
    expect(deviceLabel('Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X) AppleWebKit/605.1.15 Version/17.0 Mobile/15E148 Safari/604.1')).toBe('Safari on iOS');
    expect(deviceLabel('Mozilla/5.0 (Macintosh; Intel Mac OS X 14.0; rv:130.0) Gecko/20100101 Firefox/130.0')).toBe('Firefox on macOS');
    expect(deviceLabel('curl/8.0')).toBe('Browser');
  });
});
