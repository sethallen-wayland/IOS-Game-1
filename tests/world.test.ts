import { describe, expect, it } from 'vitest';
import {
  applyAction, canDo, castsAllowed, CITADEL_NAME, cityStrength, cityYields, createGame, fame, fameBreakdown, itemBlock, neutralRound, NEUTRAL, previewAttack,
  removeUnit, returnHeroes, spellCost, startTurn, unitDef, type State,
} from '../src/engine';
import { city, tech, tile, unit, world } from './helpers';

const pass = (s: State) => { applyAction(s, { type: 'endTurn' }); applyAction(s, { type: 'endTurn' }); };

describe('ruins and lairs', () => {
  it('scatters both on a new map, away from the starts', () => {
    const s = createGame({ seed: 5, size: 'small', players: ['humans', 'elves', 'dwarves', 'orcs'].map((race) => ({ race: race as 'humans', ai: true, difficulty: 'normal' as const })) });
    expect(s.tiles.filter((t) => t.ruin).length).toBeGreaterThan(8);
    const lairs = s.tiles.filter((t) => t.lair).length;
    expect(lairs).toBeGreaterThan(3);
    expect(s.units.filter((u) => u.owner === NEUTRAL && tile(s, u.x, u.y).lair).length).toBe(lairs);
  });
  it('gives a ruin to the first unit to enter, and twice to a Pathfinder', () => {
    const s = world(); city(s, 0, 5, 5); city(s, 1, 18, 15);
    tile(s, 9, 9).ruin = true; tile(s, 12, 9).ruin = true;
    const w = unit(s, 0, 'warrior', 8, 9), pf = unit(s, 0, 'pathfinder', 11, 9);
    const before = s.log.length;
    applyAction(s, { type: 'move', unit: w.id, x: 9, y: 9 });
    expect(tile(s, 9, 9).ruin).toBeUndefined();
    // the find, and a word on the taint that plundering a ruin brings
    expect(s.log.length).toBe(before + 2);
    applyAction(s, { type: 'move', unit: pf.id, x: 12, y: 9 });
    expect(s.log.length).toBe(before + 4);
    expect([s.dark.dread, s.players[0].taint]).toEqual([4, 4]);
  });
  it('rewards the soldier who clears a lair, and sends raiders out to pillage', () => {
    const s = world(); const c = city(s, 0, 5, 5); city(s, 1, 18, 15);
    tile(s, 10, 5).lair = true;
    unit(s, NEUTRAL, 'warrior', 10, 5);
    tile(s, 6, 5).improvement = 'farm';
    s.turn = 20;
    for (let k = 0; k < 12; k++) { s.turn++; neutralRound(s); }
    expect(s.units.some((u) => u.roams === 'raider') || tile(s, 6, 5).pillaged).toBe(true);
    expect(tile(s, 6, 5).pillaged).toBe(true);
    expect(c.owner).toBe(0);
    for (const u of s.units.filter((x) => x.owner === NEUTRAL)) s.units.splice(s.units.indexOf(u), 1);
    const w = unit(s, 0, 'warrior', 9, 5);
    const gold = s.players[0].gold, f = s.players[0].bonusFame;
    applyAction(s, { type: 'move', unit: w.id, x: 10, y: 5 });
    expect(tile(s, 10, 5).lair).toBeUndefined();
    expect(s.players[0].gold).toBeGreaterThan(gold);
    expect(s.players[0].bonusFame).toBe(f + 3);
  });
});

describe('heroes', () => {
  it('are called at the capital, one of each, one more each age', () => {
    const s = world(); const c = city(s, 0, 5, 5); const c2 = city(s, 0, 10, 10); city(s, 1, 18, 15);
    expect(itemBlock(s, c2, { kind: 'unit', id: 'warlord' })).toMatch(/capital/);
    expect(itemBlock(s, c, { kind: 'unit', id: 'warlord' })).toBeNull();
    unit(s, 0, 'warlord', 6, 6);
    expect(itemBlock(s, c, { kind: 'unit', id: 'warlord' })).toMatch(/already/);
    expect(itemBlock(s, c, { kind: 'unit', id: 'sage' })).toMatch(/each age/);
    s.turn = 30;
    expect(itemBlock(s, c, { kind: 'unit', id: 'sage' })).toBeNull();
  });
  it('grow stronger with level, lend strength to neighbours, and carry artifacts', () => {
    const s = world(); city(s, 0, 5, 5); city(s, 1, 18, 15);
    const h = unit(s, 0, 'warlord', 9, 9), w = unit(s, 0, 'warrior', 10, 10), e = unit(s, 1, 'warrior', 10, 9);
    const base = previewAttack(s, h, e).attStr;
    h.xp = 50;
    expect(previewAttack(s, h, e).attStr).toBe(base + 8);
    h.items = ['dawnblade'];
    expect(previewAttack(s, h, e).attStr).toBe(base + 14);
    expect(previewAttack(s, w, e).attLines.some((l) => l[0] === 'Warlord nearby' && l[1] === 3)).toBe(true);
  });
  it('fall, keep what they carry, and return at the capital', () => {
    const s = world(); const c = city(s, 0, 5, 5); city(s, 1, 18, 15);
    const h = unit(s, 0, 'warlord', 9, 9); h.hp = 5; h.xp = 20; h.items = ['wayboots'];
    const e = unit(s, 1, 'champion', 10, 9);
    s.current = 1;
    applyAction(s, { type: 'attack', unit: e.id, target: h.id });
    expect(s.units.includes(h)).toBe(false);
    expect(s.players[0].fallen).toHaveLength(1);
    s.turn = s.players[0].fallen[0].back;
    startTurn(s, 0);
    const back = s.units.find((u) => u.owner === 0 && u.type === 'warlord')!;
    expect([back.x, back.y]).toEqual([c.x, c.y]);
    expect([back.xp, back.items]).toEqual([20, ['wayboots']]);
    expect(s.players[0].fallen).toHaveLength(0);
  });
});

describe('spells', () => {
  it('need the tech, mana, a cast and reach', () => {
    const s = world(); city(s, 0, 5, 5); city(s, 1, 18, 15);
    const w = unit(s, 0, 'warrior', 6, 6); w.hp = 40;
    const cast = { type: 'cast' as const, spell: 'mend' as const, x: 6, y: 6 };
    expect(canDo(s, cast)).toMatch(/Not studied/);
    expect(canDo(s, { type: 'study', spell: 'mend' })).toMatch(/Rites/);
    tech(s, 0, 'rites'); s.players[0].spells.push('mend');
    expect(canDo(s, cast)).toMatch(/15 mana/);
    s.players[0].mana = 100;
    expect(canDo(s, { ...cast, x: 12, y: 12 })).toMatch(/reach/);
    applyAction(s, cast);
    expect([w.hp, s.players[0].mana]).toEqual([80, 85]);
    expect(castsAllowed(s, 0)).toBe(1);
    expect(canDo(s, cast)).toMatch(/No casts left/);
    startTurn(s, 0);
    expect(canDo(s, cast)).toBeNull();
  });
  it('burn enemies, bless harvests, banish roamers, and cost a Sage less', () => {
    const s = world(); const c = city(s, 0, 5, 5, 3); city(s, 1, 18, 15);
    tech(s, 0, 'rites', 'enchanting', 'arcana'); s.players[0].mana = 500; s.players[0].spells.push('firebolt', 'harvest', 'banish');
    const e = unit(s, 1, 'warrior', 7, 7); e.hp = 25;
    applyAction(s, { type: 'cast', spell: 'firebolt', x: 7, y: 7 });
    expect(s.units.includes(e)).toBe(false);
    s.players[0].casts = 0;
    const food = cityYields(s, c).total.food;
    applyAction(s, { type: 'cast', spell: 'harvest', x: 5, y: 5 });
    expect(cityYields(s, c).total.food).toBe(Math.floor(food * 1.5));
    s.players[0].casts = 0;
    const r = unit(s, NEUTRAL, 'warrior', 7, 5); r.roams = 'raider';
    expect(canDo(s, { type: 'cast', spell: 'banish', x: 6, y: 6 })).toMatch(/raider or thrall/);
    applyAction(s, { type: 'cast', spell: 'banish', x: 7, y: 5 });
    expect(s.units.includes(r)).toBe(false);
    expect(spellCost(s, 0, 'firebolt')).toBe(25);
    unit(s, 0, 'sage', 4, 4);
    expect(spellCost(s, 0, 'firebolt')).toBe(19);
  });
});

describe('the dark power', () => {
  it('warns, raises its Citadel, taxes Fame, sends thralls, and can be thrown down', () => {
    const s = world(['humans', 'elves'], 30, 24); const c = city(s, 0, 5, 5, 4); city(s, 1, 22, 18);
    s.dark.dread = 49; s.turn = 1;
    while (s.turn < 2) pass(s);
    // dread creeps up by 1 every 2 turns on a map this size: at 50 everyone is warned, and the Citadel rises as the next round turns
    expect(s.log.some((l) => /Dread has reached 50/.test(l.text) && l.alert)).toBe(true);
    expect(s.cities.some((x) => x.dark)).toBe(false);
    const before = fame(s, 0);
    while (s.turn < 10) pass(s);
    const cit = s.cities.find((x) => x.dark)!;
    expect(cit.name).toBe(CITADEL_NAME);
    expect(fameBreakdown(s, 0).shadow).toBeLessThan(0);
    expect(fame(s, 0)).toBeLessThan(before + 20);
    while (s.turn < 24) pass(s);
    expect(s.units.some((u) => u.roams === 'thrall')).toBe(true);
    expect(c.owner).toBe(0);
    // storm it
    for (const u of s.units.filter((x) => x.x === cit.x && x.y === cit.y)) s.units.splice(s.units.indexOf(u), 1);
    cit.hp = 0;
    const h = unit(s, 0, 'warlord', cit.x + 1, cit.y);
    const f = s.players[0].bonusFame;
    applyAction(s, { type: 'attackCity', unit: h.id, city: cit.id });
    expect(s.cities.includes(cit)).toBe(false);
    expect(s.dark).toMatchObject({ fallen: true, dread: 0, band: 0 });
    expect(s.players[0].bonusFame).toBe(f + 60);
    expect(s.units.some((u) => u.roams === 'thrall')).toBe(false);
    expect(h.items?.length).toBe(1);
    expect(fameBreakdown(s, 0).shadow).toBe(0);
    expect(unitDef(s, h).hero).toBe(true);
  });
});

describe('review fixes', () => {
  const total = (l: [string, number][]) => l.reduce((a, [, v]) => a + v, 0);
  it('keeps the Citadel\'s dark stone when its garrison is the stronger line', () => {
    const s = world(); city(s, 0, 5, 5); city(s, 1, 18, 15);
    const c = city(s, NEUTRAL, 12, 9); c.dark = true; c.size = 6;
    const bare = total(cityStrength(s, c));
    unit(s, NEUTRAL, 'swordsman', 12, 9);
    expect(cityStrength(s, c).some(([n]) => n === 'Dark stone')).toBe(true);
    expect(total(cityStrength(s, c))).toBeGreaterThan(bare);
  });
  it('lets a returning hero claim a ruin it appears on, and never puts it on a lair', () => {
    const s = world(); city(s, 0, 5, 5); city(s, 1, 18, 15);
    unit(s, 0, 'warrior', 5, 5);
    s.players[0].fallen.push({ type: 'warlord', xp: 0, promos: [], items: [], back: s.turn });
    returnHeroes(s, 0);
    const hero = s.units.find((u) => u.type === 'warlord')!;
    expect(tile(s, hero.x, hero.y).lair).toBeUndefined();
    const s2 = world(); city(s2, 0, 5, 5); city(s2, 1, 18, 15);
    unit(s2, 0, 'warrior', 5, 5);
    for (const t of s2.tiles) if (t.city === undefined) t.ruin = true;
    for (const t of s2.tiles) if (t.city !== undefined) t.ruin = true;
    tile(s2, 5, 5).ruin = undefined;
    s2.players[0].fallen.push({ type: 'warlord', xp: 0, promos: [], items: [], back: s2.turn });
    returnHeroes(s2, 0);
    const h2 = s2.units.find((u) => u.type === 'warlord')!;
    expect(tile(s2, h2.x, h2.y).ruin).toBeUndefined();
  });
  it('does not count a visitor on a lair as its guard', () => {
    const s = world(); city(s, 0, 5, 5); city(s, 1, 18, 15);
    tile(s, 10, 5).lair = true;
    unit(s, 0, 'builder', 10, 5);
    s.turn = 20;
    for (let k = 0; k < 12; k++) { s.turn++; neutralRound(s); }
    expect(s.units.some((u) => u.roams === 'raider')).toBe(false);
  });
  it('frees a disbanded hero\'s artifacts to be found again', () => {
    const s = world(); city(s, 0, 5, 5); city(s, 1, 18, 15);
    const hero = unit(s, 0, 'warlord', 6, 6);
    hero.items = ['x1']; s.found = ['x1', 'x2'];
    removeUnit(s, hero, true);
    expect(s.found).toEqual(['x2']);
  });
  it('mends the wounded unit on a shared tile', () => {
    const s = world(); city(s, 0, 5, 5); city(s, 1, 18, 15);
    tech(s, 0, 'rites'); s.players[0].mana = 100; s.players[0].spells.push('mend');
    unit(s, 0, 'warrior', 6, 5);
    const b = unit(s, 0, 'builder', 6, 5); b.hp = 50;
    expect(canDo(s, { type: 'cast', spell: 'mend', x: 6, y: 5 })).toBeNull();
    applyAction(s, { type: 'cast', spell: 'mend', x: 6, y: 5 });
    expect(b.hp).toBe(90);
  });
});
