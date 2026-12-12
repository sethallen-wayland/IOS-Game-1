// Writes recorded computer-only matches for the C# port (godot/) to replay and compare against.
// Run: TRACE=1 npx vitest run tests/trace.test.ts
// To see whole states around a mismatch: TRACE=1 DUMP=<name>:<from>:<to> npx vitest run tests/trace.test.ts
import { mkdirSync, writeFileSync } from 'node:fs';
import { describe, it } from 'vitest';
import { aiNextAction, resetAiMemo } from '../src/ai/ai';
import { applyAction, canDo, createGame, neighbors, promoChoices, type Action, type GameConfig, type State } from '../src/engine';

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
const human = (race: string) => ({ race, ai: false, difficulty: 'normal' });
/** Things a person might try on their turn that the computer players never do, legal or not. */
function tries(s: State, r: () => number): Action[] {
  const me = s.current, pick = <T,>(a: T[]): T | undefined => a[Math.floor(r() * a.length)];
  const out: Action[] = [];
  const u = pick(s.units.filter((x) => x.owner === me)), c = pick(s.cities.filter((x) => x.owner === me));
  const other = pick(s.players.filter((p) => p.id !== me))!.id;
  const foe = pick(s.units.filter((x) => x.owner !== me)), town = pick(s.cities.filter((x) => x.owner !== me));
  const good = () => pick(['gold', 'horses', 'iron', 'starmetal'] as const)!;
  if (u) {
    const n = pick(neighbors(s, u.y * s.w + u.x))!;
    out.push({ type: 'sleep', unit: u.id }, { type: 'sleep', unit: u.id, guard: true }, { type: 'wake', unit: u.id }, { type: 'rest', unit: u.id },
      { type: 'explore', unit: u.id, on: r() < 0.5 }, { type: 'pillage', unit: u.id }, { type: 'upgrade', unit: u.id }, { type: 'found', unit: u.id },
      { type: 'promote', unit: u.id, promo: promoChoices(s, u)[0]?.id ?? 'nothing' }, { type: 'move', unit: u.id, x: n % s.w, y: Math.floor(n / s.w) },
      { type: 'work', unit: u.id, job: pick(['farm', 'mine', 'road', 'clear', 'repair', 'lumbercamp', 'well'] as const)! });
    if (r() < 0.08) out.push({ type: 'disband', unit: u.id });
    if (foe) out.push({ type: 'attack', unit: u.id, target: foe.id });
    if (town) out.push({ type: 'attackCity', unit: u.id, city: town.id });
  }
  if (c) {
    out.push({ type: 'unqueue', city: c.id, index: Math.floor(r() * 3) }, { type: 'reorder', city: c.id, from: 0, to: 1 }, { type: 'reorder', city: c.id, from: 1, to: 0 },
      { type: 'focus', city: c.id, focus: pick(['balanced', 'food', 'production', 'gold'] as const)! }, { type: 'rush', city: c.id }, { type: 'rush', city: c.id, mana: true },
      { type: 'buyTile', city: c.id, x: c.x + Math.floor(r() * 5) - 2, y: c.y + Math.floor(r() * 5) - 2 },
      { type: 'queue', city: c.id, item: { kind: 'unit', id: pick(['warrior', 'settler', 'builder', 'archer', 'drakerider', 'galley', 'mage'] as const)! }, front: r() < 0.5 },
      { type: 'queue', city: c.id, item: { kind: 'building', id: pick(['walls', 'granary', 'deepmine', 'library', 'barracks'])! } },
      { type: 'queue', city: c.id, item: { kind: 'wonder', id: pick(['cloudforge', 'anvil', 'greatwork'])! } },
      { type: 'unroute', from: c.id });
    if (foe) out.push({ type: 'strike', city: c.id, target: foe.id });
    if (town) out.push({ type: 'route', from: c.id, to: town.id }, { type: 'gift', city: town.id });
  }
  out.push({ type: 'declareWar', player: other }, { type: 'peace', player: other }, { type: 'answer', player: other, accept: r() < 0.5 },
    { type: 'deal', player: other, accept: r() < 0.6 }, { type: 'trade', player: other, give: { kind: good(), n: 5 }, get: { kind: good(), n: Math.floor(r() * 60) } },
    { type: 'cast', spell: pick(['mend', 'farsight', 'firebolt', 'harvest', 'haste', 'banish'] as const)!, x: (u ?? c)?.x ?? 0, y: (u ?? c)?.y ?? 0 },
    { type: 'adopt', policy: pick(['nothing', 'conscription', 'guilds'])! }, { type: 'research', tech: pick(['bronze', 'riding', 'trade', 'nothing'])! });
  return out;
}
const MATCHES: { name: string; config: GameConfig; untilTurn?: number; person?: boolean }[] = [
  { name: 'person-a', person: true, config: { seed: 41, size: 'duel', endless: true, players: [human('darkelves'), ai('halflings', 'hard')] } as GameConfig },
  { name: 'person-b', person: true, config: { seed: 42, size: 'small', players: [ai('orcs'), human('drakkull'), human('humans'), ai('elves')] } as GameConfig, untilTurn: 110 },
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
      const probes: Record<number, { a: Action; why: string | null }[]> = {};
      let seed = m.config.seed * 7919, extra = 0, tally: Record<string, number> = {};
      const r = () => { seed = (Math.imul(seed, 1103515245) + 12345) | 0; return ((seed >>> 8) & 0xffff) / 65536; };
      while (!s.over && s.turn <= (m.untilTurn ?? Infinity)) {
        let a: Action | null = null;
        if (m.person && !s.players[s.current].ai && extra < 5 && r() < 0.5) {
          const list = tries(s, r), tried: { a: Action; why: string | null }[] = [];
          for (let k = 0; k < 3 && !a; k++) {
            const t = JSON.parse(JSON.stringify(list[Math.floor(r() * list.length)])) as Action, why = canDo(s, t);
            tried.push({ a: t, why });
            if (!why) { a = t; extra++; tally[t.type] = (tally[t.type] ?? 0) + 1; }
          }
          probes[actions.length] = tried;
        }
        a ??= aiNextAction(s);
        if (a.type === 'endTurn') extra = 0;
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
        writeFileSync(`godot/traces/${m.name}.json`, JSON.stringify({ name: m.name, config: m.config, actions, hashes, probes, tally, turn: s.turn, over: s.over, winner: s.winner, victory: s.victory ?? null }));
      }
    }, 1_200_000);
  }
});
