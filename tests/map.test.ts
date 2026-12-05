import { describe, expect, it } from 'vitest';
import {
  createGame, dist, isOpenLand, MAP_SIZES, neighbors, NEUTRAL, RESOURCE_KIND, within, idx, type GameConfig, type MapSize, type RaceId, type State,
} from '../src/engine';

const RACES8: RaceId[] = ['humans', 'elves', 'dwarves', 'orcs', 'darkelves', 'lizardfolk', 'halflings', 'drakkull'];
const cfg = (seed: number, size: MapSize, races = RACES8.slice(0, MAP_SIZES[size].players)): GameConfig =>
  ({ seed, size, players: races.map((race) => ({ race, ai: true, difficulty: 'normal' })) });

function landReach(s: State, from: number): Set<number> {
  const seen = new Set([from]); const q = [from];
  while (q.length) { const c = q.pop()!; for (const n of neighbors(s, c)) if (!seen.has(n) && isOpenLand(s.tiles[n])) { seen.add(n); q.push(n); } }
  return seen;
}

describe('map generation', () => {
  it('is identical for the same seed', () => {
    expect(JSON.stringify(createGame(cfg(7, 'small')))).toBe(JSON.stringify(createGame(cfg(7, 'small'))));
    expect(JSON.stringify(createGame(cfg(7, 'duel')))).not.toBe(JSON.stringify(createGame(cfg(8, 'duel'))));
  });
  it('keeps every start guarantee on all sizes', () => {
    const sizes: MapSize[] = ['duel', 'small', 'standard', 'large'];
    for (const size of sizes) for (let seed = 1; seed <= (size === 'large' ? 4 : 8); seed++) {
      const races = RACES8.slice(0, MAP_SIZES[size].players).map((_, k) => RACES8[(k + seed) % 8]);
      const s = createGame(cfg(seed * 31, size, races));
      const label = `${size} seed ${seed}`;
      expect(s.tiles.length, label).toBe(s.w * s.h);
      const settlers = s.units.filter((u) => u.type === 'settler');
      expect(settlers.length).toBe(races.length);
      const reach = landReach(s, idx(s, settlers[0].x, settlers[0].y));
      for (const u of settlers) {
        const i = idx(s, u.x, u.y);
        const race = s.players[u.owner].race;
        expect(isOpenLand(s.tiles[i]), label).toBe(true);
        expect(reach.has(i), `${label} reachable`).toBe(true);
        expect(s.units.some((w) => w.owner === u.owner && w.type === 'warrior' && w.x === u.x && w.y === u.y)).toBe(true);
        for (const o of settlers) if (o !== u) expect(dist(s, u.x, u.y, o.x, o.y), `${label} spacing`).toBeGreaterThanOrEqual(8);
        const near = within(s, u.x, u.y, 2).map((k) => s.tiles[k]);
        expect(s.tiles[i].river || neighbors(s, i).some((k) => s.tiles[k].river), `${label} water`).toBe(true);
        expect(near.filter((t) => t.resource && RESOURCE_KIND[t.resource] === 'bonus').length, `${label} bonus`).toBeGreaterThanOrEqual(2);
        expect(near.filter((t) => t.resource && RESOURCE_KIND[t.resource] === 'luxury').length, `${label} luxury`).toBeGreaterThanOrEqual(1);
        expect(within(s, u.x, u.y, 5).some((k) => s.tiles[k].resource === 'horses' || s.tiles[k].resource === 'iron'), `${label} strategic`).toBe(true);
        if (race === 'dwarves' || race === 'drakkull') expect(near.some((t) => t.terrain === 'mountain'), `${label} ${race}`).toBe(true);
        if (race === 'lizardfolk') expect(near.some((t) => t.terrain === 'coast' || t.feature === 'marsh'), `${label} lizard`).toBe(true);
        if (race === 'elves') expect(near.filter((t) => t.feature === 'forest').length, `${label} elves`).toBeGreaterThanOrEqual(4);
      }
      const towns = s.cities.filter((c) => c.owner === NEUTRAL);
      expect(towns.length, `${label} towns`).toBe(MAP_SIZES[size].towns);
      for (const t of towns) { expect(t.size).toBe(3); expect(s.units.some((u) => u.owner === NEUTRAL && u.x === t.x && u.y === t.y)).toBe(true); }
      expect(s.players.every((p) => p.gold === 50 && p.techs.length === 0)).toBe(true);
    }
  });
  it('has no visible seam: land crosses both edges somewhere', () => {
    let east = 0, south = 0;
    for (let seed = 1; seed <= 6; seed++) {
      const s = createGame(cfg(seed, 'small'));
      for (let y = 0; y < s.h; y++) if (isOpenLand(s.tiles[idx(s, 0, y)]) && isOpenLand(s.tiles[idx(s, s.w - 1, y)])) east++;
      for (let x = 0; x < s.w; x++) if (isOpenLand(s.tiles[idx(s, x, 0)]) && isOpenLand(s.tiles[idx(s, x, s.h - 1)])) south++;
    }
    expect(east).toBeGreaterThan(0); expect(south).toBeGreaterThan(0);
  });
});
