# A broadleaf tree (oak-like): a stout trunk that forks into limbs, under a crown of leafy masses, the lower ones darker
# and the sunlit top lighter. Close up the crown is lumpy clumps of leaves on visible boughs; far off, far(). About 1.0 tall.
import math
def make(kit):
    bark = kit.mat('#6e4a31'); dbark = kit.mat('#553824')
    kit.cone('trunk', bark, 0.075, 0.05, 0.42, seg=8)
    for k in range(4):
        a = k / 4 * math.tau + 0.5
        r = kit.cone(f'root{k}', dbark, 0.035, 0.0, 0.12, seg=4, at=(math.cos(a) * 0.05, math.sin(a) * 0.05, 0))
        r.rotation_euler = (math.sin(a) * 1.15, -math.cos(a) * 1.15, 0)
    limbs = [((0.0, 0.0, 0.36), (0.2, 0.06, 0.6)), ((0.0, 0.0, 0.34), (-0.18, -0.05, 0.58)), ((0.0, 0.0, 0.4), (0.02, -0.02, 0.78)),
             ((0.0, 0.0, 0.38), (-0.04, 0.16, 0.62))]
    for k, (a, b) in enumerate(limbs):
        kit.rod(f'limb{k}', bark, a, b, 0.032, seg=5, r1=0.014)
    crowns = [  # (centre, size, colour)
        ((0.0, 0.0, 0.72), (0.27, 0.26, 0.22), '#5aa843'),
        ((0.2, 0.07, 0.6), (0.19, 0.18, 0.15), '#4d9a3b'),
        ((-0.19, -0.06, 0.58), (0.18, 0.17, 0.15), '#438d35'),
        ((-0.04, 0.18, 0.62), (0.17, 0.16, 0.14), '#4a9439'),
        ((0.1, -0.15, 0.66), (0.16, 0.15, 0.13), '#52a03f'),
        ((0.03, -0.02, 0.9), (0.16, 0.15, 0.12), '#6bb851'),
        ((-0.12, 0.06, 0.82), (0.13, 0.12, 0.1), '#62b04a'),
    ]
    for k, (c, s, col) in enumerate(crowns):
        kit.leaves(f'crown{k}', kit.mat(col), s, at=c, seed=5 + k, subdiv=2, lumps=4)
    for k in range(9):   # small sprigs standing out of the crown, breaking its outline
        a = k * 2.39; z = 0.55 + (k % 4) * 0.1; r = 0.3 - (k % 4) * 0.04
        kit.leaves(f'sprig{k}', kit.mat(['#5aa843', '#69b64f', '#4d9a3b'][k % 3]), (0.07, 0.07, 0.055),
                   at=(math.cos(a) * r, math.sin(a) * r, z), seed=40 + k, subdiv=1, lumps=2)

def far(kit):
    bark = kit.mat('#6e4a31')
    kit.cone('trunk', bark, 0.07, 0.045, 0.42, seg=6)
    kit.cone('limb1', bark, 0.035, 0.018, 0.22, seg=5, at=(0.03, 0, 0.36))
    o = kit.cone('limb2', bark, 0.03, 0.015, 0.2, seg=5, at=(-0.03, 0.01, 0.36))
    import math
    o.rotation_euler = (0.0, -0.5, 0.3)
    kit.blob('crown', kit.mat('#5aa843'), (0.32, 0.3, 0.27), at=(0, 0, 0.7), subdiv=1, jitter=0.14, seed=5)
    kit.blob('crown2', kit.mat('#4d9a3b'), (0.22, 0.2, 0.18), at=(0.17, 0.06, 0.56), subdiv=1, jitter=0.14, seed=6)
    kit.blob('crown3', kit.mat('#438d35'), (0.2, 0.19, 0.17), at=(-0.16, -0.05, 0.55), subdiv=1, jitter=0.14, seed=7)
    kit.blob('crown4', kit.mat('#69b64f'), (0.17, 0.16, 0.14), at=(0.02, -0.04, 0.9), subdiv=1, jitter=0.12, seed=8)
