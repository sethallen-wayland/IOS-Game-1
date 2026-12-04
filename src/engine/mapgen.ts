import { FREE_TOWN_NAMES, MAP_SIZES } from './data';
import { rand, randInt } from './rng';
import { cityName, claimTiles, dist, idx, isOpenLand, isWater, neighbors } from './rules';
import { NEUTRAL, type State, type Terrain, type Tile } from './types';

function noise(s: State, w: number, h: number, cell: number): number[] {
  const gw = Math.ceil(w / cell) + 2, gh = Math.ceil(h / cell) + 2;
  const g: number[] = [];
  for (let i = 0; i < gw * gh; i++) g.push(rand(s));
  const out: number[] = [];
  const smooth = (t: number) => t * t * (3 - 2 * t);
  for (let y = 0; y < h; y++)
    for (let x = 0; x < w; x++) {
      const fx = x / cell, fy = y / cell;
      const x0 = Math.floor(fx), y0 = Math.floor(fy);
      const tx = smooth(fx - x0), ty = smooth(fy - y0);
      const a = g[y0 * gw + x0], b = g[y0 * gw + x0 + 1], c = g[(y0 + 1) * gw + x0], d = g[(y0 + 1) * gw + x0 + 1];
      out.push(a + (b - a) * tx + (c + (d - c) * tx - (a + (b - a) * tx)) * ty);
    }
  return out;
}

function landReach(s: State, from: number): Uint8Array {
  const seen = new Uint8Array(s.w * s.h);
  const stack = [from];
  seen[from] = 1;
  while (stack.length) {
    const cur = stack.pop()!;
    for (const [nx, ny] of neighbors(s, cur % s.w, Math.floor(cur / s.w))) {
      const ni = idx(s, nx, ny);
      if (!seen[ni] && isOpenLand(s.tiles[ni].terrain)) { seen[ni] = 1; stack.push(ni); }
    }
  }
  return seen;
}

/** One attempt at a map. Returns capital and free-town tile indexes, or null if the guarantees do not hold. */
function attempt(s: State, nPlayers: number, nTowns: number): { capitals: number[]; towns: number[] } | null {
  const { w, h } = s;
  const height = noise(s, w, h, 4), detail = noise(s, w, h, 2), woods = noise(s, w, h, 3);
  const tiles: Tile[] = [];
  for (let y = 0; y < h; y++)
    for (let x = 0; x < w; x++) {
      const i = y * w + x;
      const edge = Math.min(x, y, w - 1 - x, h - 1 - y);
      const v = height[i] * 0.7 + detail[i] * 0.3 - (edge === 0 ? 0.3 : edge === 1 ? 0.08 : 0);
      let terrain: Terrain;
      if (v < 0.36) terrain = 'ocean';
      else if (v > 0.74) terrain = 'mountain';
      else if (v > 0.63) terrain = 'hills';
      else terrain = woods[i] > 0.56 ? 'forest' : 'plains';
      tiles.push({ terrain });
    }
  s.tiles = tiles;

  // capitals: spread-out tiles away from the edge
  const cand: number[] = [];
  for (let y = 2; y < h - 2; y++) for (let x = 2; x < w - 2; x++) if (isOpenLand(tiles[y * w + x].terrain)) cand.push(y * w + x);
  if (cand.length < nPlayers * 8) return null;
  const capitals: number[] = [cand[randInt(s, cand.length)]];
  while (capitals.length < nPlayers) {
    let bestI = -1, bestD = -1;
    for (const c of cand) {
      const d = Math.min(...capitals.map((k) => dist(c % w, Math.floor(c / w), k % w, Math.floor(k / w)))) + rand(s) * 1.5;
      if (d > bestD) { bestD = d; bestI = c; }
    }
    capitals.push(bestI);
  }
  for (let a = 0; a < capitals.length; a++)
    for (let b = a + 1; b < capitals.length; b++)
      if (dist(capitals[a] % w, Math.floor(capitals[a] / w), capitals[b] % w, Math.floor(capitals[b] / w)) < 6) return null;

  // each capital stands on plains with grain and game beside it
  for (const c of capitals) {
    tiles[c] = { terrain: 'plains' };
    const ns = neighbors(s, c % w, Math.floor(c / w)).map(([x, y]) => y * w + x).filter((i) => !capitals.includes(i));
    const a = ns.splice(randInt(s, ns.length), 1)[0];
    const b = ns.splice(randInt(s, ns.length), 1)[0];
    tiles[a] = { terrain: 'plains', resource: 'grain' };
    tiles[b] = { terrain: 'forest', resource: 'game' };
    for (const n of ns) if (tiles[n].terrain === 'mountain') tiles[n] = { terrain: 'hills' };
  }
  const reach = landReach(s, capitals[0]);
  if (capitals.some((c) => !reach[c])) return null;

  for (let i = 0; i < tiles.length; i++) {
    const t = tiles[i];
    if (t.terrain === 'ocean' && neighbors(s, i % w, Math.floor(i / w)).some(([x, y]) => !isWater(tiles[y * w + x].terrain))) t.terrain = 'coast';
  }
  for (const t of tiles) {
    if (t.resource) continue;
    const r = rand(s);
    if (t.terrain === 'plains' && r < 0.14) t.resource = 'grain';
    else if (t.terrain === 'forest' && r < 0.18) t.resource = 'game';
    else if (t.terrain === 'hills' && r < 0.32) t.resource = 'ore';
    else if (t.terrain === 'coast' && r < 0.16) t.resource = 'fish';
  }

  const towns: number[] = [];
  const spots = cand.filter((c) => reach[c] && isOpenLand(tiles[c].terrain));
  for (let tries = 0; tries < 400 && towns.length < nTowns; tries++) {
    const c = spots[randInt(s, spots.length)];
    const far = [...capitals, ...towns].every((k) => dist(c % w, Math.floor(c / w), k % w, Math.floor(k / w)) >= 4);
    if (far) towns.push(c);
  }
  return { capitals, towns };
}

export function generateMap(s: State): void {
  const cfg = MAP_SIZES[s.size];
  const n = s.players.length;
  let made: { capitals: number[]; towns: number[] } | null = null;
  for (let i = 0; i < 500 && !made; i++) made = attempt(s, n, cfg.towns);
  if (!made) throw new Error('Could not generate a map');
  const unit = (owner: number, x: number, y: number) =>
    s.units.push({ id: s.nextId++, owner, type: 'warrior', x, y, hp: 100, moves: 0, attacksLeft: 0, moved: false, attacked: false, embarked: false });
  made.capitals.forEach((c, pid) => {
    const x = c % s.w, y = Math.floor(c / s.w);
    const city = { id: s.nextId++, owner: pid, name: cityName(s, pid), x, y, size: 2, food: 0, buildings: [], capitalOf: pid, trained: false };
    s.cities.push(city);
    s.tiles[c].city = city.id;
    delete s.tiles[c].resource;
    claimTiles(s, city, 1);
    unit(pid, x, y);
  });
  made.towns.forEach((c, i) => {
    const x = c % s.w, y = Math.floor(c / s.w);
    const city = { id: s.nextId++, owner: NEUTRAL, name: FREE_TOWN_NAMES[i % FREE_TOWN_NAMES.length], x, y, size: 2, food: 0, buildings: [], trained: false };
    s.cities.push(city);
    s.tiles[c].city = city.id;
    delete s.tiles[c].resource;
    claimTiles(s, city, 1);
    unit(NEUTRAL, x, y);
  });
}
