import { describe, expect, it } from 'vitest';
import { fitView, panBy, project, tilesFor, tileUrl, toScreen, zoomBy } from './map';

const pune = { latitude: 18.5204, longitude: 73.8567 };
const mumbai = { latitude: 19.076, longitude: 72.8777 };

describe('project', () => {
  it('puts the null island in the middle of the world and Pune east and north of it', () => {
    expect(project({ latitude: 0, longitude: 0 }, 0)).toEqual({ x: 128, y: 128 });
    const p = project(pune, 0);
    expect(p.x).toBeGreaterThan(128);
    expect(p.y).toBeLessThan(128);
    expect(project(pune, 1).x).toBeCloseTo(p.x * 2, 6);
  });
});

describe('fitView', () => {
  it('shows one place at zoom 15 in the middle', () => {
    const v = fitView([pune], 400, 300);
    expect(v.zoom).toBe(15);
    expect(toScreen(pune, v, 400, 300)).toEqual({ x: 200, y: 150 });
  });
  it('fits two cities inside the padding', () => {
    const v = fitView([pune, mumbai], 640, 400);
    for (const p of [pune, mumbai]) {
      const s = toScreen(p, v, 640, 400);
      expect(s.x).toBeGreaterThanOrEqual(32);
      expect(s.x).toBeLessThanOrEqual(608);
      expect(s.y).toBeGreaterThanOrEqual(32);
      expect(s.y).toBeLessThanOrEqual(368);
    }
    expect(fitView([pune, mumbai], 1280, 800).zoom).toBe(v.zoom + 1);
  });
});

describe('tilesFor', () => {
  it('covers the view with whole tiles', () => {
    const tiles = tilesFor({ zoom: 2, cx: 512, cy: 512 }, 300, 200);
    expect(tiles.map((t) => t.key)).toEqual(['2/1/1', '2/2/1', '2/1/2', '2/2/2']);
    expect(tiles[0]).toMatchObject({ x: 1, y: 1, left: -106, top: -156 });
  });
  it('wraps round the world and leaves out rows past the poles', () => {
    const tiles = tilesFor({ zoom: 1, cx: 0, cy: 0 }, 256, 256);
    expect(tiles.map((t) => [t.x, t.y])).toEqual([[1, 0], [0, 0]]);
  });
});

describe('zoomBy and panBy', () => {
  it('keeps the middle when zooming and stops at the limits', () => {
    expect(zoomBy({ zoom: 10, cx: 100, cy: 50 }, 1)).toEqual({ zoom: 11, cx: 200, cy: 100 });
    expect(zoomBy({ zoom: 18, cx: 100, cy: 50 }, 1)).toEqual({ zoom: 18, cx: 100, cy: 50 });
  });
  it('moves against the drag', () => {
    expect(panBy({ zoom: 5, cx: 1000, cy: 1000 }, 10, -20)).toEqual({ zoom: 5, cx: 990, cy: 1020 });
  });
});

describe('tileUrl', () => {
  it('fills the template', () => {
    expect(tileUrl('https://t.example/{z}/{x}/{y}.png', { z: 3, x: 5, y: 2 })).toBe('https://t.example/3/5/2.png');
    expect(tileUrl('https://{s}.t.example/{z}/{x}/{y}.png', { z: 1, x: 0, y: 1 })).toBe('https://b.t.example/1/0/1.png');
  });
});
