import { describe, expect, it } from 'vitest';
import {
  applyAction, canDo, canSeeUnit, damage, detailHidden, idx, previewAttack, previewCityAttack, previewStrike, reachable, visibleTiles,
  promoChoices, upgradeCost, type State, type Unit,
} from '../src/engine';
import { city, snap, tech, tile, unit, world } from './helpers';

const reach = (s: State, u: Unit, x: number, y: number) => reachable(s, u).get(idx(s, x, y));

describe('movement', () => {
  it('moves two tiles on open ground, each of the six neighbours costing one', () => {
    const s = world(); const u = unit(s, 0, 'warrior', 5, 5);
    for (const [x, y] of [[5, 4], [6, 4], [4, 5], [6, 5], [5, 6], [6, 6]]) expect(reach(s, u, x, y)).toBe(1);
    expect(reach(s, u, 6, 7)).toBe(0);
    expect(reach(s, u, 4, 4)).toBe(0); // (4,4) and (4,6) touched (5,5) on the square grid; on hexes they are two steps away
    expect(reach(s, u, 4, 6)).toBe(0);
    expect(reach(s, u, 7, 7)).toBeUndefined();
    expect(reach(s, u, 8, 5)).toBeUndefined();
  });
  it('wraps around both seams', () => {
    const s = world(); const u = unit(s, 0, 'warrior', 0, 0);
    expect(reach(s, u, s.w - 1, s.h - 1)).toBe(1);
    applyAction(s, { type: 'move', unit: u.id, x: -2, y: 0 });
    expect([u.x, u.y]).toEqual([s.w - 2, 0]);
  });
  it('charges 2 for forest, hills and marsh but lets a last point enter', () => {
    const s = world(); const u = unit(s, 0, 'warrior', 5, 5);
    tile(s, 6, 5).feature = 'forest'; tile(s, 7, 4).hills = true; tile(s, 6, 6).feature = 'marsh';
    expect(reach(s, u, 6, 5)).toBe(0);
    expect(reach(s, u, 6, 6)).toBe(0);
    tile(s, 6, 4).terrain = 'plains';
    applyAction(s, { type: 'move', unit: u.id, x: 6, y: 4 });
    expect(reach(s, u, 7, 4)).toBe(0);
    const sc = unit(s, 0, 'scout', 5, 8); tile(s, 6, 8).feature = 'forest'; tile(s, 7, 8).hills = true;
    expect(reach(s, sc, 7, 8)).toBe(1);
  });
  it('blocks mountains and water, and stops at a river unless bridged by road', () => {
    const s = world(); const u = unit(s, 0, 'warrior', 5, 5);
    tile(s, 6, 5).terrain = 'mountain'; tile(s, 4, 5).terrain = 'coast';
    expect(reach(s, u, 6, 5)).toBeUndefined();
    expect(reach(s, u, 4, 5)).toBeUndefined();
    tile(s, 5, 6).river = true;
    expect(reach(s, u, 5, 6)).toBe(0);
    tile(s, 5, 6).road = true;
    expect(reach(s, u, 5, 6)).toBe(1);
    tile(s, 5, 5).road = true;
    expect(reach(s, u, 5, 6)).toBe(1.5);
  });
  it('embarks with Sailing, ends the move, and needs Cartography for ocean', () => {
    const s = world(); const u = unit(s, 0, 'warrior', 5, 5);
    for (let x = 6; x < 9; x++) tile(s, x, 5).terrain = 'coast';
    tile(s, 9, 5).terrain = 'ocean';
    tech(s, 0, 'sailing');
    expect(reach(s, u, 6, 5)).toBe(0);
    applyAction(s, { type: 'move', unit: u.id, x: 6, y: 5 });
    expect(u.embarked).toBe(true);
    u.moves = 3;
    expect(reach(s, u, 8, 5)).toBe(1);
    expect(reach(s, u, 9, 5)).toBeUndefined();
    tech(s, 0, 'cartography');
    expect(reach(s, u, 9, 5)).toBe(0);
    expect(reach(s, u, 6, 4)).toBe(0); // landing ends the move
    const e = unit(s, 1, 'warrior', 5, 4);
    expect(canDo(s, { type: 'attack', unit: u.id, target: e.id })).toMatch(/Embarked/);
  });
  it('stops beside enemy soldiers, except cavalry and scouts', () => {
    const s = world(); const u = unit(s, 0, 'warrior', 5, 5);
    unit(s, 1, 'warrior', 6, 7);
    expect(reach(s, u, 6, 6)).toBe(0);
    expect(reach(s, u, 6, 4)).toBe(1);
    tech(s, 0, 'riding'); const h = unit(s, 0, 'horseman', 5, 6);
    expect(reach(s, h, 6, 6)).toBe(3);
    unit(s, 1, 'archer', 2, 2); const w2 = unit(s, 0, 'warrior', 2, 4);
    expect(reach(s, w2, 2, 3)).toBe(1); // archers exert no zone
  });
  it('allows one soldier and one civilian per tile and captures civilians', () => {
    const s = world(); const u = unit(s, 0, 'warrior', 5, 5);
    unit(s, 0, 'warrior', 6, 5); const b = unit(s, 0, 'builder', 6, 6);
    expect(reach(s, u, 6, 5)).toBeUndefined();
    expect(reach(s, u, 6, 6)).toBe(1);
    expect(reach(s, u, 7, 5)).toBe(0); // may pass through a friend
    const eb = unit(s, 1, 'builder', 4, 5);
    expect(reach(s, b, 4, 5)).toBeUndefined();
    applyAction(s, { type: 'move', unit: u.id, x: 4, y: 5 });
    expect(eb.owner).toBe(0); expect(u.moves).toBe(0);
  });
  it('refuses illegal moves without changing anything', () => {
    const s = world(); const u = unit(s, 0, 'warrior', 5, 5); const e = unit(s, 1, 'warrior', 9, 9);
    const before = snap(s);
    for (const a of [
      { type: 'move', unit: u.id, x: 12, y: 12 }, { type: 'move', unit: e.id, x: 9, y: 8 }, { type: 'move', unit: 999, x: 1, y: 1 },
      { type: 'attack', unit: u.id, target: e.id }, { type: 'found', unit: u.id }, { type: 'queue', city: 5, item: { kind: 'unit', id: 'warrior' } },
      { type: 'research', tech: 'nope' }, { type: 'promote', unit: u.id, promo: 'battlecry' }, { type: 'nonsense' },
    ] as any[]) { expect(canDo(s, a)).toBeTruthy(); expect(() => applyAction(s, a)).toThrow(); }
    expect(snap(s)).toBe(before);
  });
});

describe('sight', () => {
  it('sees 2 tiles, scouts 3, cities 3, across the seam', () => {
    const s = world(); unit(s, 0, 'warrior', 0, 0);
    let v = visibleTiles(s, 0);
    expect(v[idx(s, 1, 2)]).toBe(1); expect(v[idx(s, 2, 0)]).toBe(1); expect(v[idx(s, 3, 0)]).toBe(0); expect(v[idx(s, 2, 2)]).toBe(0); expect(v[idx(s, -1, -2)]).toBe(1);
    unit(s, 0, 'scout', 10, 10); city(s, 0, 15, 15);
    v = visibleTiles(s, 0);
    expect(v[idx(s, 13, 10)]).toBe(1); expect(v[idx(s, 17, 18)]).toBe(1); expect(v[idx(s, 18, 18)]).toBe(0); expect(v[idx(s, 19, 15)]).toBe(0);
  });
  it('hides a Shade and a Greenbow in forest unless adjacent', () => {
    const s = world(['darkelves', 'elves', 'humans']);
    const shade = unit(s, 0, 'scout', 5, 5); tech(s, 1, 'crossbows');
    const bow = unit(s, 1, 'crossbowman', 8, 8); tile(s, 8, 8).feature = 'forest';
    const far = unit(s, 2, 'warrior', 7, 5);
    expect(canSeeUnit(s, 2, shade)).toBe(false);
    far.x = 6; expect(canSeeUnit(s, 2, shade)).toBe(true);
    const w = unit(s, 2, 'warrior', 10, 8);
    expect(canSeeUnit(s, 2, bow)).toBe(false);
    expect(canDo({ ...s, current: 2 } as State, { type: 'attack', unit: w.id, target: bow.id })).toBeTruthy();
    w.x = 9; expect(canSeeUnit(s, 2, bow)).toBe(true);
    delete tile(s, 8, 8).feature; w.x = 10; expect(canSeeUnit(s, 2, bow)).toBe(true);
  });
  it('hides halfling cities and improvements beyond 2 tiles', () => {
    const s = world(['halflings', 'humans']);
    const c = city(s, 0, 5, 5); const u = unit(s, 1, 'warrior', 8, 5);
    expect(detailHidden(s, 1, idx(s, c.x, c.y))).toBe(true);
    u.x = 7; expect(detailHidden(s, 1, idx(s, c.x, c.y))).toBe(false);
    expect(detailHidden(s, 0, idx(s, c.x, c.y))).toBe(false);
  });
});

describe('combat', () => {
  it('follows the strength-difference table', () => {
    expect(damage(0)).toBe(30); expect(damage(10)).toBe(44); expect(damage(-10)).toBe(20); expect(damage(20)).toBe(66); expect(damage(-40)).toBe(6);
  });
  it('gives equal units 30 each way and applies each modifier', () => {
    const s = world(); const a = unit(s, 0, 'warrior', 5, 5); const d = unit(s, 1, 'warrior', 6, 5);
    let p = previewAttack(s, a, d);
    expect([p.toDefender, p.toAttacker, p.attStr, p.defStr]).toEqual([30, 30, 20, 20]);
    tile(s, 6, 5).feature = 'forest';
    expect(previewAttack(s, a, d).defStr).toBe(23);
    d.fortified = 2; expect(previewAttack(s, a, d).defStr).toBe(29);
    tile(s, 6, 5).river = true; expect(previewAttack(s, a, d).defStr).toBe(34);
    tile(s, 5, 5).river = true; expect(previewAttack(s, a, d).defStr).toBe(29);
    d.hp = 55; expect(previewAttack(s, a, d).defStr).toBe(25);
    unit(s, 0, 'warrior', 7, 6); unit(s, 0, 'warrior', 7, 4);
    p = previewAttack(s, a, d);
    expect(p.attStr).toBe(24);
    expect(p.attLines.find((l) => l[0] === 'Flanking')![1]).toBe(4);
  });
  it('lets ranged units shoot without return fire, at range', () => {
    const s = world(); tech(s, 0, 'archery');
    const a = unit(s, 0, 'archer', 5, 5); const d = unit(s, 1, 'warrior', 7, 5);
    const p = previewAttack(s, a, d);
    expect([p.ranged, p.toAttacker, p.attStr]).toEqual([true, 0, 25]);
    applyAction(s, { type: 'attack', unit: a.id, target: d.id });
    expect(d.hp).toBe(100 - damage(5)); expect(a.hp).toBe(100); expect([a.x, a.y]).toEqual([5, 5]);
    expect(canDo(s, { type: 'attack', unit: a.id, target: d.id })).toMatch(/Already/);
    unit(s, 0, 'scout', 7, 7); const far = unit(s, 1, 'warrior', 9, 9); a.attacksLeft = 1;
    expect(canDo(s, { type: 'attack', unit: a.id, target: far.id })).toMatch(/range/);
  });
  it('applies class bonuses as strength', () => {
    const s = world(['humans', 'elves']); tech(s, 0, 'bronze', 'engineering', 'enchanting'); tech(s, 1, 'riding');
    const sp = unit(s, 0, 'spearman', 5, 5); const h = unit(s, 1, 'horseman', 6, 5);
    expect(previewAttack(s, sp, h).attStr).toBe(35);
    expect(previewAttack(s, h, sp).defStr).toBe(35);
    const cat = unit(s, 0, 'catapult', 3, 5); const w = unit(s, 1, 'warrior', 3, 7);
    expect(previewAttack(s, cat, w).attStr).toBe(18);
    const c = city(s, 1, 10, 10);
    expect(previewCityAttack(s, cat, c).attStr).toBe(35);
    const m = unit(s, 0, 'mage', 12, 5); const f = unit(s, 1, 'warrior', 12, 7); tile(s, 12, 7).feature = 'forest';
    expect(previewAttack(s, m, f).defStr).toBe(20); // arcane ignores terrain
    cat.moved = true;
    expect(canDo(s, { type: 'attack', unit: cat.id, target: w.id })).toMatch(/move and fire/);
  });
  it('kills, advances, awards experience and promotions', () => {
    const s = world(); city(s, 1, 18, 15); const a = unit(s, 0, 'warrior', 5, 5); const d = unit(s, 1, 'warrior', 6, 5); d.hp = 20;
    applyAction(s, { type: 'attack', unit: a.id, target: d.id });
    expect(s.units.includes(d)).toBe(false); expect([a.x, a.y]).toEqual([6, 5]); expect(a.xp).toBe(10); expect(a.hp).toBe(100);
    a.xp = 15; a.hp = 40;
    expect(promoChoices(s, a).map((p) => p.id)).toEqual(['shieldwall', 'battlecry']);
    applyAction(s, { type: 'promote', unit: a.id, promo: 'battlecry' });
    expect(a.hp).toBe(90); expect(promoChoices(s, a)).toEqual([]);
    a.xp = 45; expect(promoChoices(s, a).map((p) => p.id)).toEqual(['tortoise', 'stormer']);
    applyAction(s, { type: 'promote', unit: a.id, promo: 'tortoise' });
    a.xp = 90; expect(promoChoices(s, a).map((p) => p.id)).toEqual(['shieldwall', 'stormer']);
    const e = unit(s, 1, 'warrior', 7, 5); a.hp = 100;
    expect(previewAttack(s, a, e).attStr).toBe(25);
    expect(previewAttack(s, e, a).defStr).toBe(25);
  });
  it('upgrades inside borders for half the new cost and the resources', () => {
    const s = world(['elves', 'humans']); city(s, 0, 5, 5); const u = unit(s, 0, 'warrior', 5, 5); u.xp = 20;
    expect(canDo(s, { type: 'upgrade', unit: u.id })).toMatch(/Iron Working/);
    tech(s, 0, 'ironworking');
    expect(canDo(s, { type: 'upgrade', unit: u.id })).toMatch(/iron/);
    s.players[0].stock.iron = 6; s.players[0].gold = 40;
    expect(upgradeCost(s, u)).toBe(45);
    expect(canDo(s, { type: 'upgrade', unit: u.id })).toMatch(/45 gold/);
    s.players[0].gold = 50;
    applyAction(s, { type: 'upgrade', unit: u.id });
    expect([u.type, s.players[0].gold, s.players[0].stock.iron, u.xp, u.moves]).toEqual(['swordsman', 5, 1, 20, 0]);
    const out = unit(s, 0, 'warrior', 12, 12);
    expect(canDo(s, { type: 'upgrade', unit: out.id })).toMatch(/borders/);
  });
});

describe('cities in combat', () => {
  it('defends with its own strength or its garrison, and strikes from walls', () => {
    const s = world(); const c = city(s, 1, 10, 10, 4); const a = unit(s, 0, 'warrior', 9, 10);
    let p = previewCityAttack(s, a, c);
    expect([p.defStr, p.toDefender, p.toAttacker]).toEqual([18, damage(2), damage(-2)]);
    tech(s, 1, 'ironworking'); const g = unit(s, 1, 'swordsman', 10, 10);
    expect(previewCityAttack(s, a, c).defStr).toBe(36);
    expect(canDo(s, { type: 'attack', unit: a.id, target: g.id })).toMatch(/city/);
    s.current = 1;
    expect(canDo(s, { type: 'strike', city: c.id, target: a.id })).toMatch(/walls/);
    c.buildings.push('walls'); c.bestRanged = 40;
    expect(previewStrike(s, c, a).attStr).toBe(40);
    applyAction(s, { type: 'strike', city: c.id, target: a.id });
    expect(a.hp).toBe(100 - damage(20));
    expect(canDo(s, { type: 'strike', city: c.id, target: a.id })).toMatch(/already/);
  });
  it('is captured by a melee attack that empties its health', () => {
    const s = world(['humans', 'elves']); city(s, 0, 2, 2); const cap = city(s, 1, 10, 10, 8); const other = city(s, 1, 16, 10, 3);
    cap.buildings.push('walls', 'granary', 'monument'); cap.hp = 10;
    cap.quarters.push({ type: 'academy', x: 11, y: 10, pillaged: false }); tile(s, 11, 10).quarter = 'academy';
    unit(s, 1, 'warrior', 10, 10); unit(s, 1, 'builder', 10, 10);
    tech(s, 0, 'archery'); const ar = unit(s, 0, 'archer', 8, 10); const w = unit(s, 0, 'warrior', 9, 10);
    applyAction(s, { type: 'attackCity', unit: ar.id, city: cap.id });
    expect(cap.owner).toBe(1); expect(cap.hp).toBe(0);
    expect(canDo(s, { type: 'attackCity', unit: ar.id, city: cap.id })).toBeTruthy();
    delete cap.seat; // this test is about elimination, not the Conquest victory
    applyAction(s, { type: 'attackCity', unit: w.id, city: cap.id });
    expect(cap.owner).toBe(0); expect(cap.size).toBe(6); expect(cap.buildings.includes('walls')).toBe(false);
    expect(cap.quarters[0].pillaged).toBe(true); expect([w.x, w.y]).toEqual([10, 10]);
    expect(s.units.filter((u) => u.owner === 1).length).toBe(0);
    expect(cap.capital).toBe(false); expect(other.capital).toBe(true); expect(cap.founder).toBe(1);
    expect(s.players[1].alive).toBe(true);
    other.hp = 1; const w2 = unit(s, 0, 'warrior', 15, 10);
    applyAction(s, { type: 'attackCity', unit: w2.id, city: other.id });
    expect(s.players[1].alive).toBe(false); expect(s.over).toBe(true); expect(s.winner).toBe(0);
  });
});

describe('exploring on its own', () => {
  it('is an order for soldiers and scouts, not for settlers', async () => {
    const s = world(); const u = unit(s, 0, 'scout', 5, 5); const st = unit(s, 0, 'settler', 8, 8);
    expect(canDo(s, { type: 'explore', unit: st.id, on: true })).toMatch(/do not explore/);
    u.asleep = true;
    applyAction(s, { type: 'explore', unit: u.id, on: true });
    expect(u.exploring).toBe(true); expect(u.asleep).toBeUndefined();
    applyAction(s, { type: 'explore', unit: u.id, on: false });
    expect(u.exploring).toBeUndefined();
  });
  it('steps toward land the realm has not seen', async () => {
    const { exploreStep, resetAiMemo } = await import('../src/ai/ai');
    resetAiMemo();
    const s = world(); const u = unit(s, 0, 'scout', 5, 5);
    const a = exploreStep(s, u);
    expect(a?.type).toBe('move');
    expect(canDo(s, a!)).toBeNull();
    for (let i = 0; i < s.tiles.length; i++) s.players[0].explored[i] = 1;
    expect(exploreStep(s, u)).toBeNull();
  });
});

describe('healing', () => {
  it('heals a resting unit by where it stands, most of all in a city with a Garrison', async () => {
    const { unitHealing, startTurn } = await import('../src/engine');
    const s = world(); const c = city(s, 0, 5, 5);
    const u = unit(s, 0, 'warrior', 5, 5), f = unit(s, 0, 'warrior', 15, 15);
    expect(unitHealing(s, u)).toEqual({ amount: 20, where: 'city' });
    expect(unitHealing(s, f)).toEqual({ amount: 10, where: 'field' });
    c.quarters.push({ type: 'garrison', x: 6, y: 5 } as any);
    expect(unitHealing(s, u)).toEqual({ amount: 30, where: 'garrison' });
    u.hp = 50; f.hp = 50; f.moved = true;
    startTurn(s, 0);
    expect(u.hp).toBe(80); expect(u.healed).toBe(30);
    expect(f.hp).toBe(50); expect(f.healed).toBeUndefined();
  });
  it('rests a unit until it is whole, then wakes it', async () => {
    const { startTurn } = await import('../src/engine');
    const s = world(); const u = unit(s, 0, 'warrior', 15, 15);
    expect(canDo(s, { type: 'rest', unit: u.id })).toMatch(/full health/);
    u.hp = 85;
    applyAction(s, { type: 'rest', unit: u.id });
    expect(u.asleep).toBe(true); expect(u.resting).toBe(true);
    startTurn(s, 0);
    expect(u.hp).toBe(95); expect(u.asleep).toBe(true);
    startTurn(s, 0);
    expect(u.hp).toBe(100); expect(u.asleep).toBeUndefined(); expect(u.resting).toBeUndefined();
  });
  it('repairs a city faster behind Walls and with soldiers inside, and not while under attack', async () => {
    const { cityRepair, startTurn, underAttack } = await import('../src/engine');
    const s = world(); const c = city(s, 0, 5, 5);
    expect(cityRepair(s, c)).toBe(20);
    c.buildings.push('walls'); unit(s, 0, 'warrior', 5, 5);
    expect(cityRepair(s, c)).toBe(40);
    c.hp = 100; c.hitTurn = s.turn;
    expect(underAttack(s, c)).toBe(true);
    startTurn(s, 0);
    expect(c.hp).toBe(100);
    c.hitTurn = s.turn - 2;
    startTurn(s, 0);
    expect(c.hp).toBe(140); expect(c.repaired).toBe(40);
  });
});

describe('turn limit', () => {
  it('ends by fame at the age limit, or at turn 1,000 in a long match', async () => {
    const { endTurn, foundCity, TURN_CAP } = await import('../src/engine');
    const two = (endless: boolean, turn: number) => { const s = world(); foundCity(s, 0, 4, 4); foundCity(s, 1, 16, 12); if (endless) s.endless = true; s.turn = turn; return s; };
    const round = (s: ReturnType<typeof world>) => { endTurn(s); endTurn(s); };
    const a = two(false, 120); round(a);
    expect(a.over).toBe(true); expect(a.victory).toBe('fame');
    const b = two(true, 120); round(b);
    expect(b.over).toBe(false); expect(b.turn).toBe(121);
    const c = two(true, TURN_CAP); round(c);
    expect(c.over).toBe(true); expect(c.victory).toBe('fame');
  });
});
