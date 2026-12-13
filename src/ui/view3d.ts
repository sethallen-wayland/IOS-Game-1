import { ROW, TILE, type Camera } from './render';

/** How steeply the camera looks down, and how wide it sees. */
export const PITCH = (52 * Math.PI) / 180, FOV = (35 * Math.PI) / 180;
const TH = Math.tan(FOV / 2), SP = Math.sin(PITCH), CP = Math.cos(PITCH);

export interface Rig { cx: number; cy: number; cz: number; tx: number; tz: number; dist: number; aspect: number; vw: number; vh: number }
/** Where the camera stands for a view, in tile widths (map pixels / TILE): x east, y up, z south. */
export function rig(cam: Camera, vw: number, vh: number): Rig {
  const dist = vh / (2 * TH * cam.zoom) / TILE;
  const tx = cam.x / TILE, tz = cam.y / TILE;
  return { cx: tx, cy: dist * SP, cz: tz + dist * CP, tx, tz, dist, aspect: vw / Math.max(1, vh), vw, vh };
}
/** The point of the ground under a screen position, in map pixels. */
export function ground(cam: Camera, vw: number, vh: number, sx: number, sy: number): { x: number; y: number } {
  const r = rig(cam, vw, vh);
  const nx = ((sx / vw) * 2 - 1) * TH * r.aspect, ny = (1 - (sy / vh) * 2) * TH;
  const dy = -SP + ny * CP, dz = -CP - ny * SP;
  const t = -r.cy / dy;
  return { x: (r.cx + nx * t) * TILE, y: (r.cz + dz * t) * TILE };
}
/** Screen position of a point in the world, and how many pixels one tile measures there. */
export function project(r: Rig, X: number, Y: number, Z: number): { x: number; y: number; k: number } {
  const vx = X - r.cx, vy = Y - r.cy, vz = Z - r.cz;
  const zc = -vy * SP - vz * CP, yu = vy * CP - vz * SP;
  const k = r.vh / 2 / (Math.max(0.01, zc) * TH);
  return { x: r.vw / 2 + vx * k, y: r.vh / 2 - yu * k, k };
}
/** The smallest zoom at which the screen shows no part of the wrapping world twice. */
export function leastZoom(vw: number, vh: number, w: number, h: number): number {
  const one: Camera = { x: 0, y: 0, zoom: 1 };
  const a = ground(one, vw, vh, 0, 0), b = ground(one, vw, vh, vw, 0), c = ground(one, vw, vh, 0, vh);
  return Math.max((b.x - a.x) / (w * TILE), (c.y - a.y) / (h * ROW)) * 1.03;
}
