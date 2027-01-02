# A hunting camp: two hide tents (each race's own shelters), a fire ring with flames, and a drying rack of pelts.
import math
from . import _works as w
def draw(kit):
    from . import _figure as f, _racecity as rc
    styled = f.RACE in rc.STYLES
    for k, (x, y, yaw, col) in enumerate(((-0.45, 0.45, 20, '#c9a56a'), (0.4, 0.5, -25, '#b98a55'))):
        if styled:   # the race's own shelters in place of hide tents
            import random
            rc.house(kit, f'tent{k}', (x, y, 0), math.radians(yaw), 1.4, random.Random(k + 3), w.HI); continue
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
    if w.HI:
        for k, (x, y, yaw) in enumerate(((-0.45, 0.45, 20), (0.4, 0.5, -25)) if not styled else ()):
            for j in range(4):   # poles crossing at the tent top, a stripe of hide and pegs with guy ropes
                a = math.radians(yaw) + j * math.pi / 2 + 0.4
                kit.rod(f'tp{k}{j}', kit.mat(w.DWOOD), (x, y, 0.33), (x + math.cos(a) * 0.05, y + math.sin(a) * 0.05, 0.47), 0.006, seg=3)
                px, py = x + math.cos(a) * 0.36, y + math.sin(a) * 0.36
                kit.rod(f'guy{k}{j}', kit.mat(w.CREAM), (x + math.cos(a) * 0.2, y + math.sin(a) * 0.2, 0.12), (px, py, 0.0), 0.002, seg=3)
                kit.cone(f'peg{k}{j}', kit.mat(w.DWOOD), 0.006, 0.004, 0.03, seg=3, at=(px, py, 0))
            kit.cone(f'band{k}', kit.mat('#8a4a2a'), 0.205, 0.19, 0.03, seg=10, at=(x, y, 0.08))
        for q in range(6):   # firewood stacked by the fire, and a spit over it
            kit.rod(f'fw{q}', kit.mat(w.WOOD), (0.12 + (q % 3) * 0.035, -0.62, 0.015 + (q // 3) * 0.03), (0.12 + (q % 3) * 0.035, -0.46, 0.015 + (q // 3) * 0.03), 0.015, seg=6)
        for k in (-1, 1): kit.rod(f'spitY{k}', kit.mat(w.DWOOD), (-0.05 + k * 0.14, -0.5, 0), (-0.05 + k * 0.14, -0.5, 0.2), 0.007, seg=3)
        kit.rod('spit', kit.mat(w.DWOOD), (-0.2, -0.5, 0.19), (0.1, -0.5, 0.19), 0.005, seg=3)
        kit.blob('roast', kit.mat('#8a4a2a'), (0.05, 0.03, 0.03), at=(-0.05, -0.5, 0.17))
        kit.blob('log1', kit.mat(w.DWOOD), (0.08, 0.025, 0.025), at=(-0.05, -0.32, 0.02))
        kit.box('hide', kit.mat('#a8744a'), (0.16, 0.12, 0.005), at=(-0.1, 0.05, 0)).rotation_euler = (0, 0, 0.4)
        for k, (x, y) in enumerate(((-0.62, 0.15), (0.62, 0.22))): kit.cone(f'bskt{k}', kit.mat('#b08a50'), 0.04, 0.05, 0.05, seg=10, at=(x, y, 0))
        kit.rod('bow', kit.mat(w.WOOD), (0.18, 0.32, 0.0), (0.2, 0.34, 0.28), 0.006, seg=4)
        kit.rod('spear', kit.mat(w.WOOD), (0.24, 0.32, 0.0), (0.27, 0.35, 0.38), 0.006, seg=4)
make, far = w.detailed(draw, clutter=True)
RACED = True
