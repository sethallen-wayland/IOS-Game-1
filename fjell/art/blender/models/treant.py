# Treant (Elves): a walking tree, a bark body on root legs, branch arms and a crown of leaves, with glowing eyes.
import math
from . import _figure as f, _beast as b
def draw(kit):
    f.base(kit, r=0.24)
    bark = kit.mat('#6a4a30'); bark2 = kit.mat('#4e3624'); leaf = kit.mat('#4a8a3a'); leaf2 = kit.mat('#6aa84a')
    for k, s in enumerate((-1, 1)):
        f.pole(kit, f'leg{k}', (s * 0.05, 0, 0.26), (s * 0.08, -0.01, 0.04), 0.04, bark, 0.05)
        for j in range(3 if f.HI else 1):
            a = j * 2.1 + s
            f.pole(kit, f'root{k}{j}', (s * 0.08, -0.01, 0.06), (s * 0.08 + math.cos(a) * 0.08, math.sin(a) * 0.08, 0.035), 0.018, bark2, 0.006)
    kit.cone('trunk', bark, 0.09, 0.07, 0.32, seg=b.seg(7), at=(0, 0, 0.24), jitter=0.01, seed=3)
    for k, s in enumerate((-1, 1)):
        el = (s * 0.17, -0.03, 0.42); hand = (s * 0.2, -0.08, 0.3)
        f.pole(kit, f'arm{k}', (s * 0.07, 0, 0.5), el, 0.03, bark, 0.022)
        f.pole(kit, f'fore{k}', el, hand, 0.022, bark, 0.014)
        for j in range(3 if f.HI else 1):
            f.pole(kit, f'twig{k}{j}', hand, (hand[0] + s * 0.02 * j, hand[1] - 0.03, hand[2] - 0.04 - 0.01 * j), 0.008, bark2, 0.002)
        kit.leaves(f'armleaf{k}', leaf2, (0.05, 0.05, 0.04), at=(el[0], el[1], el[2] + 0.04), seed=11 + k, subdiv=2 if f.HI else 1)
    eye = kit.mat('#e8f070', glow=2.0)
    for k, s in enumerate((-1, 1)): kit.blob(f'eye{k}', eye, (0.012, 0.008, 0.01), at=(s * 0.03, -0.075, 0.5), subdiv=1, jitter=0)
    kit.leaves('crown', leaf, (0.17, 0.15, 0.13), at=(0, 0.01, 0.66), seed=5, subdiv=2 if f.HI else 1, lumps=6 if f.HI else 4)
    if f.HI:
        kit.leaves('crown2', leaf2, (0.1, 0.09, 0.08), at=(0.06, -0.05, 0.74), seed=6, subdiv=2)
        kit.box('sash', kit.team(), (0.2, 0.19, 0.03), at=(0, 0, 0.36))
    else:
        kit.box('sash', kit.team(), (0.19, 0.18, 0.04), at=(0, 0, 0.36))
def _detail(kit):
    """Close up: bark ridges, knots, moss, mushrooms on the roots, more leaf clusters and hanging vines."""
    import math
    if not f.HI: return
    bark2 = kit.mat('#4e3624'); moss = kit.mat('#6a8a3a'); cap = kit.mat('#c0503a'); stem = kit.mat('#efe6d0'); vine = kit.mat('#3e7a32')
    for k in range(10):
        a = k / 10 * math.tau
        f.pole(kit, f'ridge{k}', (math.cos(a) * 0.088, math.sin(a) * 0.088, 0.26), (math.cos(a + 0.2) * 0.07, math.sin(a + 0.2) * 0.07, 0.55), 0.008, bark2, 0.005)
    for k, (a, z) in enumerate(((0.4, 0.33), (2.6, 0.45), (4.4, 0.38))):
        kit.blob(f'knot{k}', bark2, (0.018, 0.012, 0.022), at=(math.cos(a) * 0.085, math.sin(a) * 0.085, z), subdiv=1, jitter=0.1, seed=k)
    for k, a in enumerate((1.2, 3.3, 5.2)):
        kit.blob(f'moss{k}', moss, (0.04, 0.03, 0.02), at=(math.cos(a) * 0.08, math.sin(a) * 0.08, 0.27 + 0.05 * k), subdiv=1, jitter=0.25, seed=20 + k)
    for k, (x, y) in enumerate(((0.12, -0.06), (-0.13, 0.05), (0.04, 0.14))):
        kit.cone(f'mstem{k}', stem, 0.006, 0.005, 0.025, seg=6, at=(x, y, 0.035))
        kit.blob(f'mcap{k}', cap, (0.016, 0.016, 0.008), at=(x, y, 0.06), subdiv=1, jitter=0)
    for k in range(4):
        a = k / 4 * math.tau + 0.5
        kit.leaves(f'crown_s{k}', kit.mat('#5a9a44'), (0.07, 0.07, 0.06), at=(math.cos(a) * 0.14, math.sin(a) * 0.12, 0.62), seed=30 + k, subdiv=2)
    for k in range(5):
        a = k / 5 * math.tau
        top = (math.cos(a) * 0.15, math.sin(a) * 0.13, 0.58)
        f.pole(kit, f'vine{k}', top, (top[0] * 1.05, top[1] * 1.05, 0.44 - 0.02 * k), 0.004, vine, 0.003)
_draw0 = draw
def draw(kit): _draw0(kit); _detail(kit)
make, far = b.detailed(draw)
