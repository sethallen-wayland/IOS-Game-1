# Fish: three fish arcing out of the water, each over a ring of foam.
from . import _works as w
import math
def draw(kit):
    for q in range(3):
        a = q * 2.2 + 0.4; x, y = math.cos(a) * 0.14, -math.sin(a) * 0.12
        d = (math.cos(a + 1.2), math.sin(a + 1.2))
        body = kit.blob(f'fish{q}', kit.mat('#8fb0c8', rough=0.35), (0.09, 0.03, 0.035), at=(x, y, 0.08), jitter=0)
        body.rotation_euler = (0, math.radians(-25), math.atan2(d[1], d[0]))
        kit.blob(f'belly{q}', kit.mat('#e6eef4'), (0.06, 0.022, 0.02), at=(x, y, 0.065), jitter=0).rotation_euler = (0, math.radians(-25), math.atan2(d[1], d[0]))
        tx, ty = x - d[0] * 0.09, y - d[1] * 0.09
        t = kit.cone(f'tail{q}', kit.mat('#5f86a4'), 0.035, 0.0, 0.05, seg=3, at=(tx, ty, 0.11))
        t.rotation_euler = (0, math.radians(90 + 25), math.atan2(d[1], d[0]) + math.pi)
        kit.cone(f'foam{q}', kit.mat('#ffffff', rough=0.5), 0.1, 0.1, 0.005, seg=7, at=(x, y, 0))
make, far = w.detailed(draw, clutter=None)
