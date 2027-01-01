# Pieces shared by the city quarters: each fills its own tile beside the city (about 2 across), on a paved yard, its roofs in
# the realm's colour. The main building stands to the north (+y), leaving the middle open for a unit.
import math, random
from . import _works as w
from . import _city

PAVE = '#cdbb94'; STONE = '#c9c6bd'; DSTONE = '#a19d94'; IVORY = '#efe6d2'; GLASS = '#3a3440'

def yard(kit, r=0.86):
    """The paved yard, and close up its flagstones and a kerb."""
    import bmesh
    bm = bmesh.new()
    bmesh.ops.create_circle(bm, cap_ends=True, segments=6, radius=r)
    for v in bm.verts: v.co.z = 0.006
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=__import__('mathutils').Matrix.Rotation(math.pi / 6, 3, 'Z'))
    kit.obj('yard', bm, kit.mat(PAVE, rough=0.95))
    if not w.HI: return
    rnd = random.Random(3)
    for k in range(6):   # kerb stones along the yard's six edges
        a0 = k / 6 * math.tau + math.pi / 6
        cx, cy = math.cos(a0) * r * 0.866, math.sin(a0) * r * 0.866
        kit.box(f'kerb{k}', kit.mat(DSTONE), (r, 0.03, 0.02), at=(cx, cy, 0)).rotation_euler = (0, 0, a0 + math.pi / 2)
    for k in range(28):   # a few flagstones set a shade lighter or darker
        a = rnd.uniform(0, math.tau); rr = rnd.uniform(0.1, r * 0.78)
        kit.box(f'flag{k}', kit.mat(w.kit_shade(PAVE, rnd.choice((0.08, -0.06, 0.04)))), (0.1, 0.08, 0.004), at=(math.cos(a) * rr, math.sin(a) * rr, 0.006)).rotation_euler = (0, 0, rnd.uniform(0, 3))

def box(kit, *a, **k):
    return (kit.bbox if w.HI else kit.box)(*a, **k)

def hall(kit, tag, at, rot, w_, d, h, wall=IVORY, roof='team', columns=0):
    """A hall: walls, a roof in `roof` and, close up, windows, a door and a row of columns across its front."""
    x, y = at
    parts = [box(kit, tag + 'w', kit.mat(wall), (w_, d, h))]
    parts.append(kit.gable(tag + 'r', kit.paint(roof), w_, d, h * 0.55, at=(0, 0, h), overhang=0.12))
    parts.append(kit.box(tag + 'door', kit.mat('#5e3f2a'), (w_ * 0.14, 0.01, h * 0.55), at=(0, -d / 2 - 0.004, 0)))
    if w.HI:
        parts.append(kit.bbox(tag + 'base', kit.mat(DSTONE), (w_ + 0.03, d + 0.03, 0.03), width=0.006))
        parts.append(kit.box(tag + 'cornice', kit.mat(DSTONE), (w_ + 0.02, d + 0.02, 0.018), at=(0, 0, h - 0.018)))
        n = max(2, int(w_ / 0.09))
        for k in range(n):
            fx = (k + 0.5) / n * w_ - w_ / 2
            if abs(fx) < w_ * 0.1: continue
            parts.append(kit.box(f'{tag}win{k}', kit.mat(GLASS), (0.03, 0.008, h * 0.35), at=(fx, -d / 2 - 0.003, h * 0.35)))
            parts.append(kit.box(f'{tag}wsl{k}', kit.mat(DSTONE), (0.04, 0.014, 0.008), at=(fx, -d / 2 - 0.005, h * 0.34)))
        for j in (-1, 1):
            for k in range(max(2, int(d / 0.09))):
                fy = (k + 0.5) / max(2, int(d / 0.09)) * d - d / 2
                parts.append(kit.box(f'{tag}sw{j}{k}', kit.mat(GLASS), (0.008, 0.03, h * 0.35), at=(j * (w_ / 2 + 0.003), fy, h * 0.35)))
        for k in range(columns):
            fx = (k + 0.5) / columns * w_ * 0.9 - w_ * 0.45
            parts.append(kit.cone(f'{tag}col{k}', kit.mat(STONE), 0.016, 0.014, h, seg=10, at=(fx, -d / 2 - 0.06, 0)))
        if columns:
            parts.append(kit.bbox(tag + 'porch', kit.mat(DSTONE), (w_, 0.08, 0.02), at=(0, -d / 2 - 0.05, 0), width=0.004))
            parts.append(kit.box(tag + 'ent', kit.mat(STONE), (w_ * 0.98, 0.09, 0.02), at=(0, -d / 2 - 0.05, h)))
            parts.append(kit.gable(tag + 'ped', kit.paint(roof), w_ * 0.98, 0.1, h * 0.25, at=(0, -d / 2 - 0.05, h + 0.02), overhang=0.02))
    return kit.parent(parts, (x, y, 0), rot)

def tree(kit, tag, at, s=1.0):
    if w.HI: _city.tree(kit, tag, (at[0], at[1], 0), s * 1.6)
    else:
        kit.cone(tag + 't', kit.mat('#6e4a31'), 0.02 * s, 0.015 * s, 0.1 * s, seg=5, at=(at[0], at[1], 0))
        kit.blob(tag + 'l', kit.mat('#5aa843'), (0.07 * s, 0.07 * s, 0.07 * s), at=(at[0], at[1], 0.14 * s))

def banner(kit, tag, at, h=0.4):
    for o in kit.banner(tag, (at[0], at[1], 0), pole_h=h, size=0.1): pass
