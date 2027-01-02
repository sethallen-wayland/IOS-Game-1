# Warship: a two-masted ranged ship with a raised fore and aft castle, ballistae on the castles, sails in the realm's
# colour and a row of pale shields.
from . import _figure as f, _ship as s
def draw(kit):
    L, W, H = 0.48, 0.13, 0.13
    s.hull(kit, 'h', L, W, H, wood='#7a5232', rise=0.05, stern=0.05)
    s.mast(kit, 'm0', 0.14, H, 0.42, 0.28, 0.22)
    s.mast(kit, 'm1', -0.14, H, 0.36, 0.24, 0.18)
    wood = kit.mat('#6e4a2c')
    kit.box('fore', wood, (0.14, 2 * W * 0.7, 0.07), at=(L * 0.72, 0, H))
    kit.box('aft', wood, (0.16, 2 * W * 0.85, 0.09), at=(-L * 0.78, 0, H))
    for k, (x, z) in enumerate(((L * 0.72, H + 0.07), (-L * 0.78, H + 0.09))):
        f.pole(kit, f'bal{k}', (x - 0.04, 0, z + 0.03), (x + 0.06, 0, z + 0.035), 0.008, kit.mat('#8a6240'))
        f.pole(kit, f'balarm{k}', (x + 0.03, -0.06, z + 0.04), (x + 0.03, 0.06, z + 0.04), 0.006, kit.mat('#5e3f2a'))
    if f.HI:
        s.shields(kit, 's', L * 0.6, W, H, n=5)
        for k in range(3): kit.box(f'strake{k}', kit.mat('#5e3f2a'), (2 * L * 0.86, 2 * W * (0.62 + 0.12 * k) + 0.004, 0.005), at=(-0.03, 0, H - 0.035 - k * 0.035))
        kit.crenels('cf', wood, 0.065, H + 0.07, n=6, size=0.022, square=0.065)
        kit.banner('flag', (-L * 0.85, 0, H + 0.09), pole_h=0.16, size=0.05)
        f.person(kit, tag='crew0', at=(0.0, 0, H - 0.02), scale=0.45, helm=f.STEEL, armour=f.LEATHER)
make, far = f.detailed(draw)
RACED = True
