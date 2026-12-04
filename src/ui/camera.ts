import { TILE, type Camera } from './render';

/** Pan with one finger, pinch with two, tap to pick a tile. Mouse wheel zooms on desktop. */
export function attachCamera(
  el: HTMLElement,
  cam: Camera,
  bounds: () => { w: number; h: number },
  onTap: (tx: number, ty: number) => void,
  onChange: () => void,
): () => void {
  const pts = new Map<number, { x: number; y: number }>();
  let moved = 0, pinch = 0, tapOk = false;
  const clamp = () => {
    const b = bounds();
    cam.zoom = Math.min(1.8, Math.max(0.3, cam.zoom));
    cam.x = Math.min(b.w * TILE + 60, Math.max(-60, cam.x));
    cam.y = Math.min(b.h * TILE + 60, Math.max(-60, cam.y));
  };
  const toWorld = (cx: number, cy: number) => {
    const r = el.getBoundingClientRect();
    return { x: cam.x + (cx - r.left - r.width / 2) / cam.zoom, y: cam.y + (cy - r.top - r.height / 2) / cam.zoom };
  };
  const down = (e: PointerEvent) => {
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
      if (moved > 10) { cam.x -= dx / cam.zoom; cam.y -= dy / cam.zoom; clamp(); onChange(); }
    } else if (pts.size === 2) {
      const [a, b] = [...pts.values()];
      const d = Math.hypot(a.x - b.x, a.y - b.y);
      if (pinch > 0) { cam.zoom *= d / pinch; clamp(); onChange(); }
      pinch = d;
    }
  };
  const up = (e: PointerEvent) => {
    if (!pts.has(e.pointerId)) return;
    pts.delete(e.pointerId);
    if (tapOk && moved <= 10 && pts.size === 0 && e.type === 'pointerup') {
      const w = toWorld(e.clientX, e.clientY);
      onTap(Math.floor(w.x / TILE), Math.floor(w.y / TILE));
    }
    if (pts.size < 2) pinch = 0;
  };
  const wheel = (e: WheelEvent) => {
    e.preventDefault();
    cam.zoom *= e.deltaY < 0 ? 1.1 : 0.9;
    clamp(); onChange();
  };
  el.addEventListener('pointerdown', down);
  el.addEventListener('pointermove', move);
  el.addEventListener('pointerup', up);
  el.addEventListener('pointercancel', up);
  el.addEventListener('wheel', wheel, { passive: false });
  return () => {
    el.removeEventListener('pointerdown', down);
    el.removeEventListener('pointermove', move);
    el.removeEventListener('pointerup', up);
    el.removeEventListener('pointercancel', up);
    el.removeEventListener('wheel', wheel);
  };
}
