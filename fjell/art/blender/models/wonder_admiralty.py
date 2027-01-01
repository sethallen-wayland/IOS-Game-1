# Grand Admiralty: an admiral's hall, a dry dock holding a warship on its frames, and a signal tower.
import math, random
from . import _works as w
from . import _wonder as o
from . import _quarter as q
def draw(kit):
    o.court(kit)
    q.hall(kit, 'hall', (-0.15, 0.42), 0.0, 0.6, 0.26, 0.26, wall='#d8ccb0', columns=6)
    kit.cone('tower', kit.mat(o.MARBLED), 0.08, 0.07, 0.8, seg=o.seg(8), at=(0.5, 0.4, 0))
    kit.cone('tcap', kit.team(), 0.1, 0.0, 0.14, seg=o.seg(8), at=(0.5, 0.4, 0.8))
    kit.box('dock', kit.mat('#5a7a8a', rough=0.2), (0.9, 0.3, 0.01), at=(0, -0.3, 0))
    q.box(kit, 'dockL', kit.mat(o.MARBLED), (0.9, 0.05, 0.08), at=(0, -0.13, 0))
    q.box(kit, 'dockR', kit.mat(o.MARBLED), (0.9, 0.05, 0.08), at=(0, -0.47, 0))
    import bmesh
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        x, y, zz = v.co.x, v.co.y, v.co.z
        v.co.x = x * 0.7; v.co.y = y * 0.16 * (1.0 if zz > 0 else 0.4); v.co.z = 0.1 + zz * 0.1
        if x > 0: v.co.y = 0; v.co.x = 0.42
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    hull = kit.obj('ship', bm, kit.mat('#8a5a36')); hull.location = (0, -0.3, 0.02)
    kit.rod('mast', kit.mat(w.DWOOD), (0, -0.3, 0.2), (0, -0.3, 0.6), 0.012, seg=6)
    kit.box('sail', kit.team(), (0.01, 0.26, 0.2), at=(0.01, -0.3, 0.3))
    if w.HI:
        for k in range(8):
            kit.rod(f'frame{k}', kit.mat(w.WOOD), (-0.32 + k * 0.09, -0.3, 0.01), (-0.32 + k * 0.09, -0.38, 0.12), 0.007, seg=4)
        for k in range(5):
            kit.rod(f'gun{k}', kit.mat('#3a3e48'), (-0.25 + k * 0.1, -0.24, 0.16), (-0.25 + k * 0.1, -0.2, 0.16), 0.01, seg=8)
        kit.rod('stay1', kit.mat(w.CREAM), (0, -0.3, 0.6), (0.42, -0.3, 0.2), 0.003, seg=3)
        kit.rod('stay2', kit.mat(w.CREAM), (0, -0.3, 0.6), (-0.35, -0.3, 0.2), 0.003, seg=3)
        for k in range(6):
            a = k / 6 * math.tau
            kit.box(f'tc{k}', kit.mat(o.MARBLED), (0.03, 0.03, 0.03), at=(0.5 + math.cos(a) * 0.08, 0.4 + math.sin(a) * 0.08, 0.75))
        kit.banner('sig1', (0.5, 0.4, 0.94), pole_h=0.15, size=0.07)
        for k in range(4): kit.box(f'tw{k}', kit.mat(q.GLASS), (0.02, 0.01, 0.05), at=(0.5, 0.325, 0.2 + k * 0.15))
make, far = w.detailed(draw, clutter=True)
