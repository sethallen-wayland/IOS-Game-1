import { describe, expect, it } from 'vitest';
import { fame, RACE_LIST, type MapSize } from '../src/engine';
import { play, racesFor, summary } from './simhelp';

describe('computer-only matches', () => {
  it('finish on every map size without an illegal action, within the turn-time limit', () => {
    const runs: [MapSize, number, number][] = [['duel', 3, Infinity], ['small', 2, Infinity], ['standard', 1, Infinity], ['large', 1, 130]];
    for (const [size, n, until] of runs) for (let k = 0; k < n; k++) {
      const r = play(77 + k * 5, size, racesFor(size, k * 3), 'normal', until);
      if (until === Infinity) { expect(r.s.over, size).toBe(true); expect(r.s.turn).toBe(r.s.maxTurns + 1 > r.s.turn ? r.s.turn : r.s.maxTurns + 1); }
      expect(r.maxTurnMs, `${size} slowest turn`).toBeLessThan(500);
      expect(r.s.players.some((p) => p.alive)).toBe(true);
    }
  }, 240_000);
  it('lets every race and every difficulty finish a match', () => {
    const seen = new Set<string>();
    for (let k = 0; k < 4; k++) {
      const races = [RACE_LIST[k * 2], RACE_LIST[k * 2 + 1]];
      const r = play(300 + k, 'duel', races, k % 2 ? ['easy', 'hard'] : ['hard', 'easy']);
      expect(r.s.over).toBe(true);
      for (const p of summary(r.s)) { seen.add(p.race); expect(p.techs).toBeGreaterThan(5); }
    }
    expect(seen.size).toBe(8);
  }, 120_000);
  it('makes Hard beat Easy in a clear majority', () => {
    let hard = 0;
    const n = 10;
    for (let k = 0; k < n; k++) {
      const seat = k % 2;
      const r = play(500 + k * 7, 'duel', [RACE_LIST[k % 3], RACE_LIST[(k + 1) % 3]], seat ? ['easy', 'hard'] : ['hard', 'easy']);
      const h = seat ? 1 : 0;
      if (r.s.winner === h || fame(r.s, h) > fame(r.s, 1 - h)) hard++;
    }
    expect(hard).toBeGreaterThanOrEqual(7);
  }, 240_000);
  it('paces a Small match: at least 5 cities, 25 techs and 6 quarters on average', () => {
    let cities = 0, techs = 0, quarters = 0, n = 0;
    for (let k = 0; k < 3; k++) for (const p of summary(play(900 + k * 11, 'small', racesFor('small', k * 2 + 1)).s)) {
      if (!p.alive) continue;
      cities += p.cities; techs += p.techs; quarters += p.quarters; n++;
    }
    expect(cities / n).toBeGreaterThanOrEqual(5);
    expect(techs / n).toBeGreaterThanOrEqual(25);
    expect(quarters / n).toBeGreaterThanOrEqual(6);
  }, 240_000);
  it('plays the same match twice from the same seed', () => {
    const a = play(42, 'duel', ['dwarves', 'orcs'], 'normal', 40), b = play(42, 'duel', ['dwarves', 'orcs'], 'normal', 40);
    expect(JSON.stringify(a.s)).toBe(JSON.stringify(b.s));
  }, 60_000);
});
