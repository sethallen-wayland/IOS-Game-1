import { describe, expect, it } from 'vitest';
import { createGame, dist, distI, idx, MAP_SIZES, neighbors, within, STATE_VERSION } from '../src/engine';
import * as data from '../src/engine/data';

/** Breadth-first distance from `from` to every tile over neighbors(). */
function bfs(g: { w: number; h: number }, from: number): number[] {
  const d = new Array(g.w * g.h).fill(-1);
  d[from] = 0;
  let frontier = [from];
  while (frontier.length) {
    const next: number[] = [];
    for (const c of frontier) for (const n of neighbors(g, c)) if (d[n] < 0) { d[n] = d[c] + 1; next.push(n); }
    frontier = next;
  }
  return d;
}
const GRIDS = [{ w: 10, h: 8 }, { w: 7, h: 6 }, { w: 4, h: 12 }, { w: 13, h: 4 }, { w: 3, h: 2 }];

describe('the hex grid (pointy-top, odd rows shifted right)', () => {
  const g = { w: 10, h: 8 };
  it('lists the six neighbours of an even row as NW, NE, W, E, SW, SE', () => {
    expect(neighbors(g, idx(g, 4, 2))).toEqual([[3, 1], [4, 1], [3, 2], [5, 2], [3, 3], [4, 3]].map(([x, y]) => idx(g, x, y)));
  });
  it('lists the six neighbours of an odd row as NW, NE, W, E, SW, SE', () => {
    expect(neighbors(g, idx(g, 4, 3))).toEqual([[4, 2], [5, 2], [3, 3], [5, 3], [4, 4], [5, 4]].map(([x, y]) => idx(g, x, y)));
  });
  it('wraps neighbours over both seams, keeping the order', () => {
    expect(neighbors(g, idx(g, 0, 0))).toEqual([[9, 7], [0, 7], [9, 0], [1, 0], [9, 1], [0, 1]].map(([x, y]) => idx(g, x, y)));
    expect(neighbors(g, idx(g, 9, 7))).toEqual([[9, 6], [0, 6], [8, 7], [0, 7], [9, 0], [0, 0]].map(([x, y]) => idx(g, x, y)));
  });
  it('has symmetric neighbours everywhere, seams included', () => {
    for (const gr of GRIDS.filter((x) => x.w >= 3 && x.h >= 4)) for (let a = 0; a < gr.w * gr.h; a++) {
      const n = neighbors(gr, a);
      expect(n.length).toBe(6);
      expect(new Set(n).size, `${gr.w}x${gr.h} tile ${a}`).toBe(6);
      expect(n).not.toContain(a);
      for (const b of n) expect(neighbors(gr, b), `${gr.w}x${gr.h} ${a}<->${b}`).toContain(a);
    }
  });
  it('measures the same distance as a breadth-first search over neighbours, for every pair', () => {
    for (const gr of GRIDS) for (let a = 0; a < gr.w * gr.h; a++) {
      const d = bfs(gr, a);
      for (let b = 0; b < gr.w * gr.h; b++) {
        const got = dist(gr, a % gr.w, Math.floor(a / gr.w), b % gr.w, Math.floor(b / gr.w));
        if (got !== d[b]) throw new Error(`${gr.w}x${gr.h}: dist ${a}->${b} is ${got}, search says ${d[b]}`);
        if (distI(gr, a, b) !== got) throw new Error(`distI differs at ${a}->${b}`);
      }
    }
  });
  it('equals the axial formula minimised over the wrapped images', () => {
    const axial = (ax: number, ay: number, bx: number, by: number) => {
      const dq = (bx - (by - (by & 1)) / 2) - (ax - (ay - (ay & 1)) / 2), dr = by - ay;
      return Math.max(Math.abs(dq), Math.abs(dr), Math.abs(dq + dr));
    };
    for (let a = 0; a < g.w * g.h; a++) for (let b = 0; b < g.w * g.h; b++) {
      const ax = a % g.w, ay = Math.floor(a / g.w), bx = b % g.w, by = Math.floor(b / g.w);
      let best = Infinity;
      for (let k = -2; k <= 2; k++) for (let l = -2; l <= 2; l++) best = Math.min(best, axial(ax, ay, bx + k * g.w, by + l * g.h));
      expect(dist(g, ax, ay, bx, by)).toBe(best);
    }
  });
  it('takes coordinates beyond the edges', () => {
    expect(dist(g, -1, -1, 0, 0)).toBe(dist(g, 9, 7, 0, 0));
    expect(dist(g, 3, 2, 13, 10)).toBe(0);
    expect(dist(g, 3, 3, -7, -5)).toBe(0);
  });
  it('within() is exactly the tiles at distance r or less, once each, rows north to south and west to east', () => {
    for (const gr of GRIDS) for (let r = 0; r <= 4; r++) for (let a = 0; a < gr.w * gr.h; a++) {
      const x = a % gr.w, y = Math.floor(a / gr.w);
      const got = within(gr, x, y, r);
      const want: number[] = [];
      for (let b = 0; b < gr.w * gr.h; b++) if (distI(gr, a, b) <= r) want.push(b);
      const label = `${gr.w}x${gr.h} r${r} tile ${a}`;
      expect(new Set(got).size, label).toBe(got.length);
      expect([...got].sort((p, q) => p - q), label).toEqual(want);
    }
    expect(within(g, 4, 2, 0)).toEqual([idx(g, 4, 2)]);
    expect(within(g, 4, 2, 1)).toEqual([[3, 1], [4, 1], [3, 2], [4, 2], [5, 2], [3, 3], [4, 3]].map(([x, y]) => idx(g, x, y)));
    expect(within(g, 4, 3, 1)).toEqual([[4, 2], [5, 2], [3, 3], [4, 3], [5, 3], [4, 4], [5, 4]].map(([x, y]) => idx(g, x, y)));
    expect(within({ w: 40, h: 26 }, 20, 13, 2).length).toBe(19);
    expect(within({ w: 40, h: 26 }, 20, 13, 3).length).toBe(37);
  });
  it('needs an even height: every map size has one and createGame refuses an odd one', () => {
    for (const k of Object.keys(MAP_SIZES)) expect(MAP_SIZES[k as 'duel'].h % 2, k).toBe(0);
    const sizes = data.MAP_SIZES as Record<string, { w: number; h: number; players: number; towns: number; turns: number; name: string }>;
    sizes.odd = { ...sizes.duel, h: 25 };
    try {
      expect(() => createGame({ seed: 1, size: 'odd' as 'duel', players: [{ race: 'humans', ai: true, difficulty: 'normal' }, { race: 'elves', ai: true, difficulty: 'normal' }] })).toThrow(/even/);
    } finally { delete sizes.odd; }
  });
  it('marks hex-map states with a new version', () => {
    expect(STATE_VERSION).toBeGreaterThanOrEqual(6);
  });
});
