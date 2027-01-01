# Archer: a hooded cloak, a bow drawn at the side and a quiver on the back.
from . import _figure as f
import math
def make(kit):
    f.base(kit)
    top = f.person(kit, hood='#4f6b3a')
    wood = kit.mat('#8a6240')
    # the bow: a bent stave of short rods, and its string
    pts = [(-0.14, -0.02 + 0.03 * math.sin(a), top - 0.18 + 0.36 * (k / 6)) for k, a in enumerate([0, 0.9, 1.4, 1.6, 1.4, 0.9, 0])]
    for k in range(6): f.pole(kit, f'bow{k}', pts[k], pts[k + 1], 0.009, wood)
    f.pole(kit, 'string', pts[0], pts[-1], 0.003, kit.mat('#e8e0d0'))
    kit.cone('quiver', kit.mat(f.LEATHER), 0.03, 0.03, 0.16, seg=6, at=(0.04, 0.08, top - 0.12)).rotation_euler = (0.3, 0.2, 0)
