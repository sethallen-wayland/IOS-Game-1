import {
  canSeeUnit, cityMaxHp, idx, isCivilian, NEUTRAL, RACES, UNITS, unitDef, QUARTERS, RESOURCE_KIND, RESOURCE_NAME, resourceVisible, tileYield, tileYieldAt,
  type City, type Resource, type State, type Tile, type Unit, type UnitType,
  cityRestless,
} from '../engine';
import { drawGlyph, drawIcon, drawYields, QUARTER_ICON } from './icons';

export const TILE = 64;
/** The map is seen from above and a little to the south: the ground is foreshortened, things on it stand upright. */
export const TILT = 0.72;
/**
 * Tiles are pointy-top hexes, TILE wide (flat side to flat side) and HEX_H tall (point to point).
 * Rows are ROW apart and odd rows sit half a tile to the right, as in the engine's grid.
 */
export const HEX_H = (TILE * 2) / Math.sqrt(3);
export const ROW = HEX_H * 0.75;
/** Corner offsets from a tile's centre, clockwise from the top: N, NE, SE, S, SW, NW. */
export const HEX: [number, number][] = [[0, -HEX_H / 2], [TILE / 2, -HEX_H / 4], [TILE / 2, HEX_H / 4], [0, HEX_H / 2], [-TILE / 2, HEX_H / 4], [-TILE / 2, -HEX_H / 4]];
/** The two corners of the edge facing each neighbour, in the engine's neighbour order NW, NE, W, E, SW, SE. */
export const EDGE: [number, number][] = [[5, 0], [0, 1], [4, 5], [1, 2], [3, 4], [2, 3]];
/** Centre of tile (x, y) in world pixels. Coordinates need not be wrapped: a lap of the world adds exactly one world size. */
export function tileCentre(x: number, y: number): { x: number; y: number } {
  return { x: x * TILE + (y & 1 ? TILE : TILE / 2), y: y * ROW + HEX_H / 2 };
}
/** The k-th neighbour of (x, y), unwrapped, in the engine's order NW, NE, W, E, SW, SE. */
export function hexNeighbor(x: number, y: number, k: number): [number, number] {
  const p = y & 1;
  return k === 0 ? [x + p - 1, y - 1] : k === 1 ? [x + p, y - 1] : k === 2 ? [x - 1, y] : k === 3 ? [x + 1, y] : k === 4 ? [x + p - 1, y + 1] : [x + p, y + 1];
}
/** The neighbour directions in order around a tile, clockwise from NW. */
const RING = [0, 1, 3, 5, 4, 2];
/**
 * Rivers and roads are drawn as lines between neighbouring tiles that carry them. Where three such tiles touch each
 * other the lines would close a triangle; this says which one to leave out (the one opposite the tile with the lowest
 * index), so a cluster is drawn as a branching line that still joins every tile.
 */
export function spareLink(s: State, tx: number, ty: number, e: number, flag: (t: Tile) => boolean | undefined): boolean {
  const i = idx(s, tx, ty), [nx, ny] = hexNeighbor(tx, ty, e), n = idx(s, nx, ny), r = RING.indexOf(e);
  for (const d of [1, 5]) {
    const [cx, cy] = hexNeighbor(tx, ty, RING[(r + d) % 6]);
    const c = idx(s, cx, cy);
    if (c < i && c < n && flag(s.tiles[c])) return true;
  }
  return false;
}
/** The tile under a world pixel (unwrapped): the hex whose centre is nearest. */
export function tileAtPixel(wx: number, wy: number): { x: number; y: number } {
  const r = Math.round((wy - HEX_H / 2) / ROW);
  let bx = 0, by = 0, best = Infinity;
  for (let ty = r - 1; ty <= r + 1; ty++) {
    const tx = Math.round((wx - (ty & 1 ? TILE : TILE / 2)) / TILE);
    const dx = wx - (tx * TILE + (ty & 1 ? TILE : TILE / 2)), dy = wy - (ty * ROW + HEX_H / 2);
    const d = dx * dx + dy * dy;
    if (d < best) { best = d; bx = tx; by = ty; }
  }
  return { x: bx, y: by };
}
/** Size of one lap of the world in world pixels. */
export const worldSize = (s: { w: number; h: number }) => ({ w: s.w * TILE, h: s.h * ROW });
export interface Camera { x: number; y: number; zoom: number }
export interface Effect { i: number; text: string; color: string; t0: number }
export interface Lens { yields: boolean; borders: boolean; resources: boolean }
export interface View {
  cam: Camera;
  width: number;
  height: number;
  player: number;
  vis: Uint8Array;
  /** Tiles whose city, quarter and improvement are concealed (Halflings). */
  hidden: Uint8Array | null;
  selected: number | null;
  moves: Map<number, number> | null;
  unitTargets: Set<number>;
  cityTargets: Set<number>;
  pending: { unit?: number; city?: number } | null;
  /** Quarter placement: tile to the adjacency bonus it would earn. */
  spots: Map<number, number> | null;
  worked: Set<number> | null;
  lens: Lens;
  effects: Effect[];
  now: number;
  /** What each of the player's cities is building, shown under its name. */
  building?: Map<number, { text: string; idle: boolean }>;
}

export const INK = '#18211c';
const PAPER = '#10191b';
const FOG = '#0e1719';
export const NEUTRAL_COLOR = '#8a8170';
export const TERRAIN: Record<Tile['terrain'], string> = {
  grassland: '#7faf52', plains: '#b7b262', desert: '#dfc47c', tundra: '#b4c2bb', mountain: '#8f8778', coast: '#4ea6b6', ocean: '#2b6d92', glacier: '#e3edf1', packice: '#dbe9ef',
};
/** The flat colour of a featured tile when the map is zoomed far out. */
const FEATURE_FILL: Record<string, string> = { forest: '#4a8a45', jungle: '#2f6d3a', oasis: '#5aa58a', ashfield: '#5c5552', blightmoor: '#5d4f68' };
export const RGB: Record<string, [number, number, number]> = {};
for (const k in TERRAIN) { const h = TERRAIN[k as Tile['terrain']]; RGB[k] = [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)]; }

/** Small repeatable jitter so hand-drawn marks differ per tile but never flicker. */
export const jit = (i: number, k: number) => {
  const v = Math.sin(i * 127.1 + k * 311.7) * 43758.5453;
  return v - Math.floor(v);
};

/** Path of a tile's hex. (px, py) is the top-left of the TILE-sized box around the tile's centre; `inset` pulls every side in. */
function hexagon(ctx: CanvasRenderingContext2D, px: number, py: number, inset = 0) {
  const cx = px + TILE / 2, cy = py + TILE / 2, k = 1 - inset / (TILE / 2);
  ctx.beginPath();
  ctx.moveTo(cx + HEX[0][0] * k, cy + HEX[0][1] * k);
  for (let n = 1; n < 6; n++) ctx.lineTo(cx + HEX[n][0] * k, cy + HEX[n][1] * k);
  ctx.closePath();
}
/** Path of a strip just inside the edge facing neighbour `e`, between the fractions f0 and f1 of the way to the centre. */
function edgeBand(ctx: CanvasRenderingContext2D, px: number, py: number, e: number, f0: number, f1: number) {
  const cx = px + TILE / 2, cy = py + TILE / 2, a = HEX[EDGE[e][0]], b = HEX[EDGE[e][1]], k0 = 1 - f0, k1 = 1 - f1;
  ctx.beginPath();
  ctx.moveTo(cx + a[0] * k0, cy + a[1] * k0); ctx.lineTo(cx + b[0] * k0, cy + b[1] * k0);
  ctx.lineTo(cx + b[0] * k1, cy + b[1] * k1); ctx.lineTo(cx + a[0] * k1, cy + a[1] * k1);
  ctx.closePath();
}

let SHADE: CanvasGradient | null = null;
/** Light from the upper left: every tile gets the same soft bevel. */
function shade(ctx: CanvasRenderingContext2D): CanvasGradient {
  if (SHADE) return SHADE;
  const g = ctx.createLinearGradient(0, -5, TILE, TILE + 5);
  g.addColorStop(0, 'rgba(255,255,235,0.22)'); g.addColorStop(0.45, 'rgba(255,255,235,0)'); g.addColorStop(1, 'rgba(10,25,30,0.24)');
  return (SHADE = g);
}
/** Paints a tile's ground, or with `tall` only what stands up from it (peaks and trees). */
function trees(ctx: CanvasRenderingContext2D, i: number, px: number, py: number) {
  const list: [number, number][] = [];
  for (let k = 0; k < 6; k++) list.push([px + 12 + jit(i, k) * 40, py + 22 + jit(i, k + 9) * 34]);
  list.sort((a, b) => a[1] - b[1]);
  for (const [x, y] of list) {
    ctx.fillStyle = 'rgba(10,25,15,0.3)';
    ctx.beginPath(); ctx.ellipse(x + 3, y + 1, 7, 2.6, 0, 0, Math.PI * 2); ctx.fill();
    ctx.fillStyle = '#5a4126'; ctx.fillRect(x - 1, y - 5, 2.4, 6);
    ctx.fillStyle = '#245a31';
    ctx.beginPath(); ctx.moveTo(x - 7, y - 4); ctx.lineTo(x, y - 17); ctx.lineTo(x + 7, y - 4); ctx.closePath(); ctx.fill();
    ctx.fillStyle = '#2f7340';
    ctx.beginPath(); ctx.moveTo(x - 5.5, y - 10); ctx.lineTo(x, y - 21); ctx.lineTo(x + 5.5, y - 10); ctx.closePath(); ctx.fill();
    ctx.fillStyle = '#4c9a52';
    ctx.beginPath(); ctx.moveTo(x - 5.5, y - 10); ctx.lineTo(x, y - 21); ctx.lineTo(x - 0.5, y - 10); ctx.closePath(); ctx.fill();
  }
}
/** Broad, round-crowned jungle trees. */
function jungle(ctx: CanvasRenderingContext2D, i: number, px: number, py: number) {
  const list: [number, number][] = [];
  for (let k = 0; k < 6; k++) list.push([px + 12 + jit(i, k) * 40, py + 22 + jit(i, k + 9) * 34]);
  list.sort((a, b) => a[1] - b[1]);
  for (const [x, y] of list) {
    ctx.fillStyle = 'rgba(10,25,15,0.3)';
    ctx.beginPath(); ctx.ellipse(x + 3, y + 1, 8, 2.8, 0, 0, Math.PI * 2); ctx.fill();
    ctx.fillStyle = '#4a3720'; ctx.fillRect(x - 1, y - 8, 2.4, 9);
    ctx.fillStyle = '#17502a';
    ctx.beginPath(); ctx.ellipse(x, y - 11, 8, 6, 0, 0, Math.PI * 2); ctx.fill();
    ctx.fillStyle = '#2b7a3a';
    ctx.beginPath(); ctx.ellipse(x - 2, y - 13, 5, 4, 0, 0, Math.PI * 2); ctx.fill();
  }
}
/** A palm by the water. */
function palm(ctx: CanvasRenderingContext2D, x: number, y: number) {
  ctx.strokeStyle = '#6b4e2a'; ctx.lineWidth = 2;
  ctx.beginPath(); ctx.moveTo(x, y); ctx.quadraticCurveTo(x + 2, y - 7, x + 1, y - 13); ctx.stroke();
  ctx.strokeStyle = '#2f7d3a'; ctx.lineWidth = 2.2;
  for (const [dx, dy] of [[-7, -1], [7, -1], [-5, 4], [5, 4]]) { ctx.beginPath(); ctx.moveTo(x + 1, y - 13); ctx.quadraticCurveTo(x + 1 + dx / 2, y - 16, x + 1 + dx, y - 13 + dy); ctx.stroke(); }
  ctx.lineWidth = 1.2;
}
function drawTerrain(ctx: CanvasRenderingContext2D, t: Tile, i: number, ox: number, oy: number, tall = false) {
  ctx.translate(ox, oy);
  paintTerrain(ctx, t, i, 0, 0, tall);
  ctx.translate(-ox, -oy);
}
function paintTerrain(ctx: CanvasRenderingContext2D, t: Tile, i: number, px: number, py: number, tall: boolean) {
  if (!tall) {
    ctx.fillStyle = TERRAIN[t.terrain];
    hexagon(ctx, px, py, -0.4); ctx.fill();
    ctx.fillStyle = shade(ctx); ctx.fill();
  }
  ctx.strokeStyle = INK;
  ctx.lineWidth = 1.2;
  ctx.lineCap = 'round';
  ctx.lineJoin = 'round';
  if (t.terrain === 'mountain') {
    if (tall) for (let k = 0; k < 2; k++) {
      const x = px + 6 + k * 20 + jit(i, k) * 6, y = py + 52 - k * 5, w = 30, hgt = 34 - k * 4;
      ctx.fillStyle = 'rgba(10,20,22,0.25)';
      ctx.beginPath(); ctx.ellipse(x + w / 2 + 4, y, w / 2 + 3, 4, 0, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = '#b3aa98';
      ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + w / 2, y - hgt); ctx.lineTo(x + w / 2 + 3, y); ctx.closePath(); ctx.fill();
      ctx.fillStyle = '#6a6459';
      ctx.beginPath(); ctx.moveTo(x + w / 2, y - hgt); ctx.lineTo(x + w, y); ctx.lineTo(x + w / 2 + 3, y); ctx.closePath(); ctx.fill();
      ctx.fillStyle = '#f6f4ee';
      ctx.beginPath(); ctx.moveTo(x + w / 2, y - hgt); ctx.lineTo(x + w / 2 - 5, y - hgt + 11); ctx.lineTo(x + w / 2 - 1, y - hgt + 8); ctx.lineTo(x + w / 2 + 2, y - hgt + 12); ctx.lineTo(x + w / 2 + 5.5, y - hgt + 10); ctx.closePath(); ctx.fill();
      ctx.globalAlpha = 0.55; ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + w / 2, y - hgt); ctx.lineTo(x + w, y); ctx.stroke(); ctx.globalAlpha = 1;
      if (t.volcano) {
        ctx.fillStyle = '#e0542a';
        ctx.beginPath(); ctx.ellipse(x + w / 2, y - hgt + 2, 4, 2.5, 0, 0, Math.PI * 2); ctx.fill();
        ctx.fillStyle = 'rgba(70,60,60,0.45)';
        ctx.beginPath(); ctx.ellipse(x + w / 2 + 4, y - hgt - 8, 6, 4, 0, 0, Math.PI * 2); ctx.fill();
        ctx.beginPath(); ctx.ellipse(x + w / 2 + 9, y - hgt - 15, 5, 3.5, 0, 0, Math.PI * 2); ctx.fill();
      }
    }
    if (!tall && t.volcano) { ctx.fillStyle = 'rgba(60,30,25,0.35)'; hexagon(ctx, px, py, 4); ctx.fill(); }
    return;
  }
  if (t.terrain === 'packice') {
    if (tall) return;
    ctx.fillStyle = '#eef6f9'; ctx.globalAlpha = 0.8;
    for (let k = 0; k < 4; k++) { const x = px + 12 + jit(i, k) * 34, y = py + 16 + jit(i, k + 6) * 36; ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + 9, y - 3); ctx.lineTo(x + 14, y + 3); ctx.lineTo(x + 4, y + 6); ctx.closePath(); ctx.fill(); }
    ctx.globalAlpha = 1;
    return;
  }
  if (t.terrain === 'glacier') {
    if (tall) return;
    ctx.strokeStyle = '#8fb3c4'; ctx.globalAlpha = 0.7;
    for (let k = 0; k < 3; k++) { const x = px + 12 + jit(i, k) * 30, y = py + 18 + k * 12 + jit(i, k + 5) * 5; ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + 6, y + 3); ctx.lineTo(x + 12, y - 1); ctx.lineTo(x + 18, y + 2); ctx.stroke(); }
    ctx.globalAlpha = 1;
    return;
  }
  if (t.terrain === 'coast' || t.terrain === 'ocean') {
    if (tall) return;
    if (t.feature === 'reef') {
      for (let k = 0; k < 7; k++) {
        const x = px + 12 + jit(i, k + 40) * 38, y = py + 16 + jit(i, k + 50) * 34;
        ctx.fillStyle = k % 3 === 0 ? '#e8826e' : k % 3 === 1 ? '#f0c08a' : '#d9667f';
        ctx.globalAlpha = 0.75; ctx.beginPath(); ctx.arc(x, y, 2.2, 0, Math.PI * 2); ctx.fill();
      }
      ctx.globalAlpha = 1;
    }
    ctx.strokeStyle = '#ffffff';
    ctx.globalAlpha = t.terrain === 'ocean' ? 0.16 : 0.3;
    for (let k = 0; k < 2; k++) {
      const x = px + 12 + jit(i, k) * 22, y = py + 22 + k * 20 + jit(i, k + 4) * 6;
      ctx.beginPath(); ctx.moveTo(x, y); ctx.quadraticCurveTo(x + 5, y - 5, x + 10, y); ctx.quadraticCurveTo(x + 15, y + 5, x + 20, y); ctx.stroke();
    }
    ctx.globalAlpha = 1;
    return;
  }
  if (tall) {
    if (t.feature === 'forest') trees(ctx, i, px, py);
    if (t.feature === 'jungle') jungle(ctx, i, px, py);
    if (t.feature === 'oasis') { palm(ctx, px + 18 + jit(i, 1) * 6, py + 30); palm(ctx, px + 40 + jit(i, 2) * 6, py + 26); }
    return;
  }
  if (t.terrain === 'desert') {
    ctx.strokeStyle = '#a8894a'; ctx.globalAlpha = 0.55;
    for (let k = 0; k < 3; k++) { const x = px + 12 + jit(i, k) * 26, y = py + 18 + k * 12 + jit(i, k + 5) * 5; ctx.beginPath(); ctx.moveTo(x, y); ctx.quadraticCurveTo(x + 7, y - 4, x + 14, y); ctx.stroke(); }
    ctx.globalAlpha = 1;
  }
  if (t.terrain === 'tundra') {
    ctx.globalAlpha = 0.6; ctx.fillStyle = '#f2f6f4';
    for (let k = 0; k < 3; k++) { const x = px + 14 + jit(i, k) * 30, y = py + 16 + k * 13 + jit(i, k + 3) * 5; ctx.beginPath(); ctx.ellipse(x, y, 8, 3, 0, 0, Math.PI * 2); ctx.fill(); }
    ctx.globalAlpha = 1;
  }
  if (t.terrain === 'grassland' || t.terrain === 'plains') {
    ctx.strokeStyle = t.terrain === 'grassland' ? '#4f7f33' : '#8a8440'; ctx.globalAlpha = 0.5;
    for (let k = 0; k < 4; k++) { const x = px + 12 + jit(i, k + 20) * 40, y = py + 14 + jit(i, k + 30) * 38; ctx.beginPath(); ctx.moveTo(x - 2, y); ctx.lineTo(x - 3, y - 4); ctx.moveTo(x, y); ctx.lineTo(x, y - 5); ctx.moveTo(x + 2, y); ctx.lineTo(x + 3, y - 4); ctx.stroke(); }
    ctx.globalAlpha = 1;
  }
  ctx.strokeStyle = INK;
  if (t.hills) {
    for (let k = 0; k < 3; k++) {
      const x = px + 10 + jit(i, k) * 26, y = py + 28 + k * 11;
      ctx.fillStyle = 'rgba(255,255,230,0.2)';
      ctx.beginPath(); ctx.ellipse(x + 8, y, 12, 9, 0, Math.PI, 0); ctx.fill();
      ctx.fillStyle = 'rgba(20,30,20,0.2)';
      ctx.beginPath(); ctx.ellipse(x + 12, y, 8, 7, 0, Math.PI, 0); ctx.fill();
      ctx.globalAlpha = 0.45; ctx.beginPath(); ctx.ellipse(x + 8, y, 12, 9, 0, Math.PI, 0); ctx.stroke(); ctx.globalAlpha = 1;
    }
  }
  if (t.feature === 'forest') {
    ctx.fillStyle = 'rgba(20,60,30,0.28)'; hexagon(ctx, px, py, 5); ctx.fill();
  } else if (t.feature === 'jungle') {
    ctx.fillStyle = 'rgba(10,70,30,0.38)'; hexagon(ctx, px, py, 5); ctx.fill();
  } else if (t.feature === 'oasis') {
    ctx.fillStyle = '#3f9fb5';
    ctx.beginPath(); ctx.ellipse(px + 32, py + 36, 13, 7, 0, 0, Math.PI * 2); ctx.fill();
    ctx.fillStyle = 'rgba(80,150,60,0.5)';
    ctx.beginPath(); ctx.ellipse(px + 32, py + 36, 17, 10, 0, 0, Math.PI * 2); ctx.fill();
  } else if (t.feature === 'ashfield') {
    ctx.fillStyle = 'rgba(45,40,42,0.5)'; hexagon(ctx, px, py, 4); ctx.fill();
    ctx.fillStyle = '#c4532b'; ctx.globalAlpha = 0.7;
    for (let k = 0; k < 4; k++) { ctx.beginPath(); ctx.arc(px + 14 + jit(i, k + 60) * 34, py + 18 + jit(i, k + 70) * 32, 1.4, 0, Math.PI * 2); ctx.fill(); }
    ctx.globalAlpha = 1;
  } else if (t.feature === 'blightmoor') {
    ctx.fillStyle = 'rgba(70,55,85,0.55)'; hexagon(ctx, px, py, 4); ctx.fill();
    ctx.strokeStyle = '#2a2230'; ctx.globalAlpha = 0.8;
    for (let k = 0; k < 4; k++) {
      const x = px + 15 + jit(i, k + 80) * 34, y = py + 24 + jit(i, k + 90) * 26;
      ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + 1, y - 9); ctx.moveTo(x + 1, y - 5); ctx.lineTo(x + 5, y - 8); ctx.stroke();
    }
    ctx.globalAlpha = 1;
  } else if (t.feature === 'marsh') {
    ctx.fillStyle = 'rgba(40,110,120,0.4)';
    hexagon(ctx, px, py, 6); ctx.fill();
    ctx.strokeStyle = '#1f4a3a'; ctx.globalAlpha = 0.8;
    for (let k = 0; k < 4; k++) {
      const x = px + 15 + jit(i, k) * 34, y = py + 24 + jit(i, k + 9) * 26;
      ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x, y - 8); ctx.moveTo(x - 3, y); ctx.lineTo(x - 5, y - 6); ctx.moveTo(x + 3, y); ctx.lineTo(x + 5, y - 6); ctx.stroke();
    }
    ctx.globalAlpha = 1;
  }
}

export const RES_CODE: Record<Resource, string> = {
  grain: 'Gr', game: 'Ga', fish: 'Fi', stone: 'St', gems: 'Ge', silk: 'Si', wine: 'Wi', spice: 'Sp', pearls: 'Pe', incense: 'In',
  horses: 'Ho', iron: 'Ir', starmetal: 'Sm', crystal: 'Cr',
};
export const RES_COLOR = { bonus: '#5d8a3c', luxury: '#8a4f9e', strategic: '#5b6470' };
export const IMP_CODE: Record<string, string> = { farm: 'F', mine: 'M', lumbercamp: 'L', pasture: 'P', camp: 'C', quarry: 'Q', plantation: 'Pl', boats: 'B', well: 'W' };

export function badge(ctx: CanvasRenderingContext2D, x: number, y: number, text: string, fill: string, ink: string, square = false) {
  ctx.fillStyle = fill; ctx.strokeStyle = INK; ctx.lineWidth = 1.3;
  ctx.beginPath();
  if (square) ctx.roundRect(x - 9, y - 8, 18, 16, 3); else ctx.arc(x, y, 9.5, 0, Math.PI * 2);
  ctx.fill(); ctx.stroke();
  if (drawGlyph(ctx, text, x, y, 13, ink, fill)) return;
  ctx.fillStyle = ink; ctx.font = '700 10px -apple-system, "Segoe UI", sans-serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
  ctx.fillText(text, x, y + 0.5);
}
/** The sign over a quarter: the icon of what it makes. */
export function quarterSign(ctx: CanvasRenderingContext2D, type: string, x: number, y: number) {
  ctx.fillStyle = 'rgba(16,25,27,0.85)'; ctx.beginPath(); ctx.arc(x, y, 10, 0, Math.PI * 2); ctx.fill();
  const k = QUARTER_ICON[type];
  if (k) drawIcon(ctx, k, x, y, 14); else drawGlyph(ctx, type, x, y, 13, '#f2ead6', '#10191b');
}
export function slash(ctx: CanvasRenderingContext2D, x: number, y: number) {
  ctx.strokeStyle = '#b3261e'; ctx.lineWidth = 3; ctx.beginPath(); ctx.moveTo(x - 9, y + 9); ctx.lineTo(x + 9, y - 9); ctx.stroke();
}

export const GLYPH: Partial<Record<UnitType, UnitType>> = {
  champion: 'swordsman', pikeman: 'spearman', crossbowman: 'archer', trebuchet: 'catapult', ranger: 'scout', archmage: 'mage', galley: 'warship', manofwar: 'warship', warlord: 'swordsman', pathfinder: 'archer', sage: 'mage',
};
/** Pictograms for unit tokens, drawn around (0,0) in a 24px box. */
function glyph(ctx: CanvasRenderingContext2D, type: UnitType) {
  ctx.beginPath();
  switch (GLYPH[type] ?? type) {
    case 'warrior': // axe
      ctx.moveTo(-5, 9); ctx.lineTo(4, -8); ctx.stroke();
      ctx.beginPath(); ctx.moveTo(4, -8); ctx.quadraticCurveTo(12, -6, 8, 2); ctx.lineTo(1, -3); ctx.closePath(); ctx.fill();
      break;
    case 'settler': // wagon
      ctx.rect(-8, -6, 16, 8); ctx.stroke();
      ctx.beginPath(); ctx.arc(-8, -6, 8, -Math.PI / 2, 0); ctx.stroke();
      ctx.beginPath(); ctx.arc(-5, 6, 3, 0, Math.PI * 2); ctx.arc(5, 6, 3, 0, Math.PI * 2); ctx.fill();
      break;
    case 'archer':
      ctx.arc(-3, 0, 10, -Math.PI / 2.4, Math.PI / 2.4); ctx.stroke();
      ctx.beginPath(); ctx.moveTo(-9, 0); ctx.lineTo(9, 0); ctx.moveTo(5, -3.5); ctx.lineTo(9, 0); ctx.lineTo(5, 3.5); ctx.stroke();
      break;
    case 'spearman':
      ctx.moveTo(0, 10); ctx.lineTo(0, -5); ctx.stroke();
      ctx.beginPath(); ctx.moveTo(0, -11); ctx.lineTo(4, -4); ctx.lineTo(-4, -4); ctx.closePath(); ctx.fill();
      break;
    case 'horseman': // horseshoe
      ctx.arc(0, -1, 7.5, Math.PI * 0.85, Math.PI * 0.15); ctx.lineTo(6.5, 8); ctx.moveTo(-7.2, 2.5); ctx.lineTo(-6.5, 8); ctx.stroke();
      break;
    case 'swordsman':
      ctx.moveTo(0, -10); ctx.lineTo(0, 6); ctx.moveTo(-5, 3); ctx.lineTo(5, 3); ctx.moveTo(0, 6); ctx.lineTo(0, 10); ctx.stroke();
      break;
    case 'catapult':
      ctx.moveTo(-9, 8); ctx.lineTo(9, 8); ctx.moveTo(-6, 8); ctx.lineTo(0, -1); ctx.lineTo(6, 8); ctx.moveTo(0, -1); ctx.lineTo(-8, -8); ctx.stroke();
      ctx.beginPath(); ctx.arc(-8, -8, 2.8, 0, Math.PI * 2); ctx.fill();
      break;
    case 'knight': // shield
      ctx.moveTo(-7, -9); ctx.lineTo(7, -9); ctx.lineTo(7, 1); ctx.quadraticCurveTo(7, 8, 0, 11); ctx.quadraticCurveTo(-7, 8, -7, 1); ctx.closePath(); ctx.stroke();
      ctx.beginPath(); ctx.moveTo(0, -9); ctx.lineTo(0, 10); ctx.moveTo(-7, -1); ctx.lineTo(7, -1); ctx.stroke();
      break;
    case 'warship':
      ctx.moveTo(-10, 3); ctx.quadraticCurveTo(0, 13, 10, 3); ctx.closePath(); ctx.fill();
      ctx.beginPath(); ctx.moveTo(0, 2); ctx.lineTo(0, -11); ctx.lineTo(8, -1); ctx.lineTo(0, -1); ctx.stroke();
      break;
    case 'scout': // eye
      ctx.moveTo(-10, 0); ctx.quadraticCurveTo(0, -10, 10, 0); ctx.quadraticCurveTo(0, 10, -10, 0); ctx.stroke();
      ctx.beginPath(); ctx.arc(0, 0, 3, 0, Math.PI * 2); ctx.fill();
      break;
    case 'mage': // star
      for (let k = 0; k < 10; k++) { const r = k % 2 ? 4 : 10, a = -Math.PI / 2 + (k * Math.PI) / 5; ctx.lineTo(Math.cos(a) * r, Math.sin(a) * r); }
      ctx.closePath(); ctx.fill();
      break;
    case 'builder': // hammer
      ctx.moveTo(-6, 9); ctx.lineTo(3, -3); ctx.stroke();
      ctx.beginPath(); ctx.moveTo(-3, -8); ctx.lineTo(8, -1); ctx.lineTo(5, 3); ctx.lineTo(-6, -4); ctx.closePath(); ctx.fill();
      break;
    case 'drakerider': // wings
      ctx.moveTo(-11, -6); ctx.quadraticCurveTo(-4, -4, 0, 6); ctx.quadraticCurveTo(4, -4, 11, -6); ctx.quadraticCurveTo(6, 2, 0, 9); ctx.quadraticCurveTo(-6, 2, -11, -6); ctx.closePath(); ctx.fill();
      break;
  }
}

/** A lit rim and soft shine so tokens read as raised pieces. */
function gloss(ctx: CanvasRenderingContext2D, square: boolean) {
  const g = ctx.createLinearGradient(0, -19, 0, 19);
  g.addColorStop(0, 'rgba(255,255,255,0.34)'); g.addColorStop(0.5, 'rgba(255,255,255,0)'); g.addColorStop(1, 'rgba(0,0,0,0.28)');
  ctx.save();
  ctx.fillStyle = g;
  ctx.beginPath(); if (square) ctx.roundRect(-16, -16, 32, 32, 6); else ctx.arc(0, 0, 18, 0, Math.PI * 2); ctx.fill();
  ctx.strokeStyle = 'rgba(255,255,255,0.5)'; ctx.lineWidth = 1;
  ctx.beginPath(); if (square) ctx.roundRect(-15, -15, 30, 30, 5.5); else ctx.arc(0, 0, 16.6, 0, Math.PI * 2); ctx.stroke();
  ctx.restore();
}
export const DARK_COLOR = '#2a1838', RAIDER_COLOR = '#6e3b22';
export function raceOfOwner(s: State, owner: number) { return owner === NEUTRAL ? null : RACES[s.players[owner].race]; }

function drawUnit(ctx: CanvasRenderingContext2D, s: State, u: Unit, px: number, py: number, mine: boolean, inCity: boolean) {
  const civ = isCivilian(u);
  let cx = px + TILE / 2, cy = py + TILE / 2, scale = 1;
  if (civ) { cx -= 15; cy += 13; scale = 0.62; } else if (inCity) { cx += 14; cy -= 15; scale = 0.78; }
  const race = raceOfOwner(s, u.owner);
  const spent = mine && u.moves <= 0 && (civ || u.attacksLeft <= 0);
  ctx.save();
  ctx.translate(cx, cy); ctx.scale(scale, scale);
  if (u.embarked) {
    ctx.fillStyle = '#6b4f2e';
    ctx.beginPath(); ctx.moveTo(-23, 6); ctx.quadraticCurveTo(0, 30, 23, 6); ctx.closePath(); ctx.fill();
  }
  ctx.fillStyle = 'rgba(5,12,14,0.4)';
  ctx.beginPath(); ctx.ellipse(1, 20, 17, 5.5, 0, 0, Math.PI * 2); ctx.fill();
  ctx.fillStyle = race ? race.color : u.roams === 'thrall' ? DARK_COLOR : u.roams ? RAIDER_COLOR : NEUTRAL_COLOR;
  ctx.strokeStyle = INK;
  ctx.lineWidth = 2;
  if (UNITS[u.type].hero) { ctx.save(); ctx.strokeStyle = '#d9a514'; ctx.lineWidth = 3; ctx.beginPath(); ctx.arc(0, 0, 22.5, 0, Math.PI * 2); ctx.stroke(); ctx.restore(); }
  ctx.beginPath();
  if (civ) ctx.roundRect(-17, -17, 34, 34, 7); else ctx.arc(0, 0, 19, 0, Math.PI * 2);
  ctx.fill(); ctx.stroke();
  gloss(ctx, civ);
  ctx.strokeStyle = ctx.fillStyle = race ? race.ink : '#f4efe2';
  ctx.lineWidth = 2.4; ctx.lineCap = 'round'; ctx.lineJoin = 'round';
  glyph(ctx, u.type);
  const tier = UNITS[u.type].tier;
  if (!civ && tier > 1) for (let k = 0; k < tier; k++) { ctx.beginPath(); ctx.arc((k - (tier - 1) / 2) * 6, 14, 1.8, 0, Math.PI * 2); ctx.fill(); }
  if (u.fortified > 0 && !civ) { ctx.strokeStyle = INK; ctx.lineWidth = 1.5; ctx.setLineDash([3, 3]); ctx.beginPath(); ctx.arc(0, 0, 22.5, 0, Math.PI * 2); ctx.stroke(); ctx.setLineDash([]); }
  if (spent) { ctx.fillStyle = 'rgba(16,25,27,0.5)'; ctx.beginPath(); ctx.arc(0, 0, 21, 0, Math.PI * 2); ctx.fill(); }
  if (mine && u.promos.length < [15, 45, 90].filter((x) => u.xp >= x).length) {
    ctx.fillStyle = '#d9a514'; ctx.strokeStyle = INK; ctx.lineWidth = 1.2;
    ctx.beginPath(); ctx.moveTo(14, -22); ctx.lineTo(20, -12); ctx.lineTo(8, -12); ctx.closePath(); ctx.fill(); ctx.stroke();
  }
  if (u.hp < 100) {
    ctx.fillStyle = INK; ctx.fillRect(-16, 23, 32, 6);
    ctx.fillStyle = u.hp > 60 ? '#5f9e4a' : u.hp > 30 ? '#d6a21f' : '#c2452f';
    ctx.fillRect(-15, 24, (30 * Math.max(0, u.hp)) / 100, 4);
  }
  ctx.restore();
}

function drawCity(ctx: CanvasRenderingContext2D, s: State, c: City, px: number, py: number, making?: { text: string; idle: boolean }) {
  const race = raceOfOwner(s, c.owner);
  const color = race ? race.color : c.dark ? DARK_COLOR : NEUTRAL_COLOR;
  ctx.save();
  ctx.strokeStyle = INK; ctx.lineWidth = 1.8; ctx.lineJoin = 'round';
  if (c.buildings.includes('walls')) {
    ctx.fillStyle = '#b9ad98';
    ctx.fillRect(px + 8, py + 30, TILE - 16, 20); ctx.strokeRect(px + 8, py + 30, TILE - 16, 20);
    for (let k = 0; k < 5; k++) { ctx.fillRect(px + 8 + k * 10.4, py + 24, 6.5, 7); ctx.strokeRect(px + 8 + k * 10.4, py + 24, 6.5, 7); }
  }
  const houses = Math.min(4, 1 + Math.floor(c.size / 3));
  for (let k = 0; k < houses; k++) {
    const hx = px + 9 + k * 10.5, hy = py + 35 - (k % 2) * 6, hw = 11, hh = 12;
    ctx.fillStyle = 'rgba(5,12,14,0.3)'; ctx.fillRect(hx + 2, hy + 3, hw, hh);
    ctx.fillStyle = '#f5ecd6'; ctx.fillRect(hx, hy, hw, hh); ctx.strokeRect(hx, hy, hw, hh);
    ctx.fillStyle = color;
    ctx.beginPath(); ctx.moveTo(hx - 2, hy); ctx.lineTo(hx + hw / 2, hy - 9); ctx.lineTo(hx + hw + 2, hy); ctx.closePath(); ctx.fill(); ctx.stroke();
  }
  ctx.restore();
  cityBanner(ctx, s, c, px, py, making);
}
/** The name plate under a city, with its size, health and capital star. */
export function cityBanner(ctx: CanvasRenderingContext2D, s: State, c: City, px: number, py: number, making?: { text: string; idle: boolean }) {
  const race = raceOfOwner(s, c.owner);
  const color = race ? race.color : c.dark ? DARK_COLOR : NEUTRAL_COLOR;
  ctx.save();
  ctx.strokeStyle = INK; ctx.lineWidth = 1.8; ctx.lineJoin = 'round';
  ctx.font = '600 11px Georgia, "Times New Roman", serif';
  const w = Math.max(44, ctx.measureText(c.name).width + 30);
  const lx = px + TILE / 2 - w / 2, ly = py + TILE - 13;
  ctx.fillStyle = 'rgba(0,0,0,0.35)';
  ctx.beginPath(); ctx.roundRect(lx + 1, ly + 2, w, 15, 7.5); ctx.fill();
  ctx.fillStyle = 'rgba(18,28,30,0.94)';
  ctx.beginPath(); ctx.roundRect(lx, ly, w, 15, 7.5); ctx.fill(); ctx.stroke();
  ctx.fillStyle = color;
  ctx.beginPath(); ctx.roundRect(lx, ly, 19, 15, [7.5, 0, 0, 7.5]); ctx.fill(); ctx.stroke();
  ctx.fillStyle = race ? race.ink : '#fff';
  ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
  ctx.fillText(String(c.size), lx + 9.5, ly + 8);
  ctx.fillStyle = '#f2ead6';
  ctx.fillText(c.name, lx + 19 + (w - 19) / 2, ly + 8);
  const max = cityMaxHp(c);
  if (c.hp < max) {
    ctx.fillStyle = INK; ctx.fillRect(lx + 4, ly - 7, w - 8, 6);
    ctx.fillStyle = c.hp > max * 0.6 ? '#5f9e4a' : c.hp > max * 0.3 ? '#d6a21f' : '#c2452f';
    ctx.fillRect(lx + 5, ly - 6, ((w - 10) * Math.max(0, c.hp)) / max, 4);
  }
  if (making) {
    ctx.font = '600 10px system-ui, sans-serif';
    const mw = ctx.measureText(making.text).width + 14, mx = px + TILE / 2 - mw / 2, my = ly + 17;
    ctx.lineWidth = 1.2;
    ctx.fillStyle = making.idle ? '#e2b64a' : 'rgba(18,28,30,0.9)';
    ctx.beginPath(); ctx.roundRect(mx, my, mw, 13, 6.5); ctx.fill(); ctx.stroke();
    ctx.fillStyle = making.idle ? '#2a2110' : '#cfd8cf';
    ctx.fillText(making.text, px + TILE / 2, my + 7);
    ctx.lineWidth = 1.8;
  }
  if (cityRestless(c)) {
    // a restless city: a red mark at the end of its plate
    ctx.fillStyle = '#c2452f'; ctx.lineWidth = 1.4;
    ctx.beginPath(); ctx.arc(lx + w - 1, ly + 1, 6.5, 0, Math.PI * 2); ctx.fill(); ctx.stroke();
    ctx.fillStyle = '#fff'; ctx.font = '700 10px system-ui, sans-serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
    ctx.fillText('!', lx + w - 1, ly + 1.5);
  }
  if (c.capital) {
    ctx.fillStyle = '#d9a514'; ctx.lineWidth = 1;
    ctx.beginPath();
    for (let k = 0; k < 10; k++) { const r = k % 2 ? 3 : 7, a = -Math.PI / 2 + (k * Math.PI) / 5; ctx.lineTo(px + 14 + Math.cos(a) * r, py + 14 + Math.sin(a) * r); }
    ctx.closePath(); ctx.fill(); ctx.stroke();
  }
  ctx.restore();
}

function drawQuarter(ctx: CanvasRenderingContext2D, t: Tile, color: string, ink: string, px: number, py: number) {
  const x = px + TILE / 2, y = py + TILE / 2 + 2;
  ctx.strokeStyle = INK; ctx.lineWidth = 1.8; ctx.lineJoin = 'round';
  ctx.fillStyle = t.pillaged ? '#b7ab95' : '#f5ecd6';
  ctx.fillRect(x - 15, y - 6, 30, 20); ctx.strokeRect(x - 15, y - 6, 30, 20);
  ctx.fillStyle = t.pillaged ? '#8f8674' : color;
  ctx.beginPath(); ctx.moveTo(x - 19, y - 6); ctx.lineTo(x, y - 22); ctx.lineTo(x + 19, y - 6); ctx.closePath(); ctx.fill(); ctx.stroke();
  quarterSign(ctx, t.quarter!, x, y + 4);
  ctx.fillStyle = ink;
  if (t.pillaged) slash(ctx, x, y);
}

export function draw(ctx: CanvasRenderingContext2D, s: State, v: View): void {
  const p = s.players[v.player];
  ctx.setTransform(1, 0, 0, 1, 0, 0);
  ctx.fillStyle = FOG;
  ctx.fillRect(0, 0, ctx.canvas.width, ctx.canvas.height);
  const dpr = ctx.canvas.width / Math.max(1, v.width);
  const z = v.cam.zoom * dpr;
  ctx.setTransform(z, 0, 0, z * TILT, (v.width / 2) * dpr - v.cam.x * z, (v.height / 2) * dpr - v.cam.y * z * TILT);
  /** Draws something standing on a tile: full height, feet on the tile's lower edge. */
  const up = (py: number, f: () => void) => {
    ctx.save(); ctx.translate(0, py + TILE); ctx.scale(1, 1 / TILT); ctx.translate(0, -(py + TILE));
    f(); ctx.restore();
  };

  // one column to the left for the shifted odd rows; rows above for banners hanging down, a row below for things standing tall
  const x0 = Math.floor((v.cam.x - v.width / 2 / v.cam.zoom) / TILE) - 1, x1 = Math.floor((v.cam.x + v.width / 2 / v.cam.zoom) / TILE);
  const y0 = Math.floor((v.cam.y - v.height / 2 / v.cam.zoom / TILT) / ROW) - 2, y1 = Math.floor((v.cam.y + v.height / 2 / v.cam.zoom / TILT) / ROW) + 1;
  const owners = new Map<number, number>();
  for (const c of s.cities) owners.set(c.id, c.owner);
  const known = (i: number) => p.explored[i] === 1;
  const ownerAt = (tx: number, ty: number): number | undefined => {
    const i = idx(s, tx, ty);
    const t = s.tiles[i];
    if (t.city === undefined || !known(i) || (v.hidden && v.hidden[i])) return undefined;
    return owners.get(t.city);
  };
  const colorOf = (o: number) => (o === NEUTRAL ? NEUTRAL_COLOR : RACES[s.players[o].race].color);
  const each = (f: (tx: number, ty: number, i: number, px: number, py: number) => void) => {
    for (let ty = y0; ty <= y1; ty++) for (let tx = x0; tx <= x1; tx++) f(tx, ty, idx(s, tx, ty), tx * TILE + (ty & 1 ? TILE / 2 : 0), ty * ROW + (HEX_H - TILE) / 2);
  };
  const isWet = (t: Tile) => t.terrain === 'coast' || t.terrain === 'ocean' || t.terrain === 'packice';
  const detail = v.cam.zoom >= 0.45;

  each((tx, ty, i, px, py) => {
    if (!known(i)) {
      if (!detail) return;
      ctx.fillStyle = ty & 1 ? '#131f22' : '#152327';
      hexagon(ctx, px, py, 1); ctx.fill();
      return;
    }
    const t = s.tiles[i];
    if (detail) drawTerrain(ctx, t, i, px, py);
    else { ctx.fillStyle = FEATURE_FILL[t.feature ?? ''] ?? (t.volcano ? '#6e5048' : TERRAIN[t.terrain]); hexagon(ctx, px, py, -0.4); ctx.fill(); }
    const wet = isWet(t);
    // each side takes a little of the ground beyond it, so terrains meet softly (land with land, water with water)
    if (detail) for (let e = 0; e < 6; e++) {
      const [nx, ny] = hexNeighbor(tx, ty, e);
      const ni = idx(s, nx, ny), nt = s.tiles[ni];
      if (!known(ni) || nt.terrain === t.terrain || isWet(nt) !== wet) continue;
      ctx.fillStyle = TERRAIN[nt.terrain];
      ctx.globalAlpha = 0.26; edgeBand(ctx, px, py, e, 0, 0.2); ctx.fill();
      edgeBand(ctx, px, py, e, 0, 0.1); ctx.fill();
      ctx.globalAlpha = 1;
    }
    const o = ownerAt(tx, ty);
    if (o !== undefined && v.lens.borders) {
      ctx.fillStyle = colorOf(o);
      ctx.globalAlpha = wet ? 0.08 : 0.16; hexagon(ctx, px, py); ctx.fill(); ctx.globalAlpha = 1;
    }
    ctx.strokeStyle = 'rgba(8,20,22,0.22)'; ctx.lineWidth = 1;
    hexagon(ctx, px, py, 0.5); ctx.stroke();
    if (detail && wet) for (let e = 0; e < 6; e++) {
      const [nx, ny] = hexNeighbor(tx, ty, e);
      const ni = idx(s, nx, ny);
      if (!known(ni) || isWet(s.tiles[ni])) continue;
      if (e < 2) {
        // the land behind (NW, NE) stands above the water: a bank and a line of surf
        ctx.fillStyle = '#5b4a33'; edgeBand(ctx, px, py, e, 0, 0.2); ctx.fill();
        ctx.fillStyle = 'rgba(10,30,40,0.3)'; edgeBand(ctx, px, py, e, 0.2, 0.34); ctx.fill();
        ctx.fillStyle = 'rgba(255,255,255,0.55)'; edgeBand(ctx, px, py, e, 0.2, 0.25); ctx.fill();
      } else {
        // beside and in front of the water only the surf shows
        ctx.fillStyle = 'rgba(255,255,255,0.4)'; edgeBand(ctx, px, py, e, 0.03, 0.09); ctx.fill();
      }
    }
  });
  // rivers and roads
  const link = (flag: (t: Tile) => boolean | undefined, style: () => void) => {
    style();
    each((tx, ty, i, px, py) => {
      if (!known(i) || !flag(s.tiles[i])) return;
      const cx = px + TILE / 2, cy = py + TILE / 2;
      let linked = false, ends = 0, mouth = false;
      for (let e = 0; e < 6; e++) { const [nx, ny] = hexNeighbor(tx, ty, e); if (flag(s.tiles[idx(s, nx, ny)])) ends++; }
      // each tile lays the half that lies on it: from its centre to the middle of the side facing the neighbour
      for (let e = 0; e < 6; e++) {
        const [nx, ny] = hexNeighbor(tx, ty, e);
        const n = idx(s, nx, ny);
        const nt = s.tiles[n];
        if (flag(nt)) { linked = true; if (spareLink(s, tx, ty, e, flag)) continue; }
        // a river reaches the sea once, where it ends; a road runs into any city beside it
        else if (flag === isRiver ? !isWet(nt) || mouth || ends > 1 : !s.cities.some((c) => idx(s, c.x, c.y) === n)) continue;
        else if (flag === isRiver) mouth = true;
        linked = true;
        const a = HEX[EDGE[e][0]], b = HEX[EDGE[e][1]];
        ctx.beginPath(); ctx.moveTo(cx, cy); ctx.lineTo(cx + (a[0] + b[0]) / 2, cy + (a[1] + b[1]) / 2); ctx.stroke();
      }
      if (!linked) { ctx.beginPath(); ctx.moveTo(cx - 12, cy + 4); ctx.lineTo(cx + 12, cy - 4); ctx.stroke(); }
    });
  };
  const isRiver = (t: Tile) => t.river;
  link(isRiver, () => { ctx.strokeStyle = '#3f9fc0'; ctx.lineWidth = 7; ctx.lineCap = 'round'; ctx.setLineDash([]); });
  link((t) => t.road, () => { ctx.strokeStyle = '#d9c08a'; ctx.lineWidth = 3.5; ctx.lineCap = 'round'; ctx.setLineDash([2, 7]); });
  ctx.setLineDash([]);

  const cityAtI = new Map<number, City>();
  for (const c of s.cities) cityAtI.set(idx(s, c.x, c.y), c);
  if (detail) each((tx, ty, i, px, py) => { if (known(i) && !cityAtI.has(i) && !s.tiles[i].quarter) up(py, () => drawTerrain(ctx, s.tiles[i], i, px, py, true)); });
  // resources, improvements, quarters, borders
  each((tx, ty, i, px, py) => {
    if (!known(i)) return;
    const t = s.tiles[i];
    const concealed = !!(v.hidden && v.hidden[i]);
    const o = ownerAt(tx, ty);
    if (detail && !cityAtI.has(i)) up(py, () => {
      if (t.quarter && !concealed && o !== undefined) { const r = o === NEUTRAL ? null : RACES[s.players[o].race]; drawQuarter(ctx, t, r ? r.color : NEUTRAL_COLOR, r ? r.ink : '#fff', px, py); }
      if (t.resource && v.lens.resources && resourceVisible(s, v.player, t))
        badge(ctx, px + TILE - 19, py + 19, t.resource, RES_COLOR[RESOURCE_KIND[t.resource]], '#fff');
      if (t.ruin) badge(ctx, px + 17, py + TILE - 17, 'ruin', '#d8cfc0', INK);
      if (t.lair) badge(ctx, px + 17, py + TILE - 17, 'lair', RAIDER_COLOR, '#fff');
      if (t.improvement && !concealed) {
        badge(ctx, px + 19, py + 19, t.improvement, t.pillaged ? '#b7ab95' : '#fffaf0', INK, true);
        if (t.pillaged) slash(ctx, px + 19, py + 19);
      }
    });
    if (v.lens.yields && detail && v.vis[i]) up(py, () => {
      const y = v.hidden && v.hidden[i] ? tileYield(s, v.player, { ...t, improvement: undefined, quarter: undefined }) : tileYieldAt(s, v.player, i);
      drawYields(ctx, [['food', y.food], ['production', y.production], ['gold', y.gold], ['mana', y.mana]], px + TILE / 2, py + TILE - 14);
    });
    if (o === undefined || !v.lens.borders) return;
    ctx.strokeStyle = colorOf(o);
    ctx.lineWidth = 3.5; ctx.lineCap = 'round';
    // the sides that face a tile of another owner, or of none
    const cx = px + TILE / 2, cy = py + TILE / 2, k = 1 - 2 / (TILE / 2);
    ctx.beginPath();
    for (let e = 0; e < 6; e++) {
      const [nx, ny] = hexNeighbor(tx, ty, e);
      if (ownerAt(nx, ny) === o) continue;
      const a = HEX[EDGE[e][0]], b = HEX[EDGE[e][1]];
      ctx.moveTo(cx + a[0] * k, cy + a[1] * k); ctx.lineTo(cx + b[0] * k, cy + b[1] * k);
    }
    ctx.stroke();
  });
  each((tx, ty, i, px, py) => {
    const c = cityAtI.get(i);
    if (c && known(i) && !(v.hidden && v.hidden[i])) up(py, () => drawCity(ctx, s, c, px, py, v.building?.get(c.id)));
  });
  // haze over land that is known but not in sight
  ctx.fillStyle = 'rgba(8,16,20,0.38)';
  each((tx, ty, i, px, py) => { if (known(i) && !v.vis[i]) { hexagon(ctx, px, py); ctx.fill(); } });
  // worked tiles, moves and placement spots
  if (v.worked) each((tx, ty, i, px, py) => {
    if (!v.worked!.has(i)) return;
    ctx.fillStyle = 'rgba(255,252,240,0.85)'; ctx.strokeStyle = INK; ctx.lineWidth = 1.5;
    ctx.beginPath(); ctx.arc(px + TILE / 2, py + TILE / 2, 6, 0, Math.PI * 2); ctx.fill(); ctx.stroke();
  });
  if (v.moves) each((tx, ty, i, px, py) => {
    if (!v.moves!.has(i)) return;
    ctx.fillStyle = 'rgba(255,255,255,0.24)'; hexagon(ctx, px, py, 4); ctx.fill();
    ctx.fillStyle = 'rgba(255,255,255,0.92)';
    ctx.beginPath(); ctx.arc(px + TILE / 2, py + TILE / 2, 4.5, 0, Math.PI * 2); ctx.fill();
  });
  if (v.spots) each((tx, ty, i, px, py) => {
    const n = v.spots!.get(i);
    if (n === undefined) return;
    ctx.fillStyle = 'rgba(240,199,94,0.55)'; hexagon(ctx, px, py, 4); ctx.fill();
    ctx.strokeStyle = INK; ctx.lineWidth = 2; hexagon(ctx, px, py, 4); ctx.stroke();
    ctx.fillStyle = INK; ctx.font = '700 20px Georgia, serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
    if (n >= 0) up(py, () => ctx.fillText(`+${n}`, px + TILE / 2, py + TILE / 2));
  });
  // units
  const mil = new Map<number, Unit>(), civ = new Map<number, Unit>();
  for (const u of s.units) if (canSeeUnit(s, v.player, u)) (isCivilian(u) ? civ : mil).set(idx(s, u.x, u.y), u);
  const pulse = 0.5 + 0.5 * Math.sin(v.now / 220);
  each((tx, ty, i, px, py) => {
    if (!v.vis[i]) return;
    const inCity = cityAtI.has(i);
    const veiled = inCity && !!(v.hidden && v.hidden[i]);
    const c = veiled ? undefined : civ.get(i), m = veiled ? undefined : mil.get(i);
    up(py, () => {
    if (c) drawUnit(ctx, s, c, px, py, c.owner === v.player, inCity);
    if (m) drawUnit(ctx, s, m, px, py, m.owner === v.player, inCity);
    if (m && v.unitTargets.has(m.id)) {
      const hot = v.pending?.unit === m.id;
      ctx.strokeStyle = hot ? '#8c1c1c' : '#c2452f'; ctx.lineWidth = hot ? 5 : 3 + pulse;
      ctx.beginPath(); ctx.arc(px + TILE / 2 + (inCity ? 14 : 0), py + TILE / 2 + (inCity ? -15 : 0), inCity ? 20 : 25, 0, Math.PI * 2); ctx.stroke();
    }
    });
    const city = cityAtI.get(i);
    if (city && v.cityTargets.has(city.id)) {
      const hot = v.pending?.city === city.id;
      ctx.strokeStyle = hot ? '#8c1c1c' : '#c2452f'; ctx.lineWidth = hot ? 5 : 3 + pulse;
      hexagon(ctx, px, py, 3); ctx.stroke();
    }
  });
  if (v.selected !== null) each((tx, ty, i, px, py) => {
    if (i !== v.selected) return;
    ctx.strokeStyle = INK; ctx.lineWidth = 6; hexagon(ctx, px, py, 2.5); ctx.stroke();
    ctx.strokeStyle = '#ffd866'; ctx.lineWidth = 3; hexagon(ctx, px, py, 2.5); ctx.stroke();
  });
  // floating numbers
  ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
  for (const e of v.effects) {
    const k = (v.now - e.t0) / 900;
    if (k < 0 || k > 1) continue;
    each((tx, ty, i, px, py) => {
      if (i !== e.i) return;
      ctx.globalAlpha = 1 - k * k;
      ctx.font = '700 22px Georgia, serif';
      ctx.lineWidth = 4; ctx.strokeStyle = PAPER; ctx.fillStyle = e.color;
      up(py, () => { ctx.strokeText(e.text, px + TILE / 2, py + 8 - k * 26); ctx.fillText(e.text, px + TILE / 2, py + 8 - k * 26); });
    });
  }
  ctx.globalAlpha = 1;
}

export const unitLabel = (s: State, u: Unit) => unitDef(s, u).name;
export const resourceLabel = (r: Resource) => RESOURCE_NAME[r];

/** A unit token as a small standalone picture, for menus. */
export function tokenCanvas(type: UnitType, color: string, ink: string, size = 44): HTMLCanvasElement {
  const c = document.createElement('canvas');
  const dpr = Math.min(3, window.devicePixelRatio || 1);
  c.width = c.height = size * dpr;
  c.style.width = c.style.height = `${size}px`;
  const ctx = c.getContext('2d')!;
  ctx.scale((size * dpr) / 44, (size * dpr) / 44);
  ctx.translate(22, 22);
  ctx.fillStyle = color; ctx.strokeStyle = INK; ctx.lineWidth = 2;
  ctx.beginPath(); ctx.arc(0, 0, 19, 0, Math.PI * 2); ctx.fill(); ctx.stroke();
  gloss(ctx, false);
  ctx.strokeStyle = ctx.fillStyle = ink; ctx.lineWidth = 2.4; ctx.lineCap = 'round'; ctx.lineJoin = 'round';
  glyph(ctx, type);
  return c;
}
