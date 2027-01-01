# Gems: a dark rock with red, green and blue crystals growing from it.
from . import _res as r
def make(kit):
    kit.blob('rock', kit.mat('#6c6b74'), (0.16, 0.13, 0.07), at=(0, 0, 0.02), jitter=0.25, seed=3)
    r.crystal(kit, 'ruby', (-0.06, 0, 0.04), 0.2, 0.04, '#ff5a7a', -12)
    r.crystal(kit, 'emerald', (0.06, -0.03, 0.04), 0.16, 0.035, '#4ade80', 14, 30)
    r.crystal(kit, 'sapphire', (0, 0.05, 0.05), 0.24, 0.04, '#5ab4ff', 3, 60)
