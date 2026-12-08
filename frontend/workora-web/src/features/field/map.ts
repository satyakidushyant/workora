/**
 * Web Mercator maths for the field map (FR-27.4): map tiles are 256-pixel squares, zoom z has 2^z of them across the world.
 * Pure functions, so the map draws the same on the server and in the browser and can be tested.
 */

export const TileSize = 256;
export const MinZoom = 3;
export const MaxZoom = 18;

/** Where the map's tiles come from; set NEXT_PUBLIC_MAP_TILE_URL to another server, or to "off" to draw routes without a map. */
export const TileUrl = process.env.NEXT_PUBLIC_MAP_TILE_URL ?? 'https://tile.openstreetmap.org/{z}/{x}/{y}.png';
export const TileAttribution = process.env.NEXT_PUBLIC_MAP_ATTRIBUTION ?? '© OpenStreetMap contributors';
export const MapsOn = TileUrl.trim().toLowerCase() !== 'off' && TileUrl.trim() !== '';

/** What the map shows: the zoom and the world pixel at the middle of the view. */
export interface MapView {
  zoom: number;
  cx: number;
  cy: number;
}

export interface LatLon {
  latitude: number;
  longitude: number;
}

/** A tile to draw and where its top-left corner goes in the view. */
export interface Tile {
  key: string;
  z: number;
  x: number;
  y: number;
  left: number;
  top: number;
}

const clamp = (v: number, lo: number, hi: number) => Math.min(hi, Math.max(lo, v));

/** World pixel of a place at a zoom. */
export function project(p: LatLon, zoom: number): { x: number; y: number } {
  const size = TileSize * 2 ** zoom;
  const sin = clamp(Math.sin((p.latitude * Math.PI) / 180), -0.9999, 0.9999);
  return {
    x: ((p.longitude + 180) / 360) * size,
    y: (0.5 - Math.log((1 + sin) / (1 - sin)) / (4 * Math.PI)) * size,
  };
}

/** The closest view that shows every place with <paramref name="pad"/> pixels to spare; one place is shown at zoom 15. */
export function fitView(points: LatLon[], width: number, height: number, pad = 32, single = 15): MapView {
  if (points.length === 0) return { zoom: MinZoom, ...centerOf({ latitude: 22, longitude: 79 }, MinZoom) };
  const base = points.map((p) => project(p, 0));
  const xs = base.map((b) => b.x);
  const ys = base.map((b) => b.y);
  const [minX, maxX, minY, maxY] = [Math.min(...xs), Math.max(...xs), Math.min(...ys), Math.max(...ys)];
  let zoom = single;
  if (maxX - minX > 0 || maxY - minY > 0) {
    zoom = MinZoom;
    for (let z = MaxZoom - 1; z >= MinZoom; z--) {
      const k = 2 ** z;
      if ((maxX - minX) * k <= width - 2 * pad && (maxY - minY) * k <= height - 2 * pad) { zoom = z; break; }
    }
  }
  const k = 2 ** zoom;
  return { zoom, cx: ((minX + maxX) / 2) * k, cy: ((minY + maxY) / 2) * k };
}

function centerOf(p: LatLon, zoom: number) {
  const w = project(p, zoom);
  return { cx: w.x, cy: w.y };
}

/** Where a place is drawn in a view of this size. */
export function toScreen(p: LatLon, view: MapView, width: number, height: number): { x: number; y: number } {
  const w = project(p, view.zoom);
  return { x: Math.round((w.x - view.cx + width / 2) * 10) / 10, y: Math.round((w.y - view.cy + height / 2) * 10) / 10 };
}

/** The tiles that cover the view; x wraps round the world, rows beyond the poles are left out. */
export function tilesFor(view: MapView, width: number, height: number): Tile[] {
  const n = 2 ** view.zoom;
  const left = view.cx - width / 2;
  const top = view.cy - height / 2;
  const tiles: Tile[] = [];
  for (let ty = Math.floor(top / TileSize); ty <= Math.floor((top + height - 1) / TileSize); ty++) {
    if (ty < 0 || ty >= n) continue;
    for (let tx = Math.floor(left / TileSize); tx <= Math.floor((left + width - 1) / TileSize); tx++) {
      const x = ((tx % n) + n) % n;
      tiles.push({ key: `${view.zoom}/${tx}/${ty}`, z: view.zoom, x, y: ty, left: Math.round(tx * TileSize - left), top: Math.round(ty * TileSize - top) });
    }
  }
  return tiles;
}

/** Zooms in (+1) or out (-1) about the middle of the view. */
export function zoomBy(view: MapView, delta: number): MapView {
  const zoom = clamp(view.zoom + delta, MinZoom, MaxZoom);
  const k = 2 ** (zoom - view.zoom);
  return { zoom, cx: view.cx * k, cy: view.cy * k };
}

/** Moves the map with the pointer: dragging right shows what is to the west. */
export function panBy(view: MapView, dx: number, dy: number): MapView {
  const size = TileSize * 2 ** view.zoom;
  return { ...view, cx: view.cx - dx, cy: clamp(view.cy - dy, 0, size) };
}

/** The tile's address from a template with {z}, {x} and {y} (and {s}, a subdomain, when the server has them). */
export function tileUrl(template: string, t: Pick<Tile, 'z' | 'x' | 'y'>): string {
  return template.replace('{z}', String(t.z)).replace('{x}', String(t.x)).replace('{y}', String(t.y))
    .replace('{s}', 'abc'[(t.x + t.y) % 3] ?? 'a');
}
