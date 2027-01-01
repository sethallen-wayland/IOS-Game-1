# A dead tree: a grey, leaning trunk and a few forked, bare limbs. About 0.9 tall.
import math
def make(kit):
    wood = kit.mat('#6b6158'); pale = kit.mat('#7d746a')
    t = kit.cone('trunk', wood, 0.055, 0.03, 0.55, seg=5); t.rotation_euler = (0.06, 0.05, 0)
    for k, (a, tilt, z, l) in enumerate([(0.3, 0.7, 0.45, 0.35), (2.4, 0.8, 0.38, 0.3), (4.2, 0.55, 0.52, 0.32), (1.4, 0.35, 0.55, 0.3)]):
        b = kit.cone(f'limb{k}', wood if k % 2 else pale, 0.025, 0.0, l, seg=4, at=(0, 0, z))
        b.rotation_euler = (math.sin(a) * tilt, -math.cos(a) * tilt, 0)
