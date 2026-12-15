// Deeper systems, phase 1: the land matters, resources are consumed, rule has a price, loyalty.
import { describe, expect, it } from 'vitest';
import {
  addLoyalty, adjacency, applyAction, breakAway, canDo, cityRestless, cityStrength, cityYields, contentment, distanceLoss, garrisonAdjacency, hardestPresser,
  idx, illSupplied, improvementBonus, inTurmoil, isDeepWood, isRange, itemCost, loyaltyLines, loyaltyRound, neighbors, NEUTRAL, policiesLeft, previewAttack,
  quarterPreview, refreshSupply, startTurn, gainXp, stockDraw, stockIncome, tileYield, tileYieldAt, unitHealing, bringsTurmoil, captureCity, standing,
  createGame, POLICY_PAIRS, type City, type QuarterType, type RaceId, type State,
} from '../src/engine';
import { aiNextAction, resetAiMemo } from '../src/ai/ai';
import { city, snap, tech, tile, unit, world } from './helpers';

const peaceful = (): State => { const s = world(); s.wars = []; return s; };
/** A world wide enough that the wrap of the map does not shorten the distances tested. */
const wide = (): State => { const s = world(['humans', 'elves'], 40, 20); s.wars = []; return s; };
const at = (s: State, i: number) => ({ x: i % s.w, y: Math.floor(i / s.w) });
/** Puts a finished quarter on tile i of city c. */
function quarter(s: State, c: City, type: QuarterType, i: number): void {
  const { x, y } = at(s, i);
  s.tiles[i].city = c.id; s.tiles[i].quarter = type;
  c.quarters.push({ type, x, y, pillaged: false });
}
/** Two neighbours of tile `of` that do not touch tile `not`. */
function awayFrom(s: State, of: number, not: number): number[] {
  const near = new Set([not, ...neighbors(s, not)]);
  return neighbors(s, of).filter((n) => !near.has(n)).slice(0, 2);
}
const line = (lines: [string, number][], label: string) => lines.find((l) => l[0] === label)?.[1];

describe('the land matters', () => {
  it('counts a mountain touching two others as a range, and a forest touching two others as deep wood', () => {
    const s = world(); const c = city(s, 0, 5, 5);
    const q = idx(s, 7, 5), m = neighbors(s, q)[0];
    s.tiles[m].terrain = 'mountain';
    expect(isRange(s, m)).toBe(false);
    expect(adjacency(s, c, 'academy', q)).toBe(1);
    expect(adjacency(s, c, 'forge', q)).toBe(0);
    for (const n of awayFrom(s, m, q)) s.tiles[n].terrain = 'mountain';
    expect(isRange(s, m)).toBe(true);
    // a range mountain is worth half as much again to an Academy, and a half to a Forge: two of them make a whole
    expect(adjacency(s, c, 'academy', q)).toBe(1);
    expect(adjacency(s, c, 'forge', q)).toBe(0);
    const m2 = neighbors(s, q)[1];
    s.tiles[m2].terrain = 'mountain';
    expect(isRange(s, m2)).toBe(true);
    expect(adjacency(s, c, 'academy', q)).toBe(3);
    expect(adjacency(s, c, 'forge', q)).toBe(1);
    s.tiles[m2].terrain = 'grassland'; s.tiles[m].terrain = 'grassland';
    const f = neighbors(s, q)[3];
    s.tiles[f].feature = 'forest';
    expect(isDeepWood(s, f)).toBe(false);
    expect(adjacency(s, c, 'sanctum', q)).toBe(0);
    for (const n of awayFrom(s, f, q)) s.tiles[n].feature = 'forest';
    expect(isDeepWood(s, f)).toBe(true);
    expect(adjacency(s, c, 'sanctum', q)).toBe(1);
    expect(adjacency(s, c, 'academy', q)).toBe(1);
  });
  it('gives a Plaza beside the city centre +1 culture for each wonder standing there', () => {
    const s = world(); const c = city(s, 0, 5, 5);
    const q = neighbors(s, idx(s, 5, 5))[0];
    expect(adjacency(s, c, 'plaza', q)).toBe(1);
    c.wonders = ['gardens', 'records'];
    expect(adjacency(s, c, 'plaza', q)).toBe(3);
    expect(quarterPreview(s, c, 'plaza', q)).toEqual({ key: 'culture', n: 4 });
  });
  it('gives a Garrison quarter +2 city strength for each hills or mountain tile beside it', () => {
    const s = world(); const c = city(s, 0, 5, 5);
    const q = idx(s, 7, 5), near = neighbors(s, q);
    const before = cityStrength(s, c).reduce((n, l) => n + l[1], 0);
    s.tiles[near[0]].hills = true; s.tiles[near[1]].terrain = 'mountain';
    expect(garrisonAdjacency(s, q)).toBe(4);
    expect(quarterPreview(s, c, 'garrison', q)).toEqual({ key: 'strength', n: 4 });
    quarter(s, c, 'garrison', q);
    expect(line(cityStrength(s, c), 'Garrison quarter on high ground')).toBe(4);
    expect(cityStrength(s, c).reduce((n, l) => n + l[1], 0)).toBe(before + 4);
    c.quarters[0].pillaged = true;
    expect(line(cityStrength(s, c), 'Garrison quarter on high ground')).toBeUndefined();
  });
  it('makes improvements work together', () => {
    const s = world(); const c = city(s, 0, 5, 5);
    for (const i of [idx(s, 7, 5), idx(s, 8, 5), idx(s, 9, 5), idx(s, 7, 8), idx(s, 8, 8), idx(s, 9, 8), idx(s, 10, 8), idx(s, 7, 11), idx(s, 8, 11)]) s.tiles[i].city = c.id;
    // three farms in a row: only the middle one has two farm neighbours
    for (const x of [7, 8, 9]) tile(s, x, 5).improvement = 'farm';
    expect(improvementBonus(s, 0, idx(s, 8, 5))).toBeNull();
    tech(s, 0, 'irrigation');
    expect(improvementBonus(s, 0, idx(s, 8, 5))).toEqual(['food', 1, 'Farms side by side']);
    expect(improvementBonus(s, 0, idx(s, 7, 5))).toBeNull();
    expect(tileYieldAt(s, 0, idx(s, 8, 5)).food).toBe(tileYield(s, 0, tile(s, 8, 5)).food + 1);
    tile(s, 9, 5).pillaged = true;
    expect(improvementBonus(s, 0, idx(s, 8, 5))).toBeNull();
    // a mine beside a Forge, a pasture beside a Garrison
    tile(s, 7, 8).hills = true; tile(s, 7, 8).improvement = 'mine';
    expect(improvementBonus(s, 0, idx(s, 7, 8))).toBeNull();
    quarter(s, c, 'forge', idx(s, 8, 8));
    expect(improvementBonus(s, 0, idx(s, 7, 8))).toEqual(['production', 1, 'Beside a Forge']);
    tile(s, 10, 8).improvement = 'pasture';
    quarter(s, c, 'garrison', idx(s, 9, 8));
    expect(improvementBonus(s, 0, idx(s, 10, 8))).toEqual(['production', 1, 'Beside a Garrison']);
    // a lumber camp on or beside a river, once Engineering is known
    tile(s, 7, 11).feature = 'forest'; tile(s, 7, 11).improvement = 'lumbercamp'; tile(s, 8, 11).river = true;
    expect(improvementBonus(s, 0, idx(s, 7, 11))).toBeNull();
    tech(s, 0, 'engineering');
    expect(improvementBonus(s, 0, idx(s, 7, 11))).toEqual(['production', 1, 'Timber by river']);
  });
  it('counts the bonus in what a city earns from the tiles it works', () => {
    const s = world(); const c = city(s, 0, 5, 5, 3);
    tech(s, 0, 'irrigation');
    const near = neighbors(s, idx(s, 5, 5));
    // a ring of farms: each touches two others
    for (const i of near) s.tiles[i].improvement = 'farm';
    const farms = cityYields(s, c).lines.food.find((l) => l[0] === 'Worked tiles')![1];
    expect(farms).toBe(3 * (2 + 1 + 1));
  });
});

describe('resources are consumed', () => {
  it('counts one draw for every unit that needed a resource, and none where a race waives the need', () => {
    const s = peaceful(); city(s, 0, 5, 5); city(s, 1, 18, 15);
    unit(s, 1, 'swordsman', 18, 14); unit(s, 1, 'knight', 17, 15); unit(s, 1, 'horseman', 17, 14); unit(s, 1, 'champion', 19, 15); unit(s, 1, 'warrior', 18, 15);
    expect(stockDraw(s, 1)).toEqual({ horses: 2, iron: 2, starmetal: 1, crystal: 0 });
    // Humans: the Man-at-arms needs no iron, so it draws none
    unit(s, 0, 'swordsman', 5, 4);
    expect(stockDraw(s, 0)).toEqual({ horses: 0, iron: 0, starmetal: 0, crystal: 0 });
  });
  it('takes 1 from the stock every 5 turns for each unit', () => {
    const s = peaceful(); city(s, 0, 5, 5); city(s, 1, 18, 15);
    unit(s, 1, 'swordsman', 18, 14); unit(s, 1, 'swordsman', 17, 15);
    s.players[1].stock.iron = 3;
    const seen: number[] = [];
    for (let k = 0; k < 5; k++) { startTurn(s, 1); seen.push(s.players[1].stock.iron); }
    // two units: 2 fifths a turn
    expect(seen).toEqual([3, 3, 2, 2, 1]);
    expect(s.players[1].short).toEqual([]);
  });
  it('leaves units ill-supplied when the stock is empty and income does not cover the draw: weaker, and they do not heal', () => {
    const s = world(); city(s, 0, 5, 5); const c = city(s, 1, 18, 15);
    const u = unit(s, 1, 'swordsman', 10, 10), foe = unit(s, 0, 'warrior', 11, 10);
    u.hp = 50;
    const full = previewAttack(s, u, foe);
    expect(unitHealing(s, u).amount).toBeGreaterThan(0);
    startTurn(s, 1);
    expect(s.players[1].short).toEqual(['iron']);
    expect(illSupplied(s, u)).toBe(true);
    expect(s.log.some((l) => l.player === 1 && l.alert && /No iron left/.test(l.text))).toBe(true);
    const hp = u.hp;
    const weak = previewAttack(s, u, foe);
    expect(line(weak.attLines, 'Ill-supplied')).toBe(-9);
    expect(weak.attStr).toBe(full.attStr - 9 + (weak.attLines.find((l) => l[0] === 'Wounded')![1] - full.attLines.find((l) => l[0] === 'Wounded')![1]));
    expect(line(previewAttack(s, foe, u).defLines, 'Ill-supplied')).toBe(-9);
    expect(unitHealing(s, u).amount).toBe(0);
    startTurn(s, 1);
    expect(u.hp).toBe(hp);
    expect(s.units).toContain(u);
    // an iron mine covers one unit's draw: supplied again, and healing
    tech(s, 1, 'bronze');
    const t = tile(s, 19, 15); t.resource = 'iron'; t.hills = true; t.improvement = 'mine'; t.city = c.id;
    expect(stockIncome(s, 1).iron).toBe(1);
    startTurn(s, 1);
    expect(s.players[1].short).toEqual([]);
    expect(illSupplied(s, u)).toBe(false);
    startTurn(s, 1);
    expect(u.hp).toBeGreaterThan(hp);
  });
  it('has a Foundry draw iron, and give half without it', () => {
    const s = peaceful(); const c = city(s, 0, 5, 5); city(s, 1, 18, 15);
    quarter(s, c, 'forge', idx(s, 7, 5));
    c.buildings.push('workshop', 'foundry');
    expect(stockDraw(s, 0).iron).toBe(1);
    s.players[0].stock.iron = 1;
    refreshSupply(s, 0);
    expect(line(cityYields(s, c).lines.production, 'Foundry')).toBe(4);
    s.players[0].stock.iron = 0;
    refreshSupply(s, 0);
    expect(s.players[0].short).toEqual(['iron']);
    expect(line(cityYields(s, c).lines.production, 'Foundry')).toBe(2);
  });
  it('stocks crystal from a well, and supplies a realm again as soon as a trade fills the stock', () => {
    const s = peaceful(); const a = city(s, 0, 5, 5); city(s, 1, 18, 15);
    for (const c of s.cities) for (const p of s.players) p.explored[idx(s, c.x, c.y)] = 1;
    tech(s, 0, 'rites', 'trade');
    const t = tile(s, 6, 5); t.resource = 'crystal'; t.improvement = 'well'; t.city = a.id;
    expect(stockIncome(s, 0).crystal).toBe(1);
    startTurn(s, 0);
    expect(s.players[0].stock.crystal).toBe(1);
    // player 1 (elves) has swordsmen and no iron; player 0 sells it some
    unit(s, 1, 'swordsman', 18, 14);
    startTurn(s, 1);
    expect(s.players[1].short).toEqual(['iron']);
    s.players[0].stock.iron = 10; s.players[1].gold = 500;
    applyAction(s, { type: 'trade', player: 1, give: { kind: 'iron', n: 5 }, get: { kind: 'gold', n: 20 } });
    applyAction(s, { type: 'endTurn' });
    applyAction(s, { type: 'deal', player: 0, accept: true });
    expect(s.players[1].stock.iron).toBe(5);
    expect(s.players[1].short).toEqual([]);
    // computer players deal in crystal now that the higher spells draw on it
    s.players[1].ai = true; s.players[0].stock.crystal = 10; s.current = 0; s.turn += 3;
    expect(canDo(s, { type: 'trade', player: 1, give: { kind: 'crystal', n: 5 }, get: { kind: 'gold', n: 1 } })).toBeNull();
    expect(canDo(s, { type: 'trade', player: 1, give: { kind: 'crystal', n: 5 }, get: { kind: 'gold', n: 300 } })).toMatch(/decline/);
  });
});

describe('rule has a price', () => {
  const realm = () => { const s = peaceful(); const c = city(s, 0, 5, 5); city(s, 1, 18, 15); s.turn = 30; return { s, c }; };
  it('Warhost costs a lore in every city, Magocracy a production', () => {
    const { s, c } = realm();
    const before = cityYields(s, c).total;
    s.players[0].government = 'warhost';
    expect(cityYields(s, c).total.lore).toBe(before.lore - 1);
    expect(cityYields(s, c).total.production).toBe(before.production + 1);
    s.players[0].government = 'magocracy';
    expect(cityYields(s, c).total.production).toBe(before.production - 1);
    expect(cityYields(s, c).total.lore).toBe(before.lore + 1);
  });
  it('Republic pays 10% more for soldiers, and is discontent in a war it declared', () => {
    const { s, c } = realm();
    const cost = itemCost(s, c, { kind: 'unit', id: 'warrior' });
    s.players[0].government = 'republic';
    expect(itemCost(s, c, { kind: 'unit', id: 'warrior' })).toBe(Math.round(cost * 1.1));
    expect(itemCost(s, c, { kind: 'unit', id: 'settler' })).toBe(itemCost(s, s.cities[1], { kind: 'unit', id: 'settler' }));
    expect(contentment(s, 0).get(c.id)!.balance).toBe(0);
    // a war declared on the republic costs it nothing; one it declares does
    s.wars = [{ a: 1, b: 0, since: 20 }];
    expect(contentment(s, 0).get(c.id)!.balance).toBe(0);
    s.wars = [{ a: 0, b: 1, since: 20 }];
    expect(contentment(s, 0).get(c.id)!.balance).toBe(-1);
    expect(line(contentment(s, 0).get(c.id)!.lines, 'Republic: a war you declared')).toBe(-1);
  });
  it('Monarchy costs a loyalty a turn in every city more than 8 tiles from the capital', () => {
    const s = peaceful(); city(s, 0, 2, 5); const far = city(s, 0, 11, 5), near = city(s, 0, 8, 5);
    expect(line(loyaltyLines(s, far).lines, 'Monarchy: far from the throne')).toBeUndefined();
    s.players[0].government = 'monarchy';
    expect(line(loyaltyLines(s, far).lines, 'Monarchy: far from the throne')).toBe(-1);
    expect(line(loyaltyLines(s, near).lines, 'Monarchy: far from the throne')).toBeUndefined();
  });
  it('brings three turns of turmoil when a government is changed: no culture or lore, less contentment and loyalty', () => {
    const { s, c } = realm();
    expect(bringsTurmoil(s, 0, 'republic')).toBe(false);
    applyAction(s, { type: 'govern', government: 'republic' });
    expect(inTurmoil(s, 0)).toBe(false);
    s.turn = 60;
    expect(bringsTurmoil(s, 0, 'warhost')).toBe(true);
    applyAction(s, { type: 'govern', government: 'warhost' });
    expect(s.players[0].turmoilUntil).toBe(63);
    expect(inTurmoil(s, 0)).toBe(true);
    const y = cityYields(s, c);
    expect(y.turmoil).toBe(true);
    expect(y.total.lore).toBe(0); expect(y.total.culture).toBe(0);
    expect(y.lines.lore.reduce((n, l) => n + l[1], 0)).toBe(0);
    expect(line(contentment(s, 0).get(c.id)!.lines, 'Turmoil')).toBe(-2);
    expect(line(loyaltyLines(s, c).lines, 'Turmoil')).toBe(-2);
    // the three turns that follow are in turmoil; the fourth is not
    s.turn = 63; expect(inTurmoil(s, 0)).toBe(true);
    s.turn = 64; expect(inTurmoil(s, 0)).toBe(false);
    expect(cityYields(s, c).total.culture).toBeGreaterThan(0);
  });
  it('closes the policy opposed to the one adopted', () => {
    const { s } = realm();
    s.players[0].culture = 500;
    applyAction(s, { type: 'adopt', policy: 'commerce' });
    const before = snap(s);
    expect(canDo(s, { type: 'adopt', policy: 'learning' })).toMatch(/Closed: your realm chose Commerce/);
    expect(() => applyAction(s, { type: 'adopt', policy: 'learning' })).toThrow();
    expect(snap(s)).toBe(before);
    expect(policiesLeft(s, 0).map((x) => x.id)).toEqual(['tradition', 'frontier', 'discipline', 'masons', 'patronage', 'caravans']);
  });
});

describe('loyalty', () => {
  it('starts at 100, and at 40 in a city taken by force', () => {
    const s = world(); city(s, 0, 5, 5); const c = city(s, 1, 18, 15); city(s, 1, 10, 15);
    expect(c.loyalty).toBe(100);
    const u = unit(s, 0, 'warrior', 17, 15);
    captureCity(s, c, u);
    expect(c.owner).toBe(0);
    expect(c.loyalty).toBe(40);
  });
  it('moves each turn by contentment, a garrison, the capital, a Plaza, distance and turmoil', () => {
    const s = wide(); const cap = city(s, 0, 2, 5); const far = city(s, 0, 16, 5); city(s, 1, 12, 16);
    expect(loyaltyLines(s, cap).lines).toEqual([['Capital', 1]]);
    // 14 tiles out: 6 beyond the 8 that cost nothing, so 2
    expect(distanceLoss(8)).toBe(0); expect(distanceLoss(9)).toBe(1); expect(distanceLoss(13)).toBe(1); expect(distanceLoss(14)).toBe(2);
    expect(loyaltyLines(s, far).lines).toEqual([['Far from the capital', -2]]);
    unit(s, 0, 'warrior', 16, 5);
    quarter(s, far, 'plaza', idx(s, 17, 5));
    expect(loyaltyLines(s, far).lines).toEqual([['Garrison', 1], ['Plaza', 1], ['Far from the capital', -2]]);
    expect(loyaltyLines(s, far).total).toBe(0);
    // contentment counts from -4 to +3
    far.size = 14;
    expect(contentment(s, 0).get(far.id)!.balance).toBe(-6);
    expect(line(loyaltyLines(s, far).lines, 'Discontent')).toBe(-4);
    far.size = 1; far.buildings.push('tavern');
    expect(line(loyaltyLines(s, far).lines, 'Contentment')).toBe(1);
    far.loyalty = 50;
    loyaltyRound(s, 0);
    expect(far.loyalty).toBe(51);
    expect(cap.loyalty).toBe(100);
  });
  it('is pressed by rival cities within 6 tiles whose culture is higher: 1, or 2 if double', () => {
    const s = peaceful(); city(s, 0, 2, 5); const c = city(s, 0, 8, 5); city(s, 1, 20, 15); const rival = city(s, 1, 13, 5);
    expect(cityYields(s, c).total.culture).toBe(1);
    expect(loyaltyLines(s, c).pressure).toEqual({});
    rival.buildings.push('monument');
    expect(cityYields(s, rival).total.culture).toBe(3);
    const l = loyaltyLines(s, c);
    expect(line(l.lines, `Culture of ${rival.name}`)).toBe(-2);
    expect(l.pressure).toEqual({ 1: 2 });
    c.buildings.push('monument');
    expect(loyaltyLines(s, c).pressure).toEqual({});
    rival.wonders = ['cloudforge'];
    expect(loyaltyLines(s, c).pressure).toEqual({ 1: 1 });
    // out of range, no pressure
    const away = city(s, 0, 2, 12);
    expect(loyaltyLines(s, away).pressure).toEqual({});
  });
  it('makes a city restless below 30: a quarter of every yield is lost', () => {
    const s = peaceful(); city(s, 0, 2, 5); const c = city(s, 0, 8, 5, 2); city(s, 1, 20, 15);
    const before = cityYields(s, c);
    c.loyalty = 29;
    const y = cityYields(s, c);
    expect(cityRestless(c)).toBe(true); expect(y.restless).toBe(true);
    expect(y.percentLines).toEqual([['Restless (loyalty 29)', -25]]);
    expect(y.total.food).toBe(Math.floor(before.total.food * 0.75));
    expect(y.total.production).toBe(Math.floor(before.total.production * 0.75));
    c.loyalty = 30;
    expect(cityYields(s, c).restless).toBe(false);
  });
  it('breaks away at 0 to the rival pressing hardest, putting its units outside', () => {
    const s = peaceful(); city(s, 0, 2, 5); const c = city(s, 0, 8, 5); city(s, 1, 20, 15); const rival = city(s, 1, 13, 5);
    rival.buildings.push('monument');
    const g = unit(s, 0, 'warrior', 8, 5), b = unit(s, 0, 'builder', 8, 5);
    c.queue.push({ kind: 'unit', id: 'warrior' });
    c.loyalty = 12;
    // -2 for the rival's culture, +1 for the garrison: a warning under 10, and away at 0
    for (let k = 0; k < 3; k++) startTurn(s, 0);
    expect(c.loyalty).toBe(9);
    expect(s.log.filter((l) => l.player === 0 && l.alert && /about to break away/.test(l.text)).length).toBe(1);
    c.loyalty = 1;
    startTurn(s, 0);
    expect(c.owner).toBe(1);
    expect(c.loyalty).toBe(50);
    expect(c.queue).toEqual([]);
    expect(c.capital).toBe(false);
    for (const u of [g, b]) {
      expect(s.units).toContain(u);
      expect(u.x === 8 && u.y === 5).toBe(false);
      expect(Math.abs(u.x - 8) + Math.abs(u.y - 5)).toBeLessThanOrEqual(2);
    }
    expect(s.log.some((l) => l.player === 0 && l.alert && /broken away and joined/.test(l.text))).toBe(true);
    expect(s.log.some((l) => l.player === 1 && /joined your realm/.test(l.text))).toBe(true);
    expect(hardestPresser(s, { 0: 2, 1: 2 })).toBe(0);
    expect(hardestPresser(s, {})).toBe(NEUTRAL);
  });
  it('becomes a city-state when no rival presses on it, and a capital never breaks away', () => {
    const s = wide(); const cap = city(s, 0, 2, 5); const c = city(s, 0, 16, 5); city(s, 1, 12, 16);
    s.players[1].explored[idx(s, 16, 5)] = 1;
    c.loyalty = 2; cap.loyalty = 0; cap.size = 14;
    startTurn(s, 0);
    expect(cap.owner).toBe(0); expect(cap.loyalty).toBe(0);
    expect(c.owner).toBe(NEUTRAL);
    expect(c.state).toBeTruthy();
    expect(c.state!.met).toEqual([0, 1]);
    expect(standing(s, c, 1)).toBe('none');
    expect(s.units.some((u) => u.owner === NEUTRAL && u.x === 16 && u.y === 5)).toBe(true);
    expect(loyaltyLines(s, c)).toEqual({ total: 0, lines: [], pressure: {} });
    // a free city takes no part in loyalty afterwards
    breakAway(s, city(s, 0, 8, 12), NEUTRAL);
    expect(s.players[0].alive).toBe(true);
  });
  it('keeps orc cities loyal by battle rather than contentment', () => {
    const s = peaceful(); s.players[0].race = 'orcs'; city(s, 0, 2, 5); const c = city(s, 0, 8, 5, 14); city(s, 1, 20, 15);
    s.turn = 10;
    expect(loyaltyLines(s, c).lines).toEqual([['Fresh from battle', 2]]);
    s.turn = 20;
    expect(loyaltyLines(s, c).lines).toEqual([['No battle in 15 turns', -1]]);
  });
  it('lets a later spell sway a city through addLoyalty, kept between 0 and 100', () => {
    const s = peaceful(); const c = city(s, 0, 5, 5);
    addLoyalty(s, c, -15); expect(c.loyalty).toBe(85);
    addLoyalty(s, c, -200); expect(c.loyalty).toBe(0);
    addLoyalty(s, c, 500); expect(c.loyalty).toBe(100);
  });
});

describe('notifications for the new rules', () => {
  const told = (s: State, pid: number, re: RegExp) => s.log.filter((l) => l.player === pid && re.test(l.text));
  it('tells of restless cities in one notice, with a place, and of their recovery', () => {
    const s = wide(); city(s, 0, 2, 5); const a = city(s, 0, 8, 5), b = city(s, 0, 8, 12); city(s, 1, 30, 15);
    a.size = 14; b.size = 14; a.loyalty = 31; b.loyalty = 32;
    loyaltyRound(s, 0);
    const n = told(s, 0, /restless/);
    expect(n.length).toBe(1);
    expect(n[0].text).toBe(`2 cities are restless and lose a quarter of their yields: ${a.name}, ${b.name}`);
    expect(n[0].alert).toBe(true); expect([n[0].x, n[0].y]).toEqual([8, 5]);
    loyaltyRound(s, 0);
    expect(told(s, 0, /restless/).length).toBe(1);
    a.size = 1; b.size = 1; a.loyalty = 29; b.loyalty = 10;
    unit(s, 0, 'warrior', 8, 5);
    loyaltyRound(s, 0);
    expect(told(s, 0, /loyal again/).map((l) => l.text)).toEqual([`${a.name} is loyal again`]);
  });
  it('tells when turmoil begins and ends, and when a policy closes its opposite', () => {
    const s = peaceful(); city(s, 0, 5, 5); city(s, 1, 18, 15); s.turn = 30;
    s.players[0].government = 'monarchy'; s.players[0].govTurn = 0; s.players[0].culture = 100;
    applyAction(s, { type: 'govern', government: 'republic' });
    expect(told(s, 0, /3 turns of turmoil/).length).toBe(1);
    applyAction(s, { type: 'adopt', policy: 'masons' });
    expect(told(s, 0, /Discipline is now closed to your realm/).length).toBe(1);
    for (let k = 0; k < 8; k++) applyAction(s, { type: 'endTurn' });
    expect(s.turn).toBe(34);
    expect(told(s, 0, /turmoil has passed/).length).toBe(1);
    expect(s.players[0].turmoilUntil).toBeUndefined();
  });
  it('warns that a stock is running out, names how many units are ill-supplied, and tells of a Foundry at half', () => {
    const s = peaceful(); city(s, 0, 5, 5); const c = city(s, 1, 18, 15);
    quarter(s, c, 'forge', idx(s, 20, 15)); c.buildings.push('workshop', 'foundry');
    for (let k = 0; k < 4; k++) unit(s, 1, 'swordsman', 14 + k, 10);
    // five draws a turn-in-five: 1 a turn. With 4 in stock it lasts 4 turns
    s.players[1].stock.iron = 6;
    startTurn(s, 1);
    expect(told(s, 1, /running out/).length).toBe(0);
    startTurn(s, 1);
    expect(told(s, 1, /Iron is running out: 4 left/).length).toBe(1);
    for (let k = 0; k < 4; k++) startTurn(s, 1);
    expect(told(s, 1, /running out/).length).toBe(1);
    const ill = told(s, 1, /ill-supplied/);
    expect(ill.length).toBe(1);
    expect(ill[0].text).toMatch(/^No iron left: 4 units are ill-supplied/); expect(ill[0].alert).toBe(true); expect(ill[0].x).toBe(14);
    expect(told(s, 1, /works at half for lack of iron/).length).toBe(1);
    startTurn(s, 1);
    expect(told(s, 1, /ill-supplied/).length).toBe(1);
    s.players[1].stock.iron = 5; refreshSupply(s, 1);
    expect(told(s, 1, /Iron is flowing again: 4 units are supplied/).length).toBe(1);
    expect(told(s, 1, /back at full work/).length).toBe(1);
  });
  it('tells a rival when a border takes land its city could have had, and counts promotions in one notice', () => {
    const s = world(); const a = city(s, 0, 5, 5); const b = city(s, 1, 9, 5);
    s.players[0].gold = 500;
    applyAction(s, { type: 'buyTile', city: a.id, x: 7, y: 5 });
    const n = told(s, 1, /taken land beside/);
    expect(n.map((l) => l.text)).toEqual([`The borders of ${a.name} have taken land beside ${b.name}`]);
    expect([n[0].x, n[0].y]).toEqual([7, 5]);
    const u = unit(s, 0, 'warrior', 3, 3), v = unit(s, 0, 'archer', 3, 4);
    gainXp(s, u, 15);
    expect(told(s, 0, /promotion/).map((l) => l.text)).toEqual(['Warrior has earned a promotion']);
    gainXp(s, v, 15); gainXp(s, u, 1);
    expect(told(s, 0, /promotion/).map((l) => l.text)).toEqual(['2 units have earned promotions']);
  });
  it('tells when a city eats its last stores, and when it fills its housing', () => {
    const s = peaceful(); const c = city(s, 0, 5, 5, 6); city(s, 1, 18, 15);
    for (const t of s.tiles) if (t.city === c.id) t.terrain = 'desert';
    tile(s, 5, 5).terrain = 'desert';
    c.food = 1;
    startTurn(s, 0);
    expect(told(s, 0, /eaten its stores/).length).toBe(1);
    startTurn(s, 0);
    expect(told(s, 0, /eaten its stores/).length).toBe(1);
    const d = city(s, 0, 12, 12, 1); d.food = 100;
    for (let k = 0; k < 6; k++) { d.food = 100; startTurn(s, 0); }
    expect(told(s, 0, /no room left to grow/).length).toBe(1);
  });
});

describe('the computer player lives with the new rules', () => {
  it('rules under a government, never holds both of an opposed pair, keeps its cities loyal and its armies supplied', () => {
    resetAiMemo();
    const s = createGame({ seed: 4242, size: 'small', players: ['humans', 'orcs', 'darkelves', 'dwarves'].map((race) => ({ race: race as RaceId, ai: true, difficulty: 'normal' as const })) });
    let turns = 0, short = 0, cityTurns = 0, restless = 0;
    while (!s.over && s.turn <= 110) {
      const me = s.current, a = aiNextAction(s);
      applyAction(s, a);
      if (a.type !== 'endTurn') continue;
      turns++; if (s.players[me].short.length) short++;
      for (const c of s.cities) if (c.owner === me) { cityTurns++; if (cityRestless(c)) restless++; }
    }
    for (const p of s.players) {
      if (!p.alive) continue;
      expect(p.government).not.toBeNull();
      for (const [a, b] of POLICY_PAIRS) expect(p.policies.includes(a) && p.policies.includes(b)).toBe(false);
      expect(p.policies.length).toBeGreaterThan(0);
    }
    // it does not train more than its stocks can feed, nor let its cities slide
    expect(short / turns).toBeLessThan(0.15);
    expect(restless / cityTurns).toBeLessThan(0.1);
    // and it places quarters where the land pays: some quarter earns an adjacency bonus
    expect(s.cities.some((c) => c.owner !== NEUTRAL && c.quarters.some((q) => adjacency(s, c, q.type, idx(s, q.x, q.y)) > 0))).toBe(true);
  });
});
