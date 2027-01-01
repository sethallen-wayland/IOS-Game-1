# Galley: a long oared hull, pointed at the bow, with a mast and a square sail in the realm's colour. It lies side-on to the
# map's camera (bow to the east). The keel sits a little below 0, in the water.
import bmesh, math
from . import _figure as f
def make(kit):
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
