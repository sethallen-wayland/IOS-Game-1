# Game: a stag with antlers and a doe.
from . import _works as w
import math
from . import _res as r
def draw(kit):
    r.beast(kit, 'stag', (0, 0), math.radians(-215), 0.9, '#a8744a', '#f1e7cd', horns=True)
    r.beast(kit, 'doe', (0.16, 0.14), math.radians(-250), 0.7, '#b98a55', '#f1e7cd')
    if w.HI:   # close up: white tails, a fawn, ferns and a fallen log
        import math as M
        r.beast(kit, 'fawn', (-0.13, 0.12), M.radians(-180), 0.45, '#c09060', '#f1e7cd')
        for k, (x, y) in enumerate(((-0.08, 0.13), (-0.1, 0.16), (-0.15, 0.1))): kit.blob(f'spot{k}', kit.mat('#f1e7cd'), (0.008, 0.008, 0.004), at=(x, y, 0.1), subdiv=1, jitter=0)
        kit.rod('log', kit.mat(w.DWOOD), (-0.2, -0.16, 0.025), (0.02, -0.22, 0.025), 0.025, seg=7)
        kit.cone('logend', kit.mat('#c8a070'), 0.024, 0.024, 0.004, seg=7, at=(0.02, -0.22, 0.025)).rotation_euler = (0, M.pi / 2, -0.27)
        for k in range(5):
            a = k * 1.25
            kit.cone(f'fern{k}', kit.mat('#3f8a3a'), 0.012, 0.0, 0.09, seg=3, at=(0.2, -0.1, 0)).rotation_euler = (0.9 * M.cos(a), 0.9 * M.sin(a), a)
make, far = w.detailed(draw, clutter=None)
