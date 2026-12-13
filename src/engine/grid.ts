import type { State, Tile } from './types';

/*
 * The map is a torus of pointy-top hexes stored in a w×h array ("odd-r" offset
 * coordinates): tile (x, y) has index y*w + x and odd rows sit half a tile to
 * the RIGHT. The height must be even so the vertical seam keeps row parity.
 */
type Dim = { w: number; h: number };
export const wrapX = (s: Dim, x: number) => ((x % s.w) + s.w) % s.w;
export const wrapY = (s: Dim, y: number) => ((y % s.h) + s.h) % s.h;
/** Tile index for any coordinate; the world wraps both ways. */
export const idx = (s: Dim, x: number, y: number) => wrapY(s, y) * s.w + wrapX(s, x);
export const xOf = (s: Dim, i: number) => i % s.w;
export const yOf = (s: Dim, i: number) => Math.floor(i / s.w);
export const tileAt = (s: State, x: number, y: number): Tile => s.tiles[idx(s, x, y)];

/**
 * Signed shortest offset from a to b along one wrapped axis of length `size`.
 * On the hex map this is only meaningful by itself for rows (y); a column
 * offset depends on row parity, so use `dist`/`neighbors`/`within` for geometry.
 */
export function delta(size: number, a: number, b: number): number {
  let d = (((b - a) % size) + size) % size;
  if (d > size / 2) d -= size;
  return d;
}
/**
 * Hex steps between two tiles, across either seam.
 * Same value as the axial formula (q = x - (y - (y & 1)) / 2, r = y,
 * d = max(|dq|, |dr|, |dq + dr|)) minimised over the wrapped images of b, but
 * computed in "doubled" coordinates X = 2x + (y & 1), where the row offset
 * wraps over h and the column offset over 2w independently:
 * d = max(|dy|, (|dX| + |dy|) / 2).
 */
export function dist(s: Dim, ax: number, ay: number, bx: number, by: number): number {
  const h = s.h, w2 = s.w * 2;
  let dy = (by - ay) % h;
  if (dy < 0) dy += h;
  if (dy * 2 > h) dy = h - dy;
  let dx = (2 * (bx - ax) + (by & 1) - (ay & 1)) % w2;
  if (dx < 0) dx += w2;
  if (dx > s.w) dx = w2 - dx;
  return dx > dy ? (dx + dy) / 2 : dy + 0; // + 0: never -0
}
export const distI = (s: Dim, a: number, b: number) => dist(s, a % s.w, Math.floor(a / s.w), b % s.w, Math.floor(b / s.w));

/** The six neighbouring tile indexes, in the order NW, NE, W, E, SW, SE. */
export function neighbors(s: Dim, i: number): number[] {
  const w = s.w, h = s.h;
  const x = i % w, y = (i - x) / w;
  const up = (y === 0 ? h - 1 : y - 1) * w, row = y * w, down = (y === h - 1 ? 0 : y + 1) * w;
  const xw = x === 0 ? w - 1 : x - 1, xe = x === w - 1 ? 0 : x + 1;
  // even rows reach up/down-left, odd rows up/down-right
  return y & 1
    ? [up + x, up + xe, row + xw, row + xe, down + x, down + xe]
    : [up + xw, up + x, row + xw, row + xe, down + xw, down + x];
}
/**
 * Every tile index within `r` hex steps of (x, y), including the centre, without
 * duplicates: rows from dy = -r to +r, within a row west to east.
 */
export function within(s: Dim, x: number, y: number, r: number): number[] {
  const out: number[] = [];
  // only a radius that laps the map can meet the same tile twice
  const seen = 2 * r + 1 > s.w || 2 * r + 1 > s.h ? new Set<number>() : null;
  const cx = 2 * x + (y & 1);
  for (let dy = -r; dy <= r; dy++) {
    const yy = y + dy, p = yy & 1;
    const row = wrapY(s, yy) * s.w;
    const span = 2 * r - Math.abs(dy);
    for (let X = cx - span; X <= cx + span; X += 2) {
      const i = row + wrapX(s, (X - p) / 2);
      if (seen) { if (seen.has(i)) continue; seen.add(i); }
      out.push(i);
    }
  }
  return out;
}
