# Pieces shared by the tile improvements (farm, mine, lumber camp, pasture, camp, quarry, plantation, fishing boats,
# crystal well). Each improvement fills its whole tile, about 2 across (corners 1.15 from the middle), leaving the middle
# clear for the units that stand there. Blender axes: z up, +y is the map's north.
import math, random

WOOD = '#8a6a3f'; DWOOD = '#5e4127'; LWOOD = '#c9a16a'; STONE = '#b9b4a8'; DSTONE = '#8f8a80'; WALL = '#efe2c4'
ROCK = '#868790'; DROCK = '#6c6b74'; GOLD = '#e8b94a'; CREAM = '#f1ead8'; DARK = '#2a2420'

HI = False   # True while making the close-up version

def detailed(draw, clutter=None):
    """Turns a drawing into make() (close up) and far() (the plain one). Close up, every round part gets more sides and every
    lump a finer surface, the helpers here draw their detailed forms, and `clutter` (a list of (x, y, r) spots to keep clear,
    or True for the middle only) scatters grass, flowers and pebbles over the free ground."""
    def make(kit):
        global HI; HI = True
        cone0, blob0, rod0 = kit.cone, kit.blob, kit.rod
        def cone(name, material, r0, r1, h, seg=6, **kw):
            return cone0(name, material, r0, r1, h, seg=seg if seg <= 4 else int(seg * 1.7), **kw)
        def blob(name, material, size, at=(0, 0, 0), subdiv=1, **kw):
            return blob0(name, material, size, at=at, subdiv=min(2, subdiv + 1), **kw)
        def rod(name, material, a, b, r, seg=5, r1=None):
            return rod0(name, material, a, b, r, seg=seg if seg <= 3 else max(seg, 8), r1=r1)
        kit.cone, kit.blob, kit.rod = cone, blob, rod
        try:
            draw(kit)
            if clutter is not None: scatter(kit, [] if clutter is True else clutter)
        finally:
            kit.cone, kit.blob, kit.rod = cone0, blob0, rod0; HI = False
    def far(kit):
        global HI; HI = False; draw(kit)
    return make, far

def scatter(kit, keep, n=40, seed=5):
    """Grass tufts, small flowers and pebbles over the tile's free ground (not within the middle, nor any (x, y, r) in keep)."""
    rnd = random.Random(seed)
    keep = list(keep) + [(0, 0, 0.32)]
    import bpy
    from mathutils import Vector
    bpy.context.view_layer.update()
    boxes = []   # the ground each part already covers, so nothing grows through a field or a wall
    for o in bpy.data.objects:
        if o.type != 'MESH': continue
        cs = [o.matrix_world @ Vector(c) for c in o.bound_box]
        boxes.append((min(c.x for c in cs) - 0.02, max(c.x for c in cs) + 0.02, min(c.y for c in cs) - 0.02, max(c.y for c in cs) + 0.02))
    done = 0; tries = 0
    while done < n and tries < n * 20:
        tries += 1
        a = rnd.uniform(0, math.tau); r = rnd.uniform(0.2, 0.95)
        x, y = math.cos(a) * r, math.sin(a) * r * 0.9
        if any((x - kx) ** 2 + (y - ky) ** 2 < kr * kr for kx, ky, kr in keep): continue
        if any(x0 <= x <= x1 and y0 <= y <= y1 for x0, x1, y0, y1 in boxes): continue
        k = rnd.random()
        if k < 0.55:
            for j in range(4):
                b = rnd.uniform(0, math.tau)
                c = kit.cone(f'g{done}{j}', kit.mat(rnd.choice(('#6aa040', '#7ab04a', '#5a9038'))), 0.008, 0.0, rnd.uniform(0.04, 0.07), seg=3, at=(x + math.cos(b) * 0.01, y + math.sin(b) * 0.01, 0))
                c.rotation_euler = (math.cos(b) * 0.4, math.sin(b) * 0.4, b)
        elif k < 0.8:
            kit.rod(f'fs{done}', kit.mat('#5a9038'), (x, y, 0), (x, y, 0.045), 0.003, seg=3)
            kit.blob(f'fl{done}', kit.mat(rnd.choice(('#f0e060', '#f4f0f0', '#e07080', '#a080e0'))), (0.01, 0.01, 0.006), at=(x, y, 0.047), subdiv=1, jitter=0.1)
        else:
            s = rnd.uniform(0.015, 0.03)
            kit.blob(f'pb{done}', kit.mat(rnd.choice(('#9a968c', '#86827a'))), (s, s * 0.9, s * 0.6), at=(x, y, s * 0.2), subdiv=1, jitter=0.2, seed=done)
        done += 1

def field(kit, tag, at, rot, w, d, soil, crop, rows, ridge):
    """A ploughed field: soil with raised rows of a crop."""
    x, y = at
    parts = [kit.box(tag + 's', kit.mat(soil), (w, d, 0.02))]
    for r in range(rows):
        t = (r + 0.5) / rows - 0.5
        if not HI:
            parts.append(kit.box(f'{tag}r{r}', kit.mat(crop), (w * 0.94, d / rows * 0.55, 0.02 + ridge), at=(0, t * d, 0)))
            continue
        # close up: a low ridge of soil and the crop standing on it plant by plant, in two shades
        parts.append(kit.box(f'{tag}r{r}', kit.mat(kit.shade(soil, 0.1)), (w * 0.96, d / rows * 0.5, 0.028), at=(0, t * d, 0)))
        n = max(4, int(w / 0.05))
        for j in range(n):
            px = (j + 0.5) / n * w * 0.92 - w * 0.46
            col = crop if (j + r) % 3 else kit.shade(crop, 0.15)
            if ridge > 0.05:   # tall crops (wheat): a sheaf of stalks with ears
                parts.append(kit.cone(f'{tag}c{r}_{j}', kit.mat(col), d / rows * 0.24, d / rows * 0.1, 0.02 + ridge * 1.3, seg=5, at=(px, t * d, 0.02)))
            elif ridge > 0.03:   # leafy crops: a round head of leaves
                parts.append(kit.blob(f'{tag}c{r}_{j}', kit.mat(col), (d / rows * 0.28, d / rows * 0.26, ridge * 0.9), at=(px, t * d, 0.03), subdiv=1, jitter=0.15, seed=j + r * 7))
            else:   # fallow: stubble
                parts.append(kit.box(f'{tag}c{r}_{j}', kit.mat(col), (w / n * 0.6, d / rows * 0.3, 0.03 + ridge), at=(px, t * d, 0.01)))
    kit.parent(parts, (x, y, 0), math.radians(rot))

def fence(kit, tag, a, b, posts=3):
    """Posts and two rails between a and b."""
    ax, ay = a; bx, by = b
    if HI: posts *= 2
    for k in range(posts + 1):
        t = k / posts
        px, py = ax + (bx - ax) * t, ay + (by - ay) * t
        kit.rod(f'{tag}p{k}', kit.mat(DWOOD), (px, py, 0), (px, py, 0.12), 0.012, seg=4 if not HI else 6)
        if HI: kit.cone(f'{tag}pc{k}', kit.mat(DWOOD), 0.013, 0.0, 0.02, seg=6, at=(px, py, 0.12))
    for h in (0.05, 0.1):
        kit.rod(f'{tag}r{h}', kit.mat(WOOD), (ax, ay, h), (bx, by, h), 0.008, seg=4)

def hut(kit, tag, at, rot, w=0.3, d=0.22, h=0.16, wall=WALL, roof='#c9a35a', chimney=True):
    if HI:
        from . import _city
        _city.house_hi(kit, tag, (at[0], at[1], 0), math.radians(rot), w / 0.22, roof, chimney, random.Random(len(tag)), wall=wall)
        return
    kit.house(tag, (at[0], at[1], 0), math.radians(rot), 1.0, wall=wall, roof=roof, w=w, d=d, h=h, chimney=chimney)

def log(kit, tag, a, b, r=0.045, col=WOOD):
    kit.rod(tag, kit.mat(col), a, b, r, seg=6)
    # pale cut ends
    kit.rod(tag + 'e', kit.mat(LWOOD), b, tuple(b[i] + (b[i] - a[i]) * 0.02 for i in range(3)), r * 0.96, seg=6)

def sheep(kit, tag, at, yaw, wool=CREAM):
    x, y = at; c, s = math.cos(yaw), math.sin(yaw)
    if HI:
        kit.leaves(tag + 'b', kit.mat(wool), (0.1, 0.068, 0.066), at=(x, y, 0.1), subdiv=2, jitter=0.35, lumps=8, seed=len(tag))
        for k in (-1, 1):
            kit.blob(f'{tag}e{k}', kit.mat(DARK), (0.012, 0.022, 0.008), at=(x + c * 0.1 - s * k * 0.03, y + s * 0.1 + c * k * 0.03, 0.145), subdiv=1, jitter=0)
    else: kit.blob(tag + 'b', kit.mat(wool), (0.1, 0.065, 0.065), at=(x, y, 0.1), subdiv=1, jitter=0.15, seed=len(tag))
    kit.blob(tag + 'h', kit.mat(DARK), (0.035, 0.03, 0.035), at=(x + c * 0.1, y + s * 0.1, 0.13), subdiv=1, jitter=0.05)
    for k, (dx, dy) in enumerate(((0.05, 0.03), (0.05, -0.03), (-0.05, 0.03), (-0.05, -0.03))):
        px, py = x + c * dx - s * dy, y + s * dx + c * dy
        kit.rod(f'{tag}l{k}', kit.mat(DARK), (px, py, 0), (px, py, 0.07), 0.01, seg=4)

def boat(kit, tag, at, yaw, scale=1.0):
    """A small fishing boat with a sail in the realm's colour."""
    parts = [kit.cone(tag + 'h', kit.mat(WOOD), 0.12, 0.16, 0.07, seg=6)]
    parts[0].scale = (1.9, 0.75, 1)
    parts.append(kit.cone(tag + 'i', kit.mat(LWOOD), 0.1, 0.13, 0.072, seg=6)); parts[-1].scale = (1.7, 0.6, 1)
    parts.append(kit.rod(tag + 'm', kit.mat(DWOOD), (0, 0, 0.05), (0, 0, 0.42), 0.01, seg=4))
    import bmesh
    bm = bmesh.new()
    vs = [bm.verts.new(p) for p in ((0.01, 0, 0.42), (0.01, 0, 0.1), (0.2, 0, 0.1))]
    bm.faces.new(vs); bm.faces.new(list(reversed([bm.verts.new(v.co.copy()) for v in vs])))
    parts.append(kit.obj(tag + 's', bm, kit.team()))
    kit.parent(parts, (at[0], at[1], 0), yaw, scale)

def crate(kit, tag, at, size=0.1, top=None):
    if HI:
        kit.bbox(tag, kit.mat(LWOOD), (size, size, size), at=(at[0], at[1], 0), width=size * 0.06)
        for k in (-1, 1):
            kit.box(f'{tag}sl{k}', kit.mat(WOOD), (size * 1.02, size * 1.02, size * 0.1), at=(at[0], at[1], size * (0.5 + k * 0.32) - size * 0.05))
    else: kit.box(tag, kit.mat(LWOOD), (size, size, size), at=(at[0], at[1], 0))
    if top: kit.blob(tag + 't', kit.mat(top), (size * 0.4, size * 0.4, size * 0.25), at=(at[0], at[1], size), subdiv=1, jitter=0.2)

def kit_shade(hex_, f):
    import kit
    return kit.shade(hex_, f)
