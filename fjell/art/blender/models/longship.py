# Longship: a low, long raiding hull with a dragon-head prow and a curled stern, a row of shields in the realm's colour,
# oars, and one square sail striped in the realm's colour and white.
from . import _figure as f, _ship as s
import math
def draw(kit):
    L, W, H = 0.46, 0.11, 0.09
    s.hull(kit, 'h', L, W, H, rise=0.1, stern=0.08)
    s.mast(kit, 'm', 0, H, 0.38, 0.32, 0.24, stripes=3)
    s.shields(kit, 's', L, W, H, n=7)
    s.oars(kit, 'o', L, W, H, 6)
    trim = kit.mat('#c9a66b')
    f.pole(kit, 'neck', (L * 1.08, 0, H + 0.08), (L * 1.16, 0, H + 0.2), 0.016, trim, 0.012)
    kit.blob('dragon', trim, (0.04, 0.02, 0.025), at=(L * 1.2, 0, H + 0.21), subdiv=1, jitter=0.1)
    f.pole(kit, 'tail', (-L * 0.98, 0, H + 0.06), (-L * 1.08, 0, H + 0.18), 0.014, trim, 0.006)
    if f.HI:
        for k, side in enumerate((-1, 1)): kit.cone(f'dhorn{k}', trim, 0.007, 0.0, 0.04, seg=6, at=(L * 1.18, side * 0.012, H + 0.225)).rotation_euler = (side * 0.4, -0.6, 0)
        kit.blob('deye', kit.mat('#c04030', glow=0.3), (0.006, 0.02, 0.006), at=(L * 1.22, 0, H + 0.22), subdiv=1, jitter=0)
        for k in range(3): kit.box(f'strake{k}', kit.mat('#6e4a2c'), (2 * L * 0.9, 2 * W * (0.6 + 0.12 * k) + 0.004, 0.005), at=(-0.02, 0, H - 0.03 - k * 0.035))
        for k, x in enumerate((-0.2, 0.15)): f.person(kit, tag=f'crew{k}', at=(x, 0, H - 0.02), scale=0.42, helm=f.STEEL, armour=f.LEATHER)
make, far = f.detailed(draw)
RACED = True
