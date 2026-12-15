// Opinion: what each realm remembers of the others, fear of the leader, gifts of gold and pacts.
import { atWar, pushLog } from './core';
import {
  FEAR_FAME, FEAR_LEAD, GIFT_GOLD_PER, MOOD_AT, OPINION_ENEMY, OPINION_FEAR, OPINION_GIFT_CAP, OPINION_TRADE_CAP, PACT_AT, PACT_TURNS, RACES,
} from './data';
import { fame } from './economy';
import { hasMet } from './realm';
import { EARLY_VICTORIES, victoryProgress } from './victory';
import { NEUTRAL, type MemoryKind, type Pact, type State } from './types';

const raceName = (s: State, pid: number) => RACES[s.players[pid].race].name;
/** "the Elves", "the Elves and the Orcs", "the Elves, the Orcs and the Humans". */
export function nameList(s: State, ids: number[]): string {
  const names = ids.map((id) => `the ${raceName(s, id)}`);
  return names.length <= 1 ? names.join('') : `${names.slice(0, -1).join(', ')} and ${names[names.length - 1]}`;
}

// ---------- memory ----------
/** How each kind of memory reads in the list of what makes up an opinion. */
export const MEMORY_LABEL: Record<MemoryKind, string> = {
  war: 'Declared war', broke: 'Broke a pact', faith: 'Known to break pacts', took: 'Took a city', settled: 'Settled by the border',
  trade: 'Trade', gift: 'Gifts of gold', ally: 'Won over a city-state', sway: 'Swayed a city', blight: 'Blighted a city',
};
const KINDS: MemoryKind[] = ['war', 'broke', 'faith', 'took', 'settled', 'ally', 'sway', 'blight', 'trade', 'gift'];
/** What a memory is worth now: it fades by 1 a turn. */
export const memoryNow = (s: State, n: number, turn: number) => (n > 0 ? Math.max(0, n - (s.turn - turn)) : Math.min(0, n + (s.turn - turn)));
/** `holder` will remember that `of` did something worth `n` to its opinion. */
export function remember(s: State, holder: number, of: number, kind: MemoryKind, n: number): void {
  if (holder === NEUTRAL || of === NEUTRAL || holder === of || !n || !s.players[holder].alive || !s.players[of].alive) return;
  s.memories.push({ holder, of, kind, n, turn: s.turn });
}
/** True when both are at war with the same third realm. */
export const commonEnemy = (s: State, a: number, b: number) => s.players.some((t) => t.alive && t.id !== a && t.id !== b && atWar(s, a, t.id) && atWar(s, b, t.id));
/** Everything that makes up what `holder` thinks of `of`, as [label, amount] lines. */
export function opinionLines(s: State, holder: number, of: number): [string, number][] {
  const lines: [string, number][] = [];
  if (holder === of || holder === NEUTRAL || of === NEUTRAL) return lines;
  const sums = new Map<MemoryKind, number>();
  for (const m of s.memories) if (m.holder === holder && m.of === of) sums.set(m.kind, (sums.get(m.kind) ?? 0) + memoryNow(s, m.n, m.turn));
  for (const k of KINDS) {
    let n = sums.get(k) ?? 0;
    if (k === 'trade') n = Math.min(OPINION_TRADE_CAP, n);
    if (k === 'gift') n = Math.min(OPINION_GIFT_CAP, n);
    if (n) lines.push([MEMORY_LABEL[k], n]);
  }
  if (commonEnemy(s, holder, of)) lines.push(['At war with a common enemy', OPINION_ENEMY]);
  if (s.feared.includes(of)) lines.push(['Feared as the leader', OPINION_FEAR]);
  return lines;
}
/** What `holder` thinks of `of`, from -100 to 100. */
export function opinion(s: State, holder: number, of: number): number {
  return Math.max(-100, Math.min(100, opinionLines(s, holder, of).reduce((n, l) => n + l[1], 0)));
}
/** -1 hostile, 1 friendly, 0 neither. */
export const moodOf = (n: number) => (n >= MOOD_AT ? 1 : n <= -MOOD_AT ? -1 : 0);

// ---------- fear of the leader ----------
/** Tech short of the last one at which a realm is counted near a Lore victory. */
export const FEAR_LORE = 3;
/** Players feared right now: Fame half again the next highest, or within a fifth of a victory. */
export function fearedNow(s: State): number[] {
  const alive = s.players.filter((p) => p.alive);
  if (alive.length < 2) return [];
  const fames = alive.map((p) => fame(s, p.id));
  const out: number[] = [];
  alive.forEach((p, k) => {
    const next = Math.max(...fames.filter((_, j) => j !== k));
    let feared = fames[k] >= FEAR_FAME && fames[k] >= FEAR_LEAD * next;
    if (!feared) {
      const pr = victoryProgress(s, p.id);
      feared = EARLY_VICTORIES.some((kind) => {
        const v = pr[kind];
        if (!v.open || (kind === 'conquest' && v.have < 2)) return false;
        return v.need - v.have <= (kind === 'lore' ? FEAR_LORE : Math.max(1, Math.floor(v.need / 5)));
      });
    }
    if (feared) out.push(p.id);
  });
  return out;
}

// ---------- gifts of gold ----------
export const GIFT_GOLD_MAX = 500;
const rival = (s: State, a: number, b: number): string | null =>
  !Number.isInteger(b) || !s.players[b] || b === a ? 'No such rival' : !s.players[b].alive ? 'They have fallen' : !hasMet(s, a, b) ? 'You have not met them' : null;
export function giftGoldBlock(s: State, a: number, b: number, gold: number): string | null {
  const why = rival(s, a, b); if (why) return why;
  if (atWar(s, a, b)) return 'You are at war with them';
  if (!Number.isInteger(gold) || gold < GIFT_GOLD_PER || gold > GIFT_GOLD_MAX || gold % GIFT_GOLD_PER !== 0) return `Gifts are ${GIFT_GOLD_PER} to ${GIFT_GOLD_MAX} gold, in tens`;
  return s.players[a].gold < gold ? `Needs ${gold} gold` : null;
}
/** Opinion a gift of this much gold buys, before the cap on what gifts can do. */
export const giftOpinion = (gold: number) => Math.floor(gold / GIFT_GOLD_PER);
export function giftGold(s: State, a: number, b: number, gold: number): void {
  s.players[a].gold -= gold; s.players[b].gold += gold;
  remember(s, b, a, 'gift', giftOpinion(gold));
  pushLog(s, `You sent the ${raceName(s, b)} a gift of ${gold} gold`, undefined, undefined, a);
  pushLog(s, `The ${raceName(s, a)} have sent you a gift of ${gold} gold`, undefined, undefined, b);
}

// ---------- pacts ----------
export const pactOf = (s: State, a: number, b: number): Pact | undefined => s.pacts.find((x) => (x.a === a && x.b === b) || (x.a === b && x.b === a));
/** The turn a pact between the two holds until, or 0. */
export const pactUntil = (s: State, a: number, b: number) => { const x = pactOf(s, a, b); return x && x.until > s.turn ? x.until : 0; };
export const pactOfferFrom = (s: State, from: number, to: number) => s.pactOffers.find((o) => o.from === from && o.to === to && !o.refused);
/** Why `a` cannot offer `b` a pact now, or null. The other realm must think well enough of the one who asks. */
export function pactBlock(s: State, a: number, b: number): string | null {
  const why = rival(s, a, b); if (why) return why;
  if (atWar(s, a, b)) return 'You are at war with them';
  if (pactUntil(s, a, b)) return `A pact holds until turn ${pactUntil(s, a, b)}`;
  if (pactOfferFrom(s, b, a)) return null;
  const mine = s.pactOffers.find((o) => o.from === a && o.to === b);
  if (mine) return mine.refused ? 'They refused: ask again in a few turns' : 'They have your offer already';
  const n = opinion(s, b, a);
  return n < PACT_AT ? `They do not think well enough of you: a pact needs +${PACT_AT} (now ${n})` : null;
}
export function signPact(s: State, a: number, b: number): void {
  s.pacts = s.pacts.filter((x) => x !== pactOf(s, a, b));
  s.pacts.push({ a, b, until: s.turn + PACT_TURNS });
  s.pactOffers = s.pactOffers.filter((o) => !((o.from === a && o.to === b) || (o.from === b && o.to === a)));
  pushLog(s, `A pact with the ${raceName(s, b)} is signed: ${PACT_TURNS} turns without war`, undefined, undefined, a);
  pushLog(s, `A pact with the ${raceName(s, a)} is signed: ${PACT_TURNS} turns without war`, undefined, undefined, b, true);
}
/** Player `a` offers `b` a pact. A computer player signs at once; a person finds the offer waiting. */
export function offerPact(s: State, a: number, b: number): void {
  if (pactOfferFrom(s, b, a) || s.players[b].ai) { signPact(s, a, b); return; }
  s.pactOffers.push({ from: a, to: b, turn: s.turn });
  pushLog(s, `The ${raceName(s, a)} offer a pact, ${PACT_TURNS} turns without war: answer in Realm`, undefined, undefined, b, true);
}
export function answerPact(s: State, from: number, to: number, accept: boolean): void {
  if (accept) { signPact(s, to, from); return; }
  for (const o of s.pactOffers) if (o.from === from && o.to === to) o.refused = true;
  pushLog(s, `The ${raceName(s, to)} refuse your offer of a pact`, undefined, undefined, from);
}
// ---------- each round ----------
/** As the round turns: pacts run out, faded memories are dropped, the feared are named, and each realm is told whose regard for it has changed. */
export function opinionRound(s: State): void {
  // pacts
  for (const x of s.pacts.slice()) {
    const live = s.players[x.a].alive && s.players[x.b].alive;
    if (live && x.until > s.turn) continue;
    s.pacts.splice(s.pacts.indexOf(x), 1);
    if (!live) continue;
    pushLog(s, `Your pact with the ${raceName(s, x.b)} has ended`, undefined, undefined, x.a);
    pushLog(s, `Your pact with the ${raceName(s, x.a)} has ended`, undefined, undefined, x.b);
  }
  for (const o of s.pactOffers) if (o.turn < s.turn - 1) o.refused = true;
  s.pactOffers = s.pactOffers.filter((o) => o.turn >= s.turn - 8 && s.players[o.from].alive && s.players[o.to].alive);
  s.memories = s.memories.filter((m) => memoryNow(s, m.n, m.turn) !== 0 && s.players[m.holder].alive && s.players[m.of].alive);
  // fear of the leader
  const now = fearedNow(s), was = s.feared;
  s.feared = now;
  for (const id of now) if (!was.includes(id)) {
    pushLog(s, 'Your realm is feared as the leader: every realm thinks 25 worse of you, and those who dislike you may league against you', undefined, undefined, id, true);
    for (const o of s.players) if (o.alive && o.id !== id && hasMet(s, o.id, id)) pushLog(s, `The ${raceName(s, id)} are feared as the leader: realms that dislike them may join a war on them`, undefined, undefined, o.id);
  }
  for (const id of was) if (!now.includes(id) && s.players[id].alive) pushLog(s, 'Your realm is no longer feared as the leader', undefined, undefined, id);
  // regard: one notice for each way it has turned
  for (const p of s.players) {
    if (!p.alive) continue;
    const turned: Record<string, number[]> = { hostile: [], friendly: [], cooled: [] };
    for (const o of s.players) {
      if (o.id === p.id || !o.alive || !hasMet(s, p.id, o.id)) continue;
      const mood = moodOf(opinion(s, o.id, p.id)), before = p.mood[o.id] ?? 0;
      if (mood === before) continue;
      p.mood[o.id] = mood;
      turned[mood < 0 ? 'hostile' : mood > 0 ? 'friendly' : 'cooled'].push(o.id);
    }
    const cap = (t: string) => t.charAt(0).toUpperCase() + t.slice(1);
    const verb = (ids: number[], one: string, many: string) => (ids.length === 1 ? one : many);
    if (turned.hostile.length) pushLog(s, `${cap(nameList(s, turned.hostile))} ${verb(turned.hostile, 'have', 'have each')} turned hostile toward you: they will be quick to war and will not trade`, undefined, undefined, p.id, true);
    if (turned.friendly.length) pushLog(s, `${cap(nameList(s, turned.friendly))} now think well of you: a pact can be offered`, undefined, undefined, p.id);
    if (turned.cooled.length) pushLog(s, `${cap(nameList(s, turned.cooled))} no longer feel strongly about you`, undefined, undefined, p.id);
  }
}
