import { geo, type Point, type SymbolGeometry } from '@root/src/assets/animated/geometry.mjs';

/**
 * "Giro" timeline, built only from geometry.mjs:
 *   1. turn   — Ξ (three horizontal bars) turns 90°: outer bars stand up as walls.
 *   2. rise   — middle bar keeps spinning, stretches and climbs to the roof line;
 *               walls settle onto their final cut.
 *   3. fold   — the flat bar folds into the 30° roof (slight overshoot).
 * `p` runs 0 → 1; every stage ends exactly on the static MAIN/SMALL mark.
 */
export interface BrandFrame {
  roof: readonly Point[];
  walls: readonly (readonly Point[])[];
  /** Middle bar already "lit" with the roof colour. */
  lit: boolean;
}

const CX = 128;
const TURN_END = 0.34;
const RISE_END = 0.66;
/** Ξ middle bar is 62.5% of the outer ones. */
const MID_RATIO = 0.625;

const clamp01 = (v: number): number => Math.min(Math.max(v, 0), 1);
const lerp = (a: number, b: number, t: number): number => a + (b - a) * t;
const span = (p: number, from: number, to: number): number => clamp01((p - from) / (to - from));

const easeInOutCubic = (t: number): number =>
  t < 0.5 ? 4 * t ** 3 : 1 - (-2 * t + 2) ** 3 / 2;

const easeOutBack = (t: number): number => {
  const c1 = 1.5;
  const c3 = c1 + 1;
  return 1 + c3 * (t - 1) ** 3 + c1 * (t - 1) ** 2;
};

const rotate = (pts: readonly Point[], deg: number, cx: number, cy: number): Point[] => {
  const a = (deg * Math.PI) / 180;
  const cos = Math.cos(a);
  const sin = Math.sin(a);
  return pts.map(([x, y]): Point => {
    const dx = x - cx;
    const dy = y - cy;
    return [cx + dx * cos - dy * sin, cy + dx * sin + dy * cos];
  });
};

const lerpPoints = (a: readonly Point[], b: readonly Point[], t: number): Point[] =>
  a.map(([x, y], i): Point => [lerp(x, b[i][0], t), lerp(y, b[i][1], t)]);

/** Flat (0°) roof bar of half-length `128 - endX`, top edge at `apexY`, spun `deg` about its centre. */
const flatBar = (g: SymbolGeometry, endX: number, apexY: number, deg: number): Point[] =>
  rotate(geo({ ...g, angle: 0, endX, apexY }).roof, deg, CX, apexY + g.t / 2);

/** Walls standing full-height, as the outer Ξ bars look right after the 90° turn. */
const standingWalls = (g: SymbolGeometry): Point[][] =>
  g.walls.map((x0): Point[] => {
    const x1 = x0 + g.wallW;
    const y0 = g.endX;
    const y1 = 256 - g.endX;
    return [[x0, y0], [x1, y0], [x1, y1], [x0, y1]];
  });

export function brandFrame(g: SymbolGeometry, p: number): BrandFrame {
  const final = geo(g);
  const midEndX = CX - (CX - g.endX) * MID_RATIO;
  const midApexY = CX - g.t / 2;

  // 1. turn: whole Ξ rotates -90° → 0° into the standing position.
  if (p < TURN_END) {
    const t = easeInOutCubic(span(p, 0, TURN_END));
    const r = lerp(-90, 0, t);
    return {
      walls: standingWalls(g).map(w => rotate(w, r, CX, CX)),
      roof: rotate(flatBar(g, midEndX, midApexY, 90), r, CX, CX),
      lit: t > 0.5,
    };
  }

  // 2. rise: middle bar spins 90° → 180° (same shape as 0°) while it grows and climbs.
  if (p < RISE_END) {
    const t = easeInOutCubic(span(p, TURN_END, RISE_END));
    return {
      walls: standingWalls(g).map((w, i) => lerpPoints(w, final.walls[i], t)),
      roof: flatBar(g, lerp(midEndX, g.endX, t), lerp(midApexY, g.apexY, t), lerp(90, 180, t)),
      lit: true,
    };
  }

  // 3. fold: flat bar → final roof angle.
  const t = easeOutBack(span(p, RISE_END, 1));
  return {
    walls: final.walls,
    roof: geo({ ...g, angle: g.angle * t }).roof,
    lit: true,
  };
}
