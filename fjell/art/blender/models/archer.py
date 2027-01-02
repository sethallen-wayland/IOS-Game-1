# Archer: a hooded cloak, a bow drawn at the side and a quiver on the back; close up, fletched arrows in the quiver, a
# bracer and a smoothly curved bow.
from . import _figure as f
import math
def draw(kit):
    f.base(kit)
    T = 0.34
    top = f.person(kit, armour='#4f8f4a', legs='#5b4a3a', hood='#4f6b3a', hands=[(0.08, -0.04, T - 0.16), (-0.13, -0.03, T - 0.01)])
    wood = kit.mat('#8a6240')
    n = 10 if f.HI else 6
    pts = [(-0.14, -0.02 + 0.03 * math.sin(k / n * math.pi) * 1.6, top - 0.18 + 0.36 * (k / n)) for k in range(n + 1)]
    for k in range(n): f.pole(kit, f'bow{k}', pts[k], pts[k + 1], 0.009 if not f.HI else 0.008 + 0.003 * math.sin(k / n * math.pi), wood)
    f.pole(kit, 'string', pts[0], pts[-1], 0.003, kit.mat('#e8e0d0'))
    q = kit.cone('quiver', kit.mat(f.LEATHER), 0.03, 0.03, 0.16, seg=6 if not f.HI else 10, at=(0.04, 0.08, top - 0.12)); q.rotation_euler = (0.3, 0.2, 0)
    if f.HI:
        kit.cone('quiverrim', kit.mat('#8a5a30'), 0.033, 0.033, 0.015, seg=10, at=(0.071, 0.128, top + 0.02)).rotation_euler = (0.3, 0.2, 0)
        for k in range(5):
            dx, dy = (k - 2) * 0.01, (k % 2) * 0.01
            a = (0.068 + dx, 0.125 + dy, top + 0.0); b = (0.08 + dx, 0.15 + dy, top + 0.08)
            f.pole(kit, f'arrow{k}', a, b, 0.0035, kit.mat(f.WOOD))
            kit.spiky(f'fletch{k}', kit.mat(['#e8e0d0', '#c04030'][k % 2]), 0.012, 0.0, 0.025, seg=3, at=(b[0], b[1], b[2] - 0.02), inner=0.2)
        kit.cone('bracer', kit.mat(f.LEATHER), 0.024, 0.024, 0.04, seg=8, at=(-0.13, -0.03, T - 0.06))
        f.pole(kit, 'arrownock', (0.08, -0.04, T - 0.16), (-0.14, -0.03, T - 0.15), 0.0035, kit.mat(f.WOOD))
make, far = f.detailed(draw)
RACED = True
