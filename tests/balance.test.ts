import { it } from 'vitest';
import { CIV_LIST, createGame, fame } from '../src/engine';
import { playOut } from './sim.test';

it.skipIf(!(globalThis as any).process?.env?.BALANCE)('prints civilization win rates (run with BALANCE=1)', () => {
  const wins: Record<string, number> = {}, games: Record<string, number> = {};
  let techs = 0, cities = 0, n = 0, early = 0;
  for (let seed = 1; seed <= 240; seed++) {
    const civs = [0, 1, 2].map((i) => CIV_LIST[(seed + i * (1 + (seed % 3)) + i) % 8]);
    if (new Set(civs).size < 3) continue;
    const s = playOut(createGame({ seed: seed * 31, size: 'medium', players: civs.map((civ) => ({ civ, ai: true, difficulty: 'normal' as const })) }));
    civs.forEach((c, i) => { games[c] = (games[c] ?? 0) + 1; if (s.winner === i) wins[c] = (wins[c] ?? 0) + 1; });
    for (const p of s.players) { techs += p.techs.length; cities += s.cities.filter((c) => c.owner === p.id).length; n++; }
    if (s.turn < 36) early++;
    if (seed <= 5) console.log(seed, civs.join(','), s.players.map((p) => `${fame(s, p.id)}${p.alive ? '' : 'x'}`).join(' '), 'turn', s.turn);
  }
  console.log(CIV_LIST.map((c) => `${c} ${wins[c] ?? 0}/${games[c] ?? 0}`).join('  '));
  console.log('avg techs', (techs / n).toFixed(1), 'avg cities', (cities / n).toFixed(1), 'ended early', early);
});
