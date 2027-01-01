# Crystal: a cluster of violet mana crystals.
from . import _res as r
def make(kit):
    r.crystal(kit, 'a', (0, 0, 0), 0.4, 0.06, '#c7a8ff')
    r.crystal(kit, 'b', (0.1, -0.05, 0), 0.24, 0.045, '#e0c8ff', 16)
    r.crystal(kit, 'c', (-0.1, -0.03, 0), 0.28, 0.045, '#b68cf0', -14, 40)
    r.crystal(kit, 'd', (0.02, -0.12, 0), 0.16, 0.04, '#e0c8ff', 20, 90)
