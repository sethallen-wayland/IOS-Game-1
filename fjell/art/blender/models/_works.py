# Pieces shared by the tile improvements (farm, mine, lumber camp, pasture, camp, quarry, plantation, fishing boats,
# crystal well). Each improvement fills its whole tile, about 2 across (corners 1.15 from the middle), leaving the middle
# clear for the units that stand there. Blender axes: z up, +y is the map's north.
import math, random

WOOD = '#8a6a3f'; DWOOD = '#5e4127'; LWOOD = '#c9a16a'; STONE = '#b9b4a8'; DSTONE = '#8f8a80'; WALL = '#efe2c4'
ROCK = '#868790'; DROCK = '#6c6b74'; GOLD = '#e8b94a'; CREAM = '#f1ead8'; DARK = '#2a2420'

HI = False   # True while making the close-up version

def race_mark(kit, at=(-0.72, -0.12)):
    """Something of the race's own at the edge of a work: a carved leaf post, a rune stone, a skull totem, a violet lamp, a
    feathered totem, a beehive, a brazier, a shell lamp, a striped awning, an antler pole or a grave stone."""
    from . import _figure as f
    R = f.RACE; x, y = at
    if not R or R == 'humans': return
    wood = kit.mat('#7a5a3a'); st = kit.mat('#8a847a')
    if R == 'elves':
        kit.rod('mk', kit.mat('#c9b48a'), (x, y, 0), (x, y, 0.26), 0.016, seg=6)
        for k in range(3): kit.cone(f'mkl{k}', kit.mat('#6a9a52'), 0.03, 0.0, 0.07, seg=4, at=(x, y, 0.16 + k * 0.04)).rotation_euler = (0, 0.9 * (k - 1), 0)
    elif R == 'dwarves':
        kit.box('mk', st, (0.08, 0.05, 0.16), at=(x, y, 0)); kit.box('mkr', kit.mat('#ffb050', glow=0.5), (0.03, 0.054, 0.05), at=(x, y, 0.07))
    elif R == 'orcs':
        kit.rod('mk', wood, (x, y, 0), (x, y, 0.3), 0.014, seg=5); kit.blob('mks', kit.mat('#e0d8c0'), (0.035, 0.035, 0.035), at=(x, y, 0.31), subdiv=1, jitter=0.05)
        kit.cone('mkh0', kit.mat('#e0d8c0'), 0.01, 0.0, 0.06, seg=4, at=(x - 0.03, y, 0.32)).rotation_euler = (0, -1.0, 0)
        kit.cone('mkh1', kit.mat('#e0d8c0'), 0.01, 0.0, 0.06, seg=4, at=(x + 0.03, y, 0.32)).rotation_euler = (0, 1.0, 0)
    elif R == 'darkelves':
        kit.rod('mk', kit.mat('#2a2433'), (x, y, 0), (x, y, 0.26), 0.01, seg=5); kit.cone('mkc', kit.mat('#b070ff', glow=1.0), 0.025, 0.0, 0.07, seg=4, at=(x, y, 0.26))
    elif R == 'lizardfolk':
        kit.rod('mk', kit.mat('#9a7a4a'), (x, y, 0), (x, y, 0.28), 0.018, seg=6)
        for k, col in enumerate(('#e8a020', '#4fae9a', '#c04030')): kit.cone(f'mkf{k}', kit.mat(col), 0.012, 0.0, 0.08, seg=3, at=(x + (k - 1) * 0.02, y, 0.27)).rotation_euler = (0, (k - 1) * 0.5, 0)
    elif R == 'halflings':
        kit.box('mk', wood, (0.05, 0.05, 0.06), at=(x, y, 0)); kit.blob('mkh', kit.mat('#e0b040'), (0.04, 0.04, 0.05), at=(x, y, 0.1), subdiv=1, jitter=0)
    elif R == 'drakkull':
        kit.rod('mk', kit.mat('#3a3030'), (x, y, 0), (x, y, 0.2), 0.012, seg=5); kit.cone('mkb', kit.mat('#3a3030'), 0.02, 0.045, 0.04, seg=8, at=(x, y, 0.2))
        kit.cone('mkf', kit.mat('#ff7a2a', glow=1.2), 0.035, 0.0, 0.08, seg=6, at=(x, y, 0.23))
    elif R == 'seaelves':
        kit.rod('mk', kit.mat('#e6eef2'), (x, y, 0), (x, y, 0.26), 0.01, seg=6); kit.blob('mks', kit.mat('#f0d8c8', glow=0.3), (0.035, 0.02, 0.03), at=(x, y, 0.27), subdiv=1, jitter=0)
    elif R == 'ashari':
        for k in (-1, 1): kit.rod(f'mk{k}', wood, (x + k * 0.05, y, 0), (x + k * 0.05, y, 0.16), 0.007, seg=4)
        kit.box('mka', kit.team(), (0.13, 0.08, 0.008), at=(x, y, 0.16)); kit.box('mka2', kit.mat('#e6d2b0'), (0.04, 0.081, 0.009), at=(x, y, 0.16))
    elif R == 'rimeborn':
        kit.rod('mk', kit.mat('#8a7a68'), (x, y, 0), (x, y, 0.26), 0.014, seg=5)
        for k in (-1, 1): kit.rod(f'mka{k}', kit.mat('#e8dcc0'), (x, y, 0.24), (x + k * 0.06, y, 0.32), 0.007, seg=4)
    elif R == 'barrowed':
        kit.box('mk', kit.mat('#7a7a70'), (0.07, 0.03, 0.14), at=(x, y, 0)); kit.box('mkg', kit.mat('#9ad8ff', glow=0.6), (0.02, 0.034, 0.04), at=(x, y, 0.08))

def race_gate(kit, at, wd=0.38, h=0.3):
    """A mine's or quarry's entrance in its race's way, over the plain timber frame: a rune-cut stone gate with two statues,
    a tusked bone arch, a carved leaf arch, thorned dark posts, serpent-headed pillars, a round door-frame, a glowing basalt
    gate, a shell arch, a pointed sandstone arch, antlered logs or a trilithon of standing stones."""
    from . import _figure as f
    R = f.RACE; x, y = at
    if not R or R == 'humans': return
    from . import _racecity as rc
    st = rc.STYLES[R]; stone = kit.mat(st['stone']); dk = kit.mat(kit.shade(st['stone'], -0.2))
    if R in ('dwarves', 'barrowed', 'ashari', 'drakkull', 'lizardfolk'):
        for k in (-1, 1): kit.box(f'gp{k}', stone, (0.07, 0.07, h * 1.1), at=(x + k * wd * 0.55, y - 0.03, 0))
        kit.box('gl', dk, (wd * 1.4, 0.08, 0.06), at=(x, y - 0.03, h * 1.1))
        if R == 'dwarves':
            for k in (-1, 1): kit.box(f'gs{k}', dk, (0.06, 0.06, h * 0.8), at=(x + k * wd * 0.85, y - 0.1, 0)); kit.box(f'gsh{k}', dk, (0.05, 0.05, 0.05), at=(x + k * wd * 0.85, y - 0.1, h * 0.8))
            for k in range(3): kit.box(f'gr{k}', kit.mat('#ffb050', glow=0.6), (0.03, 0.01, 0.03), at=(x - 0.08 + k * 0.08, y - 0.075, h * 1.12))
        elif R == 'drakkull': kit.box('gg', kit.mat('#ff7a2a', glow=1.0), (wd * 0.6, 0.01, 0.03), at=(x, y - 0.075, h * 1.13))
        elif R == 'ashari': kit.cone('gpt', stone, wd * 0.5, 0.0, 0.16, seg=4, at=(x, y - 0.03, h * 1.16), rot=math.pi / 4).scale = (1, 0.2, 1)
        elif R == 'lizardfolk':
            for k in (-1, 1): kit.blob(f'gsn{k}', kit.mat('#4fae9a'), (0.04, 0.06, 0.035), at=(x + k * wd * 0.55, y - 0.08, h * 1.1 + 0.03), subdiv=1, jitter=0)
        elif R == 'barrowed': kit.box('gg', kit.mat('#9ad8ff', glow=0.6), (0.03, 0.01, 0.05), at=(x, y - 0.075, h * 1.15))
    elif R in ('orcs', 'rimeborn'):
        bone = kit.mat('#e8dcc0', rough=0.6)
        for k in (-1, 1): kit.rod(f'gt{k}', bone, (x + k * wd * 0.6, y - 0.05, 0), (x + k * wd * 0.15, y - 0.08, h * 1.35), 0.03, seg=6, r1=0.008)
        if R == 'rimeborn':
            for k in (-1, 1): kit.rod(f'ga{k}', bone, (x, y - 0.06, h * 1.2), (x + k * 0.12, y - 0.06, h * 1.45), 0.01, seg=4)
        else: kit.blob('gsk', bone, (0.05, 0.045, 0.05), at=(x, y - 0.08, h * 1.25), subdiv=1, jitter=0.05)
    elif R in ('elves', 'seaelves', 'halflings', 'darkelves'):
        col = {'elves': kit.mat('#c9b48a'), 'seaelves': kit.mat('#f0f0ea'), 'halflings': kit.mat('#a87a48'), 'darkelves': kit.mat('#2a2433')}[R]
        n = 7
        for k in range(n):
            a0, a1 = math.pi * k / n, math.pi * (k + 1) / n
            kit.rod(f'garc{k}', col, (x + math.cos(a0) * wd * 0.6, y - 0.06, h * 0.75 + math.sin(a0) * h * 0.55), (x + math.cos(a1) * wd * 0.6, y - 0.06, h * 0.75 + math.sin(a1) * h * 0.55), 0.02, seg=5)
        for k in (-1, 1): kit.rod(f'gp{k}', col, (x + k * wd * 0.6, y - 0.06, 0), (x + k * wd * 0.6, y - 0.06, h * 0.75), 0.02, seg=5)
        if R == 'elves':
            for k in range(3): kit.cone(f'gl{k}', kit.mat('#6a9a52'), 0.03, 0.0, 0.07, seg=4, at=(x - 0.1 + k * 0.1, y - 0.06, h * 1.25)).rotation_euler = (0, 0.6 * (k - 1), 0)
        elif R == 'darkelves':
            for k in range(4): kit.cone(f'gth{k}', kit.mat('#54486a'), 0.012, 0.0, 0.07, seg=4, at=(x - 0.15 + k * 0.1, y - 0.06, h * 1.2))
        elif R == 'seaelves': kit.blob('gsh', kit.mat('#f0d8c8', glow=0.2), (0.05, 0.02, 0.04), at=(x, y - 0.07, h * 1.32), subdiv=1, jitter=0)
        elif R == 'halflings': kit.cone('gd', kit.mat('#3a6a3a'), 0.02, 0.02, 0.01, seg=10, at=(x, y - 0.065, h * 1.3)).rotation_euler = (math.pi / 2, 0, 0)

def detailed(draw, clutter=None, mark=(-0.72, -0.12)):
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
            if mark: race_mark(kit, mark)
            if clutter is not None: scatter(kit, [] if clutter is True else clutter)
        finally:
            kit.cone, kit.blob, kit.rod = cone0, blob0, rod0; HI = False
    def far(kit):
        global HI; HI = False; draw(kit)
        if mark: race_mark(kit, mark)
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

# what each race grows in place of wheat / greens / fallow, and its soil
CROPS = {
    'elves': ('#e8d890', '#8fcf6a', '#b0806a', '#6a5a3a'), 'dwarves': ('#c8a070', '#b89a7a', '#7a6a5a', '#5a4a3a'),   # dwarves: mushroom caps
    'orcs': ('#c8a050', '#7a8a3a', '#8a6040', '#6a4a30'), 'darkelves': ('#9a7ab0', '#5a4a7a', '#4a3a4a', '#3a3038'),
    'lizardfolk': ('#cfe07a', '#4fa070', '#5a8a9a', '#5a7a6a'),   # rice in flooded paddies
    'halflings': ('#f0d060', '#5aa838', '#a0703a', '#7a5a3c'), 'drakkull': ('#d04a2a', '#a0602a', '#5a4038', '#3a2e2a'),   # fire peppers in ash
    'seaelves': ('#cfe0a0', '#3f9f8a', '#8aa0a0', '#6a7a7a'), 'ashari': ('#e8c060', '#8a9a40', '#c0a070', '#a08060'),
    'rimeborn': ('#d8d0a0', '#8aa08a', '#a0a0a0', '#6a6a68'), 'barrowed': ('#9a9a80', '#6a7a5a', '#5a5a50', '#4a4a44'),
}

def field(kit, tag, at, rot, w, d, soil, crop, rows, ridge):
    """A ploughed field: soil with raised rows of a crop (each race's own crop and soil; lizardfolk flood theirs)."""
    x, y = at
    from . import _figure as f
    c = CROPS.get(f.RACE)
    if c:
        crop = {'#f0cf63': c[0], '#6fae48': c[1], '#94683f': c[2]}.get(crop.lower(), crop); soil = c[3]
        if f.RACE == 'lizardfolk':
            kit.parent([kit.box(tag + 'flood', kit.mat('#5a8aa0', rough=0.15), (w * 1.02, d * 1.02, 0.03))], (x, y, 0), math.radians(rot))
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
    from . import _figure as f, _racecity as rc
    if f.RACE in rc.STYLES:   # the race's own house (see _racecity)
        rc.house(kit, tag, (at[0], at[1], 0), math.radians(rot), w / 0.2, random.Random(len(tag)), HI)
        return
    if HI:
        from . import _city
        _city.house_hi(kit, tag, (at[0], at[1], 0), math.radians(rot), w / 0.22, roof, chimney, random.Random(len(tag)), wall=wall)
        return
    kit.house(tag, (at[0], at[1], 0), math.radians(rot), 1.0, wall=wall, roof=roof, w=w, d=d, h=h, chimney=chimney)

def log(kit, tag, a, b, r=0.045, col=WOOD):
    kit.rod(tag, kit.mat(col), a, b, r, seg=6)
    # pale cut ends
    kit.rod(tag + 'e', kit.mat(LWOOD), b, tuple(b[i] + (b[i] - a[i]) * 0.02 for i in range(3)), r * 0.96, seg=6)

# what each race herds in place of sheep: body, head and legs colours, and what marks it out
HERDS = {'elves': ('#9a7a56', '#8a6a48', 'antlers'), 'dwarves': ('#b8b0a0', '#6a645a', 'goathorns'), 'orcs': ('#5a4032', '#3a2a20', 'tusks'),
         'darkelves': ('#3a2f4a', '#2a2433', 'shell'), 'lizardfolk': ('#5a9a4a', '#4a8a3a', 'tail'), 'halflings': ('#e8b0a0', '#d89a8a', 'snout'),
         'drakkull': ('#a83222', '#7a2216', 'wings'), 'seaelves': ('#f4f4f0', '#e8a020', 'beak'), 'ashari': ('#c9a070', '#b08a5a', 'hump'),
         'rimeborn': ('#5a4a3a', '#3a2e26', 'shag'), 'barrowed': ('#c9c4b0', '#8a8a80', 'bones')}

def sheep(kit, tag, at, yaw, wool=CREAM):
    from . import _figure as f
    if f.RACE in HERDS: return beast(kit, tag, at, yaw, *HERDS[f.RACE])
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

def beast(kit, tag, at, yaw, body, head, mark):
    """A race's herd beast: deer, goats, boars, beetles, lizards, pigs, drakelings, geese, camels, yaks or bone hounds."""
    x, y = at; c, s = math.cos(yaw), math.sin(yaw)
    B, H = kit.mat(body), kit.mat(head)
    P = lambda dx, dy, dz: (x + c * dx - s * dy, y + s * dx + c * dy, dz)
    if mark == 'beak':   # a goose: a round body on short legs, a long neck
        kit.blob(tag + 'b', B, (0.07, 0.045, 0.045), at=P(0, 0, 0.07), subdiv=2 if HI else 1, jitter=0.02)
        kit.rod(tag + 'n', B, P(0.05, 0, 0.08), P(0.08, 0, 0.16), 0.014, seg=5)
        kit.cone(tag + 'k', H, 0.012, 0.0, 0.04, seg=4, at=P(0.085, 0, 0.16)).rotation_euler = (0, math.pi / 2, yaw)
        for k in (-1, 1): kit.rod(f'{tag}l{k}', H, P(0, k * 0.02, 0), P(0, k * 0.02, 0.04), 0.006, seg=3)
        return
    long = mark in ('tail', 'shell')
    kit.blob(tag + 'b', B, (0.11 if long else 0.1, 0.055 if mark != 'shag' else 0.075, 0.05 if long else 0.065 if mark != 'shag' else 0.08),
             at=P(0, 0, 0.06 if long else 0.1), subdiv=2 if HI else 1, jitter=0.03 if mark != 'shag' else 0.15, seed=len(tag))
    hz = 0.07 if long else 0.14 if mark != 'hump' else 0.2
    kit.blob(tag + 'h', H, (0.04, 0.03, 0.035), at=P(0.11, 0, hz), subdiv=1, jitter=0.03)
    lh = 0.04 if long else 0.07 if mark != 'hump' else 0.1
    for k, (dx, dy) in enumerate(((0.05, 0.03), (0.05, -0.03), (-0.05, 0.03), (-0.05, -0.03))):
        kit.rod(f'{tag}l{k}', H, P(dx, dy * (1.5 if long else 1), 0), P(dx, dy, lh), 0.01 if mark != 'bones' else 0.006, seg=4)
    if mark == 'antlers':
        for k in (-1, 1): kit.rod(f'{tag}a{k}', kit.mat('#e8dcc0'), P(0.11, k * 0.01, hz + 0.02), P(0.12, k * 0.05, hz + 0.09), 0.005, seg=3)
    elif mark == 'goathorns':
        for k in (-1, 1): kit.cone(f'{tag}a{k}', kit.mat('#e8dcc0'), 0.01, 0.0, 0.05, seg=5, at=P(0.1, k * 0.015, hz + 0.02)).rotation_euler = (k * 0.3, -0.8, yaw)
    elif mark == 'tusks':
        for k in (-1, 1): kit.cone(f'{tag}a{k}', kit.mat('#f0ead8'), 0.006, 0.0, 0.03, seg=4, at=P(0.14, k * 0.015, hz - 0.01)).rotation_euler = (0, -1.2, yaw)
        kit.cone(tag + 'bristle', H, 0.02, 0.0, 0.03, seg=4, at=P(0, 0, 0.16))
    elif mark == 'shell':
        kit.blob(tag + 'sh', kit.mat('#54486a', rough=0.3), (0.1, 0.058, 0.04), at=P(-0.01, 0, 0.08), subdiv=2 if HI else 1, jitter=0)
    elif mark == 'tail':
        kit.rod(tag + 't', B, P(-0.1, 0, 0.06), P(-0.22, 0.03, 0.02), 0.02, seg=5, r1=0.004)
    elif mark == 'snout':
        kit.cone(tag + 'sn', H, 0.015, 0.015, 0.02, seg=6, at=P(0.145, 0, hz - 0.005)).rotation_euler = (0, math.pi / 2, yaw)
    elif mark == 'wings':
        for k in (-1, 1): kit.cone(f'{tag}w{k}', kit.mat('#7a2216'), 0.05, 0.0, 0.08, seg=3, at=P(0, k * 0.05, 0.14)).rotation_euler = (k * 1.1, 0, yaw)
        kit.rod(tag + 't', B, P(-0.1, 0, 0.1), P(-0.2, 0, 0.06), 0.015, seg=4, r1=0.003)
    elif mark == 'hump':
        kit.blob(tag + 'hp', B, (0.04, 0.035, 0.04), at=P(-0.01, 0, 0.16), subdiv=1, jitter=0)
        kit.rod(tag + 'n', B, P(0.08, 0, 0.12), P(0.11, 0, 0.19), 0.016, seg=5)
    elif mark == 'shag':
        for k in (-1, 1): kit.cone(f'{tag}a{k}', kit.mat('#e8dcc0'), 0.01, 0.0, 0.05, seg=5, at=P(0.11, k * 0.025, hz + 0.02)).rotation_euler = (k * 1.2, 0, yaw)
    elif mark == 'bones' and HI:
        for k in range(3): kit.rod(f'{tag}r{k}', kit.mat('#e0d8c0'), P(-0.03 + k * 0.03, -0.05, 0.08), P(-0.03 + k * 0.03, 0.05, 0.08), 0.004, seg=3)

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
