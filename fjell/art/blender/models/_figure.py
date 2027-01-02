# The people and beasts of the units. A unit is one figure, larger than life so it reads on the map, standing on a disc in
# the realm's colour; its tunic or tabard is in that colour too. Blender axes: z up, -y toward the viewer (the map's south).
# About 0.6 tall.
import math

HI = False   # True while making a unit's close-up (detailed) version; see detailed() below

SKIN = '#e0ac84'; LEATHER = '#6e4527'; STEEL = '#b4bcc8'; DSTEEL = '#737b88'; WOOD = '#7a5236'; CLOTH = '#d9cfb8'

# How each race's people are built and dressed (the same looks as the Godot game's figures): skin, hair, build (tall,
# wide), features, the colour of their metal, leather, cloth and wood, and what they ride.
LOOKS = {
    'humans': {},
    'elves': dict(skin='#f0d2b4', hair='#f2dc8a', tall=1.13, wide=0.84, ears=1, metal='#e3e8cf', metald='#a9b88c', leather='#7a6038', tunic='#3f7a46', wood='#c9b48a', mount='elk'),
    'dwarves': dict(hair='#d8642a', tall=0.8, wide=1.34, beard=1, metal='#b9b2a4', metald='#6e6a68', leather='#5a3a22', tunic='#7a5a3a', wood='#6e4a2c', mount='ram'),
    'orcs': dict(skin='#9cc862', hair='#2a2b33', tall=1.02, wide=1.3, tusks=1, metal='#8f867a', metald='#5c554d', leather='#6e4c2e', tunic='#a8824e', wood='#5a4030', mount='wolf'),
    'darkelves': dict(skin='#b9a8cc', hair='#f1eef6', tall=1.1, wide=0.86, ears=1, metal='#54486a', metald='#2e2838', leather='#2a2030', tunic='#3a2f4a', wood='#3a3038', mount='panther'),
    'lizardfolk': dict(skin='#4fae9a', hair='#e8a020', wide=1.06, snout=1, tail=1, barefoot=1, metal='#e0d6b0', metald='#a89a70', leather='#7a5a30', tunic='#c9a35a', wood='#9a7a4a', mount='lizard'),
    'halflings': dict(hair='#8a5a34', tall=0.66, wide=1.0, barefoot=1, metal='#c08552', metald='#8a6a4a', leather='#6e4527', tunic='#7a9a4a', wood='#a87a48', mount='pony'),
    'drakkull': dict(skin='#d4402a', hair='#f0e4c4', tall=1.07, wide=1.08, snout=1, horns=1, tail=1, wings=1, barefoot=1, metal='#c0903a', metald='#7a5222', leather='#235058', tunic='#e8782a', wood='#5a4038', mount='drake'),
    'seaelves': dict(skin='#f0d2b4', hair='#cfe4ef', tall=1.12, wide=0.85, ears=1, metal='#e6eef2', metald='#8fa9bd', leather='#5a6a7a', tunic='#2f6f9f', wood='#d9c9a0'),
    'ashari': dict(skin='#c48e66', hair='#2a2028', tall=1.04, wide=0.94, metal='#e6c38a', metald='#a6824e', leather='#7a4a3a', tunic='#b0447a', wood='#c9a070', veil='#e6d2b0'),
    'rimeborn': dict(skin='#c4d6e2', hair='#f2f6f8', tall=1.26, wide=1.36, beard=1, metal='#cdd6dc', metald='#7d8a94', leather='#6a5a4a', tunic='#4f7a96', wood='#8a7a68', mount='ram'),
    'barrowed': dict(skin='#c9c4b0', hair='#3a3a40', wide=0.84, eyes=1, hunch=1, metal='#8a8a7a', metald='#4a4a48', leather='#3a342e', tunic='#3d3d4a', wood='#4a4238', mount='wolf'),
}
LOOK = {}
RACE = None   # the race the units are being made for (None: the base look)
MOUNTS = {   # coat, mane
    'horse': ('#8a5a3a', '#3a2a20'), 'elk': ('#9a7a56', '#e8dcc0'), 'ram': ('#d8d0bc', '#a89a80'), 'boar': ('#5a4032', '#2a1e18'),
    'panther': ('#2a2630', '#1a181e'), 'lizard': ('#5a9a4a', '#e8a020'), 'pony': ('#a8743e', '#f0e0c0'), 'drake': ('#a83222', '#f0c040'),
    'wolf': ('#7a7a80', '#4a4a50'),
}

def look(race):
    """Sets the race the next units are made for (None: the base look), with the colours it swaps."""
    global LOOK, RACE
    import kit
    RACE = race
    LOOK = dict(LOOKS.get(race) or {}) if race else {}
    kit.REMAP.clear()
    L = LOOK
    swap = {SKIN: L.get('skin'), '#5a3a22': L.get('hair'), STEEL: L.get('metal'), DSTEEL: L.get('metald'), LEATHER: L.get('leather'),
            WOOD: L.get('wood'), '#8a6240': L.get('wood'), '#4f6b3a': L.get('tunic'), '#4f8f4a': L.get('tunic'), '#4a3020': L.get('skin', SKIN) if L.get('barefoot') else None}
    for a, b in swap.items():
        if b: kit.REMAP[a.lower()] = b

def _build(kit):
    """The race's build: every part but the base stretched by its height and breadth, baked into the meshes."""
    t, w = LOOK.get('tall', 1.0), LOOK.get('wide', 1.0)
    if t == 1 and w == 1: return
    import bpy
    from mathutils import Matrix
    bpy.context.view_layer.update()
    S = Matrix.Translation((0, 0, 0.03)) @ Matrix.Diagonal((w, w, t, 1)) @ Matrix.Translation((0, 0, -0.03))
    for o in list(bpy.data.objects):
        if o.type != 'MESH' or o.name.startswith('base'): continue
        if o.data.users > 1: o.data = o.data.copy()
        o.data.transform(S @ o.matrix_world); o.matrix_world = Matrix.Identity(4)

def detailed(draw):
    """Turns a unit's drawing into its two versions: make() close up, with the fine detail, and far(), the plain one."""
    def make(kit):
        global HI; HI = True
        try: draw(kit); _build(kit)
        finally: HI = False
    def far(kit):
        global HI; HI = False; draw(kit); _build(kit)
    return make, far

def _features(kit, tag, x, y, hz, top, z, s, helm):
    """The race's features on a figure's head and back: ears, tusks, a snout, horns, glowing eyes, a tail, wings."""
    L = LOOK
    if not L: return
    sk = kit.mat(L.get('skin', SKIN)); seg = 8 if HI else 5
    if L.get('ears'):
        for k, side in enumerate((-1, 1)):
            e = kit.cone(f'{tag}ear{k}', sk, 0.014 * s, 0.0, 0.06 * s, seg=seg, at=(x + side * 0.046 * s, y + 0.004 * s, hz + 0.0))
            e.rotation_euler = (0.25, side * 1.05, 0)
    if L.get('tusks'):
        for k, side in enumerate((-1, 1)):
            kit.cone(f'{tag}tusk{k}', kit.mat('#f0ead8'), 0.007 * s, 0.0, 0.03 * s, seg=seg, at=(x + side * 0.022 * s, y - 0.046 * s, hz - 0.034 * s)).rotation_euler = (-0.2, side * 0.2, 0)
        kit.blob(f'{tag}jaw', sk, (0.044 * s, 0.03 * s, 0.022 * s), at=(x, y - 0.03 * s, hz - 0.034 * s), subdiv=1, jitter=0)
    if L.get('snout'):
        kit.blob(f'{tag}snout', sk, (0.03 * s, 0.045 * s, 0.026 * s), at=(x, y - 0.06 * s, hz - 0.016 * s), subdiv=2 if HI else 1, jitter=0.0)
        if HI:
            for k, dx in enumerate((-0.01, 0.01)):
                kit.blob(f'{tag}nostril{k}', kit.mat('#1a1410'), (0.004 * s, 0.004 * s, 0.004 * s), at=(x + dx * s, y - 0.103 * s, hz - 0.008 * s), subdiv=1, jitter=0)
    if L.get('horns') and not helm:
        for k, side in enumerate((-1, 1)):
            h = kit.cone(f'{tag}horn{k}', kit.mat('#2a2020', rough=0.5), 0.014 * s, 0.0, 0.08 * s, seg=seg, at=(x + side * 0.03 * s, y + 0.01 * s, hz + 0.035 * s))
            h.rotation_euler = (0.7, side * 0.5, 0)
    elif L.get('horns'):
        for k, side in enumerate((-1, 1)):
            h = kit.cone(f'{tag}horn{k}', kit.mat('#2a2020', rough=0.5), 0.012 * s, 0.0, 0.06 * s, seg=seg, at=(x + side * 0.05 * s, y + 0.01 * s, hz + 0.03 * s))
            h.rotation_euler = (0.6, side * 0.9, 0)
    if L.get('eyes'):
        for k, dx in enumerate((-0.02, 0.02)):
            kit.blob(f'{tag}glow{k}', kit.mat('#9ad8ff', glow=0.6), (0.009 * s, 0.005 * s, 0.009 * s), at=(x + dx * s, y - 0.052 * s, hz + 0.01 * s), subdiv=1, jitter=0)
    if L.get('tail'):
        pts = [(x, y + 0.07 * s, z + 0.15 * s), (x, y + 0.14 * s, z + 0.08 * s), (x + 0.03 * s, y + 0.2 * s, z + 0.02 * s)]
        pole(kit, f'{tag}tail0', pts[0], pts[1], 0.03 * s, sk, 0.02 * s)
        pole(kit, f'{tag}tail1', pts[1], pts[2], 0.02 * s, sk, 0.004 * s)
    if L.get('wings'):
        import bmesh
        wm = kit.mat(kit.shade(L.get('skin', SKIN), -0.35))
        for k, side in enumerate((-1, 1)):
            bm = bmesh.new()
            r = (x + side * 0.03 * s, y + 0.06 * s, top - 0.02 * s)
            tip = (x + side * 0.2 * s, y + 0.12 * s, top + 0.12 * s)
            low = (x + side * 0.16 * s, y + 0.1 * s, top - 0.16 * s)
            mid = (x + side * 0.22 * s, y + 0.13 * s, top - 0.03 * s)
            v = [bm.verts.new(p) for p in (r, tip, mid, low)]
            bm.faces.new(v); bm.faces.new(list(reversed([bm.verts.new((p[0], p[1] + 0.004 * s, p[2])) for p in (r, tip, mid, low)])))
            kit.obj(f'{tag}wing{k}', bm, wm)
            if HI: pole(kit, f'{tag}wingbone{k}', r, tip, 0.006 * s, wm, 0.003 * s)

def base(kit, r=0.2):
    if not HI:
        kit.cone('base', kit.team('#c8c8c8'), r, r * 0.94, 0.03, seg=12)
        kit.cone('baserim', kit.mat('#3a3630'), r * 1.05, r * 1.02, 0.012, seg=12)
        return
    kit.cone('baserim', kit.mat('#3a3630'), r * 1.05, r * 1.0, 0.016, seg=24)
    kit.cone('base', kit.team('#c8c8c8'), r * 0.99, r * 0.93, 0.03, seg=24)
    kit.cone('baseinlay', kit.team('#a8a8a8'), r * 0.8, r * 0.78, 0.034, seg=24)
    kit.cone('basetop', kit.team('#d4d4d4'), r * 0.74, r * 0.72, 0.036, seg=24)

def _limb(kit, tag, a, b, r0, r1, m):
    return pole(kit, tag, a, b, r0, m, r1)

def person(kit, tag='p', at=(0, 0, 0.03), tunic=None, legs=LEATHER, skin=SKIN, helm=None, hood=None, robe=False, scale=1.0,
           hands=None, hair='#5a3a22', beard=None, cloak=None, boots='#4a3020', pauldrons=None, hat=None, armour=None, tabard=True, trim='#d8c890'):
    """A standing figure: legs, a body in `tunic` (the realm's colour unless given), arms, a head, and a helmet or hood.
    Close up it has boots, a flared tunic skirt and belt with a buckle, jointed arms ending in hands (`hands`: where the
    two hands hold things, right then left, or None to hang), a neck, a face, hair or a beard, and a cloak if asked.
    As in the Godot game's figures, a soldier is dressed in `armour` (its race's leather, metal or tunic) with a tabard in the
    realm's colour over it (`tabard`); a robe is its own colour with a sash and mantle in the realm's colour. `cloak='team'`
    is a cloak in the realm's colour."""
    x, y, z = at; s = scale
    body = kit.mat(tunic) if tunic is not None else kit.mat(armour) if armour is not None else kit.team()
    tab = armour is not None and tunic is None and tabard and not robe
    if cloak == 'team': cloak = None; cloak_team = True
    else: cloak_team = False
    cowl = kit.team() if robe and tunic is not None else body
    top = z + (0.3 if robe else 0.31) * s
    if not HI:
        if robe:
            kit.cone(tag + 'robe', body, 0.11 * s, 0.07 * s, 0.3 * s, seg=8, at=(x, y, z))
            if tunic is not None: kit.cone(tag + 'sash', kit.team(), 0.092 * s, 0.09 * s, 0.03 * s, seg=8, at=(x, y, z + 0.17 * s))
        else:
            for k, dx in enumerate((-0.04, 0.04)):
                kit.cone(f'{tag}leg{k}', kit.mat(legs), 0.03 * s, 0.028 * s, 0.16 * s, seg=5, at=(x + dx * s, y, z))
            kit.cone(tag + 'body', body, 0.085 * s, 0.075 * s, 0.17 * s, seg=7, at=(x, y, z + 0.14 * s))
            kit.cone(tag + 'belt', kit.mat(LEATHER), 0.088 * s, 0.087 * s, 0.025 * s, seg=7, at=(x, y, z + 0.15 * s))
            if tab: kit.box(tag + 'tabard', kit.team(), (0.1 * s, 0.012 * s, 0.17 * s), at=(x, y - 0.078 * s, z + 0.135 * s))
        kit.cone(tag + 'shoulders', cowl, 0.09 * s, 0.05 * s, 0.03 * s, seg=7, at=(x, y, top - 0.01 * s))
        if cloak_team: kit.box(tag + 'cloak', kit.team(), (0.15 * s, 0.015 * s, 0.24 * s), at=(x, y + 0.08 * s, z + 0.06 * s))
        for k, dx in enumerate((-0.1, 0.1)):
            kit.cone(f'{tag}arm{k}', body, 0.026 * s, 0.022 * s, 0.15 * s, seg=5, at=(x + dx * s, y, top - 0.15 * s))
        kit.blob(tag + 'head', kit.mat(skin), (0.055 * s, 0.055 * s, 0.062 * s), at=(x, y, top + 0.07 * s), subdiv=1, jitter=0.04, seed=3)
        if helm: kit.cone(tag + 'helm', kit.mat(helm), 0.062 * s, 0.03 * s, 0.07 * s, seg=7, at=(x, y, top + 0.08 * s))
        if hood: kit.cone(tag + 'hood', kit.mat(hood), 0.07 * s, 0.0, 0.13 * s, seg=7, at=(x, y, top + 0.05 * s))
        if LOOK.get('beard') and not beard: kit.blob(tag + 'beard', kit.mat(LOOK.get('hair', hair)), (0.045 * s, 0.03 * s, 0.045 * s), at=(x, y - 0.03 * s, top + 0.03 * s), subdiv=1, jitter=0.1, seed=12)
        _features(kit, tag, x, y, top + 0.07 * s, top, z, s, helm or hood)
        return top
    S = lambda dx, dy, dz: (x + dx * s, y + dy * s, z + dz * s)
    leather = kit.mat(LEATHER); sk = kit.mat(skin)
    if robe:
        kit.cone(tag + 'robe', body, 0.115 * s, 0.072 * s, 0.3 * s, seg=14, at=(x, y, z))
        kit.cone(tag + 'hem', kit.mat(trim), 0.118 * s, 0.114 * s, 0.02 * s, seg=14, at=(x, y, z + 0.005 * s))
        kit.box(tag + 'trim', kit.mat(trim), (0.02 * s, 0.01 * s, 0.26 * s), at=S(0, -0.095, 0.02)).rotation_euler = (-0.14, 0, 0)
        kit.cone(tag + 'sash', kit.team() if tunic is not None else kit.mat('#d8c890'), 0.084 * s, 0.083 * s, 0.022 * s, seg=14, at=S(0, 0, 0.19))
    else:
        for k, dx in enumerate((-0.042, 0.042)):
            _limb(kit, f'{tag}leg{k}', S(dx, 0, 0.05), S(dx * 0.9, 0, 0.17), 0.029 * s, 0.032 * s, kit.mat(legs))
            kit.cone(f'{tag}boot{k}', kit.mat(boots), 0.034 * s, 0.03 * s, 0.065 * s, seg=8, at=S(dx, 0, 0))
            kit.blob(f'{tag}toe{k}', kit.mat(boots), (0.028 * s, 0.04 * s, 0.018 * s), at=S(dx, -0.02, 0.012), subdiv=1, jitter=0.02)
        kit.cone(tag + 'skirt', body, 0.098 * s, 0.08 * s, 0.07 * s, seg=12, at=S(0, 0, 0.12))
        kit.cone(tag + 'body', body, 0.08 * s, 0.088 * s, 0.13 * s, seg=12, at=S(0, 0, 0.18))
        kit.cone(tag + 'belt', leather, 0.086 * s, 0.085 * s, 0.022 * s, seg=12, at=S(0, 0, 0.17))
        kit.box(tag + 'buckle', kit.mat('#d8b860', rough=0.4), (0.024 * s, 0.01 * s, 0.018 * s), at=S(0, -0.085, 0.172))
        if tab:   # the tabard in the realm's colour, front and back, with a trimmed hem
            for k, sy in enumerate((-1, 1)):
                kit.box(f'{tag}tabard{k}', kit.team(), (0.085 * s, 0.008 * s, 0.2 * s), at=S(0, sy * 0.09, 0.09))
                kit.box(f'{tag}tabhem{k}', kit.team('#b0b0b0'), (0.087 * s, 0.009 * s, 0.012 * s), at=S(0, sy * 0.0905, 0.085))
            # an emblem on the front of the tabard, a pouch and a knife on the belt, and a strap across the chest
            em = kit.cone(tag + 'emblem', kit.team('#f0f0f0'), 0.018 * s, 0.018 * s, 0.004 * s, seg=4, at=S(0, -0.096, 0.235))
            em.rotation_euler = (math.pi / 2, math.pi / 4, 0)
            kit.blob(tag + 'pouch', leather, (0.018 * s, 0.012 * s, 0.02 * s), at=S(0.06, -0.07, 0.16), subdiv=1, jitter=0.05)
            kit.box(tag + 'knife', kit.mat('#3e2a1c'), (0.008 * s, 0.01 * s, 0.045 * s), at=S(-0.065, -0.06, 0.125))
            f_ = kit.box(tag + 'strap', leather, (0.012 * s, 0.006 * s, 0.17 * s), at=S(0.0, -0.094, 0.175))
            f_.rotation_euler = (0, 0.6, 0)
    kit.cone(tag + 'shoulders', cowl, 0.094 * s, 0.05 * s, 0.035 * s, seg=12, at=(x, y, top - 0.012 * s))
    if pauldrons:
        for k, dx in enumerate((-0.085, 0.085)):
            kit.blob(f'{tag}paul{k}', kit.mat(pauldrons, rough=0.4), (0.038 * s, 0.04 * s, 0.025 * s), at=S(dx, 0, top / s - z / s - 0.0), subdiv=1, jitter=0.0)
    # arms: shoulder, elbow, hand
    rest = [S(0.11, 0.0, (top - z) / s - 0.2), S(-0.11, 0.0, (top - z) / s - 0.2)]
    hh = hands or rest
    for k, (side, hand) in enumerate(zip((1, -1), hh)):
        sh = (x + side * 0.088 * s, y, top - 0.02 * s)
        el = ((sh[0] + hand[0]) / 2 + side * 0.025 * s, (sh[1] + hand[1]) / 2 + 0.015 * s, (sh[2] + hand[2]) / 2 - 0.01 * s)
        _limb(kit, f'{tag}up{k}', sh, el, 0.026 * s, 0.022 * s, body)
        _limb(kit, f'{tag}fore{k}', el, hand, 0.021 * s, 0.018 * s, body)
        kit.cone(f'{tag}cuff{k}', leather, 0.024 * s, 0.022 * s, 0.018 * s, seg=7, at=hand).rotation_euler = (0, 0, 0)
        kit.blob(f'{tag}hand{k}', sk, (0.02 * s, 0.02 * s, 0.022 * s), at=hand, subdiv=1, jitter=0.03, seed=7 + k)
    kit.cone(tag + 'neck', sk, 0.026 * s, 0.024 * s, 0.03 * s, seg=8, at=(x, y, top + 0.01 * s))
    hz = top + 0.072 * s
    kit.blob(tag + 'head', sk, (0.052 * s, 0.054 * s, 0.06 * s), at=(x, y, hz), subdiv=2, jitter=0.02, seed=3)
    kit.blob(tag + 'nose', sk, (0.01 * s, 0.014 * s, 0.014 * s), at=(x, y - 0.052 * s, hz - 0.004 * s), subdiv=1, jitter=0)
    for k, dx in enumerate((-0.02, 0.02)):
        kit.blob(f'{tag}eye{k}', kit.mat('#2a2020'), (0.007 * s, 0.004 * s, 0.008 * s), at=(x + dx * s, y - 0.049 * s, hz + 0.01 * s), subdiv=1, jitter=0)
    if LOOK.get('beard') and not beard:
        beard = LOOK.get('hair', hair)
        kit.blob(tag + 'beardlong', kit.mat(beard), (0.036 * s, 0.024 * s, 0.05 * s), at=(x, y - 0.034 * s, hz - 0.07 * s), subdiv=1, jitter=0.1, seed=13)
    if LOOK.get('veil') and not helm and not hat:
        hood = hood or LOOK['veil']
    if beard:
        kit.blob(tag + 'beard', kit.mat(beard), (0.042 * s, 0.03 * s, 0.04 * s), at=(x, y - 0.03 * s, hz - 0.04 * s), subdiv=1, jitter=0.1, seed=12)
    if not helm and not hood and not hat:
        kit.blob(tag + 'hair', kit.mat(hair), (0.055 * s, 0.057 * s, 0.045 * s), at=(x, y + 0.006 * s, hz + 0.02 * s), subdiv=2, jitter=0.06, seed=5)
    if helm:
        h = kit.mat(helm, rough=0.35)
        kit.blob(tag + 'helm', h, (0.058 * s, 0.06 * s, 0.05 * s), at=(x, y + 0.002 * s, hz + 0.018 * s), subdiv=2, jitter=0.0)
        kit.cone(tag + 'helmrim', h, 0.062 * s, 0.06 * s, 0.012 * s, seg=14, at=(x, y, hz + 0.004 * s))
        kit.box(tag + 'nasal', h, (0.01 * s, 0.008 * s, 0.04 * s), at=(x, y - 0.058 * s, hz - 0.018 * s))
        kit.cone(tag + 'helmtop', h, 0.012 * s, 0.0, 0.03 * s, seg=6, at=(x, y, hz + 0.062 * s))
    if hood:
        hd = kit.mat(hood)
        kit.blob(tag + 'hoodback', hd, (0.064 * s, 0.056 * s, 0.068 * s), at=(x, y + 0.028 * s, hz + 0.01 * s), subdiv=2, jitter=0.02)
        kit.cone(tag + 'hoodtip', hd, 0.045 * s, 0.0, 0.08 * s, seg=10, at=(x, y + 0.03 * s, hz + 0.03 * s)).rotation_euler = (0.35, 0, 0)
        kit.cone(tag + 'mantle', hd, 0.1 * s, 0.045 * s, 0.045 * s, seg=12, at=(x, y + 0.004 * s, top - 0.012 * s))
        if cloak is None: cloak = hood
    if hat:
        ht = kit.mat(hat)
        kit.cone(tag + 'brim', ht, 0.095 * s, 0.09 * s, 0.01 * s, seg=16, at=(x, y, hz + 0.03 * s))
        c = kit.cone(tag + 'hat', ht, 0.055 * s, 0.0, 0.18 * s, seg=12, at=(x, y, hz + 0.035 * s)); c.rotation_euler = (0.15, -0.1, 0)
        kit.cone(tag + 'hatband', kit.mat('#d8c890'), 0.056 * s, 0.054 * s, 0.014 * s, seg=12, at=(x, y, hz + 0.038 * s))
    if cloak_team: cloak = True
    if cloak:
        cl = kit.team() if cloak_team else kit.mat(cloak)
        import bmesh
        bm = bmesh.new()
        w0, w1, zt, zb = 0.085 * s, 0.13 * s, top - 0.01 * s, z + 0.06 * s
        ring = lambda w, zz, yb: [bm.verts.new((x + w * math.cos(a), y + yb + 0.06 * s * math.sin(a) + 0.04 * s, zz)) for a in [math.pi * (i / 6) for i in range(7)]]
        upper, lower = ring(w0, zt, 0.0), ring(w1, zb, 0.035 * s)
        for i in range(6):
            bm.faces.new((upper[i], upper[i + 1], lower[i + 1], lower[i]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        back = [bm.verts.new((v.co.x, v.co.y + 0.004 * s, v.co.z)) for v in upper + lower]
        for i in range(6):
            bm.faces.new((back[7 + i], back[7 + i + 1], back[i + 1], back[i]))
        kit.obj(tag + 'cloak', bm, cl)
    _features(kit, tag, x, y, hz, top, z, s, helm or hood)
    return top

def shield(kit, at, r=0.07, round_=True, face=None):
    x, y, z = at
    if not HI:
        s = kit.cone('shield', kit.team('#e0e0e0') if face is None else kit.mat(face), r, r, 0.02, seg=10 if round_ else 4, at=(x, y, z))
        s.rotation_euler = (math.pi / 2, 0, 0)
        b = kit.cone('boss', kit.mat(STEEL), r * 0.3, r * 0.1, 0.02, seg=6, at=(x, y - 0.02, z)); b.rotation_euler = (math.pi / 2, 0, 0)
        return
    seg = 20 if round_ else 4
    fm = kit.team('#e0e0e0') if face is None else kit.mat(face)
    rim = kit.cone('shieldrim', kit.mat(DSTEEL if face is None else '#5e3f2a', rough=0.4), r * 1.06, r * 1.06, 0.018, seg=seg, at=(x, y + 0.004, z))
    s = kit.cone('shield', fm, r, r * 0.96, 0.024, seg=seg, at=(x, y, z))
    for o in (rim, s): o.rotation_euler = (math.pi / 2, 0, 0)
    if face is None:   # a device on the face: a pale band across
        d = kit.cone('device', kit.team('#ffffff'), r * 0.62, r * 0.6, 0.026, seg=seg, at=(x, y - 0.001, z)); d.rotation_euler = (math.pi / 2, 0, 0)
    else:
        for k in (-1, 1):   # planks
            kit.box(f'plank{k}', kit.mat('#6e4e34'), (0.004, 0.03, r * 1.7), at=(x + k * r * 0.35, y - 0.002, z - r * 0.85))
    b = kit.cone('boss', kit.mat(STEEL, rough=0.3), r * 0.3, r * 0.08, 0.03, seg=10, at=(x, y - 0.024, z)); b.rotation_euler = (math.pi / 2, 0, 0)
    for k in range(6 if round_ else 4):   # rivets round the rim
        a = k / (6 if round_ else 4) * math.tau
        kit.blob(f'rivet{k}', kit.mat(STEEL, rough=0.3), (0.006, 0.006, 0.006), at=(x + math.cos(a) * r * 0.84, y - 0.013, z + math.sin(a) * r * 0.84), subdiv=1, jitter=0)

def pole(kit, tag, a, b, r, material, r1=None):
    """A rod from a to b (spear shafts, bows, staffs)."""
    from mathutils import Vector
    a, b = Vector(a), Vector(b); d = b - a
    o = kit.cone(tag, material, r, r if r1 is None else r1, d.length, seg=8 if HI else 5, at=tuple(a))
    o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d.normalized())
    return o

def _mount(kit, x, y, z, kind):
    """What makes a race's mount more than a horse: antlers, curled horns, tusks, a long tail, wings."""
    hy, hz = (y - 0.27, z + 0.445) if HI else (y - 0.29, z + 0.41)
    seg = 8 if HI else 5
    bone = kit.mat('#e8dcc0', rough=0.6); dark = kit.mat('#2a2020', rough=0.5)
    coat = kit.mat(MOUNTS[kind][0])
    if kind == 'elk':
        for k, side in enumerate((-1, 1)):
            a = (x + side * 0.02, hy + 0.02, hz + 0.04); b = (x + side * 0.09, hy + 0.05, hz + 0.14)
            pole(kit, f'antler{k}', a, b, 0.008, bone, 0.005)
            for j in range(3 if HI else 2):
                f = 0.4 + j * 0.25; p = tuple(a[i] + (b[i] - a[i]) * f for i in range(3))
                pole(kit, f'tine{k}{j}', p, (p[0] + side * 0.03, p[1] - 0.03, p[2] + 0.05), 0.005, bone, 0.002)
    elif kind == 'ram':
        for k, side in enumerate((-1, 1)):
            n = 6 if HI else 4; prev = (x + side * 0.02, hy + 0.02, hz + 0.03)
            for j in range(1, n + 1):
                a = j / n * 4.4; r = 0.035
                p = (x + side * (0.04 + 0.01 * j / n), hy + 0.03 + r * math.sin(a) * 0.9, hz + 0.0 + r * math.cos(a))
                pole(kit, f'ramhorn{k}{j}', prev, p, 0.014 * (1 - j / n * 0.6), bone); prev = p
    elif kind == 'boar':
        for k, side in enumerate((-1, 1)):
            kit.cone(f'btusk{k}', bone, 0.008, 0.0, 0.05, seg=seg, at=(x + side * 0.025, hy - 0.06, hz - 0.03)).rotation_euler = (-0.5, side * 0.3, 0)
        for j in range(6 if HI else 3):
            kit.cone(f'bristle{j}', dark, 0.012, 0.0, 0.04, seg=4, at=(x, y - 0.1 + j * 0.05, z + 0.34))
    elif kind in ('panther', 'lizard', 'wolf'):
        tip = {'panther': (x + 0.04, y + 0.42, z + 0.3), 'lizard': (x + 0.05, y + 0.5, z + 0.04), 'wolf': (x, y + 0.32, z + 0.26)}[kind]
        mid = (x + 0.01, y + 0.32, z + (0.18 if kind != 'wolf' else 0.28))
        pole(kit, 'ltail0', (x, y + 0.18, z + 0.3), mid, 0.03 if kind == 'lizard' else 0.018, coat, 0.018 if kind == 'lizard' else 0.014)
        pole(kit, 'ltail1', mid, tip, 0.018 if kind == 'lizard' else 0.014, coat, 0.004)
        if kind == 'wolf':
            kit.blob('wtail', coat, (0.03, 0.08, 0.03), at=(x, y + 0.27, z + 0.27), subdiv=1, jitter=0.1, seed=4)
            for k, side in enumerate((-1, 1)):
                kit.cone(f'wear{k}', coat, 0.02, 0.0, 0.06, seg=4, at=(x + side * 0.025, hy + 0.02, hz + 0.03))
        if kind == 'lizard':
            for j in range(7 if HI else 4):
                kit.cone(f'lspine{j}', kit.mat(MOUNTS[kind][1]), 0.012, 0.0, 0.035, seg=4, at=(x, y - 0.16 + j * 0.06, z + 0.34))
    elif kind == 'drake':
        import bmesh
        wm = kit.mat(kit.shade(MOUNTS[kind][0], -0.3))
        for k, side in enumerate((-1, 1)):
            bm = bmesh.new()
            pts = [(x + side * 0.07, y - 0.06, z + 0.33), (x + side * 0.34, y + 0.0, z + 0.5), (x + side * 0.32, y + 0.14, z + 0.36), (x + side * 0.08, y + 0.1, z + 0.32)]
            bm.faces.new([bm.verts.new(p) for p in pts]); bm.faces.new([bm.verts.new((p[0], p[1], p[2] - 0.004)) for p in reversed(pts)])
            kit.obj(f'dwing{k}', bm, wm)
            pole(kit, f'dwbone{k}', pts[0], pts[1], 0.008, wm, 0.004)
            kit.cone(f'dhorn{k}', dark, 0.012, 0.0, 0.07, seg=seg, at=(x + side * 0.02, hy + 0.03, hz + 0.03)).rotation_euler = (0.9, side * 0.3, 0)
        for j in range(6 if HI else 3):
            kit.cone(f'dspine{j}', kit.mat(MOUNTS[kind][1]), 0.012, 0.0, 0.035, seg=4, at=(x, y + 0.2 + j * 0.001, z + 0.33 - j * 0.0))
        pole(kit, 'dtail', (x, y + 0.18, z + 0.3), (x + 0.05, y + 0.45, z + 0.1), 0.028, coat, 0.004)

def horse(kit, at=(0, 0, 0.03), coat='#8a5a3a', mane='#3a2a20'):
    x, y, z = at
    kind = LOOK.get('mount', 'horse')
    if kind != 'horse': coat, mane = MOUNTS[kind]
    if kind != 'horse': _mount(kit, x, y, z, kind)
    c = kit.mat(coat); m = kit.mat(mane)
    if not HI:
        for k, (dx, dy) in enumerate(((-0.06, -0.12), (0.06, -0.12), (-0.06, 0.12), (0.06, 0.12))):
            kit.cone(f'hleg{k}', c, 0.025, 0.02, 0.2, seg=5, at=(x + dx, y + dy, z))
        kit.blob('hbody', c, (0.085, 0.2, 0.09), at=(x, y, z + 0.26), subdiv=1, jitter=0.03, seed=5)
        pole(kit, 'hneck', (x, y - 0.14, z + 0.28), (x, y - 0.24, z + 0.42), 0.045, c)
        kit.blob('hhead', c, (0.045, 0.1, 0.05), at=(x, y - 0.29, z + 0.41), subdiv=1, jitter=0.03, seed=6)
        pole(kit, 'hmane', (x, y - 0.13, z + 0.33), (x, y - 0.23, z + 0.47), 0.02, m)
        pole(kit, 'htail', (x, y + 0.19, z + 0.3), (x, y + 0.26, z + 0.14), 0.02, m)
        kit.box('saddle', kit.team('#d0d0d0'), (0.18, 0.14, 0.03), at=(x, y + 0.01, z + 0.33))
        return z + 0.35
    hoof = kit.mat('#2e2620'); dark = kit.mat(kit.shade(coat, -0.25)); tack = kit.mat('#3e2a1c')
    for k, (dx, dy) in enumerate(((-0.055, -0.13), (0.055, -0.11), (-0.055, 0.12), (0.055, 0.14))):
        knee = (x + dx, y + dy + (0.0 if dy < 0 else 0.02), z + 0.12)
        pole(kit, f'hthigh{k}', (x + dx * 0.9, y + dy * 0.9, z + 0.27), knee, 0.034, c, 0.022)
        pole(kit, f'hshin{k}', knee, (x + dx, y + dy, z + 0.025), 0.018, dark, 0.016)
        kit.cone(f'hhoof{k}', hoof, 0.02, 0.018, 0.025, seg=8, at=(x + dx, y + dy, z))
    kit.blob('hbody', c, (0.085, 0.19, 0.088), at=(x, y, z + 0.27), subdiv=2, jitter=0.01, seed=5)
    kit.blob('hchest', c, (0.078, 0.07, 0.085), at=(x, y - 0.14, z + 0.29), subdiv=2, jitter=0.01, seed=8)
    kit.blob('hrump', c, (0.082, 0.08, 0.08), at=(x, y + 0.13, z + 0.29), subdiv=2, jitter=0.01, seed=9)
    pole(kit, 'hneck', (x, y - 0.15, z + 0.3), (x, y - 0.24, z + 0.43), 0.05, c, 0.035)
    kit.blob('hhead', c, (0.04, 0.07, 0.045), at=(x, y - 0.27, z + 0.445), subdiv=2, jitter=0.01, seed=6)
    kit.blob('hmuzzle', dark, (0.032, 0.045, 0.035), at=(x, y - 0.325, z + 0.42), subdiv=2, jitter=0.01, seed=7)
    for k, dx in enumerate((-0.022, 0.022)):
        kit.cone(f'hear{k}', c, 0.012, 0.0, 0.04, seg=5, at=(x + dx, y - 0.245, z + 0.475))
        kit.blob(f'heye{k}', kit.mat('#1a1410'), (0.005, 0.008, 0.007), at=(x + dx * 1.7, y - 0.29, z + 0.46), subdiv=1, jitter=0)
    for k in range(6):   # the mane in locks down the neck
        f = k / 5
        kit.blob(f'hmane{k}', m, (0.016, 0.03, 0.03), at=(x, y - 0.24 + f * 0.1, z + 0.48 - f * 0.15), subdiv=1, jitter=0.1, seed=20 + k)
    pole(kit, 'htail0', (x, y + 0.19, z + 0.32), (x, y + 0.25, z + 0.24), 0.025, m, 0.02)
    pole(kit, 'htail1', (x, y + 0.25, z + 0.24), (x, y + 0.26, z + 0.12), 0.02, m, 0.008)
    # tack: bridle, reins, a saddle cloth in the realm's colour, the saddle and stirrups
    kit.cone('hbridle', tack, 0.036, 0.036, 0.01, seg=10, at=(x, y - 0.31, z + 0.42)).rotation_euler = (math.pi / 2 - 0.3, 0, 0)
    pole(kit, 'hrein', (x, y - 0.3, z + 0.43), (x, y - 0.06, z + 0.4), 0.004, tack)
    kit.box('hcloth', kit.team('#d0d0d0'), (0.19, 0.17, 0.012), at=(x, y + 0.01, z + 0.345))
    kit.box('hclothtrim', kit.mat('#d8b860'), (0.195, 0.175, 0.006), at=(x, y + 0.01, z + 0.34))
    kit.box('saddle', tack, (0.12, 0.11, 0.02), at=(x, y + 0.01, z + 0.357))
    kit.box('cantle', tack, (0.1, 0.02, 0.03), at=(x, y + 0.06, z + 0.36))
    for k, dx in enumerate((-0.1, 0.1)):
        pole(kit, f'hstrap{k}', (x + dx * 0.9, y, z + 0.35), (x + dx, y, z + 0.22), 0.003, tack)
        kit.box(f'hstirrup{k}', kit.mat(DSTEEL), (0.012, 0.03, 0.012), at=(x + dx, y, z + 0.21))
    return z + 0.36
