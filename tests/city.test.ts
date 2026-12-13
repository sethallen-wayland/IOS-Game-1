import { describe, expect, it } from 'vitest';
import {
  adjacency, applyAction, canDo, cityYields, contentment, cultureNeeded, fame, fameBreakdown, growthNeeded, housing, idx, income, jobsHere,
  quarterLimit, quarterSpots, rushCost, startTurn, stockIncome, tilePrice, upkeep, techPath, endTurn, AGE_AWARD,
} from '../src/engine';
import { city, snap, tech, tile, unit, world } from './helpers';

describe('city yields', () => {
  it('gives the centre its floor and the capital its bonus, with a breakdown', () => {
    const s = world(); const c = city(s, 0, 5, 5); c.size = 0;
    const y = cityYields(s, c);
    expect(y.total).toEqual({ food: 3, production: 3, gold: 3, lore: 3, culture: 2, mana: 0 });
    expect(y.lines.gold).toEqual([['City centre', 1], ['Capital', 2]]);
    const d = city(s, 0, 12, 5); d.size = 0;
    expect(cityYields(s, d).total).toEqual({ food: 3, production: 2, gold: 1, lore: 2, culture: 1, mana: 0 });
  });
  it('works one tile per population, chosen by focus', () => {
    const s = world(); const c = city(s, 0, 5, 5, 2);
    tile(s, 6, 5).terrain = 'plains'; tile(s, 6, 5).hills = true; tile(s, 4, 5).terrain = 'coast';
    expect(cityYields(s, c).worked.length).toBe(2);
    c.focus = 'production';
    expect(cityYields(s, c).worked).toContain(idx(s, 6, 5));
    expect(cityYields(s, c).total.production).toBe(3 + 2);
    c.focus = 'gold';
    expect(cityYields(s, c).worked).toContain(idx(s, 4, 5));
    c.focus = 'food';
    expect(cityYields(s, c).total.food).toBe(3 + 4);
    const e = unit(s, 1, 'warrior', 6, 6); c.size = 8;
    expect(cityYields(s, c).worked).not.toContain(idx(s, e.x, e.y));
  });
  it('counts improvements and their resource bonuses', () => {
    const s = world(); const c = city(s, 0, 5, 5, 1); c.focus = 'food';
    const t = tile(s, 6, 5); t.improvement = 'farm'; t.resource = 'grain';
    expect(cityYields(s, c).total.food).toBe(3 + 4);
    t.pillaged = true;
    expect(cityYields(s, c).total.food).toBe(3 + 2);
  });
});

describe('growth, housing and contentment', () => {
  it('grows when the store fills, eating 2 food per population', () => {
    const s = world(); const c = city(s, 0, 5, 5, 1); tile(s, 5, 5).river = true;
    expect(growthNeeded(c)).toBe(12);
    c.food = 11; startTurn(s, 0);
    expect(c.size).toBe(2); expect(c.food).toBe(2);
  });
  it('caps size with housing and shows the causes', () => {
    const s = world(); const c = city(s, 0, 5, 5, 1);
    expect(housing(s, c).total).toBe(2);
    tile(s, 4, 5).terrain = 'coast'; expect(housing(s, c).total).toBe(3);
    tile(s, 6, 5).river = true; expect(housing(s, c).lines).toContainEqual(['Fresh water', 3]);
    tile(s, 6, 6).improvement = 'farm'; tile(s, 5, 6).improvement = 'farm';
    expect(housing(s, c).total).toBe(6);
    c.buildings.push('granary', 'aqueduct'); expect(housing(s, c).total).toBe(10);
    tile(s, 6, 5).river = false; expect(housing(s, c).total).toBe(10 - 3 + 1 + 2);
    c.buildings = []; tile(s, 4, 5).terrain = 'grassland'; tile(s, 6, 6).improvement = undefined; tile(s, 5, 6).improvement = undefined;
    c.size = 2; c.food = 100; startTurn(s, 0);
    expect(c.size).toBe(2); // at the cap
    c.size = 1; c.food = 0; startTurn(s, 0);
    expect(c.food).toBe(Math.floor((cityYields(s, c).total.food - 2) / 2)); // within 1 of the cap: halved
  });
  it('needs contentment above size 2, shares luxuries with four cities, and falls into unrest', () => {
    const s = world(['humans', 'elves'], 60, 20);
    const cs = [0, 1, 2, 3, 4].map((k) => city(s, 0, 5 + k * 6, 5, 6));
    expect(contentment(s, 0).get(cs[0].id)).toMatchObject({ need: 2, supply: 0, balance: -2 });
    expect(cityYields(s, cs[0]).percent).toBe(-30);
    const t = tile(s, 6, 5); t.resource = 'silk'; t.improvement = 'plantation';
    const cm = contentment(s, 0);
    expect(cs.map((c) => cm.get(c.id)!.balance)).toEqual([-1, -1, -1, -1, -2]);
    cs[0].buildings.push('tavern');
    expect(cs.map((c) => contentment(s, 0).get(c.id)!.balance)).toEqual([-1, -1, -1, -1, -1]); // the luxury moves to the neediest
    cs[0].buildings.push('monument'); cs[0].size = 4;
    expect(contentment(s, 0).get(cs[0].id)!.balance).toBe(0);
    expect(cityYields(s, cs[0]).percent).toBe(0);
    const u = cs[4]; u.size = 11; u.queue.push({ kind: 'unit', id: 'warrior' }); u.food = 0;
    expect(cityYields(s, u).unrest).toBe(true);
    startTurn(s, 0);
    expect(u.progress['unit:warrior']).toBeUndefined(); expect(u.size).toBe(11);
    expect(s.log.some((l) => /unrest/.test(l.text))).toBe(true);
  });
});

describe('culture and borders', () => {
  it('starts with 6 tiles, claims the best tile, and sells tiles', () => {
    const s = world(); const c = city(s, 0, 5, 5);
    expect(s.tiles.filter((t) => t.city === c.id).length).toBe(7); // the centre and its six neighbours
    expect(cultureNeeded(c)).toBe(10);
    tile(s, 7, 5).resource = 'grain';
    c.culture = 8; startTurn(s, 0);
    expect(tile(s, 7, 5).city).toBe(c.id); expect(c.claimed).toBe(1); expect(c.culture).toBe(0); expect(cultureNeeded(c)).toBe(16);
    expect(tilePrice(s, c, idx(s, 5, 8))).toBe(60);
    expect(canDo(s, { type: 'buyTile', city: c.id, x: 5, y: 8 })).toMatch(/touch/);
    s.players[0].gold = 49;
    expect(canDo(s, { type: 'buyTile', city: c.id, x: 5, y: 7 })).toMatch(/50 gold/);
    s.players[0].gold = 60;
    applyAction(s, { type: 'buyTile', city: c.id, x: 5, y: 7 });
    expect(tile(s, 5, 7).city).toBe(c.id); expect(s.players[0].gold).toBe(10);
    expect(canDo(s, { type: 'buyTile', city: c.id, x: 5, y: 7 })).toMatch(/owned/);
  });
  it('founds cities 4 apart on open land and removes the settler', () => {
    const s = world(); city(s, 0, 5, 5); const st = unit(s, 0, 'settler', 8, 5);
    expect(canDo(s, { type: 'found', unit: st.id })).toMatch(/Too close/);
    st.x = 9; tile(s, 9, 5).terrain = 'mountain';
    expect(canDo(s, { type: 'found', unit: st.id })).toMatch(/open land/);
    tile(s, 9, 5).terrain = 'plains'; tile(s, 9, 5).feature = 'forest';
    applyAction(s, { type: 'found', unit: st.id });
    const c = s.cities[1];
    expect([c.x, c.y, c.size, c.capital, c.name]).toEqual([9, 5, 1, false, 'Westmarch']);
    expect(tile(s, 9, 5).feature).toBeUndefined(); expect(s.units.length).toBe(0);
  });
});

describe('the build queue', () => {
  it('builds in order, carries overflow, and keeps progress when removed', () => {
    const s = world(); const c = city(s, 0, 5, 5); // capital: 3 production with size 0
    c.size = 0;
    applyAction(s, { type: 'queue', city: c.id, item: { kind: 'unit', id: 'warrior' } });
    applyAction(s, { type: 'queue', city: c.id, item: { kind: 'unit', id: 'scout' } });
    c.progress['unit:warrior'] = 39; startTurn(s, 0);
    expect(s.units.map((u) => u.type)).toEqual(['warrior']); expect(c.queue.length).toBe(1); expect(c.progress['unit:scout']).toBe(2);
    applyAction(s, { type: 'unqueue', city: c.id, index: 0 });
    applyAction(s, { type: 'queue', city: c.id, item: { kind: 'unit', id: 'builder' } });
    applyAction(s, { type: 'queue', city: c.id, item: { kind: 'unit', id: 'scout' }, front: true });
    expect(c.queue.map((q) => q.id)).toEqual(['scout', 'builder']); expect(c.progress['unit:scout']).toBe(2);
    applyAction(s, { type: 'reorder', city: c.id, from: 1, to: 0 });
    expect(c.queue.map((q) => q.id)).toEqual(['builder', 'scout']);
    for (let k = 0; k < 3; k++) applyAction(s, { type: 'queue', city: c.id, item: { kind: 'unit', id: 'warrior' } });
    expect(canDo(s, { type: 'queue', city: c.id, item: { kind: 'unit', id: 'warrior' } })).toMatch(/full/);
  });
  it('explains why things cannot be built', () => {
    const s = world(['elves', 'humans']); const c = city(s, 0, 5, 5);
    const why = (item: any) => canDo(s, { type: 'queue', city: c.id, item });
    expect(why({ kind: 'unit', id: 'archer' })).toMatch(/Archery/);
    expect(why({ kind: 'unit', id: 'drakerider' })).toMatch(/Drakkull/);
    tech(s, 0, 'ironworking', 'shipbuilding', 'scholarship', 'irrigation', 'runes', 'academies');
    expect(why({ kind: 'unit', id: 'swordsman' })).toMatch(/5 iron \(have 0\)/);
    expect(why({ kind: 'unit', id: 'galley' })).toMatch(/Harbour/);
    expect(why({ kind: 'building', id: 'library' })).toMatch(/Academy/);
    expect(why({ kind: 'building', id: 'watermill' })).toMatch(/river/);
    expect(why({ kind: 'building', id: 'granary' })).toBeNull();
    c.buildings.push('granary'); expect(why({ kind: 'building', id: 'granary' })).toMatch(/Already/);
    c.quarters.push({ type: 'academy', x: 6, y: 5, pillaged: false });
    expect(why({ kind: 'building', id: 'college' })).toMatch(/Library/);
    expect(why({ kind: 'repair', id: 'academy' })).toMatch(/Nothing/);
  });
  it('waits for population, resources and mana, then pays them', () => {
    const s = world(['elves', 'humans']); const c = city(s, 0, 5, 5, 1);
    c.queue.push({ kind: 'unit', id: 'settler' }); c.progress['unit:settler'] = 70;
    startTurn(s, 0); expect(c.queue.length).toBe(1);
    c.size = 3; c.food = 0; startTurn(s, 0);
    expect(c.size).toBe(2); expect(s.units[0].type).toBe('settler');
    tech(s, 0, 'enchanting'); c.queue.push({ kind: 'unit', id: 'mage' }); c.progress['unit:mage'] = 60;
    startTurn(s, 0); expect(c.queue.length).toBe(1);
    s.players[0].mana = 40; startTurn(s, 0);
    expect(s.units.some((u) => u.type === 'mage')).toBe(true); expect(s.players[0].mana).toBe(8); // 30 to train, 2 upkeep
  });
  it('rushes for 3 gold a point, 4 for quarters, never settlers', () => {
    const s = world(); const c = city(s, 0, 5, 5, 3); tech(s, 0, 'runes');
    c.queue.push({ kind: 'unit', id: 'warrior' }); c.progress['unit:warrior'] = 30;
    expect(rushCost(s, c)).toBe(30);
    expect(canDo(s, { type: 'rush', city: c.id, mana: true })).toMatch(/Dark Elves/);
    applyAction(s, { type: 'rush', city: c.id });
    expect(s.players[0].gold).toBe(20); expect(s.units.length).toBe(1);
    c.queue.push({ kind: 'quarter', id: 'academy', x: 6, y: 5 }); expect(rushCost(s, c)).toBe(240);
    c.queue = [{ kind: 'unit', id: 'settler' }]; expect(canDo(s, { type: 'rush', city: c.id })).toMatch(/Settlers/);
  });
});

describe('quarters', () => {
  it('limits quarters by population and scores adjacency', () => {
    const s = world(['elves', 'humans']); const c = city(s, 0, 5, 5, 3); const h = city(s, 1, 15, 5, 3);
    expect(quarterLimit(s, c)).toBe(1); c.size = 4; expect(quarterLimit(s, c)).toBe(2); c.size = 3;
    expect(quarterLimit(s, h)).toBe(2); h.size = 5; expect(quarterLimit(s, h)).toBe(3);
    tile(s, 7, 4).terrain = 'mountain'; tile(s, 7, 5).terrain = 'mountain'; tile(s, 7, 6).feature = 'forest'; tile(s, 6, 6).feature = 'forest'; tile(s, 5, 6).feature = 'forest';
    expect(adjacency(s, c, 'academy', idx(s, 6, 5))).toBe(3); // 2 mountains + 2 forests * 0.5
    expect(adjacency(s, c, 'plaza', idx(s, 6, 5))).toBe(1);
    expect(adjacency(s, c, 'forge', idx(s, 4, 4))).toBe(0);
    tile(s, 4, 6).river = true; tile(s, 3, 5).river = true;
    expect(adjacency(s, c, 'market', idx(s, 4, 5))).toBe(2);
  });
  it('is placed through the queue, always yields, and can be pillaged and repaired', () => {
    const s = world(); const c = city(s, 0, 5, 5, 3); tech(s, 0, 'runes', 'rites', 'scholarship'); c.size = 0;
    tile(s, 7, 5).terrain = 'mountain'; tile(s, 6, 5).feature = 'forest';
    c.size = 1;
    expect(quarterSpots(s, c, 'academy').length).toBe(6);
    expect(canDo(s, { type: 'queue', city: c.id, item: { kind: 'quarter', id: 'academy', x: 9, y: 5 } })).toMatch(/owned/);
    applyAction(s, { type: 'queue', city: c.id, item: { kind: 'quarter', id: 'academy', x: 6, y: 5 } });
    expect(canDo(s, { type: 'queue', city: c.id, item: { kind: 'quarter', id: 'sanctum', x: 4, y: 5 } })).toMatch(/population 3/);
    c.progress['quarter:academy'] = 60; startTurn(s, 0);
    expect(tile(s, 6, 5).quarter).toBe('academy'); expect(tile(s, 6, 5).feature).toBeUndefined();
    expect(cityYields(s, c).total.lore).toBe(3 + 2 + 1);
    c.buildings.push('library'); expect(cityYields(s, c).total.lore).toBe(8);
    c.size = 9; expect(cityYields(s, c).worked).not.toContain(idx(s, 6, 5));
    const e = unit(s, 1, 'warrior', 6, 5); e.hp = 50; s.current = 1;
    applyAction(s, { type: 'pillage', unit: e.id });
    expect(e.hp).toBe(75); expect(e.moves).toBe(0); expect(c.quarters[0].pillaged).toBe(true);
    c.size = 0; expect(cityYields(s, c).total.lore).toBe(3);
    s.current = 0; e.x = 15;
    expect(canDo(s, { type: 'queue', city: c.id, item: { kind: 'building', id: 'college' } })).toBeTruthy();
    applyAction(s, { type: 'queue', city: c.id, item: { kind: 'repair', id: 'academy' } });
    c.progress['repair:academy'] = 15; startTurn(s, 0);
    expect(c.quarters[0].pillaged).toBe(false); expect(cityYields(s, c).total.lore).toBe(8);
  });
});

describe('builders', () => {
  it('spends three charges on improvements that fit the tile', () => {
    const s = world(); const c = city(s, 0, 5, 5); const b = unit(s, 0, 'builder', 6, 5);
    expect(jobsHere(s, b)).toEqual([]);
    tech(s, 0, 'farming', 'mining', 'woodcraft', 'engineering', 'trade');
    expect(jobsHere(s, b)).toEqual(['farm', 'road']);
    applyAction(s, { type: 'work', unit: b.id, job: 'farm' });
    expect(tile(s, 6, 5).improvement).toBe('farm'); expect(b.charges).toBe(2); expect(b.moves).toBe(0);
    b.x = 6; b.y = 6; b.moves = 2; tile(s, 6, 6).feature = 'forest';
    expect(jobsHere(s, b)).toEqual(['lumbercamp', 'road', 'clear']);
    c.queue.push({ kind: 'unit', id: 'warrior' });
    applyAction(s, { type: 'work', unit: b.id, job: 'clear' });
    expect(tile(s, 6, 6).feature).toBeUndefined(); expect(c.progress['unit:warrior']).toBe(20);
    b.x = 4; b.y = 5; b.moves = 2; tile(s, 4, 5).resource = 'silk';
    expect(canDo(s, { type: 'work', unit: b.id, job: 'farm' })).toMatch(/plantation/);
    applyAction(s, { type: 'work', unit: b.id, job: 'plantation' });
    expect(s.units.includes(b)).toBe(false);
    const b2 = unit(s, 0, 'builder', 12, 12);
    expect(canDo(s, { type: 'work', unit: b2.id, job: 'farm' })).toMatch(/borders/);
    b2.x = 5; b2.y = 4; tile(s, 5, 4).hills = true;
    expect(jobsHere(s, b2)).toEqual(['mine', 'road']);
    tile(s, 5, 4).resource = 'iron'; // hidden until Bronze: still just hills
    expect(jobsHere(s, b2)).toEqual(['mine', 'road']);
  });
});

describe('research, upkeep, stockpiles and Fame', () => {
  it('fills in the path to a distant tech and carries lore over', () => {
    const s = world(); city(s, 0, 5, 5).size = 0; const p = s.players[0];
    expect(techPath(s, 0, 'steel')).toEqual(['mining', 'bronze', 'ironworking', 'herding', 'riding', 'steel']);
    applyAction(s, { type: 'research', tech: 'bronze' });
    expect([p.research, p.path]).toEqual(['mining', ['bronze']]);
    p.lore = 24; startTurn(s, 0);
    expect(p.techs).toEqual(['mining']); expect(p.lore).toBe(2); expect(p.research).toBe('bronze');
  });
  it('charges upkeep and disbands the costliest far unit when gold runs out', () => {
    const s = world(); const c = city(s, 0, 5, 5); c.size = 0; tech(s, 0, 'ironworking');
    unit(s, 0, 'warrior', 5, 5); const far = unit(s, 0, 'swordsman', 15, 15); const near = unit(s, 0, 'swordsman', 6, 6);
    expect(upkeep(s, 0)).toEqual({ gold: 5, mana: 0 });
    expect(income(s, 0).gold).toBe(-2);
    s.players[0].gold = 1; startTurn(s, 0);
    expect(s.players[0].gold).toBe(0); expect(s.units.includes(far)).toBe(false); expect(s.units.includes(near)).toBe(true);
  });
  it('stockpiles strategic resources from improved sources up to 20', () => {
    const s = world(); const c = city(s, 0, 5, 5); c.size = 0; tech(s, 0, 'bronze');
    const t = tile(s, 6, 5); t.resource = 'iron'; t.hills = true;
    expect(stockIncome(s, 0).iron).toBe(0);
    t.improvement = 'mine'; expect(stockIncome(s, 0).iron).toBe(1);
    s.players[0].stock.iron = 20; startTurn(s, 0); expect(s.players[0].stock.iron).toBe(20);
  });
  it('scores Fame and gives age awards to sole leaders', () => {
    const s = world(); const c = city(s, 0, 5, 5, 4); const d = city(s, 1, 15, 5, 2);
    c.buildings.push('granary'); c.quarters.push({ type: 'plaza', x: 6, y: 5, pillaged: false }); tech(s, 0, 'farming', 'mining');
    const taken = city(s, 0, 15, 15, 1); taken.founder = 1;
    expect(fameBreakdown(s, 0)).toEqual({ population: 10, techs: 10, quarters: 4, buildings: 2, conquest: 30, awards: 0, wonders: 0, allies: 0, policies: 0, shadow: 0 });
    expect(fame(s, 1)).toBe(4);
    s.turn = 24; s.current = 1; endTurn(s);
    expect(s.turn).toBe(25);
    expect(s.players[0].bonusFame).toBe(AGE_AWARD * 3); // population, lore, culture; army and gold tied
    expect(d.owner).toBe(1);
  });
  it('ends at the last turn with the most Fame, skipping fallen players', () => {
    const s = world(['humans', 'elves', 'dwarves']); city(s, 0, 5, 5, 3); city(s, 2, 15, 5, 1); s.players[1].alive = false;
    s.turn = 120; endTurn(s); expect(s.current).toBe(2); expect(s.over).toBe(false);
    endTurn(s); expect(s.over).toBe(true); expect(s.winner).toBe(0);
    expect(canDo(s, { type: 'endTurn' })).toMatch(/over/);
  });
  it('survives a save and load in the middle of a match', () => {
    const s = world(); const c = city(s, 0, 5, 5, 2); city(s, 1, 15, 5, 2); unit(s, 0, 'warrior', 6, 6);
    applyAction(s, { type: 'queue', city: c.id, item: { kind: 'unit', id: 'warrior' } });
    const copy = JSON.parse(snap(s));
    for (const g of [s, copy]) { applyAction(g, { type: 'endTurn' }); applyAction(g, { type: 'endTurn' }); applyAction(g, { type: 'move', unit: g.units[0].id, x: 7, y: 7 }); }
    expect(snap(copy)).toBe(snap(s));
  });
});
