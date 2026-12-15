import { captureCity, checkEliminated, removeUnit } from './city';
import { hostile, isCivilian, levelEarned, pushCounted, pushLog, unitDef } from './core';
import { cityAttacked } from './realm';
import { unitSlain } from './dread';
import { FLAMEWALL_DAMAGE } from './magic';
import { PROMOS, type UnitDef } from './data';
import { idx } from './grid';
import { embarksOn, markExplored, previewAttack, previewCityAttack, unitSight } from './rules';
import { NEUTRAL, type City, type State, type Unit } from './types';
import { arrive, citadelFalls } from './world';

export function gainXp(s: State, u: Unit, n: number): void {
  if (u.owner === NEUTRAL) return;
  const before = levelEarned(u);
  u.xp += u.drilled ? Math.ceil(n * 1.25) : n;
  if (levelEarned(u) > before && PROMOS[unitDef(s, u).cls])
    pushCounted(s, u.owner, /earned a promotion$|have earned promotions$/, `${unitDef(s, u).name} has earned a promotion`, (k) => `${k} units have earned promotions`, u.x, u.y);
}
export function fought(s: State, ...owners: number[]): void {
  for (const o of owners) if (o !== NEUTRAL) s.players[o].foughtTurn = s.turn;
}
function spendAttack(u: Unit, d: UnitDef): void {
  u.attacked = true; u.fortified = 0; delete u.asleep; delete u.guard;
  u.attacksLeft--;
  if (u.attacksLeft <= 0 || d.ranged === 0) u.moves = u.attacksLeft > 0 ? Math.max(0, u.moves - 1) : 0;
}
/** Puts a unit on a tile: sight, capture of enemy civilians there, and whatever the tile holds. */
export function enter(s: State, u: Unit, i: number): void {
  u.x = i % s.w; u.y = Math.floor(i / s.w);
  u.embarked = embarksOn(s, u, unitDef(s, u), s.tiles[i]);
  if (u.owner !== NEUTRAL) markExplored(s, u.owner, u.x, u.y, unitSight(s, u));
  // a Flame wall burns enemy soldiers who step onto it
  if (!isCivilian(u)) {
    const f = s.fires.find((k) => k.until >= s.turn && k.tiles.includes(i) && hostile(s, k.owner, u.owner));
    if (f) {
      u.hp -= FLAMEWALL_DAMAGE;
      fought(s, f.owner, u.owner);
      if (u.hp <= 0) {
        removeUnit(s, u); unitSlain(s, u, f.owner);
        if (u.owner !== NEUTRAL) pushLog(s, `${unitDef(s, u).name} was lost to a wall of flame`, u.x, u.y, u.owner);
        checkEliminated(s, u.owner);
        return;
      }
      if (u.owner !== NEUTRAL) pushLog(s, `${unitDef(s, u).name} was burned by a wall of flame`, u.x, u.y, u.owner);
    }
  }
  for (const o of s.units.slice()) {
    if (o !== u && o.x === u.x && o.y === u.y && hostile(s, o.owner, u.owner) && isCivilian(o) && !isCivilian(u)) {
      const old = o.owner;
      if (u.owner === NEUTRAL) { removeUnit(s, o); pushLog(s, `${unitDef(s, o).name} lost to raiders`, u.x, u.y, old); }
      else { o.owner = u.owner; o.moves = 0; pushLog(s, `${unitDef(s, o).name} captured`, o.x, o.y, u.owner); }
      checkEliminated(s, old);
    }
  }
  arrive(s, u, i);
}
/** One unit attacks another. The caller has checked that the attack is legal. */
export function fightUnit(s: State, u: Unit, t: Unit): void {
  const ud = unitDef(s, u), pv = previewAttack(s, u, t);
  const ti = idx(s, t.x, t.y);
  fought(s, u.owner, t.owner);
  spendAttack(u, ud);
  t.hp -= pv.toDefender;
  if (t.hp <= 0) {
    removeUnit(s, t);
    gainXp(s, u, 10);
    unitSlain(s, t, u.owner);
    if (ud.killHeal) u.hp = Math.min(100, u.hp + ud.killHeal);
    if (!pv.ranged) { u.moved = true; enter(s, u, ti); }
    checkEliminated(s, t.owner);
  } else {
    gainXp(s, u, 5); gainXp(s, t, 3);
    u.hp -= pv.toAttacker;
    if (u.hp <= 0) { removeUnit(s, u); unitSlain(s, u, t.owner); gainXp(s, t, 5); }
  }
}
/** A unit attacks a city. The caller has checked that the attack is legal. */
export function fightCity(s: State, u: Unit, c: City): void {
  const ud = unitDef(s, u), pv = previewCityAttack(s, u, c);
  fought(s, u.owner, c.owner);
  spendAttack(u, ud);
  cityAttacked(s, c, u.owner);
  c.hitTurn = s.turn;
  c.hp = Math.max(0, c.hp - pv.toDefender);
  gainXp(s, u, 5);
  u.hp -= pv.toAttacker;
  if (u.hp <= 0) { removeUnit(s, u); unitSlain(s, u, c.owner); return; }
  if (pv.ranged || c.hp > 0) return;
  u.moved = true;
  gainXp(s, u, 10);
  if (u.owner === NEUTRAL) {
    // thralls sack a city rather than hold it
    c.size = Math.max(1, c.size - 1); c.food = 0; c.hp = 100;
    removeUnit(s, u);
    pushLog(s, `${c.name} was sacked by thralls`, c.x, c.y, c.owner, true);
  } else if (c.dark) citadelFalls(s, c, u);
  else captureCity(s, c, u);
}
