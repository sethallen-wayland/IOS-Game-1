import { describe, expect, it } from 'vitest';
import {
  applyAction, availableTechs, canSeeUnit, CIV_LIST, CIVS, cityYields, createGame, dist, fame, idx, isOpenLand, neighbors,
  previewAttack, rand, reachable, TECH_LIST, TECHS, UNITS, visibleTiles, type MapSize, type State,
} from '../src/engine';
import { addCity, addUnit, board, setTerrain, snap } from './helpers';

const endRound = (s: State) => { const t = s.turn; while (s.turn === t && !s.over) applyAction(s, { type: 'endTurn' }); };

describe('data', () => {
  it('has a consistent tech tree and civilization list', () => {
    expect(TECH_LIST.length).toBe(18);
    for (const t of TECH_LIST) if (t.requires) { expect(TECHS[t.requires].tier).toBe(t.tier - 1); expect(TECHS[t.requires].branch).toBe(t.branch); }
    expect(CIV_LIST.length).toBe(8);
    expect(CIV_LIST.filter((c) => CIVS[c].free)).toEqual(['rome', 'egypt', 'china']);
    for (const c of CIV_LIST) { expect(UNITS[CIVS[c].unique.replaces]).toBeTruthy(); expect(TECHS[CIVS[c].startTech].tier).toBe(1); }
  });
  it('gives the same random sequence for the same seed', () => {
    const a = { rng: 42 }, b = { rng: 42 };
    expect([rand(a), rand(a), rand(a)]).toEqual([rand(b), rand(b), rand(b)]);
  });
});

describe('map generation', () => {
  it('keeps its guarantees across seeds and sizes', () => {
    const sizes: [MapSize, number][] = [['small', 2], ['medium', 3], ['large', 4]];
    for (const [size, n] of sizes)
      for (let seed = 1; seed <= 30; seed++) {
        const s = createGame({ seed, size, players: Array.from({ length: n }, (_, i) => ({ civ: CIV_LIST[i], ai: i > 0, difficulty: 'normal' as const })) });
        const caps = s.cities.filter((c) => c.capitalOf !== undefined);
        expect(caps.length).toBe(n);
        for (const c of caps) {
          expect(s.tiles[idx(s, c.x, c.y)].terrain).toBe('plains');
          expect(neighbors(s, c.x, c.y).filter(([x, y]) => s.tiles[idx(s, x, y)].resource).length).toBeGreaterThanOrEqual(2);
          for (const o of caps) if (o !== c) expect(dist(c.x, c.y, o.x, o.y)).toBeGreaterThanOrEqual(6);
        }
        // every capital is reachable from the first by land
        const seen = new Set([idx(s, caps[0].x, caps[0].y)]);
        const stack = [...seen];
        while (stack.length) {
          const cur = stack.pop()!;
          for (const [x, y] of neighbors(s, cur % s.w, Math.floor(cur / s.w))) {
            const i = idx(s, x, y);
            if (!seen.has(i) && isOpenLand(s.tiles[i].terrain)) { seen.add(i); stack.push(i); }
          }
        }
        for (const c of caps) expect(seen.has(idx(s, c.x, c.y))).toBe(true);
      }
  });
  it('is identical for the same seed', () => {
    const cfg = { seed: 77, size: 'medium' as const, players: [0, 1, 2].map((i) => ({ civ: CIV_LIST[i], ai: i > 0, difficulty: 'normal' as const })) };
    expect(createGame(cfg)).toEqual(createGame(cfg));
  });
});

describe('movement and sight', () => {
  it('charges 2 for forest but lets a last point enter it', () => {
    const s = board();
    const u = addUnit(s, 0, 'warrior', 4, 4);
    setTerrain(s, 5, 4, 'forest'); setTerrain(s, 6, 4, 'forest');
    const r = reachable(s, u);
    expect(r.get(idx(s, 5, 4))).toBe(0);
    expect(r.has(idx(s, 7, 4))).toBe(false);
    expect(r.get(idx(s, 3, 4))).toBe(1);
    u.moves = 1;
    expect(reachable(s, u).get(idx(s, 5, 4))).toBe(0);
  });
  it('blocks mountains, water and enemy units; roads cost half', () => {
    const s = board();
    const u = addUnit(s, 0, 'warrior', 4, 4);
    setTerrain(s, 5, 4, 'mountain'); setTerrain(s, 4, 5, 'coast');
    addUnit(s, 1, 'warrior', 3, 4);
    for (const x of [4, 4, 4, 4]) s.tiles[idx(s, x, 3)].road = true;
    s.tiles[idx(s, 4, 2)].road = true; s.tiles[idx(s, 4, 1)].road = true; s.tiles[idx(s, 4, 0)].road = true;
    const r = reachable(s, u);
    expect(r.has(idx(s, 5, 4))).toBe(false);
    expect(r.has(idx(s, 4, 5))).toBe(false);
    expect(r.has(idx(s, 3, 4))).toBe(false);
    expect(r.get(idx(s, 4, 0))).toBe(0);
  });
  it('lets the Maya cross forest for 1', () => {
    const s = board(['maya', 'rome']);
    const u = addUnit(s, 0, 'warrior', 4, 4);
    setTerrain(s, 5, 4, 'forest'); setTerrain(s, 6, 4, 'forest');
    expect(reachable(s, u).get(idx(s, 6, 4))).toBe(0);
  });
  it('embarks only from a harbour city with Sailing, except Vikings', () => {
    const s = board(['rome', 'vikings']);
    setTerrain(s, 5, 4, 'coast');
    const u = addUnit(s, 0, 'warrior', 4, 4);
    expect(reachable(s, u).has(idx(s, 5, 4))).toBe(false);
    addCity(s, 0, 4, 4, { buildings: ['harbour'] });
    expect(reachable(s, u).has(idx(s, 5, 4))).toBe(false);
    s.players[0].techs.push('sailing');
    expect(reachable(s, u).get(idx(s, 5, 4))).toBe(0);
    const v = addUnit(s, 1, 'warrior', 6, 5);
    s.current = 1;
    expect(reachable(s, v).has(idx(s, 5, 4))).toBe(true);
    applyAction(s, { type: 'move', unit: v.id, x: 5, y: 4 });
    expect(v.embarked).toBe(true);
  });
  it('sees 2 tiles, 3 from hills, and hides Maya units in forest', () => {
    const s = board(['rome', 'maya']);
    addUnit(s, 0, 'warrior', 1, 1);
    let vis = visibleTiles(s, 0);
    expect(vis[idx(s, 3, 3)]).toBe(1); expect(vis[idx(s, 4, 1)]).toBe(0);
    setTerrain(s, 1, 1, 'hills');
    vis = visibleTiles(s, 0);
    expect(vis[idx(s, 4, 1)]).toBe(1);
    setTerrain(s, 3, 1, 'forest');
    const m = addUnit(s, 1, 'warrior', 3, 1);
    expect(canSeeUnit(s, 0, m)).toBe(false);
    m.x = 2; setTerrain(s, 2, 1, 'forest');
    expect(canSeeUnit(s, 0, m)).toBe(true);
  });
});

describe('combat', () => {
  const duel = (civs: any = ['rome', 'egypt']) => {
    const s = board(civs);
    return { s, a: addUnit(s, 0, 'warrior', 4, 4), d: addUnit(s, 1, 'warrior', 5, 4) };
  };
  it('matches the formula', () => {
    const { s, a, d } = duel();
    expect(previewAttack(s, a, d)).toMatchObject({ toDefender: 30, toAttacker: 25 });
    setTerrain(s, 5, 4, 'forest');
    expect(previewAttack(s, a, d)).toMatchObject({ toDefender: 27, toAttacker: 28 });
  });
  it('applies flanking, capped at three', () => {
    const { s, a, d } = duel();
    addUnit(s, 0, 'warrior', 5, 3); addUnit(s, 0, 'warrior', 6, 4); addUnit(s, 0, 'warrior', 5, 5); addUnit(s, 0, 'warrior', 6, 5);
    expect(previewAttack(s, a, d).toDefender).toBe(Math.round(60 * (13 / 23)));
  });
  it('applies city, walls, spear and catapult modifiers', () => {
    const { s, a, d } = duel();
    const c = addCity(s, 1, 5, 4);
    expect(previewAttack(s, a, d).toDefender).toBe(Math.round(60 * (10 / 25)));
    c.buildings.push('walls');
    expect(previewAttack(s, a, d).toDefender).toBe(Math.round(60 * (10 / 30)));
    const cat = addUnit(s, 0, 'catapult', 2, 4);
    expect(previewAttack(s, cat, d)).toMatchObject({ toDefender: Math.round(60 * (32 / 52)), toAttacker: 0 }) // +50% v city, +10% flank;
    const s2 = board(['rome', 'japan']);
    const sp = addUnit(s2, 0, 'spearman', 4, 4), h = addUnit(s2, 1, 'horseman', 5, 4);
    expect(previewAttack(s2, sp, h).toDefender).toBe(Math.round(60 * (18 / 30)));
    expect(previewAttack(s2, h, sp).toDefender).toBe(Math.round(60 * (12 / 30)));
  });
  it('weakens damaged units, but not Japan', () => {
    const { s, a, d } = duel();
    a.hp = 50;
    expect(previewAttack(s, a, d).toDefender).toBe(Math.round(60 * (7.5 / 17.5)));
    const j = duel(['japan', 'rome']);
    j.a.hp = 50;
    expect(previewAttack(j.s, j.a, j.d).toDefender).toBe(30);
  });
  it('lets archers shoot without reply and kills settlers outright', () => {
    const s = board();
    s.players[0].techs.push('archery');
    const ar = addUnit(s, 0, 'archer', 4, 4), w = addUnit(s, 1, 'warrior', 6, 4), st = addUnit(s, 1, 'settler', 5, 5);
    applyAction(s, { type: 'attack', unit: ar.id, target: w.id });
    expect(w.hp).toBe(70); expect(ar.hp).toBe(100); expect(ar.x).toBe(4);
    const k = addUnit(s, 0, 'warrior', 4, 5);
    applyAction(s, { type: 'attack', unit: k.id, target: st.id });
    expect(s.units.includes(st)).toBe(false);
    expect([k.x, k.y, k.hp]).toEqual([5, 5, 100]);
  });
  it('moves a melee attacker in after a kill and ends its turn', () => {
    const { s, a, d } = duel();
    d.hp = 10;
    applyAction(s, { type: 'attack', unit: a.id, target: d.id });
    expect([a.x, a.y]).toEqual([5, 4]);
    expect(a.moves).toBe(0);
    expect(() => applyAction(s, { type: 'attack', unit: a.id, target: 999 })).toThrow();
  });
  it('gives the Chu-ko-nu two attacks and bars a moved catapult from firing', () => {
    const s = board(['china', 'rome']);
    const c = addUnit(s, 0, 'archer', 4, 4, { attacksLeft: 2 }), w = addUnit(s, 1, 'warrior', 6, 4);
    applyAction(s, { type: 'attack', unit: c.id, target: w.id });
    applyAction(s, { type: 'attack', unit: c.id, target: w.id });
    expect(w.hp).toBeLessThan(50);
    expect(() => applyAction(s, { type: 'attack', unit: c.id, target: w.id })).toThrow();
    const cat = addUnit(s, 0, 'catapult', 3, 6);
    applyAction(s, { type: 'move', unit: cat.id, x: 3, y: 5 });
    expect(() => applyAction(s, { type: 'attack', unit: cat.id, target: w.id })).toThrow(/move and fire/);
  });
});

describe('actions', () => {
  it('rejects illegal actions and leaves the state untouched', () => {
    const s = board();
    const mine = addUnit(s, 0, 'warrior', 4, 4), theirs = addUnit(s, 1, 'warrior', 7, 7);
    const c = addCity(s, 0, 1, 1);
    const before = snap(s);
    const bad: any[] = [
      { type: 'move', unit: theirs.id, x: 7, y: 6 }, { type: 'move', unit: mine.id, x: 8, y: 8 }, { type: 'move', unit: 999, x: 1, y: 1 },
      { type: 'move', unit: mine.id, x: -1, y: 99 }, { type: 'attack', unit: mine.id, target: theirs.id }, { type: 'found', unit: mine.id },
      { type: 'train', city: c.id, unit: 'knight' }, { type: 'train', city: 999, unit: 'warrior' }, { type: 'build', city: c.id, building: 'market' },
      { type: 'improve', x: 5, y: 5 }, { type: 'improve', x: 50, y: 5 }, { type: 'road', x: 1, y: 2 }.type === 'x' ? null : { type: 'research', tech: 'iron' },
      { type: 'disband', unit: theirs.id }, { type: 'nonsense' },
    ];
    for (const a of bad) expect(() => applyAction(s, a)).toThrow();
    expect(snap(s)).toEqual(before);
  });
  it('trains beside a busy city and refuses when every spot is blocked', () => {
    const s = board();
    const c = addCity(s, 0, 4, 4);
    addUnit(s, 0, 'warrior', 4, 4);
    applyAction(s, { type: 'train', city: c.id, unit: 'warrior' });
    expect(s.players[0].gold).toBe(80);
    const fresh = s.units[s.units.length - 1];
    expect(dist(fresh.x, fresh.y, 4, 4)).toBe(1);
    expect(fresh.moves).toBe(0);
    c.trained = false;
    for (const [x, y] of neighbors(s, 4, 4)) if (!s.units.some((u) => u.x === x && u.y === y)) addUnit(s, 0, 'warrior', x, y);
    expect(() => applyAction(s, { type: 'train', city: c.id, unit: 'warrior' })).toThrow(/No free tile/);
    expect(s.players[0].gold).toBe(80);
  });
  it('founds cities 3 or more tiles apart; settlers cost a population', () => {
    const s = board();
    const c = addCity(s, 0, 1, 1, { size: 2 });
    applyAction(s, { type: 'train', city: c.id, unit: 'settler' });
    expect(c.size).toBe(1);
    const st = s.units[0];
    st.x = 3; st.y = 1;
    expect(() => applyAction(s, { type: 'found', unit: st.id })).toThrow(/Too close/);
    st.x = 4;
    applyAction(s, { type: 'found', unit: st.id });
    expect(s.cities.length).toBe(2);
    expect(s.cities[1].size).toBe(1);
    expect(s.units.length).toBe(0);
    c.trained = false;
    expect(() => applyAction(s, { type: 'train', city: c.id, unit: 'settler' })).toThrow(/size 2/);
  });
  it('improves resources, builds, and lays roads at the stated costs', () => {
    const s = board();
    const c = addCity(s, 0, 4, 4);
    s.tiles[idx(s, 5, 4)].resource = 'ore';
    s.tiles[idx(s, 3, 4)].resource = 'grain';
    applyAction(s, { type: 'improve', x: 5, y: 4 });
    expect(s.tiles[idx(s, 5, 4)].improvement).toBe('mine');
    expect(s.players[0].gold).toBe(85);
    expect(() => applyAction(s, { type: 'improve', x: 3, y: 4 })).toThrow(/Agriculture/);
    applyAction(s, { type: 'road', x: 5, y: 4 }); // Rome: free, no tech
    expect(s.players[0].gold).toBe(85);
    s.players[0].techs.push('writing');
    applyAction(s, { type: 'build', city: c.id, building: 'library' });
    expect(s.players[0].gold).toBe(45);
    expect(() => applyAction(s, { type: 'build', city: c.id, building: 'library' })).toThrow();
    s.current = 1;
    addCity(s, 1, 7, 7);
    expect(() => applyAction(s, { type: 'road', x: 7, y: 6 })).toThrow(/Wheel/);
  });
});

describe('turn cycle', () => {
  it('collects income, grows cities and completes research with carry-over', () => {
    const s = board();
    const c = addCity(s, 0, 4, 4, { size: 1, capitalOf: 0 });
    addCity(s, 1, 1, 1, { capitalOf: 1 });
    s.players[0].gold = 0;
    applyAction(s, { type: 'research', tech: 'agriculture' });
    const y = cityYields(s, c);
    expect(y).toMatchObject({ food: 4, gold: 5, knowledge: 2 });
    c.food = 8; // needs 10, gains 4 - 1
    endRound(s);
    expect(c.size).toBe(2);
    expect(c.food).toBe(1);
    expect(s.players[0].gold).toBe(5);
    s.players[0].knowledge = 11;
    endRound(s);
    expect(s.players[0].techs).toContain('agriculture');
    expect(s.players[0].knowledge).toBe(11 + 3 - 12);
    expect(s.players[0].research).toBeNull();
  });
  it('charges upkeep beyond two units a city and disbands when broke', () => {
    const s = board();
    addCity(s, 0, 4, 4, { capitalOf: 0 }); addCity(s, 1, 1, 1, { capitalOf: 1 });
    for (let i = 0; i < 4; i++) addUnit(s, 0, 'warrior', 3 + i, 6);
    s.players[0].gold = 0;
    endRound(s);
    expect(s.players[0].gold).toBe(5 - 4);
    for (let i = 0; i < 4; i++) addUnit(s, 0, 'warrior', 3 + i, 7);
    s.players[0].gold = 0;
    endRound(s);
    expect(s.players[0].gold).toBeGreaterThanOrEqual(0);
    expect(s.units.filter((u) => u.owner === 0).length).toBeLessThan(8);
  });
  it('heals idle units 10, or 20 at home', () => {
    const s = board();
    addCity(s, 0, 1, 1, { capitalOf: 0 }); addCity(s, 1, 7, 7, { capitalOf: 1 });
    const home = addUnit(s, 0, 'warrior', 1, 2, { hp: 50 }), away = addUnit(s, 0, 'warrior', 4, 4, { hp: 50 }), busy = addUnit(s, 0, 'warrior', 4, 6, { hp: 50 });
    applyAction(s, { type: 'move', unit: busy.id, x: 4, y: 5 });
    applyAction(s, { type: 'endTurn' });
    expect([home.hp, away.hp, busy.hp]).toEqual([70, 60, 50]);
  });
  it('captures a city at the start of the next turn; taking a capital eliminates', () => {
    const s = board(['rome', 'egypt', 'china']);
    addCity(s, 0, 1, 1, { capitalOf: 0 });
    const cap = addCity(s, 1, 6, 6, { capitalOf: 1, size: 3, buildings: ['library', 'walls'] });
    const other = addCity(s, 1, 6, 2);
    addCity(s, 2, 1, 7, { capitalOf: 2 });
    addUnit(s, 1, 'warrior', 7, 2);
    const u = addUnit(s, 0, 'warrior', 5, 5);
    applyAction(s, { type: 'move', unit: u.id, x: 6, y: 6 });
    expect(cap.owner).toBe(1);
    s.players[1].alive = true;
    // skip the defender's reply by making them unable to act: they simply end turn
    endRound(s);
    expect(cap.owner).toBe(0);
    expect(cap.size).toBe(2);
    expect(cap.buildings).toEqual(['walls']);
    expect(s.players[1].alive).toBe(false);
    expect(other.owner).toBe(-1);
    expect(s.units.some((x) => x.owner === 1)).toBe(false);
    expect(s.players[0].bonusFame).toBe(40);
    expect(s.over).toBe(false);
    endRound(s); // eliminated player is skipped
    expect(s.current).toBe(0);
  });
  it('ends when one player remains', () => {
    const s = board();
    addCity(s, 0, 1, 1, { capitalOf: 0 }); addCity(s, 1, 6, 6, { capitalOf: 1 });
    addUnit(s, 0, 'warrior', 6, 6);
    endRound(s);
    expect(s.over).toBe(true); expect(s.winner).toBe(0);
  });
  it('gives age awards and ends after turn 36 on Fame', () => {
    const s = board();
    addCity(s, 0, 1, 1, { capitalOf: 0, size: 5 }); addCity(s, 1, 6, 6, { capitalOf: 1 });
    s.turn = 12;
    endRound(s);
    expect(s.players[0].bonusFame).toBe(15); // population only: techs and army are tied
    s.turn = 36;
    endRound(s);
    expect(s.over).toBe(true);
    expect(s.winner).toBe(0);
    expect(fame(s, 0)).toBeGreaterThan(fame(s, 1));
  });
  it('opens tiers by age and branch', () => {
    const s = board();
    expect(availableTechs(s, 0)).not.toContain('bronze');
    s.turn = 13;
    expect(availableTechs(s, 0)).toContain('bronze');
    expect(availableTechs(s, 0)).not.toContain('pottery');
    expect(availableTechs(s, 0)).not.toContain('iron');
  });
  it('replays identically after a save and load', () => {
    const cfg = { seed: 9, size: 'small' as const, players: [{ civ: 'rome' as const, ai: true, difficulty: 'normal' as const }, { civ: 'maya' as const, ai: true, difficulty: 'easy' as const }] };
    return import('../src/ai/ai').then(({ aiNextAction }) => {
      const a = createGame(cfg);
      for (let i = 0; i < 120; i++) applyAction(a, aiNextAction(a));
      const b: State = snap(a);
      for (let i = 0; i < 200 && !a.over; i++) { const act = aiNextAction(a); applyAction(a, act); applyAction(b, act); }
      expect(b).toEqual(a);
    });
  });
});

describe('civilization traits', () => {
  it('Egypt farms, Mali gold, China walls, Persia capture, unique units', () => {
    const e = board(['egypt', 'mali']);
    const ec = addCity(e, 0, 4, 4, { size: 1 });
    e.tiles[idx(e, 5, 4)].resource = 'grain'; e.tiles[idx(e, 5, 4)].improvement = 'farm';
    expect(cityYields(e, ec).food).toBe(2 + 2 + 2 + 1);
    const mc = addCity(e, 1, 1, 1, { capitalOf: 1, buildings: ['market'] });
    expect(cityYields(e, mc).gold).toBe(5 + 5 + 1);

    const c = board(['china', 'persia']);
    const cc = addCity(c, 0, 1, 1, { capitalOf: 0, size: 3 });
    const target = addCity(c, 0, 6, 6, { size: 4, buildings: ['library', 'granary'] });
    addCity(c, 1, 6, 1, { capitalOf: 1 });
    addUnit(c, 1, 'spearman', 6, 6, { hp: 40 });
    c.players[1].techs.push('bronze');
    endRound(c);
    expect(cc.buildings).toContain('walls');
    expect(target.owner).toBe(1);
    expect(target.size).toBe(4);
    expect(target.buildings).toContain('library');
    expect(c.units.find((u) => u.type === 'spearman')!.hp).toBeGreaterThanOrEqual(60); // Immortal heals 20 a turn

    const v = board(['vikings', 'rome']);
    const b = addUnit(v, 0, 'warrior', 4, 4, { hp: 60 }), w = addUnit(v, 1, 'warrior', 5, 4, { hp: 10 });
    expect(previewAttack(v, b, addUnit(v, 1, 'warrior', 4, 5)).toDefender).toBeGreaterThan(30 * 0.9);
    applyAction(v, { type: 'attack', unit: b.id, target: w.id });
    expect(b.hp).toBeGreaterThan(60); // Berserker heals on a kill

    const m = board(['maya', 'rome']);
    setTerrain(m, 4, 4, 'forest');
    const jag = addUnit(m, 0, 'warrior', 4, 4), foe = addUnit(m, 1, 'warrior', 5, 4);
    expect(previewAttack(m, jag, foe).toDefender).toBe(Math.round(60 * (12.5 / 22.5)));
  });
});
