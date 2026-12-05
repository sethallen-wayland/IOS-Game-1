/** Small pictures for the things a realm earns. One set of shapes serves both the page (SVG) and the map (canvas). */
export type IconKind = 'food' | 'production' | 'gold' | 'lore' | 'culture' | 'mana' | 'fame';
interface IconDef { color: string; fill: string; line?: string }
const EDGE = '#17201c';
export const ICONS: Record<IconKind, IconDef> = {
  // a green apple
  food: { color: '#7cc24e', fill: 'M12 7.5c-4-2.3-8.500 0-8.500 5 0 5.200 4.300 9.500 8.500 8 4.200 1.500 8.500-2.800 8.500-8 0-5-4.500-7.300-8.500-5z', line: 'M12 7.5c0-2.200 1-4 3.200-4.800' },
  // a hammer
  production: { color: '#e8923f', fill: 'M3 9l6-6 5.5 5.5-2 2 8.5 8.5-3 3-8.5-8.5-1.5 1.500z', line: 'M6.5 6.500l5 5' },
  // a coin
  gold: { color: '#f3c94a', fill: 'M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18z', line: 'M12 7.500a4.5 4.5 0 1 0 0 9 4.5 4.5 0 0 0 0-9z' },
  // an open book
  lore: { color: '#62b6ea', fill: 'M2.5 6c3.2-1.6 6.3-1.6 9.5 0 3.2-1.6 6.3-1.6 9.5 0v13c-3.2-1.6-6.3-1.6-9.5 0-3.2-1.6-6.3-1.6-9.5 0z', line: 'M12 6v13 M5.5 9.500c1.5-.5 2.7-.5 4 0 M5.5 13c1.5-.5 2.7-.5 4 0 M14.5 9.500c1.3-.5 2.5-.5 4 0 M14.5 13c1.3-.5 2.5-.5 4 0' },
  // a temple front
  culture: { color: '#e884b8', fill: 'M12 2.500l9.5 5.500v2h-19v-2z M5 11h3v7H5z M10.5 11h3v7h-3z M16 11h3v7h-3z M3 18.500h18v3H3z' },
  // a cut crystal
  mana: { color: '#b684ea', fill: 'M12 2l6.5 7.500L12 22 5.5 9.500z', line: 'M5.5 9.500h13 M12 2l-2.5 7.500L12 22l2.5-12.500z' },
  // a laurel star
  fame: { color: '#f4ecd6', fill: 'M12 2.500l2.8 6 6.5.800-4.8 4.5 1.3 6.500L12 17l-5.8 3.3 1.3-6.500L2.7 9.300l6.5-.800z' },
};
const NS = 'http://www.w3.org/2000/svg';
/** An icon as a page element. */
export function icon(kind: IconKind, size = 14): SVGSVGElement {
  const d = ICONS[kind];
  const svg = document.createElementNS(NS, 'svg');
  svg.setAttribute('viewBox', '0 0 24 24'); svg.setAttribute('width', String(size)); svg.setAttribute('height', String(size));
  svg.setAttribute('class', `ico ico-${kind}`); svg.setAttribute('aria-hidden', 'true');
  svg.innerHTML = `<path d="${d.fill}" fill="${d.color}" stroke="${EDGE}" stroke-width="1.6" stroke-linejoin="round" stroke-linecap="round"/>` +
    (d.line ? `<path d="${d.line}" fill="none" stroke="${EDGE}" stroke-width="1.4" stroke-linecap="round" stroke-linejoin="round" opacity=".75"/>` : '');
  return svg;
}
const paths = new Map<string, Path2D>();
const path = (d: string) => { let p = paths.get(d); if (!p) paths.set(d, (p = new Path2D(d))); return p; };
/** Draws an icon on a canvas, centred on (x, y). */
export function drawIcon(ctx: CanvasRenderingContext2D, kind: IconKind, x: number, y: number, size: number): void {
  const d = ICONS[kind], k = size / 24;
  ctx.save();
  ctx.translate(x - size / 2, y - size / 2); ctx.scale(k, k);
  ctx.lineJoin = 'round'; ctx.lineCap = 'round';
  ctx.fillStyle = d.color; ctx.strokeStyle = EDGE; ctx.lineWidth = size < 14 ? 1.1 : 1.8;
  ctx.fill(path(d.fill)); ctx.stroke(path(d.fill));
  if (d.line) { ctx.globalAlpha *= 0.75; ctx.lineWidth = size < 14 ? 1.6 : 1.4; ctx.stroke(path(d.line)); }
  ctx.restore();
}
/** Icons and amounts in a row, centred on (x, y): the yield of a tile on the map. */
export function drawYields(ctx: CanvasRenderingContext2D, parts: [IconKind, number][], x: number, y: number): void {
  const shown = parts.filter((q) => q[1] > 0);
  if (!shown.length) return;
  const w = shown.length * 21 + 3;
  ctx.fillStyle = 'rgba(16,25,27,0.82)';
  ctx.beginPath(); ctx.roundRect(x - w / 2, y - 8, w, 16, 8); ctx.fill();
  ctx.font = '700 11px -apple-system, "Segoe UI", sans-serif'; ctx.textAlign = 'left'; ctx.textBaseline = 'middle'; ctx.fillStyle = '#f6f0de';
  shown.forEach(([kind, n], k) => {
    const lx = x - w / 2 + 3 + k * 21;
    drawIcon(ctx, kind, lx + 6, y, 13);
    ctx.fillText(String(n), lx + 13, y + 0.5);
  });
}
