// Phone- and desktop-sized smoke test. Run `npm run build` first, then `npm run e2e`.
import { createRequire } from 'node:module';
import { spawn } from 'node:child_process';
import assert from 'node:assert/strict';

const require = createRequire(import.meta.url);
let chromium;
try { ({ chromium } = require('playwright')); } catch { ({ chromium } = require('/opt/node-tools/node_modules/playwright')); }

const PORT = 4319;
const server = spawn('npx', ['vite', 'preview', '--port', String(PORT), '--strictPort'], { stdio: 'ignore' });
const url = `http://localhost:${PORT}/`;
for (let i = 0; i < 50; i++) { try { await fetch(url); break; } catch { await new Promise((r) => setTimeout(r, 200)); } }

const browser = await chromium.launch();
const steps = [];
const step = (name) => { steps.push(name); console.log('ok -', name); };
try {
  const ctx = await browser.newContext({ viewport: { width: 390, height: 844 }, hasTouch: true, isMobile: true });
  const page = await ctx.newPage();
  const errors = [];
  page.on('pageerror', (e) => errors.push(String(e)));
  page.on('console', (m) => { if (m.type() === 'error') errors.push(m.text()); });
  await page.addInitScript(() => { window.__meridianFast = true; });
  const game = (fn) => page.evaluate(fn);

  await page.goto(url);
  await page.click('#new-game');
  await page.click('#start');
  await page.waitForSelector('canvas.map');
  step('start a match');

  const endTurn = async () => {
    if (await page.locator('#news-ok').isVisible()) await page.click('#news-ok');
    await page.click((await page.locator('#end-anyway').isVisible()) ? '#end-anyway' : '#end-turn');
  };
  // found the capital with the settler
  await game(() => { const { state: s, tap } = window.__meridian; const u = s.units.find((x) => x.owner === 0 && x.type === 'settler'); if (!document.querySelector('#found-city')) tap(u.x, u.y); if (!document.querySelector('#found-city')) tap(u.x, u.y); });
  await page.click('#found-city');
  assert.equal(await game(() => window.__meridian.state.cities.filter((c) => c.owner === 0).length), 1);
  step('found a city');

  await page.click('#open-city');
  await page.click('#yield-food');
  assert.ok(await page.locator('.breakdown .line').count() > 0);
  await page.click('#build-warrior');
  await page.click('#build-builder');
  assert.equal(await game(() => window.__meridian.state.cities.find((c) => c.owner === 0).queue.length), 2);
  await page.click('#down-0');
  assert.equal(await game(() => window.__meridian.state.cities.find((c) => c.owner === 0).queue[0].id), 'builder');
  await page.click('#remove-0');
  step('queue, reorder and remove city production');

  // a quarter is placed on the map
  await game(() => { const { state: s, refresh } = window.__meridian; s.players[0].techs.push('runes'); const c = s.cities.find((x) => x.owner === 0); c.size = 4; refresh(); });
  await page.click('#build-academy');
  const spot = await game(() => window.__meridian.spots()[0]);
  assert.ok(spot !== undefined, 'a place for the quarter');
  await game(() => { const { state: s, tap, spots } = window.__meridian; const i = spots()[0]; tap(i % s.w, Math.floor(i / s.w)); });
  assert.ok(await game(() => window.__meridian.state.cities.find((c) => c.owner === 0).queue.some((q) => q.kind === 'quarter' && q.id === 'academy')));
  await page.click('#close-city');
  step('place a quarter on the map');

  // a hero can be called at the capital, and a spell is cast on the map
  await page.click('#open-city');
  await page.click('#build-warlord');
  assert.ok(await game(() => window.__meridian.state.cities.find((c) => c.owner === 0).queue.some((q) => q.id === 'warlord')));
  await page.click('#close-city');
  await game(() => { const { state: s, refresh } = window.__meridian; s.players[0].techs.push('rites'); s.players[0].mana = 50; refresh(); });
  await page.click('#spells');
  await page.click('#spell-farsight');
  await game(() => { const { state: s, tap, spots } = window.__meridian; const i = spots()[0]; tap(i % s.w, Math.floor(i / s.w)); });
  assert.deepEqual(await game(() => { const p = window.__meridian.state.players[0]; return [p.casts, p.mana]; }), [1, 40]);
  step('call a hero and cast a spell');

  // the realm: adopt a policy, queue a wonder, open a trade route, court a city-state, declare war
  await game(() => {
    const { state: s, refresh } = window.__meridian; const p = s.players[0]; const c = s.cities.find((x) => x.owner === 0);
    p.culture = 100; p.gold = 500; p.techs.push('trade', 'irrigation');
    const st = s.cities.filter((x) => x.state).sort((a, b) => Math.hypot(a.x - c.x, a.y - c.y) - Math.hypot(b.x - c.x, b.y - c.y))[0];
    // five tiles east, across the seam if need be; remember which city-state it is, others may be known already
    st.x = (c.x + 5) % s.w; st.y = c.y; st.state.met.push(0); p.explored[st.y * s.w + st.x] = 1; window.__courted = st.id;
    const r = s.players[1]; s.cities.push({ ...JSON.parse(JSON.stringify(st)), id: 99999, owner: 1, founder: 1, name: 'Rivalton', x: c.x, y: (c.y + 9) % s.h, state: undefined, capital: true });
    p.explored[((c.y + 9) % s.h) * s.w + c.x] = 1;
    refresh();
  });
  await page.click('#realm');
  assert.equal(await page.locator('#victories p').count(), 4);
  await page.click('#policy-tradition');
  assert.deepEqual(await game(() => window.__meridian.state.players[0].policies), ['tradition']);
  // Tradition closes Frontier, which stays in view, struck out
  assert.ok(await page.locator('#policy-frontier.closed').count(), 'the opposed policy is shown closed');
  assert.match(await page.locator('#policy-frontier').innerText(), /Closed by Tradition/);
  assert.match(await page.locator('#policy-commerce').innerText(), /Closes Learning/);
  const giftId = await game(() => window.__courted);
  await page.click(`#gift-${giftId}`);
  assert.ok(await game(() => window.__meridian.state.cities.find((x) => x.id === window.__courted).state.influence[0]) >= 15);
  await page.click('#war-1'); await page.click('#war-1');
  assert.equal(await game(() => window.__meridian.state.wars.length), 1);
  await page.click('#close-realm');
  await game(() => { const { state: s, tap } = window.__meridian; const c = s.cities.find((x) => x.owner === 0); if (!document.querySelector('#open-city')) tap(c.x, c.y); if (!document.querySelector('#open-city')) tap(c.x, c.y); });
  await page.click('#open-city');
  await page.click('#build-gardens');
  assert.ok(await game(() => window.__meridian.state.cities.find((c) => c.owner === 0).queue.some((q) => q.kind === 'wonder')));
  await page.click(`#route-${giftId}`);
  assert.equal(await game(() => window.__meridian.state.routes.length), 1);
  await page.click('#close-city');
  await game(() => { const { state: s, refresh } = window.__meridian; s.wars = []; s.cities = s.cities.filter((x) => x.id !== 99999); refresh(); });
  step('realm: policy, gift, war, wonder and trade route');

  // deeper systems: loyalty in the city panel, what a government costs and the turmoil warning, an ill-supplied unit and its stock
  await page.click('#open-city');
  assert.match(await page.locator('#city-loyalty').innerText(), /Loyalty 100\/100/);
  await page.click('#close-city');
  await game(() => { const { state: s, refresh } = window.__meridian; s.cities.find((x) => x.owner === 0).loyalty = 20; refresh(); });
  await page.click('#open-city');
  assert.match(await page.locator('#city-loyalty').innerText(), /Restless · Loyalty 20\/100/);
  await page.click('#close-city');
  await game(() => { const { state: s, refresh } = window.__meridian; s.cities.find((x) => x.owner === 0).loyalty = 100; window.__turn = s.turn; s.turn = 40; refresh(); });
  await page.click('#realm');
  assert.match(await page.locator('#gov-monarchy').innerText(), /Cost: −1 loyalty/);
  await page.click('#gov-monarchy');
  assert.equal(await game(() => window.__meridian.state.players[0].government), 'monarchy');
  assert.equal(await game(() => window.__meridian.state.players[0].turmoilUntil), undefined);
  await game(() => { window.__meridian.state.players[0].govTurn = -100; });
  await page.click('#close-realm'); await page.click('#realm');
  assert.ok(await page.locator('#turmoil-warn').count(), 'the turmoil warning is shown before a change');
  await page.click('#gov-republic');
  assert.equal(await game(() => window.__meridian.state.players[0].government), 'monarchy');
  assert.ok(await page.locator('#gov-republic.armed').count(), 'a change of government asks twice');
  await page.click('#gov-republic');
  assert.equal(await game(() => window.__meridian.state.players[0].government), 'republic');
  assert.equal(await game(() => window.__meridian.state.players[0].turmoilUntil), 43);
  assert.ok(await page.locator('#turmoil-now').count(), 'turmoil is shown while it lasts');
  await page.click('#close-realm');
  await game(() => {
    const { state: s, refresh, tap } = window.__meridian; const p = s.players[0];
    p.government = null; delete p.turmoilUntil; p.govTurn = 0; s.turn = window.__turn;
    const w = s.units.find((x) => x.owner === 0 && x.type === 'warrior'), c = s.cities.find((x) => x.owner === 0);
    const x = (c.x + 2) % s.w, y = c.y;
    s.units = s.units.filter((o) => o.x !== x || o.y !== y);
    s.units.push({ ...JSON.parse(JSON.stringify(w)), id: 99998, type: 'horseman', x, y, hp: 60 });
    p.short = ['horses'];
    refresh(); tap(x, y);
    if (!document.querySelector('#unit-short')) tap(x, y);
  });
  assert.match(await page.locator('#unit-short').innerText(), /Ill-supplied: no horses left/);
  assert.ok(await page.locator('#stat-horses.short').count(), 'the short stock is marked');
  assert.match(await page.locator('#stat-horses').innerText(), /\+0 −0\.2/);
  await game(() => { const { state: s, refresh } = window.__meridian; s.units = s.units.filter((o) => o.id !== 99998); s.players[0].short = []; refresh(); });
  step('deeper systems: loyalty, government cost and turmoil, ill-supply');

  // move the warrior by tapping a highlighted tile on the canvas itself
  await page.keyboard.press('Escape');
  const move = await game(() => {
    const { state: s, tap, centre, screen } = window.__meridian;
    const u = s.units.find((x) => x.owner === 0 && x.type === 'warrior');
    centre(u.x, u.y);
    // some maps leave the warrior hemmed in: make sure the tile to the east is open ground
    { const e = s.tiles[u.y * s.w + (u.x + 1) % s.w]; if (!s.cities.some((c) => c.x === (u.x + 1) % s.w && c.y === u.y)) { e.terrain = 'plains'; delete e.feature; delete e.hills; s.units = s.units.filter((o) => o === u || o.x !== (u.x + 1) % s.w || o.y !== u.y); } }
    window.__meridian.refresh();
    tap(u.x, u.y);
    if (!document.querySelector('#skip-unit')) tap(u.x, u.y);
    const r = document.querySelector('canvas.map').getBoundingClientRect();
    // the six hex neighbours, east first: odd rows sit half a tile to the right, so their upper and lower neighbours are x and x + 1
    const p = u.y & 1;
    for (const [dx, dy] of [[1, 0], [-1, 0], [p - 1, -1], [p, -1], [p - 1, 1], [p, 1]]) {
      const x = (u.x + dx + s.w) % s.w, y = (u.y + dy + s.h) % s.h, t = s.tiles[y * s.w + x];
      if (!['plains', 'grassland', 'desert', 'tundra'].includes(t.terrain) || t.feature || t.hills || s.cities.some((c) => c.x === x && c.y === y) || s.units.some((o) => o.x === x && o.y === y)) continue;
      // where the game itself draws that tile's centre (unwrapped, so it is the copy next to the warrior)
      const at = screen(u.x + dx, u.y + dy);
      return { id: u.id, x, y, px: r.left + at.x, py: r.top + at.y };
    }
  });
  assert.ok(move, 'a free tile next to the warrior');
  await page.touchscreen.tap(move.px, move.py);
  const where = (id) => page.evaluate((i) => { const u = window.__meridian.state.units.find((x) => x.id === i); return [u.x, u.y]; }, id);
  assert.deepEqual(await where(move.id), [move.x, move.y]);
  step('move a unit by touch');

  await page.click('#tech');
  await page.click('.tech.locked');
  assert.ok(await game(() => { const p = window.__meridian.state.players[0]; return p.research && p.path.length > 0; }));
  await page.click('#close-tech');
  step('choose a research goal and queue the path');

  await endTurn();
  await page.waitForFunction(() => window.__meridian.state.turn === 2 && window.__meridian.state.current === 0, null, { timeout: 30000 });
  step('end a turn and let the computers play');

  // fortify is part of the saved match
  await page.keyboard.press('Escape');
  // the new turn may already have the warrior selected, and a second tap moves on to whatever shares its tile
  await page.evaluate((id) => { const { state: s, tap } = window.__meridian; const u = s.units.find((x) => x.id === id); for (let k = 0; k < 3 && !document.querySelector('#skip-unit'); k++) tap(u.x, u.y); }, move.id);
  await page.waitForSelector('#skip-unit');
  await page.keyboard.press('f');
  assert.equal(await page.evaluate((id) => window.__meridian.state.units.find((x) => x.id === id).asleep, move.id), true);
  await page.waitForTimeout(1500);
  await page.reload();
  await page.click('#continue');
  await page.waitForSelector('canvas.map');
  assert.equal(await game(() => window.__meridian.state.turn), 2);
  assert.deepEqual(await where(move.id), [move.x, move.y]);
  assert.equal(await page.evaluate((id) => window.__meridian.state.units.find((x) => x.id === id).asleep, move.id), true);
  step('reload and continue, fortify kept');

  for (let t = 0; t < 4; t++) {
    const turn = await game(() => window.__meridian.state.turn);
    await endTurn();
    await page.waitForFunction((n) => window.__meridian.state.turn === n + 1 && window.__meridian.state.current === 0, turn, { timeout: 30000 });
  }
  step('play several turns');

  // matches have no turn limit; bring one back to reach the result screen
  await game(() => { const s = window.__meridian.state; delete s.endless; s.turn = s.maxTurns; });
  await endTurn();
  await page.waitForSelector('#result-title', { timeout: 30000 });
  step('reach the result screen');

  await page.click('#home');
  assert.equal(await page.locator('#continue').count(), 0);
  await page.click('#civs');
  await page.click('#buy-orcs');
  assert.ok((await page.textContent('.testflag')).includes('Test purchase — no money is taken'));
  await page.click('#purchase-confirm');
  await page.waitForSelector('#civ-orcs .owned');
  await page.reload();
  await page.click('#new-game');
  await page.click('#pick-orcs');
  assert.ok(await page.locator('#pick-orcs.sel').count());
  assert.ok(await page.locator('#pick-drakkull.lock').count());
  step('test purchase unlocks a race and survives a reload');

  await page.click('#back'); await page.click('#civs');
  await page.click('#try-drakkull');
  await page.waitForSelector('#pick-drakkull.sel', { timeout: 8000 });
  step('rewarded ad grants a one-match trial');

  // small screen: nothing spills sideways
  await page.setViewportSize({ width: 360, height: 640 });
  await page.click('#start');
  await page.waitForSelector('canvas.map');
  assert.ok(await page.evaluate(() => document.documentElement.scrollWidth <= 360));
  const endBox = await page.locator('#end-turn').boundingBox();
  assert.ok(endBox.y + endBox.height <= 640 && endBox.x + endBox.width <= 360);
  step('fits a 360x640 screen');

  // desktop: panels dock to the side and the keyboard works
  await page.setViewportSize({ width: 1280, height: 800 });
  await page.keyboard.press('r');
  await page.waitForSelector('.techtree');
  await page.keyboard.press('Escape');
  assert.equal(await page.locator('.techtree').count(), 0);
  const dock = await page.locator('.bottom').boundingBox();
  assert.ok(dock.x > 800, 'the sheet docks right on a wide screen');
  step('desktop layout and keyboard');

  assert.deepEqual(errors, []);
  console.log(`\n${steps.length} steps passed`);
} finally {
  await browser.close();
  server.kill();
}
