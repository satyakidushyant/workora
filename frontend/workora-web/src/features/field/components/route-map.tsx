'use client';

import { timeOf } from '../format';
import { MapsOn } from '../map';
import { FieldMessages as Msg } from '../messages';
import { FieldPointKind, type FieldPoint } from '../types';
import { RouteSketch } from './route-sketch';
import { TileMap, type MapMarker } from './tile-map';

/** The day's route on the map, with check-ins, check-outs and the last place; a sketch when maps are off. */
export function RouteMap({ points, height = 260 }: { points: FieldPoint[]; height?: number }) {
  if (!MapsOn || points.length === 0) return <RouteSketch points={points} />;
  const last = points[points.length - 1]!;
  const markers: MapMarker[] = points.flatMap((p, i): MapMarker[] => p.kind === FieldPointKind.CheckIn
    ? [{ key: `in-${i}`, latitude: p.latitude, longitude: p.longitude, tone: 'checkin', label: Msg.MapCheckIn(timeOf(p.at)) }]
    : p.kind === FieldPointKind.CheckOut
      ? [{ key: `out-${i}`, latitude: p.latitude, longitude: p.longitude, tone: 'checkout', label: Msg.MapCheckOut(timeOf(p.at)) }]
      : []);
  markers.push({ key: 'last', latitude: last.latitude, longitude: last.longitude, tone: 'last', label: Msg.LastPlace(timeOf(last.at)) });
  return <TileMap markers={markers} route={points} height={height} label={Msg.RouteLabel(points.length)} />;
}
