# Ironprow: a heavy warship with an iron-clad bow and a great iron ram at the waterline, iron bands down the hull, two
# banks of oars, and a dark sail with the realm's colour at its head.
from . import _figure as f, _ship as s
def draw(kit):
    L, W, H = 0.46, 0.13, 0.13
    s.hull(kit, 'h', L, W, H, wood='#5e3f2a', rise=0.05, ram='#4a4a50')
    iron = kit.mat('#4a4a50', rough=0.35)
    kit.box('bowplate', iron, (0.1, 2 * W * 0.42, H + 0.02), at=(L * 0.86, 0, -0.02))
    s.mast(kit, 'm', -0.02, H, 0.42, 0.32, 0.24, sail='#3a3a40')
    kit.box('sailhead', kit.team(), (0.012, 0.33, 0.06), at=(0.0, 0, H + 0.33)).rotation_euler = (0, 0, -0.75)
    s.oars(kit, 'o', L, W, H, 5, banks=2)
    kit.box('castle', kit.mat('#6e4a2c'), (0.12, 2 * W * 0.8, 0.07), at=(-L * 0.75, 0, H))
    if f.HI:
        for k in range(5): kit.box(f'band{k}', iron, (0.02, 2 * W * 0.98, H + 0.04), at=(-0.3 + k * 0.14, 0, -0.03))
        for k in range(6): kit.blob(f'rivet{k}', kit.mat('#8a8a90'), (0.008, 0.008, 0.008), at=(L * 0.75 + (k % 3) * 0.03, (k // 3 * 2 - 1) * W * 0.5, H * 0.5), subdiv=1, jitter=0)
        kit.crenels('cren', kit.mat('#6e4a2c'), 0.07, H + 0.07, n=6, size=0.025, square=0.07)
        f.person(kit, tag='crew0', at=(0.1, 0, H - 0.02), scale=0.45, helm=f.STEEL, armour=f.DSTEEL)
make, far = f.detailed(draw)
RACED = True
