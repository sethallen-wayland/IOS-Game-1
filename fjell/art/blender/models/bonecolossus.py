# Bone Colossus (Barrowed): a towering giant of stacked bones, a ribcage glowing green within, skull head and bone club.
from . import _figure as f, _beast as b
def draw(kit):
    f.base(kit, r=0.25)
    bone = kit.mat('#ddd6c0', rough=0.6); bone2 = kit.mat('#b8ae94', rough=0.7); ghost = kit.mat('#70f0a0', glow=2.5)
    for k, s in enumerate((-1, 1)):
        f.pole(kit, f'femur{k}', (s * 0.06, 0, 0.27), (s * 0.08, -0.02, 0.15), 0.02, bone)
        f.pole(kit, f'tibia{k}', (s * 0.08, -0.02, 0.15), (s * 0.08, 0, 0.05), 0.018, bone)
        kit.blob(f'knee{k}', bone2, (0.03, 0.03, 0.03), at=(s * 0.08, -0.02, 0.15), subdiv=1, jitter=0.05)
        kit.blob(f'foot{k}', bone2, (0.035, 0.055, 0.02), at=(s * 0.08, -0.02, 0.045), subdiv=1, jitter=0.05)
    kit.blob('pelvis', bone2, (0.09, 0.06, 0.04), at=(0, 0, 0.28), subdiv=1, jitter=0.05)
    f.pole(kit, 'spine', (0, 0.02, 0.28), (0, 0.02, 0.52), 0.02, bone2)
    kit.blob('core', ghost, (0.05, 0.04, 0.06), at=(0, 0, 0.42), subdiv=1, jitter=0.1)
    for j in range(5 if f.HI else 3):
        z = 0.35 + j * (0.15 / (4 if f.HI else 2)); w = 0.11 - abs(j - 2) * 0.01
        kit.cone(f'rib{j}', bone, w, w, 0.012, seg=b.seg(8), at=(0, 0, z))
    for k, s in enumerate((-1, 1)):
        sh = (s * 0.13, 0, 0.51); el = (s * 0.17, -0.04, 0.38); hand = (s * 0.17, -0.08, 0.26)
        kit.blob(f'shoulder{k}', bone2, (0.04, 0.04, 0.035), at=sh, subdiv=1, jitter=0.05)
        f.pole(kit, f'hum{k}', sh, el, 0.018, bone); f.pole(kit, f'rad{k}', el, hand, 0.015, bone)
    kit.box('tabard', kit.team(), (0.1, 0.02, 0.12), at=(0, -0.06, 0.25))
    kit.blob('skull', bone, (0.05, 0.055, 0.055), at=(0, -0.02, 0.6), subdiv=2 if f.HI else 1, jitter=0.02)
    kit.blob('jaw', bone2, (0.035, 0.035, 0.02), at=(0, -0.05, 0.56), subdiv=1, jitter=0.02)
    for k, s in enumerate((-1, 1)): kit.blob(f'eye{k}', ghost, (0.012, 0.006, 0.012), at=(s * 0.02, -0.07, 0.61), subdiv=1, jitter=0)
    f.pole(kit, 'club', (0.17, -0.08, 0.26), (0.2, -0.2, 0.55), 0.018, bone, 0.035)
    if f.HI:
        kit.blob('clubknob', bone2, (0.045, 0.045, 0.045), at=(0.2, -0.2, 0.56), subdiv=2, jitter=0.15, seed=3)
        for k in range(3): kit.cone(f'horn{k}', bone2, 0.01, 0, 0.05, seg=4, at=((k - 1) * 0.03, 0, 0.64)).rotation_euler = (0.2, (k - 1) * 0.4, 0)
def _detail(kit):
    """Close up: vertebrae down the spine, finger bones, a shield of a great skull, cracked bone plates and grave dust."""
    if not f.HI: return
    bone = kit.mat('#ddd6c0', rough=0.6); bone2 = kit.mat('#b8ae94', rough=0.7); ghost = kit.mat('#70f0a0', glow=2.0)
    for k in range(7): kit.blob(f'vert{k}', bone2, (0.018, 0.016, 0.012), at=(0, 0.04, 0.29 + k * 0.034), subdiv=1, jitter=0)
    for k, s in enumerate((-1, 1)):
        for j in range(3): f.pole(kit, f'finger{k}{j}', (s * 0.17, -0.08, 0.26), (s * (0.16 + (j - 1) * 0.012), -0.1, 0.22), 0.004, bone)
    kit.blob('shieldskull', bone, (0.06, 0.025, 0.07), at=(-0.2, -0.1, 0.33), subdiv=2, jitter=0.03)
    for k, x in enumerate((-0.22, -0.18)): kit.blob(f'socket{k}', ghost, (0.01, 0.005, 0.012), at=(x, -0.125, 0.35), subdiv=1, jitter=0)
    for k in range(4): kit.blob(f'dust{k}', kit.mat('#8a8070'), (0.03, 0.025, 0.008), at=(-0.1 + k * 0.07, 0.08 - (k % 2) * 0.12, 0.035), subdiv=1, jitter=0.3, seed=k)
_draw0 = draw
def draw(kit): _draw0(kit); _detail(kit)
make, far = b.detailed(draw)
