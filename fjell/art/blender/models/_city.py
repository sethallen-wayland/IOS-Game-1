# A city, by how big it has grown: cottages about a keep that rises with each tier, flags and the keep's roof in the
# realm's colour. tier 0 hamlet, 1 town, 2 city, 3 great city. Fits inside a tile (a tile is 2 across); the front-right of
# the tile is left open, where a unit in the city stands.
import math, random

HI = False   # True while making the close-up version

def detailed(tier):
    def make(kit):
        global HI; HI = True
        try: build(kit, tier)
        finally: HI = False
    def far(kit):
        global HI; HI = False; build(kit, tier)
    return make, far

def house_hi(kit, tag, at, rot, scale, roof, chimney, rnd, storeys=1, wall=None):
    """A cottage close up: plastered walls with a dark timber frame, a stone footing, framed windows with shutters, a door
    on a step, a roof with eaves and a ridge beam, and a chimney with a cap; a second storey jutting out on bigger ones."""
    w, d, h = 0.22, 0.16, 0.13
    wall = wall or rnd.choice(('#efe2c4', '#e8d8b4', '#f2e8d2', '#dccaa4'))
    timber = kit.mat('#5a3e2a'); glass = kit.mat('#3a3440'); shutter = kit.mat(rnd.choice(('#4a6a4a', '#6a4a3a', '#4a5a7a')))
    parts = [kit.bbox(tag + 'foot', kit.mat('#a8a296'), (w + 0.012, d + 0.012, 0.025), width=0.004)]
    z = 0.025
    for s in range(storeys):
        ww, dd = w + 0.012 * s, d + 0.012 * s
        parts.append(kit.bbox(f'{tag}w{s}', kit.mat(wall), (ww, dd, h * (0.9 if s else 0.85)), at=(0, 0, z), width=0.003))
        hh = h * (0.9 if s else 0.85)
        for cx in (-1, 1):   # corner posts and a beam along the top
            for cy in (-1, 1):
                parts.append(kit.box(f'{tag}post{s}{cx}{cy}', timber, (0.012, 0.012, hh), at=(cx * ww / 2, cy * dd / 2, z)))
        parts.append(kit.box(f'{tag}beam{s}', timber, (ww + 0.006, dd + 0.006, 0.01), at=(0, 0, z + hh - 0.01)))
        if s == 0:
            parts.append(kit.box(tag + 'x1', timber, (0.008, 0.004, hh * 0.9), at=(ww * 0.3, -dd / 2 - 0.002, z)))
        for k, fx in enumerate((-0.28, 0.28) if s == 0 else (-0.28, 0.0, 0.28)):
            if s == 0 and fx < 0: continue
            wx = fx * ww if s else -0.25 * ww
            parts.append(kit.box(f'{tag}win{s}{k}', glass, (0.03, 0.006, 0.036), at=(wx, -dd / 2 - 0.002, z + hh * 0.35)))
            parts.append(kit.box(f'{tag}sill{s}{k}', timber, (0.038, 0.012, 0.006), at=(wx, -dd / 2 - 0.004, z + hh * 0.35 - 0.006)))
            for j in (-1, 1):
                parts.append(kit.box(f'{tag}sh{s}{k}{j}', shutter, (0.014, 0.004, 0.036), at=(wx + j * 0.023, -dd / 2 - 0.004, z + hh * 0.35)))
        # a window on each gable end too
        for j in (-1, 1):
            parts.append(kit.box(f'{tag}gw{s}{j}', glass, (0.006, 0.028, 0.032), at=(j * (ww / 2 + 0.002), 0, z + hh * 0.35)))
        z += hh
    parts.append(kit.box(tag + 'door', kit.mat('#5e3f2a'), (0.045, 0.008, 0.075), at=(0.04, -d / 2 - 0.004, 0.025)))
    parts.append(kit.box(tag + 'lintel', timber, (0.055, 0.012, 0.008), at=(0.04, -d / 2 - 0.005, 0.1)))
    parts.append(kit.bbox(tag + 'step', kit.mat('#a8a296'), (0.06, 0.03, 0.012), at=(0.04, -d / 2 - 0.015, 0.0), width=0.003))
    ww, dd = w + 0.012 * (storeys - 1), d + 0.012 * (storeys - 1)
    rm = kit.paint(roof)
    parts.append(kit.gable(tag + 'roof', rm, ww, dd, h * 0.8, at=(0, 0, z), overhang=0.18))
    parts.append(kit.gable(tag + 'roofe', kit.paint(roof, -0.2), ww * 1.0, dd * 1.02, h * 0.8 * 0.08, at=(0, 0, z - 0.004), overhang=0.2))
    parts.append(kit.box(tag + 'ridge', kit.paint(roof, -0.3), (ww * 1.2, 0.014, 0.012), at=(0, 0, z + h * 0.8 - 0.004)))
    if chimney:
        parts.append(kit.bbox(tag + 'c', kit.mat('#a19d94'), (0.032, 0.032, h * 0.95), at=(ww * 0.28, dd * 0.15, z - h * 0.2), width=0.003))
        parts.append(kit.bbox(tag + 'cc', kit.mat('#7d7870'), (0.04, 0.04, 0.01), at=(ww * 0.28, dd * 0.15, z + h * 0.75), width=0.002))
    return kit.parent(parts, at, rot, scale)

def stall(kit, tag, at, rot, rnd):
    """A market stall: a counter under an awning in the realm's colour, with goods heaped on it."""
    wood = kit.mat('#8a6240')
    parts = [kit.bbox(tag + 'c', wood, (0.14, 0.06, 0.05), width=0.004)]
    for k, (x, y) in enumerate(((-0.065, -0.03), (0.065, -0.03), (-0.065, 0.03), (0.065, 0.03))):
        parts.append(kit.box(f'{tag}p{k}', wood, (0.008, 0.008, 0.12 if y > 0 else 0.1), at=(x, y, 0)))
    aw = kit.gable(tag + 'a', kit.team('#f0f0f0'), 0.16, 0.09, 0.02, at=(0, 0, 0.105), overhang=0.1)
    parts.append(aw)
    parts.append(kit.box(tag + 'stripe', kit.mat('#f4efe4'), (0.166, 0.004, 0.012), at=(0, -0.05, 0.1)))
    for k in range(3):
        col = rnd.choice(('#d0a040', '#c05030', '#80a040', '#e0c090', '#a06040'))
        parts.append(kit.blob(f'{tag}g{k}', kit.mat(col), (0.02, 0.018, 0.014), at=(-0.04 + k * 0.04, 0, 0.055), subdiv=1, jitter=0.1, seed=k))
    return kit.parent(parts, at, rot, 1.0)

def barrel(kit, tag, at):
    x, y, z = at
    kit.cone(tag, kit.mat('#8a5a36'), 0.02, 0.022, 0.045, seg=10, at=(x, y, z))
    for k, zz in enumerate((0.008, 0.035)):
        kit.cone(f'{tag}h{k}', kit.mat('#4a4a4e'), 0.0225, 0.0225, 0.004, seg=10, at=(x, y, z + zz))

def tree(kit, tag, at, s=1.0):
    x, y, z = at
    kit.cone(tag + 't', kit.mat('#6e4a31'), 0.012 * s, 0.009 * s, 0.07 * s, seg=6, at=(x, y, z))
    kit.leaves(tag + 'l', kit.mat(random.Random(hash(tag) & 255).choice(('#5aa843', '#4d9a3b', '#63b04a'))), (0.045 * s, 0.045 * s, 0.045 * s), at=(x, y, z + 0.09 * s), subdiv=2, seed=hash(tag) & 255)

def keep(kit, tier):
    stone, dstone = kit.mat('#c9c6bd'), kit.mat('#a19d94')
    parts = []
    if tier == 0:
        # a wooden watch tower
        wood = kit.mat('#8a6240')
        for k, (x, y) in enumerate(((-0.06, -0.06), (0.06, -0.06), (0.06, 0.06), (-0.06, 0.06))):
            parts.append(kit.cone(f'leg{k}', wood, 0.016, 0.014, 0.34, seg=4, at=(x, y, 0)))
        parts.append(kit.box('deck', wood, (0.2, 0.2, 0.04), at=(0, 0, 0.32)))
        parts.append(kit.cone('hat', kit.team('#d8d8d8'), 0.16, 0.0, 0.14, seg=4, at=(0, 0, 0.36), rot=math.pi / 4))
        parts += kit.banner('flag', (0, 0, 0.5), pole_h=0.16, size=0.09)
        if HI:
            for k in range(4):   # cross braces, a rail round the deck and a ladder
                a, b = [(-0.06, -0.06), (0.06, -0.06), (0.06, 0.06), (-0.06, 0.06)][k], [(-0.06, -0.06), (0.06, -0.06), (0.06, 0.06), (-0.06, 0.06)][(k + 1) % 4]
                parts.append(kit.rod(f'brace{k}', wood, (a[0], a[1], 0.05), (b[0], b[1], 0.28), 0.007, seg=4))
                parts.append(kit.rod(f'rail{k}', wood, (a[0] * 1.5, a[1] * 1.5, 0.42), (b[0] * 1.5, b[1] * 1.5, 0.42), 0.006, seg=4))
                parts.append(kit.rod(f'rpost{k}', wood, (a[0] * 1.5, a[1] * 1.5, 0.36), (a[0] * 1.5, a[1] * 1.5, 0.42), 0.006, seg=4))
            for k in range(2):
                parts.append(kit.rod(f'ladder{k}', wood, (-0.02 + k * 0.04, -0.14, 0.0), (-0.02 + k * 0.04, -0.1, 0.34), 0.005, seg=4))
            for k in range(6):
                parts.append(kit.rod(f'rung{k}', wood, (-0.02, -0.14 + k * 0.0065, 0.04 + k * 0.05), (0.02, -0.14 + k * 0.0065, 0.04 + k * 0.05), 0.004, seg=3))
        return parts
    w = 0.26 + 0.05 * tier; h = 0.38 + 0.14 * tier
    parts.append((kit.bbox if HI else kit.box)('keep', stone, (w, w, h)))
    parts += kit.crenels('cren', dstone, 0, h, n=3, size=0.045, square=w / 2 - 0.02)
    parts.append(kit.box('door', kit.mat('#5e3f2a'), (w * 0.3, 0.01, h * 0.28), at=(0, -w / 2 - 0.004, 0)))
    for k in range(2):
        parts.append(kit.box(f'win{k}', kit.mat('#3a3440'), (0.035, 0.01, 0.05), at=((k - 0.5) * w * 0.45, -w / 2 - 0.004, h * 0.6)))
    if tier >= 2:
        # corner towers with pointed roofs in the realm's colour
        corners = ((-1, -1), (1, -1), (1, 1), (-1, 1)) if tier == 3 else ((-1, -1), (1, 1))
        for k, (sx, sy) in enumerate(corners):
            x, y = sx * w / 2, sy * w / 2; th = h * 1.15
            parts.append(kit.cone(f'tw{k}', stone, 0.075, 0.07, th, seg=16 if HI else 8, at=(x, y, 0)))
            parts.append(kit.cone(f'tr{k}', kit.team(), 0.095, 0.0, 0.18, seg=16 if HI else 8, at=(x, y, th)))
    if HI:
        # stone courses, arrow slits on every face, a ledge under the battlements, an arched door with steps, a tower
        # window and a roof finial
        for k in range(1, int(h / 0.08)):
            parts.append(kit.box(f'course{k}', dstone, (w + 0.006, w + 0.006, 0.006), at=(0, 0, k * 0.08)))
        parts.append(kit.bbox('ledge', dstone, (w + 0.03, w + 0.03, 0.025), at=(0, 0, h - 0.025), width=0.005))
        for f, (dx, dy, r) in enumerate(((0, -1, 0), (1, 0, math.pi / 2), (0, 1, 0), (-1, 0, math.pi / 2))):
            for j in (-1, 1):
                sl = kit.box(f'slit{f}{j}', kit.mat('#2a2630'), (0.012, 0.008, 0.05), at=(dx * (w / 2 + 0.003) + (j * w * 0.25 if dy else 0), dy * (w / 2 + 0.003) + (j * w * 0.25 if dx else 0), h * 0.35))
                sl.rotation_euler = (0, 0, r)
        parts.append(kit.cone('arch', kit.mat('#5e3f2a'), w * 0.15, w * 0.15, 0.01, seg=12, at=(0, -w / 2 - 0.002, h * 0.28)))
        parts[-1].rotation_euler = (math.pi / 2, 0, 0)
        for k in range(3):
            parts.append(kit.bbox(f'step{k}', dstone, (w * 0.42 - k * 0.02, 0.025, 0.012), at=(0, -w / 2 - 0.02 + k * 0.008, k * 0.012), width=0.003))
        parts.append(kit.box('archstone', dstone, (w * 0.36, 0.014, 0.018), at=(0, -w / 2 - 0.004, h * 0.28 + w * 0.13)))
        parts.append(kit.cone('finial', kit.mat('#d8b860', rough=0.35), 0.015, 0.0, 0.06, seg=6, at=(0, 0, h + 0.045 + 0.16 + 0.05 * tier - 0.01)))
        if tier >= 2:
            for k, (sx, sy) in enumerate(corners):
                x, y = sx * w / 2, sy * w / 2; th = h * 1.15
                parts += kit.crenels(f'twc{k}', dstone, 0.072, th - 0.015, n=6, size=0.03) if False else []
                parts.append(kit.cone(f'twl{k}', dstone, 0.085, 0.085, 0.02, seg=12, at=(x, y, th - 0.02)))
                parts.append(kit.box(f'tww{k}', kit.mat('#2a2630'), (0.02, 0.01, 0.035), at=(x, y - 0.073, th * 0.6)))
    # the keep's own roof: a tall spire in the realm's colour, a flag on top
    parts.append(kit.cone('spire', kit.team(), w * 0.42, 0.0, 0.16 + 0.05 * tier, seg=4, at=(0, 0, h + 0.045), rot=math.pi / 4))
    parts += kit.banner('flag', (0, 0, h + 0.2 + 0.05 * tier), pole_h=0.18, size=0.1 + 0.02 * tier)
    return parts

def plaza(kit, tier):
    # trodden ground under the town, a little wider with each tier
    import bmesh
    bm = bmesh.new()
    bmesh.ops.create_circle(bm, cap_ends=True, segments=24 if HI else 10, radius=0.5 + 0.1 * tier)
    for v in bm.verts: v.co.y *= 0.9; v.co.z = 0.004
    kit.obj('plaza', bm, kit.mat('#b9a276' if tier == 0 else '#cdbb94', rough=0.95))

def build(kit, tier=1):
    from . import _racecity as rc
    rs = rc.style()
    rnd = random.Random(40 + tier)
    plaza(kit, tier)
    if rs: rc.keep(kit, tier, HI)
    else: keep(kit, tier)
    # cottages in rings about the keep, leaving the front-right open; Blender's -y is the map's south
    n = (5, 10, 15, 20)[tier]
    placed = []
    tries = 0
    while len(placed) < n and tries < 400:
        tries += 1
        a = rnd.uniform(0, math.tau); r = rnd.uniform(0.3, 0.5 + 0.1 * tier)
        x, y = math.cos(a) * r, math.sin(a) * r * 0.9
        if x > 0.15 and y < -0.1: continue          # where a unit stands
        if any((x - px) ** 2 + (y - py) ** 2 < 0.17 ** 2 for px, py in placed): continue
        placed.append((x, y))
        roof = rnd.choice(('#b4583a', '#a04c32', '#c06a45', '#7f5f4a'))
        s = rnd.uniform(0.75, 1.0) * (1 + 0.05 * tier)
        rr = a + math.pi / 2 + rnd.uniform(-0.3, 0.3); ch = rnd.random() < 0.6
        if rs: rc.house(kit, f'h{len(placed)}', (x, y, 0), rr, s, random.Random(len(placed) * 7 + tier), HI)
        elif HI: house_hi(kit, f'h{len(placed)}', (x, y, 0), rr, s, roof, ch, random.Random(len(placed) * 7 + tier), storeys=2 if tier >= 2 and len(placed) % 3 == 0 else 1)
        else: kit.house(f'h{len(placed)}', (x, y, 0), rot=rr, scale=s, roof=roof, chimney=ch)
    if HI:
        # a well in the square, market stalls, barrels and crates, garden trees and vegetable plots between the houses
        stone = kit.mat('#a8a296')
        wx, wy = 0.32, -0.3
        kit.cone('well', stone, 0.05, 0.05, 0.04, seg=14, at=(wx, wy, 0))
        kit.cone('water', kit.mat('#3a6a8a', rough=0.2), 0.04, 0.04, 0.002, seg=14, at=(wx, wy, 0.038))
        for j in (-1, 1): kit.rod(f'wpost{j}', kit.mat('#6e4a31'), (wx + j * 0.045, wy, 0.04), (wx + j * 0.045, wy, 0.12), 0.006, seg=4)
        kit.gable('wroof', kit.mat('#8a5a36'), 0.11, 0.07, 0.04, at=(wx, wy, 0.12), overhang=0.15)
        nst = (0, 2, 3, 4)[tier]
        for k in range(nst):
            a = -0.9 + k * 0.55
            stall(kit, f'st{k}', (0.18 + math.cos(a) * 0.32, -0.15 + math.sin(a) * 0.2, 0), a + math.pi / 2, rnd)
        for k in range(3 + tier * 2):
            placedxy = placed[k % len(placed)]
            bx, by = placedxy[0] * 1.0 + 0.1, placedxy[1] * 1.0 - 0.06
            if k % 2: barrel(kit, f'b{k}', (bx, by, 0))
            else: kit.bbox(f'cr{k}', kit.mat('#a07a4a'), (0.035, 0.035, 0.03), at=(bx, by, 0), width=0.004)
        for k in range(4 + tier * 2):
            a = rnd.uniform(0, math.tau); r = rnd.uniform(0.35, 0.55 + 0.1 * tier)
            x, y = math.cos(a) * r, math.sin(a) * r * 0.9
            if x > 0.15 and y < -0.1: continue
            if any((x - px) ** 2 + (y - py) ** 2 < 0.11 ** 2 for px, py in placed): continue
            if k % 3 == 2:
                kit.box(f'plot{k}', kit.mat('#7a5a3a', rough=0.95), (0.1, 0.07, 0.008), at=(x, y, 0)).rotation_euler = (0, 0, a)
                for j in range(3):
                    kit.box(f'row{k}{j}', kit.mat('#6aa040'), (0.09, 0.01, 0.014), at=(x + math.cos(a + 1.57) * (j - 1) * 0.022, y + math.sin(a + 1.57) * (j - 1) * 0.022, 0.008)).rotation_euler = (0, 0, a)
            else:
                tree(kit, f'tr{k}', (x, y, 0), s=rnd.uniform(0.8, 1.2))
    if tier >= 2:
        # a low wall arc behind the town
        stone = kit.mat(rs['stone'] if rs else '#b9b5ab')
        R = 0.78 + 0.08 * tier
        for k in range(14):
            a = math.pi * 0.15 + k / 13 * math.pi * 0.95
            kit.box(f'wall{k}', stone, (0.2, 0.05, 0.1), at=(math.cos(a) * R, math.sin(a) * R * 0.9, 0)).rotation_euler = (0, 0, a + math.pi / 2)
            if HI:
                for j in (-1, 1):   # battlements along the wall top, and a tower at every third stretch
                    c = kit.box(f'wc{k}{j}', kit.mat(kit.shade(rs['stone'], -0.1) if rs else '#a8a49a'), (0.05, 0.055, 0.035), at=(math.cos(a) * R + j * 0.05 * -math.sin(a), math.sin(a) * R * 0.9 + j * 0.05 * math.cos(a), 0.1))
                    c.rotation_euler = (0, 0, a + math.pi / 2)
                if k % 4 == 0:
                    kit.cone(f'wt{k}', stone, 0.06, 0.055, 0.17, seg=12, at=(math.cos(a) * R, math.sin(a) * R * 0.9, 0))
                    kit.cone(f'wtr{k}', kit.team(), 0.075, 0.0, 0.1, seg=12, at=(math.cos(a) * R, math.sin(a) * R * 0.9, 0.17))
