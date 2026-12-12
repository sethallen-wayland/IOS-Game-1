import { startNative } from './native';
import {
  RACE_LIST, RACES, createGame, fame, fameBreakdown, hashSeed, MAP_SIZES,
  type RaceId, type UnitType, type Difficulty, type MapSize, type State,
} from '../engine';
import { createWebAds } from '../platform/ads';
import { browserStorage } from '../platform/storage';
import { BUNDLE_ID, CATALOGUE, raceProductId, createWebStore, type Product } from '../platform/store';
import {
  adsRemoved, canPlay, clearMatch, currentStreak, dailyChallenge, defaultProfile, isUnlocked, loadMatch, loadProfile, localDate,
  recordResult, saveMatch, saveProfile, stars, totalStars,
} from '../profile';
import { confirmButton, h } from './dom';
import { mountMatch } from './match';
import { tokenCanvas } from './render';
import { setSound, sfx } from './sound';
import { T } from './strings';
import './style.css';

const root = document.getElementById('app')!;
const kv = browserStorage();
let profile = loadProfile(kv);
setSound(profile.settings.sound);
const persist = () => saveProfile(kv, profile);
const fastTest = () => !!(window as any).__meridianFast;

// ---------- stand-in purchase sheet and ad placeholder ----------
function modal(...kids: Node[]): { el: HTMLElement; close(): void } {
  const el = h('div.overlay', null, h('div.panel.modal', null, kids));
  document.body.append(el);
  return { el, close: () => el.remove() };
}
function confirmPurchase(product: Product): Promise<boolean> {
  return new Promise((resolve) => {
    const m = modal(
      h('p.testflag', null, T.shop.testTitle),
      h('h2', null, product.title), h('p.price', null, product.price), h('p.muted', null, T.shop.testBody),
      h('button.wide.primary', { id: 'purchase-confirm', onclick: () => { m.close(); resolve(true); } }, T.shop.confirm),
      h('button.wide', { id: 'purchase-cancel', onclick: () => { m.close(); resolve(false); } }, T.shop.cancel),
    );
  });
}
function showAd(kind: 'rewarded' | 'interstitial'): Promise<boolean> {
  return new Promise((resolve) => {
    let left = fastTest() ? 1 : 5;
    const count = h('p.count', null, '');
    const m = modal(h('p.testflag', null, T.shop.adTitle), h('div.adbox', null, T.shop.adBody), count);
    const tick = () => {
      if (left <= 0) { m.close(); resolve(true); return; }
      count.textContent = kind === 'rewarded' ? T.shop.adWait(left) : T.shop.adClose(left);
      left--;
      setTimeout(tick, fastTest() ? 150 : 1000);
    };
    tick();
  });
}
const store = createWebStore({ load: () => profile.owned, save: (o) => { profile.owned = o; persist(); }, confirm: confirmPurchase });
const ads = createWebAds(showAd);

function flash(text: string) {
  const el = h('div.toast.show.global', null, text);
  document.body.append(el);
  setTimeout(() => el.remove(), 2200);
}
const page = (cls: string, ...kids: (Node | null | false)[]) => { root.replaceChildren(h(`div.page.${cls}` as 'div', null, kids.filter(Boolean) as Node[])); window.scrollTo(0, 0); };
const header = (title: string, back: () => void) => h('div.pagehead', null, h('button.back', { id: 'back', onclick: () => { sfx.tap(); back(); } }, '‹'), h('h2', null, title));
const starRow = (n: number) => h('span.stars', null, ...[0, 1, 2].map((i) => h('span', { class: i < n ? 'on' : '' }, '★')));

// ---------- home ----------
function home() {
  const saved = loadMatch(kv);
  const today = localDate();
  const daily = dailyChallenge(today);
  const streak = currentStreak(profile, today);
  const best = profile.daily.bestDate === today ? profile.daily.best : null;
  let dailyArmed = false;
  const big = (id: string, label: string, sub: string | null, run: () => void, cls = '') =>
    h('button.menu', { id, class: cls, onclick: () => { sfx.tap(); run(); } }, h('b', null, label), sub ? h('span', null, sub) : null);
  page('home',
    h('div.hero', null, h('div.compass', null, compass()), h('h1', null, T.title), h('p', null, T.tagline)),
    h('div.menus', null,
      saved && big('continue', T.home.continue, T.home.continueSub(RACES[saved.players[0].race].name, saved.turn), () => play(saved), 'primary'),
      big('new-game', T.home.newGame, null, () => newGame(), saved ? '' : 'primary'),
      big('daily', T.home.daily, T.home.dailySub(RACES[daily.race].name, streak, best), () => {
        if (saved && saved.tag === daily.tag) return play(saved);
        if (saved && !dailyArmed) {
          dailyArmed = true;
          document.querySelector('#daily span')!.textContent = T.home.dailyReplace;
          return;
        }
        startDaily();
      }),
      big('civs', T.home.races, T.home.stars(totalStars(profile), RACE_LIST.length * 3), () => civs()),
      big('settings', T.home.settings, null, () => settings()),
    ),
    h('p.foot', null, T.preview),
  );
}
function compass(): SVGElement {
  const ns = 'http://www.w3.org/2000/svg';
  const svg = document.createElementNS(ns, 'svg');
  svg.setAttribute('viewBox', '-50 -50 100 100');
  svg.innerHTML = `<circle r="44" fill="none" stroke="#e8bd58" stroke-width="2"/><circle r="36" fill="none" stroke="#e8bd58" stroke-width="1" stroke-dasharray="2 4"/>
  <path d="M0-42 8 0 0 42-8 0Z" fill="#b23a3a" stroke="#e8bd58" stroke-width="1.5"/><path d="M-42 0 0-8 42 0 0 8Z" fill="#f2ead6" stroke="#e8bd58" stroke-width="1.5"/>
  <path d="M0-42 0 42" stroke="#e8bd58" stroke-width="1"/><circle r="4" fill="#e8bd58"/>`;
  return svg;
}

// ---------- new game ----------
const emblem = (r: RaceId): UnitType => Object.keys(RACES[r].units)[0] as UnitType;
function raceInfo(r: RaceId): Node[] {
  const d = RACES[r];
  return [
    h('p', null, h('b', null, `${T.races.rule}: `), d.ruleText),
    h('p.muted', null, `${T.races.units}: ${Object.values(d.units).map((u) => `${u!.name} — ${u!.note}`).join('; ')}`),
    h('p.muted', null, `${T.races.building}: ${d.building.name} — ${d.building.desc}`),
  ];
}
function opponents(seed: number, mine: RaceId, n: number): RaceId[] {
  const pool = RACE_LIST.filter((c) => c !== mine);
  const out: RaceId[] = [];
  let x = seed >>> 0;
  while (out.length < n) { x = (Math.imul(x ^ (x >>> 15), 2246822507) + 0x9e3779b9) >>> 0; out.push(pool.splice(x % pool.length, 1)[0]); }
  return out;
}
function begin(civ: RaceId, size: MapSize, difficulty: Difficulty, seed: number, tag?: string) {
  const n = MAP_SIZES[size].players - 1;
  const s = createGame({
    endless: true,
    seed, size, tag,
    players: [{ race: civ, ai: false, difficulty }, ...opponents(seed, civ, n).map((c) => ({ race: c, ai: true, difficulty }))],
  });
  if (!tag && profile.trial === civ && !isUnlocked(profile, civ)) { profile.trial = null; persist(); }
  saveMatch(kv, s);
  play(s);
}
function startDaily() {
  const d = dailyChallenge(localDate());
  begin(d.race, 'small', 'normal', d.seed, d.tag);
}
function newGame(preset?: RaceId) {
  let civ: RaceId = preset && canPlay(profile, preset) ? preset : profile.trial ?? 'humans';
  let size: MapSize = 'small', difficulty: Difficulty = 'normal';
  const render = () => {
    const cards = RACE_LIST.map((c) => {
      const open = canPlay(profile, c);
      return h('button.civcard', { id: `pick-${c}`, class: `${c === civ ? 'sel' : ''} ${open ? '' : 'lock'}`, onclick: () => { sfx.tap(); if (open) { civ = c; render(); } else civs(c); } },
        tokenCanvas(emblem(c), RACES[c].color, RACES[c].ink, 36), h('b', null, RACES[c].name),
        h('span', null, open ? (isUnlocked(profile, c) ? '' : T.newGame.trial) : T.newGame.locked));
    });
    const seg = <V extends string>(labels: Record<V, string>, cur: V, set: (v: V) => void) =>
      h('div.seg', null, ...(Object.keys(labels) as V[]).map((k) => h('button', { id: `opt-${k}`, class: k === cur ? 'sel' : '', onclick: () => { sfx.tap(); set(k); render(); } }, labels[k])));
    const def = RACES[civ];
    page('newgame',
      header(T.newGame.title, home),
      h('h4', null, T.newGame.race), h('div.civgrid', null, cards),
      h('div.civinfo', null, ...raceInfo(civ)),
      h('h4', null, T.newGame.size), seg(T.newGame.sizes, size, (v) => { size = v; }),
      h('p.muted', null, T.newGame.sizeNote(MAP_SIZES[size].w, MAP_SIZES[size].h, MAP_SIZES[size].players - 1, size === 'standard' || size === 'large')),
      h('h4', null, T.newGame.difficulty), seg(T.newGame.diffs, difficulty, (v) => { difficulty = v; }),
      loadMatch(kv) ? h('p.muted.center', null, T.newGame.replace) : null,
      h('button.wide.primary.start', { id: 'start', onclick: () => { sfx.tap(); begin(civ, size, difficulty, (hashSeed(String(Date.now())) ^ (Math.floor(performance.now() * 1000) | 0)) >>> 0); } }, T.newGame.start),
    );
  };
  render();
}

// ---------- civilizations and shop ----------
function civs(focus?: RaceId) {
  const buy = async (id: string, name: string) => {
    const r = await store.purchase(id);
    if (r.ok) { sfx.learn(); flash(T.shop.thanks(name)); civs(focus); }
  };
  const tryOnce = async (c: RaceId) => {
    if (await ads.showRewarded()) { profile.trial = c; persist(); newGame(c); }
  };
  const bundle = CATALOGUE.find((p) => p.id === BUNDLE_ID)!;
  const ownsAll = profile.owned.includes(BUNDLE_ID) || RACE_LIST.every((c) => isUnlocked(profile, c));
  const cards = RACE_LIST.map((c) => {
    const d = RACES[c];
    const open = isUnlocked(profile, c);
    const product = CATALOGUE.find((p) => p.id === raceProductId(c));
    return h('div.civ', { id: `civ-${c}`, class: c === focus ? 'focus' : '' },
      h('div.civtop', { style: `background:${d.color};color:${d.ink}` }, tokenCanvas(emblem(c), d.color, d.ink, 40), h('h3', null, d.name), starRow(stars(profile, c))),
      ...raceInfo(c),
      open
        ? h('div.row', null, h('span.owned', null, d.free ? T.races.free : T.races.owned), h('button.act', { onclick: () => newGame(c) }, T.races.play))
        : h('div.col', null,
          h('button.wide.primary', { id: `buy-${c}`, onclick: () => buy(product!.id, d.name) }, T.races.buy(product!.price)),
          profile.trial === c
            ? h('button.wide', { onclick: () => newGame(c) }, T.races.trialReady)
            : h('button.wide', { id: `try-${c}`, onclick: () => tryOnce(c) }, T.races.tryOnce)));
  });
  page('civs',
    header(T.races.title, home),
    ownsAll
      ? h('div.bundle.done', null, h('b', null, T.races.bundleOwned))
      : h('div.bundle', null, h('div', null, h('b', null, T.races.bundle), h('span', null, T.races.bundleSub)),
        h('button.act.primary', { id: 'buy-bundle', onclick: () => buy(BUNDLE_ID, T.races.bundle) }, bundle.price)),
    ...cards,
  );
  if (focus) document.getElementById(`civ-${focus}`)?.scrollIntoView({ block: 'center' });
}

// ---------- settings ----------
function settings() {
  const toggle = (label: string, get: () => boolean, set: (v: boolean) => void) => {
    const b = h('button.toggle', { onclick: () => { set(!get()); persist(); sfx.tap(); b.lastChild!.textContent = get() ? T.settings.on : T.settings.off; b.classList.toggle('on', get()); } },
      h('span', null, label), h('b', null, get() ? T.settings.on : T.settings.off));
    b.classList.toggle('on', get());
    return b;
  };
  page('settings',
    header(T.settings.title, home),
    toggle(T.settings.sound, () => profile.settings.sound, (v) => { profile.settings.sound = v; setSound(v); }),
    toggle(T.settings.fast, () => profile.settings.fast, (v) => { profile.settings.fast = v; }),
    h('button.wide', { onclick: async () => flash(T.settings.restored((await store.restore()).length)) }, T.settings.restore),
    confirmButton('wide', T.settings.reset, T.settings.resetConfirm, () => { profile = defaultProfile(); persist(); clearMatch(kv); setSound(true); home(); }),
    h('p.foot', null, T.settings.about),
  );
}

// ---------- match and result ----------
function play(s: State) {
  if (!s.over) s.endless = true; // matches saved before the turn limit went still run on
  mountMatch(root, s, {
    profile,
    saveProfile: persist,
    saveMatch: (st) => saveMatch(kv, st),
    setSound: (on) => { profile.settings.sound = on; setSound(on); persist(); },
    exit: (abandon) => { if (abandon) clearMatch(kv); home(); },
    finished: (st) => void result(st),
  });
}
async function result(s: State) {
  clearMatch(kv);
  const me = s.players[0];
  const won = me.alive && s.winner === 0;
  const myFame = fame(s, 0);
  const gained = recordResult(profile, { race: me.race, difficulty: me.difficulty, won, fame: myFame, tag: s.tag });
  persist();
  (won ? sfx.win : sfx.lose)();
  if (!adsRemoved(profile) && profile.matches % 2 === 0) await ads.showInterstitial();
  const b = fameBreakdown(s, 0);
  const rivals = s.players.filter((p) => p.alive && p.id !== 0);
  const top = s.winner !== null && s.winner !== 0 ? RACES[s.players[s.winner].race].name : null;
  const how = s.victory ? T.result.how[s.victory] : undefined;
  const why = how && (won || top) ? (won ? how[0] : how[1](top!)) : won ? (rivals.length ? T.result.won : T.result.conquest) : !me.alive ? T.result.fell : top ? T.result.outscored(top) : '';
  const line = (label: string, v: number) => h('div.score', null, h('span', null, label), h('b', null, String(v)));
  const table = s.players.slice().sort((a, c) => fame(s, c.id) - fame(s, a.id)).map((p) => h('div.score', { class: p.id === 0 ? 'me' : '' },
    h('span.dot', { style: `background:${RACES[p.race].color}` }), h('span', null, `${RACES[p.race].name}${p.id === 0 ? T.result.you : ''}${p.alive ? '' : T.result.fallen}`), h('b', null, String(fame(s, p.id)))));
  page('result',
    h('div.hero', { class: won ? 'won' : 'lost' }, h('h1', { id: 'result-title' }, won ? T.result.victory : T.result.defeat), h('p', null, why),
      s.victory ? h('p.kind', { id: 'result-kind' }, T.result.onTurn(T.result.kind[s.victory], Math.min(s.turn, s.endless ? 1000 : s.maxTurns))) : null),
    s.victory ? h('p.muted.explain', { id: 'result-explain' }, T.result.explain[s.victory]) : null,
    gained ? h('p.newstar', null, '★ ', T.result.star) : null,
    h('div.card', null, ...table),
    h('div.card', null, line(T.result.population, b.population), line(T.result.techs, b.techs), line(T.result.quarters, b.quarters), line(T.result.buildings, b.buildings), line(T.result.conquest2, b.conquest), line(T.result.awards, b.awards), b.wonders ? line(T.result.wonders, b.wonders) : null, b.allies ? line(T.result.allies, b.allies) : null, b.policies ? line(T.result.policies, b.policies) : null, b.shadow ? line(T.result.shadow, b.shadow) : null, h('div.score.total', null, h('span', null, T.result.total), h('b', null, String(myFame)))),
    s.tag?.startsWith('daily:') ? h('p.muted.center', null, T.result.dailyBest(profile.daily.best)) : null,
    h('button.wide.primary', { id: 'again', onclick: () => newGame(canPlay(profile, me.race) ? me.race : undefined) }, T.result.again),
    h('button.wide', { id: 'home', onclick: home }, T.result.home),
  );
}

home();
try {
  startNative();
  if ('serviceWorker' in navigator && location.protocol === 'https:' && !navigator.webdriver) {
    navigator.serviceWorker.register('./sw.js').catch(() => { /* offline play is optional */ });
  }
} catch { /* embedded frames may forbid service workers */ }
