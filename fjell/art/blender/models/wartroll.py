# War Troll (Orcs): a hunched green giant with long arms, a tree-trunk club, tusks and a hide loincloth in the realm's colour.
from . import _figure as f, _beast as b
def draw(kit):
    f.base(kit, r=0.25)
    sk = kit.mat('#6e9a4a'); sk2 = kit.mat('#557a38'); hide = kit.team('#d0d0d0'); bone = kit.mat('#ece2c8', rough=0.5)
    for k, s in enumerate((-1, 1)):
        f.pole(kit, f'thigh{k}', (s * 0.07, 0, 0.26), (s * 0.09, -0.02, 0.15), 0.05, sk, 0.04)
        f.pole(kit, f'shin{k}', (s * 0.09, -0.02, 0.15), (s * 0.09, 0, 0.05), 0.04, sk2, 0.035)
        kit.blob(f'foot{k}', sk2, (0.04, 0.06, 0.025), at=(s * 0.09, -0.02, 0.05), subdiv=1, jitter=0.05)
    kit.blob('belly', sk, (0.13, 0.11, 0.12), at=(0, 0, 0.32), subdiv=2 if f.HI else 1, jitter=0.03, seed=2)
    kit.blob('chest', sk, (0.15, 0.11, 0.1), at=(0, -0.03, 0.44), subdiv=2 if f.HI else 1, jitter=0.03, seed=3)
    kit.cone('loin', hide, 0.13, 0.12, 0.08, seg=b.seg(7), at=(0, 0, 0.22))
    b.head(kit, 'h', (0, -0.12, 0.5), (0.06, 0.06, 0.055), sk, snout=(0.04, 0.03, 0.03), ears=0.04, eyes='#f0d040', glow=1.0, seed=6)
    for k, s in enumerate((-1, 1)):
        kit.cone(f'tusk{k}', bone, 0.01, 0, 0.04, seg=4, at=(s * 0.025, -0.19, 0.47))
        sh = (s * 0.15, -0.02, 0.48); el = (s * 0.2, -0.06, 0.34); hand = (s * 0.19, -0.1, 0.2)
        f.pole(kit, f'arm{k}', sh, el, 0.04, sk, 0.034); f.pole(kit, f'fore{k}', el, hand, 0.034, sk, 0.03)
        kit.blob(f'hand{k}', sk2, (0.035, 0.035, 0.035), at=hand, subdiv=1, jitter=0.04)
    wood = kit.mat('#5a4030')
    f.pole(kit, 'club', (0.19, -0.1, 0.2), (0.24, -0.2, 0.55), 0.025, wood, 0.05)
    if f.HI:
        for k in range(4): kit.cone(f'nail{k}', kit.mat(f.DSTEEL, rough=0.4), 0.008, 0, 0.03, seg=4, at=(0.23 + 0.01 * (k % 2), -0.19 - 0.02 * k, 0.45 + 0.025 * k)).rotation_euler = (0, 1.2 * (1 if k % 2 else -1), 0)
        kit.blob('skullcap', bone, (0.05, 0.05, 0.03), at=(0, -0.12, 0.55), subdiv=2, jitter=0.02)
        f.pole(kit, 'strap', (-0.14, -0.08, 0.48), (0.12, -0.08, 0.3), 0.012, kit.mat(f.LEATHER))
def _detail(kit):
    """Close up: warts, a shaggy mane, iron armlets, a belt of trophies, toenails and a hide shoulder wrap."""
    if not f.HI: return
    sk2 = kit.mat('#4e6e32'); hair = kit.mat('#2a2b22'); iron = kit.mat(f.DSTEEL, rough=0.4); bone = kit.mat('#ece2c8', rough=0.5)
    import math
    for k in range(7):
        a = k * 1.3
        kit.blob(f'wart{k}', sk2, (0.01, 0.01, 0.01), at=(math.cos(a) * 0.13, -0.06 + math.sin(a) * 0.08, 0.3 + (k % 3) * 0.06), subdiv=1, jitter=0)
    for k in range(6): kit.cone(f'mane{k}', hair, 0.015, 0.0, 0.05, seg=4, at=((k - 2.5) * 0.02, -0.08, 0.55)).rotation_euler = (0.9, 0, (k - 2.5) * 0.2)
    for k, s in enumerate((-1, 1)):
        kit.cone(f'armlet{k}', iron, 0.042, 0.04, 0.025, seg=10, at=(s * 0.195, -0.08, 0.27))
        for j in range(3): kit.blob(f'nail{k}{j}', bone, (0.008, 0.008, 0.005), at=(s * 0.09 + (j - 1) * 0.015, -0.07, 0.045), subdiv=1, jitter=0)
    for k in range(4):
        a = -0.8 + k * 0.55
        kit.blob(f'trophy{k}', bone, (0.016, 0.014, 0.018), at=(math.sin(a) * 0.13, -math.cos(a) * 0.11, 0.24), subdiv=1, jitter=0.05, seed=k)
    kit.blob('wrap', kit.team('#c0c0c0'), (0.08, 0.06, 0.03), at=(-0.13, -0.02, 0.49), subdiv=1, jitter=0.15, seed=5)
_draw0 = draw
def draw(kit): _draw0(kit); _detail(kit)
make, far = b.detailed(draw)
