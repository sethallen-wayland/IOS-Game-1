// Phone-sized smoke test. Run `npm run build` first, then `npm run e2e`.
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

  // move the warrior by tapping a highlighted tile on the canvas itself
  const move = await game(() => {
    const { state: s, cam } = window.__meridian;
    const u = s.units.find((x) => x.owner === 0);
    const r = document.querySelector('canvas.map').getBoundingClientRect();
    const open = ['plains', 'forest', 'hills'];
    for (const [dx, dy] of [[1, 0], [0, 1], [-1, 0], [0, -1], [1, 1], [-1, -1], [1, -1], [-1, 1]]) {
      const x = u.x + dx, y = u.y + dy, t = s.tiles[y * s.w + x];
      if (!t || !open.includes(t.terrain) || s.units.some((o) => o.x === x && o.y === y)) continue;
      const px = r.left + r.width / 2 + ((x + 0.5) * 64 - cam.x) * cam.zoom, py = r.top + r.height / 2 + ((y + 0.5) * 64 - cam.y) * cam.zoom;
      return { id: u.id, x, y, px, py };
    }
  });
  assert.ok(move, 'a free tile next to the warrior');
  await page.touchscreen.tap(move.px, move.py);
  const at = await game(() => { const u = window.__meridian.state.units.find((x) => x.owner === 0); return [u.x, u.y]; });
  assert.deepEqual(at, [move.x, move.y]);
  step('move a unit by touch');

  await page.click('#tech');
  await page.click('.tech.open');
  assert.ok(await game(() => window.__meridian.state.players[0].research));
  step('choose research');

  await page.click('#end-turn');
  if ((await page.textContent('#end-turn')).includes('End?')) await page.click('#end-turn');
  await page.waitForFunction(() => window.__meridian.state.turn === 2 && window.__meridian.state.current === 0);
  step('end a turn and let the computer play');

  await page.reload();
  await page.click('#continue');
  await page.waitForSelector('canvas.map');
  assert.equal(await game(() => window.__meridian.state.turn), 2);
  assert.deepEqual(await game(() => { const u = window.__meridian.state.units.find((x) => x.owner === 0); return [u.x, u.y]; }), [move.x, move.y]);
  step('reload and continue');

  // train from the city sheet
  await game(() => { const s = window.__meridian.state; const c = s.cities.find((x) => x.owner === 0); window.__meridian.tap(c.x, c.y); if (!document.querySelector('#train-warrior')) window.__meridian.tap(c.x, c.y); });
  await page.click('#train-warrior');
  assert.equal(await game(() => window.__meridian.state.units.filter((x) => x.owner === 0).length), 2);
  step('train a unit from the city sheet');

  // jump to the last turn and finish
  await game(() => { window.__meridian.state.turn = 36; });
  await page.click('#end-turn');
  if ((await page.textContent('#end-turn')).includes('End?')) await page.click('#end-turn');
  await page.waitForSelector('#result-title', { timeout: 15000 });
  step('reach the result screen');

  await page.click('#home');
  assert.equal(await page.locator('#continue').count(), 0);
  await page.click('#civs');
  await page.click('#buy-vikings');
  assert.ok((await page.textContent('.testflag')).includes('Test purchase — no money is taken'));
  await page.click('#purchase-confirm');
  await page.waitForSelector('#civ-vikings .owned');
  await page.reload();
  await page.click('#new-game');
  await page.click('#pick-vikings');
  assert.ok(await page.locator('#pick-vikings.sel').count());
  assert.ok(await page.locator('#pick-maya.lock').count());
  step('test purchase unlocks a civilization and survives a reload');

  await page.click('#back'); await page.click('#civs');
  await page.click('#try-maya');
  await page.waitForSelector('#pick-maya.sel', { timeout: 8000 });
  step('rewarded ad grants a one-match trial');

  // small screen: nothing spills sideways
  await page.setViewportSize({ width: 360, height: 640 });
  await page.click('#start');
  await page.waitForSelector('canvas.map');
  assert.ok(await page.evaluate(() => document.documentElement.scrollWidth <= 360));
  const endBox = await page.locator('#end-turn').boundingBox();
  assert.ok(endBox.y + endBox.height <= 640 && endBox.x + endBox.width <= 360);
  step('fits a 360x640 screen');

  assert.deepEqual(errors, []);
  console.log(`\n${steps.length} steps passed`);
} finally {
  await browser.close();
  server.kill();
}
