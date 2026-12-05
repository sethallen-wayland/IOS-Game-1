import { describe, it } from 'vitest';
import { RACE_LIST, type MapSize } from '../src/engine';
import { play, racesFor, summary } from './simhelp';

const env = (globalThis as any).process?.env ?? {};
describe.skipIf(!env.BALANCE)('balance report', () => {
  it('prints match statistics', () => {
    const size = (env.SIZE ?? 'small') as MapSize;
    const n = Number(env.N ?? 4);
    const wins: Record<string, number> = {}, seats: Record<string, number> = {};
    const avg = [0, 0, 0, 0, 0]; let alive = 0; const how: Record<string, number> = {}; const ends: number[] = [];
    for (let k = 0; k < n; k++) {
      const r = play(1000 + k * 13, size, racesFor(size, k));
      const sum = summary(r.s);
      for (const p of sum) { seats[p.race] = (seats[p.race] ?? 0) + 1; if (p.alive) { alive++; [p.cities, p.pop, p.techs, p.quarters, p.buildings].forEach((v, i) => (avg[i] += v)); } }
      const w = r.s.winner !== null ? r.s.players[r.s.winner].race : "none"; how[r.s.victory ?? "?"] = (how[r.s.victory ?? "?"] ?? 0) + 1; ends.push(r.s.turn);
      wins[w] = (wins[w] ?? 0) + 1;
      if (env.VERBOSE || k < 2) console.log(`match ${k}: turn ${r.s.turn} ${Math.round(r.totalMs)}ms maxTurn ${Math.round(r.maxTurnMs)}ms actions ${r.actions} war ${r.tally.declareWar ?? 0} peace ${r.tally.peace ?? 0} gifts ${r.tally.gift ?? 0} states left ${r.s.cities.filter((c) => c.state).length}\n` +
        sum.map((p) => `  ${p.race.padEnd(10)} ${p.alive ? ' ' : 'X'} cities ${p.cities} (took ${p.taken}) pop ${p.pop} techs ${p.techs} q ${p.quarters} b ${p.buildings} units ${p.units} gold ${p.gold} fame ${p.fame} ${p.realm}`).join('\n'));
    }
    console.log('averages', JSON.stringify(avg.map((v) => Math.round((v / Math.max(1, alive)) * 10) / 10)), '(cities, pop, techs, quarters, buildings)');
    console.log("victories", JSON.stringify(how), "end turns", ends.join(" "));
    console.log("wins", RACE_LIST.map((r) => `${r} ${wins[r] ?? 0}/${seats[r] ?? 0}`).join(', '));
  }, 3_600_000);
});
