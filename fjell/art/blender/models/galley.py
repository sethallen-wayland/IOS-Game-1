# Galley: a long oared hull, pointed at the bow, with a mast and a square sail in the realm's colour. It lies side-on to the
# map's camera (bow to the east). The keel sits a little below 0, in the water.
import bmesh, math
from . import _figure as f
def draw(kit):
    wood = kit.mat('#8a5a36'); dark = kit.mat('#5e3f2a'); trim = kit.mat('#c9a66b')
    L, W, H = 0.42, 0.12, 0.12
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        x, y, z = v.co
        top = z > 0
        v.co.x = x * 2 * L
        v.co.y = y * 2 * W * (1.0 if top else 0.45)
        v.co.z = H if top else -0.05
        if x > 0:   # the bow comes to a point, and rises
            v.co.y = 0; v.co.z += 0.06 if top else 0.04; v.co.x = L * (1.12 if top else 0.9)
        else:       # the stern is narrower, and rises a little
            v.co.y *= 0.7; v.co.z += 0.03 if top else 0.0
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    kit.obj('hull', bm, wood)
    kit.box('rail', trim, (2 * L * 0.9, 2 * W * 0.9, 0.012), at=(-0.03, 0, H))
    f.pole(kit, 'mast', (0, 0, H), (0, 0, H + 0.44), 0.013, dark)
    # the yard and sail swung round to catch a wind from the quarter, so the sail shows its face to the camera
    import math
    sw = 0.75; ca, sa = math.cos(sw) * 0.17, math.sin(sw) * 0.17
    f.pole(kit, 'yard', (sa, -ca, H + 0.4), (-sa, ca, H + 0.4), 0.009, dark)
    kit.box('sail', kit.team(), (0.012, 0.32, 0.26), at=(0.012, 0, H + 0.13)).rotation_euler = (0, 0, -sw)
    for k in range(5):
        for side in (-1, 1):
            x = -0.26 + k * 0.12
            f.pole(kit, f'oar{k}{side}', (x, side * W * 0.95, H * 0.8), (x - 0.03, side * (W + 0.15), -0.03), 0.006, dark)
            if f.HI:
                kit.box(f'blade{k}{side}', dark, (0.03, 0.004, 0.012), at=(x - 0.03, side * (W + 0.15), -0.04)).rotation_euler = (side * 0.5, 0, 0)
    if f.HI:
        # shields along the rail in the realm's colour, planking, a steering oar, rigging, a prow beast and a deck crew
        for k in range(6):
            for side in (-1, 1):
                x = -0.3 + k * 0.11
                w = min(1.0, (L * 1.0 - x) / (L * 0.9)) if x > 0 else 1.0
                s = kit.cone(f'sh{k}{side}', kit.team('#e0e0e0') if (k + (side > 0)) % 2 else kit.mat('#d8c890'), 0.028, 0.028, 0.008, seg=12,
                             at=(x, side * (W * 0.92 * w + 0.002), H + 0.005))
                s.rotation_euler = (side * -math.pi / 2, 0, 0)
        for k in range(3):
            kit.box(f'plank{k}', kit.mat('#6e4a2c'), (2 * L * 0.85, 2 * W * (0.6 + 0.12 * k) + 0.004, 0.006), at=(-0.04, 0, H - 0.035 - k * 0.04))
        f.pole(kit, 'rudder', (-L * 0.85, W * 0.5, H + 0.05), (-L * 1.0, W * 0.75, -0.04), 0.008, dark)
        kit.box('rudderblade', dark, (0.05, 0.006, 0.04), at=(-L * 1.0, W * 0.75, -0.06))
        f.pole(kit, 'stay0', (0, 0, H + 0.44), (L * 1.05, 0, H + 0.05), 0.003, kit.mat('#c8b080'))
        f.pole(kit, 'stay1', (0, 0, H + 0.44), (-L * 0.85, 0, H + 0.03), 0.003, kit.mat('#c8b080'))
        kit.blob('prow', trim, (0.025, 0.02, 0.035), at=(L * 1.13, 0, H + 0.1), subdiv=1, jitter=0.1)
        f.pole(kit, 'prowneck', (L * 1.1, 0, H + 0.05), (L * 1.13, 0, H + 0.09), 0.012, trim)
        kit.cone('masttop', dark, 0.02, 0.0, 0.03, seg=6, at=(0, 0, H + 0.44))
        for k, x in enumerate((-0.2, 0.18)):
            f.person(kit, tag=f'crew{k}', at=(x, 0, H - 0.02), scale=0.45, helm=f.STEEL, armour=f.LEATHER)
make, far = f.detailed(draw)
RACED = True
