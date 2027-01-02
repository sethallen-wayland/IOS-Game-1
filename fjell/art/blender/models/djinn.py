# Djinn (Ashari): a spirit of the desert wind, a broad bare torso over a whirling smoke tail, arms crossed, a jewelled turban.
from . import _figure as f, _beast as b
def draw(kit):
    f.base(kit, r=0.22)
    sk = kit.mat('#6a8ad8'); sk2 = kit.mat('#4a6ab8'); smoke = kit.mat('#a8c0f0', glow=0.4); gold = kit.mat('#e6c38a', rough=0.35)
    n = 6 if f.HI else 3
    for k in range(n):
        t = k / n
        kit.cone(f'swirl{k}', smoke, 0.02 + 0.06 * t, 0.03 + 0.06 * t, 0.36 / n + 0.01, seg=b.seg(7), at=(0.03 * (k % 2 - 0.5), 0, 0.04 + 0.36 * t), rot=k * 0.6)
    kit.blob('waist', kit.team(), (0.09, 0.07, 0.04), at=(0, 0, 0.4), subdiv=1, jitter=0)
    kit.blob('torso', sk, (0.1, 0.07, 0.09), at=(0, 0, 0.48), subdiv=2 if f.HI else 1, jitter=0.02)
    f.pole(kit, 'neck', (0, 0, 0.55), (0, -0.01, 0.6), 0.025, sk)
    kit.blob('head', sk, (0.04, 0.045, 0.05), at=(0, -0.01, 0.63), subdiv=2 if f.HI else 1, jitter=0.01)
    kit.blob('turban', kit.mat('#e6d2b0'), (0.05, 0.05, 0.035), at=(0, 0, 0.68), subdiv=2 if f.HI else 1, jitter=0.05)
    kit.blob('jewel', kit.mat('#e0406a', glow=1.2), (0.012, 0.008, 0.014), at=(0, -0.05, 0.69), subdiv=1, jitter=0)
    eye = kit.mat('#fff0a0', glow=2.0)
    for k, s in enumerate((-1, 1)):
        kit.blob(f'eye{k}', eye, (0.008, 0.005, 0.006), at=(s * 0.016, -0.05, 0.635), subdiv=1, jitter=0)
        sh = (s * 0.11, 0, 0.53); el = (s * 0.13, -0.06, 0.45)
        f.pole(kit, f'arm{k}', sh, el, 0.025, sk, 0.02)
        f.pole(kit, f'fore{k}', el, (-s * 0.04, -0.08, 0.47), 0.02, sk2, 0.017)
        kit.cone(f'cuff{k}', gold, 0.024, 0.024, 0.02, seg=8, at=(s * 0.02, -0.075, 0.46)).rotation_euler = (0, 1.57, 0)
    if f.HI:
        kit.cone('earring', gold, 0.008, 0.008, 0.004, seg=8, at=(0.04, -0.01, 0.61))
        for k in range(3): kit.blob(f'wisp{k}', smoke, (0.03, 0.03, 0.02), at=(0.08 * (k - 1), 0.05, 0.08 + k * 0.08), subdiv=1, jitter=0.3, seed=k)
def _detail(kit):
    """Close up: an open vest in the realm's colour, a sash with trailing ends, a beard tuft, rings of gold and more smoke."""
    if not f.HI: return
    gold = kit.mat('#e6c38a', rough=0.35); smoke = kit.mat('#c8d8f8', glow=0.4)
    for k, s in enumerate((-1, 1)):
        kit.box(f'vest{k}', kit.team(), (0.045, 0.02, 0.12), at=(s * 0.07, -0.02, 0.42))
        kit.box(f'vesttrim{k}', gold, (0.006, 0.022, 0.12), at=(s * 0.048, -0.025, 0.42))
        f.pole(kit, f'sashend{k}', (s * 0.03, -0.06, 0.4), (s * 0.06, -0.08, 0.32), 0.008, kit.team('#b0b0b0'), 0.004)
    kit.cone('beard', kit.mat('#2a2848'), 0.015, 0.0, 0.04, seg=6, at=(0, -0.045, 0.6)).rotation_euler = (3.0, 0, 0)
    for k in range(4): kit.cone(f'ring{k}', gold, 0.03 - k * 0.004, 0.03 - k * 0.004, 0.004, seg=10, at=(0, 0, 0.1 + k * 0.08))
    for k in range(4): kit.blob(f'puff{k}', smoke, (0.025, 0.025, 0.02), at=(0.06 * ((k % 2) * 2 - 1), -0.04, 0.12 + k * 0.07), subdiv=1, jitter=0.3, seed=10 + k)
_draw0 = draw
def draw(kit): _draw0(kit); _detail(kit)
make, far = b.detailed(draw)
