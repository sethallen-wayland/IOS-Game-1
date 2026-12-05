import { TILE, TILT, type Camera } from './render';
import { ground, leastZoom } from './view3d';

/** Keeps the zoom close enough that the screen never shows more than one copy of the wrapping world. */
export function fitZoom(cam: Camera, vw: number, vh: number, w: number, h: number, three = false): void {
  const least = Math.max(0.3, three ? leastZoom(vw, vh, w, h) : Math.max(vw / (w * TILE), vh / (h * TILE * TILT)));
  cam.zoom = Math.min(Math.max(1.8, least), Math.max(least, cam.zoom));
}

/** Pan with one finger, pinch with two, tap to pick a tile. Mouse wheel zooms; right-click is the quick action. The map has no edges. */
export function attachCamera(
  el: HTMLElement,
  cam: Camera,
  world: () => { w: number; h: number },
  onTap: (tx: number, ty: number, quick: boolean) => void,
  onChange: () => void,
  three: () => boolean = () => false,
): () => void {
  const pts = new Map<number, { x: number; y: number }>();
  let moved = 0, pinch = 0, tapOk = false;
  const settle = () => {
    const b = world();
    fitZoom(cam, el.clientWidth, el.clientHeight, b.w, b.h, three());
    const W = b.w * TILE, H = b.h * TILE;
    cam.x = ((cam.x % W) + W) % W;
    cam.y = ((cam.y % H) + H) % H;
  };
  const toWorld = (cx: number, cy: number) => {
    const r = el.getBoundingClientRect();
    if (three()) return ground(cam, r.width, r.height, cx - r.left, cy - r.top);
    return { x: cam.x + (cx - r.left - r.width / 2) / cam.zoom, y: cam.y + (cy - r.top - r.height / 2) / cam.zoom / TILT };
  };
  const down = (e: PointerEvent) => {
    if (e.button === 2) return;
    el.setPointerCapture?.(e.pointerId);
    pts.set(e.pointerId, { x: e.clientX, y: e.clientY });
    if (pts.size === 1) { moved = 0; tapOk = true; }
    else { tapOk = false; const [a, b] = [...pts.values()]; pinch = Math.hypot(a.x - b.x, a.y - b.y); }
  };
  const move = (e: PointerEvent) => {
    const p = pts.get(e.pointerId);
    if (!p) return;
    const dx = e.clientX - p.x, dy = e.clientY - p.y;
    p.x = e.clientX; p.y = e.clientY;
    if (pts.size === 1) {
      moved += Math.abs(dx) + Math.abs(dy);
      if (moved > 10) {
        if (three()) { const a = toWorld(p.x - dx, p.y - dy), b = toWorld(p.x, p.y); cam.x -= b.x - a.x; cam.y -= b.y - a.y; }
        else { cam.x -= dx / cam.zoom; cam.y -= dy / cam.zoom / TILT; }
        settle(); onChange();
      }
    } else if (pts.size === 2) {
      const [a, b] = [...pts.values()];
      const d = Math.hypot(a.x - b.x, a.y - b.y);
      if (pinch > 0) { cam.zoom *= d / pinch; settle(); onChange(); }
      pinch = d;
    }
  };
  const up = (e: PointerEvent) => {
    if (!pts.has(e.pointerId)) return;
    pts.delete(e.pointerId);
    if (tapOk && moved <= 10 && pts.size === 0 && e.type === 'pointerup') {
      const w = toWorld(e.clientX, e.clientY);
      onTap(Math.floor(w.x / TILE), Math.floor(w.y / TILE), false);
    }
    if (pts.size < 2) pinch = 0;
  };
  const wheel = (e: WheelEvent) => {
    e.preventDefault();
    cam.zoom *= e.deltaY < 0 ? 1.1 : 0.9;
    settle(); onChange();
  };
  const menu = (e: MouseEvent) => {
    e.preventDefault();
    const w = toWorld(e.clientX, e.clientY);
    onTap(Math.floor(w.x / TILE), Math.floor(w.y / TILE), true);
  };
  el.addEventListener('pointerdown', down);
  el.addEventListener('pointermove', move);
  el.addEventListener('pointerup', up);
  el.addEventListener('pointercancel', up);
  el.addEventListener('wheel', wheel, { passive: false });
  el.addEventListener('contextmenu', menu);
  return () => {
    el.removeEventListener('pointerdown', down);
    el.removeEventListener('pointermove', move);
    el.removeEventListener('pointerup', up);
    el.removeEventListener('pointercancel', up);
    el.removeEventListener('wheel', wheel);
    el.removeEventListener('contextmenu', menu);
  };
}
