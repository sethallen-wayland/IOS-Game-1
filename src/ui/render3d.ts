import * as THREE from 'three';
import {
  canSeeUnit, cityMaxHp, idx, isCivilian, NEUTRAL, RACES, UNITS, QUARTERS, RESOURCE_KIND, resourceVisible, tileYield, tileYieldAt,
  type City, type State, type Tile, type Unit,
} from '../engine';
import {
  badge, cityBanner, DARK_COLOR, EDGE, HEX, HEX_H, hexNeighbor, INK, spareLink, jit, NEUTRAL_COLOR, RAIDER_COLOR, RES_COLOR, ROW, quarterSign, slash, TERRAIN, TILE, type View,
} from './render';
import { drawYields } from './icons';
import { disposeFigures, figureFor, type Folk } from './figures';
import { FOV, ground, project, rig, type Rig } from './view3d';

export interface Stage {
  draw(s: State, v: View, ctx: CanvasRenderingContext2D): void;
  resize(w: number, h: number, dpr: number): void;
  dispose(): void;
}

/** The scene is measured in tile widths: a hex is 1 wide and HZ deep, rows are RZ apart, odd rows sit half a tile to the east. */
const RZ = ROW / TILE, HZ = HEX_H / TILE;
/** How far east or west of its centre a tile reaches at `dz` north or south of it, less a margin. */
const reach = (dz: number, m = 0) => Math.max(0, Math.min(0.5, (HZ / 2 - Math.abs(dz)) * Math.sqrt(3)) - m);
/** Keeps an offset from a tile's centre inside its hex. */
const inside = (dx: number, dz: number, m = 0.04) => Math.max(-reach(dz, m), Math.min(reach(dz, m), dx));
const BG = 0x0e1719;
const height = (t: Tile) => (t.terrain === 'ocean' ? -0.17 : t.terrain === 'coast' ? -0.1 : t.terrain === 'packice' ? -0.08 : t.terrain === 'mountain' ? 0.12 : t.terrain === 'glacier' ? 0.06 : t.hills ? 0.13 : 0);
const isWet = (t: Tile) => t.terrain === 'coast' || t.terrain === 'ocean' || t.terrain === 'packice';

/** Many copies of one shape, placed afresh each frame. */
class Batch {
  mesh: THREE.InstancedMesh;
  n = 0;
  private m = new THREE.Matrix4(); private q = new THREE.Quaternion(); private p = new THREE.Vector3(); private sc = new THREE.Vector3();
  private static UP = new THREE.Vector3(0, 1, 0);
  constructor(scene: THREE.Scene, geo: THREE.BufferGeometry, mat: THREE.Material, private cap: number) {
    this.mesh = new THREE.InstancedMesh(geo, mat, cap);
    this.mesh.frustumCulled = false;
    this.mesh.setColorAt(0, new THREE.Color(1, 1, 1));
    scene.add(this.mesh);
  }
  reset() { this.n = 0; }
  add(x: number, y: number, z: number, sx: number, sy: number, sz: number, ry: number, c: THREE.Color) {
    if (this.n >= this.cap) return;
    this.q.setFromAxisAngle(Batch.UP, ry);
    this.m.compose(this.p.set(x, y, z), this.q, this.sc.set(sx, sy, sz));
    this.mesh.setMatrixAt(this.n, this.m);
    this.mesh.setColorAt(this.n, c);
    this.n++;
  }
  done() {
    this.mesh.count = this.n;
    this.mesh.instanceMatrix.needsUpdate = true;
    if (this.mesh.instanceColor) this.mesh.instanceColor.needsUpdate = true;
  }
}

/** How each people builds. `roof`: pyr = pitched, spire = tall and thin, flat = slab, mound = turf burrow, step = stepped pyramid. */
interface Style { wall: number; roof: 'pyr' | 'spire' | 'flat' | 'mound' | 'step'; tint: number; keep: number; own: number }
const STYLES: Record<string, Style> = {
  humans: { wall: 0xf1e6cc, roof: 'pyr', tint: 0xb5482e, keep: 0.36, own: 0.75 },
  elves: { wall: 0xa8875a, roof: 'spire', tint: 0x3f8a4a, keep: 0.42, own: 0.35 },
  dwarves: { wall: 0x9a9a9c, roof: 'flat', tint: 0x6d6f73, keep: 0.3, own: 0.6 },
  orcs: { wall: 0x6e5236, roof: 'pyr', tint: 0x7a5a3a, keep: 0.3, own: 0.3 },
  darkelves: { wall: 0x5d566e, roof: 'spire', tint: 0x2c2440, keep: 0.5, own: 0.45 },
  lizardfolk: { wall: 0xd8c08a, roof: 'step', tint: 0xc9a968, keep: 0.34, own: 0.5 },
  halflings: { wall: 0xe9dcbb, roof: 'mound', tint: 0x6fae4c, keep: 0.22, own: 0.2 },
  drakkull: { wall: 0xd9d3c8, roof: 'spire', tint: 0x8c1c1c, keep: 0.52, own: 0.6 },
  neutral: { wall: 0xe4dac4, roof: 'pyr', tint: 0x8a8170, keep: 0.3, own: 0.5 },
  dark: { wall: 0x3a3348, roof: 'spire', tint: 0x1c1626, keep: 0.6, own: 0.3 },
};
const HOUSES: [number, number][] = [[-0.2, -0.12], [0.06, -0.22], [0.24, -0.04], [-0.26, 0.12], [0.2, 0.2], [-0.04, 0.26], [0, 0.02]];

/** Builds the 3D map view on a canvas, or returns null when the device cannot draw one. */
export function createStage(canvas: HTMLCanvasElement): Stage | null {
  let renderer: THREE.WebGLRenderer;
  try { renderer = new THREE.WebGLRenderer({ canvas, antialias: true, powerPreference: 'high-performance' }); } catch { return null; }
  const scene = new THREE.Scene();
  scene.background = new THREE.Color(BG);
  const fog = new THREE.Fog(BG, 10, 40);
  scene.fog = fog;
  const camera = new THREE.PerspectiveCamera((FOV * 180) / Math.PI, 1, 0.1, 400);
  scene.add(new THREE.HemisphereLight(0xdfeeff, 0x4a4436, 1.15));
  const sun = new THREE.DirectionalLight(0xfff1d6, 1.9);
  sun.position.set(-0.55, 1, 0.5);
  scene.add(sun);

  const lambert = () => new THREE.MeshLambertMaterial({ color: 0xffffff });
  // a hex prism, 1 wide across its flat sides, with points to the north and south
  const hex = new THREE.CylinderGeometry(HZ / 2, HZ / 2, 1, 6).translate(0, -0.5, 0);
  const box = new THREE.BoxGeometry(1, 1, 1).translate(0, 0.5, 0);
  const cone = (seg: number, turn = 0) => new THREE.ConeGeometry(1, 1, seg).rotateY(turn).translate(0, 0.5, 0);
  const land = new Batch(scene, hex, new THREE.MeshLambertMaterial({ color: 0xffffff, flatShading: true }), 7000);
  const water = new Batch(scene, hex, new THREE.MeshPhongMaterial({ color: 0xffffff, shininess: 70, specular: 0x335566, flatShading: true }), 7000);
  const trees = new Batch(scene, cone(6), lambert(), 9000);
  const peaks = new Batch(scene, cone(5, 0.4), new THREE.MeshLambertMaterial({ color: 0xffffff, flatShading: true }), 1500);
  const bumps = new Batch(scene, new THREE.SphereGeometry(1, 10, 6, 0, Math.PI * 2, 0, Math.PI / 2), lambert(), 3000);
  const boxes = new Batch(scene, box, lambert(), 4000);
  const roofs = new Batch(scene, cone(4, Math.PI / 4), new THREE.MeshLambertMaterial({ color: 0xffffff, flatShading: true }), 3000);
  const strips = new Batch(scene, box, lambert(), 6000);
  const spires = new Batch(scene, cone(8), lambert(), 2500);
  const batches = [land, water, trees, peaks, bumps, boxes, roofs, strips, spires];

  // unit pieces: a modelled figure on a disc in its realm's colour
  const baseGeo = new THREE.CylinderGeometry(0.27, 0.3, 0.035, 24).translate(0, 0.018, 0);
  const hullGeo = new THREE.BoxGeometry(0.62, 0.12, 0.4).translate(0, 0.0, 0);
  const hullMat = new THREE.MeshLambertMaterial({ color: 0x6b4f2e });
  const figMat = new THREE.MeshLambertMaterial({ vertexColors: true }), figSpent = new THREE.MeshLambertMaterial({ vertexColors: true, color: 0x7a8082 });
  const plain = new Map<string, THREE.MeshLambertMaterial>();
  const plainMat = (color: string) => {
    let m = plain.get(color);
    if (!m) plain.set(color, (m = new THREE.MeshLambertMaterial({ color })));
    return m;
  };
  interface Piece { g: THREE.Group; base: THREE.Mesh; fig: THREE.Mesh; hull: THREE.Mesh }
  const pieces: Piece[] = [];
  const piece = (k: number): Piece => {
    while (pieces.length <= k) {
      const g = new THREE.Group();
      const base = new THREE.Mesh(baseGeo), fig = new THREE.Mesh(undefined, figMat), hull = new THREE.Mesh(hullGeo, hullMat);
      fig.position.y = 0.035; fig.rotation.y = 0.35;
      g.add(base, fig, hull); scene.add(g);
      pieces.push({ g, base, fig, hull });
    }
    return pieces[k];
  };

  const col = new THREE.Color(), col2 = new THREE.Color();
  const terrainColor: Record<string, THREE.Color> = {};
  for (const k in TERRAIN) terrainColor[k] = new THREE.Color(TERRAIN[k as Tile['terrain']]);
  const DARKTILE = new THREE.Color(0x15262a), CREAM = new THREE.Color(0xf1e6cc), STONE = new THREE.Color(0xa9a394), SNOW = new THREE.Color(0xf7f7f2);
  const ROCK = new THREE.Color(0x8b8272), RIVER = new THREE.Color(0x3f9fc0), ROAD = new THREE.Color(0xcdb07a), TREE = new THREE.Color(0x2c6e3c), TREE2 = new THREE.Color(0x4a9450);
  const MARSH = new THREE.Color(0x2f7a78), RUINED = new THREE.Color(0x8f8674);
  const JUNGLE = new THREE.Color(0x1d5a2c), JUNGLE2 = new THREE.Color(0x2f7f3a), OASIS = new THREE.Color(0x3f9fb5), ASH = new THREE.Color(0x4e4748);
  const REEF = new THREE.Color(0xe8806a), REEF2 = new THREE.Color(0xf2c27e), BLIGHT = new THREE.Color(0x5a4a66), LAVA = new THREE.Color(0xff5a1f), BASALT = new THREE.Color(0x4a3c38);
  const BARK = new THREE.Color(0x5a4126), DEADWOOD = new THREE.Color(0x2e2633);
  let W = 1, Hh = 1;

  function draw(s: State, v: View, ctx: CanvasRenderingContext2D): void {
    const p = s.players[v.player];
    const r: Rig = rig(v.cam, v.width, v.height);
    camera.aspect = r.aspect; camera.position.set(r.cx, r.cy, r.cz); camera.lookAt(r.tx, 0, r.tz); camera.updateProjectionMatrix();
    fog.near = r.dist * 1.5; fog.far = r.dist * 3;
    const a = ground(v.cam, v.width, v.height, 0, 0), b = ground(v.cam, v.width, v.height, v.width, 0), c = ground(v.cam, v.width, v.height, 0, v.height);
    const x0 = Math.floor(a.x / TILE) - 2, x1 = Math.floor(b.x / TILE) + 1, y0 = Math.floor(a.y / ROW) - 2, y1 = Math.floor(c.y / ROW) + 2;
    /** Centre of a tile on the ground, east and south. */
    const ctrX = (tx: number, ty: number) => tx + (ty & 1 ? 1 : 0.5), ctrZ = (ty: number) => ty * RZ + HZ / 2;
    const known = (i: number) => p.explored[i] === 1;
    const owners = new Map<number, number>();
    for (const cty of s.cities) owners.set(cty.id, cty.owner);
    const ownerAt = (tx: number, ty: number): number | undefined => {
      const i = idx(s, tx, ty), t = s.tiles[i];
      if (t.city === undefined || !known(i) || (v.hidden && v.hidden[i])) return undefined;
      return owners.get(t.city);
    };
    const colorOf = (o: number) => (o === NEUTRAL ? NEUTRAL_COLOR : RACES[s.players[o].race].color);
    const cityAtI = new Map<number, City>();
    for (const cty of s.cities) cityAtI.set(idx(s, cty.x, cty.y), cty);
    const each = (f: (tx: number, ty: number, i: number) => void) => { for (let ty = y0; ty <= y1; ty++) for (let tx = x0; tx <= x1; tx++) f(tx, ty, idx(s, tx, ty)); };
    const hAt = (i: number) => (known(i) ? height(s.tiles[i]) : -0.06);
    const lit = (i: number) => (v.vis[i] ? 1 : 0.6);
    for (const bt of batches) bt.reset();

    each((tx, ty, i) => {
      const cx = ctrX(tx, ty), cz = ctrZ(ty);
      if (!known(i)) { land.add(cx, -0.06, cz, 1, 0.6, 1, 0, DARKTILE); return; }
      const t = s.tiles[i], h = height(t), k = lit(i);
      col.copy(terrainColor[t.terrain]);
      if (t.feature === 'forest') col.lerp(TREE, 0.25);
      if (t.feature === 'marsh') col.lerp(MARSH, 0.5);
      if (t.feature === 'jungle') col.lerp(JUNGLE, 0.35);
      if (t.feature === 'oasis') col.lerp(JUNGLE2, 0.25);
      if (t.feature === 'ashfield') col.lerp(ASH, 0.55);
      if (t.feature === 'blightmoor') col.lerp(BLIGHT, 0.6);
      const o = ownerAt(tx, ty);
      if (o !== undefined && v.lens.borders) col.lerp(col2.set(colorOf(o)), isWet(t) ? 0.08 : 0.16);
      col.multiplyScalar(k);
      (isWet(t) ? water : land).add(cx, h, cz, 0.985, 0.6, 0.985, 0, col);
      const concealed = !!(v.hidden && v.hidden[i]);
      const cty = cityAtI.get(i);
      if (t.terrain === 'mountain') {
        const pk: [number, number, number, number][] = [[0.36 + jit(i, 1) * 0.08, 0.42, 0.33, 0.7], [0.68, 0.62 + jit(i, 2) * 0.08, 0.26, 0.52]];
        for (const [px, pz, rad, hi] of pk) {
          peaks.add(cx - 0.5 + px, h, cz - 0.5 + pz, rad, hi, rad, jit(i, 3) * 3, col.copy(t.volcano ? BASALT : ROCK).multiplyScalar(k));
          peaks.add(cx - 0.5 + px, h + hi * 0.6, cz - 0.5 + pz, rad * 0.42, hi * 0.41, rad * 0.42, jit(i, 3) * 3, col.copy(t.volcano ? LAVA : SNOW).multiplyScalar(k));
        }
      } else if (t.hills && !cty && !t.quarter) {
        for (let n = 0; n < 3; n++) {
          col.copy(terrainColor[t.terrain]).multiplyScalar(k * (0.92 + jit(i, n + 40) * 0.14));
          const dz = (jit(i, n + 7) - 0.5) * 0.56;
          bumps.add(cx + inside((jit(i, n) - 0.5) * 0.5, dz, 0.22), h - 0.01, cz + dz, 0.2 + jit(i, n + 2) * 0.08, 0.09 + jit(i, n + 5) * 0.05, 0.17, 0, col);
        }
      }
      if (t.feature === 'jungle' && !cty && !t.quarter) {
        // broad round crowns on tall trunks
        for (let n = 0; n < 7; n++) {
          const dz = (jit(i, n + 9) - 0.5) * 0.86, sz = 0.9 + jit(i, n + 20) * 0.5;
          const px = cx + inside((jit(i, n) - 0.5) * 0.8, dz, 0.12), pz = cz + dz;
          trees.add(px, h, pz, 0.03 * sz, 0.2 * sz, 0.03 * sz, 0, col.copy(BARK).multiplyScalar(k));
          col.copy(JUNGLE).lerp(JUNGLE2, jit(i, n + 30)).multiplyScalar(k);
          bumps.add(px, h + 0.16 * sz, pz, 0.13 * sz, 0.1 * sz, 0.13 * sz, 0, col);
        }
      }
      if (t.feature === 'oasis' && !cty && !t.quarter) {
        water.add(cx, h + 0.012, cz, 0.42, 0.6, 0.32, 0.4, col.copy(OASIS).multiplyScalar(k));
        for (const [ox, oz] of [[-0.24, -0.12], [0.22, 0.16], [0.18, -0.2]]) {
          trees.add(cx + ox, h, cz + oz, 0.025, 0.28, 0.025, 0, col.copy(BARK).multiplyScalar(k));
          bumps.add(cx + ox, h + 0.27, cz + oz, 0.12, 0.05, 0.12, 0, col.copy(JUNGLE2).multiplyScalar(k));
        }
      }
      if (t.feature === 'reef') {
        for (let n = 0; n < 6; n++) {
          const dz = (jit(i, n + 50) - 0.5) * 0.7;
          col.copy(REEF).lerp(REEF2, jit(i, n + 60)).multiplyScalar(k);
          bumps.add(cx + inside((jit(i, n + 40) - 0.5) * 0.7, dz, 0.12), h + 0.005, cz + dz, 0.07 + jit(i, n) * 0.04, 0.04, 0.06, 0, col);
        }
      }
      if (t.feature === 'blightmoor' && !cty && !t.quarter) {
        for (let n = 0; n < 5; n++) {
          const dz = (jit(i, n + 70) - 0.5) * 0.7;
          trees.add(cx + inside((jit(i, n + 80) - 0.5) * 0.7, dz, 0.12), h, cz + dz, 0.02, 0.18 + jit(i, n) * 0.1, 0.02, 0, col.copy(DEADWOOD).multiplyScalar(k));
        }
      }
      if (t.feature === 'forest' && !cty && !t.quarter) {
        for (let n = 0; n < 7; n++) {
          const dz = (jit(i, n + 9) - 0.5) * 0.86, sz = 0.8 + jit(i, n + 20) * 0.5;
          const px = cx + inside((jit(i, n) - 0.5) * 0.8, dz, 0.1), pz = cz + dz;
          col.copy(TREE).lerp(TREE2, jit(i, n + 30)).multiplyScalar(k);
          trees.add(px, h, pz, 0.1 * sz, 0.26 * sz, 0.1 * sz, 0, col);
          trees.add(px, h + 0.14 * sz, pz, 0.075 * sz, 0.22 * sz, 0.075 * sz, 0.5, col);
        }
      }
      // rivers and roads: each tile lays the half that lies on it
      const strip = (e: number, wd: number, c3: THREE.Color, lift: number) => {
        const [nx, ny] = hexNeighbor(tx, ty, e);
        const dx = ctrX(nx, ny) - cx, dy = ctrZ(ny) - cz, len = 0.5 * Math.hypot(dx, dy);
        col.copy(c3).multiplyScalar(k);
        strips.add(cx + dx * 0.25, h + lift, cz + dy * 0.25, len + wd * 0.5, 0.012, wd, -Math.atan2(dy, dx), col);
      };
      const nb = (e: number) => { const [nx, ny] = hexNeighbor(tx, ty, e); return idx(s, nx, ny); };
      const isRiver = (q: Tile) => q.river, isRoad = (q: Tile) => q.road;
      if (t.river) {
        let ends = 0, mouth = false;
        for (let e = 0; e < 6; e++) if (s.tiles[nb(e)].river) ends++;
        // a river reaches the sea once, where it ends
        for (let e = 0; e < 6; e++) { const nt = s.tiles[nb(e)]; if (nt.river ? !spareLink(s, tx, ty, e, isRiver) : isWet(nt) && ends <= 1 && !mouth && (mouth = true)) strip(e, 0.13, RIVER, 0.004); }
      }
      if (t.road) for (let e = 0; e < 6; e++) { const n = nb(e); if (s.tiles[n].road ? !spareLink(s, tx, ty, e, isRoad) : cityAtI.has(n)) strip(e, 0.07, ROAD, 0.012); }
      if (cty && !concealed) {
        const race = cty.owner === NEUTRAL ? null : RACES[s.players[cty.owner].race];
        const st = STYLES[cty.dark ? 'dark' : race ? race.id : 'neutral'];
        const flagC = new THREE.Color(race ? race.color : cty.dark ? DARK_COLOR : NEUTRAL_COLOR);
        const roofC = new THREE.Color(st.tint).lerp(flagC, st.own).multiplyScalar(k), wallC = new THREE.Color(st.wall).multiplyScalar(k);
        const n = Math.min(HOUSES.length - 1, 2 + Math.floor(cty.size / 2));
        const house = (ox: number, oz: number, wv: number, hv: number, tall: number) => {
          const x = cx + ox, z = cz + oz;
          if (st.roof === 'mound') { bumps.add(x, h, z, wv * 0.95, hv * 1.1, wv * 0.95, 0, roofC); boxes.add(x, h, z + wv * 0.8, wv * 0.5, hv * 0.55, 0.03, 0, wallC); return; }
          if (st.roof === 'step') { for (let q = 0; q < 3; q++) boxes.add(x, h + (hv * q) / 2.2, z, wv * (1.5 - q * 0.42), hv / 2.2, wv * (1.5 - q * 0.42), 0, q === 2 ? roofC : wallC); return; }
          boxes.add(x, h, z, wv, hv, wv, 0, wallC);
          if (st.roof === 'flat') boxes.add(x, h + hv, z, wv * 1.14, 0.03, wv * 1.14, 0, roofC);
          else if (st.roof === 'spire') spires.add(x, h + hv, z, wv * 0.62, tall * 1.9, wv * 0.62, 0, roofC);
          else roofs.add(x, h + hv, z, wv * 0.92, tall, wv * 0.92, 0, roofC);
        };
        for (let q = 0; q < n; q++) { const [ox, oz] = HOUSES[q]; house(ox, oz, 0.15, 0.12 + jit(i, q) * 0.06, 0.12); }
        // the keep, flying the owner's colours
        const [kx, kz] = HOUSES[HOUSES.length - 1], kh = st.keep * (cty.capital ? 1.2 : 0.9);
        house(kx, kz, 0.2, kh, 0.2);
        const top = h + kh + (st.roof === 'spire' ? 0.36 : st.roof === 'pyr' ? 0.2 : st.roof === 'step' ? -kh * 0.1 : 0.03);
        boxes.add(cx + kx, top, cz + kz, 0.014, 0.2, 0.014, 0, col.set(0x3a3128).multiplyScalar(k));
        boxes.add(cx + kx + 0.065, top + 0.11, cz + kz, 0.12, 0.08, 0.012, 0, col.copy(flagC).multiplyScalar(k));
        if (cty.buildings.includes('walls')) {
          const sc = col.copy(STONE).lerp(new THREE.Color(st.wall), 0.35).multiplyScalar(k);
          for (const [ox, oz, sx, sz] of [[0, -0.34, 0.68, 0.05], [-0.21, 0.34, 0.26, 0.05], [0.21, 0.34, 0.26, 0.05], [-0.34, 0, 0.05, 0.68], [0.34, 0, 0.05, 0.68]]) boxes.add(cx + ox, h, cz + oz, sx, 0.11, sz, 0, sc);
          for (const [ox, oz] of [[-0.34, -0.34], [0.34, -0.34], [-0.34, 0.34], [0.34, 0.34]]) { boxes.add(cx + ox, h, cz + oz, 0.1, 0.17, 0.1, 0, sc); spires.add(cx + ox, h + 0.17, cz + oz, 0.07, 0.09, 0.07, 0, roofC); }
        }
      } else if (t.quarter && !concealed && o !== undefined) {
        const race = o === NEUTRAL ? null : RACES[s.players[o].race];
        boxes.add(cx, h, cz, 0.42, 0.18, 0.34, 0, col.copy(t.pillaged ? RUINED : CREAM).multiplyScalar(k));
        roofs.add(cx, h + 0.18, cz, 0.33, 0.16, 0.27, 0, col.set(t.pillaged ? '#6f685a' : race ? race.color : NEUTRAL_COLOR).multiplyScalar(k));
      }
    });
    // units
    const mil = new Map<number, Unit>(), civ = new Map<number, Unit>();
    for (const u of s.units) if (canSeeUnit(s, v.player, u)) (isCivilian(u) ? civ : mil).set(idx(s, u.x, u.y), u);
    let used = 0;
    const shown: { u: Unit; x: number; y: number; z: number; sc: number; tx: number; ty: number }[] = [];
    each((tx, ty, i) => {
      if (!v.vis[i]) return;
      const inCity = cityAtI.has(i);
      if (inCity && v.hidden && v.hidden[i]) return;
      for (const u of [civ.get(i), mil.get(i)]) {
        if (!u) continue;
        const cv = isCivilian(u), h = hAt(i) + (inCity ? 0 : 0);
        const sc = cv ? 0.66 : inCity ? 0.8 : 1;
        const x = ctrX(tx, ty) + (cv ? -0.24 : inCity ? 0.24 : 0), z = ctrZ(ty) + (cv ? 0.22 : inCity ? -0.24 : 0.06);
        const pc = piece(used++);
        const race = u.owner === NEUTRAL ? null : RACES[s.players[u.owner].race];
        const color = race ? race.color : u.roams === 'thrall' ? DARK_COLOR : u.roams ? RAIDER_COLOR : NEUTRAL_COLOR;
        const mine = u.owner === v.player, spent = mine && u.moves <= 0 && (cv || u.attacksLeft <= 0);
        pc.g.visible = true; pc.g.position.set(x, Math.max(h, u.embarked ? -0.06 : h), z); pc.g.scale.setScalar(sc);
        const def = UNITS[u.type], afloat = def.cls === 'naval', flying = !!def.flying;
        const folk: Folk = race ? s.players[u.owner].race : u.roams === 'thrall' ? 'thrall' : u.roams || s.tiles[i].lair ? 'raider' : 'neutral';
        pc.base.material = plainMat(def.hero ? '#d9a514' : color);
        pc.base.visible = !afloat && !u.embarked;
        pc.fig.geometry = figureFor(u.type, folk, color);
        pc.fig.material = spent ? figSpent : figMat;
        pc.fig.position.y = flying ? 0.2 : u.embarked ? 0.06 : 0.035;
        pc.fig.scale.setScalar(u.embarked ? 0.8 : 1);
        pc.hull.visible = u.embarked;
        shown.push({ u, x, y: pc.g.position.y, z, sc, tx, ty });
      }
    });
    for (let k = used; k < pieces.length; k++) pieces[k].g.visible = false;
    for (const bt of batches) bt.done();
    renderer.render(scene, camera);

    // ---- labels, borders and markers, drawn flat over the scene ----
    const dpr = ctx.canvas.width / Math.max(1, v.width);
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    ctx.clearRect(0, 0, v.width, v.height);
    const at = (X: number, Y: number, Z: number, f: (k: number) => void) => {
      const q = project(r, X, Y, Z);
      ctx.save(); ctx.translate(q.x, q.y); ctx.scale(q.k / TILE, q.k / TILE); f(q.k); ctx.restore();
    };
    const pts = (tx: number, ty: number, h: number, inset: number): [number, number][] => {
      const cx = ctrX(tx, ty), cz = ctrZ(ty), f = (1 - inset * 2) / TILE;
      return HEX.map(([ox, oz]) => { const q = project(r, cx + ox * f, h, cz + oz * f); return [q.x, q.y] as [number, number]; });
    };
    const path = (tx: number, ty: number, h: number, inset: number) => { const q = pts(tx, ty, h, inset); ctx.beginPath(); q.forEach(([x, y], n) => (n ? ctx.lineTo(x, y) : ctx.moveTo(x, y))); ctx.closePath(); };
    const scale = (tx: number, ty: number) => project(r, ctrX(tx, ty), 0, ctrZ(ty)).k / TILE;
    const pulse = 0.5 + 0.5 * Math.sin(v.now / 220);
    const detail = v.cam.zoom >= 0.45;
    ctx.lineCap = 'round'; ctx.lineJoin = 'round';
    each((tx, ty, i) => {
      if (!known(i)) return;
      const t = s.tiles[i], h = height(t) + 0.01, k = scale(tx, ty), cx = ctrX(tx, ty), cz = ctrZ(ty);
      const o = ownerAt(tx, ty);
      if (o !== undefined && v.lens.borders) {
        // the sides that face a tile of another owner, or of none
        const q = pts(tx, ty, h, 0.04);
        ctx.strokeStyle = colorOf(o); ctx.lineWidth = 3.4 * k;
        ctx.beginPath();
        for (let e = 0; e < 6; e++) {
          const [nx, ny] = hexNeighbor(tx, ty, e);
          if (ownerAt(nx, ny) === o) continue;
          ctx.moveTo(q[EDGE[e][0]][0], q[EDGE[e][0]][1]); ctx.lineTo(q[EDGE[e][1]][0], q[EDGE[e][1]][1]);
        }
        ctx.stroke();
      }
      if (v.worked?.has(i)) at(cx, h, cz, () => { ctx.fillStyle = 'rgba(255,252,240,0.9)'; ctx.strokeStyle = INK; ctx.lineWidth = 1.5; ctx.beginPath(); ctx.ellipse(0, 0, 7, 4.5, 0, 0, Math.PI * 2); ctx.fill(); ctx.stroke(); });
      if (v.moves?.has(i)) {
        ctx.fillStyle = 'rgba(255,255,255,0.22)'; path(tx, ty, h, 0.07); ctx.fill();
        at(cx, h, cz, () => { ctx.fillStyle = 'rgba(255,255,255,0.95)'; ctx.beginPath(); ctx.ellipse(0, 0, 6, 4, 0, 0, Math.PI * 2); ctx.fill(); });
      }
      const sp = v.spots?.get(i);
      if (sp !== undefined) {
        ctx.fillStyle = 'rgba(240,199,94,0.5)'; path(tx, ty, h, 0.07); ctx.fill();
        ctx.strokeStyle = INK; ctx.lineWidth = 2 * k; ctx.stroke();
        if (sp >= 0) at(cx, h, cz, () => { ctx.fillStyle = INK; ctx.font = '700 20px Georgia, serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.fillText(`+${sp}`, 0, 0); });
      }
      const cty = cityAtI.get(i), concealed = !!(v.hidden && v.hidden[i]);
      if (cty && v.cityTargets.has(cty.id)) {
        const hot = v.pending?.city === cty.id;
        ctx.strokeStyle = hot ? '#ff5a3c' : '#e0492f'; ctx.lineWidth = (hot ? 5 : 3 + pulse) * k; path(tx, ty, h, 0.05); ctx.stroke();
      }
      if (detail && !cty) {
        if (t.quarter && !concealed && o !== undefined) at(cx, h + 0.34, cz, () => {
          quarterSign(ctx, t.quarter!, 0, -6);
          if (t.pillaged) slash(ctx, 0, 4);
        });
        if (t.resource && v.lens.resources && resourceVisible(s, v.player, t)) at(cx + 0.22, h, cz - 0.22, () => badge(ctx, 0, 0, t.resource!, RES_COLOR[RESOURCE_KIND[t.resource!]], '#fff'));
        if (t.ruin) at(cx - 0.2, h, cz + 0.26, () => badge(ctx, 0, 0, 'ruin', '#d8cfc0', INK));
        if (t.lair) at(cx - 0.2, h, cz + 0.26, () => badge(ctx, 0, 0, 'lair', RAIDER_COLOR, '#fff'));
        if (t.improvement && !concealed) at(cx - 0.2, h, cz - 0.22, () => { badge(ctx, 0, 0, t.improvement!, t.pillaged ? '#b7ab95' : '#fffaf0', INK, true); if (t.pillaged) slash(ctx, 0, 0); });
      }
      if (v.lens.yields && detail && v.vis[i]) at(cx, h, cz + 0.3, () => {
        const y = concealed ? tileYield(s, v.player, { ...t, improvement: undefined, quarter: undefined }) : tileYieldAt(s, v.player, i);
        drawYields(ctx, [['food', y.food], ['production', y.production], ['gold', y.gold], ['mana', y.mana]], 0, 0);
      });
      if (i === v.selected) {
        ctx.strokeStyle = INK; ctx.lineWidth = 6 * k; path(tx, ty, h, 0.04); ctx.stroke();
        ctx.strokeStyle = '#ffd866'; ctx.lineWidth = 3 * k; ctx.stroke();
      }
    });
    for (const q of shown) {
      const { u } = q;
      if (v.unitTargets.has(u.id)) {
        const hot = v.pending?.unit === u.id, k = scale(q.tx, q.ty);
        ctx.strokeStyle = hot ? '#ff5a3c' : '#e0492f'; ctx.lineWidth = (hot ? 5 : 3 + pulse) * k; path(q.tx, q.ty, q.y + 0.01, 0.09); ctx.stroke();
      }
      const mine = u.owner === v.player, cv = isCivilian(u);
      if (u.hp < 100 || (u.fortified > 0 && !cv) || (mine && u.promos.length < [15, 45, 90].filter((x) => u.xp >= x).length)) at(q.x, q.y, q.z + 0.3 * q.sc, () => {
        ctx.scale(q.sc, q.sc);
        if (u.hp < 100) {
          ctx.fillStyle = INK; ctx.fillRect(-16, -3, 32, 6);
          ctx.fillStyle = u.hp > 60 ? '#5f9e4a' : u.hp > 30 ? '#d6a21f' : '#c2452f';
          ctx.fillRect(-15, -2, (30 * Math.max(0, u.hp)) / 100, 4);
        }
        if (u.fortified > 0 && !cv) { ctx.fillStyle = '#e9e2cf'; ctx.strokeStyle = INK; ctx.lineWidth = 1.2; ctx.beginPath(); ctx.moveTo(-26, -6); ctx.lineTo(-18, -6); ctx.lineTo(-18, 1); ctx.quadraticCurveTo(-18, 5, -22, 7); ctx.quadraticCurveTo(-26, 5, -26, 1); ctx.closePath(); ctx.fill(); ctx.stroke(); }
        if (mine && u.promos.length < [15, 45, 90].filter((x) => u.xp >= x).length) { ctx.fillStyle = '#ffd24a'; ctx.strokeStyle = INK; ctx.lineWidth = 1.2; ctx.beginPath(); ctx.moveTo(22, -8); ctx.lineTo(28, 4); ctx.lineTo(16, 4); ctx.closePath(); ctx.fill(); ctx.stroke(); }
      });
    }
    each((tx, ty, i) => {
      const cty = cityAtI.get(i);
      if (cty && known(i) && !(v.hidden && v.hidden[i])) at(ctrX(tx, ty), height(s.tiles[i]), ctrZ(ty) + 0.52, () => cityBanner(ctx, s, cty, -TILE / 2, -TILE + 6, v.building?.get(cty.id)));
    });
    ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
    for (const e of v.effects) {
      const kk = (v.now - e.t0) / 900;
      if (kk < 0 || kk > 1) continue;
      each((tx, ty, i) => {
        if (i !== e.i) return;
        at(ctrX(tx, ty), 0.75 + kk * 0.5, ctrZ(ty), () => {
          ctx.globalAlpha = 1 - kk * kk; ctx.font = '700 22px Georgia, serif'; ctx.lineWidth = 4; ctx.strokeStyle = '#10191b'; ctx.fillStyle = e.color;
          ctx.strokeText(e.text, 0, 0); ctx.fillText(e.text, 0, 0);
        });
      });
    }
    ctx.globalAlpha = 1;
  }

  return {
    draw,
    resize(w, h, dpr) { W = w; Hh = h; renderer.setPixelRatio(dpr); renderer.setSize(Math.max(1, W), Math.max(1, Hh), false); },
    dispose() {
      for (const bt of batches) { bt.mesh.geometry.dispose(); (bt.mesh.material as THREE.Material).dispose(); }
      for (const m of plain.values()) m.dispose();
      figMat.dispose(); figSpent.dispose(); disposeFigures();
      renderer.dispose();
    },
  };
}
