# A clump of reeds: thin stems of different heights, some with brown heads. About 0.3 tall.
import math
def make(kit):
    stem = kit.mat('#5d8a3e'); head = kit.mat('#6b4a2c')
    for k in range(6):
        a = k * 1.7; h = 0.2 + 0.04 * (k % 3)
        s = kit.cone(f'stem{k}', stem, 0.008, 0.005, h, seg=4, at=(math.cos(a) * 0.04, math.sin(a) * 0.04, 0))
        if k % 2 == 0:
            kit.cone(f'head{k}', head, 0.014, 0.01, 0.06, seg=5, at=(math.cos(a) * 0.04, math.sin(a) * 0.04, h - 0.02))
