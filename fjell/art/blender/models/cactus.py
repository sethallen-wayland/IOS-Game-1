# A saguaro-like cactus: a ribbed column with two arms that turn up. About 0.42 tall.
def make(kit):
    c = kit.mat('#5e9b56'); d = kit.mat('#4d8647')
    kit.cone('trunk', c, 0.055, 0.048, 0.36, seg=8)
    kit.cone('top', c, 0.048, 0.0, 0.05, seg=8, at=(0, 0, 0.36))
    for side, z, h in ((1, 0.15, 0.16), (-1, 0.1, 0.13)):
        a = kit.cone(f'arm{side}', d, 0.03, 0.03, 0.09, seg=6, at=(side * 0.045, 0, z)); a.rotation_euler = (0, side * 1.5708, 0)
        kit.cone(f'up{side}', d, 0.03, 0.024, h, seg=6, at=(side * 0.12, 0, z - 0.02))
