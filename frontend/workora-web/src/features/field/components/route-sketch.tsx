'use client';

import { sketch } from '../format';
import { FieldMessages as Msg } from '../messages';
import { FieldPointKind, type FieldPoint } from '../types';

const Width = 320;
const Height = 200;

/** The day's route drawn to scale, north up: locations as a line, check-ins as filled dots, check-outs as rings. */
export function RouteSketch({ points }: { points: FieldPoint[] }) {
  if (points.length === 0) return <p className="py-8 text-center text-sm text-slate-500">{Msg.NoRoute}</p>;
  const s = sketch(points, Width, Height);
  const last = s[s.length - 1];
  return (
    <svg viewBox={`0 0 ${Width} ${Height}`} role="img" aria-label={Msg.RouteLabel(points.length)}
      className="h-auto w-full rounded-md bg-slate-50 dark:bg-slate-900">
      <polyline points={s.map((p) => `${p.x},${p.y}`).join(' ')} fill="none" strokeWidth={2} strokeLinejoin="round" strokeLinecap="round"
        className="stroke-brand-500" />
      {s.map((p, i) => p.kind === FieldPointKind.CheckIn
        ? <circle key={i} cx={p.x} cy={p.y} r={5} className="fill-emerald-600 stroke-white dark:stroke-slate-900" strokeWidth={2} />
        : p.kind === FieldPointKind.CheckOut
          ? <circle key={i} cx={p.x} cy={p.y} r={5} className="fill-white stroke-emerald-600 dark:fill-slate-900" strokeWidth={2} />
          : null)}
      {last && <circle cx={last.x} cy={last.y} r={4} className="fill-brand-600 stroke-white dark:stroke-slate-900" strokeWidth={2} />}
    </svg>
  );
}
