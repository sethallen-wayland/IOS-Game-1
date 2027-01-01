# A saguaro-like cactus: a ribbed column (star-shaped in section) with two arms that turn up, spines catching the light,
# and a pale flower on top. Far off, far(). About 0.42 tall.
import math
def make(kit):
    c = kit.mat('#5e9b56'); d = kit.mat('#4d8647'); spine = kit.mat('#e8e0c0')
    def ribbed(name, m, r, h, at, rot=(0, 0, 0)):
        o = kit.spiky(name, m, r, r * 0.88, h, seg=9, at=at, inner=0.82)
        o.rotation_euler = rot; return o
    ribbed('trunk', c, 0.058, 0.36, (0, 0, 0))
    kit.blob('top', c, (0.05, 0.05, 0.04), at=(0, 0, 0.36), subdiv=1, jitter=0.02)
    kit.blob('flower', kit.mat('#f0dca0'), (0.022, 0.022, 0.014), at=(0.01, 0, 0.4), subdiv=1, jitter=0.1)
    for side, z, h in ((1, 0.15, 0.16), (-1, 0.1, 0.13)):
        kit.rod(f'arm{side}', d, (side * 0.04, 0, z), (side * 0.11, 0, z + 0.015), 0.03, seg=7)
        ribbed(f'up{side}', d, 0.032, h, (side * 0.12, 0, z - 0.01))
        kit.blob(f'cap{side}', d, (0.028, 0.028, 0.02), at=(side * 0.12, 0, z - 0.01 + h), subdiv=1, jitter=0.02)
    for k in range(14):   # spines
        a = k * 2.4; z = 0.05 + (k * 0.023) % 0.3
        kit.rod(f'sp{k}', spine, (math.cos(a) * 0.055, math.sin(a) * 0.055, z), (math.cos(a) * 0.075, math.sin(a) * 0.075, z + 0.01), 0.003, seg=3, r1=0)

def far(kit):
    c = kit.mat('#5e9b56'); d = kit.mat('#4d8647')
    kit.cone('trunk', c, 0.055, 0.048, 0.36, seg=8)
    kit.cone('top', c, 0.048, 0.0, 0.05, seg=8, at=(0, 0, 0.36))
    for side, z, h in ((1, 0.15, 0.16), (-1, 0.1, 0.13)):
        a = kit.cone(f'arm{side}', d, 0.03, 0.03, 0.09, seg=6, at=(side * 0.045, 0, z)); a.rotation_euler = (0, side * 1.5708, 0)
        kit.cone(f'up{side}', d, 0.03, 0.024, h, seg=6, at=(side * 0.12, 0, z - 0.02))
