import { BUILDINGS, IMPROVEMENTS, IMPROVEMENT_COST, unitDefFor } from './data';
import {
  attackProblem, availableTechs, buildProblem, cityAt, cityById, cityName, claimTiles, foundProblem, idx, improveProblem,
  isWater, markExplored, previewAttack, pushLog, reachable, roadCost, roadProblem, spawnTile, tileAt, trainProblem,
  unitById, unitDef, civOf,
} from './rules';
import { completeResearch, endTurn } from './turn';
import type { Action, State } from './types';
import { CIVS } from './data';

/** Why the current player may not take this action, or null if they may. */
export function canDo(s: State, a: Action): string | null {
  if (s.over) return 'The match is over';
  const pid = s.current;
  switch (a.type) {
    case 'move': {
      const u = unitById(s, a.unit);
      if (!u || u.owner !== pid) return 'Not your unit';
      if (a.x < 0 || a.y < 0 || a.x >= s.w || a.y >= s.h) return 'Off the map';
      return reachable(s, u).has(idx(s, a.x, a.y)) ? null : 'Cannot move there';
    }
    case 'attack': {
      const u = unitById(s, a.unit), d = unitById(s, a.target);
      if (!u || u.owner !== pid) return 'Not your unit';
      if (!d) return 'No such target';
      return attackProblem(s, u, d);
    }
    case 'found': {
      const u = unitById(s, a.unit);
      if (!u || u.owner !== pid) return 'Not your unit';
      return foundProblem(s, u);
    }
    case 'train': {
      const c = cityById(s, a.city);
      if (!c || c.owner !== pid) return 'Not your city';
      return trainProblem(s, c, a.unit);
    }
    case 'build': {
      const c = cityById(s, a.city);
      if (!c || c.owner !== pid) return 'Not your city';
      if (!BUILDINGS[a.building]) return 'No such building';
      return buildProblem(s, c, a.building);
    }
    case 'improve':
      if (a.x < 0 || a.y < 0 || a.x >= s.w || a.y >= s.h) return 'Off the map';
      return improveProblem(s, pid, a.x, a.y);
    case 'road':
      if (a.x < 0 || a.y < 0 || a.x >= s.w || a.y >= s.h) return 'Off the map';
      return roadProblem(s, pid, a.x, a.y);
    case 'research':
      return availableTechs(s, pid).includes(a.tech) ? null : 'Cannot research that yet';
    case 'disband': {
      const u = unitById(s, a.unit);
      return u && u.owner === pid ? null : 'Not your unit';
    }
    case 'endTurn':
      return null;
    default:
      return 'Unknown action';
  }
}

/** Applies a legal action in place and returns the same state. Throws, changing nothing, if it is not legal. */
export function applyAction(s: State, a: Action): State {
  const problem = canDo(s, a);
  if (problem) throw new Error(`Illegal action ${a.type}: ${problem}`);
  const pid = s.current;
  const p = s.players[pid];
  switch (a.type) {
    case 'move': {
      const u = unitById(s, a.unit)!;
      const rem = reachable(s, u).get(idx(s, a.x, a.y))!;
      u.x = a.x; u.y = a.y;
      u.moves = rem;
      u.moved = true;
      u.embarked = !unitDef(s, u).naval && isWater(tileAt(s, a.x, a.y).terrain);
      markExplored(s, pid);
      break;
    }
    case 'attack': {
      const u = unitById(s, a.unit)!, d = unitById(s, a.target)!;
      const pv = previewAttack(s, u, d);
      const def = unitDef(s, u);
      d.hp -= pv.toDefender;
      u.hp -= pv.toAttacker;
      u.attacked = true;
      u.attacksLeft--;
      if (u.attacksLeft <= 0) u.moves = 0;
      if (d.hp <= 0) {
        s.units = s.units.filter((o) => o.id !== d.id);
        if (def.killHeal && u.hp > 0) u.hp = Math.min(100, u.hp + def.killHeal);
        if (!pv.ranged && u.hp > 0) {
          u.x = d.x; u.y = d.y;
          u.embarked = !def.naval && isWater(tileAt(s, d.x, d.y).terrain);
        }
      }
      if (u.hp <= 0) s.units = s.units.filter((o) => o.id !== u.id);
      markExplored(s, pid);
      break;
    }
    case 'found': {
      const u = unitById(s, a.unit)!;
      const c = { id: s.nextId++, owner: pid, name: cityName(s, pid), x: u.x, y: u.y, size: 1, food: 0, buildings: [], trained: true };
      s.cities.push(c);
      const t = tileAt(s, u.x, u.y);
      t.city = c.id;
      delete t.improvement;
      claimTiles(s, c, 1);
      s.units = s.units.filter((o) => o.id !== u.id);
      pushLog(s, `${CIVS[p.civ].name} founded ${c.name}`, c.x, c.y);
      markExplored(s, pid);
      break;
    }
    case 'train': {
      const c = cityById(s, a.city)!;
      const d = unitDefFor(p.civ, a.unit);
      const at = spawnTile(s, c, !!d.naval);
      p.gold -= d.cost;
      c.trained = true;
      if (a.unit === 'settler') { c.size -= 1; c.food = 0; }
      s.units.push({
        id: s.nextId++, owner: pid, type: a.unit, x: at % s.w, y: Math.floor(at / s.w),
        hp: 100, moves: 0, attacksLeft: 0, moved: true, attacked: false, embarked: false,
      });
      markExplored(s, pid);
      break;
    }
    case 'build': {
      const c = cityById(s, a.city)!;
      p.gold -= BUILDINGS[a.building].cost;
      c.buildings.push(a.building);
      break;
    }
    case 'improve': {
      const t = tileAt(s, a.x, a.y);
      p.gold -= IMPROVEMENT_COST;
      t.improvement = IMPROVEMENTS[t.resource!].id;
      break;
    }
    case 'road': {
      p.gold -= roadCost(s, pid);
      tileAt(s, a.x, a.y).road = true;
      break;
    }
    case 'research':
      p.research = a.tech;
      completeResearch(s, pid);
      break;
    case 'disband':
      s.units = s.units.filter((o) => o.id !== a.unit);
      break;
    case 'endTurn':
      endTurn(s);
      break;
  }
  return s;
}
