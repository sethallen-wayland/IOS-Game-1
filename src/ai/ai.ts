import {
  attackTargets, availableTechs, buildProblem, BUILDINGS, canSeeUnit, cityAt, cityYields, dist, foundProblem, idx,
  IMPROVEMENTS, improveProblem, hashSeed, isMilitary, isOpenLand, neighbors, NEUTRAL, previewAttack, rand, reachable, techCost,
  TECHS, tileOwner, tileYield, trainProblem, unitDef, unitDefFor, visibleTiles, age,
  type Action, type City, type State, type TechId, type Unit, type UnitType,
} from '../engine';

/** Scratch notes for the turn in progress. Never stored in the state; rebuilt whenever the turn changes. */
interface Memo { key: string; done: Set<number>; maps: Map<number, Int16Array>; econDone: boolean; rng: number }
let memo: Memo = { key: '', done: new Set(), maps: new Map(), econDone: false, rng: 0 };

function turnMemo(s: State): Memo {
  const key = `${s.seed}:${s.turn}:${s.current}`;
  if (memo.key !== key) memo = { key, done: new Set(), maps: new Map(), econDone: false, rng: hashSeed(key) };
  return memo;
}

/** Steps over open land from a goal tile to every tile (-1 where unreachable). */
function landMap(s: State, goal: number, m: Memo): Int16Array {
  const hit = m.maps.get(goal);
  if (hit) return hit;
  const d = new Int16Array(s.w * s.h).fill(-1);
  d[goal] = 0;
  const q = [goal];
  for (let h = 0; h < q.length; h++) {
    const cur = q[h];
    for (const [nx, ny] of neighbors(s, cur % s.w, Math.floor(cur / s.w))) {
      const ni = idx(s, nx, ny);
      if (d[ni] < 0 && isOpenLand(s.tiles[ni].terrain)) { d[ni] = d[cur] + 1; q.push(ni); }
    }
  }
  m.maps.set(goal, d);
  return d;
}

export function resetAiMemo(): void {
  memo = { key: '', done: new Set(), maps: new Map(), econDone: false, rng: 0 };
}

/** Easy opponents leave the human player's capital alone until the Medieval age. */
function offLimits(s: State, pid: number, x: number, y: number): boolean {
  const p = s.players[pid];
  if (p.difficulty !== 'easy' || s.turn >= 25) return false;
  const c = cityAt(s, x, y);
  return !!c && c.owner !== NEUTRAL && c.owner !== pid && c.capitalOf === c.owner && !s.players[c.owner].ai;
}

function pickTop<T>(s: State, ranked: T[], easy: boolean): T | undefined {
  if (!ranked.length) return undefined;
  // the computer's dice are its own: reading them never changes the match state
  return easy ? ranked[Math.floor(rand(turnMemo(s)) * Math.min(3, ranked.length))] : ranked[0];
}

const TECH_VALUE: Partial<Record<TechId, number>> = {
  writing: 10, pottery: 7, currency: 8, archery: 6, bronze: 8, iron: 11, husbandry: 6, chivalry: 11,
  engineering: 5, masonry: 4, philosophy: 7, wheel: 2, sailing: 0.5, navigation: 0.5,
};

function chooseTech(s: State, pid: number, easy: boolean): TechId | undefined {
  const options = availableTechs(s, pid);
  const count = (res: string) => s.tiles.filter((t) => t.resource === res && !t.improvement && tileOwner(s, t) === pid).length;
  const value = (t: TechId): number => {
    if (t === 'agriculture') return 3 + 3 * count('grain');
    if (t === 'hunting') return 2 + 2.5 * count('game');
    if (t === 'mining') return 2 + 2.5 * count('ore');
    if (t === 'fishing') return 0.5 + 2.5 * count('fish');
    return TECH_VALUE[t] ?? 1;
  };
  const ranked = options.map((t) => ({ t, v: value(t) / Math.sqrt(techCost(t)) })).sort((a, b) => b.v - a.v || (a.t < b.t ? -1 : 1));
  return pickTop(s, ranked, easy)?.t;
}

function ownMilitary(s: State, pid: number): Unit[] {
  return s.units.filter((u) => u.owner === pid && isMilitary(s, u));
}

/** One garrison per city: the nearest free military unit within reach. */
function garrisons(s: State, pid: number): Map<number, City> {
  const out = new Map<number, City>();
  const pool = ownMilitary(s, pid).filter((u) => u.type !== 'catapult' && !u.embarked);
  for (const c of s.cities.filter((c) => c.owner === pid).sort((a, b) => (b.capitalOf === pid ? 1 : 0) - (a.capitalOf === pid ? 1 : 0) || a.id - b.id)) {
    let best: Unit | undefined, bd = 99;
    for (const u of pool) {
      if (out.has(u.id)) continue;
      const d = dist(u.x, u.y, c.x, c.y);
      if (d < bd || (d === bd && best && u.id < best.id)) { best = u; bd = d; }
    }
    if (best && bd <= 6) out.set(best.id, c);
  }
  return out;
}

function stepToward(s: State, u: Unit, goal: number, m: Memo): Action | null {
  const map = landMap(s, goal, m);
  const here = map[idx(s, u.x, u.y)];
  let best = -1, bestD = here < 0 ? 9999 : here, bestRem = -1;
  for (const [i, rem] of reachable(s, u)) {
    if (!isOpenLand(s.tiles[i].terrain) || offLimits(s, u.owner, i % s.w, Math.floor(i / s.w))) continue;
    const d = map[i];
    if (d < 0) continue;
    if (d < bestD || (d === bestD && best >= 0 && rem > bestRem)) { best = i; bestD = d; bestRem = rem; }
  }
  if (best < 0) return null;
  return { type: 'move', unit: u.id, x: best % s.w, y: Math.floor(best / s.w) };
}

function siteScore(s: State, pid: number, i: number): number {
  const x = i % s.w, y = Math.floor(i / s.w);
  let v = 0;
  for (const [nx, ny] of neighbors(s, x, y)) {
    const t = s.tiles[idx(s, nx, ny)];
    if (t.city !== undefined) { v -= 1; continue; }
    const yld = tileYield(s, pid, t);
    v += yld.food + yld.gold + (t.resource ? 2 : 0);
  }
  return v;
}

function bestSite(s: State, pid: number, fromX: number, fromY: number, m: Memo): { i: number; v: number } | null {
  const p = s.players[pid];
  const map = landMap(s, idx(s, fromX, fromY), m);
  let best: { i: number; v: number } | null = null;
  for (let i = 0; i < s.tiles.length; i++) {
    if (!p.explored[i] || map[i] < 0 || map[i] > 9) continue;
    const t = s.tiles[i];
    if (!isOpenLand(t.terrain)) continue;
    const x = i % s.w, y = Math.floor(i / s.w);
    if (s.cities.some((c) => dist(c.x, c.y, x, y) < 3)) continue;
    const o = tileOwner(s, t);
    if (o !== undefined && o !== pid) continue;
    const v = siteScore(s, pid, i) - map[i] * 1.3;
    if (!best || v > best.v) best = { i, v };
  }
  return best && best.v > 4 ? best : null;
}

function unitAction(s: State, u: Unit, m: Memo, vis: Uint8Array, duty: Map<number, City>): Action | null {
  const pid = u.owner;
  const p = s.players[pid];
  const easy = p.difficulty === 'easy', hard = p.difficulty === 'hard';
  const here = idx(s, u.x, u.y);

  if (u.type === 'settler') {
    if (u.embarked) return null;
    const site = bestSite(s, pid, u.x, u.y, m);
    if (!site) return foundProblem(s, u) === null ? { type: 'found', unit: u.id } : null;
    if (site.i === here || (foundProblem(s, u) === null && siteScore(s, pid, here) >= siteScore(s, pid, site.i) - 2)) return { type: 'found', unit: u.id };
    return u.moves > 0 ? stepToward(s, u, site.i, m) : null;
  }
  if (u.embarked) return null;

  const standing = cityAt(s, u.x, u.y);
  const taking = !!standing && standing.owner !== pid;
  const def = unitDef(s, u);

  // attack when the trade is good, or when friends already surround the target
  const targets = attackTargets(s, u);
  if (targets.length) {
    let best: Unit | null = null, bestScore = -1e9;
    for (const d of targets) {
      const pv = previewAttack(s, u, d);
      if (taking && !pv.ranged) continue;
      if (!pv.ranged && offLimits(s, pid, d.x, d.y)) continue;
      if (pv.dies && !pv.kills) continue;
      let flank = 0;
      for (const o of s.units) if (o.owner === pid && o.id !== u.id && dist(o.x, o.y, d.x, d.y) === 1) flank++;
      const tc = cityAt(s, d.x, d.y);
      let score = pv.toDefender - pv.toAttacker * 1.1 + (pv.kills ? 45 : 0) + flank * 8 + (tc ? 6 : 0) + (hard ? 4 : 0);
      if (d.owner === NEUTRAL && u.hp - pv.toAttacker < 35) score -= 20;
      if (score > bestScore) { bestScore = score; best = d; }
    }
    if (best && bestScore > 2) return { type: 'attack', unit: u.id, target: best.id };
  }
  if (u.moves <= 0 || taking) return null;

  // hurt units rest
  if (u.hp < 45) {
    if (tileOwner(s, s.tiles[here]) === pid) return null;
    const home = s.cities.filter((c) => c.owner === pid).sort((a, b) => dist(a.x, a.y, u.x, u.y) - dist(b.x, b.y, u.x, u.y))[0];
    return home ? stepToward(s, u, idx(s, home.x, home.y), m) : null;
  }

  const post = duty.get(u.id);
  const enemies = s.units.filter((e) => e.owner !== pid && e.owner !== NEUTRAL && canSeeUnit(s, pid, e, vis));
  if (post) {
    // a garrison sorties only against something next to its city, then comes home
    if (u.x === post.x && u.y === post.y) return null;
    if (!s.units.some((o) => o.x === post.x && o.y === post.y)) {
      const r = reachable(s, u);
      const pi = idx(s, post.x, post.y);
      if (r.has(pi)) return { type: 'move', unit: u.id, x: post.x, y: post.y };
      return stepToward(s, u, pi, m);
    }
    return null;
  }

  // intercept raiders near home
  let goal = -1;
  let threat: Unit | undefined, td = 99;
  for (const e of enemies)
    for (const c of s.cities) {
      if (c.owner !== pid) continue;
      const d = dist(e.x, e.y, c.x, c.y);
      if (d <= 3 && d < td && isOpenLand(s.tiles[idx(s, e.x, e.y)].terrain)) { td = d; threat = e; }
    }
  if (threat) goal = idx(s, threat.x, threat.y);

  if (goal < 0) {
    const army = ownMilitary(s, pid).length;
    const myCities = s.cities.filter((c) => c.owner === pid);
    const capital = myCities.find((c) => c.capitalOf === pid) ?? myCities[0];
    const fromMap = landMap(s, here, m);
    const wanted = s.cities.filter((c) => {
      if (c.owner === pid || !p.explored[idx(s, c.x, c.y)]) return false;
      if (fromMap[idx(s, c.x, c.y)] < 0) return false;
      if (c.owner === NEUTRAL) return true;
      if (easy && s.turn < 25 && c.capitalOf === c.owner && !s.players[c.owner].ai) return false;
      return age(s) >= 1 || army >= myCities.length * 2 + 2;
    });
    if (wanted.length) {
      let pick: City;
      if (hard && capital) {
        const cm = landMap(s, idx(s, capital.x, capital.y), m);
        pick = wanted.slice().sort((a, b) => cm[idx(s, a.x, a.y)] - cm[idx(s, b.x, b.y)] || a.id - b.id)[0];
      } else {
        pick = wanted.slice().sort((a, b) => fromMap[idx(s, a.x, a.y)] - fromMap[idx(s, b.x, b.y)] || a.id - b.id)[0];
      }
      goal = idx(s, pick.x, pick.y);
      // siege engines and archers hang back at range
      if (def.ranged > 0 && dist(u.x, u.y, pick.x, pick.y) <= def.range && s.units.some((o) => o.x === pick.x && o.y === pick.y && o.owner !== pid)) return null;
    }
  }

  if (goal < 0) {
    // explore: nearest land tile that borders the unknown
    const fromMap = landMap(s, here, m);
    let bd = 9999;
    for (let i = 0; i < s.tiles.length; i++) {
      if (fromMap[i] <= 0 || fromMap[i] >= bd) continue;
      if (neighbors(s, i % s.w, Math.floor(i / s.w)).some(([x, y]) => !p.explored[idx(s, x, y)])) { bd = fromMap[i]; goal = i; }
    }
  }
  if (goal < 0) return null;
  const r = reachable(s, u);
  if (r.has(goal) && isOpenLand(s.tiles[goal].terrain) && !offLimits(s, pid, goal % s.w, Math.floor(goal / s.w))) return { type: 'move', unit: u.id, x: goal % s.w, y: Math.floor(goal / s.w) };
  return stepToward(s, u, goal, m);
}

const FIELD_ORDER: UnitType[] = ['knight', 'swordsman', 'horseman', 'spearman', 'archer', 'warrior'];

function economyAction(s: State, m: Memo, vis: Uint8Array): Action | null {
  const pid = s.current;
  const p = s.players[pid];
  const easy = p.difficulty === 'easy', hard = p.difficulty === 'hard';
  const cities = s.cities.filter((c) => c.owner === pid);
  if (!cities.length) return null;
  const military = ownMilitary(s, pid);
  const enemies = s.units.filter((e) => e.owner !== pid && e.owner !== NEUTRAL && canSeeUnit(s, pid, e, vis));
  const affordableField = (c: City): UnitType | undefined => {
    const ok = FIELD_ORDER.filter((t) => trainProblem(s, c, t) === null);
    if (easy) return pickTop(s, ok, true);
    // a mix: mostly the strongest, sometimes a ranged unit behind it
    if (ok.includes('archer') && military.filter((u) => u.type === 'archer').length * 4 < military.length && ok[0] !== 'knight' && ok[0] !== 'swordsman') return 'archer';
    return ok[0];
  };
  const cheapest = Math.min(...FIELD_ORDER.map((t) => unitDefFor(p.civ, t).cost));

  // 1. cities in danger or left empty get a defender first
  let saving = false;
  for (const c of cities) {
    const guarded = s.units.some((u) => u.owner === pid && isMilitary(s, u) && dist(u.x, u.y, c.x, c.y) <= 1);
    const threatened = enemies.some((e) => dist(e.x, e.y, c.x, c.y) <= 3);
    if (guarded && !(threatened && !s.units.some((u) => u.owner === pid && u.x === c.x && u.y === c.y))) continue;
    if (c.trained) continue;
    const t = affordableField(c);
    if (t) return { type: 'train', city: c.id, unit: t };
    if (p.gold < cheapest) saving = true;
  }
  if (saving) return null;

  // 2. tile improvements pay back fastest
  for (const c of cities) {
    const worked = new Set(cityYields(s, c).worked);
    let best = -1, bv = 0;
    for (let i = 0; i < s.tiles.length; i++) {
      const t = s.tiles[i];
      if (t.city !== c.id || !t.resource || t.improvement) continue;
      if (improveProblem(s, pid, i % s.w, Math.floor(i / s.w)) !== null) continue;
      const imp = IMPROVEMENTS[t.resource];
      const v = imp.food + imp.gold + (worked.has(i) ? 2 : 0);
      if (v > bv) { bv = v; best = i; }
    }
    if (best >= 0) return { type: 'improve', x: best % s.w, y: Math.floor(best / s.w) };
  }

  // 3. expand while there is room
  const cap = { small: 4, medium: 5, large: 6 }[s.size];
  const settlers = s.units.filter((u) => u.owner === pid && u.type === 'settler').length;
  if (settlers === 0 && cities.length < cap && s.turn <= 28) {
    const src = cities.filter((c) => c.size >= 2 && !c.trained).sort((a, b) => b.size - a.size || a.id - b.id)[0];
    if (src && bestSite(s, pid, src.x, src.y, m)) {
      if (trainProblem(s, src, 'settler') === null) return { type: 'train', city: src.id, unit: 'settler' };
      if (p.gold < 50 && src.size >= 2) return null; // save up
    }
  }

  // 4. army up to what the cities support, more once there is someone to fight
  let want = cities.length * 2 + (age(s) >= 1 ? cities.length : 0) + (hard ? 2 : 0) + (age(s) >= 2 ? 1 : 0);
  if (enemies.length > military.length) want += 2;
  if (military.length < want) {
    for (const c of cities.slice().sort((a, b) => b.size - a.size || a.id - b.id)) {
      if (c.trained) continue;
      if (age(s) >= 2 && military.length >= 4 && !military.some((u) => u.type === 'catapult') && trainProblem(s, c, 'catapult') === null && !easy)
        return { type: 'train', city: c.id, unit: 'catapult' };
      const t = affordableField(c);
      if (t && (t !== 'warrior' || military.length < cities.length * 2 || age(s) === 0)) return { type: 'train', city: c.id, unit: t };
    }
  }

  // 5. buildings with what is left
  const order: (keyof typeof BUILDINGS)[] = ['library', 'granary', 'market', 'walls'];
  for (const b of order)
    for (const c of cities.slice().sort((a, b2) => b2.size - a.size || a.id - b2.id)) {
      if (b === 'walls' && !enemies.some((e) => dist(e.x, e.y, c.x, c.y) <= 4) && c.capitalOf !== pid) continue;
      if (buildProblem(s, c, b) === null && p.gold >= BUILDINGS[b].cost + (military.length < want ? 20 : 0)) return { type: 'build', city: c.id, building: b };
    }
  return null;
}

/** The next action for the computer player whose turn it is. Always legal; `endTurn` when nothing better remains. */
export function aiNextAction(s: State): Action {
  const pid = s.current;
  const p = s.players[pid];
  const m = turnMemo(s);
  if (!p.research) {
    const t = chooseTech(s, pid, p.difficulty === 'easy');
    if (t) return { type: 'research', tech: t };
  }
  const vis = visibleTiles(s, pid);
  const duty = garrisons(s, pid);
  for (const u of s.units) {
    if (u.owner !== pid || m.done.has(u.id)) continue;
    const a = unitAction(s, u, m, vis, duty);
    if (a) return a;
    m.done.add(u.id);
  }
  if (!m.econDone) {
    const a = economyAction(s, m, vis);
    if (a) return a;
    m.econDone = true;
  }
  return { type: 'endTurn' };
}

/** Plays the whole of the current computer player's turn. */
export function aiPlayTurn(s: State, apply: (s: State, a: Action) => State): void {
  const pid = s.current, turn = s.turn;
  for (let guard = 0; guard < 600 && !s.over && s.current === pid && s.turn === turn; guard++) {
    const a = aiNextAction(s);
    apply(s, a);
    if (a.type === 'endTurn') return;
  }
  if (!s.over && s.current === pid && s.turn === turn) apply(s, { type: 'endTurn' });
}
