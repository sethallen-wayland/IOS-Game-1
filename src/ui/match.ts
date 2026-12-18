import { aiNextAction, exploreStep, resetAiMemo } from '../ai/ai';
import {
  adjacency, BUILDINGS, RESOURCE_IMPROVEMENT, RESOURCE_KIND, dealBlock, dealFrom, tradeLinked, tradeQuote, TRADE_LOT, drakeCount, drakeLimit, within, AGES, age, applyAction, ARTIFACT_BY_ID, castBlock, castsAllowed, reachTiles, knownSpells, SPELL_BY_ID, spellCost, attackBlock, availableTechs, BUILDING_LIST, buildingDefFor, canDo, canSeeUnit, canStrike, cityAttackBlock,
  cityById, cityMaxHp, claimBlock, cityStrength, cityYields, cultureNeeded, detailHidden, dist, fame, foundBlock, growthNeeded, housing, idx, IMPROVEMENTS, income,
  isCivilian, itemBlock, itemCost, itemKey, itemName, jobsHere, levelEarned, NEUTRAL, pillageBlock, previewAttack, previewCityAttack,
  previewStrike, PROMO_BY_ID, promoChoices, QUARTER_LIST, quarterLimit, QUARTERS, quarterSpots, raceCanTrain, RACES, reachable, RESOURCE_NAME,
  resourceVisible, rushCost, stockIncome, STRATEGICS, strikeBlock, TECH_LIST, techCost, techPath, TECHS, tileOwner, tilePrice, tileYield, tileYieldAt,
  unitById, unitDef, unitDefFor, UNITS, unitRange, upgradeBlock, upgradeCost, visibleTiles, waitBlock, XP_LEVELS, ruleOf, promoSum,
  adoptBlock, ALLY_AT, armyStrength, atWar, cityStates, declareBlock, FRIEND_AT, giftBlock, giftCost, giftInfluence, governBlock, GOVERNMENT_AGE, GOVERNMENTS,
  hasMet, hostile, offerFrom, peaceBlock, POLICIES, policyCost, routeCapacity, routeFrom, routesOf, routeTargets, routeYield, standing, STATE_KINDS,
  bringsTurmoil, cityRestless, inTurmoil, LOYALTY_BRINK, loyaltyLines, policiesLeft, policyOpposite, quarterPreview, stockDraw, stockTurnsLeft, SUPPLY_EVERY, TURMOIL_TURNS, unitShort,
  truceUntil, warOf, unitHealing, cityRepair, underAttack, WONDER_FAME, wonderCity, WONDERS, GREAT_WORK, WONDER_BY_ID, EARLY_VICTORIES, victoryProgress,
  type Action, type Bundle, type City, type LogEntry, type Focus, type Preview, type QuarterType, type QueueItem, type SpellId, type State, type Unit, type UnitType, type YieldKey,
} from '../engine';
import { TUTORIAL_DONE, type Profile } from '../profile';
import { attachCamera, fitZoom } from './camera';
import { createStage } from './render3d';
import { project, rig } from './view3d';
import { icon, ICONS, type IconKind } from './icons';
import { confirmButton, h, sleep } from './dom';
import { badge, draw, RES_COLOR, TILE, TILT, tileCentre, type Camera, type Effect, type Lens, type View } from './render';
import { sfx } from './sound';
import { signed, T } from './strings';

type Sel = { kind: 'unit'; id: number } | { kind: 'city'; id: number } | { kind: 'tile'; i: number } | null;
type Pending = { unit?: number; city?: number; strike?: boolean } | null;

export interface MatchHost {
  profile: Profile;
  saveProfile(): void;
  saveMatch(s: State): void;
  /** Called once when the match is over for the player (won, lost or eliminated). */
  finished(s: State): void;
  /** Leave to the home screen; `abandon` discards the saved match. */
  exit(abandon: boolean): void;
  setSound(on: boolean): void;
}

const ME = 0;
const YIELDS: YieldKey[] = ['food', 'production', 'gold', 'lore', 'culture', 'mana'];

export function mountMatch(root: HTMLElement, s: State, host: MatchHost): () => void {
  const canvas = h('canvas.map');
  const ctx = canvas.getContext('2d')!;
  // the 3D scene sits behind the flat canvas, which then carries only labels and markers
  const glCanvas = h('canvas.gl');
  const stage = /[?&]flat\b/.test(location.search) ? null : createStage(glCanvas);
  const render = () => (stage ? stage.draw(s, view(), ctx) : draw(ctx, s, view()));
  const elTurn = h('div.turn'), elStats = h('div.statrow');
  const elHint = h('div.hint'), elSheet = h('div.sheet'), elToast = h('div.toast'), elBanner = h('div.banner'), elLens = h('div.lenses');
  const btnNotes = h('button.bell', { id: 'notes', onclick: () => openNotes() });
  const btnTech = h('button.bar.techbtn', { id: 'tech', onclick: () => openTech() });
  const btnNext = h('button.bar', { id: 'end-anyway', title: T.match.tip.endAnyway, onclick: () => endTurn(true) }, T.match.endAnyway);
  const btnEnd = h('button.bar.primary', { id: 'end-turn', onclick: () => endTurn() }, T.match.endTurn);
  const overlay = h('div.overlay.hidden');
  root.replaceChildren(
    h('div.match', null,
      stage ? glCanvas : null, canvas,
      h('div.topbar', null, elTurn, elStats, btnNotes,
        h('button.icon', { 'aria-label': T.match.menuLabel, id: 'menu', onclick: () => openMenu() }, h('span'), h('span'), h('span'))),
      elLens, elHint, elBanner, elToast,
      h('div.bottom', null, elSheet, h('div.bottombar', null, btnTech, btnNext, btnEnd)),
      overlay,
    ),
  );

  let sel: Sel = null;
  let pending: Pending = null;
  let placing: { city: number; type: QuarterType } | null = null;
  let casting: SpellId | null = null;
  let panelCity: number | null = null;
  let shownYield: YieldKey | null = null;
  let moves: Map<number, number> | null = null;
  let unitTargets = new Set<number>(), cityTargets = new Set<number>();
  let spots: Map<number, number> | null = null;
  let worked: Set<number> | null = null;
  let vis = visibleTiles(s, ME);
  let hidden: Uint8Array | null = null;
  let busy = false, skipAI = false, alive = true, raf = 0, toastTimer = 0, saveTimer = 0;
  const lens: Lens = { yields: false, borders: true, resources: true };
  const skipped = new Set<number>();
  // the last log entry the player has been shown: everything after it is news
  let seenLog: LogEntry | null = s.log[s.log.length - 1] ?? null;
  function freshNews(): LogEntry[] {
    const at = seenLog ? s.log.indexOf(seenLog) : -1;
    const out = s.log.slice(at + 1).filter((l) => l.player === ME);
    seenLog = s.log[s.log.length - 1] ?? null;
    return out;
  }
  let building = new Map<number, { text: string; idle: boolean }>();
  const effects: Effect[] = [];
  const cam: Camera = { x: 0, y: 0, zoom: 1 };
  const view = (): View => ({
    cam, width: canvas.clientWidth, height: canvas.clientHeight, player: ME, vis, hidden,
    selected: selTile(), moves, unitTargets, cityTargets, pending, spots, worked, lens, effects, now: performance.now(), building,
  });
  const raceName = (owner: number) => (owner === NEUTRAL ? T.match.freeTown : RACES[s.players[owner].race].name);
  const unitSide = (u: Unit) => (u.roams === 'thrall' ? T.match.thralls : u.roams || (u.owner === NEUTRAL && s.tiles[idx(s, u.x, u.y)].lair) ? T.match.raiders : raceName(u.owner));
  const sideTag = (text: string, color: string) => h('span.tag', { style: `background:${color};color:#fff` }, text);
  const raceTag = (owner: number, extra = '') => {
    const r = owner === NEUTRAL ? null : RACES[s.players[owner].race];
    return h('span.tag', { style: `background:${r ? r.color : '#8a8170'};color:${r ? r.ink : '#fff'}` }, `${raceName(owner)}${extra}`);
  };
  const myTurn = () => !busy && alive && !s.over && s.current === ME;

  function selTile(): number | null {
    if (!sel) return null;
    if (sel.kind === 'tile') return sel.i;
    const o = sel.kind === 'unit' ? unitById(s, sel.id) : cityById(s, sel.id);
    return o ? idx(s, o.x, o.y) : null;
  }
  function resize() {
    fitZoom(cam, canvas.clientWidth, canvas.clientHeight, s.w, s.h, !!stage);
    const dpr = Math.min(3, window.devicePixelRatio || 1);
    canvas.width = Math.round(canvas.clientWidth * dpr);
    canvas.height = Math.round(canvas.clientHeight * dpr);
    stage?.resize(canvas.clientWidth, canvas.clientHeight, Math.min(2, dpr));
    paint();
  }
  function paint() {
    if (raf) return;
    raf = requestAnimationFrame(() => {
      raf = 0;
      if (!alive) return;
      const now = performance.now();
      for (let i = effects.length - 1; i >= 0; i--) if (now - effects[i].t0 > 900) effects.splice(i, 1);
      render();
      if (effects.length || unitTargets.size || cityTargets.size) paint();
    });
  }
  function centre(x: number, y: number) { const c = tileCentre(x, y); cam.x = c.x; cam.y = c.y; }
  function toast(text: string) {
    elToast.textContent = text; elToast.classList.add('show');
    clearTimeout(toastTimer);
    toastTimer = window.setTimeout(() => elToast.classList.remove('show'), 4200);
  }
  function tutorial(step: number) {
    if (host.profile.tutorial === step) { host.profile.tutorial = step >= T.tutorial.length - 1 ? TUTORIAL_DONE : step + 1; host.saveProfile(); }
  }
  /** Saving a large world is slow, so writes are gathered. */
  function save(now = false) {
    clearTimeout(saveTimer);
    if (now) { host.saveMatch(s); return; }
    saveTimer = window.setTimeout(() => { if (alive) host.saveMatch(s); }, 1200);
  }

  // ---------- actions ----------
  function act(a: Action): boolean {
    if (!myTurn()) return false;
    const why = canDo(s, a);
    if (why) { toast(why); return false; }
    const techs = s.players[ME].techs.length;
    const fx = damageBefore(a);
    try { applyAction(s, a); } catch (e) { toast((e as Error).message); return false; }
    damageAfter(fx);
    switch (a.type) {
      case 'move': sfx.move(); tutorial(3); break;
      case 'attack': case 'attackCity': case 'strike': case 'pillage': sfx.attack(); break;
      case 'research': sfx.tap(); tutorial(1); break;
      case 'queue': sfx.tap(); tutorial(2); break;
      case 'found': sfx.build(); tutorial(0); break;
      case 'work': case 'rush': case 'upgrade': case 'buyTile': sfx.build(); break;
      case 'promote': case 'cast': sfx.learn(); break;
      default: break;
    }
    if (s.players[ME].techs.length > techs) sfx.learn();
    if (s.over || !s.players[ME].alive) { refresh(); finish(); return true; }
    save();
    return true;
  }
  interface Fx { units: { u: Unit; hp: number; i: number }[]; cities: { c: City; hp: number }[] }
  function damageBefore(a: Action): Fx {
    const fx: Fx = { units: [], cities: [] };
    const addU = (id: number) => { const u = unitById(s, id); if (u) fx.units.push({ u, hp: u.hp, i: idx(s, u.x, u.y) }); };
    if (a.type === 'attack') { addU(a.unit); addU(a.target); }
    if (a.type === 'attackCity') { addU(a.unit); const c = cityById(s, a.city); if (c) fx.cities.push({ c, hp: c.hp }); }
    if (a.type === 'strike') addU(a.target);
    return fx;
  }
  function damageAfter(fx: Fx) {
    const now = performance.now();
    fx.units.forEach((e, k) => {
      const lost = e.hp - (s.units.includes(e.u) ? e.u.hp : 0);
      if (lost > 0) effects.push({ i: e.i, text: `-${lost}`, color: '#b3261e', t0: now + k * 120 });
    });
    for (const e of fx.cities) { const lost = e.hp - e.c.hp; if (lost > 0) effects.push({ i: idx(s, e.c.x, e.c.y), text: `-${lost}`, color: '#b3261e', t0: now }); }
  }

  function select(next: Sel) { sel = next; pending = null; casting = null; refresh(); }
  function canAct(u: Unit): boolean {
    return u.owner === ME && !skipped.has(u.id) && !u.asleep && !u.exploring && u.moves > 0;
  }
  /** Skip a unit for this turn only. */
  function hold(u: Unit) { skipped.add(u.id); }
  /** Put a unit to sleep until it is woken, moved, or an enemy comes near. */
  function sleepUnit(u: Unit, guard = false) { if (myTurn() && act(guard ? { type: 'sleep', unit: u.id, guard: true } : { type: 'sleep', unit: u.id })) { sfx.tap(); selectNext(true); } }
  /** The player's units and city on one tile, in the order Swap steps through them. */
  function stack(i: number): Exclude<Sel, null>[] {
    const here = s.units.filter((u) => u.owner === ME && idx(s, u.x, u.y) === i);
    const out: Exclude<Sel, null>[] = [...here.filter((u) => !isCivilian(u)), ...here.filter((u) => isCivilian(u))].map((u) => ({ kind: 'unit', id: u.id }));
    const c = s.cities.find((x) => x.owner === ME && idx(s, x.x, x.y) === i);
    if (c) out.push({ kind: 'city', id: c.id });
    return out;
  }
  function swapButton(): Node | null {
    const i = selTile();
    if (i === null || !sel || sel.kind === 'tile') return null;
    const all = stack(i);
    const at = all.findIndex((o) => o.kind === sel!.kind && (o as { id: number }).id === (sel as { id: number }).id);
    if (at < 0 || all.length < 2) return null;
    return h('button.act', { id: 'swap', title: T.match.tip.swap, onclick: () => { sfx.tap(); select(all[(at + 1) % all.length]); } }, T.match.swap(all.length - 1));
  }
  /** What a city is producing and how long it will take, for its label on the map. */
  function making(c: City): { text: string; idle: boolean; name: string | null; turns: number | null } {
    const item = c.queue[0];
    if (!item) return { text: T.match.makingIdle, idle: true, name: null, turns: null };
    const name = itemName(s, c, item);
    const turns = waitBlock(s, c, item) ? null : Math.max(1, Math.ceil((itemCost(s, c, item) - (c.progress[itemKey(item)] ?? 0)) / Math.max(1, cityYields(s, c).total.production)));
    return { text: T.match.making(name, turns), idle: false, name, turns };
  }
  /** Moves every unit that was told to explore on its own. */
  function runExplorers() {
    if (!myTurn()) return;
    let any = false;
    for (const u of s.units.slice()) {
      if (u.owner !== ME || !u.exploring) continue;
      const name = unitDef(s, u).name;
      const stop = (text: string) => { applyAction(s, { type: 'explore', unit: u.id, on: false }); toast(text); };
      for (let k = 0; k < 6 && u.moves > 0 && unitById(s, u.id); k++) {
        const foe = s.units.some((o) => hostile(s, ME, o.owner) && canSeeUnit(s, ME, o) && dist(s, u.x, u.y, o.x, o.y) <= 2);
        if (foe) { stop(T.match.exploreFoe(name)); break; }
        const a = exploreStep(s, u);
        if (!a || canDo(s, a)) { if (k === 0) stop(T.match.exploreDone(name)); break; }
        applyAction(s, a); any = true;
      }
    }
    if (any) save();
  }
  function selectNext(pan: boolean) {
    const mine = s.units.filter(canAct);
    if (!mine.length) { select(null); return; }
    const cur = sel?.kind === 'unit' ? mine.findIndex((u) => u.id === (sel as { id: number }).id) : -1;
    const u = mine[(cur + 1) % mine.length];
    if (pan) centre(u.x, u.y);
    select({ kind: 'unit', id: u.id });
  }

  // ---------- notifications ----------
  interface Note { text: string; go(): void; blocking: boolean; need?: string }
  function notes(): Note[] {
    const out: Note[] = [];
    const p = s.players[ME];
    if (!p.research && availableTechs(s, ME).length) out.push({ text: T.match.note.research, go: openTech, blocking: true, need: T.match.need.research });
    for (const c of s.cities) {
      if (c.owner !== ME) continue;
      const open = () => { centre(c.x, c.y); openCity(c.id); };
      if (!c.queue.length) out.push({ text: T.match.note.queue(c.name), go: open, blocking: true, need: T.match.need.queue });
      if (cityYields(s, c).unrest) out.push({ text: T.match.note.unrest(c.name), go: open, blocking: false });
      if (!c.capital && c.loyalty < LOYALTY_BRINK) out.push({ text: T.match.note.leaving(c.name, Math.floor(c.loyalty)), go: open, blocking: false });
      else if (cityRestless(c)) out.push({ text: T.match.note.restless(c.name, Math.floor(c.loyalty)), go: open, blocking: false });
      if (canStrike(c) && s.units.some((u) => !strikeBlock(s, c, u))) out.push({ text: T.match.note.strike(c.name), go: () => { closeOverlay(); centre(c.x, c.y); select({ kind: 'city', id: c.id }); }, blocking: true, need: T.match.need.strike });
      if (c.hitTurn >= s.turn - 1 && c.hitTurn >= 0 && s.units.some((e) => hostile(s, e.owner, ME) && !isCivilian(e) && dist(s, c.x, c.y, e.x, e.y) <= 3)) out.push({ text: T.match.note.attacked(c.name), go: () => { closeOverlay(); centre(c.x, c.y); select({ kind: 'city', id: c.id }); }, blocking: false });
    }
    for (const u of s.units) if (u.owner === ME && promoChoices(s, u).length)
      out.push({ text: T.match.note.promo(unitDef(s, u).name), go: () => { closeOverlay(); centre(u.x, u.y); select({ kind: 'unit', id: u.id }); }, blocking: true, need: T.match.need.promo });
    for (const k of p.short) { const n = s.units.filter((u) => u.owner === ME && unitShort(s, u).includes(k)).length; if (n) out.push({ text: T.match.note.short(RESOURCE_NAME[k], n), go: () => openRealm(), blocking: false }); }
    if (policiesLeft(s, ME).length && p.culture >= policyCost(p.policies.length)) out.push({ text: T.match.note.policy, go: () => openRealm(), blocking: true, need: T.match.need.policy });
    if (!p.government && age(s) >= GOVERNMENT_AGE) out.push({ text: T.match.note.government, go: () => openRealm(), blocking: true, need: T.match.need.government });
    { const inc = income(s, ME);
      for (const k of ['gold', 'mana'] as const) if (p[k] + inc[k] < 0 && inc[k] < 0) out.push({ text: T.match.note.broke(T.match[k].toLowerCase(), p[k], inc[k]), go: () => closeOverlay(), blocking: false }); }
    for (const d of s.deals ?? []) if (d.to === ME) out.push({ text: T.match.note.deal(RACES[s.players[d.from].race].name), go: () => openRealm(), blocking: false });
    for (const o of s.offers) if (o.to === ME && !o.refused) out.push({ text: T.match.note.offer(RACES[s.players[o.from].race].name), go: () => openRealm(), blocking: false });
    for (const f of p.fallen) out.push({ text: T.match.note.fallen(unitDefFor(p.race, f.type).name, Math.max(1, f.back - s.turn)), go: () => closeOverlay(), blocking: false });
    return out;
  }
  /** The next thing that needs the player before the turn can end: its label and how to get there. */
  function nextNeed(): { label: string; go(): void } | null {
    if (s.units.some(canAct)) return { label: T.match.need.unit, go: () => { closeOverlay(); selectNext(true); } };
    const n = notes().find((x) => x.blocking);
    return n ? { label: n.need ?? n.text, go: n.go } : null;
  }

  // ---------- the map ----------
  function onTap(tx: number, ty: number, quick: boolean) {
    if (busy || s.over || !alive) return;
    const i = idx(s, tx, ty);
    if (casting) {
      const spell = casting;
      casting = null;
      if (spots?.has(i)) act({ type: 'cast', spell, x: tx, y: ty });
      afterAction();
      return;
    }
    if (placing) {
      const c = cityById(s, placing.city);
      if (c && spots?.has(i)) {
        const type = placing.type;
        placing = null;
        act({ type: 'queue', city: c.id, item: { kind: 'quarter', id: type, x: i % s.w, y: Math.floor(i / s.w) } });
        openCity(c.id);
      } else { const id = placing.city; placing = null; openCity(id); }
      return;
    }
    const explored = !!s.players[ME].explored[i];
    const here = s.units.filter((u) => idx(s, u.x, u.y) === i && canSeeUnit(s, ME, u) && !(hidden && hidden[i] && s.tiles[i].city !== undefined && u.owner !== ME && s.cities.some((c) => c.x === u.x && c.y === u.y)));
    const cityHere = explored && !(hidden && hidden[i]) ? s.cities.find((c) => idx(s, c.x, c.y) === i) : undefined;
    if (sel?.kind === 'unit') {
      const u = unitById(s, sel.id);
      if (u && u.owner === ME) {
        const foe = here.find((e) => unitTargets.has(e.id));
        if (cityHere && cityTargets.has(cityHere.id)) {
          if (pending?.city === cityHere.id || quick) { doAttack({ type: 'attackCity', unit: u.id, city: cityHere.id }); return; }
          pending = { city: cityHere.id }; sfx.tap(); refresh(); return;
        }
        if (foe) {
          if (pending?.unit === foe.id || quick) { doAttack({ type: 'attack', unit: u.id, target: foe.id }); return; }
          pending = { unit: foe.id }; sfx.tap(); refresh(); return;
        }
        if (moves?.has(i)) {
          if (act({ type: 'move', unit: u.id, x: tx, y: ty })) refresh();
          return;
        }
      }
    }
    if (sel?.kind === 'city') {
      const c = cityById(s, sel.id);
      const foe = here.find((e) => unitTargets.has(e.id));
      if (c && foe) {
        if (pending?.unit === foe.id || quick) { doAttack({ type: 'strike', city: c.id, target: foe.id }); return; }
        pending = { unit: foe.id, strike: true }; sfx.tap(); refresh(); return;
      }
    }
    if (quick) return;
    sfx.tap();
    if (cityHere && cityHere.owner === ME && sel?.kind === 'city' && sel.id === cityHere.id) { openCity(cityHere.id); return; }
    const opts: Exclude<Sel, null>[] = [];
    for (const u of here.filter((x) => !isCivilian(x))) opts.push({ kind: 'unit', id: u.id });
    for (const u of here.filter((x) => isCivilian(x))) opts.push({ kind: 'unit', id: u.id });
    if (cityHere) opts.push({ kind: 'city', id: cityHere.id });
    opts.push({ kind: 'tile', i });
    let at = -1;
    if (sel && selTile() === i) at = opts.findIndex((o) => o.kind === sel!.kind && (o.kind === 'tile' || (o as { id: number }).id === (sel as { id: number }).id));
    const next = opts[(at + 1) % opts.length];
    select(next);
  }
  function doAttack(a: Action) {
    if (act(a)) {
      pending = null;
      if (sel?.kind === 'unit' && !unitById(s, sel.id)) sel = null;
      afterAction();
    }
  }
  function afterAction() { refresh(); }

  function endTurn(anyway = false) {
    if (!myTurn()) return;
    const need = anyway ? null : nextNeed();
    if (need) { sfx.tap(); need.go(); return; }
    tutorial(4);
    sel = null; pending = null; placing = null; casting = null;
    closeOverlay();
    try { applyAction(s, { type: 'endTurn' }); } catch (e) { toast((e as Error).message); return; }
    sfx.turn();
    void runComputers();
  }

  async function runComputers() {
    busy = true; skipAI = false;
    refresh();
    const quickTest = !!(window as any).__meridianFast;
    while (alive && !s.over && s.players[ME].alive && s.players[s.current].ai) {
      const pid = s.current;
      elBanner.replaceChildren(h('span', null, T.match.thinking(raceName(pid))), h('button', { onclick: () => { skipAI = true; } }, T.match.skip));
      elBanner.classList.add('show');
      const t0 = performance.now();
      let shown = false;
      while (alive && !s.over && s.current === pid && performance.now() - t0 < 14) {
        const a = aiNextAction(s);
        const fx = damageBefore(a);
        const watch = !skipAI && !quickTest && fx.units.concat().some((e) => vis[e.i]);
        try { applyAction(s, a); } catch { applyAction(s, { type: 'endTurn' }); }
        if (watch || fx.cities.some((e) => vis[idx(s, e.c.x, e.c.y)])) { damageAfter(fx); sfx.attack(); shown = true; break; }
      }
      vis = visibleTiles(s, ME);
      paint();
      await sleep(shown && !skipAI ? (host.profile.settings.fast ? 80 : 300) : 0);
    }
    elBanner.classList.remove('show');
    busy = false;
    if (!alive) return;
    save(true);
    if (s.over || !s.players[ME].alive) { refresh(); finish(); return; }
    beginTurn();
  }
  function beginTurn() {
    skipped.clear();
    const news = freshNews(), alerts = news.filter((l) => l.alert), minor = news.filter((l) => !l.alert);
    if (minor.length && s.turn > 1) toast(minor.slice(-2).map((l) => l.text).join(' · '));
    // show what rest and repairs gave back
    const now = performance.now();
    for (const u of s.units) if (u.owner === ME && u.healed) effects.push({ i: idx(s, u.x, u.y), text: `+${u.healed}`, color: '#7ddc6a', t0: now });
    for (const c of s.cities) if (c.owner === ME && c.repaired) effects.push({ i: idx(s, c.x, c.y), text: `+${c.repaired}`, color: '#7ddc6a', t0: now + 150 });
    runExplorers();
    selectNext(false);
    refresh();
    if (alerts.length) openNews(alerts);
  }
  /** News the player has to see: it stays up until dismissed. */
  function openNews(list: LogEntry[]) {
    sfx.tap();
    show(h('div.panel.menu.news', { id: 'news' },
      h('div.panelhead', null, h('h2', null, T.match.news), h('button.act.primary', { id: 'news-ok', onclick: () => { closeOverlay(); refresh(); } }, T.match.dismissNews)),
      list.map((l) => h('div.newsrow', null, h('p', null, l.text),
        l.x !== undefined && l.y !== undefined ? h('button.mini', { onclick: () => { closeOverlay(); centre(l.x!, l.y!); select({ kind: 'tile', i: idx(s, l.x!, l.y!) }); } }, T.match.showOnMap) : null)),
      h('p.muted', null, T.match.newsKept)));
  }
  function finish() {
    if (!alive) return;
    alive = false;
    clearTimeout(saveTimer);
    setTimeout(() => host.finished(s), 700);
    render();
  }

  // ---------- refreshing ----------
  function refresh() {
    vis = visibleTiles(s, ME);
    hidden = null;
    if (s.players.some((p) => p.id !== ME && p.race === 'halflings')) {
      hidden = new Uint8Array(s.w * s.h);
      for (let i = 0; i < s.tiles.length; i++) if (s.tiles[i].city !== undefined && detailHidden(s, ME, i)) hidden[i] = 1;
    }
    moves = null; unitTargets = new Set(); cityTargets = new Set(); spots = null; worked = null;
    building = new Map();
    for (const c of s.cities) if (c.owner === ME) building.set(c.id, making(c));
    if (sel?.kind === 'unit') {
      const u = unitById(s, sel.id);
      if (!u || !canSeeUnit(s, ME, u)) sel = null;
      else if (u.owner === ME && myTurn()) {
        moves = reachable(s, u);
        const r = unitRange(s, u) + 1;
        for (const e of s.units) if (e.owner !== ME && Math.abs(e.x - u.x) + Math.abs(e.y - u.y) >= 0 && !attackBlock(s, u, e)) unitTargets.add(e.id);
        for (const c of s.cities) if (c.owner !== ME && !cityAttackBlock(s, u, c) && !(hidden && hidden[idx(s, c.x, c.y)])) cityTargets.add(c.id);
        void r;
      }
    }
    if (sel?.kind === 'city') {
      const c = cityById(s, sel.id);
      if (!c || (hidden && hidden[idx(s, c.x, c.y)])) sel = null;
      else if (c.owner === ME) {
        worked = new Set(cityYields(s, c).worked);
        if (myTurn() && canStrike(c)) for (const e of s.units) if (!strikeBlock(s, c, e)) unitTargets.add(e.id);
      }
    }
    if (placing) {
      const c = cityById(s, placing.city);
      if (c) { spots = new Map(); for (const i of quarterSpots(s, c, placing.type)) spots.set(i, quarterPreview(s, c, placing.type, i).n); }
    }
    if (casting && !placing) {
      spots = new Map();
      for (const i of reachTiles(s, ME)) if (!castBlock(s, ME, casting, i % s.w, Math.floor(i / s.w))) spots.set(i, -1);
      if (!spots.size) { casting = null; spots = null; }
    }
    if (pending?.unit !== undefined && !unitTargets.has(pending.unit)) pending = null;
    if (pending?.city !== undefined && !cityTargets.has(pending.city)) pending = null;
    refreshBars();
    renderSheet();
    if (panelCity !== null && !overlay.classList.contains('hidden')) renderCity();
    paint();
  }
  function refreshBars() {
    const p = s.players[ME];
    const inc = income(s, ME);
    elTurn.textContent = T.match.turn(AGES[age(s)], s.turn);
    const stat = (id: string, label: string, value: number | string, per?: number) =>
      h('div.stat', { id: `stat-${id}`, class: id in ICONS ? 'ico' : '' }, h('span', null, label), h('div', null, id in ICONS ? icon(id as IconKind, 15) : null, h('b', null, String(value)), per === undefined ? null : h('i', { class: per < 0 ? 'neg' : '' }, signed(per))));
    const kids = [stat('gold', T.match.gold, p.gold, inc.gold), stat('lore', T.match.lore, p.lore, inc.lore)];
    if (p.mana || inc.mana || p.race === 'darkelves') kids.push(stat('mana', T.match.mana, p.mana, inc.mana));
    // stocks: what is held, what comes in each turn, and what is drawn each turn
    const si = stockIncome(s, ME), sd = stockDraw(s, ME);
    for (const k of STRATEGICS) if (p.stock[k] || si[k] || sd[k]) {
      const left = stockTurnsLeft(p.stock[k], si[k], sd[k]);
      const el = stat(k, RESOURCE_NAME[k], p.stock[k]);
      el.title = T.match.stockTip(RESOURCE_NAME[k], si[k], sd[k], Number.isFinite(left) ? Math.ceil(left) : null);
      el.lastElementChild!.append(h('i', { class: si[k] * SUPPLY_EVERY < sd[k] ? 'neg' : '' }, T.match.stockPer(si[k], sd[k] / SUPPLY_EVERY)));
      if (p.short.includes(k)) el.classList.add('short');
      kids.push(el);
    }
    kids.push(stat('fame', T.match.fame, fame(s, ME)));
    elStats.replaceChildren(...kids);
    const needsTech = !p.research && availableTechs(s, ME).length > 0;
    const perTurn = Math.max(1, inc.lore);
    btnTech.replaceChildren(h('span', null, T.match.tech), h('b', null, p.research
      ? `${TECHS[p.research].name} · ${T.match.turns(Math.max(1, Math.ceil((techCost(p.research) - p.lore) / perTurn)))}`
      : needsTech ? T.match.chooseTech : T.match.techNone));
    btnTech.classList.toggle('nudge', needsTech && myTurn());
    const list = myTurn() ? notes() : [];
    btnNotes.textContent = list.length ? String(list.length) : '';
    btnNotes.classList.toggle('on', list.some((n) => n.blocking));
    btnNotes.setAttribute('aria-label', T.match.notes);
    const need = myTurn() ? nextNeed() : null;
    btnEnd.textContent = need ? need.label : T.match.endTurn;
    btnEnd.title = need ? T.match.tip.endNeed : T.match.tip.end;
    btnEnd.classList.toggle('armed', !!need);
    btnNext.classList.toggle('gone', !need);
    btnEnd.disabled = btnNext.disabled = btnTech.disabled = busy;
    const lensKids: Node[] = (Object.keys(lens) as (keyof Lens)[]).map((k) =>
      h('button', { id: `lens-${k}`, class: lens[k] ? 'on' : '', onclick: () => { lens[k] = !lens[k]; sfx.tap(); refreshBars(); paint(); } }, T.match.lens[k]));
    if (knownSpells(s, ME).length) lensKids.unshift(h('button.spellbtn', { id: 'spells', disabled: busy, onclick: () => openSpells() }, T.match.spells(Math.max(0, castsAllowed(s, ME) - p.casts))));
    lensKids.unshift(h('button.realmbtn', { id: 'realm', disabled: busy, onclick: () => openRealm() }, T.match.realm.button));
    elLens.replaceChildren(...lensKids);
    const step = host.profile.tutorial;
    if (step < T.tutorial.length && !busy) {
      elHint.replaceChildren(h('span', null, T.tutorial[step]), h('button', { 'aria-label': T.match.dismiss, onclick: () => { host.profile.tutorial = TUTORIAL_DONE; host.saveProfile(); refreshBars(); } }, '×'));
      elHint.classList.add('show');
    } else elHint.classList.remove('show');
  }

  const strengthText = (lines: [string, number][]) => lines.map((l, k) => (k === 0 ? `${l[0]} ${l[1]}` : `${l[0]} ${signed(l[1])}`)).join(', ');
  function previewBox(pv: Preview, targetName: string, go: () => void, label: string): Node[] {
    return [
      h('p.preview', null, `${targetName}: ${T.match.preview(pv.toDefender, pv.toAttacker)}${pv.kills ? ` · ${label === T.match.attack && pending?.city !== undefined ? T.match.captures : T.match.kills}` : ''}${pv.dies ? ` · ${T.match.dies}` : ''}`),
      h('p.note', null, `${T.match.versus(pv.attStr, pv.defStr)} — ${strengthText(pv.attLines)} / ${strengthText(pv.defLines)}`),
      h('div.row', null,
        h('button.act.danger', { id: 'confirm-attack', onclick: go }, label),
        h('button.act', { onclick: () => { pending = null; refresh(); } }, T.match.cancel)),
    ];
  }

  function renderSheet() {
    const kids: (Node | string)[] = [];
    const p = s.players[ME];
    const mine = myTurn();
    if (casting) {
      const d = SPELL_BY_ID[casting];
      kids.push(h('p', null, T.match.castHint(d.name)), h('p.note', null, d.desc), h('div.row', null, h('button.act', { id: 'cancel-cast', onclick: () => { casting = null; refresh(); } }, T.match.cancel)));
    } else if (placing) {
      kids.push(h('p', null, T.match.city.placing(QUARTERS[placing.type].name)), h('div.row', null, h('button.act', { id: 'cancel-place', onclick: () => { const id = placing!.city; placing = null; openCity(id); } }, T.match.cancel)));
    } else if (!sel) {
      kids.push(h('p.muted', null, T.match.idle), ...s.log.filter((l) => l.player === ME).slice(-3).map((l) => h('p.log', null, l.text)));
    } else if (sel.kind === 'unit') {
      const u = unitById(s, sel.id)!;
      const d = unitDef(s, u);
      const str = d.ranged > 0 ? `${d.strength} (${T.match.ranged(d.ranged, unitRange(s, u))})` : String(d.strength);
      kids.push(h('div.head', null, h('h3', null, d.name), u.owner === NEUTRAL ? sideTag(unitSide(u), u.roams === 'thrall' ? '#2a1838' : u.roams || s.tiles[idx(s, u.x, u.y)].lair ? '#6e3b22' : '#8a8170') : raceTag(u.owner)));
      const bits = [`${T.match.hp} ${u.hp}`];
      if (d.cls !== 'civilian') bits.push(`${T.match.strength} ${str}`);
      if (u.owner === ME) bits.push(`${T.match.moves} ${u.moves}/${u.embarked ? 3 : d.move + promoSum(u, 'move')}`);
      if (u.embarked) bits.push(T.match.embarked);
      if (u.fortified && d.cls !== 'civilian') bits.push(T.match.fortified(u.fortified * 3));
      kids.push(h('p.stats', null, bits.join(' · ')));
      if (u.owner === ME && mine) {
        const st = T.match.status;
        const tip = u.resting ? null : u.asleep ? (u.guard ? st.guarding : st.asleep) : u.exploring ? T.match.exploring : u.moves <= 0 ? st.spent : skipped.has(u.id) ? st.skipped
          : u.type === 'settler' ? st.settler : u.type === 'builder' ? st.builder : st.orders;
        if (tip) kids.push(h('p.tip', { id: 'unit-tip', class: canAct(u) ? 'todo' : '' }, tip));
      }
      const lacks = unitShort(s, u);
      if (lacks.length) kids.push(h('p.note.warn', { id: 'unit-short' }, T.match.illSupplied(lacks.map((k) => RESOURCE_NAME[k].toLowerCase()))));
      if (u.owner === ME && u.hp < 100 && !lacks.length) { const hl = unitHealing(s, u); kids.push(h('p.note', null, (u.resting ? `${T.match.resting} ` : '') + T.match.heals(hl.amount, T.match.healWhere[hl.where]))); }
      if (u.owner === ME && d.cls !== 'civilian') {
        const lvl = levelEarned(u);
        kids.push(h('p.stats', null, T.match.xp(u.xp, lvl, XP_LEVELS[lvl] ?? null) + (u.promos.length ? ` · ${u.promos.map((id) => PROMO_BY_ID[id].name).join(', ')}` : '')));
      }
      if (u.type === 'builder' && u.owner === ME) kids.push(h('p.stats', null, T.match.charges(u.charges ?? 0)));
      if (d.hero && u.owner === ME) kids.push(h('p.stats', null, u.items?.length ? T.match.carries(u.items.map((id) => `${ARTIFACT_BY_ID[id].name} (${ARTIFACT_BY_ID[id].desc.toLowerCase()})`)) : T.match.noItems));
      if (d.note) kids.push(h('p.note', null, d.note));
      if (u.owner !== ME && u.owner !== NEUTRAL && !atWar(s, ME, u.owner)) kids.push(h('p.note', null, T.match.realm.atPeaceNote));
      if (u.owner === ME && mine) {
        const choices = promoChoices(s, u);
        if (pending?.unit !== undefined) {
          const t = unitById(s, pending.unit)!;
          kids.push(...previewBox(previewAttack(s, u, t), unitDef(s, t).name, () => doAttack({ type: 'attack', unit: u.id, target: t.id }), T.match.attack));
        } else if (pending?.city !== undefined) {
          const c = cityById(s, pending.city)!;
          kids.push(...previewBox(previewCityAttack(s, u, c), c.name, () => doAttack({ type: 'attackCity', unit: u.id, city: c.id }), T.match.attack));
        } else {
          if (choices.length) kids.push(h('div.strip', null, h('em', null, T.match.promote), choices.map((c) =>
            h('button.chip', { id: `promo-${c.id}`, onclick: () => { if (act({ type: 'promote', unit: u.id, promo: c.id })) refresh(); } }, h('b', null, c.name), h('span', null, c.desc)))));
          const row: Node[] = [];
          if (u.type === 'settler') {
            const prob = u.moves <= 0 ? T.match.noMoves : foundBlock(s, ME, u.x, u.y);
            row.push(h('button.act.primary', { class: prob ? 'off' : '', id: 'found-city', onclick: () => {
              if (prob) return toast(prob);
              const at = idx(s, u.x, u.y);
              if (act({ type: 'found', unit: u.id })) { const c2 = s.cities.find((c) => idx(s, c.x, c.y) === at); sel = c2 ? { kind: 'city', id: c2.id } : null; refresh(); }
            } }, T.match.found));
          }
          if (u.type === 'builder') {
            const jobs = u.moves > 0 ? jobsHere(s, u) : [];
            for (const j of jobs) row.push(h('button.act', { id: `job-${j}`, onclick: () => { if (act({ type: 'work', unit: u.id, job: j })) { if (!unitById(s, u.id)) sel = null; refresh(); } } },
              T.match.job[j] ?? IMPROVEMENTS[j as keyof typeof IMPROVEMENTS].name));
            if (!jobs.length && u.moves > 0) kids.push(h('p.note', null, T.match.builderHint));
          }
          if (!pillageBlock(s, u)) row.push(h('button.act', { id: 'pillage', onclick: () => { if (act({ type: 'pillage', unit: u.id })) refresh(); } }, T.match.pillage));
          const next = d.upgradesTo && !isCivilian(u) ? unitDefFor(p.race, d.upgradesTo) : null;
          const up = next ? upgradeBlock(s, u) : null;
          if (d.upgradesTo && next && (!next.tech || p.techs.includes(next.tech)))
            row.push(h('button.act', { class: up ? 'off' : '', id: 'upgrade', onclick: () => { if (up) return toast(up); if (act({ type: 'upgrade', unit: u.id })) refresh(); } },
              T.match.upgrade(unitDefFor(p.race, d.upgradesTo).name, upgradeCost(s, u)!)));
          if (!isCivilian(u)) row.push(h('button.act', { id: 'explore', title: T.match.tip.explore, class: u.exploring ? 'armed' : '', onclick: () => {
            if (!act({ type: 'explore', unit: u.id, on: !u.exploring })) return;
            sfx.tap();
            if (u.exploring) { runExplorers(); selectNext(true); } else refresh();
          } }, u.exploring ? T.match.stopExplore : T.match.explore));
          if (u.hp < 100 && !u.resting) row.push(h('button.act', { id: 'rest', title: T.match.tip.rest, onclick: () => { if (act({ type: 'rest', unit: u.id })) { sfx.tap(); selectNext(true); } } }, T.match.rest(unitHealing(s, u).amount)));
          if (u.asleep) row.push(h('button.act', { id: 'wake', title: T.match.tip.wake, onclick: () => { if (act({ type: 'wake', unit: u.id })) { sfx.tap(); refresh(); } } }, T.match.wake));
          else { if (!isCivilian(u)) row.push(h('button.act', { id: 'fortify', title: T.match.tip.fortify, onclick: () => sleepUnit(u, true) }, T.match.fortify)); }
          if (!u.asleep) row.push(h('button.act', { id: 'sleep', title: T.match.tip.sleep, onclick: () => sleepUnit(u) }, T.match.sleep));
          if (canAct(u)) row.push(h('button.act', { id: 'skip-unit', title: T.match.tip.skip, onclick: () => { hold(u); sfx.tap(); selectNext(true); } }, T.match.skipUnit));
          const sw = swapButton(); if (sw) row.push(sw);
          row.push(confirmButton('act', T.match.disband, T.match.disbandConfirm, () => { if (act({ type: 'disband', unit: u.id })) { sel = null; afterAction(); } }));
          kids.push(h('div.row', null, row));
        }
      }
    } else if (sel.kind === 'city') {
      const c = cityById(s, sel.id)!;
      kids.push(h('div.head', null, h('h3', null, c.name), c.dark ? sideTag(T.match.shadow, '#2a1838') : raceTag(c.owner, c.owner === ME || vis[idx(s, c.x, c.y)] ? ` · ${T.match.size} ${c.size}` : '')));
      const str = cityStrength(s, c).reduce((n, l) => n + l[1], 0);
      if (c.owner === ME || vis[idx(s, c.x, c.y)]) kids.push(h('p.stats', null, `${T.match.cityHealth(c.hp, cityMaxHp(c)) + (c.owner === ME && c.hp < cityMaxHp(c) ? ` (${underAttack(s, c) ? T.match.noRepairs : T.match.repairs(cityRepair(s, c))})` : '')} · ${T.match.cityStrength(str)}${c.capital ? ` · ${T.match.capital}` : ''}`));
      if (c.dark) kids.push(h('p.note', null, T.match.citadelNote));
      if (c.state && c.owner === NEUTRAL) {
        const k = STATE_KINDS[c.state.kind];
        kids.push(h('p.note', null, T.match.realm.stateNote(k.name, k.friend, k.ally)));
        if (c.state.met.includes(ME)) {
          const why = giftBlock(s, ME, c);
          kids.push(h('p.stats', null, `${T.match.realm.influence(c.state.influence[ME])} · ${T.match.realm.standing[standing(s, c, ME)]}`),
            h('div.row', null, h('button.act', { id: 'gift', class: why ? 'off' : '', onclick: () => { if (!mine) return; if (why) return toast(why); if (act({ type: 'gift', city: c.id })) refresh(); } }, T.match.realm.gift(giftCost(age(s)), giftInfluence(s, ME)))));
        } else kids.push(h('p.muted', null, T.match.realm.notMet));
      } else if (c.owner !== ME && c.owner !== NEUTRAL) kids.push(h('p.note', null, atWar(s, ME, c.owner) ? T.match.realm.atWarNote : T.match.realm.atPeaceNote));
      if (c.owner !== ME && !vis[idx(s, c.x, c.y)]) kids.push(h('p.note', null, T.match.lastSeen));
      if (c.owner === ME) {
        const y = cityYields(s, c).total;
        kids.push(h('p.stats.yrow', null, YIELDS.filter((k) => y[k]).map((k) => h('span.yi', { title: T.match.yieldName[k] }, icon(k as IconKind, 15), String(y[k])))));
        if (pending?.strike && pending.unit !== undefined) {
          const t = unitById(s, pending.unit)!;
          kids.push(...previewBox(previewStrike(s, c, t), unitDef(s, t).name, () => doAttack({ type: 'strike', city: c.id, target: t.id }), T.match.strike));
        } else {
          const mk = making(c);
          kids.push(h('p.tip', { id: 'city-tip', class: mk.idle ? 'todo' : '' }, mk.idle ? T.match.status.cityIdle : T.match.status.cityMaking(mk.name!, mk.turns === null ? T.match.city.waiting : T.match.turns(mk.turns))));
          if (unitTargets.size) kids.push(h('p.tip.todo', null, T.match.status.cityStrike));
          kids.push(h('div.row', null, h('button.act.primary', { id: 'open-city', onclick: () => openCity(c.id) }, T.match.manage), swapButton()));
        }
      }
    } else {
      const i = sel.i;
      if (!p.explored[i]) kids.push(h('p.muted', null, T.match.unexplored));
      else {
        const t = s.tiles[i];
        const concealed = !!(hidden && hidden[i]);
        const y = concealed ? tileYield(s, ME, { ...t, improvement: undefined, quarter: undefined }) : tileYieldAt(s, ME, i);
        const res = t.resource && resourceVisible(s, ME, t) ? RESOURCE_NAME[t.resource] : null;
        const name = [t.volcano ? T.match.volcano : T.match.terrain[t.terrain], t.hills ? T.match.hills : null, t.feature ? T.match.feature[t.feature] : null, res].filter(Boolean).join(' · ');
        kids.push(h('div.head', null, h('h3', null, name)));
        if (res && t.resource) kids.push(h('p.note', null, T.match.key.resource(RESOURCE_NAME[t.resource], T.match.key.kind[RESOURCE_KIND[t.resource]], IMPROVEMENTS[RESOURCE_IMPROVEMENT[t.resource]].name)));
        const biome = t.volcano ? 'volcano' : t.feature && T.match.biomeNote[t.feature] ? t.feature : T.match.biomeNote[t.terrain] ? t.terrain : null;
        if (biome) kids.push(h('p.note', null, T.match.biomeNote[biome]));
        if (t.ruin) kids.push(h('p.note', null, T.match.ruinNote));
        if (t.lair) kids.push(h('p.note', null, T.match.lairNote));
        const o = concealed ? undefined : tileOwner(s, t);
        const extra = [t.river ? T.match.river : null, t.road ? T.match.road : null,
          t.improvement && !concealed ? `${IMPROVEMENTS[t.improvement].name}${t.pillaged ? ` (${T.match.pillaged})` : ''}` : null,
          t.quarter && !concealed ? `${QUARTERS[t.quarter].name}${t.pillaged ? ` (${T.match.pillaged})` : ''}` : null,
          o === undefined ? T.match.unowned : T.match.owner(raceName(o))].filter(Boolean);
        kids.push(h('p.stats', null, `${T.match.tileYield(YIELDS.filter((k) => y[k]).map((k) => `${y[k]} ${T.match.yieldName[k].toLowerCase()}`))} · ${extra.join(' · ')}`));
        if (mine && t.city === undefined) {
          const x = i % s.w, ty = Math.floor(i / s.w);
          const buyer = s.cities.filter((c) => c.owner === ME && !claimBlock(s, c, x, ty))
            .sort((a, b) => tilePrice(s, a, i) - tilePrice(s, b, i))[0];
          if (buyer) {
            const why = canDo(s, { type: 'buyTile', city: buyer.id, x, y: ty });
            kids.push(h('div.row', null, h('button.act', { class: why ? 'off' : '', id: 'buy-tile', onclick: () => { if (why) return toast(why); if (act({ type: 'buyTile', city: buyer.id, x, y: ty })) refresh(); } }, T.match.buyTile(tilePrice(s, buyer, i)))));
          }
        }
      }
    }
    elSheet.replaceChildren(...kids);
  }

  // ---------- overlays ----------
  let armedGov: string | null = null;
  function closeOverlay() { overlay.classList.add('hidden'); overlay.classList.remove('side'); overlay.replaceChildren(); panelCity = null; }
  function show(panel: HTMLElement, side = false) { overlay.replaceChildren(panel); overlay.classList.toggle('side', side); overlay.classList.remove('hidden'); }

  function openCity(id: number) {
    const c = cityById(s, id);
    if (!c || c.owner !== ME) return;
    panelCity = id; sel = { kind: 'city', id }; pending = null; casting = null;
    refresh();
    show(h('div.panel.citypanel'), true);
    renderCity();
  }
  function renderCity() {
    const c = panelCity === null ? undefined : cityById(s, panelCity);
    const panel = overlay.firstElementChild as HTMLElement | null;
    if (!c || c.owner !== ME || !panel) { closeOverlay(); return; }
    const p = s.players[ME];
    const scroll = panel.scrollTop;
    const y = cityYields(s, c);
    const mine = myTurn();
    const prod = Math.max(1, y.total.production);
    const turnsFor = (item: QueueItem, ahead = 0) => Math.max(1, Math.ceil((itemCost(s, c, item) - (c.progress[itemKey(item)] ?? 0) + ahead) / prod));
    const kids: Node[] = [];
    kids.push(h('div.panelhead', null, h('h2', null, c.name), h('button.act', { id: 'close-city', onclick: closeOverlay }, T.match.close)));
    kids.push(h('p.stats', null, `${T.match.size} ${c.size}${c.capital ? ` · ${T.match.capital}` : ''} · ${T.match.cityHealth(c.hp, cityMaxHp(c)) + (c.owner === ME && c.hp < cityMaxHp(c) ? ` (${underAttack(s, c) ? T.match.noRepairs : T.match.repairs(cityRepair(s, c))})` : '')}`));
    // yields with a breakdown
    kids.push(h('div.yields', null, YIELDS.map((k) => h('button.yield', { id: `yield-${k}`, class: shownYield === k ? 'sel' : '', onclick: () => { shownYield = shownYield === k ? null : k; renderCity(); } },
      h('span', null, T.match.yieldName[k]), h('div.yv', null, icon(k as IconKind, 16), h('b', null, String(y.total[k])))))));
    if (shownYield) {
      const lines = y.lines[shownYield].map((l) => h('div.line', null, h('span', null, l[0]), h('b', null, signed(l[1]))));
      for (const l of y.percentLines) lines.push(h('div.line', null, h('span', null, l[0]), h('b', null, `${signed(l[1])}%`)));
      kids.push(h('div.breakdown', null, lines.length ? lines : h('span.muted', null, '—')));
    } else kids.push(h('p.note', null, T.match.city.breakdown));
    // growth, housing, contentment, culture
    const hs = housing(s, c);
    const net = y.total.food - 2 * c.size;
    const eff = c.size >= hs.total ? 0 : c.size >= hs.total - 1 ? Math.floor(Math.max(0, net) / 2) : net;
    const grow = eff > 0 ? Math.max(1, Math.ceil((growthNeeded(c) - c.food) / eff)) : null;
    kids.push(h('p.stats', null, T.match.city.growth(c.food, growthNeeded(c), net, grow)));
    const hLine = `${T.match.city.housing(c.size, hs.total)} (${hs.lines.map((l) => `${l[0]} ${signed(l[1])}`).join(', ')})`;
    kids.push(h('p.stats', { class: c.size >= hs.total ? 'warn' : '' }, hLine + (c.size >= hs.total ? ` — ${T.match.city.full}` : c.size >= hs.total - 1 ? ` — ${T.match.city.crowded}` : '')));
    if (ruleOf(s, ME) === 'restless') kids.push(h('p.stats', null, T.match.city.orcs + (y.percent ? ` · ${T.match.city.percent(y.percent)}` : '')));
    else {
      const cn = y.content;
      const src = cn.lines.length ? ` (${cn.lines.map((l) => `${l[0]} ${signed(l[1])}`).join(', ')})` : '';
      kids.push(h('p.stats', { class: cn.balance < 0 ? 'warn' : '' }, `${T.match.city.content(cn.need, cn.supply)}${src}` + (y.unrest ? ` — ${T.match.city.unrest}` : cn.balance < 0 ? ` — ${T.match.city.percent(y.percent)}` : '')));
    }
    {
      // loyalty: where it stands, what moves it, and what follows
      const ly = loyaltyLines(s, c);
      const src = ly.lines.length ? ly.lines.map((l) => `${l[0]} ${signed(l[1])}`).join(', ') : T.match.city.loyaltySteady;
      const state = !c.capital && c.loyalty < LOYALTY_BRINK ? T.match.city.leaving : y.restless ? T.match.city.restless : '';
      kids.push(h('p.stats', { id: 'city-loyalty', class: y.restless ? 'warn' : '' }, y.restless ? h('b.restless', null, `${T.match.restlessTag} · `) : null,
        `${T.match.city.loyalty(Math.floor(c.loyalty), ly.total)} (${src})${state ? ` — ${state}` : ''}${ly.total < 0 ? ` · ${c.capital ? T.match.city.capitalStays : T.match.city.breaksAt}` : ''}`));
    }
    kids.push(h('p.stats', null, T.match.city.culture(c.culture, cultureNeeded(c), Math.max(1, Math.ceil((cultureNeeded(c) - c.culture) / Math.max(1, y.total.culture))))));
    // focus
    kids.push(h('h4', null, T.match.city.focus), h('div.seg', null, (Object.keys(T.match.city.focuses) as Focus[]).map((f) =>
      h('button', { id: `focus-${f}`, class: c.focus === f ? 'sel' : '', onclick: () => { if (act({ type: 'focus', city: c.id, focus: f })) refresh(); } }, T.match.city.focuses[f]))));
    // queue
    kids.push(h('h4', null, T.match.city.queue));
    if (!c.queue.length) kids.push(h('p.note', null, T.match.city.empty));
    let ahead = 0;
    c.queue.forEach((item, k) => {
      const cost = itemCost(s, c, item), have = c.progress[itemKey(item)] ?? 0;
      const wait = k === 0 ? waitBlock(s, c, item) : null;
      const turns = turnsFor(item, ahead);
      ahead += Math.max(0, cost - have);
      const btn = (label: string, id: string, a: Action, on = true) => h('button.mini', { id, disabled: !on || !mine, onclick: () => { if (act(a)) refresh(); } }, label);
      const row = h('div.qrow', { id: `queue-${k}` },
        h('div.qname', null, h('b', null, itemName(s, c, item)), h('span', null, `${T.match.city.progress(have, cost)} · ${wait ?? T.match.turns(turns)}`)),
        btn('↑', `up-${k}`, { type: 'reorder', city: c.id, from: k, to: k - 1 }, k > 0),
        btn('↓', `down-${k}`, { type: 'reorder', city: c.id, from: k, to: k + 1 }, k < c.queue.length - 1),
        btn('✕', `remove-${k}`, { type: 'unqueue', city: c.id, index: k }));
      kids.push(row);
      if (k === 0) {
        const rc = rushCost(s, c);
        if (rc !== null) {
          const rush = (mana: boolean) => {
            const a: Action = { type: 'rush', city: c.id, mana: mana || undefined };
            const why = canDo(s, a);
            return h('button.act', { class: why ? 'off' : '', id: mana ? 'rush-mana' : 'rush', onclick: () => { if (why) return toast(why); if (act(a)) refresh(); } }, mana ? T.match.city.rushMana(rc) : T.match.city.rush(rc));
          };
          kids.push(h('div.row', null, rush(false), p.race === 'darkelves' ? rush(true) : null));
        }
      }
    });
    // what can be built
    const option = (item: QueueItem, sub: string, id: string, onPick?: () => void) => {
      const why = c.queue.length >= 5 ? T.match.city.queueFull : itemBlock(s, c, item);
      return h('button.option', { id, class: why ? 'off' : '', onclick: () => { if (!mine) return; if (why) return toast(why); if (onPick) return onPick(); if (act({ type: 'queue', city: c.id, item })) refresh(); } },
        h('b', null, itemName(s, c, item)), h('i', null, why ?? `${itemCost(s, c, item)} · ${T.match.turns(turnsFor(item, ahead))}`), h('span', null, sub));
    };
    const known = (tech: string | null) => !tech || p.techs.includes(tech);
    const unitSub = (t: UnitType) => {
      const d = unitDefFor(p.race, t);
      const parts = [d.cls === 'civilian' ? (t === 'settler' ? T.match.city.settlerNote : T.match.city.builderNote) : T.match.city.unitLine(T.match.cls[d.cls], d.strength, d.ranged, d.move)];
      if (d.needs) for (const k of STRATEGICS) if (d.needs[k]) parts.push(`${d.needs[k]} ${RESOURCE_NAME[k].toLowerCase()}`);
      if (d.manaCost) parts.push(`${d.manaCost} ${T.match.mana.toLowerCase()}`);
      if (d.note) parts.push(d.note);
      return parts.join(' · ');
    };
    const units = (Object.keys(UNITS) as UnitType[]).filter((t) => raceCanTrain(p.race, t) && (known(UNITS[t].tech) || (t === 'drakerider' && p.race === 'drakkull')) && (!UNITS[t].hero || c.capital))
      .filter((t) => !(UNITS[t].upgradesTo && known(UNITS[UNITS[t].upgradesTo!].tech) && !itemBlock(s, c, { kind: 'unit', id: UNITS[t].upgradesTo! }) && UNITS[t].cls !== 'scout'));
    if (p.race === 'drakkull') kids.push(h('p.tip', { id: 'drake-tip' }, T.match.city.drakes(drakeCount(s, ME), drakeLimit(s, ME), within(s, c.x, c.y, 2).some((i) => s.tiles[i].terrain === 'mountain'), known('riding'))));
    kids.push(h('h4', null, T.match.city.units), h('div.options', null, units.map((t) => option({ kind: 'unit', id: t }, unitSub(t), `build-${t}`))));
    const wonders = [...WONDERS, GREAT_WORK].filter((w) => known(w.tech) && !wonderCity(s, w.id) && !c.queue.some((x) => x.kind === 'wonder' && x.id === w.id));
    if (wonders.length || c.wonders?.length) {
      kids.push(h('h4', null, T.match.city.wonders));
      if (c.wonders?.length) kids.push(h('p.muted', null, `${T.match.city.built}: ${c.wonders.map((id) => WONDER_BY_ID[id].name).join(', ')}`));
      if (wonders.length) kids.push(h('div.options', null, wonders.map((w) => option({ kind: 'wonder', id: w.id }, w.desc, `build-${w.id}`))));
    }
    if (p.techs.includes('trade')) {
      kids.push(h('h4', null, `${T.match.city.route} · ${T.match.realm.routeCount(routesOf(s, ME).length, routeCapacity(s, ME))}`));
      const r = routeFrom(s, c.id);
      if (r) {
        const ry = routeYield(s, r), to = cityById(s, r.to)!;
        kids.push(h('div.qrow', null, h('div.qname', null, h('b', null, T.match.city.routeTo(to.name)), h('span', null, ry.raided ? T.match.realm.raided : T.match.realm.routeYield(ry.gold, ry.lore, r.until))),
          h('button.mini', { id: 'end-route', disabled: !mine, onclick: () => { if (act({ type: 'unroute', from: c.id })) refresh(); } }, '✕')));
      } else {
        const targets = routeTargets(s, ME, c).map((t) => ({ t, y: routeYield(s, { owner: ME, from: c.id, to: t.id, toOwner: t.owner, until: 0 }) })).sort((a, b) => b.y.gold + b.y.lore - a.y.gold - a.y.lore).slice(0, 6);
        kids.push(targets.length ? h('div.options', null, targets.map(({ t, y }) => h('button.option', { id: `route-${t.id}`, onclick: () => { if (!mine) return; if (act({ type: 'route', from: c.id, to: t.id })) refresh(); } },
          h('b', null, t.name), h('i', null, `+${y.gold} gold${y.lore ? `, +${y.lore} lore` : ''}`), h('span', null, t.state ? `${STATE_KINDS[t.state.kind].name} city-state · +1 influence a turn` : raceName(t.owner)))))
          : h('p.note', null, T.match.city.noRoutes));
      }
    }
    const repairs = c.quarters.filter((q) => q.pillaged);
    if (repairs.length) kids.push(h('h4', null, T.match.city.repairs), h('div.options', null, repairs.map((q) => option({ kind: 'repair', id: q.type }, '', `repair-${q.type}`))));
    const limit = quarterLimit(s, c);
    const quarters = QUARTER_LIST.filter((q) => known(QUARTERS[q].tech) && !c.quarters.some((x) => x.type === q) && !c.queue.some((x) => x.kind === 'quarter' && x.id === q));
    kids.push(h('h4', null, `${T.match.city.quarters} · ${T.match.city.quarterLimit(c.quarters.length + c.queue.filter((x) => x.kind === 'quarter').length, limit)}`));
    if (c.quarters.length) kids.push(h('p.muted', null, `${T.match.city.built}: ${c.quarters.map((q) => QUARTERS[q.type].name + (q.pillaged ? ` (${T.match.pillaged})` : '')).join(', ')}`));
    kids.push(h('div.options', null, quarters.length ? quarters.map((q) => {
      const d = QUARTERS[q];
      const free = quarterSpots(s, c, q);
      const item: QueueItem = { kind: 'quarter', id: q, x: free.length ? free[0] % s.w : c.x, y: free.length ? Math.floor(free[0] / s.w) : c.y };
      const base = Object.entries(d.base).map(([k, v]) => `+${v} ${T.match.yieldName[k as YieldKey].toLowerCase()}`).join(', ') || T.match.city.garrisonNote;
      return option(item, `${base} · ${d.adjacency === 'none' ? T.match.city.noAdjacency : d.adjacency}`, `build-${q}`, () => {
        if (!free.length) return toast(T.match.city.noSpots);
        placing = { city: c.id, type: q }; casting = null;
        const keep = c.id;
        closeOverlay(); sel = { kind: 'city', id: keep }; centre(c.x, c.y);
        refresh();
      });
    }) : h('p.note', null, T.match.city.nothing)));
    const buildings = BUILDING_LIST.filter((b) => known(b.tech) && !c.buildings.includes(b.id) && !c.queue.some((x) => x.kind === 'building' && x.id === b.id));
    kids.push(h('h4', null, T.match.city.buildings));
    if (c.buildings.length) kids.push(h('p.muted', null, `${T.match.city.built}: ${c.buildings.map((b) => buildingDefFor(p.race, b).name).join(', ')}`));
    kids.push(h('div.options', null, buildings.length ? buildings.map((b) => option({ kind: 'building', id: b.id }, buildingDefFor(p.race, b.id).desc, `build-${b.id}`)) : h('p.note', null, T.match.city.nothing)));
    panel.replaceChildren(...kids);
    panel.scrollTop = scroll;
  }

  function openTech() {
    if (busy) return;
    casting = null;
    sfx.tap();
    const p = s.players[ME];
    const avail = new Set(availableTechs(s, ME));
    const per = Math.max(1, income(s, ME).lore);
    const plan = [p.research, ...p.path].filter(Boolean) as string[];
    const CW = 168, RH = 112, PAD = 8;
    // what this race gets that others do not, by the research that unlocks it
    const race = RACES[p.race];
    const own = new Map<string | null, { name: string; note: string }[]>();
    const mark = (tech: string | null, name: string, note: string) => { own.set(tech, [...(own.get(tech) ?? []), { name, note }]); };
    for (const k of Object.keys(race.units) as UnitType[]) mark(UNITS[k].tech, race.units[k]!.name, race.units[k]!.note);
    mark(BUILDINGS[race.building.replaces].tech, race.building.name, T.match.techReplaces(BUILDINGS[race.building.replaces].name, race.building.desc));
    const pos = new Map<string, { x: number; y: number }>();
    for (let tier = 1; tier <= 5; tier++) TECH_LIST.filter((t) => t.tier === tier).forEach((t, row) => pos.set(t.id, { x: (tier - 1) * CW + PAD, y: row * RH + 26 }));
    const ns = 'http://www.w3.org/2000/svg';
    const svg = document.createElementNS(ns, 'svg');
    svg.setAttribute('width', String(5 * CW + PAD)); svg.setAttribute('height', String(8 * RH + 30));
    svg.setAttribute('class', 'techlines');
    for (const t of TECH_LIST) for (const r of t.requires) {
      const a = pos.get(r)!, b = pos.get(t.id)!;
      const line = document.createElementNS(ns, 'path');
      const x1 = a.x + CW - 16, y1 = a.y + 31, x2 = b.x, y2 = b.y + 31;
      line.setAttribute('d', `M${x1} ${y1} C${x1 + 24} ${y1} ${x2 - 24} ${y2} ${x2} ${y2}`);
      line.setAttribute('class', plan.includes(t.id) && (p.techs.includes(r) || plan.includes(r)) ? 'plan' : p.techs.includes(t.id) ? 'done' : '');
      svg.append(line);
    }
    const nodes: Node[] = [svg];
    for (let tier = 1; tier <= 5; tier++) nodes.push(h('div.tier', { style: `left:${(tier - 1) * CW + PAD}px` }, T.match.tier(tier)));
    for (const t of TECH_LIST) {
      const known = p.techs.includes(t.id), cur = p.research === t.id, q = plan.indexOf(t.id), can = avail.has(t.id);
      const at = pos.get(t.id)!;
      const path = known ? [] : techPath(s, ME, t.id);
      const total = path.reduce((n, id) => n + techCost(id), 0) - (path[0] === p.research || !p.research ? p.lore : 0);
      const label = known ? T.match.known : cur ? `${T.match.researching} · ${T.match.turns(Math.max(1, Math.ceil((techCost(t.id) - p.lore) / per)))}`
        : q > 0 ? T.match.queued(q) : `${techCost(t.id)} · ${T.match.turns(Math.max(1, Math.ceil(total / per)))}`;
      nodes.push(h('button.tech', {
        class: known ? 'known' : cur ? 'current' : q > 0 ? 'queued' : can ? 'open' : 'locked', id: `tech-${t.id}`, style: `left:${at.x}px;top:${at.y}px;width:${CW - 16}px;height:${RH - 10}px`,
        onclick: () => { if (known) return; if (act({ type: 'research', tech: t.id })) { openTech(); refreshBars(); } },
      }, h('b', null, t.name), h('span', null, t.unlocks),
        (own.get(t.id) ?? []).map((o) => h('em', { title: o.note }, h('strong', null, `★ ${o.name}`), ` ${o.note}`)), h('i', null, label)));
    }
    show(h('div.panel.techs', null,
      h('div.panelhead', null, h('h2', null, T.match.techTitle), h('button.act', { id: 'close-tech', onclick: closeOverlay }, T.match.close)),
      h('p.muted', null, T.match.techProgress(p.lore, income(s, ME).lore)),
      h('p.techrace', { id: 'tech-race' }, h('strong', null, `★ ${T.match.techOwn(race.name)}`), own.get(null)?.length ? ` ${T.match.techStart(own.get(null)!.map((o) => `${o.name} (${o.note})`))}` : ''),
      h('div.techscroll', null, h('div.techtree', { style: `width:${5 * CW + PAD}px;height:${8 * RH + 30}px` }, nodes))));
  }
  function openSpells() {
    if (!myTurn()) return;
    sfx.tap();
    const p = s.players[ME];
    const left = Math.max(0, castsAllowed(s, ME) - p.casts);
    const rows = knownSpells(s, ME).map((d) => {
      const cost = spellCost(s, ME, d.id);
      const why = left <= 0 ? T.match.noCasts : p.mana < cost ? T.match.needMana(cost) : null;
      return h('button.option', { id: `spell-${d.id}`, class: why ? 'off' : '', onclick: () => {
        if (why) return toast(why);
        closeOverlay(); sel = null; pending = null; placing = null; casting = d.id;
        refresh();
        if (!casting) toast(T.match.noTargets);
      } }, h('b', null, d.name), h('i', null, why ?? T.match.manaCost(cost)), h('span', null, d.desc));
    });
    show(h('div.panel.menu', null,
      h('div.panelhead', null, h('h2', null, T.match.spellTitle), h('button.act', { id: 'close-spells', onclick: closeOverlay }, T.match.close)),
      h('p.muted', null, T.match.spellInfo(p.mana, left, castsAllowed(s, ME))),
      h('div.options.one', null, rows)));
  }
  function openRealm(keep = false) {
    if (busy) return;
    casting = null;
    if (!keep) sfx.tap();
    const old = overlay.querySelector('.panel.realm');
    const scroll = keep && old ? old.scrollTop : 0;
    const p = s.players[ME];
    const mine = myTurn();
    const R = T.match.realm;
    const go = (a: Action) => { if (!mine) return; if (act(a)) { refresh(); if (!s.over) openRealm(true); } };
    const opt = (id: string, name: string, tag: string, desc: string, why: string | null, a: Action) =>
      h('button.option', { id, class: why ? 'off' : '', onclick: () => { if (why) return toast(why); go(a); } }, h('b', null, name), h('i', null, tag), h('span', null, desc));
    const kids: (Node | null)[] = [h('div.panelhead', null, h('h2', null, R.title), h('button.act', { id: 'close-realm', onclick: () => { closeOverlay(); refresh(); } }, T.match.close))];
    // ways to win
    kids.push(h('h4', null, R.victory), h('p.muted', null, R.victoryInfo));
    const mineP = victoryProgress(s, ME);
    const rivalsP = s.players.filter((o) => o.id !== ME && o.alive).map((o) => ({ o, pr: victoryProgress(s, o.id) }));
    kids.push(h('div.wonderlist', { id: 'victories' }, EARLY_VICTORIES.map((k) => {
      const me = mineP[k];
      const lead = rivalsP.filter((x) => hasMet(s, ME, x.o.id)).sort((a, b) => b.pr[k].have - a.pr[k].have)[0];
      const need = k === 'conquest' && !me.open ? s.players.length : me.need;
      const show = me.open && lead && lead.pr[k].have > (k === 'conquest' ? 1 : 0);
      return h('p.log', null, h('b', null, R.kinds[k]), ` · ${R.goals[k](need)} · ${me.open ? R.youHave(me.have, me.need) : k === 'league' ? R.closedLeague : R.closed}${show ? ` · ${R.rivalHas(RACES[lead.o.race].name, lead.pr[k].have, lead.pr[k].need)}` : ''}`);
    })));
    // government
    kids.push(h('h4', null, `${R.government} · ${p.government ? GOVERNMENTS.find((g) => g.id === p.government)!.name : R.noGovernment}`));
    if (age(s) < GOVERNMENT_AGE) kids.push(h('p.muted', null, R.governLater));
    else {
      if (!keep) armedGov = null;
      // each government shows what it gives and what it costs; a change of government warns of turmoil and asks twice
      if (inTurmoil(s, ME)) kids.push(h('p.warn', { id: 'turmoil-now' }, R.turmoilNow(p.turmoilUntil!)));
      else if (p.government) kids.push(h('p.muted', { id: 'turmoil-warn' }, R.turmoilWarn(TURMOIL_TURNS)));
      kids.push(h('div.options', null, GOVERNMENTS.map((g) => {
        const now = p.government === g.id;
        const why = now ? R.current : governBlock(s, ME, g.id);
        const armed = armedGov === g.id && !why;
        return h('button.option', { id: `gov-${g.id}`, class: why ? 'off' : armed ? 'armed' : '', onclick: () => {
          if (why) return toast(why);
          if (!mine) return;
          if (bringsTurmoil(s, ME, g.id) && !armed) { armedGov = g.id; toast(R.turmoilWarn(TURMOIL_TURNS)); openRealm(true); return; }
          armedGov = null; go({ type: 'govern', government: g.id });
        } }, h('b', null, g.name), h('i', null, armed ? R.turmoilConfirm : why ?? ''), h('span', null, g.desc), h('span.cost', null, R.cost(g.cost)));
      })));
    }
    // policies: opposed pairs side by side; the one closed by a choice stays in view, struck out
    const left = policiesLeft(s, ME);
    kids.push(h('h4', null, R.policies), h('p.muted', null, left.length ? R.culture(Math.floor(p.culture), policyCost(p.policies.length), income(s, ME).culture) : R.allPolicies));
    kids.push(h('p.muted', null, R.pairs));
    kids.push(h('div.options.pairs', { id: 'policies' }, POLICIES.map((x) => {
      const opp = POLICIES.find((o) => o.id === policyOpposite(x.id))!;
      const has = p.policies.includes(x.id), closed = p.policies.includes(opp.id);
      const why = has ? R.adopted : closed ? R.closedBy(opp.name) : adoptBlock(s, ME, x.id);
      return h('button.option', { id: `policy-${x.id}`, class: has ? 'has' : closed ? 'off closed' : why ? 'off' : '', onclick: () => { if (why) return toast(why); go({ type: 'adopt', policy: x.id }); } },
        h('b', null, x.name), h('i', null, has ? R.adopted : closed ? R.closedBy(opp.name) : why ? '' : R.ready), h('span', null, x.desc), has || closed ? null : h('span.cost', null, R.closes(opp.name)));
    })));
    // rivals
    kids.push(h('h4', null, R.rivals));
    const others = s.players.filter((o) => o.id !== ME && o.alive);
    const met = others.filter((o) => hasMet(s, ME, o.id));
    if (!met.length) kids.push(h('p.muted', null, R.noRivals));
    for (const o of met) {
      const w = warOf(s, ME, o.id), tr = truceUntil(s, ME, o.id), offer = offerFrom(s, o.id, ME);
      const row: (Node | null)[] = [];
      if (offer) row.push(h('button.act.primary', { id: `accept-${o.id}`, onclick: () => go({ type: 'answer', player: o.id, accept: true }) }, R.accept), h('button.act', { id: `decline-${o.id}`, onclick: () => go({ type: 'answer', player: o.id, accept: false }) }, R.decline));
      else if (w) { const why = peaceBlock(s, ME, o.id); row.push(h('button.act', { id: `peace-${o.id}`, class: why ? 'off' : '', onclick: () => { if (why) return toast(why); go({ type: 'peace', player: o.id }); } }, R.offerPeace)); }
      else { const why = declareBlock(s, ME, o.id); row.push(why ? h('button.act.off', { id: `war-${o.id}`, onclick: () => toast(why) }, R.declare) : confirmButton('act.danger', R.declare, R.declareConfirm, () => go({ type: 'declareWar', player: o.id }), `war-${o.id}`)); }
      kids.push(h('div.rival', null, h('div.head', null, raceTag(o.id), h('span.muted', null, `${w ? R.war(s.turn - w.since) : tr ? R.truce(tr) : R.peace} · ${R.army(armyStrength(s, ME), armyStrength(s, o.id))}${offer ? ` · ${R.offered}` : ''}`)), h('div.row', null, row)));
      if (w) continue;
      // trade in gold and stockpiled resources
      const X = R.trade, good = (b: Bundle) => (b.kind === 'gold' ? X.gold(b.n) : X.res(b.n, RESOURCE_NAME[b.kind]));
      const deal = dealFrom(s, o.id, ME);
      if (deal) {
        const why = dealBlock(s, o.id, ME, true);
        kids.push(h('div.rival.deal', { id: `deal-${o.id}` }, h('p.tip.todo', null, X.offer(good(deal.give), good(deal.get))), h('div.row', null,
          h('button.act.primary', { id: `deal-yes-${o.id}`, class: why ? 'off' : '', onclick: () => { if (why) return toast(why); go({ type: 'deal', player: o.id, accept: true }); } }, X.accept),
          h('button.act', { id: `deal-no-${o.id}`, onclick: () => go({ type: 'deal', player: o.id, accept: false }) }, R.decline))));
      }
      if (!p.techs.includes('trade')) { kids.push(h('p.muted', null, X.needTrade)); continue; }
      const btns: Node[] = [];
      // what each side holds, earns and draws, so a trade can be judged
      const od = stockDraw(s, o.id), oi = stockIncome(s, o.id), md = stockDraw(s, ME), mi = stockIncome(s, ME);
      const dealt = STRATEGICS.filter((r) => tradeQuote(s, ME, o.id, 'buy', r) !== null);
      const part = (who: typeof p, inc: Record<string, number>, draw: Record<string, number>) => dealt.filter((r) => who.stock[r] || inc[r] || draw[r]).map((r) => X.stock(RESOURCE_NAME[r], who.stock[r], inc[r], draw[r] / SUPPLY_EVERY));
      const mineParts = part(p, mi, md), theirParts = part(o, oi, od);
      if (mineParts.length || theirParts.length) kids.push(h('p.muted', { id: `stocks-${o.id}` }, [mineParts.length ? X.stocks(X.you, mineParts) : '', theirParts.length ? X.stocks(X.they, theirParts) : ''].filter(Boolean).join(' — ')));
      for (const r of dealt) {
        const lot: Bundle = { kind: r, n: TRADE_LOT };
        const offerBtn = (id: string, a: Action, label: string) => { const why = canDo(s, a); btns.push(h('button.act', { id, class: why ? 'off' : '', onclick: () => { if (why) return toast(why); go(a); } }, label)); };
        if (o.stock[r] >= TRADE_LOT) { const g = tradeQuote(s, ME, o.id, 'buy', r)!; offerBtn(`buy-${r}-${o.id}`, { type: 'trade', player: o.id, give: { kind: 'gold', n: g }, get: lot }, X.buy(TRADE_LOT, RESOURCE_NAME[r], g)); }
        if (p.stock[r] >= TRADE_LOT) { const g = tradeQuote(s, ME, o.id, 'sell', r)!; if (g > 0) offerBtn(`sell-${r}-${o.id}`, { type: 'trade', player: o.id, give: lot, get: { kind: 'gold', n: g } }, X.sell(TRADE_LOT, RESOURCE_NAME[r], g)); }
      }
      kids.push(h('p.muted', null, `${X.title} · ${tradeLinked(s, ME, o.id) ? X.linked : X.unlinked}${btns.length ? '' : ` · ${X.nothing}`}`));
      if (btns.length) kids.push(h('div.row.trade', { id: `trade-${o.id}` }, btns));
    }
    if (others.length > met.length) kids.push(h('p.muted', null, R.unmet(others.length - met.length)));
    // city-states
    kids.push(h('h4', null, R.states));
    const states = cityStates(s).filter((c) => c.state!.met.includes(ME));
    if (!states.length) kids.push(h('p.muted', null, R.noStates));
    else kids.push(h('p.muted', null, R.thresholds(FRIEND_AT, ALLY_AT)));
    for (const c of states) {
      const k = STATE_KINDS[c.state!.kind];
      const st = standing(s, c, ME);
      const ally = s.players.find((o) => o.alive && standing(s, c, o.id) === 'ally');
      const why = giftBlock(s, ME, c);
      kids.push(h('div.rival', null,
        h('div.head', null, h('b', null, `${c.name} · ${k.name}`), h('span.muted', null, `${R.influence(c.state!.influence[ME])} · ${R.standing[st]}${st !== 'none' ? ` (${k[st]})` : ''}${ally && ally.id !== ME ? ` · ${R.allyOf(RACES[ally.race].name)}` : ''}`)),
        h('div.row', null,
          h('button.act', { id: `gift-${c.id}`, class: why ? 'off' : '', onclick: () => { if (why) return toast(why); go({ type: 'gift', city: c.id }); } }, R.gift(giftCost(age(s)), giftInfluence(s, ME))),
          h('button.act', { onclick: () => { closeOverlay(); centre(c.x, c.y); select({ kind: 'city', id: c.id }); } }, R.show))));
    }
    // trade routes
    const routes = routesOf(s, ME);
    kids.push(h('h4', null, `${R.routes} · ${R.routeCount(routes.length, routeCapacity(s, ME))}`), h('p.muted', null, R.routeHint));
    for (const r of routes) {
      const from = cityById(s, r.from)!, to = cityById(s, r.to)!, y = routeYield(s, r);
      kids.push(h('div.qrow', null, h('div.qname', null, h('b', null, R.routeLine(from.name, to.name)), h('span', null, y.raided ? R.raided : R.routeYield(y.gold, y.lore, r.until))),
        h('button.mini', { disabled: !mine, onclick: () => go({ type: 'unroute', from: r.from }) }, '✕')));
    }
    // wonders
    kids.push(h('h4', null, R.wonders), h('p.muted', null, R.fameEach(WONDER_FAME)));
    kids.push(h('div.wonderlist', null, WONDERS.map((w) => {
      const at = wonderCity(s, w.id);
      const seen = at && (at.owner === ME || p.explored[idx(s, at.x, at.y)]);
      return h('p.log', null, h('b', null, w.name), ` · ${w.desc} · ${at ? R.stands(seen ? at.name : '?', at.owner === ME ? R.yours : raceName(at.owner)) : p.techs.includes(w.tech) ? R.unbuilt : T.match.needs(TECHS[w.tech].name)}`);
    })));
    const panel = h('div.panel.menu.realm', null, kids);
    show(panel);
    panel.scrollTop = scroll;
  }
  function openNotes() {
    if (busy) return;
    casting = null;
    sfx.tap();
    const list = notes();
    const past = s.log.filter((l) => l.player === ME).slice(-120).reverse();
    show(h('div.panel.menu', null,
      h('div.panelhead', null, h('h2', null, T.match.notes), h('button.act', { id: 'close-notes', onclick: closeOverlay }, T.match.close)),
      list.length ? list.map((n, k) => h('button.wide', { id: `note-${k}`, onclick: () => { closeOverlay(); n.go(); } }, n.text)) : h('p.muted', null, T.match.noNotes),
      h('div.panelhead.sub', null, h('h4', null, T.match.history), past.length ? h('button.mini', { id: 'clear-history', onclick: () => { s.log = s.log.filter((l) => l.player !== ME); seenLog = s.log[s.log.length - 1] ?? null; save(); openNotes(); } }, T.match.clearHistory) : null),
      past.length ? h('div.history', { id: 'history' }, past.map((l) => h('p.log', { class: l.alert ? 'alert' : '', onclick: () => { if (l.x === undefined || l.y === undefined) return; closeOverlay(); centre(l.x, l.y); select({ kind: 'tile', i: idx(s, l.x, l.y) }); } },
        h('b', null, T.match.turnNo(l.turn)), ` ${l.text}`))) : h('p.muted', null, T.match.noHistory)));
  }
  /** A key to the pictures on the map. */
  function openKey() {
    const pic = (glyph: string, fill: string, square = false) => {
      const c = h('canvas.keypic') as HTMLCanvasElement; c.width = 52; c.height = 52;
      const g = c.getContext('2d')!; g.scale(2, 2); badge(g, 13, 13, glyph, fill, '#fff', square);
      return c;
    };
    const row = (c: Node, name: string, note: string) => h('div.keyrow', null, c, h('div', null, h('b', null, name), h('span', null, note)));
    const K = T.match.key, kids: Node[] = [];
    for (const kind of ['luxury', 'strategic', 'bonus'] as const) {
      kids.push(h('h4', null, K.heads[kind]), h('p.muted', null, K.kindNote[kind]));
      for (const r of Object.keys(RESOURCE_KIND) as (keyof typeof RESOURCE_KIND)[]) if (RESOURCE_KIND[r] === kind)
        kids.push(row(pic(r, RES_COLOR[kind]), RESOURCE_NAME[r], K.improve(IMPROVEMENTS[RESOURCE_IMPROVEMENT[r]].name)));
    }
    kids.push(h('h4', null, K.heads.improvement));
    for (const id of Object.keys(IMPROVEMENTS) as (keyof typeof IMPROVEMENTS)[]) kids.push(row(pic(id, '#8a6a3c', true), IMPROVEMENTS[id].name, K.yields(YIELDS.filter((k) => IMPROVEMENTS[id].yields[k]).map((k) => `+${IMPROVEMENTS[id].yields[k]} ${T.match.yieldName[k].toLowerCase()}`))));
    kids.push(h('h4', null, K.heads.place), row(pic('ruin', '#6e3b22'), K.ruin, T.match.ruinNote), row(pic('lair', '#6e3b22'), K.lair, T.match.lairNote));
    show(h('div.panel.menu', { id: 'key' }, h('div.panelhead', null, h('h2', null, K.title), h('button.act', { id: 'close-key', onclick: closeOverlay }, T.match.close)), ...kids));
  }
  function openMenu() {
    sfx.tap();
    const soundBtn = h('button.wide', { onclick: () => { const on = !host.profile.settings.sound; host.setSound(on); soundBtn.textContent = `${T.match.menu.sound}: ${on ? T.settings.on : T.settings.off}`; } },
      `${T.match.menu.sound}: ${host.profile.settings.sound ? T.settings.on : T.settings.off}`);
    const scores = s.players.map((pl) => h('div.score', null,
      h('span.dot', { style: `background:${RACES[pl.race].color}` }), h('span', null, `${RACES[pl.race].name}${pl.id === ME ? T.result.you : ''}${pl.alive ? '' : T.result.fallen}`), h('b', null, String(fame(s, pl.id)))));
    show(h('div.panel.menu', null,
      h('h2', null, T.match.turn(AGES[age(s)], s.turn)), h('div.scores', null, scores),
      h('p.note', null, RACES[s.players[ME].race].ruleText),
      h('button.wide.primary', { id: 'resume', onclick: closeOverlay }, T.match.menu.resume),
      soundBtn,
      h('button.wide', { id: 'map-key', onclick: () => openKey() }, T.match.key.title),
      h('button.wide', { id: 'save-exit', onclick: () => { save(true); destroy(); host.exit(false); } }, T.match.menu.exit),
      confirmButton('wide', T.match.menu.abandon, T.match.menu.abandonConfirm, () => { destroy(); host.exit(true); }),
      h('p.foot.keys', null, T.match.menu.keys)));
  }

  // ---------- start ----------
  const detach = attachCamera(canvas, cam, () => ({ w: s.w, h: s.h }), onTap, paint, () => !!stage);
  const onResize = () => resize();
  const onKey = (e: KeyboardEvent) => {
    if (!alive || e.repeat || e.metaKey || e.ctrlKey || e.altKey) return;
    const open = !overlay.classList.contains('hidden');
    if (e.key === 'Escape') { if (casting) { casting = null; refresh(); } else if (placing) { const id = placing.city; placing = null; openCity(id); } else if (open) { closeOverlay(); refresh(); } else select(null); }
    else if (open) return;
    else if (e.key === 'Enter') endTurn(e.shiftKey);
    else if (e.key === 'n' || e.key === 'N') selectNext(true);
    else if (e.key === 'r' || e.key === 'R') openTech();
    else if (e.key === 'f' || e.key === 'F') { const u = sel?.kind === 'unit' ? unitById(s, sel.id) : undefined; if (u && u.owner === ME && !u.asleep) sleepUnit(u, !isCivilian(u)); }
    else return;
    e.preventDefault();
  };
  const onHide = () => { if (alive && document.visibilityState === 'hidden') save(true); };
  window.addEventListener('resize', onResize);
  window.addEventListener('keydown', onKey);
  document.addEventListener('visibilitychange', onHide);
  function destroy() {
    alive = false; detach(); clearTimeout(saveTimer);
    window.removeEventListener('resize', onResize); window.removeEventListener('keydown', onKey); document.removeEventListener('visibilitychange', onHide);
    cancelAnimationFrame(raf); stage?.dispose();
  }

  resetAiMemo();
  cam.zoom = Math.min(1.1, Math.max(0.6, canvas.clientWidth / (7.5 * TILE)));
  const first = s.cities.find((c) => c.owner === ME && c.capital) ?? s.cities.find((c) => c.owner === ME) ?? s.units.find((u) => u.owner === ME);
  if (first) centre(first.x, first.y);
  resize();
  /** For tests: where the centre of tile (x, y), moved by (ox, oy) world pixels, is on the map canvas, in CSS pixels from its top-left. */
  const screen = (x: number, y: number, ox = 0, oy = 0) => {
    const c = tileCentre(x, y), wx = c.x + ox, wy = c.y + oy, vw = canvas.clientWidth, vh = canvas.clientHeight;
    if (stage) { const q = project(rig(cam, vw, vh), wx / TILE, 0, wy / TILE); return { x: q.x, y: q.y }; }
    return { x: vw / 2 + (wx - cam.x) * cam.zoom, y: vh / 2 + (wy - cam.y) * cam.zoom * TILT };
  };
  (window as any).__meridian = {
    state: s, tap: (x: number, y: number) => onTap(x, y, false), cam, spots: () => (spots ? [...spots.keys()] : []), refresh,
    centre: (x: number, y: number) => { centre(x, y); paint(); }, screen, moves: () => (moves ? [...moves.keys()] : []), three: !!stage,
  };
  if (s.players[s.current].ai) void runComputers(); else beginTurn();
  return destroy;
}
