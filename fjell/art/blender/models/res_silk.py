import math, random
# Silk: a frame hung with two lengths of dyed cloth, and cocoons beneath.
from . import _works as w
def draw(kit):
    kit.rod('pl', kit.mat(w.DWOOD), (-0.13, 0, 0), (-0.13, 0, 0.26), 0.012, seg=4)
    kit.rod('pr', kit.mat(w.DWOOD), (0.13, 0, 0), (0.13, 0, 0.26), 0.012, seg=4)
    kit.rod('bar', kit.mat(w.WOOD), (-0.15, 0, 0.25), (0.15, 0, 0.25), 0.01, seg=4)
    kit.box('clothA', kit.mat('#e87ab0'), (0.1, 0.008, 0.19), at=(-0.06, -0.02, 0.06))
    kit.box('clothB', kit.mat('#b68cf0'), (0.1, 0.008, 0.2), at=(0.06, -0.02, 0.05))
    kit.blob('coA', kit.mat('#f1ead8'), (0.04, 0.05, 0.03), at=(0, -0.16, 0.03), jitter=0)
    kit.blob('coB', kit.mat('#f1ead8'), (0.035, 0.045, 0.03), at=(0.1, -0.15, 0.03), jitter=0)
    if w.HI:
        for k, (x, col) in enumerate(((-0.06, '#e87ab0'), (0.06, '#b68cf0'))):   # folds down each cloth and a fringe at its foot
            for j in range(3): kit.box(f'fold{k}{j}', kit.mat(kit.shade(col, -0.12)), (0.006, 0.01, 0.19), at=(x - 0.03 + j * 0.03, -0.025, 0.055))
            for j in range(6): kit.rod(f'fr{k}{j}', kit.mat(col), (x - 0.045 + j * 0.018, -0.02, 0.055), (x - 0.045 + j * 0.018, -0.02, 0.035), 0.002, seg=3)
        kit.cone('spool', kit.mat(w.WOOD), 0.02, 0.02, 0.06, seg=10, at=(-0.14, -0.15, 0.02)).rotation_euler = (0, math.pi / 2, 0.3)
        kit.cone('thread', kit.mat('#e87ab0'), 0.016, 0.016, 0.045, seg=10, at=(-0.135, -0.148, 0.02)).rotation_euler = (0, math.pi / 2, 0.3)
        kit.rod('twig', kit.mat(w.DWOOD), (0.02, -0.2, 0.005), (0.18, -0.1, 0.02), 0.006, seg=4)
        for k in range(3): kit.blob(f'leaf{k}', kit.mat('#4f9443'), (0.025, 0.015, 0.004), at=(0.06 + k * 0.05, -0.18 + k * 0.03, 0.025), subdiv=1, jitter=0.1)
make, far = w.detailed(draw, clutter=None)
