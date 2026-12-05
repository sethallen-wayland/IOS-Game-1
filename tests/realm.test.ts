import { describe, expect, it } from 'vitest';
import {
  applyAction, atWar, canDo, castsAllowed, cityYields, createGame, fameBreakdown, itemBlock, itemCost, NEUTRAL, policyCost, routeCapacity, routeYield, standing,
  truceUntil, type State,
} from '../src/engine';
import { city, tech, tile, unit, world } from './helpers';

const peaceful = (): State => { const s = world(); s.wars = []; return s; };
const meet = (s: State) => { for (const c of s.cities) for (const p of s.players) p.explored[c.y * s.w + c.x] = 1; };
const state = (s: State, x: number, y: number, kind: 'trade' | 'lore' | 'arms' | 'arcane' = 'trade') => {
  const c = city(s, NEUTRAL, x, y, 3); c.state = { kind, influence: s.players.map(() => 0), met: [] }; return c;
};

describe('war and peace', () => {
  it('forbids attacks, captures and pillage at peace, and allows them after a declaration', () => {
    const s = peaceful(); city(s, 0, 5, 5); const c1 = city(s, 1, 12, 5); meet(s);
    const w = unit(s, 0, 'warrior', 10, 5); const e = unit(s, 1, 'warrior', 11, 5); const b = unit(s, 1, 'builder', 10, 6);
    tile(s, 10, 5).city = c1.id; tile(s, 10, 5).improvement = 'farm';
    expect(canDo(s, { type: 'attack', unit: w.id, target: e.id })).toMatch(/peace/);
    expect(canDo(s, { type: 'move', unit: w.id, x: b.x, y: b.y })).not.toBeNull();
    expect(canDo(s, { type: 'pillage', unit: w.id })).toMatch(/peace/);
    applyAction(s, { type: 'declareWar', player: 1 });
    expect(atWar(s, 0, 1)).toBe(true);
    expect(canDo(s, { type: 'attack', unit: w.id, target: e.id })).toBeNull();
    expect(canDo(s, { type: 'pillage', unit: w.id })).toBeNull();
    expect(canDo(s, { type: 'declareWar', player: 1 })).toMatch(/already/);
  });
  it('needs the rivals to have met', () => {
    const s = peaceful(); city(s, 0, 5, 5); city(s, 1, 18, 15);
    expect(canDo(s, { type: 'declareWar', player: 1 })).toMatch(/not met/);
  });
  it('lets a computer rival take peace once the war has run, then holds a truce', () => {
    const s = peaceful(); city(s, 0, 5, 5); city(s, 1, 12, 5); meet(s); s.players[1].ai = true;
    unit(s, 0, 'warrior', 6, 5); unit(s, 1, 'warrior', 11, 5);
    applyAction(s, { type: 'declareWar', player: 1 });
    expect(canDo(s, { type: 'peace', player: 1 })).toMatch(/Too soon/);
    s.turn = 7;
    applyAction(s, { type: 'peace', player: 1 });
    expect(atWar(s, 0, 1)).toBe(true); // refused: only 6 turns in
    expect(canDo(s, { type: 'peace', player: 1 })).toMatch(/already/);
    s.offers = []; s.turn = 12;
    applyAction(s, { type: 'peace', player: 1 });
    expect(atWar(s, 0, 1)).toBe(false);
    expect(truceUntil(s, 0, 1)).toBe(22);
    expect(canDo(s, { type: 'declareWar', player: 1 })).toMatch(/truce/);
  });
  it('leaves an offer for a human rival to accept or decline', () => {
    const s = world(); city(s, 0, 5, 5); city(s, 1, 12, 5); s.turn = 10;
    applyAction(s, { type: 'peace', player: 1 });
    expect(atWar(s, 0, 1)).toBe(true);
    applyAction(s, { type: 'endTurn' });
    expect(canDo(s, { type: 'answer', player: 0, accept: true })).toBeNull();
    applyAction(s, { type: 'answer', player: 0, accept: true });
    expect(atWar(s, 0, 1)).toBe(false);
  });
});

describe('city-states', () => {
  it('are met by coming close, warm to gifts, and reward friends and allies at the capital', () => {
    const s = world(); const cap = city(s, 0, 5, 5); city(s, 1, 18, 15);
    const st = state(s, 12, 5, 'trade');
    const before = cityYields(s, cap).total.gold;
    const w = unit(s, 0, 'warrior', 8, 5);
    expect(canDo(s, { type: 'gift', city: st.id })).toMatch(/not met/);
    applyAction(s, { type: 'move', unit: w.id, x: 10, y: 5 });
    expect(st.state!.influence[0]).toBe(20);
    s.players[0].gold = 500;
    applyAction(s, { type: 'gift', city: st.id });
    expect(st.state!.influence[0]).toBe(35);
    expect(standing(s, st, 0)).toBe('friend');
    expect(cityYields(s, cap).total.gold).toBe(before + 2);
    applyAction(s, { type: 'gift', city: st.id }); applyAction(s, { type: 'gift', city: st.id });
    expect(standing(s, st, 0)).toBe('ally');
    expect(cityYields(s, cap).total.gold).toBe(before + 5);
    expect(fameBreakdown(s, 0).allies).toBe(8);
    st.state!.influence[1] = 70;
    expect(standing(s, st, 0)).toBe('friend');
  });
  it('lose all regard for an attacker', () => {
    const s = world(); city(s, 0, 5, 5); city(s, 1, 18, 15);
    const st = state(s, 12, 5), other = state(s, 12, 12);
    st.state!.influence[0] = 50; other.state!.influence[0] = 30;
    const w = unit(s, 0, 'warrior', 11, 5);
    applyAction(s, { type: 'attackCity', unit: w.id, city: st.id });
    expect(st.state!.influence[0]).toBe(0);
    expect(other.state!.influence[0]).toBe(20);
  });
});

describe('governments and policies', () => {
  it('adopts policies with saved culture at a rising price', () => {
    const s = world(); const c = city(s, 0, 5, 5); city(s, 1, 18, 15);
    const p = s.players[0];
    expect(canDo(s, { type: 'adopt', policy: 'tradition' })).toMatch(/Needs 30 culture/);
    p.culture = 95;
    const before = cityYields(s, c).total;
    applyAction(s, { type: 'adopt', policy: 'tradition' });
    expect(p.culture).toBe(65);
    expect(cityYields(s, c).total.food).toBe(before.food + 2);
    expect(policyCost(1)).toBe(60);
    applyAction(s, { type: 'adopt', policy: 'frontier' });
    expect(itemCost(s, c, { kind: 'unit', id: 'settler' })).toBeLessThan(itemCost(s, city(s, 1, 10, 15), { kind: 'unit', id: 'settler' }));
    expect(canDo(s, { type: 'adopt', policy: 'masons' })).toMatch(/Needs 100/);
    expect(fameBreakdown(s, 0).policies).toBe(8);
  });
  it('saves culture each turn', () => {
    const s = world(); city(s, 0, 5, 5); city(s, 1, 18, 15);
    applyAction(s, { type: 'endTurn' }); applyAction(s, { type: 'endTurn' });
    expect(s.players[0].culture).toBeGreaterThan(0);
  });
  it('chooses a government from the second age, with a wait before changing it', () => {
    const s = world(); const c = city(s, 0, 5, 5); city(s, 1, 18, 15);
    expect(canDo(s, { type: 'govern', government: 'republic' })).toMatch(/Kingdoms/);
    s.turn = 30;
    const before = cityYields(s, c).total;
    applyAction(s, { type: 'govern', government: 'republic' });
    expect(cityYields(s, c).total.lore).toBe(before.lore + 1);
    expect(canDo(s, { type: 'govern', government: 'magocracy' })).toMatch(/turn 50/);
    s.turn = 50;
    const casts = castsAllowed(s, 0);
    applyAction(s, { type: 'govern', government: 'magocracy' });
    expect(castsAllowed(s, 0)).toBe(casts + 1);
  });
});

describe('wonders', () => {
  it('stand once in the world, pay Fame, and refund a beaten rival', () => {
    const s = world(); const a = city(s, 0, 5, 5, 5); const b = city(s, 1, 18, 15, 5);
    tech(s, 0, 'irrigation'); tech(s, 1, 'irrigation');
    applyAction(s, { type: 'queue', city: a.id, item: { kind: 'wonder', id: 'gardens' } });
    applyAction(s, { type: 'endTurn' });
    applyAction(s, { type: 'queue', city: b.id, item: { kind: 'wonder', id: 'gardens' } });
    b.progress['wonder:gardens'] = 100;
    applyAction(s, { type: 'endTurn' });
    a.progress['wonder:gardens'] = 159;
    const gold = s.players[1].gold;
    applyAction(s, { type: 'endTurn' }); applyAction(s, { type: 'endTurn' });
    expect(a.wonders).toEqual(['gardens']);
    expect(cityYields(s, a).lines.food).toContainEqual(['Terraced Gardens', 4]);
    expect(b.queue.length).toBe(0);
    expect(s.players[1].gold).toBeGreaterThanOrEqual(gold + 100);
    expect(itemBlock(s, b, { kind: 'wonder', id: 'gardens' })).toMatch(/elsewhere/);
    expect(fameBreakdown(s, 0).wonders).toBe(12);
  });
});

describe('trade routes', () => {
  it('earn gold by distance, more abroad, and are cut by war and raiders', () => {
    const s = peaceful(); const a = city(s, 0, 5, 5); const mine = city(s, 0, 11, 5); const theirs = city(s, 1, 5, 14); meet(s);
    expect(canDo(s, { type: 'route', from: a.id, to: mine.id })).toMatch(/Trade/);
    tech(s, 0, 'trade');
    expect(routeCapacity(s, 0)).toBe(1);
    const before = cityYields(s, a).total.gold;
    applyAction(s, { type: 'route', from: a.id, to: theirs.id });
    const r = s.routes[0];
    expect(routeYield(s, r)).toEqual({ gold: 2 + 3 + 2, lore: 1, raided: false });
    expect(cityYields(s, a).total.gold).toBe(before + 7);
    expect(canDo(s, { type: 'route', from: mine.id, to: a.id })).toMatch(/No free trade route/);
    const raider = unit(s, NEUTRAL, 'warrior', 6, 6); raider.roams = 'raider';
    expect(routeYield(s, r).raided).toBe(true);
    s.units.splice(s.units.indexOf(raider), 1);
    applyAction(s, { type: 'declareWar', player: 1 });
    expect(s.routes.length).toBe(0);
  });
  it('run their course after 30 turns and build influence with a city-state', () => {
    const s = world(); const a = city(s, 0, 5, 5); city(s, 1, 18, 15); tech(s, 0, 'trade');
    const st = state(s, 11, 5); s.players[0].explored[st.y * s.w + st.x] = 1;
    applyAction(s, { type: 'route', from: a.id, to: st.id });
    applyAction(s, { type: 'endTurn' }); applyAction(s, { type: 'endTurn' });
    expect(st.state!.influence[0]).toBe(1);
    s.turn = 40;
    applyAction(s, { type: 'endTurn' }); applyAction(s, { type: 'endTurn' });
    expect(s.routes.length).toBe(0);
  });
});

describe('a new match', () => {
  it('starts everyone at peace with city-states on the map', () => {
    const s = createGame({ seed: 9, size: 'small', players: ['humans', 'elves', 'dwarves', 'orcs'].map((race) => ({ race: race as 'humans', ai: true, difficulty: 'normal' as const })) });
    expect(s.wars.length).toBe(0);
    expect(s.cities.filter((c) => c.state).length).toBeGreaterThan(3);
    expect(new Set(s.cities.filter((c) => c.state).map((c) => c.state!.kind)).size).toBe(4);
  });
});
