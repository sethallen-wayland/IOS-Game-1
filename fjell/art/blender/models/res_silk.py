# Silk: a frame hung with two lengths of dyed cloth, and cocoons beneath.
from . import _works as w
def make(kit):
    kit.rod('pl', kit.mat(w.DWOOD), (-0.13, 0, 0), (-0.13, 0, 0.26), 0.012, seg=4)
    kit.rod('pr', kit.mat(w.DWOOD), (0.13, 0, 0), (0.13, 0, 0.26), 0.012, seg=4)
    kit.rod('bar', kit.mat(w.WOOD), (-0.15, 0, 0.25), (0.15, 0, 0.25), 0.01, seg=4)
    kit.box('clothA', kit.mat('#e87ab0'), (0.1, 0.008, 0.19), at=(-0.06, -0.02, 0.06))
    kit.box('clothB', kit.mat('#b68cf0'), (0.1, 0.008, 0.2), at=(0.06, -0.02, 0.05))
    kit.blob('coA', kit.mat('#f1ead8'), (0.04, 0.05, 0.03), at=(0, -0.16, 0.03), jitter=0)
    kit.blob('coB', kit.mat('#f1ead8'), (0.035, 0.045, 0.03), at=(0.1, -0.15, 0.03), jitter=0)
