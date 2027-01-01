# A clump of reeds: thin, leaning stems of different heights with blade leaves, some with brown cattail heads. Far off,
# far(). About 0.3 tall.
import math
def make(kit):
    stem = kit.mat('#5d8a3e'); leaf = kit.mat('#6f9a48'); head = kit.mat('#6b4a2c')
    for k in range(10):
        a = k * 2.4; r = 0.02 + (k % 3) * 0.02; h = 0.18 + 0.04 * (k % 4)
        b = (math.cos(a) * r, math.sin(a) * r, 0); t = (b[0] + math.cos(a) * 0.03, b[1] + math.sin(a) * 0.03, h)
        kit.rod(f'stem{k}', stem, b, t, 0.006, seg=4, r1=0.004)
        if k % 3 == 0:
            kit.rod(f'head{k}', head, (t[0], t[1], t[2] - 0.05), (t[0], t[1], t[2] + 0.01), 0.013, seg=6, r1=0.011)
            kit.rod(f'tip{k}', stem, t, (t[0], t[1], t[2] + 0.04), 0.003, seg=3, r1=0)
        else:
            bl = kit.cone(f'blade{k}', leaf, 0.012, 0.0, h * 0.8, seg=3, at=b, rot=a)
            bl.rotation_euler = (math.sin(a) * 0.45, -math.cos(a) * 0.45, a)

def far(kit):
    stem = kit.mat('#5d8a3e'); head = kit.mat('#6b4a2c')
    for k in range(6):
        a = k * 1.7; h = 0.2 + 0.04 * (k % 3)
        s = kit.cone(f'stem{k}', stem, 0.008, 0.005, h, seg=4, at=(math.cos(a) * 0.04, math.sin(a) * 0.04, 0))
        if k % 2 == 0:
            kit.cone(f'head{k}', head, 0.014, 0.01, 0.06, seg=5, at=(math.cos(a) * 0.04, math.sin(a) * 0.04, h - 0.02))
