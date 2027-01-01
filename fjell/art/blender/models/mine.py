# A mine: a rocky hill with a timbered adit, rails running out to a cart of ore, and spoil heaps with a glint of gold.
from . import _works as w
def make(kit):
    kit.blob('hill', kit.mat(w.ROCK), (0.55, 0.38, 0.45), at=(0, 0.6, 0.05), subdiv=2, jitter=0.18, seed=11)
    kit.blob('hillL', kit.mat(w.DROCK), (0.24, 0.22, 0.2), at=(-0.52, 0.32, 0.06), subdiv=1, jitter=0.22, seed=12)
    kit.blob('hillR', kit.mat(w.DROCK), (0.22, 0.2, 0.18), at=(0.52, 0.38, 0.05), subdiv=1, jitter=0.22, seed=13)
    kit.box('adit', kit.mat('#1d1a1f'), (0.24, 0.1, 0.26), at=(0, 0.26, 0))
    kit.rod('postL', kit.mat(w.WOOD), (-0.14, 0.2, 0), (-0.13, 0.2, 0.3), 0.022)
    kit.rod('postR', kit.mat(w.WOOD), (0.14, 0.2, 0), (0.13, 0.2, 0.3), 0.022)
    kit.box('lintel', kit.mat(w.WOOD), (0.38, 0.05, 0.05), at=(0, 0.2, 0.29))
    kit.blob('lamp', kit.mat('#ffd36b', glow=3.0), (0.022, 0.022, 0.028), at=(0.18, 0.16, 0.24))
    for sx in (-1, 1): kit.rod(f'rail{sx}', kit.mat('#737b88'), (sx * 0.06, 0.2, 0.012), (sx * 0.06, -0.7, 0.012), 0.009, seg=4)
    for q in range(6): kit.box(f'tie{q}', kit.mat(w.DWOOD), (0.2, 0.035, 0.012), at=(0, 0.1 - q * 0.14, 0))
    kit.box('cart', kit.mat(w.WOOD), (0.16, 0.22, 0.1), at=(0, -0.62, 0.03))
    kit.blob('ore', kit.mat(w.GOLD, rough=0.4), (0.07, 0.09, 0.05), at=(0, -0.62, 0.14), jitter=0.3, seed=14)
    kit.blob('spoil', kit.mat(w.DROCK), (0.14, 0.12, 0.09), at=(0.5, -0.42, 0.02), jitter=0.3, seed=15)
    kit.blob('nugget', kit.mat(w.GOLD, rough=0.4), (0.05, 0.05, 0.04), at=(0.54, -0.4, 0.1), jitter=0.3, seed=16)
