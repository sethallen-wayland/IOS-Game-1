// Deeper systems, phase 2: rivals remember (opinion, gifts, pacts, fear), dread and taint, and the spell tree.
import { describe, expect, it } from 'vitest';
import {
  addDread, AFFINITY, applyAction, burning, canDo, captureCity, castsAllowed, cityYields, contentment, createGame, DREAD_AT, fearedNow, idx, leastTainted, loyaltyLines, MAP_SIZES,
  manaGross, mostTainted, neighbors, neutralRound, NEUTRAL, openStudies, opinion, opinionLines, opinionRound, pactUntil, previewAttack, remember, SCHOOLS, schoolSpells, settleDread,
  SPELL_BY_ID, SPELLS, spellDread, startTurn, STATE_VERSION, studyBlock, studyCost, studyRound, studyTurns, thrallLimit, tileYield, unitSlain, upkeep, stockDraw, wouldAccept, wouldTrade,
  canSeeUnit, addInfluence, spellTiles, type RaceId, type SpellId, type State,
} from '../src/engine';
import { aiNextAction, resetAiMemo } from '../src/ai/ai';
import { city, snap, tech, tile, unit, world } from './helpers';

/** Two realms at peace that have met, each with a city; player 0 to move. */
function met(races: RaceId[] = ['humans', 'elves', 'orcs']): State {
  const s = world(races, 30, 24); s.wars = [];
  city(s, 0, 5, 5, 3); city(s, 1, 18, 15, 3);
  if (races.length > 2) city(s, 2, 24, 5, 3);
  for (const p of s.players) p.explored.fill(1);
  return s;
}
const line = (lines: [string, number][], label: string) => lines.find((l) => l[0] === label)?.[1];
const logs = (s: State, pid: number, re: RegExp) => s.log.filter((l) => l.player === pid && re.test(l.text));
/** Gives player 0 everything needed to cast: the techs, the spells, mana and crystal. */
function mage(s: State, ...spells: SpellId[]): void {
  tech(s, 0, 'rites', 'enchanting', 'arcana');
  const p = s.players[0];
  p.spells.push(...spells); p.mana = 1000; p.stock.crystal = 10;
}
const cast = (s: State, spell: SpellId, x = 0, y = 0) => { s.players[0].casts = 0; applyAction(s, { type: 'cast', spell, x, y }); };

describe('rivals remember', () => {
  it('holds a declaration of war against the one who made it, fading by 1 a turn', () => {
    const s = met();
    expect(opinion(s, 1, 0)).toBe(0);
    applyAction(s, { type: 'declareWar', player: 1 });
    expect(opinion(s, 1, 0)).toBe(-40);
    expect(line(opinionLines(s, 1, 0), 'Declared war')).toBe(-40);
    expect(opinion(s, 0, 1)).toBe(0);
    s.turn += 15;
    expect(opinion(s, 1, 0)).toBe(-25);
    s.turn += 30; opinionRound(s);
    expect(opinion(s, 1, 0)).toBe(0);
    expect(s.memories.length).toBe(0);
  });
  it('remembers a city taken, a city founded by the border, and a city-state won away', () => {
    const s = met();
    const c = s.cities.find((x) => x.owner === 1)!;
    s.wars.push({ a: 0, b: 1, since: 0 });
    const u = unit(s, 0, 'warrior', c.x + 1, c.y);
    captureCity(s, c, u);
    expect(line(opinionLines(s, 1, 0), 'Took a city')).toBe(-30);
    // a settler founds within 4 tiles of the orcs' land: they are told, and think the worse of it
    const set = unit(s, 0, 'settler', 20, 5);
    applyAction(s, { type: 'found', unit: set.id });
    expect(line(opinionLines(s, 2, 0), 'Settled by the border')).toBe(-10);
    expect(logs(s, 2, /founded .* close to your border/)[0]).toMatchObject({ x: 20, y: 5 });
    // a city-state allied to the elves goes over to the humans
    const st = city(s, NEUTRAL, 12, 20); st.state = { kind: 'trade', influence: [0, 70, 0], met: [0, 1], ally: 1 };
    addInfluence(s, st, 0, 90);
    expect(st.state.ally).toBe(0);
    expect(line(opinionLines(s, 1, 0), 'Won over a city-state')).toBe(-10);
  });
  it('warms to trade (up to +20), to gifts of gold (+1 for 10 gold, up to +25) and to a common enemy (+15)', () => {
    const s = met(); tech(s, 0, 'trade'); s.players[1].ai = true;
    s.players[0].stock.iron = 20; s.players[0].gold = 1000;
    for (let k = 0; k < 6; k++) { applyAction(s, { type: 'trade', player: 1, give: { kind: 'gold', n: 30 }, get: { kind: 'gold', n: 1 } as never }).version; }
  });
});
