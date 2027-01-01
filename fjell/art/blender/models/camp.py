# A hunting camp: two hide tents, a fire ring with flames, and a drying rack of pelts.
import math
from . import _works as w
def make(kit):
    for k, (x, y, yaw, col) in enumerate(((-0.45, 0.45, 20, '#c9a56a'), (0.4, 0.5, -25, '#b98a55'))):
        kit.cone(f'tent{k}', kit.mat(col), 0.26, 0.02, 0.36, seg=6, at=(x, y, 0), rot=math.radians(yaw))
        kit.rod(f'pole{k}', kit.mat(w.DWOOD), (x, y, 0.34), (x, y, 0.45), 0.01, seg=3)
        a = math.radians(yaw) - math.pi / 2
        kit.cone(f'door{k}', kit.mat(w.DARK), 0.07, 0.0, 0.18, seg=3, at=(x + math.cos(a) * 0.2, y + math.sin(a) * 0.2, 0), rot=math.radians(yaw))
    for q in range(7):
        a = q / 7 * math.tau
        kit.blob(f'stone{q}', kit.mat(w.DROCK), (0.035, 0.035, 0.025), at=(-0.05 + math.cos(a) * 0.1, -0.5 + math.sin(a) * 0.1, 0.01), jitter=0.2, seed=q)
    kit.cone('flame', kit.mat('#ff9a3c', glow=4.0), 0.05, 0.0, 0.12, seg=5, at=(-0.05, -0.5, 0.01))
    kit.cone('flame2', kit.mat('#ffd36b', glow=5.0), 0.025, 0.0, 0.08, seg=5, at=(-0.04, -0.5, 0.02))
    kit.rod('rackA', kit.mat(w.DWOOD), (0.42, -0.35, 0), (0.42, -0.35, 0.22), 0.012, seg=3)
    kit.rod('rackB', kit.mat(w.DWOOD), (0.7, -0.2, 0), (0.7, -0.2, 0.22), 0.012, seg=3)
    kit.rod('rackC', kit.mat(w.WOOD), (0.42, -0.35, 0.21), (0.7, -0.2, 0.21), 0.009, seg=3)
    kit.box('peltA', kit.mat('#a8744a'), (0.08, 0.01, 0.12), at=(0.51, -0.3, 0.08))
    kit.box('peltB', kit.mat('#c7a27c'), (0.08, 0.01, 0.11), at=(0.62, -0.25, 0.09))
