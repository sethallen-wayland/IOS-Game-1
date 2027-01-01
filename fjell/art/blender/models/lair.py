# A raiders' lair: a ring of sharpened stakes, a hide tent, a skull on a pole with a red rag, a fire and a war banner.
import math
from . import _works as w
def draw(kit):
    red = '#a8352a'
    kit.cone('ground', kit.mat('#6f5a44'), 0.72, 0.72, 0.012, seg=7, rot=0.2)
    for q in range(14):
        if 3 <= q <= 4: continue
        a = math.tau * q / 14; x, y = math.cos(a) * 0.8, -math.sin(a) * 0.74
        s = kit.cone(f'stake{q}', kit.mat(w.DWOOD), 0.045, 0.0, 0.36 + 0.06 * (q % 3), seg=4, at=(x, y, 0))
        s.rotation_euler = (math.radians(18) * math.sin(a), math.radians(18) * math.cos(a), 0)
    kit.cone('tent', kit.mat('#5a3a28'), 0.36, 0.03, 0.5, seg=7, at=(-0.1, 0.5, 0), rot=0.3)
    kit.cone('door', kit.mat(w.DARK), 0.1, 0.0, 0.26, seg=3, at=(-0.1, 0.2, 0))
    for k in (-1, 1): kit.rod(f'tp{k}', kit.mat(w.DWOOD), (-0.1 + k * 0.05, 0.5, 0.46), (-0.1 + k * 0.16, 0.5, 0.66), 0.012, seg=3)
    kit.rod('pole', kit.mat(w.DWOOD), (0.5, 0.42, 0), (0.5, 0.42, 0.6), 0.02, seg=4)
    kit.blob('skull', kit.mat('#ece4cf'), (0.06, 0.06, 0.065), at=(0.5, 0.42, 0.64), jitter=0)
    import bmesh
    bm = bmesh.new(); vs = [bm.verts.new(p) for p in ((0.5, 0.42, 0.56), (0.5, 0.42, 0.36), (0.74, 0.4, 0.44))]
    bm.faces.new(vs); bm.faces.new(list(reversed([bm.verts.new(v.co.copy()) for v in vs])))
    kit.obj('rag', bm, kit.mat(red))
    for q in range(6):
        a = q / 6 * math.tau
        kit.blob(f'st{q}', kit.mat(w.DROCK), (0.03, 0.03, 0.02), at=(0.36 + math.cos(a) * 0.09, -0.46 + math.sin(a) * 0.09, 0.01), jitter=0.2, seed=q)
    kit.cone('fire', kit.mat('#ff9a3c', glow=0.8), 0.045, 0.0, 0.11, seg=5, at=(0.36, -0.46, 0.01))
    kit.rod('bp', kit.mat(w.DWOOD), (-0.55, -0.42, 0), (-0.55, -0.42, 0.5), 0.016, seg=4)
    bm = bmesh.new(); vs = [bm.verts.new(p) for p in ((-0.55, -0.42, 0.5), (-0.55, -0.42, 0.3), (-0.32, -0.44, 0.38))]
    bm.faces.new(vs); bm.faces.new(list(reversed([bm.verts.new(v.co.copy()) for v in vs])))
    kit.obj('banner', bm, kit.mat(red))
make, far = w.detailed(draw, clutter=True)
