import math, random
# Iron: a dark rock veined with rust-red ore, and two ingots beside it.
from . import _works as w
def draw(kit):
    kit.blob('rock', kit.mat('#5a5560'), (0.18, 0.15, 0.13), at=(0, 0, 0.04), jitter=0.25, seed=7)
    kit.blob('oreA', kit.mat('#b5552f'), (0.06, 0.05, 0.05), at=(0.07, -0.06, 0.12), jitter=0.3, seed=8)
    kit.blob('oreB', kit.mat('#c8643c'), (0.05, 0.05, 0.045), at=(-0.08, -0.02, 0.1), jitter=0.3, seed=9)
    kit.box('ingA', kit.mat('#737b88', rough=0.35), (0.12, 0.06, 0.04), at=(0.2, -0.14, 0))
    kit.box('ingB', kit.mat('#737b88', rough=0.35), (0.12, 0.06, 0.04), at=(0.16, -0.22, 0.04))
    if w.HI:
        for k in range(5):   # rusty veins in the rock and lumps of ore at its foot
            a = k * 1.3
            kit.rod(f'vein{k}', kit.mat('#a04a28'), (math.cos(a) * 0.12, math.sin(a) * 0.1 - 0.03, 0.06), (math.cos(a + 0.5) * 0.1, math.sin(a + 0.5) * 0.08 - 0.03, 0.14), 0.008, seg=4)
        for k in range(6):
            a = k * 2.1 + 0.5; rr = 0.2 + (k % 2) * 0.04
            kit.blob(f'lump{k}', kit.mat(['#b5552f', '#5a5560'][k % 2]), (0.02, 0.018, 0.015), at=(math.cos(a) * rr, math.sin(a) * rr, 0.005), jitter=0.3, seed=k)
        kit.box('ingstamp', kit.mat('#5a6070'), (0.05, 0.004, 0.02), at=(0.2, -0.171, 0.01))
    if w.HI:   # close up: a pick leaning on the rock, a bucket of ore and a glint of fresh-cut metal
        kit.rod('pickh', kit.mat(w.WOOD), (-0.2, -0.12, 0.0), (-0.14, -0.04, 0.2), 0.007, seg=6)
        kit.rod('pickhd', kit.mat('#5a6070', rough=0.35), (-0.19, -0.02, 0.2), (-0.09, -0.06, 0.19), 0.008, seg=5, r1=0.002)
        kit.cone('bucket', kit.mat(w.DWOOD), 0.035, 0.04, 0.05, seg=10, at=(-0.05, -0.2, 0))
        for k in range(3): kit.blob(f'bore{k}', kit.mat('#b5552f'), (0.014, 0.014, 0.012), at=(-0.06 + k * 0.012, -0.2, 0.05), subdiv=1, jitter=0.3, seed=k)
        kit.box('glint', kit.mat('#e0e4ec', rough=0.15), (0.03, 0.004, 0.02), at=(0.02, -0.14, 0.09))
make, far = w.detailed(draw, clutter=None)
