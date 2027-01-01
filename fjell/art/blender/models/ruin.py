# A ruin: a ring of broken columns, one arch still half standing, a fallen drum, and a glint of treasure on an old altar.
import math
from . import _works as w
def draw(kit):
    st, moss = '#c2bdb0', '#a8b496'
    kit.cone('floor', kit.mat('#b9b29f'), 0.7, 0.7, 0.012, seg=7, rot=0.4)
    hs = (0.52, 0.3, 0.44, 0.16, 0.36)
    for q in range(5):
        a = math.pi * 0.9 + math.pi * 1.2 * q / 4
        x, y = math.cos(a) * 0.6, -math.sin(a) * 0.56
        kit.box(f'base{q}', kit.mat(w.DSTONE), (0.15, 0.15, 0.04), at=(x, y, 0))
        kit.cone(f'col{q}', kit.mat(st if q % 2 == 0 else moss), 0.055, 0.05, hs[q], seg=6, at=(x, y, 0.04))
    a0, a2 = math.pi * 0.9, math.pi * 0.9 + math.pi * 0.6
    p0 = (math.cos(a0) * 0.6, -math.sin(a0) * 0.56, 0.56); p2 = (math.cos(a2) * 0.6, -math.sin(a2) * 0.56, 0.48)
    kit.rod('arch', kit.mat(st), p0, tuple(p0[i] + (p2[i] - p0[i]) * 0.62 for i in range(3)), 0.05, seg=5)
    d = kit.cone('drum', kit.mat(st), 0.05, 0.05, 0.22, seg=6, at=(0.42, -0.45, 0.05)); d.rotation_euler = (1.5708, 0, 0.7)
    kit.box('blockA', kit.mat(moss), (0.16, 0.12, 0.09), at=(-0.4, -0.5, 0))
    kit.box('blockB', kit.mat(st), (0.12, 0.1, 0.07), at=(0.1, -0.62, 0))
    kit.cone('altar', kit.mat(w.DSTONE), 0.1, 0.08, 0.1, seg=6, at=(0, 0.52, 0))
    kit.blob('gold', kit.mat('#ffe08a', rough=0.3, glow=0.3), (0.035, 0.035, 0.05), at=(0, 0.52, 0.15), jitter=0)
make, far = w.detailed(draw, clutter=True)
