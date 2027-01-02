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
    if w.HI:   # close up: hide patches and stitching on the tent, bones strewn about, a spit over the fire, a weapon rack and logs to sit on
        for k in range(5):
            a = 0.3 + k * 1.25
            kit.box(f'patch{k}', kit.mat(['#6e4a32', '#4a2e1e'][k % 2]), (0.08, 0.006, 0.07), at=(-0.1 + math.cos(a) * 0.24, 0.5 + math.sin(a) * 0.24, 0.16 + (k % 2) * 0.08)).rotation_euler = (0, 0, a + 1.5708)
        for k in range(8):
            a = k * 0.8 + 0.2; rr = 0.3 + (k % 3) * 0.12
            kit.rod(f'bone{k}', kit.mat('#ece4cf'), (math.cos(a) * rr, math.sin(a) * rr - 0.1, 0.008), (math.cos(a) * rr + 0.06 * math.cos(k), math.sin(a) * rr - 0.1 + 0.06 * math.sin(k), 0.008), 0.007, seg=4)
        for k in (-1, 1): kit.rod(f'spitp{k}', kit.mat(w.DWOOD), (0.36 + k * 0.1, -0.46, 0), (0.36 + k * 0.1, -0.46, 0.16), 0.008, seg=4)
        kit.rod('spit', kit.mat(w.DWOOD), (0.24, -0.46, 0.16), (0.48, -0.46, 0.16), 0.006, seg=4)
        kit.blob('meat', kit.mat('#8a3a20'), (0.05, 0.025, 0.025), at=(0.36, -0.46, 0.15), jitter=0.15)
        for k in range(3): kit.blob(f'flame{k}', kit.mat('#ffd060', glow=0.9), (0.015, 0.015, 0.03), at=(0.36 + (k - 1) * 0.025, -0.46, 0.05), subdiv=1, jitter=0)
        kit.rod('rackbar', kit.mat(w.DWOOD), (0.18, 0.2, 0.2), (0.42, 0.14, 0.2), 0.01, seg=4)
        for k in range(3):
            x = 0.2 + k * 0.1; y = 0.195 - k * 0.025
            kit.rod(f'spear{k}', kit.mat(w.WOOD), (x, y - 0.03, 0), (x, y + 0.01, 0.34), 0.006, seg=4)
            kit.cone(f'spearhead{k}', kit.mat('#737b88', rough=0.35), 0.012, 0.0, 0.05, seg=4, at=(x, y + 0.01, 0.34))
        for k, (x, y, r) in enumerate(((0.16, -0.36, 0.3), (0.52, -0.3, -0.5))): kit.rod(f'seat{k}', kit.mat(w.DWOOD), (x - 0.08, y - 0.08 * r, 0.025), (x + 0.08, y + 0.08 * r, 0.025), 0.025, seg=6)
make, far = w.detailed(draw, clutter=True)
