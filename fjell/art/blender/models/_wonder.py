# Pieces shared by the wonders: each stands on a tile of its own beside its city, on a paved court, tall enough to be found
# from far off (about 1.2 to 1.6 high). Realm-coloured parts are tinted with the owner's colour.
import math, random
from . import _works as w
from . import _quarter as q

MARBLE = '#efeadc'; MARBLED = '#d3ccba'; GOLD = '#e8b94a'; SAND = '#e0c890'

def court(kit):
    q.yard(kit)
    kit.cone('court', kit.mat('#e6dcbc', rough=0.9), 0.7, 0.7, 0.012, seg=6, rot=math.pi / 6)
    if w.HI:
        kit.cone('courtrim', kit.mat(MARBLED), 0.72, 0.72, 0.008, seg=6, rot=math.pi / 6)

def seg(n):
    return int(n * 1.6) if w.HI else n

def steps(kit, tag, r0, n, h, col=MARBLED, sides=4, rot=math.pi / 4):
    """A stepped base: n tiers from radius r0 up, each h high."""
    for k in range(n):
        kit.cone(f'{tag}{k}', kit.mat(col if k % 2 == 0 else MARBLE), r0 * (1 - k * 0.12), r0 * (1 - k * 0.12), h, seg=sides, at=(0, 0, k * h), rot=rot)
    return n * h

def columns(kit, tag, r, n, z, h, col=MARBLE, rad=0.028):
    for k in range(n):
        a = k / n * math.tau
        x, y = math.cos(a) * r, math.sin(a) * r
        kit.cone(f'{tag}{k}', kit.mat(col), rad, rad * 0.85, h, seg=seg(8), at=(x, y, z))
        if w.HI:
            kit.cone(f'{tag}cap{k}', kit.mat(MARBLED), rad * 1.5, rad * 1.2, 0.02, seg=10, at=(x, y, z + h - 0.02))
            kit.cone(f'{tag}bs{k}', kit.mat(MARBLED), rad * 1.4, rad * 1.4, 0.02, seg=10, at=(x, y, z))

def glowstone(kit, tag, at, r, col, glow=0.5):
    kit.blob(tag, kit.mat(col, glow=glow, rough=0.2), (r, r, r), at=at, subdiv=2 if w.HI else 1, jitter=0)

def flames(kit, tag, at, s=1.0, col='#ff9a2e'):
    x, y, z = at
    kit.cone(tag, kit.mat(col, glow=0.6), 0.05 * s, 0.0, 0.14 * s, seg=6, at=(x, y, z))
    kit.cone(tag + 'b', kit.mat('#ffd45a', glow=0.6), 0.03 * s, 0.0, 0.09 * s, seg=5, at=(x + 0.01 * s, y, z))

def trees(kit, spots):
    for k, (x, y, s) in enumerate(spots): q.tree(kit, f'wt{k}', (x, y), s)
