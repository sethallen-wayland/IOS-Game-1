# A dead tree: a grey, leaning, split trunk and forked, bare limbs with twigs, a broken stub and a hollow. Far off, far().
# About 0.9 tall.
import math
def make(kit):
    wood = kit.mat('#6b6158'); pale = kit.mat('#847a70'); dark = kit.mat('#3e3832')
    pts = [(0, 0, 0), (0.02, 0.01, 0.25), (0.05, 0.0, 0.5)]
    kit.rod('trunk0', wood, pts[0], pts[1], 0.06, seg=7, r1=0.048)
    kit.rod('trunk1', wood, pts[1], pts[2], 0.048, seg=7, r1=0.034)
    kit.rod('stub', pale, pts[2], (0.07, -0.01, 0.6), 0.034, seg=6, r1=0.024)
    hollow = kit.cone('hollow', dark, 0.02, 0.02, 0.004, seg=6, at=(0.02, -0.052, 0.18)); hollow.rotation_euler = (math.pi / 2, 0, 0)
    for k in range(4):
        a = k / 4 * math.tau + 0.2
        r = kit.cone(f'root{k}', wood, 0.03, 0.0, 0.12, seg=4, at=(math.cos(a) * 0.04, math.sin(a) * 0.04, 0))
        r.rotation_euler = (math.sin(a) * 1.2, -math.cos(a) * 1.2, 0)
    limbs = [((0.03, 0.0, 0.38), (0.25, 0.06, 0.66)), ((0.03, 0.0, 0.32), (-0.2, -0.04, 0.55)), ((0.05, 0.0, 0.5), (-0.08, 0.1, 0.82)),
             ((0.05, 0.0, 0.46), (0.14, -0.14, 0.74))]
    for k, (a, b) in enumerate(limbs):
        m = pale if k % 2 else wood
        kit.rod(f'limb{k}', m, a, b, 0.022, seg=5, r1=0.01)
        for j, (dx, dy, dz) in enumerate(((0.07, 0.02, 0.08), (-0.05, 0.05, 0.09))):   # twigs forking off the limb ends
            kit.rod(f'twig{k}{j}', m, b, (b[0] + dx, b[1] + dy, b[2] + dz), 0.01, seg=3, r1=0.0)

def far(kit):
    wood = kit.mat('#6b6158'); pale = kit.mat('#7d746a')
    t = kit.cone('trunk', wood, 0.055, 0.03, 0.55, seg=5); t.rotation_euler = (0.06, 0.05, 0)
    for k, (a, tilt, z, l) in enumerate([(0.3, 0.7, 0.45, 0.35), (2.4, 0.8, 0.38, 0.3), (4.2, 0.55, 0.52, 0.32), (1.4, 0.35, 0.55, 0.3)]):
        b = kit.cone(f'limb{k}', wood if k % 2 else pale, 0.025, 0.0, l, seg=4, at=(0, 0, z))
        b.rotation_euler = (math.sin(a) * tilt, -math.cos(a) * tilt, 0)
