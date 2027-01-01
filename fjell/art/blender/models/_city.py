# A city, by how big it has grown: cottages about a keep that rises with each tier, flags and the keep's roof in the
# realm's colour. tier 0 hamlet, 1 town, 2 city, 3 great city. Fits inside a tile (a tile is 2 across); the front-right of
# the tile is left open, where a unit in the city stands.
import math, random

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
        return parts
    w = 0.26 + 0.05 * tier; h = 0.38 + 0.14 * tier
    parts.append(kit.box('keep', stone, (w, w, h)))
    parts += kit.crenels('cren', dstone, 0, h, n=3, size=0.045, square=w / 2 - 0.02)
    parts.append(kit.box('door', kit.mat('#5e3f2a'), (w * 0.3, 0.01, h * 0.28), at=(0, -w / 2 - 0.004, 0)))
    for k in range(2):
        parts.append(kit.box(f'win{k}', kit.mat('#3a3440'), (0.035, 0.01, 0.05), at=((k - 0.5) * w * 0.45, -w / 2 - 0.004, h * 0.6)))
    if tier >= 2:
        # corner towers with pointed roofs in the realm's colour
        corners = ((-1, -1), (1, -1), (1, 1), (-1, 1)) if tier == 3 else ((-1, -1), (1, 1))
        for k, (sx, sy) in enumerate(corners):
            x, y = sx * w / 2, sy * w / 2; th = h * 1.15
            parts.append(kit.cone(f'tw{k}', stone, 0.075, 0.07, th, seg=8, at=(x, y, 0)))
            parts.append(kit.cone(f'tr{k}', kit.team(), 0.095, 0.0, 0.18, seg=8, at=(x, y, th)))
    # the keep's own roof: a tall spire in the realm's colour, a flag on top
    parts.append(kit.cone('spire', kit.team(), w * 0.42, 0.0, 0.16 + 0.05 * tier, seg=4, at=(0, 0, h + 0.045), rot=math.pi / 4))
    parts += kit.banner('flag', (0, 0, h + 0.2 + 0.05 * tier), pole_h=0.18, size=0.1 + 0.02 * tier)
    return parts

def plaza(kit, tier):
    # trodden ground under the town, a little wider with each tier
    import bmesh
    bm = bmesh.new()
    bmesh.ops.create_circle(bm, cap_ends=True, segments=10, radius=0.5 + 0.1 * tier)
    for v in bm.verts: v.co.y *= 0.9; v.co.z = 0.004
    kit.obj('plaza', bm, kit.mat('#b9a276' if tier == 0 else '#cdbb94', rough=0.95))

def make(kit, tier=1):
    rnd = random.Random(40 + tier)
    plaza(kit, tier)
    keep(kit, tier)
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
        kit.house(f'h{len(placed)}', (x, y, 0), rot=a + math.pi / 2 + rnd.uniform(-0.3, 0.3), scale=s, roof=roof, chimney=rnd.random() < 0.6)
    if tier >= 2:
        # a low wall arc behind the town
        stone = kit.mat('#b9b5ab')
        R = 0.78 + 0.08 * tier
        for k in range(14):
            a = math.pi * 0.15 + k / 13 * math.pi * 0.95
            kit.box(f'wall{k}', stone, (0.2, 0.05, 0.1), at=(math.cos(a) * R, math.sin(a) * R * 0.9, 0)).rotation_euler = (0, 0, a + math.pi / 2)
