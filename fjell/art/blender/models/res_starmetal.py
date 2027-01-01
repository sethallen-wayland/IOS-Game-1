# Starmetal: a fallen star in a scorched hollow, glinting cold blue.
from . import _res as r
def make(kit):
    kit.cone('scorch', kit.mat('#3a3340'), 0.24, 0.24, 0.006, seg=7)
    kit.blob('star', kit.mat('#2b3350', rough=0.4), (0.13, 0.12, 0.11), at=(0, 0, 0.07), jitter=0.3, seed=12)
    kit.blob('glintA', kit.mat('#7fe8ff', glow=0.6), (0.035, 0.035, 0.03), at=(0.04, -0.04, 0.15), jitter=0.3, seed=13)
    kit.blob('glintB', kit.mat('#7fe8ff', glow=0.6), (0.03, 0.03, 0.025), at=(-0.07, -0.07, 0.1), jitter=0.3, seed=14)
    r.crystal(kit, 'spark', (0.02, 0, 0.18), 0.14, 0.012, '#bff6ff', glow=0.6)
