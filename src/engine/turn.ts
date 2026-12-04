import { CIVS } from './data';
import {
  armyStrength, cityAt, cityYields, claimTiles, dist, fame, growthNeeded, isMilitary, markExplored, maxMoves,
  MAX_CITY_SIZE, pushLog, techCost, tileAt, tileOwner, unitDef, upkeep, civOf,
} from './rules';
import { AGE_TURNS, NEUTRAL, TURNS, type City, type State } from './types';
import { TECHS } from './data';

function finish(s: State, winner: number | null): void {
  s.over = true;
  s.winner = winner;
}

function checkLastStanding(s: State): void {
  const alive = s.players.filter((p) => p.alive);
  if (alive.length === 1) finish(s, alive[0].id);
}

export function captureCity(s: State, c: City, by: number): void {
  const prev = c.owner;
  c.owner = by;
  c.food = 0;
  if (civOf(s, by) !== 'persia') {
    c.size = Math.max(1, c.size - 1);
    c.buildings = c.buildings.filter((b) => b === 'walls');
  }
  pushLog(s, `${CIVS[s.players[by].civ].name} captured ${c.name}`, c.x, c.y);
  if (prev !== NEUTRAL && c.capitalOf === prev && s.players[prev].alive) {
    const loser = s.players[prev];
    loser.alive = false;
    s.players[by].bonusFame += 40;
    s.units = s.units.filter((u) => u.owner !== prev);
    for (const o of s.cities) if (o.owner === prev) o.owner = NEUTRAL;
    pushLog(s, `${CIVS[loser.civ].name} has fallen`, c.x, c.y);
    checkLastStanding(s);
  }
}

function ageAwards(s: State): void {
  const alive = s.players.filter((p) => p.alive);
  const award = (label: string, score: (id: number) => number) => {
    const ranked = alive.map((p) => ({ id: p.id, v: score(p.id) })).sort((a, b) => b.v - a.v);
    if (ranked.length && (ranked.length === 1 || ranked[0].v > ranked[1].v)) {
      s.players[ranked[0].id].bonusFame += 15;
      pushLog(s, `${CIVS[s.players[ranked[0].id].civ].name} wins the age award for ${label} (+15 Fame)`);
    }
  };
  award('population', (id) => s.cities.filter((c) => c.owner === id).reduce((n, c) => n + c.size, 0));
  award('learning', (id) => s.players[id].techs.length);
  award('army', (id) => armyStrength(s, id));
}

export function startTurn(s: State): void {
  const pid = s.current;
  const p = s.players[pid];
  // captures: a military unit that begins its turn on a foreign city takes it
  for (const u of [...s.units]) {
    if (u.owner !== pid || u.embarked || !isMilitary(s, u)) continue;
    const c = cityAt(s, u.x, u.y);
    if (c && c.owner !== pid) captureCity(s, c, pid);
    if (s.over) return;
  }
  for (const c of s.cities) {
    if (c.owner !== pid) continue;
    c.trained = false;
    const y = cityYields(s, c);
    p.gold += y.gold;
    p.knowledge += y.knowledge;
    c.food += y.food - c.size;
    if (c.food < 0) c.food = 0;
    if (c.size < MAX_CITY_SIZE && c.food >= growthNeeded(c)) {
      c.food -= growthNeeded(c);
      c.size++;
    }
    if (c.size >= 4) claimTiles(s, c, 2);
    if (p.civ === 'china' && c.size >= 3 && !c.buildings.includes('walls')) c.buildings.push('walls');
  }
  // upkeep, disbanding the weakest unit farthest from home if the treasury runs dry
  p.gold -= upkeep(s, pid);
  while (p.gold < 0) {
    const mine = s.units.filter((u) => u.owner === pid);
    if (!mine.length) break;
    const home = s.cities.filter((c) => c.owner === pid);
    const far = (u: (typeof mine)[number]) => (home.length ? Math.min(...home.map((c) => dist(c.x, c.y, u.x, u.y))) : 0);
    mine.sort((a, b) => unitDef(s, a).strength - unitDef(s, b).strength || far(b) - far(a) || a.id - b.id);
    const gone = mine[0];
    s.units = s.units.filter((u) => u.id !== gone.id);
    p.gold += 2;
    pushLog(s, `A ${unitDef(s, gone).name} disbanded for lack of gold`, gone.x, gone.y);
  }
  if (p.gold < 0) p.gold = 0;
  completeResearch(s, pid);
  for (const u of s.units) {
    if (u.owner !== pid) continue;
    const d = unitDef(s, u);
    u.moves = maxMoves(s, u);
    u.attacksLeft = isMilitary(s, u) ? d.attacks ?? 1 : 0;
    u.moved = false;
    u.attacked = false;
  }
  markExplored(s, pid);
}

export function completeResearch(s: State, pid: number): void {
  const p = s.players[pid];
  if (p.research && p.knowledge >= techCost(p.research)) {
    p.knowledge -= techCost(p.research);
    p.techs.push(p.research);
    pushLog(s, `${CIVS[p.civ].name} learned ${TECHS[p.research].name}`);
    p.research = null;
  }
}

export function endTurn(s: State): void {
  const pid = s.current;
  for (const u of s.units) {
    if (u.owner !== pid) continue;
    const d = unitDef(s, u);
    let heal = 0;
    if (d.alwaysHeal) heal = d.alwaysHeal;
    else if (!u.moved && !u.attacked) heal = tileOwner(s, tileAt(s, u.x, u.y)) === pid ? 20 : 10;
    u.hp = Math.min(100, u.hp + heal);
  }
  // next living player; passing the end of the list closes the round
  let next = pid;
  for (let step = 0; step < s.players.length; step++) {
    next++;
    if (next >= s.players.length) {
      next = 0;
      if (s.turn % AGE_TURNS === 0) ageAwards(s);
      if (s.turn >= TURNS) {
        const alive = s.players.filter((p) => p.alive);
        alive.sort((a, b) => fame(s, b.id) - fame(s, a.id) || a.id - b.id);
        finish(s, alive.length ? alive[0].id : null);
        return;
      }
      s.turn++;
    }
    if (s.players[next].alive) break;
  }
  s.current = next;
  startTurn(s);
}
