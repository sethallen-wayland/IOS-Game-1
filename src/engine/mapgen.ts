import { FREE_TOWN_NAMES, MAP_SIZES, RESOURCE_KIND } from './data';
import { makeAsh } from './biomes';
import { isOpenLand, isWater } from './core';
import { dist, neighbors, within } from './grid';
import { rand, randInt } from './rng';
import { NEUTRAL, type RaceId, type Resource, type State, type Tile } from './types';

/** Smooth noise that tiles seamlessly across both map seams. */
function torusNoise(s: State, cells: number): Float32Array {
  const nx = Math.max(2, Math.round(s.w / cells)), ny = Math.max(2, Math.round(s.h / cells));
  const lat = new Float32Array(nx * ny);
  for (let i = 0; i < lat.length; i++) lat[i] = rand(s);
  const out = new Float32Array(s.w * s.h);
  const sm = (t: number) => t * t * (3 - 2 * t);
  for (let y = 0; y < s.h; y++)
    for (let x = 0; x < s.w; x++) {
      const u = (x / s.w) * nx, v = (y / s.h) * ny;
      const x0 = Math.floor(u), y0 = Math.floor(v);
      const fx = sm(u - x0), fy = sm(v - y0);
      const g = (ix: number, iy: number) => lat[(iy % ny) * nx + (ix % nx)];
      const a = g(x0, y0) * (1 - fx) + g(x0 + 1, y0) * fx;
      const b = g(x0, y0 + 1) * (1 - fx) + g(x0 + 1, y0 + 1) * fx;
      out[y * s.w + x] = a * (1 - fy) + b * fy;
    }
  return out;
}
function fbm(s: State, cells: number): Float32Array {
  const a = torusNoise(s, cells), b = torusNoise(s, cells / 2), c = torusNoise(s, cells / 4);
  const out = new Float32Array(a.length);
  for (let i = 0; i < out.length; i++) out[i] = a[i] * 0.55 + b[i] * 0.3 + c[i] * 0.15;
  return out;
}
function quantile(v: Float32Array, q: number, mask?: (i: number) => boolean): number {
  const arr: number[] = [];
  for (let i = 0; i < v.length; i++) if (!mask || mask(i)) arr.push(v[i]);
  arr.sort((a, b) => a - b);
  return arr.length ? arr[Math.min(arr.length - 1, Math.floor(q * arr.length))] : 0;
}

/** Open-land tiles connected to `from` (through the six hex neighbours), mountains and water blocking. */
function landComponent(s: State, from: number): Set<number> {
  const seen = new Set<number>([from]);
  const q = [from];
  while (q.length) {
    const c = q.pop()!;
    for (const n of neighbors(s, c)) if (!seen.has(n) && isOpenLand(s.tiles[n])) { seen.add(n); q.push(n); }
  }
  return seen;
}
function largestComponent(s: State): Set<number> {
  let best = new Set<number>();
  const done = new Set<number>();
  for (let i = 0; i < s.tiles.length; i++) {
    if (done.has(i) || !isOpenLand(s.tiles[i])) continue;
    const c = landComponent(s, i);
    for (const k of c) done.add(k);
    if (c.size > best.size) best = c;
  }
  return best;
}

const LUXURIES: Resource[] = ['gems', 'silk', 'wine', 'spice', 'incense'];
function resourceFits(t: Tile, r: Resource): boolean {
  if (t.resource || t.terrain === 'mountain') return false;
  if (r === 'fish' || r === 'pearls') return t.terrain === 'coast';
  if (isWater(t) || t.terrain === 'glacier') return false;
  if (r === 'game') return t.feature === 'forest' || t.feature === 'jungle' || t.terrain === 'tundra';
  // jungle hides the richest luxuries; ash is full of ore
  if (t.feature === 'jungle') return r === 'silk' || r === 'spice' || r === 'incense';
  if (t.feature === 'ashfield') return r === 'iron' || r === 'starmetal';
  if (t.feature) return false;
  switch (r) {
    case 'grain': return (t.terrain === 'grassland' || t.terrain === 'plains') && !t.hills;
    case 'stone': return t.terrain !== 'grassland' || !!t.hills;
    case 'gems': case 'iron': case 'starmetal': return !!t.hills || t.terrain === 'desert' || t.terrain === 'tundra';
    case 'horses': return (t.terrain === 'grassland' || t.terrain === 'plains') && !t.hills;
    case 'crystal': return true;
    default: return !t.hills && t.terrain !== 'tundra';
  }
}

function terrain(s: State, landShare: number): void {
  const elev = fbm(s, 10), moist = fbm(s, 8), temp = fbm(s, 14), rough = fbm(s, 5);
  const sea = quantile(elev, 1 - landShare);
  const isLandI = (i: number) => elev[i] > sea;
  const peak = quantile(rough, 0.91, isLandI), hill = quantile(rough, 0.74, isLandI);
  const cold = quantile(temp, 0.12, isLandI), hot = quantile(temp, 0.86, isLandI);
  const frozen = quantile(temp, 0.04, isLandI), coolThird = quantile(temp, 0.33);
  const wet = quantile(moist, 0.62, isLandI), soaked = quantile(moist, 0.93, isLandI), dry = quantile(moist, 0.4, isLandI);
  s.tiles = [];
  for (let i = 0; i < s.w * s.h; i++) {
    if (!isLandI(i)) { s.tiles.push({ terrain: 'ocean' }); continue; }
    if (rough[i] > peak) { s.tiles.push({ terrain: 'mountain' }); continue; }
    const t: Tile = { terrain: 'grassland' };
    if (temp[i] < frozen) { s.tiles.push({ terrain: 'glacier' }); continue; }
    if (temp[i] < cold) t.terrain = 'tundra';
    else if (temp[i] > hot && moist[i] < wet) t.terrain = 'desert';
    else if (moist[i] < dry) t.terrain = 'plains';
    if (rough[i] > hill) t.hills = true;
    if (t.terrain !== 'desert') {
      if (moist[i] > soaked && !t.hills && t.terrain !== 'tundra') t.feature = 'marsh';
      else if (moist[i] > wet) t.feature = temp[i] > hot ? 'jungle' : 'forest';
    }
    s.tiles.push(t);
  }

  for (let i = 0; i < s.tiles.length; i++)
    if (s.tiles[i].terrain === 'ocean' && neighbors(s, i).some((n) => !isWater(s.tiles[n]))) s.tiles[i].terrain = 'coast';
  // rivers run downhill from rough ground to the sea
  const rivers = Math.round((s.w * s.h) / 170);
  for (let r = 0; r < rivers; r++) {
    let cur = randInt(s, s.tiles.length);
    if (!isOpenLand(s.tiles[cur]) || rough[cur] < hill) continue;
    const path: number[] = [];
    for (let step = 0; step < 24; step++) {
      path.push(cur);
      let next = -1, low = Infinity;
      for (const n of neighbors(s, cur)) {
        if (path.includes(n) || s.tiles[n].terrain === 'mountain') continue;
        const e = isWater(s.tiles[n]) ? -1 : elev[n] + rand(s) * 0.02;
        if (e < low) { low = e; next = n; }
      }
      if (next < 0 || isWater(s.tiles[next])) break;
      cur = next;
    }
    if (path.length >= 3) for (const i of path) s.tiles[i].river = true;
  }
  // the coldest open sea freezes over
  const iceSea = quantile(temp, 0.05, (i) => !isLandI(i));
  for (let i = 0; i < s.tiles.length; i++) if (s.tiles[i].terrain === 'ocean' && temp[i] < iceSea) s.tiles[i] = { terrain: 'packice' };
  volcanoes(s);
  oases(s);
  reefs(s, temp, coolThird);
}

/** One smouldering peak in some long mountain ranges, ringed with ash. */
function volcanoes(s: State): void {
  const done = new Set<number>();
  const ranges: number[][] = [];
  for (let i = 0; i < s.tiles.length; i++) {
    if (done.has(i) || s.tiles[i].terrain !== 'mountain') continue;
    const group = [i]; done.add(i);
    for (let k = 0; k < group.length; k++)
      for (const n of neighbors(s, group[k])) if (!done.has(n) && s.tiles[n].terrain === 'mountain') { done.add(n); group.push(n); }
    if (group.length >= 5) ranges.push(group);
  }
  const most = Math.max(1, Math.min(3, Math.round((s.w * s.h) / 1500)));
  let made = 0;
  for (const g of ranges) {
    if (made >= most) break;
    if (made > 0 && rand(s) < 0.4) continue;
    const peak = g[randInt(s, g.length)];
    s.tiles[peak].volcano = true; made++;
    for (const n of within(s, peak % s.w, Math.floor(peak / s.w), 2)) if (n !== peak) makeAsh(s.tiles[n]);
  }
}
/** Desert springs: most beside rivers, and one in any wide desert that has none. */
function oases(s: State): void {
  const has = (i: number, r: number) => within(s, i % s.w, Math.floor(i / s.w), r).some((k) => s.tiles[k].feature === 'oasis');
  for (let i = 0; i < s.tiles.length; i++) {
    const t = s.tiles[i];
    if (t.terrain !== 'desert' || t.feature || has(i, 3)) continue;
    const wet = !!t.river || neighbors(s, i).some((n) => s.tiles[n].river);
    if (rand(s) < (wet ? 0.25 : 0)) t.feature = 'oasis';
  }
  for (let i = 0; i < s.tiles.length; i++) {
    const t = s.tiles[i];
    if (t.terrain !== 'desert' || t.feature || has(i, 4)) continue;
    const dry = within(s, i % s.w, Math.floor(i / s.w), 2).filter((k) => s.tiles[k].terrain === 'desert').length;
    if (dry >= 9) t.feature = 'oasis';
  }
}
/** Coral off warm shores. */
function reefs(s: State, temp: Float32Array, coolThird: number): void {
  for (let i = 0; i < s.tiles.length; i++) {
    const t = s.tiles[i];
    if (t.terrain !== 'coast' || temp[i] < coolThird) continue;
    const warm = neighbors(s, i).some((n) => { const o = s.tiles[n]; return o.terrain === 'grassland' || o.terrain === 'plains' || o.feature === 'jungle'; });
    if (warm && rand(s) < 1 / 6) t.feature = 'reef';
  }
}

function scatterResources(s: State): void {
  const land = s.tiles.filter((t) => isOpenLand(t)).length;
  const plan: [Resource, number][] = [
    ['grain', land / 45], ['game', land / 55], ['stone', land / 60], ['fish', land / 45],
    ['horses', land / 80], ['iron', land / 80], ['starmetal', land / 140], ['crystal', land / 90], ['pearls', land / 120],
    ...LUXURIES.map((l) => [l, land / 110] as [Resource, number]),
  ];
  for (const [r, n] of plan) {
    let placed = 0;
    for (let tries = 0; placed < n && tries < n * 40; tries++) {
      const i = randInt(s, s.tiles.length);
      const t = s.tiles[i];
      if (!resourceFits(t, r)) continue;
      if (neighbors(s, i).some((k) => s.tiles[k].resource)) continue;
      t.resource = r; placed++;
    }
  }
}

function pick<T>(s: State, arr: T[]): T { return arr[randInt(s, arr.length)]; }

/** Shapes the land around a start so the race's opening is always playable. */
function fitStart(s: State, i: number, race: RaceId): void {
  const x = i % s.w, y = Math.floor(i / s.w);
  const c = s.tiles[i];
  c.terrain = 'plains'; delete c.hills; delete c.feature; delete c.resource; c.river = true;
  const ring1 = neighbors(s, i);
  const near = within(s, x, y, 2).filter((k) => k !== i);
  for (const k of ring1) {
    const t = s.tiles[k];
    if (isWater(t)) continue;
    if (t.terrain === 'mountain' || t.terrain === 'desert' || t.terrain === 'tundra' || t.terrain === 'glacier') { t.terrain = rand(s) < 0.5 ? 'grassland' : 'plains'; delete t.volcano; }
    if (t.feature === 'marsh' || t.feature === 'ashfield' || t.feature === 'oasis') delete t.feature;
  }
  const freeLand = () => near.filter((k) => { const t = s.tiles[k]; return isOpenLand(t) && !t.resource; });
  const count = (f: (t: Tile) => boolean) => near.filter((k) => f(s.tiles[k])).length;
  const place = (r: Resource) => {
    const spots = freeLand();
    if (!spots.length) return;
    const t = s.tiles[pick(s, spots)];
    delete t.feature; delete t.hills;
    if (t.terrain === 'desert' || t.terrain === 'tundra' || t.terrain === 'glacier') t.terrain = 'plains';
    if (r === 'stone' || r === 'gems' || r === 'iron') t.hills = true;
    if (r === 'game') t.feature = 'forest';
    t.resource = r;
  };
  while (count((t) => !!t.resource && RESOURCE_KIND[t.resource] === 'bonus') < 2 && freeLand().length) place(pick(s, ['grain', 'game', 'stone'] as Resource[]));
  if (count((t) => !!t.resource && RESOURCE_KIND[t.resource] === 'luxury') < 1) place(pick(s, ['silk', 'wine', 'spice', 'incense', 'gems'] as Resource[]));
  const wide = within(s, x, y, 5);
  if (!wide.some((k) => s.tiles[k].resource === 'horses' || s.tiles[k].resource === 'iron')) {
    const spots = wide.filter((k) => { const t = s.tiles[k]; return isOpenLand(t) && !t.resource && k !== i; });
    if (spots.length) {
      const t = s.tiles[pick(s, spots)];
      delete t.feature;
      if (rand(s) < 0.5) { t.resource = 'horses'; delete t.hills; if (t.terrain !== 'grassland') t.terrain = 'plains'; }
      else { t.resource = 'iron'; t.hills = true; }
    }
  }
  const outer = near.filter((k) => dist(s, x, y, k % s.w, Math.floor(k / s.w)) === 2 && !s.tiles[k].resource && isOpenLand(s.tiles[k]));
  if ((race === 'dwarves' || race === 'drakkull') && !near.some((k) => s.tiles[k].terrain === 'mountain') && outer.length) {
    const t = s.tiles[pick(s, outer)];
    t.terrain = 'mountain'; delete t.hills; delete t.feature; delete t.river; delete t.resource;
  }
  if (race === 'lizardfolk' && !near.some((k) => s.tiles[k].terrain === 'coast' || s.tiles[k].feature === 'marsh')) {
    for (const k of outer.slice(0, 2)) { const t = s.tiles[k]; if (t.terrain === 'mountain') continue; delete t.hills; t.terrain = 'grassland'; t.feature = 'marsh'; }
  }
  if (race === 'elves') {
    const spots = near.filter((k) => { const t = s.tiles[k]; return isOpenLand(t) && (!t.feature || t.feature === 'jungle' || t.feature === 'ashfield') && (!t.resource || t.resource === 'game'); });
    while (count((t) => t.feature === 'forest') < 4 && spots.length) {
      const t = s.tiles[spots.splice(randInt(s, spots.length), 1)[0]];
      if (t.terrain === 'desert') t.terrain = 'plains';
      t.feature = 'forest';
    }
  }
}

export interface MapResult { starts: number[]; towns: number[] }

/** Fills `s.tiles` and returns start sites (one per race given) and free-town sites. */
export function generateMap(s: State, races: RaceId[]): MapResult {
  const cfg = MAP_SIZES[s.size];
  for (let attempt = 0; ; attempt++) {
    s.rng = (s.seed + attempt * 7919) >>> 0;
    terrain(s, Math.min(0.75, 0.52 + attempt * 0.03));
    scatterResources(s);
    const main = largestComponent(s);
    const sites = [...main].filter((i) => {
      const t = s.tiles[i];
      // mostly open ground around: 4 of the 6 neighbours (it was 5 of 8 on the square grid)
      // and well clear of any volcano
      return !t.hills && neighbors(s, i).filter((n) => isOpenLand(s.tiles[n])).length >= 4
        && !within(s, i % s.w, Math.floor(i / s.w), 3).some((k) => s.tiles[k].volcano);
    }).sort((a, b) => a - b);
    if (sites.length < races.length * 12 && attempt < 12) continue;
    // spread the starts: keep the best of several farthest-point picks
    let starts: number[] = [], spread = -1;
    for (let tryN = 0; tryN < 6; tryN++) {
      const chosen = [pick(s, sites)];
      while (chosen.length < races.length) {
        let bi = -1, bd = -1;
        for (let k = 0; k < 60; k++) {
          const c = pick(s, sites);
          const d = Math.min(...chosen.map((o) => dist(s, c % s.w, Math.floor(c / s.w), o % s.w, Math.floor(o / s.w))));
          if (d > bd) { bd = d; bi = c; }
        }
        chosen.push(bi);
      }
      let min = Infinity;
      for (let a = 0; a < chosen.length; a++)
        for (let b = a + 1; b < chosen.length; b++)
          min = Math.min(min, dist(s, chosen[a] % s.w, Math.floor(chosen[a] / s.w), chosen[b] % s.w, Math.floor(chosen[b] / s.w)));
      if (min > spread) { spread = min; starts = chosen; }
    }
    if (spread < 8 && attempt < 12) continue;
    starts.forEach((i, k) => fitStart(s, i, races[k]));
    // fitting may raise a mountain: make sure everyone can still reach everyone
    const comp = landComponent(s, starts[0]);
    if (!starts.every((i) => comp.has(i)) && attempt < 12) continue;
    const towns: number[] = [];
    const far = (i: number, list: number[], d: number) => list.every((o) => dist(s, i % s.w, Math.floor(i / s.w), o % s.w, Math.floor(o / s.w)) >= d);
    for (let tries = 0; towns.length < cfg.towns && tries < 6000; tries++) {
      const i = pick(s, sites);
      if (!comp.has(i) || !isOpenLand(s.tiles[i]) || s.tiles[i].resource) continue;
      const ease = Math.floor(tries / 2000);
      if (far(i, starts, 7 - ease) && far(i, towns, 6 - ease)) towns.push(i);
    }
    if (towns.length < cfg.towns && attempt < 12) continue;
    for (const i of towns) { const t = s.tiles[i]; delete t.feature; delete t.hills; if (t.terrain === 'desert' || t.terrain === 'tundra') t.terrain = 'plains'; }
    return { starts, towns };
  }
}

