# A fir: a bare trunk with a flared foot under tiers of needles. Close up, each tier is a star of drooping boughs, turned
# against the one below, with snow or darker needles underneath; far off, the plain five-tier cone (far()).
# About 1.1 tall; the map scales each tree a little up or down.
import math

def make(kit, snow=False):
    bark = kit.mat('#6b4630'); dbark = kit.mat('#4f3322')
    kit.cone('trunk', bark, 0.05, 0.03, 0.5, seg=8)
    for k in range(5):   # roots spreading at the foot
        a = k / 5 * math.tau + 0.3
        r = kit.cone(f'root{k}', dbark, 0.028, 0.0, 0.11, seg=4, at=(math.cos(a) * 0.03, math.sin(a) * 0.03, 0))
        r.rotation_euler = (math.sin(a) * 1.1, -math.cos(a) * 1.1, 0)
    greens = ['#1c5433', '#215c38', '#27663f', '#2d7046', '#347a4d', '#3c8454', '#458e5c']
    n = len(greens)
    for k in range(n):
        f = k / (n - 1)
        z = 0.17 + f * 0.6; h = 0.26 - f * 0.06; r0 = 0.4 - f * 0.3; r1 = r0 * 0.35
        seg = 12 - k // 2
        kit.spiky(f'tier{k}', kit.mat(greens[k]), r0, r1, h, seg=seg, at=(0, 0, z), rot=k * 0.9, inner=0.78, droop=0.05 - f * 0.02,
                  seed=k + 3, jitter=0.1)
        # a second, smaller ring of boughs just above, turned half a bough, so the tier reads as layered needles
        kit.spiky(f'tierb{k}', kit.mat(kit.shade(greens[k], 0.06)), r0 * 0.8, r1 * 0.9, h * 0.8, seg=seg, at=(0, 0, z + h * 0.35),
                  rot=k * 0.9 + math.pi / seg, inner=0.75, droop=0.035, seed=k + 30, jitter=0.1)
        if snow:
            kit.spiky(f'snow{k}', kit.mat('#eef4f8', rough=0.6), r0 * 0.92, r1 * 1.1, h * 0.6, seg=seg, at=(0, 0, z + h * 0.5),
                      rot=k * 0.9, inner=0.7, droop=0.03, seed=k + 9, jitter=0.1)
    kit.cone('tip', kit.mat(greens[-1] if not snow else '#eef4f8'), 0.06, 0.0, 0.2, seg=6, at=(0, 0, 0.9))
    if snow:
        kit.cone('foot', kit.mat('#e6eef3', rough=0.6), 0.2, 0.12, 0.02, seg=10)

def far(kit, snow=False):
    bark = kit.mat('#6b4630')
    tiers = [  # (bottom, height, radius at the bottom, radius at the top, colour)
        (0.20, 0.30, 0.36, 0.15, '#1f5a36'),
        (0.36, 0.28, 0.31, 0.12, '#276640'),
        (0.52, 0.26, 0.25, 0.09, '#30734a'),
        (0.67, 0.24, 0.18, 0.05, '#3a8052'),
        (0.82, 0.28, 0.11, 0.0, '#468c5a'),
    ]
    kit.cone('trunk', bark, 0.06, 0.035, 0.36, seg=6)
    for k, (z, h, r0, r1, col) in enumerate(tiers):
        kit.cone(f'tier{k}', kit.mat(col), r0, r1, h, seg=8, at=(0, 0, z - 0.03), rot=k * 0.4, jitter=0.035, seed=k + 3)
        if snow:
            f = 0.45
            kit.cone(f'snow{k}', kit.mat('#eef4f8', rough=0.6), (r0 + (r1 - r0) * f) * 1.06, r1 * 1.06, h * (1 - f), seg=8,
                     at=(0, 0, z - 0.03 + h * f), rot=k * 0.4, jitter=0.0, seed=k + 9)
