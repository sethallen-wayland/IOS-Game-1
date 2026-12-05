import type { State, Tile } from './types';

type Dim = { w: number; h: number };
export const wrapX = (s: Dim, x: number) => ((x % s.w) + s.w) % s.w;
export const wrapY = (s: Dim, y: number) => ((y % s.h) + s.h) % s.h;
/** Tile index for any coordinate; the world wraps both ways. */
export const idx = (s: Dim, x: number, y: number) => wrapY(s, y) * s.w + wrapX(s, x);
export const xOf = (s: Dim, i: number) => i % s.w;
export const yOf = (s: Dim, i: number) => Math.floor(i / s.w);
export const tileAt = (s: State, x: number, y: number): Tile => s.tiles[idx(s, x, y)];

/** Signed shortest offset from a to b along one wrapped axis. */
export function delta(size: number, a: number, b: number): number {
  let d = (((b - a) % size) + size) % size;
  if (d > size / 2) d -= size;
  return d;
}
/** Steps between two tiles: diagonals count as 1, across either seam. */
export function dist(s: Dim, ax: number, ay: number, bx: number, by: number): number {
  return Math.max(Math.abs(delta(s.w, ax, bx)), Math.abs(delta(s.h, ay, by)));
}
export const distI = (s: Dim, a: number, b: number) => dist(s, a % s.w, Math.floor(a / s.w), b % s.w, Math.floor(b / s.w));

const DIRS = [[-1, -1], [0, -1], [1, -1], [-1, 0], [1, 0], [-1, 1], [0, 1], [1, 1]];
/** The eight neighbouring tile indexes. */
export function neighbors(s: Dim, i: number): number[] {
  const x = i % s.w, y = Math.floor(i / s.w);
  const out: number[] = [];
  for (const [dx, dy] of DIRS) out.push(idx(s, x + dx, y + dy));
  return out;
}
/** Every tile index within `r` steps of (x, y), including the centre. */
export function within(s: Dim, x: number, y: number, r: number): number[] {
  const out: number[] = [];
  const seen = new Set<number>();
  for (let dy = -r; dy <= r; dy++)
    for (let dx = -r; dx <= r; dx++) {
      const i = idx(s, x + dx, y + dy);
      if (!seen.has(i)) { seen.add(i); out.push(i); }
    }
  return out;
}
