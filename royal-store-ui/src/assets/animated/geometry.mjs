// Axius Store — "Giro" mark geometry. Xi rotated 90°: equal outer bars = walls, middle bar folds 30° = roof.
// All coordinates on a 256 grid.
export const C = { ink: '#101820', emerald: '#34D399', deep: '#059669', mint: '#ECFDF5', steel: '#5B6770' };

export const f = (n) => String(+n.toFixed(2));

// t = bar thickness, gap = perpendicular gap roof→walls, walls = left x of each wall
export const MAIN = { t: 28, angle: 30, apexY: 40, endX: 32, walls: [60, 168], wallW: 28, bottom: 216, gap: 16 };
// Small-size cut (<= 32 px): 16-unit pixel grid (1 px at 16 px), flat wall tops for crisp pixels.
export const SMALL = { t: 32, angle: 30, apexY: 32, endX: 16, walls: [48, 176], wallW: 32, bottom: 224, gap: 24, flatTop: 144 };

/** d = inset per edge (used to thin reversed versions). */
export function geo(g, d = 0) {
  const a = (g.angle * Math.PI) / 180, cos = Math.cos(a), sin = Math.sin(a), tan = Math.tan(a), cx = 128;
  const yc = g.apexY + g.t / 2 / cos;
  const ex = g.endX + (g.t / 2) * sin;
  const L = (cx - ex) / cos - d, h = g.t / 2 - d;
  const Ey = yc + L * sin, xl = cx - L * cos, xr = cx + L * cos;
  const roof = [
    [cx, yc - h / cos], [xr + h * sin, Ey - h * cos], [xr - h * sin, Ey + h * cos],
    [cx, yc + h / cos], [xl + h * sin, Ey + h * cos], [xl - h * sin, Ey - h * cos],
  ];
  const under = (x) => g.apexY + g.t / cos + Math.abs(cx - x) * tan;
  const top = (x) => g.flatTop ?? under(x) + g.gap / cos;
  const wall = (x0) => {
    const x1 = x0 + g.wallW;
    return [[x0 + d, top(x0) + d], [x1 - d, top(x1) + d], [x1 - d, g.bottom - d], [x0 + d, g.bottom - d]];
  };
  return { roof, walls: g.walls.map(wall) };
}

export const poly = (pts, T = [0, 0, 1]) =>
  'M' + pts.map(([x, y]) => `${f(T[0] + x * T[2])} ${f(T[1] + y * T[2])}`).join('L') + 'Z';

export function symbolPaths(g, s, T = [0, 0, 1], d = s.d ?? 0) {
  const G = geo(g, d);
  return `<path fill="${s.roof}" d="${poly(G.roof, T)}"/><path fill="${s.walls}" d="${G.walls.map((w) => poly(w, T)).join('')}"/>`;
}

// ---------- Wordmark: constructed geometric caps (shared alphabet with Axius Tech), cap height 100 ----------
class PB {
  constructor(T) { this.T = T; this.s = ''; }
  x(v) { return f(this.T[0] + v * this.T[2]); }
  y(v) { return f(this.T[1] + v * this.T[2]); }
  M(a, b) { this.s += `M${this.x(a)} ${this.y(b)}`; return this; }
  L(a, b) { this.s += `L${this.x(a)} ${this.y(b)}`; return this; }
  A(rx, ry, sw, a, b) { this.s += `A${f(rx * this.T[2])} ${f(ry * this.T[2])} 0 0 ${sw} ${this.x(a)} ${this.y(b)}`; return this; }
  Z() { this.s += 'Z'; return this; }
  P(pts) { pts.forEach(([a, b], i) => (i ? this.L(a, b) : this.M(a, b))); return this.Z(); }
}

const GLYPH = {
  A(p, s) {
    const w = 96, top = -4, tan = (100 - top) / (w / 2), sx = s / Math.sin(Math.atan(tan));
    p.P([[0, 100], [w / 2, top], [w, 100], [w - sx, 100], [w / 2, 100 - (w / 2 - sx) * tan], [sx, 100]]);
    return w;
  },
  X(p, s) {
    const w = 88, sx = s / Math.sin(Math.atan2(100, w));
    p.P([[0, 0], [sx, 0], [w, 100], [w - sx, 100]]);
    p.P([[w - sx, 0], [w, 0], [sx, 100], [0, 100]]);
    return w;
  },
  I(p, s) { p.P([[0, 0], [s, 0], [s, 100], [0, 100]]); return s; },
  U(p, s) {
    const w = 80, r = w / 2, ri = r - s, cy = 100 - r, o = 1.5;
    p.M(0, 0).L(s, 0).L(s, cy).A(ri, ri + o, 0, r, cy + ri + o).A(ri, ri + o, 0, w - s, cy)
      .L(w - s, 0).L(w, 0).L(w, cy).A(r, r + o, 1, r, 100 + o).A(r, r + o, 1, 0, cy).Z();
    return w;
  },
  S(p, s) {
    const w = 70, H = 100, Ro = (H + s) / 4, Ri = Ro - s;
    p.M(w, 0).L(Ro, 0).A(Ro, Ro, 0, 0, Ro).A(Ro, Ro, 0, Ro, 2 * Ro)
      .L(w - Ro, 2 * Ro).A(Ri, Ri, 1, w - Ro + Ri, H - Ro).A(Ri, Ri, 1, w - Ro, H - s)
      .L(0, H - s).L(0, H).L(w - Ro, H).A(Ro, Ro, 0, w, H - Ro).A(Ro, Ro, 0, w - Ro, (H - s) / 2)
      .L(Ro, (H - s) / 2).A(Ri, Ri, 1, Ro - Ri, Ro).A(Ri, Ri, 1, Ro, s).L(w, s).Z();
    return w;
  },
  T(p, s) {
    const w = 76;
    p.P([[0, 0], [w, 0], [w, s], [(w + s) / 2, s], [(w + s) / 2, 100], [(w - s) / 2, 100], [(w - s) / 2, s], [0, s]]);
    return w;
  },
  E(p, s) {
    const w = 62, m = 54;
    p.P([[0, 0], [w, 0], [w, s], [s, s], [s, (100 - s) / 2], [m, (100 - s) / 2], [m, (100 + s) / 2], [s, (100 + s) / 2],
      [s, 100 - s], [w, 100 - s], [w, 100], [0, 100]]);
    return w;
  },
  // Circular O with 1 u overshoot top and bottom; counter wound opposite (nonzero hole).
  O(p, s) {
    const R = 51, c = 51, ri = R - s;
    p.M(c, -1).A(R, R, 1, c + R, 50).A(R, R, 1, c, 101).A(R, R, 1, c - R, 50).A(R, R, 1, c, -1).Z();
    p.M(c, -1 + s).A(ri, ri, 0, c - ri, 50).A(ri, ri, 0, c, 101 - s).A(ri, ri, 0, c + ri, 50).A(ri, ri, 0, c, -1 + s).Z();
    return 2 * R;
  },
  // R: stem + semicircular bowl (counter as hole) + diagonal leg.
  R(p, s) {
    const w = 72, r = 28, bx = w - r, bh = 2 * r, ri = r - s;
    p.M(0, 0).L(bx, 0).A(r, r, 1, w, r).A(r, r, 1, bx, bh).L(s, bh).L(s, 100).L(0, 100).Z();
    p.M(s, s).L(s, bh - s).L(bx, bh - s).A(ri, ri, 0, bx + ri, r).A(ri, ri, 0, bx, s).Z();
    const y0 = bh - s, a = 34, sx = s / Math.sin(Math.atan2(100 - y0, w - a - s * 1.1));
    p.P([[a, y0], [a + sx, y0], [w, 100], [w - sx, 100]]);
    return w;
  },
};

// [glyph, stroke, space after] — AXIUS bold (16) / STORE light (10), optical spacing
const WORD = [['A', 16, 8], ['X', 16, 20], ['I', 16, 24], ['U', 16, 20], ['S', 16, 44],
  ['S', 10, 12], ['T', 10, 10], ['O', 10, 20], ['R', 10, 18], ['E', 10, 0]];

/** One path per letter, in order. `end` is the letter's right edge, for a typing caret. */
export function wordmarkLetters(T = [0, 0, 1]) {
  let cur = 0;
  return WORD.map(([ch, s, gap]) => {
    const p = new PB([T[0] + cur * T[2], T[1], T[2]]);
    const end = cur + GLYPH[ch](p, s);
    cur = end + gap;
    return { d: p.s, light: s !== 16, end: T[0] + end * T[2] };
  });
}

export function wordmark(T = [0, 0, 1]) {
  const letters = wordmarkLetters(T);
  const join = (light) => letters.filter((l) => l.light === light).map((l) => l.d).join('');
  // The last letter has no space after it, so its edge is the width.
  return { bold: join(false), light: join(true), width: (letters.at(-1).end - T[0]) / T[2] };
}
