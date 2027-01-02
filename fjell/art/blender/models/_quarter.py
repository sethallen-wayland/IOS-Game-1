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

ROOFS = {'elves': 'spire', 'dwarves': 'flat', 'orcs': 'hide', 'darkelves': 'spire', 'lizardfolk': 'stepped', 'halflings': 'turf',
         'drakkull': 'flat', 'seaelves': 'dome', 'ashari': 'dome', 'rimeborn': 'steep', 'barrowed': 'slab'}

def roof_for(kit, tag, m, w_, d, h):
    """A hall's roof in its race's way: a gable (humans), spires, a flat parapet, a hide cone, steps, turf, domes, a
    steep snow roof or a heavy slab."""
    from . import _figure as f
    kind = ROOFS.get(f.RACE, 'gable'); seg = 16 if w.HI else 8
    if kind == 'gable': return [kit.gable(tag, m, w_, d, h * 0.55, at=(0, 0, h), overhang=0.12)]
    if kind == 'steep': return [kit.gable(tag, kit.mat('#eef2f4'), w_, d, h * 0.9, at=(0, 0, h), overhang=0.15), kit.gable(tag + 'e', m, w_, d * 1.02, h * 0.1, at=(0, 0, h - 0.005), overhang=0.17)]
    if kind == 'slab': return [kit.gable(tag, m, w_, d, h * 0.25, at=(0, 0, h), overhang=0.08)]
    if kind == 'flat':
        P = [kit.box(tag, m, (w_ + 0.02, d + 0.02, 0.025), at=(0, 0, h))]
        for k in range(int(w_ / 0.06)): P.append(kit.box(f'{tag}m{k}', m, (0.03, d + 0.03, 0.03), at=(-w_ / 2 + 0.03 + k * 0.06, 0, h + 0.025)))
        return P
    if kind == 'spire':
        n = max(1, int(w_ / 0.18)); P = [kit.box(tag + 'b', m, (w_, d, 0.02), at=(0, 0, h))]
        for k in range(n): P.append(kit.cone(f'{tag}{k}', m, min(d, w_ / n) * 0.45, 0.0, h * 0.9, seg=seg, at=(-w_ / 2 + (k + 0.5) * w_ / n, 0, h)))
        return P
    if kind == 'dome':
        n = max(1, int(w_ / 0.22)); P = [kit.box(tag + 'b', m, (w_, d, 0.015), at=(0, 0, h))]
        for k in range(n): P.append(kit.blob(f'{tag}{k}', m, (min(d, w_ / n) * 0.45,) * 2 + (h * 0.4,), at=(-w_ / 2 + (k + 0.5) * w_ / n, 0, h), subdiv=2 if w.HI else 1, jitter=0))
        return P
    if kind == 'hide':
        n = max(1, int(w_ / 0.2)); P = []
        for k in range(n): P.append(kit.cone(f'{tag}{k}', m, min(d, w_ / n) * 0.62, 0.0, h * 0.8, seg=seg, at=(-w_ / 2 + (k + 0.5) * w_ / n, 0, h)))
        return P
    if kind == 'stepped':
        return [kit.box(f'{tag}{k}', m, (w_ * (1 - k * 0.28), d * (1 - k * 0.28), h * 0.15), at=(0, 0, h + k * h * 0.15)) for k in range(3)]
    if kind == 'turf':
        return [kit.blob(tag, kit.mat('#6aa040'), (w_ * 0.55, d * 0.6, h * 0.35), at=(0, 0, h), subdiv=2 if w.HI else 1, jitter=0.02)]

def hall(kit, tag, at, rot, w_, d, h, wall=IVORY, roof='team', columns=0):
    """A hall: walls, a roof in `roof` and, close up, windows, a door and a row of columns across its front."""
    x, y = at
    from . import _figure as f
    if f.RACE in RACE_HALLS:   # each race builds its own halls
        return kit.parent(race_hall(kit, tag, w_, d, h, roof), (x, y, 0), rot)
    parts = [box(kit, tag + 'w', kit.mat(wall), (w_, d, h))]
    parts += roof_for(kit, tag + 'r', kit.paint(roof), w_, d, h)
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

RACE_HALLS = ('elves', 'dwarves', 'orcs', 'darkelves', 'lizardfolk', 'halflings', 'drakkull', 'seaelves', 'ashari', 'rimeborn', 'barrowed')

def race_hall(kit, tag, w_, d, h, roof='team'):
    """A quarter's hall in its race's own way (see _racecity for the towns): elves' living wood under a leaf vault, dwarves'
    hall cut into a rock, orcs' hide longtent, dark elves' tall spired hall, lizardfolk's stepped temple, halflings' turf
    hall, drakkull's buttressed basalt with glowing vents, sea elves' domed rotundas, ashari arcades under a dome,
    rimeborn's log longhall and barrowed crypts between standing stones. The realm's colour is on each."""
    from . import _figure as f
    from . import _racecity as rc
    st = rc.STYLES[f.RACE]; R = f.RACE
    wall = kit.mat(st['wall'][0]); dwall = kit.mat(kit.shade(st['wall'][0], -0.2)); stone = kit.mat(st['stone'])
    team = kit.paint(roof); door = kit.mat('#3a2a1c'); HI = w.HI; seg = 16 if HI else 8
    P = []
    def dr(wd=0.14, hd=0.5, m=door): P.append(kit.box(tag + 'door', m, (w_ * wd, 0.01, h * hd), at=(0, -d / 2 - 0.005, 0)))
    if R == 'elves':
        P.append(box(kit, tag + 'w', wall, (w_, d, h * 0.8)))
        P.append(kit.blob(tag + 'vault', kit.mat(st['roof'][0]), (w_ * 0.58, d * 0.62, h * 0.55), at=(0, 0, h * 0.8), subdiv=2 if HI else 1, jitter=0.04))
        for k, (sx, sy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))):
            P.append(kit.cone(f'{tag}trunk{k}', kit.mat('#8a6a48'), 0.03, 0.022, h * 1.1, seg=8, at=(sx * w_ / 2, sy * d / 2, 0)))
        P.append(kit.cone(tag + 'crest', team, 0.03, 0.0, h * 0.5, seg=6, at=(0, 0, h * 1.25)))
        dr()
        if HI:
            for k in range(int(w_ / 0.1)): P.append(kit.box(f'{tag}arch{k}', kit.mat('#a9b88c'), (0.03, 0.01, h * 0.5), at=(-w_ / 2 + 0.06 + k * 0.1, -d / 2 - 0.004, h * 0.15)))
    elif R == 'dwarves':
        P.append(kit.blob(tag + 'rock', kit.mat('#8a847a'), (w_ * 0.65, d * 0.9, h * 1.2), at=(0, d * 0.35, 0), subdiv=2 if HI else 1, jitter=0.12, seed=7))
        P.append(box(kit, tag + 'w', stone, (w_, d * 0.5, h * 0.9), at=(0, -d * 0.25, 0)))
        P.append(kit.box(tag + 'lintel', dwall, (w_ * 1.05, d * 0.55, 0.04), at=(0, -d * 0.25, h * 0.9)))
        P.append(kit.box(tag + 'band', team, (w_ * 0.7, 0.012, 0.04), at=(0, -d / 2 - 0.006, h * 0.72)))
        P.append(kit.box(tag + 'door', door, (w_ * 0.25, 0.01, h * 0.6), at=(0, -d / 2 - 0.005, 0)))
        if HI:
            for k in (-1, 1): P.append(kit.box(f'{tag}statue{k}', dwall, (0.05, 0.05, h * 0.75), at=(k * w_ * 0.22, -d / 2 - 0.03, 0)))
            for k in range(4): P.append(kit.box(f'{tag}rune{k}', kit.mat('#ffb050', glow=0.4), (0.015, 0.006, 0.025), at=(-w_ * 0.3 + k * w_ * 0.2, -d / 2 - 0.007, h * 0.82)))
    elif R == 'orcs':
        P.append(box(kit, tag + 'w', wall, (w_, d, h * 0.35)))
        P.append(kit.gable(tag + 'hide', kit.mat(st['roof'][0]), w_, d, h * 1.0, at=(0, 0, h * 0.35), overhang=0.2))
        for k in (-1, 1):
            for j in (-1, 1): P.append(kit.rod(f'{tag}pole{k}{j}', kit.mat('#5a4030'), (k * w_ * 0.55, j * d * 0.3, h * 0.3), (k * w_ * 0.55, -j * d * 0.2, h * 1.55), 0.01, seg=4))
        P.append(kit.box(tag + 'band', team, (w_ * 1.1, d * 0.04, h * 0.2), at=(0, -d * 0.35, h * 0.4)))
        dr(0.16, 0.35)
        if HI:
            for k in range(3): P.append(kit.blob(f'{tag}skull{k}', kit.mat('#e0d8c0'), (0.018, 0.018, 0.02), at=(-w_ * 0.25 + k * w_ * 0.25, -d / 2 - 0.02, h * 0.32), subdiv=1, jitter=0.05))
    elif R == 'darkelves':
        P.append(box(kit, tag + 'w', wall, (w_, d, h * 1.5)))
        for k, (sx, sy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))): P.append(kit.cone(f'{tag}sp{k}', kit.mat(st['roof'][0]), 0.04, 0.0, h * 0.8, seg=4, at=(sx * w_ / 2, sy * d / 2, h * 1.5)))
        P.append(kit.cone(tag + 'crown', team, min(w_, d) * 0.45, 0.0, h * 1.1, seg=4, at=(0, 0, h * 1.5), rot=math.pi / 4))
        dr(0.12, 0.6)
        for k in range(int(w_ / 0.1)): P.append(kit.box(f'{tag}win{k}', kit.mat('#b070ff', glow=0.5), (0.02, 0.01, h * 0.5), at=(-w_ / 2 + 0.05 + k * 0.1, -d / 2 - 0.004, h * 0.75)))
    elif R == 'lizardfolk':
        for k in range(3): P.append(box(kit, f'{tag}t{k}', stone if k % 2 == 0 else dwall, (w_ * (1 - k * 0.25), d * (1 - k * 0.25), h * 0.42), at=(0, 0, k * h * 0.42)))
        P.append(box(kit, tag + 'shrine', team, (w_ * 0.3, d * 0.3, h * 0.35), at=(0, 0, h * 1.26)))
        P.append(kit.box(tag + 'stair', dwall, (w_ * 0.2, d * 0.3, h * 1.1), at=(0, -d * 0.45, 0)))
        if HI:
            for k in (-1, 1): P.append(kit.blob(f'{tag}head{k}', kit.mat('#4fae9a'), (0.03, 0.045, 0.03), at=(k * w_ * 0.45, -d * 0.5, h * 0.42), subdiv=1, jitter=0))
    elif R == 'halflings':
        P.append(box(kit, tag + 'w', wall, (w_, d, h * 0.5)))
        P.append(kit.blob(tag + 'turf', kit.mat('#6aa040'), (w_ * 0.6, d * 0.65, h * 0.7), at=(0, 0, h * 0.35), subdiv=2 if HI else 1, jitter=0.03))
        for k, x in enumerate((-w_ * 0.28, 0.0, w_ * 0.28)):
            c = kit.cone(f'{tag}door{k}', team if k == 1 else kit.mat('#a0402a'), 0.04 if k == 1 else 0.028, 0.04 if k == 1 else 0.028, 0.012, seg=seg, at=(x, -d / 2 - 0.01, 0.045))
            c.rotation_euler = (math.pi / 2, 0, 0); P.append(c)
        if HI:
            P.append(kit.box(tag + 'chim', kit.mat('#a8a296'), (0.04, 0.04, h * 0.5), at=(w_ * 0.25, d * 0.1, h * 0.7)))
            for k in range(4): P.append(kit.blob(f'{tag}flw{k}', kit.mat(('#e07080', '#f0e060', '#a080e0', '#f4f0f0')[k]), (0.015, 0.015, 0.012), at=(-w_ * 0.4 + k * w_ * 0.27, -d / 2 - 0.04, 0.01)))
    elif R == 'drakkull':
        P.append(box(kit, tag + 'w', wall, (w_, d, h * 1.1)))
        for k in range(int(w_ / 0.15) + 1):
            x = -w_ / 2 + k * w_ / max(1, int(w_ / 0.15))
            b = kit.box(f'{tag}butt{k}', dwall, (0.04, 0.08, h * 0.9), at=(x, -d / 2 - 0.02, 0)); b.rotation_euler = (0.25, 0, 0); P.append(b)
        P.append(kit.box(tag + 'r', team, (w_ + 0.02, d + 0.02, 0.03), at=(0, 0, h * 1.1)))
        for k in (-1, 1): P.append(kit.cone(f'{tag}horn{k}', kit.mat('#2a2020'), 0.03, 0.0, h * 0.6, seg=6, at=(k * w_ * 0.45, 0, h * 1.13)))
        P.append(kit.box(tag + 'door', kit.mat('#ff7a2a', glow=1.0), (w_ * 0.18, 0.01, h * 0.5), at=(0, -d / 2 - 0.005, 0)))
    elif R == 'seaelves':
        n = max(1, int(w_ / 0.22)); r = min(d, w_ / n) * 0.48
        for k in range(n):
            x = -w_ / 2 + (k + 0.5) * w_ / n
            P.append(kit.cone(f'{tag}rot{k}', wall, r, r, h, seg=seg, at=(x, 0, 0)))
            P.append(kit.blob(f'{tag}dome{k}', team if k == n // 2 else kit.mat(st['roof'][0]), (r * 1.02, r * 1.02, h * 0.55), at=(x, 0, h), subdiv=2 if HI else 1, jitter=0))
            if HI:
                for j in range(6):
                    a = j / 6 * math.pi + math.pi
                    P.append(kit.cone(f'{tag}col{k}{j}', kit.mat('#ffffff'), 0.01, 0.01, h, seg=6, at=(x + math.cos(a) * r * 1.08, math.sin(a) * r * 1.08, 0)))
        P.append(kit.box(tag + 'door', door, (0.05, 0.01, h * 0.5), at=(0, -r - 0.005, 0)))
    elif R == 'ashari':
        P.append(box(kit, tag + 'w', wall, (w_, d, h)))
        P.append(kit.box(tag + 'par', kit.mat(st['wall'][1]), (w_ + 0.02, d + 0.02, 0.03), at=(0, 0, h)))
        P.append(kit.blob(tag + 'dome', team, (min(w_, d) * 0.38, min(w_, d) * 0.38, h * 0.6), at=(0, 0, h + 0.03), subdiv=2 if HI else 1, jitter=0))
        P.append(kit.cone(tag + 'tip', kit.mat('#e0b840'), 0.012, 0.0, h * 0.35, seg=6, at=(0, 0, h * 1.6)))
        n = max(3, int(w_ / 0.08))
        for k in range(n):
            x = -w_ / 2 + (k + 0.5) * w_ / n
            a = kit.cone(f'{tag}arch{k}', kit.mat('#3a2a1c'), w_ / n * 0.3, w_ / n * 0.3, 0.01, seg=12 if HI else 6, at=(x, -d / 2 - 0.004, h * 0.45)); a.rotation_euler = (math.pi / 2, 0, 0); P.append(a)
            P.append(kit.box(f'{tag}archb{k}', kit.mat('#3a2a1c'), (w_ / n * 0.6, 0.01, h * 0.45), at=(x, -d / 2 - 0.004, 0)))
    elif R == 'rimeborn':
        P.append(box(kit, tag + 'w', wall, (w_, d, h * 0.6)))
        P.append(kit.gable(tag + 'r', kit.mat('#eef2f4'), w_, d, h * 1.0, at=(0, 0, h * 0.6), overhang=0.15))
        P.append(kit.gable(tag + 're', team, w_, d * 1.02, h * 0.12, at=(0, 0, h * 0.58), overhang=0.17))
        for k in (-1, 1):
            for j in (-1, 1): P.append(kit.rod(f'{tag}horn{k}{j}', kit.mat('#8a6a48'), (k * w_ * 0.55, 0, h * 1.55), (k * w_ * 0.62, j * 0.05, h * 1.8), 0.01, seg=5))
        dr(0.16, 0.45)
        if HI:
            for k in range(4): P.append(kit.box(f'{tag}log{k}', kit.mat('#5a4a3a'), (w_ + 0.004, d + 0.004, 0.006), at=(0, 0, 0.03 + k * h * 0.13)))
    elif R == 'barrowed':
        P.append(box(kit, tag + 'w', stone, (w_ * 0.8, d, h * 0.75)))
        P.append(kit.gable(tag + 'r', kit.mat(st['roof'][0]), w_ * 0.8, d, h * 0.3, at=(0, 0, h * 0.75), overhang=0.1))
        for k in range(6):
            x = -w_ / 2 - 0.02 + (k % 3) * 0.04 if k < 3 else w_ / 2 - 0.06 + (k % 3) * 0.04
            P.append(kit.box(f'{tag}mono{k}', kit.mat('#7a7a70'), (0.035, 0.03, h * (0.9 + 0.2 * (k % 2))), at=(x, -d * 0.3, 0)))
        P.append(kit.box(tag + 'door', kit.mat('#9ad8ff', glow=0.5), (w_ * 0.14, 0.01, h * 0.45), at=(0, -d / 2 - 0.005, 0)))
        P.append(kit.box(tag + 'band', team, (w_ * 0.5, 0.012, 0.03), at=(0, -d / 2 - 0.006, h * 0.55)))
    return P

def tower(kit, tag, x, y, r, h):
    """A quarter's tower in its race's way; returns the height of its top. Humans: a stone tower (the caller adds its cap)."""
    from . import _figure as f
    from . import _racecity as rc
    R = f.RACE; seg = 16 if w.HI else 8
    if R not in RACE_HALLS:
        kit.cone(tag, kit.mat(STONE), r, r * 0.9, h, seg=10, at=(x, y, 0)); return h
    st = rc.STYLES[R]; wall = kit.mat(st['wall'][0]); stone = kit.mat(st['stone']); team = kit.team()
    if R == 'elves':
        kit.cone(tag, kit.mat('#8a6a48'), r * 0.6, r * 0.4, h, seg=seg, at=(x, y, 0))
        kit.blob(tag + 'crown', kit.mat(st['roof'][0]), (r * 1.1, r * 1.1, r * 0.8), at=(x, y, h), subdiv=2 if w.HI else 1, jitter=0.1); return h + r * 0.7
    if R == 'dwarves':
        kit.box(tag, stone, (r * 1.8, r * 1.8, h * 0.8), at=(x, y, 0)); kit.box(tag + 'cap', team, (r * 2.0, r * 2.0, 0.05), at=(x, y, h * 0.8)); return h * 0.8 + 0.05
    if R == 'orcs':
        for k, (sx, sy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))): kit.rod(f'{tag}leg{k}', kit.mat('#5a4030'), (x + sx * r, y + sy * r, 0), (x + sx * r * 0.6, y + sy * r * 0.6, h), 0.015, seg=4)
        kit.box(tag + 'deck', kit.mat('#6e5038'), (r * 1.6, r * 1.6, 0.04), at=(x, y, h)); kit.cone(tag + 'cap', team, r * 1.1, 0.0, r * 0.9, seg=4, at=(x, y, h + 0.04)); return h + 0.04 + r * 0.9
    if R == 'darkelves':
        kit.cone(tag, wall, r * 0.7, r * 0.4, h * 1.1, seg=6, at=(x, y, 0)); kit.cone(tag + 'cap', team, r * 0.6, 0.0, h * 0.5, seg=4, at=(x, y, h * 1.1)); return h * 1.6
    if R == 'lizardfolk':
        for k in range(4): kit.box(f'{tag}{k}', stone, (r * 2 * (1 - k * 0.2), r * 2 * (1 - k * 0.2), h * 0.22), at=(x, y, k * h * 0.22))
        kit.box(tag + 'cap', team, (r * 0.8, r * 0.8, 0.06), at=(x, y, h * 0.88)); return h * 0.88 + 0.06
    if R == 'halflings':
        kit.cone(tag, wall, r, r, h * 0.55, seg=seg, at=(x, y, 0)); kit.blob(tag + 'cap', kit.mat('#6aa040'), (r * 1.15, r * 1.15, r * 0.6), at=(x, y, h * 0.55), subdiv=2 if w.HI else 1, jitter=0.03); return h * 0.55 + r * 0.55
    if R == 'drakkull':
        kit.cone(tag, wall, r * 1.1, r * 0.3, h * 1.1, seg=6, at=(x, y, 0)); kit.blob(tag + 'glow', kit.mat('#ff7a2a', glow=1.2), (r * 0.35, r * 0.35, r * 0.35), at=(x, y, h * 1.05), subdiv=1, jitter=0.1); return h * 1.15
    if R == 'seaelves':
        kit.cone(tag, wall, r * 0.8, r * 0.6, h * 1.1, seg=seg, at=(x, y, 0)); kit.cone(tag + 'lamp', kit.mat('#ffe9a0', glow=0.8), r * 0.5, r * 0.5, 0.06, seg=seg, at=(x, y, h * 1.1))
        kit.blob(tag + 'cap', team, (r * 0.62, r * 0.62, r * 0.5), at=(x, y, h * 1.1 + 0.06), subdiv=2 if w.HI else 1, jitter=0); return h * 1.1 + 0.06 + r * 0.5
    if R == 'ashari':
        kit.cone(tag, wall, r * 0.55, r * 0.45, h * 1.2, seg=seg, at=(x, y, 0)); kit.cone(tag + 'gal', kit.mat(st['wall'][1]), r * 0.75, r * 0.75, 0.03, seg=seg, at=(x, y, h * 1.0))
        kit.blob(tag + 'cap', team, (r * 0.5, r * 0.5, r * 0.6), at=(x, y, h * 1.2), subdiv=2 if w.HI else 1, jitter=0); return h * 1.2 + r * 0.6
    if R == 'rimeborn':
        kit.box(tag, wall, (r * 1.6, r * 1.6, h * 0.8), at=(x, y, 0)); kit.cone(tag + 'cap', kit.mat('#eef2f4'), r * 1.3, 0.0, r * 1.2, seg=4, at=(x, y, h * 0.8), rot=math.pi / 4)
        kit.box(tag + 'band', team, (r * 1.62, r * 1.62, 0.04), at=(x, y, h * 0.7)); return h * 0.8 + r * 1.2
    if R == 'barrowed':
        o = kit.cone(tag, stone, r * 0.8, r * 0.3, h, seg=4, at=(x, y, 0)); o.rotation_euler = (0.06, -0.04, 0.4)
        kit.blob(tag + 'glow', kit.mat('#9ad8ff', glow=0.8), (r * 0.25, r * 0.25, r * 0.25), at=(x, y, h), subdiv=1, jitter=0); return h
