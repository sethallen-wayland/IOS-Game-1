import { describe, expect, it } from 'vitest';
import {
  BUILDING_LIST, BUILDINGS, dist, hashSeed, IMPROVEMENTS, MAP_SIZES, neighbors, PROMOS, QUARTERS, RACE_LIST, RACES, rand, TECH_LIST, TECHS,
  unitDefFor, UNITS, within, idx,
} from '../src/engine';

describe('data tables', () => {
  it('has 40 techs, 8 per tier, with prerequisites from a lower tier', () => {
    expect(TECH_LIST.length).toBe(40);
    for (let tier = 1; tier <= 5; tier++) expect(TECH_LIST.filter((t) => t.tier === tier).length).toBe(8);
    for (const t of TECH_LIST) {
      expect(t.requires.length).toBeLessThanOrEqual(2);
      if (t.tier > 1) expect(t.requires.length).toBeGreaterThan(0);
      for (const r of t.requires) { expect(TECHS[r]).toBeDefined(); expect(TECHS[r].tier).toBeLessThan(t.tier); }
    }
  });
  it('gates everything behind a tech that exists', () => {
    for (const u of Object.values(UNITS)) if (u.tech) expect(TECHS[u.tech], u.type).toBeDefined();
    for (const b of BUILDING_LIST) { expect(TECHS[b.tech], b.id).toBeDefined(); if (b.after) expect(BUILDINGS[b.after]).toBeDefined(); if (b.quarter) expect(QUARTERS[b.quarter]).toBeDefined(); }
    for (const q of Object.values(QUARTERS)) expect(TECHS[q.tech]).toBeDefined();
    for (const i of Object.values(IMPROVEMENTS)) expect(TECHS[i.tech]).toBeDefined();
    for (const u of Object.values(UNITS)) if (u.upgradesTo) expect(UNITS[u.upgradesTo].cls).toBe(u.cls);
  });
  it('has eight races, three free, each with a rule, two units and a building', () => {
    expect(RACE_LIST.length).toBe(8);
    expect(RACE_LIST.filter((r) => RACES[r].free)).toEqual(['humans', 'elves', 'dwarves']);
    expect(new Set(RACE_LIST.map((r) => RACES[r].rule)).size).toBe(8);
    for (const r of RACE_LIST) {
      expect(Object.keys(RACES[r].units).length).toBe(2);
      for (const t of Object.keys(RACES[r].units)) expect(UNITS[t as keyof typeof UNITS]).toBeDefined();
      expect(BUILDINGS[RACES[r].building.replaces]).toBeDefined();
      expect(RACES[r].cities.length).toBeGreaterThanOrEqual(10);
    }
    expect(RACES.drakkull.name).toBe('Drakkull');
  });
  it('applies unique units', () => {
    expect(unitDefFor('humans', 'archer').range).toBe(3);
    expect(unitDefFor('humans', 'archer').name).toBe('Yeoman');
    expect(unitDefFor('elves', 'archer').range).toBe(2);
    expect(unitDefFor('orcs', 'warrior').strength).toBe(28);
    expect(unitDefFor(null, 'warrior').strength).toBe(20);
  });
  it('gives each class four promotions', () => {
    for (const set of Object.values(PROMOS)) expect(set!.length).toBe(4);
  });
  it('rand repeats for a seed', () => {
    const a = { rng: hashSeed('x') }, b = { rng: hashSeed('x') };
    expect([rand(a), rand(a), rand(a)]).toEqual([rand(b), rand(b), rand(b)]);
  });
});

describe('the wrapping grid', () => {
  const g = { w: 40, h: 26 };
  it('measures distance across both seams', () => {
    expect(dist(g, 0, 0, 39, 0)).toBe(1);
    expect(dist(g, 0, 0, 0, 25)).toBe(1);
    expect(dist(g, 0, 0, 39, 25)).toBe(1); // NW of an even row, across both seams
    expect(dist(g, 0, 0, 1, 25)).toBe(2); // was a diagonal neighbour on the square grid
    expect(dist(g, 1, 1, 38, 24)).toBe(5);
    expect(dist(g, 0, 0, 20, 13)).toBe(26);
    expect(dist(g, 5, 5, 8, 6)).toBe(3);
  });
  it('gives every tile six neighbours, corners included', () => {
    for (const i of [0, 39, idx(g, 0, 25), idx(g, 39, 25), idx(g, 10, 10)]) {
      const n = neighbors(g, i);
      expect(n.length).toBe(6); expect(new Set(n).size).toBe(6);
      for (const k of n) expect(dist(g, i % 40, Math.floor(i / 40), k % 40, Math.floor(k / 40))).toBe(1);
    }
    expect(neighbors(g, 0)).toContain(idx(g, 39, 25));
    expect(neighbors(g, 0)).not.toContain(idx(g, 1, 25));
    expect(neighbors(g, idx(g, 39, 25))).toContain(0);
  });
  it('within() wraps and never repeats', () => {
    expect(within(g, 0, 0, 2).length).toBe(19);
    expect(within(g, 0, 0, 2)).toContain(idx(g, 39, 24));
    expect(within(g, 0, 0, 2)).not.toContain(idx(g, 38, 24));
    expect(new Set(within({ w: 4, h: 4 }, 0, 0, 3)).size).toBe(16);
  });
  it('has the four map sizes', () => {
    expect(MAP_SIZES.duel).toMatchObject({ w: 40, h: 26, players: 2, towns: 4, turns: 120 });
    expect(MAP_SIZES.large).toMatchObject({ w: 88, h: 56, players: 8, towns: 14, turns: 250 });
  });
});
