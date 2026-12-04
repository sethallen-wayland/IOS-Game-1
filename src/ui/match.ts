import { aiNextAction, resetAiMemo } from '../ai/ai';
import {
  AGE_NAMES, age, applyAction, attackTargets, availableTechs, BUILDINGS, buildProblem, canSeeUnit, cityAt, cityById, cityYields,
  CIVS, fame, foundProblem, growthNeeded, idx, IMPROVEMENT_COST, IMPROVEMENTS, improveProblem, income, isMilitary, maxMoves,
  NEUTRAL, previewAttack, reachable, roadCost, roadProblem, TECH_LIST, TECHS, techCost, tileOwner, tileYield, trainProblem,
  unitById, unitDef, unitDefFor, UNITS, visibleTiles,
  type Action, type Building, type City, type State, type Unit, type UnitType,
} from '../engine';
import { TUTORIAL_DONE, type Profile } from '../profile';
import { attachCamera } from './camera';
import { confirmButton, h, sleep } from './dom';
import { draw, TILE, type Camera, type Effect, type View } from './render';
import { sfx } from './sound';
import { T } from './strings';

type Sel = { kind: 'unit'; id: number } | { kind: 'city'; id: number } | { kind: 'tile'; x: number; y: number } | null;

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
const TRAIN_ORDER: UnitType[] = ['warrior', 'settler', 'archer', 'spearman', 'horseman', 'swordsman', 'catapult', 'knight', 'warship'];
const BUILD_ORDER: Building[] = ['granary', 'library', 'market', 'walls', 'harbour'];

export function mountMatch(root: HTMLElement, s: State, host: MatchHost): () => void {
  const canvas = h('canvas.map');
  const ctx = canvas.getContext('2d')!;
  const elTurn = h('div.turn'), elGold = h('b'), elGoldInc = h('i'), elKnow = h('b'), elKnowInc = h('i'), elFame = h('b');
  const elHint = h('div.hint'), elSheet = h('div.sheet'), elToast = h('div.toast'), elBanner = h('div.banner');
  const btnTech = h('button.bar.techbtn', { id: 'tech', onclick: () => openTech() });
  const btnNext = h('button.bar', { onclick: () => { sfx.tap(); selectNext(true); } }, T.match.next);
  const btnEnd = h('button.bar.primary', { id: 'end-turn', onclick: () => endTurn() }, T.match.endTurn);
  const overlay = h('div.overlay.hidden');
  const stat = (label: string, value: HTMLElement, inc?: HTMLElement) => h('div.stat', null, h('span', null, label), h('div', null, value, inc));
  root.replaceChildren(
    h('div.match', null,
      canvas,
      h('div.topbar', null, elTurn, stat(T.match.gold, elGold, elGoldInc), stat(T.match.knowledge, elKnow, elKnowInc), stat(T.match.fame, elFame),
        h('button.icon', { 'aria-label': 'Menu', id: 'menu', onclick: () => openMenu() }, h('span'), h('span'), h('span'))),
      elHint, elBanner, elToast,
      h('div.bottom', null, elSheet, h('div.bottombar', null, btnTech, btnNext, btnEnd)),
      overlay,
    ),
  );

  let sel: Sel = null;
  let pending: number | null = null;
  let moves: Map<number, number> | null = null;
  let targets = new Set<number>();
  let vis = visibleTiles(s, ME);
  let busy = false, skipAI = false, endArmed = false, alive = true, raf = 0, toastTimer = 0;
  const skipped = new Set<number>();
  const effects: Effect[] = [];
  const cam: Camera = { x: 0, y: 0, zoom: 1 };
  const view = (): View => ({
    cam, width: canvas.clientWidth, height: canvas.clientHeight, player: ME, vis,
    selected: selTile(), moves, targets, pending, effects, now: performance.now(),
  });

  function selTile(): { x: number; y: number } | null {
    if (!sel) return null;
    if (sel.kind === 'tile') return sel;
    const o = sel.kind === 'unit' ? unitById(s, sel.id) : cityById(s, sel.id);
    return o ? { x: o.x, y: o.y } : null;
  }
  function resize() {
    const dpr = Math.min(3, window.devicePixelRatio || 1);
    canvas.width = Math.round(canvas.clientWidth * dpr);
    canvas.height = Math.round(canvas.clientHeight * dpr);
    paint();
  }
  function paint() {
    if (raf) return;
    raf = requestAnimationFrame(() => {
      raf = 0;
      if (!alive) return;
      const now = performance.now();
      for (let i = effects.length - 1; i >= 0; i--) if (now - effects[i].t0 > 900) effects.splice(i, 1);
      draw(ctx, s, view());
      if (effects.length || targets.size) paint();
    });
  }
  function centre(x: number, y: number) { cam.x = x * TILE + TILE / 2; cam.y = y * TILE + TILE / 2 + 40 / cam.zoom; }
  function toast(text: string) {
    elToast.textContent = text; elToast.classList.add('show');
    clearTimeout(toastTimer);
    toastTimer = window.setTimeout(() => elToast.classList.remove('show'), 2200);
  }
  function tutorial(step: number) {
    if (host.profile.tutorial === step) { host.profile.tutorial = step >= 4 ? TUTORIAL_DONE : step + 1; host.saveProfile(); }
  }

  // ---------- actions ----------
  function act(a: Action): boolean {
    if (busy || s.over || !alive || s.current !== ME) return false;
    let before: { a?: Unit; d?: Unit; ahp?: number; dhp?: number } = {};
    if (a.type === 'attack') {
      const au = unitById(s, a.unit), du = unitById(s, a.target);
      before = { a: au && { ...au }, d: du && { ...du }, ahp: au?.hp, dhp: du?.hp };
    }
    const techs = s.players[ME].techs.length;
    try { applyAction(s, a); } catch (e) { toast(String((e as Error).message).replace(/^Illegal action \w+: /, '')); return false; }
    if (a.type === 'attack') showDamage(before, a);
    switch (a.type) {
      case 'move': sfx.move(); tutorial(0); break;
      case 'attack': sfx.attack(); break;
      case 'research': sfx.tap(); tutorial(1); break;
      case 'train': sfx.build(); tutorial(2); break;
      case 'improve': sfx.build(); tutorial(3); break;
      case 'found': case 'build': case 'road': sfx.build(); break;
    }
    if (s.players[ME].techs.length > techs) sfx.learn();
    endArmed = false;
    host.saveMatch(s);
    return true;
  }
  function showDamage(b: { a?: Unit; d?: Unit; ahp?: number; dhp?: number }, a: { unit: number; target: number }) {
    const now = performance.now();
    if (b.d) { const d = unitById(s, a.target); effects.push({ x: b.d.x, y: b.d.y, text: `-${(b.dhp ?? 0) - Math.max(0, d?.hp ?? 0)}`, color: '#b3261e', t0: now }); }
    if (b.a) { const u = unitById(s, a.unit); const lost = (b.ahp ?? 0) - Math.max(0, u?.hp ?? 0); if (lost > 0) effects.push({ x: b.a.x, y: b.a.y, text: `-${lost}`, color: '#7a4a12', t0: now + 120 }); }
  }

  function select(next: Sel) {
    sel = next; pending = null;
    refresh();
  }
  function selectNext(pan: boolean) {
    const mine = s.units.filter((u) => u.owner === ME && !skipped.has(u.id) && (u.moves > 0 || attackTargets(s, u).length > 0));
    if (!mine.length) { select(null); return; }
    const cur = sel?.kind === 'unit' ? mine.findIndex((u) => u.id === (sel as any).id) : -1;
    const u = mine[(cur + 1) % mine.length];
    if (pan) centre(u.x, u.y);
    select({ kind: 'unit', id: u.id });
  }
  function canStillAct(): number {
    return s.units.filter((u) => u.owner === ME && !skipped.has(u.id) && u.moves > 0).length;
  }

  function onTap(tx: number, ty: number) {
    if (busy || s.over) return;
    if (tx < 0 || ty < 0 || tx >= s.w || ty >= s.h) { select(null); return; }
    const i = idx(s, tx, ty);
    const unitHere = s.units.find((u) => u.x === tx && u.y === ty && canSeeUnit(s, ME, u, vis));
    if (sel?.kind === 'unit') {
      const u = unitById(s, sel.id);
      if (u && u.owner === ME) {
        if (unitHere && targets.has(unitHere.id)) {
          if (pending === unitHere.id) { doAttack(u, unitHere); return; }
          pending = unitHere.id; sfx.tap(); refresh(); return;
        }
        if (moves?.has(i)) {
          if (act({ type: 'move', unit: u.id, x: tx, y: ty })) { pending = null; refresh(); }
          return;
        }
      }
    }
    sfx.tap();
    const explored = !!s.players[ME].explored[i];
    const cityHere = explored ? cityAt(s, tx, ty) : undefined;
    const opts: Exclude<Sel, null>[] = [];
    if (unitHere) opts.push({ kind: 'unit', id: unitHere.id });
    if (cityHere) opts.push({ kind: 'city', id: cityHere.id });
    opts.push({ kind: 'tile', x: tx, y: ty });
    const st = selTile();
    let at = -1;
    if (st && st.x === tx && st.y === ty && sel) at = opts.findIndex((o) => o.kind === sel!.kind);
    select(opts[(at + 1) % opts.length]);
  }
  function doAttack(u: Unit, d: Unit) {
    if (act({ type: 'attack', unit: u.id, target: d.id })) {
      pending = null;
      if (!unitById(s, u.id)) sel = null;
      afterAction();
    }
  }
  function afterAction() {
    if (s.over || !s.players[ME].alive) { refresh(); finish(); return; }
    refresh();
  }

  function endTurn() {
    if (busy || s.over || !alive || s.current !== ME) return;
    const n = canStillAct();
    if (n > 0 && !endArmed) { endArmed = true; sfx.tap(); refreshBars(); return; }
    endArmed = false;
    tutorial(4);
    sel = null; pending = null;
    try { applyAction(s, { type: 'endTurn' }); } catch (e) { toast((e as Error).message); return; }
    sfx.turn();
    host.saveMatch(s);
    void runComputers();
  }

  async function runComputers() {
    busy = true; skipAI = false;
    refresh();
    while (alive && !s.over && s.players[ME].alive && s.players[s.current].ai) {
      const pid = s.current, turn = s.turn;
      elBanner.replaceChildren(h('span', null, T.match.thinking(CIVS[s.players[pid].civ].name)), h('button', { onclick: () => { skipAI = true; } }, T.match.skip));
      elBanner.classList.add('show');
      for (let guard = 0; guard < 600 && alive && !s.over && s.current === pid && s.turn === turn; guard++) {
        const a = aiNextAction(s);
        let seen = false;
        let before: any = {};
        if (a.type === 'move') { const u = unitById(s, a.unit)!; seen = !!vis[idx(s, u.x, u.y)] || !!vis[idx(s, a.x, a.y)]; }
        if (a.type === 'attack') {
          const au = unitById(s, a.unit)!, du = unitById(s, a.target)!;
          seen = !!vis[idx(s, au.x, au.y)] || !!vis[idx(s, du.x, du.y)];
          before = { a: { ...au }, d: { ...du }, ahp: au.hp, dhp: du.hp };
        }
        applyAction(s, a);
        if (seen && !skipAI) {
          vis = visibleTiles(s, ME);
          if (a.type === 'attack') { showDamage(before, a); sfx.attack(); }
          paint();
          await sleep(host.profile.settings.fast ? 70 : a.type === 'attack' ? 420 : 200);
        }
      }
      if (alive) host.saveMatch(s);
    }
    elBanner.classList.remove('show');
    busy = false;
    if (!alive) return;
    if (s.over || !s.players[ME].alive) { refresh(); finish(); return; }
    beginTurn();
  }
  function beginTurn() {
    skipped.clear(); endArmed = false;
    const last = s.log.filter((l) => l.turn >= s.turn - 1).slice(-1)[0];
    if (last && s.turn > 1) toast(last.text);
    selectNext(false);
    refresh();
  }
  function finish() {
    if (!alive) return;
    alive = false;
    setTimeout(() => host.finished(s), 700);
    draw(ctx, s, view());
  }

  // ---------- drawing the interface ----------
  function refresh() {
    vis = visibleTiles(s, ME);
    moves = null; targets = new Set();
    if (sel?.kind === 'unit') {
      const u = unitById(s, sel.id);
      if (!u || !canSeeUnit(s, ME, u, vis)) sel = null;
      else if (u.owner === ME && !busy && s.current === ME) {
        moves = reachable(s, u);
        targets = new Set(attackTargets(s, u).map((d) => d.id));
      }
    }
    if (sel?.kind === 'city' && !cityById(s, sel.id)) sel = null;
    if (pending !== null && !targets.has(pending)) pending = null;
    refreshBars();
    renderSheet();
    paint();
  }
  function refreshBars() {
    const p = s.players[ME];
    const inc = income(s, ME);
    elTurn.textContent = T.match.turn(AGE_NAMES[age(s)], s.turn);
    elGold.textContent = String(p.gold); elGoldInc.textContent = `${inc.gold >= 0 ? '+' : ''}${inc.gold}`;
    elKnow.textContent = String(p.knowledge); elKnowInc.textContent = `+${inc.knowledge}`;
    elFame.textContent = String(fame(s, ME));
    const needsTech = !p.research && availableTechs(s, ME).length > 0;
    btnTech.replaceChildren(h('span', null, T.match.tech), h('b', null, p.research ? `${TECHS[p.research].name} ${p.knowledge}/${techCost(p.research)}` : needsTech ? T.match.chooseTech : T.match.techNone));
    btnTech.classList.toggle('nudge', needsTech);
    const n = canStillAct();
    btnEnd.textContent = endArmed ? T.match.endTurnConfirm(n) : T.match.endTurn;
    btnEnd.classList.toggle('armed', endArmed);
    btnEnd.disabled = btnNext.disabled = btnTech.disabled = busy;
    const step = host.profile.tutorial;
    if (step < T.tutorial.length && !busy) {
      elHint.replaceChildren(h('span', null, T.tutorial[step]), h('button', { 'aria-label': 'Dismiss', onclick: () => { host.profile.tutorial = TUTORIAL_DONE; host.saveProfile(); refreshBars(); } }, '×'));
      elHint.classList.add('show');
    } else elHint.classList.remove('show');
  }

  const chip = (label: string, sub: string, problem: string | null, run: () => void, id?: string) =>
    h('button.chip', { class: problem ? 'off' : '', id, onclick: () => (problem ? toast(problem) : run()) }, h('b', null, label), h('span', null, sub));

  function renderSheet() {
    const kids: (Node | string)[] = [];
    const p = s.players[ME];
    const myTurn = !busy && s.current === ME && !s.over;
    if (!sel) {
      const last = s.log.slice(-2).map((l) => h('p.log', null, l.text));
      kids.push(h('p.muted', null, T.match.idle), ...last);
    } else if (sel.kind === 'unit') {
      const u = unitById(s, sel.id)!;
      const d = unitDef(s, u);
      const civ = u.owner === NEUTRAL ? null : CIVS[s.players[u.owner].civ];
      const str = d.ranged > 0 ? `${d.strength} · ${T.match.ranged(d.ranged, d.range)}` : String(d.strength);
      kids.push(h('div.head', null, h('h3', null, d.name), h('span.tag', { style: `background:${civ ? civ.color : '#8a8170'};color:${civ ? civ.ink : '#fff'}` }, civ ? civ.name : T.match.freeTown)));
      kids.push(h('p.stats', null, `${T.match.hp} ${u.hp} · ${T.match.strength} ${str}${u.owner === ME ? ` · ${T.match.moves} ${u.moves}/${maxMoves(s, u)}` : ''}`));
      if (u.owner === ME && myTurn) {
        const c = cityAt(s, u.x, u.y);
        if (c && c.owner !== ME && isMilitary(s, u)) kids.push(h('p.note', null, T.match.underAttack));
        if (pending !== null) {
          const t = unitById(s, pending)!;
          const pv = previewAttack(s, u, t);
          kids.push(h('p.preview', null, `${unitDef(s, t).name}: ${T.match.preview(pv.toDefender, pv.toAttacker)}${pv.kills ? ` · ${T.match.kills}` : ''}${pv.dies ? ` · ${T.match.dies}` : ''}`));
          kids.push(h('div.row', null,
            h('button.act.danger', { id: 'confirm-attack', onclick: () => doAttack(u, t) }, T.match.attack),
            h('button.act', { onclick: () => { pending = null; refresh(); } }, T.match.cancel)));
        } else {
          const row: Node[] = [];
          if (u.type === 'settler') {
            const prob = foundProblem(s, u);
            row.push(h('button.act.primary', { class: prob ? 'off' : '', id: 'found-city', onclick: () => { if (prob) return toast(prob); if (act({ type: 'found', unit: u.id })) { const c2 = cityAt(s, u.x, u.y); sel = c2 ? { kind: 'city', id: c2.id } : null; refresh(); } } }, T.match.found));
          }
          if (u.moves > 0) row.push(h('button.act', { onclick: () => { skipped.add(u.id); sfx.tap(); selectNext(true); } }, T.match.skipUnit));
          else if (!u.attacked && !u.moved) kids.push(h('p.note', null, T.match.ready));
          row.push(confirmButton('act', T.match.disband, T.match.disbandConfirm, () => { if (act({ type: 'disband', unit: u.id })) select(null); }));
          kids.push(h('div.row', null, row));
        }
      }
    } else if (sel.kind === 'city') {
      const c = cityById(s, sel.id)!;
      const civ = c.owner === NEUTRAL ? null : CIVS[s.players[c.owner].civ];
      kids.push(h('div.head', null, h('h3', null, c.name),
        h('span.tag', { style: `background:${civ ? civ.color : '#8a8170'};color:${civ ? civ.ink : '#fff'}` }, `${civ ? civ.name : T.match.freeTown} · ${T.match.size} ${c.size}`)));
      if (c.owner === ME) {
        const y = cityYields(s, c);
        kids.push(h('p.stats', null, `${T.match.food(c.food, growthNeeded(c), y.food - c.size)} · ${T.match.yields(y.gold, y.knowledge)}`));
        if (c.buildings.length) kids.push(h('p.muted', null, c.buildings.map((b) => BUILDINGS[b].name).join(' · ')));
        if (myTurn) {
          const train = TRAIN_ORDER.filter((t) => { const d = UNITS[t]; return !d.tech || p.techs.includes(d.tech); })
            .map((t) => { const d = unitDefFor(p.civ, t); return chip(d.name, `${d.cost}`, trainProblem(s, c, t), () => { if (act({ type: 'train', city: c.id, unit: t })) refresh(); }, `train-${t}`); });
          kids.push(h('div.strip', null, h('em', null, T.match.train), train));
          const build = BUILD_ORDER.filter((b) => !c.buildings.includes(b) && p.techs.includes(BUILDINGS[b].tech))
            .map((b) => chip(BUILDINGS[b].name, `${BUILDINGS[b].cost} · ${BUILDINGS[b].effect}`, buildProblem(s, c, b), () => { if (act({ type: 'build', city: c.id, building: b })) refresh(); }));
          kids.push(h('div.strip', null, h('em', null, T.match.build), build.length ? build : h('span.muted', null, T.match.nothingToBuild)));
        }
      } else if (c.capitalOf !== undefined) kids.push(h('p.muted', null, T.match.capital));
    } else {
      const i = idx(s, sel.x, sel.y);
      if (!p.explored[i]) kids.push(h('p.muted', null, T.match.unexplored));
      else {
        const t = s.tiles[i];
        const y = tileYield(s, ME, t);
        kids.push(h('div.head', null, h('h3', null, `${T.match.terrain[t.terrain]}${t.resource ? ` · ${T.match.resource[t.resource]}` : ''}`)));
        kids.push(h('p.stats', null, `${T.match.tileYield(y.food, y.gold)}${t.improvement ? ` · ${IMPROVEMENTS[t.resource!].name}` : ''}${t.road ? ' · Road' : ''}`));
        if (myTurn && tileOwner(s, t) === ME && !cityAt(s, sel.x, sel.y)) {
          const row: Node[] = [];
          const { x, y: ty } = sel;
          if (t.resource && !t.improvement) {
            const imp = IMPROVEMENTS[t.resource];
            row.push(chip(imp.name, `${IMPROVEMENT_COST} · +${imp.food ? `${imp.food} food` : ''}${imp.food && imp.gold ? ' ' : ''}${imp.gold ? `${imp.gold} gold` : ''}`, improveProblem(s, ME, x, ty), () => { if (act({ type: 'improve', x, y: ty })) refresh(); }, 'improve'));
          }
          if (!t.road && (t.terrain === 'plains' || t.terrain === 'forest' || t.terrain === 'hills'))
            row.push(chip('Road', roadCost(s, ME) ? `${roadCost(s, ME)} · half move cost` : 'free', roadProblem(s, ME, x, ty), () => { if (act({ type: 'road', x, y: ty })) refresh(); }));
          if (row.length) kids.push(h('div.strip', null, row));
        }
      }
    }
    elSheet.replaceChildren(...kids);
  }

  // ---------- overlays ----------
  function closeOverlay() { overlay.classList.add('hidden'); overlay.replaceChildren(); }
  function openTech() {
    if (busy) return;
    sfx.tap();
    const p = s.players[ME];
    const avail = new Set(availableTechs(s, ME));
    const rows: Node[] = [];
    const branches = [...new Set(TECH_LIST.map((t) => t.branch))];
    for (const b of branches) {
      rows.push(h('div.branch', null, b));
      for (const t of TECH_LIST.filter((x) => x.branch === b)) {
        const known = p.techs.includes(t.id), cur = p.research === t.id, can = avail.has(t.id);
        let why = '';
        if (!known && !can) why = t.tier > age(s) + 1 ? T.match.opensIn(AGE_NAMES[t.tier - 1]) : t.requires ? T.match.needs(TECHS[t.requires].name) : '';
        rows.push(h('button.tech', {
          class: known ? 'known' : cur ? 'current' : can ? 'open' : 'locked', id: `tech-${t.id}`,
          onclick: () => { if (known) return; if (!can) return toast(why); if (act({ type: 'research', tech: t.id })) { closeOverlay(); refresh(); } },
        }, h('b', null, t.name), h('span', null, t.unlocks), h('i', null, known ? T.match.known : cur ? `${T.match.researching} ${p.knowledge}/${techCost(t.id)}` : can ? `${techCost(t.id)}` : why)));
      }
    }
    overlay.replaceChildren(h('div.panel.techs', null,
      h('div.panelhead', null, h('h2', null, T.match.techTitle), h('button.act', { id: 'close-tech', onclick: closeOverlay }, T.match.close)),
      h('p.muted', null, T.match.techProgress(p.knowledge, income(s, ME).knowledge)),
      h('div.ages', null, h('span'), ...AGE_NAMES.map((a, i) => h('span', { class: i === age(s) ? 'now' : '' }, a))),
      h('div.techgrid', null, rows)));
    overlay.classList.remove('hidden');
  }
  function openMenu() {
    sfx.tap();
    const soundBtn = h('button.wide', { onclick: () => { const on = !host.profile.settings.sound; host.setSound(on); soundBtn.textContent = `${T.match.menu.sound}: ${on ? T.settings.on : T.settings.off}`; } },
      `${T.match.menu.sound}: ${host.profile.settings.sound ? T.settings.on : T.settings.off}`);
    const scores = s.players.map((pl) => h('div.score', null,
      h('span.dot', { style: `background:${CIVS[pl.civ].color}` }), h('span', null, `${CIVS[pl.civ].name}${pl.id === ME ? ' (you)' : ''}${pl.alive ? '' : ' — fallen'}`), h('b', null, String(fame(s, pl.id)))));
    overlay.replaceChildren(h('div.panel.menu', null,
      h('h2', null, T.match.turn(AGE_NAMES[age(s)], s.turn)), h('div.scores', null, scores),
      h('button.wide.primary', { onclick: closeOverlay }, T.match.menu.resume),
      soundBtn,
      h('button.wide', { id: 'save-exit', onclick: () => { host.saveMatch(s); destroy(); host.exit(false); } }, T.match.menu.exit),
      confirmButton('wide', T.match.menu.abandon, T.match.menu.abandonConfirm, () => { destroy(); host.exit(true); })));
    overlay.classList.remove('hidden');
  }

  // ---------- start ----------
  const detach = attachCamera(canvas, cam, () => ({ w: s.w, h: s.h }), onTap, paint);
  const onResize = () => resize();
  window.addEventListener('resize', onResize);
  function destroy() { alive = false; detach(); window.removeEventListener('resize', onResize); cancelAnimationFrame(raf); }

  resetAiMemo();
  cam.zoom = Math.min(1.25, Math.max(0.55, canvas.clientWidth / (6.6 * TILE)));
  const home = s.cities.find((c) => c.capitalOf === ME) ?? s.cities.find((c) => c.owner === ME);
  if (home) centre(home.x, home.y);
  resize();
  (window as any).__meridian = { state: s, tap: onTap, cam };
  if (s.players[s.current].ai) void runComputers(); else beginTurn();
  return destroy;
}
