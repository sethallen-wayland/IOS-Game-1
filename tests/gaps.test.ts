import { describe, expect, it } from 'vitest';
import { aiNextAction, resetAiMemo } from '../src/ai/ai';
import { applyAction, canDo, claimBlock, startTurn, unitDef, type State } from '../src/engine';
import { city, tech, tile, unit, world } from './helpers';

/** Let the computer play player 0 for some rounds; player 1 only passes. */
function rounds(s: State, n: number) {
  s.players[0].ai = true;
  for (let k = 0; k < n && !s.over; k++) {
    resetAiMemo();
    for (let g = 0; g < 5000 && s.current === 0; g++) applyAction(s, aiNextAction(s));
    if (s.current === 1) applyAction(s, { type: 'endTurn' });
  }
}

describe('holding a post', () => {
  it('is stored on the unit, ends when it moves, and ends when an enemy comes near', () => {
    const s = world(); city(s, 0, 5, 5); city(s, 1, 18, 15);
    const u = unit(s, 0, 'warrior', 8, 8), b = unit(s, 0, 'builder', 9, 9);
    expect(canDo(s, { type: 'sleep', unit: b.id })).toBeNull();
    expect(canDo(s, { type: 'wake', unit: b.id })).toBeTruthy();
    applyAction(s, { type: 'sleep', unit: b.id }); expect(b.asleep).toBe(true);
    applyAction(s, { type: 'wake', unit: b.id }); expect(b.asleep).toBeUndefined();
    applyAction(s, { type: 'sleep', unit: u.id });
    expect(JSON.parse(JSON.stringify(s)).units.find((x: { id: number }) => x.id === u.id).asleep).toBe(true);
    applyAction(s, { type: 'move', unit: u.id, x: 8, y: 9 });
    expect(u.asleep).toBeUndefined();
    expect(canDo(s, { type: 'sleep', unit: b.id, guard: true })).toBeTruthy();
    const z = unit(s, 0, 'warrior', 8, 10);
    applyAction(s, { type: 'sleep', unit: z.id });
    applyAction(s, { type: 'sleep', unit: u.id, guard: true });
    startTurn(s, 0);
    expect(u.asleep).toBe(true);
    unit(s, 1, 'warrior', 8, 12);
    startTurn(s, 0);
    expect(u.asleep).toBeUndefined(); expect(u.guard).toBeUndefined();
    expect(z.asleep).toBe(true);
  });
});

describe('claiming tiles', () => {
  it('explains why a tile cannot be claimed, apart from its price', () => {
    const s = world(); const c = city(s, 0, 5, 5); city(s, 1, 18, 15);
    expect(claimBlock(s, c, 5, 6)).toBe('Already owned');
    expect(claimBlock(s, c, 5, 7)).toBeNull();
    expect(claimBlock(s, c, 5, 10)).toBe('Too far from the city');
    s.players[0].gold = 0;
    expect(canDo(s, { type: 'buyTile', city: c.id, x: 5, y: 7 })).toMatch(/gold/);
  });
});

describe('computer players and the sea', () => {
  it('buy a resource tile with spare gold', () => {
    const s = world(); const c = city(s, 0, 5, 5); city(s, 1, 18, 15);
    tile(s, 5, 7).resource = 'grain';
    s.players[0].gold = 1500;
    rounds(s, 1);
    expect(tile(s, 5, 7).city).toBe(c.id);
  });
  it('send a builder out to raise fishing boats', () => {
    const s = world(); const c = city(s, 0, 5, 5); city(s, 1, 18, 15);
    tech(s, 0, 'sailing');
    for (const [x, y] of [[6, 5], [6, 4], [6, 6]]) tile(s, x, y).terrain = 'coast';
    tile(s, 6, 5).resource = 'fish';
    expect(tile(s, 6, 5).city).toBe(c.id);
    unit(s, 0, 'builder', 5, 5);
    rounds(s, 4);
    expect(tile(s, 6, 5).improvement).toBe('boats');
  });
  it('cross water to settle land they cannot walk to', () => {
    const s = world(['humans', 'elves'], 30, 20); city(s, 0, 3, 10, 3); city(s, 1, 26, 3);
    tech(s, 0, 'sailing');
    // the home island is a small patch of land in a strait; the mainland lies east
    for (let y = 0; y < s.h; y++) for (let x = 0; x < 10; x++) if (Math.abs(x - 3) > 1 || Math.abs(y - 10) > 1) tile(s, x, y).terrain = 'coast';
    for (let y = 0; y < s.h; y++) for (const x of [28, 29]) tile(s, x, y).terrain = 'coast';
    const st = unit(s, 0, 'settler', 4, 10);
    rounds(s, 14);
    const mine = s.cities.filter((x) => x.owner === 0);
    expect(mine.length).toBe(2);
    expect(mine[1].x).toBeGreaterThan(9);
    expect(s.units.includes(st)).toBe(false);
  });
  it('build and sail a ship from a harbour city', () => {
    const s = world(); const c = city(s, 0, 5, 5, 3); city(s, 1, 18, 15);
    tech(s, 0, 'sailing', 'shipbuilding');
    for (let y = 2; y < 9; y++) for (let x = 6; x < 12; x++) tile(s, x, y).terrain = 'coast';
    tile(s, 6, 5).quarter = 'harbour'; c.quarters.push({ type: 'harbour', x: 6, y: 5, pillaged: false });
    s.turn = 50; s.players[0].gold = 300;
    let sailed = false, built = false;
    const seen = new Map<number, string>();
    for (let k = 0; k < 40 && !s.over && !sailed; k++) {
      rounds(s, 1);
      for (const u of s.units) if (u.owner === 0 && unitDef(s, u).cls === 'naval') {
        built = true;
        const at = `${u.x},${u.y}`;
        if (seen.has(u.id) && seen.get(u.id) !== at && tile(s, u.x, u.y).terrain === 'coast') sailed = true;
        seen.set(u.id, at);
      }
    }
    expect(built, `ship built by turn ${s.turn}, over ${s.over}, queue ${JSON.stringify(c.queue)}`).toBe(true);
    expect(sailed).toBe(true);
  });
});
