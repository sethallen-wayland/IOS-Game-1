# Moonwell: a round well of pale stone brimming with silver light, under a ring of arches and a crescent moon.
import math, random
from . import _works as w
from . import _wonder as o
from . import _quarter as q
def draw(kit):
    o.court(kit)
    kit.cone('rim', kit.mat(o.MARBLE), 0.32, 0.3, 0.12, seg=o.seg(16), at=(0, 0.05, 0))
    kit.cone('water', kit.mat('#c8e0ff', glow=0.35, rough=0.05), 0.27, 0.27, 0.125, seg=o.seg(16), at=(0, 0.05, 0))
    for k in range(6):
        a = k / 6 * math.tau
        kit.cone(f'arc{k}', kit.mat(o.MARBLE), 0.03, 0.026, 0.5, seg=o.seg(8), at=(math.cos(a) * 0.42, 0.05 + math.sin(a) * 0.42, 0))
        kit.rod(f'spoke{k}', kit.mat(o.MARBLED), (math.cos(a) * 0.42, 0.05 + math.sin(a) * 0.42, 0.54), (0, 0.05, 0.9), 0.014, seg=5)
    kit.cone('ring', kit.mat(o.MARBLED), 0.46, 0.46, 0.04, seg=o.seg(16), at=(0, 0.05, 0.5))
    moon = kit.cone('moon', kit.mat('#e8f0ff', glow=0.5), 0.12, 0.12, 0.02, seg=o.seg(14), at=(0, 0.05, 1.0)); moon.rotation_euler = (math.pi / 2, 0, 0)
    cut = kit.cone('mooncut', kit.team(), 0.1, 0.1, 0.03, seg=o.seg(14), at=(0.05, 0.05, 1.03)); cut.rotation_euler = (math.pi / 2, 0, 0)
    if w.HI:
        for k in range(4):
            a = k / 4 * math.tau + math.pi / 4
            kit.box(f'chan{k}', kit.mat('#c8e0ff', glow=0.2, rough=0.05), (0.45, 0.04, 0.006), at=(math.cos(a) * 0.5, 0.05 + math.sin(a) * 0.5, 0)).rotation_euler = (0, 0, a)
        for k in range(10):
            a = k * 1.9
            kit.blob(f'mote{k}', kit.mat('#e8f0ff', glow=0.6), (0.01, 0.01, 0.01), at=(math.cos(a) * 0.15, 0.05 + math.sin(a) * 0.15, 0.2 + k * 0.05))
        for k in range(5):
            a = k * 1.3
            kit.cone(f'lily{k}', kit.mat('#5a9a50'), 0.03, 0.03, 0.004, seg=8, at=(math.cos(a) * 0.16, 0.05 + math.sin(a) * 0.16, 0.125))
make, far = w.detailed(draw, clutter=True)
