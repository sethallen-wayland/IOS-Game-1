import * as THREE from 'three';
import { mergeGeometries } from 'three/examples/jsm/utils/BufferGeometryUtils.js';
import { UNITS, type RaceId, type UnitType } from '../engine';
import { GLYPH } from './render';

/** Who a figure belongs to, as far as its looks go. */
export type Folk = RaceId | 'raider' | 'thrall' | 'neutral';
const SKIN: Record<Folk, string> = {
  humans: '#e6b98f', elves: '#f0d3ad', dwarves: '#dba57d', orcs: '#6f9a3e', darkelves: '#9a90c4', lizardfolk: '#4fa58a', halflings: '#ecc39a', drakkull: '#ddd6ca',
  raider: '#b98f6a', thrall: '#6b5a82', neutral: '#d9b48f',
};
/** Width and height of each people, against a human. */
const BUILD: Record<Folk, [number, number]> = {
  humans: [1, 1], elves: [0.88, 1.12], dwarves: [1.22, 0.78], orcs: [1.22, 1.06], darkelves: [0.9, 1.08], lizardfolk: [1.05, 1], halflings: [0.82, 0.74], drakkull: [1, 1.04],
  raider: [1.05, 1], thrall: [1.05, 1.02], neutral: [1, 1],
};
const WOOD = '#7a5a36', METAL = '#c9ced3', DARK = '#3a3128', HIDE = '#8a6b47', CLOTH = '#efe6cf', GOLD = '#e6b422', HORSE = '#7b5535', STONE = '#8d8f92';

class Kit {
  parts: THREE.BufferGeometry[] = [];
  add(g: THREE.BufferGeometry, color: string | THREE.Color, x = 0, y = 0, z = 0, rx = 0, ry = 0, rz = 0): this {
    const geo = g.index ? g.toNonIndexed() : g.clone();
    geo.applyMatrix4(new THREE.Matrix4().compose(new THREE.Vector3(x, y, z), new THREE.Quaternion().setFromEuler(new THREE.Euler(rx, ry, rz)), new THREE.Vector3(1, 1, 1)));
    const c = new THREE.Color(color), n = geo.attributes.position.count, arr = new Float32Array(n * 3);
    for (let i = 0; i < n; i++) { arr[i * 3] = c.r; arr[i * 3 + 1] = c.g; arr[i * 3 + 2] = c.b; }
    geo.setAttribute('color', new THREE.BufferAttribute(arr, 3));
    geo.deleteAttribute('uv');
    this.parts.push(geo);
    return this;
  }
  box(w: number, h: number, d: number, color: string | THREE.Color, x: number, y: number, z: number, rx = 0, ry = 0, rz = 0) { return this.add(new THREE.BoxGeometry(w, h, d), color, x, y, z, rx, ry, rz); }
  ball(r: number, color: string | THREE.Color, x: number, y: number, z: number, sx = 1, sy = 1, sz = 1) { return this.add(new THREE.SphereGeometry(r, 10, 8).scale(sx, sy, sz), color, x, y, z); }
  cone(r: number, h: number, seg: number, color: string | THREE.Color, x: number, y: number, z: number, rx = 0, ry = 0, rz = 0) { return this.add(new THREE.ConeGeometry(r, h, seg), color, x, y, z, rx, ry, rz); }
  rod(r: number, h: number, color: string | THREE.Color, x: number, y: number, z: number, rx = 0, ry = 0, rz = 0) { return this.add(new THREE.CylinderGeometry(r, r, h, 10), color, x, y, z, rx, ry, rz); }
  build(sx: number, sy: number, k: number): THREE.BufferGeometry {
    const g = mergeGeometries(this.parts)!;
    g.scale(sx * k, sy * k, sx * k);
    g.computeVertexNormals();
    return g;
  }
}

/** A person standing at the origin, facing south. `oy` lifts them (onto a horse, say). */
function person(k: Kit, team: THREE.Color, skin: string, tier: number, o: { oy?: number; legs?: boolean; hood?: boolean; hat?: string } = {}) {
  const y = o.oy ?? 0, shade = team.clone().multiplyScalar(0.72);
  if (o.legs !== false) { k.box(0.055, 0.15, 0.065, DARK, -0.042, y + 0.075, 0); k.box(0.055, 0.15, 0.065, DARK, 0.042, y + 0.075, 0); }
  k.box(0.17, 0.17, 0.105, team, 0, y + 0.235, 0);
  k.box(0.045, 0.15, 0.055, shade, -0.108, y + 0.24, 0); k.box(0.045, 0.15, 0.055, shade, 0.108, y + 0.24, 0);
  k.ball(0.066, skin, 0, y + 0.375, 0);
  if (o.hood) k.cone(0.085, 0.12, 8, shade, 0, y + 0.43, -0.01);
  else if (o.hat) k.cone(0.1, 0.05, 10, o.hat, 0, y + 0.435, 0);
  else if (tier >= 2) { k.add(new THREE.SphereGeometry(0.074, 10, 6, 0, Math.PI * 2, 0, Math.PI / 2), METAL, 0, y + 0.385, 0); if (tier >= 3) k.box(0.02, 0.07, 0.09, team, 0, y + 0.48, -0.01); }
}
function shield(k: Kit, team: THREE.Color, y = 0) {
  k.rod(0.09, 0.022, team.clone().lerp(new THREE.Color('#ffffff'), 0.25), -0.125, y + 0.23, 0.075, Math.PI / 2);
  k.rod(0.03, 0.03, METAL, -0.125, y + 0.23, 0.085, Math.PI / 2);
}
function horse(k: Kit, coat: string | THREE.Color) {
  k.box(0.15, 0.15, 0.38, coat, 0, 0.25, 0);
  for (const [x, z] of [[-0.05, 0.14], [0.05, 0.14], [-0.05, -0.14], [0.05, -0.14]]) k.box(0.042, 0.18, 0.042, DARK, x, 0.09, z);
  k.box(0.085, 0.18, 0.09, coat, 0, 0.37, 0.18, 0.55);
  k.box(0.075, 0.08, 0.15, coat, 0, 0.46, 0.28, 0.25);
  k.box(0.03, 0.14, 0.03, DARK, 0, 0.26, -0.21, -0.4);
}

function figure(type: UnitType, folk: Folk, teamHex: string): THREE.BufferGeometry {
  const k = new Kit(), team = new THREE.Color(teamHex), skin = SKIN[folk];
  const def = UNITS[type], tier = def.tier, kind = GLYPH[type] ?? type;
  let [bw, bh] = BUILD[folk];
  switch (kind) {
    case 'warrior':
      person(k, team, skin, tier);
      k.box(0.022, 0.32, 0.022, WOOD, 0.145, 0.3, 0.05); k.box(0.1, 0.09, 0.02, METAL, 0.185, 0.42, 0.05);
      break;
    case 'swordsman':
      person(k, team, skin, Math.max(2, tier)); shield(k, team);
      k.box(0.028, 0.28, 0.014, METAL, 0.145, 0.36, 0.06); k.box(0.09, 0.022, 0.024, DARK, 0.145, 0.22, 0.06);
      break;
    case 'spearman':
      person(k, team, skin, tier); shield(k, team);
      k.box(0.02, 0.64, 0.02, WOOD, 0.145, 0.33, 0.05); k.cone(0.028, 0.08, 6, METAL, 0.145, 0.69, 0.05);
      break;
    case 'archer':
      person(k, team, skin, tier, { hood: true });
      k.add(new THREE.TorusGeometry(0.12, 0.012, 6, 14, Math.PI), WOOD, -0.14, 0.26, 0.07, 0, Math.PI / 2, Math.PI / 2);
      k.box(0.006, 0.24, 0.006, CLOTH, -0.14, 0.26, 0.07);
      k.box(0.05, 0.15, 0.04, HIDE, 0.04, 0.27, -0.075, 0, 0, 0.3);
      break;
    case 'scout':
      person(k, team, skin, 1, { hood: true });
      k.cone(0.13, 0.26, 8, team.clone().multiplyScalar(0.72), 0, 0.2, -0.03);
      k.box(0.02, 0.44, 0.02, WOOD, 0.15, 0.24, 0.04);
      break;
    case 'mage':
      k.cone(0.13, 0.32, 10, team, 0, 0.16, 0);
      k.ball(0.066, skin, 0, 0.375, 0);
      k.cone(0.085, 0.2, 10, team.clone().multiplyScalar(0.7), 0, 0.5, 0); k.rod(0.11, 0.012, team.clone().multiplyScalar(0.7), 0, 0.41, 0);
      k.box(0.02, 0.54, 0.02, WOOD, 0.15, 0.28, 0.04); k.ball(0.045, tier >= 3 ? '#ffd76a' : '#9fe8ff', 0.15, 0.59, 0.04);
      break;
    case 'builder':
      person(k, team, skin, 1, { hat: '#e3b23c' });
      k.box(0.022, 0.24, 0.022, WOOD, 0.145, 0.3, 0.05); k.box(0.1, 0.06, 0.06, STONE, 0.145, 0.43, 0.05);
      break;
    case 'horseman': case 'knight': {
      const armoured = kind === 'knight';
      horse(k, armoured ? '#5a4632' : HORSE);
      if (armoured) { k.box(0.17, 0.11, 0.3, team, 0, 0.24, -0.02); k.box(0.09, 0.09, 0.02, METAL, 0, 0.47, 0.36); }
      person(k, team, skin, armoured ? 3 : tier, { oy: 0.2, legs: false });
      k.box(0.05, 0.14, 0.06, DARK, -0.1, 0.28, 0.02); k.box(0.05, 0.14, 0.06, DARK, 0.1, 0.28, 0.02);
      k.box(0.018, 0.018, armoured ? 0.72 : 0.56, WOOD, 0.15, 0.47, 0.14, -0.12); k.cone(0.026, 0.08, 6, METAL, 0.15, 0.51 + (armoured ? 0.012 : 0), armoured ? 0.52 : 0.44, Math.PI / 2 - 0.12);
      if (armoured) shield(k, team, 0.2);
      bw = 1 + (bw - 1) * 0.5; bh = 1 + (bh - 1) * 0.5;
      break;
    }
    case 'catapult': {
      k.box(0.3, 0.05, 0.44, WOOD, 0, 0.1, 0);
      for (const [x, z] of [[-0.17, 0.15], [0.17, 0.15], [-0.17, -0.15], [0.17, -0.15]]) k.rod(0.085, 0.03, DARK, x, 0.085, z, 0, 0, Math.PI / 2);
      k.box(0.03, 0.26, 0.03, WOOD, -0.11, 0.24, 0.02); k.box(0.03, 0.26, 0.03, WOOD, 0.11, 0.24, 0.02); k.box(0.26, 0.03, 0.03, WOOD, 0, 0.36, 0.02);
      k.box(0.03, 0.03, tier >= 2 ? 0.62 : 0.5, WOOD, 0, 0.36, -0.06, 0.6); k.ball(0.055, STONE, 0, 0.52, -0.27);
      k.box(0.02, 0.2, 0.02, WOOD, 0.13, 0.42, 0.2); k.box(0.012, 0.08, 0.12, team, 0.13, 0.48, 0.14);
      bw = bh = 1;
      break;
    }
    case 'settler': {
      k.box(0.26, 0.08, 0.42, WOOD, 0, 0.15, 0);
      for (const [x, z] of [[-0.15, 0.13], [0.15, 0.13], [-0.15, -0.13], [0.15, -0.13]]) k.rod(0.09, 0.03, DARK, x, 0.09, z, 0, 0, Math.PI / 2);
      k.rod(0.14, 0.38, CLOTH, 0, 0.24, 0, Math.PI / 2);
      k.box(0.285, 0.05, 0.1, team, 0, 0.3, 0); k.box(0.02, 0.26, 0.02, WOOD, 0, 0.45, -0.16); k.box(0.012, 0.09, 0.14, team, 0, 0.53, -0.09);
      bw = bh = 1;
      break;
    }
    case 'warship': {
      k.box(0.24, 0.11, 0.56, WOOD, 0, 0.03, 0); k.cone(0.17, 0.24, 4, WOOD, 0, 0.03, 0.39, Math.PI / 2, Math.PI / 4); k.box(0.2, 0.02, 0.5, '#a57d4f', 0, 0.09, 0);
      k.box(0.024, 0.52, 0.024, DARK, 0, 0.34, 0.02); k.box(0.36, 0.27, 0.016, team, 0, 0.4, 0.04);
      k.box(0.36, 0.04, 0.018, CLOTH, 0, 0.4, 0.045);
      if (tier >= 2) { k.box(0.02, 0.36, 0.02, DARK, 0, 0.26, -0.18); k.box(0.24, 0.18, 0.014, team.clone().multiplyScalar(0.8), 0, 0.32, -0.17); }
      if (tier >= 3) for (const x of [-0.125, 0.125]) for (const z of [-0.12, 0.08]) k.rod(0.022, 0.05, DARK, x, 0.05, z, 0, 0, Math.PI / 2);
      k.box(0.012, 0.06, 0.1, team, 0, 0.63, -0.03);
      bw = bh = 1;
      break;
    }
    case 'drakerider': {
      const hide = team.clone().multiplyScalar(0.62);
      k.ball(0.13, hide, 0, 0.36, 0, 1, 0.85, 2.1);
      k.box(0.08, 0.2, 0.08, hide, 0, 0.47, 0.26, 0.7); k.box(0.09, 0.08, 0.17, hide, 0, 0.56, 0.38, 0.2); k.cone(0.02, 0.07, 5, CLOTH, -0.03, 0.62, 0.34); k.cone(0.02, 0.07, 5, CLOTH, 0.03, 0.62, 0.34);
      k.cone(0.07, 0.34, 6, hide, 0, 0.33, -0.4, -Math.PI / 2);
      k.box(0.4, 0.014, 0.26, team, -0.27, 0.46, 0, 0, 0, -0.38); k.box(0.4, 0.014, 0.26, team, 0.27, 0.46, 0, 0, 0, 0.38);
      k.box(0.22, 0.012, 0.16, team.clone().multiplyScalar(0.85), -0.5, 0.5, -0.03, 0, 0.3, 0.1); k.box(0.22, 0.012, 0.16, team.clone().multiplyScalar(0.85), 0.5, 0.5, -0.03, 0, -0.3, -0.1);
      person(k, team, skin, 2, { oy: 0.28, legs: false });
      bw = bh = 1;
      break;
    }
    default:
      person(k, team, skin, tier);
  }
  if (def.hero) {
    k.rod(0.062, 0.035, GOLD, 0, 0.445, 0);
    k.box(0.17, 0.26, 0.02, team.clone().lerp(new THREE.Color(GOLD), 0.35), 0, 0.2, -0.07, 0.12);
  }
  return k.build(bw, bh, def.hero ? 1.45 : 1.3);
}

const cache = new Map<string, THREE.BufferGeometry>();
/** The modelled figure for a unit of one people in one colour. Built once, then shared. */
export function figureFor(type: UnitType, folk: Folk, team: string): THREE.BufferGeometry {
  const key = `${type}|${folk}|${team}`;
  let g = cache.get(key);
  if (!g) cache.set(key, (g = figure(type, folk, team)));
  return g;
}
export function disposeFigures(): void { for (const g of cache.values()) g.dispose(); cache.clear(); }
