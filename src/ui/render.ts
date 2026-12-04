import {
  canSeeUnit, CIVS, cityAt, idx, NEUTRAL, unitDef,
  type City, type State, type Tile, type Unit, type UnitType,
} from '../engine';

export const TILE = 64;
export interface Camera { x: number; y: number; zoom: number }
export interface Effect { x: number; y: number; text: string; color: string; t0: number }
export interface View {
  cam: Camera;
  width: number;
  height: number;
  player: number;
  vis: Uint8Array;
  selected: { x: number; y: number } | null;
  moves: Map<number, number> | null;
  targets: Set<number>;
  pending: number | null;
  effects: Effect[];
  now: number;
}

const INK = '#4a3a22';
const PAPER = '#e7d9b8';
const NEUTRAL_COLOR = '#8a8170';
const TERRAIN: Record<Tile['terrain'], string> = {
  plains: '#dfd0a2', forest: '#bcc693', hills: '#d2b98a', mountain: '#bfae93', coast: '#b4d2cc', ocean: '#9cc0c2',
};

/** Small repeatable jitter so hand-drawn marks differ per tile but never flicker. */
const jit = (i: number, k: number) => {
  const v = Math.sin(i * 127.1 + k * 311.7) * 43758.5453;
  return v - Math.floor(v);
};

function drawTerrain(ctx: CanvasRenderingContext2D, t: Tile, i: number, px: number, py: number) {
  ctx.fillStyle = TERRAIN[t.terrain];
  ctx.fillRect(px, py, TILE + 0.5, TILE + 0.5);
  ctx.strokeStyle = INK;
  ctx.lineWidth = 1.4;
  ctx.lineCap = 'round';
  ctx.lineJoin = 'round';
  if (t.terrain === 'forest') {
    for (let k = 0; k < 4; k++) {
      const x = px + 12 + jit(i, k) * 40, y = py + 16 + jit(i, k + 9) * 36;
      ctx.fillStyle = '#8fa56b';
      ctx.beginPath(); ctx.arc(x, y - 5, 6.5, 0, Math.PI * 2); ctx.fill();
      ctx.globalAlpha = 0.55; ctx.stroke(); ctx.globalAlpha = 1;
      ctx.beginPath(); ctx.moveTo(x, y + 1); ctx.lineTo(x, y + 6); ctx.globalAlpha = 0.55; ctx.stroke(); ctx.globalAlpha = 1;
    }
  } else if (t.terrain === 'hills') {
    ctx.globalAlpha = 0.5;
    for (let k = 0; k < 3; k++) {
      const x = px + 10 + jit(i, k) * 34, y = py + 24 + k * 12;
      ctx.beginPath(); ctx.arc(x + 6, y, 9, Math.PI, 0); ctx.stroke();
    }
    ctx.globalAlpha = 1;
  } else if (t.terrain === 'mountain') {
    for (let k = 0; k < 2; k++) {
      const x = px + 8 + k * 22 + jit(i, k) * 6, y = py + 48 - k * 4;
      ctx.fillStyle = '#a89679';
      ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + 14, y - 30); ctx.lineTo(x + 28, y); ctx.closePath(); ctx.fill();
      ctx.globalAlpha = 0.7; ctx.stroke(); ctx.globalAlpha = 1;
      ctx.fillStyle = '#f3ecdc';
      ctx.beginPath(); ctx.moveTo(x + 14, y - 30); ctx.lineTo(x + 9.5, y - 20); ctx.lineTo(x + 18.5, y - 20); ctx.closePath(); ctx.fill();
    }
  } else if (t.terrain === 'coast' || t.terrain === 'ocean') {
    ctx.globalAlpha = t.terrain === 'ocean' ? 0.3 : 0.2;
    for (let k = 0; k < 2; k++) {
      const x = px + 8 + jit(i, k) * 30, y = py + 20 + k * 22 + jit(i, k + 4) * 6;
      ctx.beginPath(); ctx.moveTo(x, y); ctx.quadraticCurveTo(x + 5, y - 5, x + 10, y); ctx.quadraticCurveTo(x + 15, y + 5, x + 20, y); ctx.stroke();
    }
    ctx.globalAlpha = 1;
  }
}

function drawResource(ctx: CanvasRenderingContext2D, t: Tile, px: number, py: number) {
  const x = px + TILE - 17, y = py + 17;
  ctx.lineWidth = 1.5;
  ctx.strokeStyle = INK;
  if (t.improvement) {
    ctx.fillStyle = 'rgba(255,250,235,0.85)';
    ctx.beginPath(); ctx.arc(x, y, 11, 0, Math.PI * 2); ctx.fill(); ctx.stroke();
  }
  if (t.resource === 'grain') {
    ctx.strokeStyle = '#a8801c'; ctx.lineWidth = 2;
    for (let k = -1; k <= 1; k++) { ctx.beginPath(); ctx.moveTo(x + k * 4, y + 6); ctx.lineTo(x + k * 5, y - 6); ctx.stroke(); }
  } else if (t.resource === 'game') {
    ctx.fillStyle = '#7a5230';
    ctx.beginPath(); ctx.ellipse(x, y + 2, 5, 4, 0, 0, Math.PI * 2); ctx.fill();
    for (let k = -1; k <= 1; k++) { ctx.beginPath(); ctx.arc(x + k * 4.5, y - 4.5, 1.9, 0, Math.PI * 2); ctx.fill(); }
  } else if (t.resource === 'ore') {
    ctx.fillStyle = '#6f6f78';
    ctx.beginPath(); ctx.moveTo(x, y - 7); ctx.lineTo(x + 6, y); ctx.lineTo(x, y + 7); ctx.lineTo(x - 6, y); ctx.closePath(); ctx.fill();
    ctx.fillStyle = '#b9b9c4'; ctx.beginPath(); ctx.moveTo(x, y - 7); ctx.lineTo(x + 6, y); ctx.lineTo(x, y); ctx.closePath(); ctx.fill();
  } else if (t.resource === 'fish') {
    ctx.fillStyle = '#2f6f86';
    ctx.beginPath(); ctx.ellipse(x - 1, y, 6, 3.5, 0, 0, Math.PI * 2); ctx.fill();
    ctx.beginPath(); ctx.moveTo(x + 4, y); ctx.lineTo(x + 9, y - 4); ctx.lineTo(x + 9, y + 4); ctx.closePath(); ctx.fill();
  }
}

/** Pictograms for unit tokens, drawn around (0,0) in a 24px box. */
function glyph(ctx: CanvasRenderingContext2D, type: UnitType) {
  ctx.beginPath();
  switch (type) {
    case 'warrior': // axe
      ctx.moveTo(-5, 9); ctx.lineTo(4, -8); ctx.stroke();
      ctx.beginPath(); ctx.moveTo(4, -8); ctx.quadraticCurveTo(12, -6, 8, 2); ctx.lineTo(1, -3); ctx.closePath(); ctx.fill();
      break;
    case 'settler': // wagon
      ctx.rect(-8, -6, 16, 8); ctx.stroke();
      ctx.beginPath(); ctx.arc(-8, -6, 8, -Math.PI / 2, 0); ctx.stroke();
      ctx.beginPath(); ctx.arc(-5, 6, 3, 0, Math.PI * 2); ctx.arc(5, 6, 3, 0, Math.PI * 2); ctx.fill();
      break;
    case 'archer':
      ctx.arc(-3, 0, 10, -Math.PI / 2.4, Math.PI / 2.4); ctx.stroke();
      ctx.beginPath(); ctx.moveTo(-9, 0); ctx.lineTo(9, 0); ctx.moveTo(5, -3.5); ctx.lineTo(9, 0); ctx.lineTo(5, 3.5); ctx.stroke();
      break;
    case 'spearman':
      ctx.moveTo(0, 10); ctx.lineTo(0, -5); ctx.stroke();
      ctx.beginPath(); ctx.moveTo(0, -11); ctx.lineTo(4, -4); ctx.lineTo(-4, -4); ctx.closePath(); ctx.fill();
      break;
    case 'horseman': // horseshoe
      ctx.arc(0, -1, 7.5, Math.PI * 0.85, Math.PI * 0.15); ctx.lineTo(6.5, 8); ctx.moveTo(-7.2, 2.5); ctx.lineTo(-6.5, 8); ctx.stroke();
      break;
    case 'swordsman':
      ctx.moveTo(0, -10); ctx.lineTo(0, 6); ctx.moveTo(-5, 3); ctx.lineTo(5, 3); ctx.moveTo(0, 6); ctx.lineTo(0, 10); ctx.stroke();
      break;
    case 'catapult':
      ctx.moveTo(-9, 8); ctx.lineTo(9, 8); ctx.moveTo(-6, 8); ctx.lineTo(0, -1); ctx.lineTo(6, 8); ctx.moveTo(0, -1); ctx.lineTo(-8, -8); ctx.stroke();
      ctx.beginPath(); ctx.arc(-8, -8, 2.8, 0, Math.PI * 2); ctx.fill();
      break;
    case 'knight': // shield
      ctx.moveTo(-7, -9); ctx.lineTo(7, -9); ctx.lineTo(7, 1); ctx.quadraticCurveTo(7, 8, 0, 11); ctx.quadraticCurveTo(-7, 8, -7, 1); ctx.closePath(); ctx.stroke();
      ctx.beginPath(); ctx.moveTo(0, -9); ctx.lineTo(0, 10); ctx.moveTo(-7, -1); ctx.lineTo(7, -1); ctx.stroke();
      break;
    case 'warship':
      ctx.moveTo(-10, 3); ctx.quadraticCurveTo(0, 13, 10, 3); ctx.closePath(); ctx.fill();
      ctx.beginPath(); ctx.moveTo(0, 2); ctx.lineTo(0, -11); ctx.lineTo(8, -1); ctx.lineTo(0, -1); ctx.stroke();
      break;
  }
}

function drawUnit(ctx: CanvasRenderingContext2D, s: State, u: Unit, mine: boolean) {
  const inCity = !!cityAt(s, u.x, u.y);
  const cx = u.x * TILE + TILE / 2 + (inCity ? 13 : 0), cy = u.y * TILE + TILE / 2 + (inCity ? -14 : 0);
  const civ = u.owner === NEUTRAL ? null : CIVS[s.players[u.owner].civ];
  const spent = mine && u.moves <= 0 && u.attacksLeft <= 0;
  ctx.save();
  ctx.translate(cx, cy);
  if (inCity) ctx.scale(0.8, 0.8);
  if (u.embarked) {
    ctx.fillStyle = '#6b4f2e';
    ctx.beginPath(); ctx.moveTo(-23, 6); ctx.quadraticCurveTo(0, 30, 23, 6); ctx.closePath(); ctx.fill();
  }
  ctx.fillStyle = 'rgba(40,28,10,0.25)';
  ctx.beginPath(); ctx.ellipse(0, 19, 15, 4.5, 0, 0, Math.PI * 2); ctx.fill();
  ctx.fillStyle = civ ? civ.color : NEUTRAL_COLOR;
  ctx.strokeStyle = INK;
  ctx.lineWidth = 2;
  ctx.beginPath(); ctx.arc(0, 0, 19, 0, Math.PI * 2); ctx.fill(); ctx.stroke();
  ctx.strokeStyle = ctx.fillStyle = civ ? civ.ink : '#f4efe2';
  ctx.lineWidth = 2.4; ctx.lineCap = 'round'; ctx.lineJoin = 'round';
  glyph(ctx, u.type);
  if (spent) { ctx.fillStyle = 'rgba(231,217,184,0.55)'; ctx.beginPath(); ctx.arc(0, 0, 20, 0, Math.PI * 2); ctx.fill(); }
  if (u.hp < 100) {
    ctx.fillStyle = INK; ctx.fillRect(-16, 23, 32, 6);
    ctx.fillStyle = u.hp > 60 ? '#5f9e4a' : u.hp > 30 ? '#d6a21f' : '#c2452f';
    ctx.fillRect(-15, 24, 30 * Math.max(0, u.hp) / 100, 4);
  }
  ctx.restore();
}

function drawCity(ctx: CanvasRenderingContext2D, s: State, c: City) {
  const px = c.x * TILE, py = c.y * TILE;
  const civ = c.owner === NEUTRAL ? null : CIVS[s.players[c.owner].civ];
  const color = civ ? civ.color : NEUTRAL_COLOR;
  ctx.save();
  ctx.strokeStyle = INK; ctx.lineWidth = 1.8; ctx.lineJoin = 'round';
  if (c.buildings.includes('walls')) {
    ctx.fillStyle = '#b9ad98';
    ctx.fillRect(px + 6, py + 30, TILE - 12, 22); ctx.strokeRect(px + 6, py + 30, TILE - 12, 22);
    for (let k = 0; k < 5; k++) { ctx.fillRect(px + 6 + k * 11.2, py + 24, 7, 7); ctx.strokeRect(px + 6 + k * 11.2, py + 24, 7, 7); }
  }
  const houses = Math.min(4, 1 + Math.floor(c.size / 2));
  for (let k = 0; k < houses; k++) {
    const hx = px + 7 + k * 11, hy = py + 35 - (k % 2) * 6, hw = 12, hh = 13;
    ctx.fillStyle = '#f5ecd6'; ctx.fillRect(hx, hy, hw, hh); ctx.strokeRect(hx, hy, hw, hh);
    ctx.fillStyle = color;
    ctx.beginPath(); ctx.moveTo(hx - 2, hy); ctx.lineTo(hx + hw / 2, hy - 9); ctx.lineTo(hx + hw + 2, hy); ctx.closePath(); ctx.fill(); ctx.stroke();
  }
  // name ribbon
  ctx.font = '600 11px Georgia, "Times New Roman", serif';
  const label = c.name;
  const w = Math.max(44, ctx.measureText(label).width + 30);
  const lx = px + TILE / 2 - w / 2, ly = py + TILE - 13;
  ctx.fillStyle = 'rgba(250,244,228,0.94)';
  ctx.beginPath(); ctx.roundRect(lx, ly, w, 15, 4); ctx.fill(); ctx.stroke();
  ctx.fillStyle = color;
  ctx.beginPath(); ctx.roundRect(lx, ly, 17, 15, [4, 0, 0, 4]); ctx.fill(); ctx.stroke();
  ctx.fillStyle = civ ? civ.ink : '#fff';
  ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
  ctx.fillText(String(c.size), lx + 8.5, ly + 8);
  ctx.fillStyle = INK;
  ctx.fillText(label, lx + 17 + (w - 17) / 2, ly + 8);
  if (c.capitalOf !== undefined) {
    ctx.fillStyle = '#d9a514';
    ctx.beginPath();
    for (let k = 0; k < 10; k++) { const r = k % 2 ? 3 : 7, a = -Math.PI / 2 + (k * Math.PI) / 5; ctx.lineTo(px + 11 + Math.cos(a) * r, py + 12 + Math.sin(a) * r); }
    ctx.closePath(); ctx.fill(); ctx.lineWidth = 1; ctx.stroke();
  }
  ctx.restore();
}

export function draw(ctx: CanvasRenderingContext2D, s: State, v: View): void {
  const p = s.players[v.player];
  ctx.setTransform(1, 0, 0, 1, 0, 0);
  ctx.fillStyle = '#cdbb92';
  ctx.fillRect(0, 0, ctx.canvas.width, ctx.canvas.height);
  const dpr = ctx.canvas.width / v.width;
  const z = v.cam.zoom * dpr;
  ctx.setTransform(z, 0, 0, z, (v.width / 2) * dpr - v.cam.x * z, (v.height / 2) * dpr - v.cam.y * z);

  const x0 = Math.max(0, Math.floor((v.cam.x - v.width / 2 / v.cam.zoom) / TILE));
  const x1 = Math.min(s.w - 1, Math.floor((v.cam.x + v.width / 2 / v.cam.zoom) / TILE));
  const y0 = Math.max(0, Math.floor((v.cam.y - v.height / 2 / v.cam.zoom) / TILE));
  const y1 = Math.min(s.h - 1, Math.floor((v.cam.y + v.height / 2 / v.cam.zoom) / TILE));
  const ownerOf = (x: number, y: number): number | undefined => {
    if (x < 0 || y < 0 || x >= s.w || y >= s.h) return undefined;
    const t = s.tiles[y * s.w + x];
    if (t.city === undefined || !p.explored[y * s.w + x]) return undefined;
    return s.cities.find((c) => c.id === t.city)?.owner;
  };

  for (let y = y0; y <= y1; y++)
    for (let x = x0; x <= x1; x++) {
      const i = idx(s, x, y), px = x * TILE, py = y * TILE;
      if (!p.explored[i]) {
        ctx.fillStyle = '#d6c69d'; ctx.fillRect(px, py, TILE + 0.5, TILE + 0.5);
        ctx.strokeStyle = 'rgba(74,58,34,0.10)'; ctx.lineWidth = 1;
        ctx.beginPath();
        for (let k = -TILE; k < TILE; k += 9) { ctx.moveTo(px + Math.max(0, k), py + Math.max(0, -k)); ctx.lineTo(px + Math.min(TILE, k + TILE), py + Math.min(TILE, TILE - k)); }
        ctx.stroke();
        continue;
      }
      const t = s.tiles[i];
      drawTerrain(ctx, t, i, px, py);
      const o = ownerOf(x, y);
      if (o !== undefined) {
        ctx.fillStyle = o === NEUTRAL ? NEUTRAL_COLOR : CIVS[s.players[o].civ].color;
        ctx.globalAlpha = t.terrain === 'coast' || t.terrain === 'ocean' ? 0.05 : 0.13; ctx.fillRect(px, py, TILE, TILE); ctx.globalAlpha = 1;
      }
      ctx.strokeStyle = 'rgba(74,58,34,0.10)'; ctx.lineWidth = 1; ctx.strokeRect(px + 0.5, py + 0.5, TILE, TILE);
    }
  // roads
  ctx.strokeStyle = '#8a6a3c'; ctx.lineWidth = 4; ctx.lineCap = 'round'; ctx.setLineDash([2, 7]);
  for (let y = y0; y <= y1; y++)
    for (let x = x0; x <= x1; x++) {
      const i = idx(s, x, y);
      if (!p.explored[i] || !s.tiles[i].road) continue;
      const cx = x * TILE + TILE / 2, cy = y * TILE + TILE / 2;
      let linked = false;
      for (const [dx, dy] of [[1, 0], [0, 1], [1, 1], [-1, 1], [-1, 0], [0, -1], [-1, -1], [1, -1]]) {
        const nx = x + dx, ny = y + dy;
        if (nx < 0 || ny < 0 || nx >= s.w || ny >= s.h) continue;
        if (!s.tiles[idx(s, nx, ny)].road && !cityAt(s, nx, ny)) continue;
        linked = true;
        ctx.beginPath(); ctx.moveTo(cx, cy); ctx.lineTo(cx + (dx * TILE) / 2, cy + (dy * TILE) / 2); ctx.stroke();
      }
      if (!linked) { ctx.beginPath(); ctx.moveTo(cx - 12, cy); ctx.lineTo(cx + 12, cy); ctx.stroke(); }
    }
  ctx.setLineDash([]);
  // resources, borders
  for (let y = y0; y <= y1; y++)
    for (let x = x0; x <= x1; x++) {
      const i = idx(s, x, y);
      if (!p.explored[i]) continue;
      const t = s.tiles[i], px = x * TILE, py = y * TILE;
      if (t.resource && !cityAt(s, x, y)) drawResource(ctx, t, px, py);
      const o = ownerOf(x, y);
      if (o === undefined) continue;
      ctx.strokeStyle = o === NEUTRAL ? NEUTRAL_COLOR : CIVS[s.players[o].civ].color;
      ctx.lineWidth = 3.5; ctx.lineCap = 'butt';
      ctx.beginPath();
      if (ownerOf(x, y - 1) !== o) { ctx.moveTo(px, py + 2); ctx.lineTo(px + TILE, py + 2); }
      if (ownerOf(x, y + 1) !== o) { ctx.moveTo(px, py + TILE - 2); ctx.lineTo(px + TILE, py + TILE - 2); }
      if (ownerOf(x - 1, y) !== o) { ctx.moveTo(px + 2, py); ctx.lineTo(px + 2, py + TILE); }
      if (ownerOf(x + 1, y) !== o) { ctx.moveTo(px + TILE - 2, py); ctx.lineTo(px + TILE - 2, py + TILE); }
      ctx.stroke();
    }
  for (const c of s.cities) if (p.explored[idx(s, c.x, c.y)]) drawCity(ctx, s, c);
  // haze over land that is known but not in sight
  ctx.fillStyle = 'rgba(92,74,44,0.30)';
  for (let y = y0; y <= y1; y++)
    for (let x = x0; x <= x1; x++) {
      const i = idx(s, x, y);
      if (p.explored[i] && !v.vis[i]) ctx.fillRect(x * TILE, y * TILE, TILE + 0.5, TILE + 0.5);
    }
  // move and attack hints
  if (v.moves)
    for (const i of v.moves.keys()) {
      const x = i % s.w, y = Math.floor(i / s.w);
      ctx.fillStyle = 'rgba(255,252,240,0.38)'; ctx.fillRect(x * TILE + 3, y * TILE + 3, TILE - 6, TILE - 6);
      ctx.fillStyle = 'rgba(74,58,34,0.75)';
      ctx.beginPath(); ctx.arc(x * TILE + TILE / 2, y * TILE + TILE / 2, 5, 0, Math.PI * 2); ctx.fill();
    }
  for (const u of s.units) if (canSeeUnit(s, v.player, u, v.vis)) drawUnit(ctx, s, u, u.owner === v.player);
  const pulse = 0.5 + 0.5 * Math.sin(v.now / 220);
  for (const id of v.targets) {
    const u = s.units.find((o) => o.id === id);
    if (!u) continue;
    ctx.strokeStyle = id === v.pending ? '#8c1c1c' : '#c2452f';
    ctx.lineWidth = id === v.pending ? 5 : 3 + pulse;
    const inC = !!cityAt(s, u.x, u.y);
    ctx.beginPath(); ctx.arc(u.x * TILE + TILE / 2 + (inC ? 13 : 0), u.y * TILE + TILE / 2 + (inC ? -14 : 0), inC ? 21 : 25, 0, Math.PI * 2); ctx.stroke();
  }
  if (v.selected) {
    ctx.strokeStyle = '#fff8dc'; ctx.lineWidth = 5;
    ctx.strokeRect(v.selected.x * TILE + 2.5, v.selected.y * TILE + 2.5, TILE - 5, TILE - 5);
    ctx.strokeStyle = INK; ctx.lineWidth = 2;
    ctx.strokeRect(v.selected.x * TILE + 2.5, v.selected.y * TILE + 2.5, TILE - 5, TILE - 5);
  }
  // map frame
  ctx.strokeStyle = INK; ctx.lineWidth = 3;
  ctx.strokeRect(-4, -4, s.w * TILE + 8, s.h * TILE + 8);
  ctx.lineWidth = 1; ctx.strokeRect(-10, -10, s.w * TILE + 20, s.h * TILE + 20);
  // floating numbers
  ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
  for (const e of v.effects) {
    const k = (v.now - e.t0) / 900;
    if (k < 0 || k > 1) continue;
    ctx.globalAlpha = 1 - k * k;
    ctx.font = '700 22px Georgia, serif';
    ctx.lineWidth = 4; ctx.strokeStyle = PAPER; ctx.fillStyle = e.color;
    const ex = e.x * TILE + TILE / 2, ey = e.y * TILE + 8 - k * 26;
    ctx.strokeText(e.text, ex, ey); ctx.fillText(e.text, ex, ey);
  }
  ctx.globalAlpha = 1;
}

export function unitLabel(s: State, u: Unit): string {
  return unitDef(s, u).name;
}

/** A unit token as a small standalone picture, for menus. */
export function tokenCanvas(type: UnitType, color: string, ink: string, size = 44): HTMLCanvasElement {
  const c = document.createElement('canvas');
  const dpr = Math.min(3, window.devicePixelRatio || 1);
  c.width = c.height = size * dpr;
  c.style.width = c.style.height = `${size}px`;
  const ctx = c.getContext('2d')!;
  ctx.scale((size * dpr) / 44, (size * dpr) / 44);
  ctx.translate(22, 22);
  ctx.fillStyle = color; ctx.strokeStyle = INK; ctx.lineWidth = 2;
  ctx.beginPath(); ctx.arc(0, 0, 19, 0, Math.PI * 2); ctx.fill(); ctx.stroke();
  ctx.strokeStyle = ctx.fillStyle = ink; ctx.lineWidth = 2.4; ctx.lineCap = 'round'; ctx.lineJoin = 'round';
  glyph(ctx, type);
  return c;
}
