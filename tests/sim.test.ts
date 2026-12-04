import { describe, expect, it } from 'vitest';
import { aiNextAction } from '../src/ai/ai';
import { applyAction, CIV_LIST, createGame, fame, type CivId, type Difficulty, type MapSize, type State } from '../src/engine';

export function playOut(s: State, onTurn?: (ms: number) => void): State {
  for (let guard = 0; guard < 100000 && !s.over; guard++) {
    const pid = s.current, turn = s.turn;
    const t0 = performance.now();
    let n = 0;
    while (!s.over && s.current === pid && s.turn === turn) {
      if (++n > 600) throw new Error('AI did not end its turn');
      applyAction(s, aiNextAction(s));
    }
    onTurn?.(performance.now() - t0);
  }
  return s;
}

const game = (seed: number, size: MapSize, civs: CivId[], diffs: Difficulty[]) =>
  createGame({ seed, size, players: civs.map((civ, i) => ({ civ, ai: true, difficulty: diffs[i] ?? 'normal' })) });

describe('computer players', () => {
  it('finish full matches on every size without an illegal action', () => {
    const sizes: [MapSize, number][] = [['small', 2], ['medium', 3], ['large', 4]];
    let worst = 0;
    for (const [size, n] of sizes)
      for (let seed = 1; seed <= 6; seed++) {
        const civs = Array.from({ length: n }, (_, i) => CIV_LIST[(seed + i * 3) % 8]);
        const s = playOut(game(seed * 7919, size, civs, ['easy', 'normal', 'hard', 'normal']), (ms) => { worst = Math.max(worst, ms); });
        expect(s.over).toBe(true);
        expect(s.winner).not.toBeNull();
      }
    console.log('slowest computer turn (ms):', worst.toFixed(1));
    expect(worst).toBeLessThan(200);
  });

  it('easy opponents never take a human capital before turn 25', () => {
    for (let seed = 1; seed <= 40; seed++) {
      const s = createGame({ seed: seed * 13, size: 'small', players: [{ civ: 'rome', ai: false, difficulty: 'easy' }, { civ: CIV_LIST[seed % 8], ai: true, difficulty: 'easy' }] });
      // the human only trains settlers onto the capital and never defends
      for (let guard = 0; guard < 20000 && !s.over && s.turn < 25; guard++) {
        if (s.current === 0) {
          const c = s.cities.find((x) => x.capitalOf === 0)!;
          for (const u of s.units.filter((x) => x.owner === 0 && x.type === 'warrior')) applyAction(s, { type: 'disband', unit: u.id });
          try { applyAction(s, { type: 'train', city: c.id, unit: 'settler' }); } catch { /* cannot afford */ }
          applyAction(s, { type: 'endTurn' });
        } else applyAction(s, aiNextAction(s));
      }
      expect(s.players[0].alive).toBe(true);
    }
  });

  it('every civilization completes a match', () => {
    for (let i = 0; i < 8; i++) {
      const s = playOut(game(100 + i, 'small', [CIV_LIST[i], CIV_LIST[(i + 1) % 8]], ['normal', 'normal']));
      expect(s.over).toBe(true);
    }
  });

  it('hard beats easy in a clear majority', () => {
    let hardWins = 0;
    const lines: string[] = [];
    for (let i = 0; i < 10; i++) {
      const hardFirst = i % 2 === 0;
      const s = playOut(game(500 + i, 'small', ['rome', 'rome'], hardFirst ? ['hard', 'easy'] : ['easy', 'hard']));
      const hardId = hardFirst ? 0 : 1;
      if (s.winner === hardId) hardWins++;
      lines.push(`${fame(s, hardId)}-${fame(s, 1 - hardId)}@${s.turn}`);
    }
    console.log('hard v easy fame:', lines.join(' '), 'wins', hardWins);
    expect(hardWins).toBeGreaterThanOrEqual(7);
  });
});
