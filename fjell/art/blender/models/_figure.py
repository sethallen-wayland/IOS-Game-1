# The people and beasts of the units. A unit is one figure, larger than life so it reads on the map, standing on a disc in
# the realm's colour; its tunic or tabard is in that colour too. Blender axes: z up, -y toward the viewer (the map's south).
# About 0.6 tall.
import math

SKIN = '#e0ac84'; LEATHER = '#6e4527'; STEEL = '#b4bcc8'; DSTEEL = '#737b88'; WOOD = '#7a5236'; CLOTH = '#d9cfb8'

def base(kit, r=0.2):
    kit.cone('base', kit.team('#c8c8c8'), r, r * 0.94, 0.03, seg=12)
    kit.cone('baserim', kit.mat('#3a3630'), r * 1.05, r * 1.02, 0.012, seg=12)

def person(kit, tag='p', at=(0, 0, 0.03), tunic=None, legs=LEATHER, skin=SKIN, helm=None, hood=None, robe=False, scale=1.0):
    """A standing figure: legs, a body in `tunic` (the realm's colour unless given), arms, a head, and a helmet or hood."""
    x, y, z = at; s = scale
    body = kit.team() if tunic is None else kit.mat(tunic)
    parts = []
    if robe:
        parts.append(kit.cone(tag + 'robe', body, 0.11 * s, 0.07 * s, 0.3 * s, seg=8, at=(x, y, z)))
    else:
        for k, dx in enumerate((-0.04, 0.04)):
            parts.append(kit.cone(f'{tag}leg{k}', kit.mat(legs), 0.03 * s, 0.028 * s, 0.16 * s, seg=5, at=(x + dx * s, y, z)))
        parts.append(kit.cone(tag + 'body', body, 0.085 * s, 0.075 * s, 0.17 * s, seg=7, at=(x, y, z + 0.14 * s)))
        parts.append(kit.cone(tag + 'belt', kit.mat(LEATHER), 0.088 * s, 0.087 * s, 0.025 * s, seg=7, at=(x, y, z + 0.15 * s)))
    top = z + (0.3 if robe else 0.31) * s
    parts.append(kit.cone(tag + 'shoulders', body, 0.09 * s, 0.05 * s, 0.03 * s, seg=7, at=(x, y, top - 0.01 * s)))
    for k, dx in enumerate((-0.1, 0.1)):
        a = kit.cone(f'{tag}arm{k}', body, 0.026 * s, 0.022 * s, 0.15 * s, seg=5, at=(x + dx * s, y, top - 0.15 * s))
    parts.append(kit.blob(tag + 'head', kit.mat(skin), (0.055 * s, 0.055 * s, 0.062 * s), at=(x, y, top + 0.07 * s), subdiv=1, jitter=0.04, seed=3))
    if helm:
        parts.append(kit.cone(tag + 'helm', kit.mat(helm), 0.062 * s, 0.03 * s, 0.07 * s, seg=7, at=(x, y, top + 0.08 * s)))
    if hood:
        parts.append(kit.cone(tag + 'hood', kit.mat(hood), 0.07 * s, 0.0, 0.13 * s, seg=7, at=(x, y, top + 0.05 * s)))
    return top

def shield(kit, at, r=0.07, round_=True, face=None):
    x, y, z = at
    s = kit.cone('shield', kit.team('#e0e0e0') if face is None else kit.mat(face), r, r, 0.02, seg=10 if round_ else 4, at=(x, y, z))
    s.rotation_euler = (math.pi / 2, 0, 0)
    b = kit.cone('boss', kit.mat(STEEL), r * 0.3, r * 0.1, 0.02, seg=6, at=(x, y - 0.02, z)); b.rotation_euler = (math.pi / 2, 0, 0)

def pole(kit, tag, a, b, r, material):
    """A rod from a to b (spear shafts, bows, staffs)."""
    from mathutils import Vector
    a, b = Vector(a), Vector(b); d = b - a
    o = kit.cone(tag, material, r, r, d.length, seg=5, at=tuple(a))
    o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d.normalized())
    return o

def horse(kit, at=(0, 0, 0.03), coat='#8a5a3a', mane='#3a2a20'):
    x, y, z = at
    c = kit.mat(coat); m = kit.mat(mane)
    for k, (dx, dy) in enumerate(((-0.06, -0.12), (0.06, -0.12), (-0.06, 0.12), (0.06, 0.12))):
        kit.cone(f'hleg{k}', c, 0.025, 0.02, 0.2, seg=5, at=(x + dx, y + dy, z))
    kit.blob('hbody', c, (0.085, 0.2, 0.09), at=(x, y, z + 0.26), subdiv=1, jitter=0.03, seed=5)
    n = pole(kit, 'hneck', (x, y - 0.14, z + 0.28), (x, y - 0.24, z + 0.42), 0.045, c)
    kit.blob('hhead', c, (0.045, 0.1, 0.05), at=(x, y - 0.29, z + 0.41), subdiv=1, jitter=0.03, seed=6)
    pole(kit, 'hmane', (x, y - 0.13, z + 0.33), (x, y - 0.23, z + 0.47), 0.02, m)
    pole(kit, 'htail', (x, y + 0.19, z + 0.3), (x, y + 0.26, z + 0.14), 0.02, m)
    kit.box('saddle', kit.team('#d0d0d0'), (0.18, 0.14, 0.03), at=(x, y + 0.01, z + 0.33))
    return z + 0.35
