# A jungle tree: a tall, thin, slightly bent trunk on buttress roots, hung with vines, under a broad flat canopy of dark
# leaf clumps and a lower, smaller one; a few big fronds at the foot. Far off, far(). About 1.1 tall.
import math
def make(kit):
    bark = kit.mat('#7a6048'); dbark = kit.mat('#5e4836'); vine = kit.mat('#3f7a35')
    for k in range(5):
        a = k / 5 * math.tau + 0.4
        kit.rod(f'root{k}', dbark, (math.cos(a) * 0.17, math.sin(a) * 0.17, 0), (math.cos(a) * 0.02, math.sin(a) * 0.02, 0.2), 0.03, seg=4, r1=0.02)
    pts = [(0, 0, 0), (0.02, 0.01, 0.3), (0.0, 0.03, 0.6), (0.03, 0.02, 0.88)]
    for k in range(3):
        kit.rod(f'trunk{k}', bark, pts[k], pts[k + 1], 0.05 - k * 0.007, seg=7, r1=0.045 - k * 0.007)
    for k in range(3):   # vines hanging from the canopy
        a = k * 2.1 + 0.3
        kit.rod(f'vine{k}', vine, (math.cos(a) * 0.05, math.sin(a) * 0.05, 0.86), (math.cos(a) * 0.08, math.sin(a) * 0.07, 0.3 + k * 0.08), 0.008, seg=3)
    canopy = [((0.02, 0, 0.92), (0.3, 0.28, 0.11), '#2f6e34'), ((0.25, 0.08, 0.88), (0.2, 0.18, 0.08), '#2a6630'),
              ((-0.22, -0.06, 0.9), (0.2, 0.19, 0.08), '#2b6831'), ((0.0, 0.23, 0.89), (0.18, 0.16, 0.08), '#316f36'),
              ((0.05, -0.22, 0.9), (0.18, 0.16, 0.08), '#2c6a32'), ((-0.04, 0.03, 1.02), (0.22, 0.2, 0.08), '#3b7d3c'),
              ((0.12, -0.06, 0.68), (0.18, 0.16, 0.07), '#275f2d'), ((-0.1, 0.08, 0.62), (0.13, 0.12, 0.05), '#24592a')]
    for k, (c, s, col) in enumerate(canopy):
        kit.leaves(f'leaf{k}', kit.mat(col), s, at=c, seed=11 + k, subdiv=2, lumps=4)
    for k in range(5):   # broad fronds at the foot
        a = k / 5 * math.tau + 1.0
        f = kit.spiky(f'frond{k}', kit.mat('#3a7a38'), 0.09, 0.0, 0.03, seg=4, at=(math.cos(a) * 0.2, math.sin(a) * 0.2, 0.02), inner=0.4, rot=a)
        f.rotation_euler = (math.sin(a) * 0.4, -math.cos(a) * 0.4, 0)

def far(kit):
    bark = kit.mat('#7a6048')
    for k in range(4):
        import math
        a = k * math.pi / 2 + 0.4
        r = kit.cone(f'root{k}', bark, 0.05, 0.0, 0.16, seg=4, at=(math.cos(a) * 0.05, math.sin(a) * 0.05, 0))
        r.rotation_euler = (math.sin(a) * 0.5, -math.cos(a) * 0.5, 0)
    kit.cone('trunk', bark, 0.05, 0.035, 0.8, seg=6)
    kit.blob('crown', kit.mat('#2f6e34'), (0.42, 0.38, 0.16), at=(0.02, 0, 0.9), subdiv=1, jitter=0.12, seed=11)
    kit.blob('crown2', kit.mat('#3b7d3c'), (0.28, 0.26, 0.11), at=(-0.04, 0.03, 1.02), subdiv=1, jitter=0.12, seed=12)
    kit.blob('under', kit.mat('#275f2d'), (0.24, 0.22, 0.1), at=(0.12, -0.06, 0.66), subdiv=1, jitter=0.12, seed=13)
