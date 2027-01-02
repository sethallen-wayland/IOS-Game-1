# Hulls, masts and sails for the ships. A ship lies side-on to the map's camera (bow to the east, +x) with its keel a
# little below 0, in the water.
import bmesh, math
from . import _figure as f

def hull(kit, tag, L, W, H, wood='#8a5a36', rise=0.06, stern=0.03, ram=None):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        x, y, z = v.co; top = z > 0
        v.co.x = x * 2 * L; v.co.y = y * 2 * W * (1.0 if top else 0.45); v.co.z = H if top else -0.05
        if x > 0: v.co.y = 0; v.co.z += rise if top else rise * 0.6; v.co.x = L * (1.12 if top else 0.9)
        else: v.co.y *= 0.8; v.co.z += stern if top else 0.0
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    kit.obj(tag + 'hull', bm, kit.mat(wood))
    if ram:
        r = kit.cone(tag + 'ram', kit.mat(ram, rough=0.35), 0.035, 0.0, 0.12, seg=6 if f.HI else 4, at=(L * 0.9, 0, -0.01)); r.rotation_euler = (0, math.pi / 2, 0)

def mast(kit, tag, x, H, h, sail_w, sail_h, yaw=0.75, sail=None, stripes=0):
    dark = kit.mat('#5e3f2a')
    f.pole(kit, tag + 'mast', (x, 0, H), (x, 0, H + h), 0.012, dark)
    ca, sa = math.cos(yaw) * sail_w / 2, math.sin(yaw) * sail_w / 2
    f.pole(kit, tag + 'yard', (x + sa, -ca, H + h - 0.03), (x - sa, ca, H + h - 0.03), 0.008, dark)
    m = kit.team() if sail is None else kit.mat(sail)
    kit.box(tag + 'sail', m, (0.01, sail_w, sail_h), at=(x + 0.01, 0, H + h - 0.03 - sail_h)).rotation_euler = (0, 0, -yaw)
    if stripes and f.HI:
        for k in range(stripes):
            kit.box(f'{tag}stripe{k}', kit.mat('#f0ece0'), (0.012, sail_w / (stripes * 2 + 1), sail_h), at=(x + 0.012 + 0, 0, H + h - 0.03 - sail_h)).rotation_euler = (0, 0, -yaw)
    return H + h

def shields(kit, tag, L, W, H, n=6):
    for k in range(n):
        for side in (-1, 1):
            x = -L * 0.75 + k * (L * 1.5 / max(1, n - 1))
            s = kit.cone(f'{tag}sh{k}{side}', kit.team('#e0e0e0') if (k + (side > 0)) % 2 else kit.mat('#d8c890'), 0.026, 0.026, 0.008, seg=12 if f.HI else 6,
                         at=(x, side * (W * 0.92 * (min(1.0, (L - x) / (L * 0.9)) if x > 0 else 1.0) + 0.002), H + 0.005))
            s.rotation_euler = (side * -math.pi / 2, 0, 0)

def oars(kit, tag, L, W, H, n, banks=1):
    dark = kit.mat('#5e3f2a')
    for b in range(banks):
        for k in range(n):
            for side in (-1, 1):
                x = -L * 0.65 + k * (L * 1.3 / max(1, n - 1))
                z = H * (0.8 - b * 0.25)
                f.pole(kit, f'{tag}oar{b}{k}{side}', (x, side * W * 0.95, z), (x - 0.03, side * (W + 0.15 + b * 0.03), -0.03), 0.005, dark)

def ports(kit, tag, L, W, H, n, rows=1):
    for r in range(rows):
        for k in range(n):
            for side in (-1, 1):
                x = -L * 0.6 + k * (L * 1.2 / max(1, n - 1))
                kit.box(f'{tag}port{r}{k}{side}', kit.mat('#1a1410'), (0.025, 0.006, 0.02), at=(x, side * W * (0.97 - r * 0.12), H * (0.62 - r * 0.28)))
                if f.HI: f.pole(kit, f'{tag}gun{r}{k}{side}', (x, side * W * (0.97 - r * 0.12), H * (0.62 - r * 0.28)), (x, side * (W * (0.97 - r * 0.12) + 0.03), H * (0.62 - r * 0.28)), 0.007, kit.mat('#3a3a40'))
