import { describe, expect, it } from 'vitest';
import {
  applyAction, buildingDefFor, canDo, cityYields, contentment, drakeLimit, housing, idx, income, jobsHere, previewAttack, reachable, startTurn,
  tileYield, unitDef, unitSight, upkeep, type State, type Unit,
} from '../src/engine';
import { city, tech, tile, unit, world } from './helpers';

const reach = (s: State, u: Unit, x: number, y: number) => reachable(s, u).get(idx(s, x, y));

describe('Humans', () => {
  it('train Men-at-arms without iron and Yeomen with range 3', () => {
    const s = world(['humans', 'elves']); const c = city(s, 0, 5, 5); tech(s, 0, 'ironworking', 'archery'); tech(s, 1, 'ironworking');
    expect(canDo(s, { type: 'queue', city: c.id, item: { kind: 'unit', id: 'swordsman' } })).toBeNull();
    const y = unit(s, 0, 'archer', 5, 8); const e = unit(s, 1, 'warrior', 8, 8); unit(s, 0, 'scout', 6, 8);
    expect(canDo(s, { type: 'attack', unit: y.id, target: e.id })).toBeNull();
    const guild = buildingDefFor('humans', 'workshop');
    expect([guild.name, guild.yields]).toEqual(['Guildhall', { production: 2, gold: 2 }]);
  });
});

describe('Wood Elves', () => {
  it('build inside forest and never clear it', () => {
    const s = world(['elves', 'humans']); const c = city(s, 0, 5, 5, 1); tech(s, 0, 'farming', 'woodcraft', 'runes', 'rites', 'enchanting');
    tile(s, 6, 5).feature = 'forest'; tile(s, 6, 6).feature = 'forest';
    const b = unit(s, 0, 'builder', 6, 5);
    expect(jobsHere(s, b)).toEqual(['farm', 'lumbercamp']);
    applyAction(s, { type: 'work', unit: b.id, job: 'farm' });
    expect(tile(s, 6, 5).feature).toBe('forest');
    expect(tileYield(s, 0, tile(s, 6, 5))).toMatchObject({ food: 2, production: 1 });
    applyAction(s, { type: 'queue', city: c.id, item: { kind: 'quarter', id: 'sanctum', x: 6, y: 6 } });
    c.progress['quarter:sanctum'] = 60; startTurn(s, 0);
    expect(tile(s, 6, 6).feature).toBe('forest');
    const y = cityYields(s, c);
    expect(y.lines.food).toContainEqual(['Forest quarters', 1]);
    expect(y.total.mana).toBe(1); // base 1; one forest beside it rounds down
    c.buildings.push('shrine');
    expect(cityYields(s, c).lines.food).toContainEqual(['Moonwell', 1]);
  });
  it('field Wardens that strike twice and Greenbows that fight better in forest', () => {
    const s = world(['elves', 'humans']); city(s, 1, 18, 15); tech(s, 0, 'crossbows');
    const w = unit(s, 0, 'scout', 5, 5); const a = unit(s, 1, 'warrior', 6, 5); const b = unit(s, 1, 'warrior', 5, 6);
    expect(unitDef(s, w).strength).toBe(18);
    applyAction(s, { type: 'attack', unit: w.id, target: a.id });
    expect(canDo(s, { type: 'attack', unit: w.id, target: b.id })).toBeNull();
    applyAction(s, { type: 'attack', unit: w.id, target: b.id });
    expect(canDo(s, { type: 'attack', unit: w.id, target: a.id })).toMatch(/Already/);
    const g = unit(s, 0, 'crossbowman', 10, 10); const t = unit(s, 1, 'warrior', 12, 10);
    expect(previewAttack(s, g, t).attStr).toBe(40);
    tile(s, 10, 10).feature = 'forest';
    expect(previewAttack(s, g, t).attStr).toBe(45);
  });
});

describe('Dwarves', () => {
  it('cross, work and mine mountains', () => {
    const s = world(['dwarves', 'humans']); const c = city(s, 0, 5, 5, 1); tech(s, 0, 'mining'); c.focus = 'production';
    tile(s, 6, 5).terrain = 'mountain';
    const d = unit(s, 0, 'warrior', 7, 5); const h = unit(s, 1, 'warrior', 7, 4);
    expect(reach(s, d, 6, 5)).toBe(0);
    s.current = 1; expect(reach(s, h, 6, 5)).toBeUndefined(); s.current = 0;
    expect(tileYield(s, 0, tile(s, 6, 5)).production).toBe(2);
    expect(tileYield(s, 1, tile(s, 6, 5)).production).toBe(0);
    expect(cityYields(s, c).worked).toContain(idx(s, 6, 5));
    const b = unit(s, 0, 'builder', 6, 5);
    applyAction(s, { type: 'work', unit: b.id, job: 'mine' });
    expect(tileYield(s, 0, tile(s, 6, 5)).production).toBe(3);
  });
  it('have Ironbreakers, Thunder-rams and the Deep forge', () => {
    const s = world(['dwarves', 'humans']); const c = city(s, 0, 5, 5, 0); tech(s, 0, 'bronze', 'engineering');
    const ib = unit(s, 0, 'spearman', 10, 10); const e = unit(s, 1, 'warrior', 11, 10);
    expect(previewAttack(s, e, ib).defStr).toBe(32);
    const ram = unit(s, 0, 'catapult', 10, 12); ram.moved = true; const t = unit(s, 1, 'warrior', 12, 12);
    unit(s, 0, 'scout', 11, 13);
    expect(canDo(s, { type: 'attack', unit: ram.id, target: t.id })).toBeNull();
    c.quarters.push({ type: 'forge', x: 6, y: 5, pillaged: false }); tile(s, 6, 5).quarter = 'forge';
    c.buildings.push('workshop', 'foundry'); tile(s, 4, 5).improvement = 'mine'; tile(s, 4, 4).improvement = 'mine';
    expect(cityYields(s, c).lines.production).toContainEqual(['Deep forge', 6]);
  });
});

describe('Orcs', () => {
  it('ignore contentment but grow restless without battle', () => {
    const s = world(['orcs', 'humans']); const c = city(s, 0, 5, 5, 12); city(s, 1, 18, 15);
    expect(contentment(s, 0).get(c.id)!.balance).toBeLessThan(-3);
    expect(cityYields(s, c).percent).toBe(0); expect(cityYields(s, c).unrest).toBe(false);
    s.turn = 16;
    expect(cityYields(s, c).percentLines).toEqual([['Restless: no battle in 15 turns', -10]]);
    const b = unit(s, 0, 'warrior', 10, 10); const e = unit(s, 1, 'warrior', 11, 10);
    applyAction(s, { type: 'attack', unit: b.id, target: e.id });
    expect(cityYields(s, c).percent).toBe(0);
  });
  it('have Brutes, Raiders and the War pit', () => {
    const s = world(['orcs', 'humans']); const c = city(s, 0, 5, 5, 1); const h = city(s, 1, 15, 5, 1); tech(s, 0, 'riding', 'drill');
    const b = unit(s, 0, 'warrior', 5, 5);
    expect([unitDef(s, b).strength, unitDef(s, b).upkeep]).toEqual([28, 0]);
    tile(s, 14, 5).improvement = 'farm'; const r = unit(s, 0, 'horseman', 14, 5);
    applyAction(s, { type: 'pillage', unit: r.id });
    expect([s.players[0].gold, r.moves, tile(s, 14, 5).pillaged]).toEqual([100, 4, true]);
    expect(h.owner).toBe(1);
    c.quarters.push({ type: 'garrison', x: 6, y: 5, pillaged: false }); c.buildings.push('barracks');
    b.x = 9; c.queue.push({ kind: 'unit', id: 'warrior' }); c.progress['unit:warrior'] = 40; startTurn(s, 0);
    expect(s.units[s.units.length - 1].xp).toBe(15);
  });
});

describe('Dark Elves', () => {
  it('pay upkeep in mana, rush with mana and draw mana from the capital', () => {
    const s = world(['darkelves', 'humans']); const c = city(s, 0, 5, 5, 0); c.buildings.push('granary'); tech(s, 0, 'ironworking');
    unit(s, 0, 'swordsman', 5, 5); unit(s, 0, 'warrior', 6, 5);
    expect(upkeep(s, 0)).toEqual({ gold: 0, mana: 2 });
    expect(cityYields(s, c).total.mana).toBe(3);
    expect(income(s, 0)).toMatchObject({ gold: 3, mana: 1 });
    c.queue.push({ kind: 'unit', id: 'scout' }); s.players[0].mana = 90;
    applyAction(s, { type: 'rush', city: c.id, mana: true });
    expect(s.players[0].mana).toBe(0); expect(s.players[0].gold).toBe(50);
  });
  it('have Shades that pillage, Blood mages and the Black library', () => {
    const s = world(['darkelves', 'humans']); city(s, 0, 2, 2); city(s, 1, 15, 5); tech(s, 0, 'enchanting');
    tile(s, 14, 5).improvement = 'farm'; const sh = unit(s, 0, 'scout', 14, 5);
    expect(canDo(s, { type: 'pillage', unit: sh.id })).toBeNull();
    const m = unit(s, 0, 'mage', 10, 10); m.hp = 50; const e = unit(s, 1, 'warrior', 12, 10); e.hp = 5;
    applyAction(s, { type: 'attack', unit: m.id, target: e.id });
    expect(m.hp).toBe(65);
    expect(buildingDefFor('darkelves', 'library').yields).toEqual({ lore: 3, mana: 1 });
    const hs = world(['humans', 'elves']); city(hs, 1, 15, 5); tile(hs, 14, 5).improvement = 'farm';
    expect(canDo(hs, { type: 'pillage', unit: unit(hs, 0, 'scout', 14, 5).id })).toMatch(/Scouts/);
  });
});

describe('Lizardfolk', () => {
  it('walk coast and marsh freely and farm the marsh', () => {
    const s = world(['lizardfolk', 'humans']); const u = unit(s, 0, 'warrior', 5, 5);
    tile(s, 6, 5).terrain = 'coast'; tile(s, 7, 5).terrain = 'coast'; tile(s, 5, 6).feature = 'marsh'; tile(s, 5, 7).feature = 'marsh';
    expect(reach(s, u, 7, 5)).toBe(0); expect(reach(s, u, 5, 7)).toBe(0);
    applyAction(s, { type: 'move', unit: u.id, x: 6, y: 5 });
    expect([u.embarked, u.moves]).toEqual([false, 1]);
    const e = unit(s, 1, 'warrior', 6, 4);
    expect(canDo(s, { type: 'attack', unit: u.id, target: e.id })).toBeNull();
    expect(tileYield(s, 0, tile(s, 5, 6))).toMatchObject({ food: 2, production: 1 });
    expect(tileYield(s, 1, tile(s, 5, 6))).toMatchObject({ food: 1, production: 0 });
  });
  it('have Skinks, Saurians and the Spawning pool', () => {
    const s = world(['lizardfolk', 'humans']); const c = city(s, 0, 5, 5, 0); tech(s, 0, 'ironworking', 'archery');
    expect(canDo(s, { type: 'queue', city: c.id, item: { kind: 'unit', id: 'swordsman' } })).toBeNull();
    const sa = unit(s, 0, 'swordsman', 12, 12); sa.hp = 50; tile(s, 12, 12).feature = 'marsh';
    expect(unitDef(s, sa).strength).toBe(40);
    startTurn(s, 0); expect(sa.hp).toBe(70);
    expect(unitDef(s, unit(s, 0, 'archer', 1, 1)).move).toBe(3);
    c.buildings.push('granary');
    expect(housing(s, c).lines).toContainEqual(['Spawning pool', 2]);
    expect(cityYields(s, c).lines.food).toContainEqual(['Spawning pool', 2]);
  });
});

describe('Halflings', () => {
  it('fight at -3 and have Slingers, Bounders and the Burrow', () => {
    const s = world(['halflings', 'humans']); const c = city(s, 0, 5, 5, 6); city(s, 1, 18, 15); tech(s, 0, 'archery', 'bronze');
    const w = unit(s, 0, 'warrior', 10, 10); const e = unit(s, 1, 'warrior', 11, 10);
    expect(previewAttack(s, w, e).attStr).toBe(17); expect(previewAttack(s, e, w).defStr).toBe(17);
    const sl = unit(s, 0, 'archer', 11, 11);
    expect([unitDef(s, sl).cost, unitDef(s, sl).range, sl.attacksLeft]).toEqual([30, 1, 2]);
    applyAction(s, { type: 'attack', unit: sl.id, target: e.id });
    expect(canDo(s, { type: 'attack', unit: sl.id, target: e.id })).toBeNull();
    const b = unit(s, 0, 'spearman', 1, 1);
    expect([unitDef(s, b).move, unitSight(s, b)]).toEqual([3, 3]);
    c.buildings.push('tavern');
    expect(contentment(s, 0).get(c.id)!.supply).toBe(2);
    expect(housing(s, c).lines).toContainEqual(['Burrow', 2]);
  });
});

describe('Drakkull', () => {
  it('fly Drake riders over anything, one per city near a mountain', () => {
    const s = world(['drakkull', 'humans']); const c = city(s, 0, 5, 5, 1); const far = city(s, 0, 15, 15, 1); tech(s, 0, 'riding', 'drill');
    const q = (cc = c) => canDo(s, { type: 'queue', city: cc.id, item: { kind: 'unit', id: 'drakerider' } });
    expect(drakeLimit(s, 0)).toBe(0); expect(q()).toMatch(/limit/);
    tile(s, 7, 5).terrain = 'mountain';
    expect(drakeLimit(s, 0)).toBe(1); expect(q()).toBeNull(); expect(q(far)).toBeNull();
    applyAction(s, { type: 'queue', city: c.id, item: { kind: 'unit', id: 'drakerider' } });
    expect(q(far)).toMatch(/limit/);
    c.progress['unit:drakerider'] = 110; startTurn(s, 0);
    expect(c.queue.length).toBe(1); // waits for 40 mana
    s.players[0].mana = 50; startTurn(s, 0);
    const r = s.units.find((u) => u.type === 'drakerider')!;
    expect(s.players[0].mana).toBe(17); expect(q()).toMatch(/limit/);
    far.quarters.push({ type: 'garrison', x: 16, y: 15, pillaged: false }); far.buildings.push('barracks');
    expect(drakeLimit(s, 0)).toBe(2); expect(q(far)).toBeNull();
    r.x = 10; r.y = 10; r.moves = 4;
    for (const [x, y, t] of [[11, 10, 'mountain'], [12, 10, 'ocean'], [13, 10, 'mountain']] as const) tile(s, x, y).terrain = t;
    unit(s, 1, 'warrior', 12, 11);
    expect(reach(s, r, 14, 10)).toBe(0); expect(reach(s, r, 12, 10)).toBe(2);
    expect(unitSight(s, unit(s, 0, 'scout', 1, 1))).toBe(4);
    const hs = world(['humans', 'elves']); const hc = city(hs, 0, 5, 5); tech(hs, 0, 'riding');
    expect(canDo(hs, { type: 'queue', city: hc.id, item: { kind: 'unit', id: 'drakerider' } })).toMatch(/Drakkull/);
  });
});
