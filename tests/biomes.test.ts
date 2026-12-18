import { describe, expect, it } from 'vitest';
import {
  adjacency, biomeRound, neighbors, castBlock, castSpell, createGame, groundHarm, hasFreshWater, idx, itemBlock, jobBlock, previewAttack, reachable,
  routeYield, stepCost, tileYield, unitDef, type RaceId,
} from '../src/engine';
import { city, tech, tile, unit, world } from './helpers';

describe('biome yields', () => {
  it('gives each new biome its own yield', () => {
    const s = world();
    const y = (patch: object) => tileYield(s, 0, { terrain: 'grassland', ...patch } as never);
    expect([y({ feature: 'jungle' }).food, y({ feature: 'jungle' }).production]).toEqual([2, 0]);
    expect([y({ terrain: 'desert', feature: 'oasis' }).food, y({ terrain: 'desert', feature: 'oasis' }).gold]).toEqual([3, 1]);
    expect([y({ feature: 'ashfield' }).food, y({ feature: 'ashfield' }).production]).toEqual([0, 2]);
    expect(y({ terrain: 'coast', feature: 'reef' })).toMatchObject({ food: 1, gold: 1, production: 1 });
    expect(y({ feature: 'blightmoor' })).toMatchObject({ food: 0, production: 0, mana: 1 });
    expect(y({ feature: 'blightmoor', improvement: 'farm' }).food).toBe(0);
    expect(y({ terrain: 'mountain', volcano: true }).production).toBe(3);
    expect(y({ terrain: 'glacier' })).toMatchObject({ food: 0, production: 0, gold: 0 });
  });
  it('lets the Dwarves work a volcano for 4', () => {
    const s = world(['dwarves', 'humans']);
    expect(tileYield(s, 0, { terrain: 'mountain', volcano: true }).production).toBe(4);
  });
});

describe('biome movement and combat', () => {
  it('blocks glacier and pack ice, and slows jungle and blightmoor', () => {
    const s = world();
    const w = unit(s, 0, 'warrior', 5, 5), d = unitDef(s, w);
    const from = idx(s, 5, 5);
    tile(s, 6, 5).terrain = 'glacier';
    expect(stepCost(s, w, d, from, idx(s, 6, 5))).toBeNull();
    tile(s, 6, 5).terrain = 'grassland'; tile(s, 6, 5).feature = 'jungle';
    expect(stepCost(s, w, d, from, idx(s, 6, 5))!.cost).toBe(2);
    tile(s, 6, 5).feature = 'blightmoor';
    expect(stepCost(s, w, d, from, idx(s, 6, 5))!.cost).toBe(2);
    tile(s, 6, 5).feature = 'oasis';
    expect(stepCost(s, w, d, from, idx(s, 6, 5))!.cost).toBe(1);
  });
  it('lets a flier cross glacier', () => {
    const s = world(['drakkull', 'humans']);
    const r = unit(s, 0, 'drakerider', 5, 5);
    tile(s, 6, 5).terrain = 'glacier';
    expect(stepCost(s, r, unitDef(s, r), idx(s, 5, 5), idx(s, 6, 5))).not.toBeNull();
  });
  it('stops boats on a reef until Navigation, and keeps ships off pack ice until Admiralty', () => {
    const s = world();
    for (let x = 3; x <= 9; x++) tile(s, x, 5).terrain = 'coast';
    tech(s, 0, 'sailing', 'shipbuilding');
    const g = unit(s, 0, 'galley', 4, 5), d = unitDef(s, g);
    tile(s, 5, 5).feature = 'reef';
    expect(stepCost(s, g, d, idx(s, 4, 5), idx(s, 5, 5))!.stop).toBe(true);
    expect(reachable(s, g).has(idx(s, 6, 5))).toBe(false);
    tech(s, 0, 'navigation');
    expect(stepCost(s, g, d, idx(s, 4, 5), idx(s, 5, 5))!.stop).toBe(false);
    tile(s, 6, 5).terrain = 'packice';
    expect(stepCost(s, g, d, idx(s, 5, 5), idx(s, 6, 5))).toBeNull();
    tech(s, 0, 'admiralty');
    expect(stepCost(s, g, d, idx(s, 5, 5), idx(s, 6, 5))).not.toBeNull();
  });
  it('shelters a ship behind a reef, and a soldier in jungle but not on an oasis', () => {
    const s = world();
    tile(s, 5, 5).terrain = 'coast'; tile(s, 6, 5).terrain = 'coast'; tile(s, 5, 5).feature = 'reef';
    const ship = unit(s, 1, 'galley', 5, 5), raider = unit(s, 0, 'galley', 6, 5);
    expect(previewAttack(s, raider, ship).defLines.some(([l]) => l === 'Behind the reef')).toBe(true);
    const a = unit(s, 0, 'warrior', 10, 10), b = unit(s, 1, 'warrior', 11, 10);
    tile(s, 11, 10).feature = 'jungle';
    expect(previewAttack(s, a, b).defLines.some(([l]) => l === 'Rough ground')).toBe(true);
    tile(s, 11, 10).terrain = 'desert'; tile(s, 11, 10).feature = 'oasis';
    expect(previewAttack(s, a, b).defLines.some(([l]) => l === 'Rough ground')).toBe(false);
  });
});

describe('biome quarters, water and trade', () => {
  it('feeds quarter adjacency', () => {
    const s = world();
    const c = city(s, 0, 8, 8, 6);
    const at = idx(s, 9, 8);
    const around = neighbors(s, at).filter((n) => n !== idx(s, 8, 8)).slice(0, 3);
    const ring = (f: (t: ReturnType<typeof tile>) => void) => { for (const n of around) f(s.tiles[n]); };
    ring((t) => { t.terrain = 'mountain'; t.volcano = true; });
    expect(adjacency(s, c, 'forge', at)).toBe(6);
    ring((t) => { t.terrain = 'glacier'; delete t.volcano; });
    expect(adjacency(s, c, 'academy', at)).toBe(3);
    ring((t) => { t.terrain = 'grassland'; t.feature = 'blightmoor'; });
    expect(adjacency(s, c, 'sanctum', at)).toBe(3);
    ring((t) => { t.terrain = 'desert'; t.feature = 'oasis'; });
    expect(adjacency(s, c, 'market', at)).toBe(3);
  });
  it('treats an oasis beside a city as fresh water, and adds gold to its trade routes', () => {
    const s = world();
    const c = city(s, 0, 8, 8, 3), d = city(s, 0, 16, 8, 3);
    expect(hasFreshWater(s, c)).toBe(false);
    s.routes.push({ owner: 0, from: c.id, to: d.id } as never);
    const before = routeYield(s, s.routes[0]).gold;
    tile(s, 9, 8).terrain = 'desert'; tile(s, 9, 8).feature = 'oasis';
    expect(hasFreshWater(s, c)).toBe(true);
    expect(routeYield(s, s.routes[0]).gold).toBe(before + 1);
  });
  it('builds the new wonders only on the right ground', () => {
    const s = world();
    const c = city(s, 0, 8, 8, 4);
    tech(s, 0, 'trade', 'ironworking', 'bronze', 'mining', 'currency', 'writing', 'pottery');
    expect(itemBlock(s, c, { kind: 'wonder', id: 'mirror' })).toMatch(/oasis/);
    expect(itemBlock(s, c, { kind: 'wonder', id: 'emberthrone' })).toMatch(/volcano/);
    tile(s, 9, 8).terrain = 'desert'; tile(s, 9, 8).feature = 'oasis';
    tile(s, 10, 8).terrain = 'mountain'; tile(s, 10, 8).volcano = true;
    expect(itemBlock(s, c, { kind: 'wonder', id: 'mirror' })).toBeNull();
    expect(itemBlock(s, c, { kind: 'wonder', id: 'emberthrone' })).toBeNull();
  });
});

describe('builders on the new ground', () => {
  it('clears jungle but not an oasis, a reef, ash or blightmoor', () => {
    const s = world();
    city(s, 0, 8, 8, 3);
    tech(s, 0, 'woodcraft', 'farming', 'mining');
    const t = tile(s, 9, 8), i = idx(s, 9, 8);
    t.feature = 'jungle';
    expect(jobBlock(s, 0, i, 'clear')).toBeNull();
    expect(jobBlock(s, 0, i, 'lumbercamp')).toBeNull();
    t.feature = 'oasis'; expect(jobBlock(s, 0, i, 'clear')).toMatch(/oasis/i);
    expect(jobBlock(s, 0, i, 'farm')).toMatch(/oasis/i);
    t.feature = 'blightmoor'; expect(jobBlock(s, 0, i, 'clear')).toMatch(/Regrowth/);
    expect(jobBlock(s, 0, i, 'farm')).toMatch(/Blightmoor/);
    t.feature = 'ashfield'; expect(jobBlock(s, 0, i, 'clear')).toMatch(/cannot be cleared/);
    expect(jobBlock(s, 0, i, 'farm')).toBeNull();
  });
});

describe('the living land', () => {
  it('gives jungle fever to soldiers abroad, but not at home, nor to the Elves', () => {
    const s = world(['humans', 'elves']);
    city(s, 0, 4, 4, 3);
    const abroad = unit(s, 0, 'warrior', 14, 14), home = unit(s, 0, 'warrior', 5, 4), elf = unit(s, 1, 'warrior', 16, 14);
    for (const u of [abroad, home, elf]) tile(s, u.x, u.y).feature = 'jungle';
    expect([groundHarm(s, abroad), groundHarm(s, home), groundHarm(s, elf)]).toEqual([5, 0, 0]);
  });
  it('hurts the living on blightmoor but never kills', () => {
    const s = world();
    const u = unit(s, 0, 'warrior', 10, 10);
    tile(s, 10, 10).feature = 'blightmoor';
    expect(groundHarm(s, u)).toBe(5);
    u.hp = 3;
    expect(groundHarm(s, u)).toBe(2);
  });
  it('erupts: hurts units beside the volcano, wrecks improvements, spreads ash, spares the Ember Throne', () => {
    for (let seed = 1; seed < 400; seed++) {
      const s = world();
      s.rng = seed;
      city(s, 1, 20, 15, 2);
      const c = city(s, 0, 4, 10, 4);
      c.wonders = ['emberthrone'];
      tile(s, 10, 10).terrain = 'mountain'; tile(s, 10, 10).volcano = true;
      tile(s, 11, 10).improvement = 'farm';
      const u = unit(s, 0, 'warrior', 9, 10);
      biomeRound(s);
      if (u.hp === 100) continue;
      expect(u.hp).toBe(70);
      expect(tile(s, 11, 10).pillaged).toBe(true);
      expect(tile(s, 11, 10).feature).toBe('ashfield');
      return;
    }
    throw new Error('never erupted');
  });
  it('spreads blightmoor when dread crosses a threshold, and heals it as dread ebbs', () => {
    const s = world();
    tile(s, 10, 10).lair = true;
    s.dark.dread = 30; s.dark.band = 1;
    biomeRound(s);
    expect(s.tiles.filter((t) => t.feature === 'blightmoor').length).toBe(2);
    biomeRound(s);
    expect(s.tiles.filter((t) => t.feature === 'blightmoor').length).toBe(2);
    s.dark.dread = 10;
    biomeRound(s);
    expect(s.tiles.filter((t) => t.feature === 'blightmoor').length).toBe(1);
  });
  it('lets Wither sour the land and Regrowth heal it', () => {
    const s = world(['darkelves', 'elves']);
    city(s, 0, 4, 4, 3); city(s, 1, 9, 4, 3);
    const enemy = tile(s, 8, 4);
    enemy.improvement = 'farm';
    tech(s, 0, 'rites'); s.players[0].spells.push('wither'); s.players[0].mana = 200;
    expect(castBlock(s, 0, 'wither', 8, 4)).toBeNull();
    castSpell(s, 0, 'wither', 8, 4);
    expect(enemy.feature).toBe('blightmoor');
    tech(s, 1, 'rites', 'enchanting'); s.players[1].spells.push('regrowth'); s.players[1].mana = 200; s.players[1].stock.crystal = 5;
    expect(castBlock(s, 1, 'regrowth', 8, 4)).toBeNull();
    castSpell(s, 1, 'regrowth', 8, 4);
    expect(enemy.feature).toBeUndefined();
    expect(enemy.pillaged).toBeUndefined();
  });
});

describe('biomes on generated maps', () => {
  const RACES8: RaceId[] = ['humans', 'elves', 'dwarves', 'orcs', 'darkelves', 'lizardfolk', 'halflings'];
  it('places every biome on a standard map, with no start next to a volcano', () => {
    const s = createGame({ seed: 3, size: 'standard', players: RACES8.slice(0, 6).map((race) => ({ race, ai: true, difficulty: 'normal' })) });
    const has = (f: (t: (typeof s.tiles)[number]) => boolean) => s.tiles.some(f);
    for (const f of ['jungle', 'oasis', 'ashfield', 'reef'] as const) expect(has((t) => t.feature === f), f).toBe(true);
    expect(has((t) => !!t.volcano)).toBe(true);
    expect(has((t) => t.terrain === 'glacier')).toBe(true);
    expect(has((t) => t.terrain === 'packice')).toBe(true);
    expect(has((t) => t.feature === 'blightmoor')).toBe(false);
    for (const u of s.units.filter((k) => k.type === 'settler'))
      for (let dy = -3; dy <= 3; dy++) for (let dx = -3; dx <= 3; dx++) expect(tile(s, u.x + dx, u.y + dy).volcano && Math.abs(dx) + Math.abs(dy) <= 2).toBeFalsy();
  });
});
