// Writes recorded computer-only matches for the C# port (godot/) to replay and compare against.
// Run: TRACE=1 npx vitest run tests/trace.test.ts
// To see whole states around a mismatch: TRACE=1 DUMP=<name>:<from>:<to> npx vitest run tests/trace.test.ts
import { mkdirSync, writeFileSync } from 'node:fs';
import { describe, it } from 'vitest';
import { aiNextAction, resetAiMemo } from '../src/ai/ai';
import { applyAction, createGame, type Action, type GameConfig } from '../src/engine';

const env = (globalThis as any).process?.env ?? {};
const f64 = new Float64Array(1), u64 = new BigUint64Array(f64.buffer);

/** The canonical text Json.Canon writes in C#: sorted keys, no null or false members, fractions as exact bits. */
export function canon(v: unknown): string {
  if (v === null || v === undefined) return 'null';
  if (typeof v === 'number') {
    if (Number.isInteger(v) && Math.abs(v) < 9e15) return String(v);
    f64[0] = v;
    return '#' + u64[0].toString(16).padStart(16, '0');
  }
  if (typeof v === 'string') return '"' + v + '"';
  if (typeof v === 'boolean') return v ? 'true' : 'false';
  if (Array.isArray(v)) return '[' + v.map(canon).join(',') + ']';
  const o = v as Record<string, unknown>;
  const keys = Object.keys(o).filter((k) => o[k] !== null && o[k] !== undefined && o[k] !== false).sort((a, b) => (a < b ? -1 : a > b ? 1 : 0));
  return '{' + keys.map((k) => k + ':' + canon(o[k])).join(',') + '}';
}
export function hash(text: string): string {
  let h = 2166136261;
  for (let i = 0; i < text.length; i++) { h ^= text.charCodeAt(i); h = Math.imul(h, 16777619); }
  return (h >>> 0).toString(16).padStart(8, '0');
}

const ai = (race: string, difficulty = 'normal') => ({ race, ai: true, difficulty });
const MATCHES: { name: string; config: GameConfig; untilTurn?: number }[] = [
  { name: 'duel-a', config: { seed: 11, size: 'duel', players: [ai('humans'), ai('orcs')] } as GameConfig },
  { name: 'duel-b', config: { seed: 12, size: 'duel', players: [ai('elves', 'hard'), ai('drakkull', 'easy')] } as GameConfig },
  { name: 'small-a', config: { seed: 21, size: 'small', players: [ai('dwarves'), ai('darkelves'), ai('lizardfolk'), ai('halflings')] } as GameConfig },
  { name: 'small-b', config: { seed: 22, size: 'small', endless: true, players: [ai('drakkull', 'hard'), ai('humans', 'hard'), ai('elves', 'hard'), ai('orcs', 'hard')] } as GameConfig },
  { name: 'standard-a', config: { seed: 31, size: 'standard', players: [ai('halflings'), ai('lizardfolk', 'hard'), ai('darkelves', 'easy'), ai('dwarves'), ai('orcs'), ai('drakkull')] } as GameConfig, untilTurn: 70 },
];

describe.skipIf(!env.TRACE)('traces for the C# port', () => {
  const dump = env.DUMP ? String(env.DUMP).split(':') : null;
  for (const m of MATCHES) {
    if (dump && dump[0] !== m.name) continue;
    it(m.name, () => {
      mkdirSync('godot/traces', { recursive: true });
      resetAiMemo();
      const s = createGame(m.config);
      const actions: Action[] = [];
      const hashes: Record<number, string> = { 0: hash(canon(s)) };
      const lines: string[] = [];
      const from = dump ? +dump[1] : 0, to = dump ? +dump[2] : -1;
      if (dump && from === 0) lines.push('0\t' + canon(s));
      while (!s.over && s.turn <= (m.untilTurn ?? Infinity)) {
        const a = aiNextAction(s);
        applyAction(s, a);
        actions.push(JSON.parse(JSON.stringify(a)));
        const n = actions.length;
        if (dump) {
          if (n >= from && n <= to) lines.push(n + '\t' + canon(s));
          if (n > to) break;
        } else if (n < 400 || n % 25 === 0 || a.type === 'endTurn') hashes[n] = hash(canon(s));
      }
      if (dump) writeFileSync(`godot/traces/${m.name}.ts-dump.txt`, lines.join('\n') + '\n');
      else {
        hashes[actions.length] = hash(canon(s));
        writeFileSync(`godot/traces/${m.name}.json`, JSON.stringify({ name: m.name, config: m.config, actions, hashes, turn: s.turn, over: s.over, winner: s.winner, victory: s.victory ?? null }));
      }
    }, 1_200_000);
  }
});
