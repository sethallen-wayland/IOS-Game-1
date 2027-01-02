# Cave Spider (Dark elves): a great black spider, eight jointed legs, a swollen abdomen marked in the realm's colour and pale eyes.
import math
from . import _figure as f, _beast as b
def draw(kit):
    f.base(kit, r=0.28)
    ch = kit.mat('#2a2430', rough=0.5); ch2 = kit.mat('#1a161e', rough=0.4)
    kit.blob('abdomen', ch, (0.13, 0.16, 0.11), at=(0, 0.12, 0.2), subdiv=2 if f.HI else 1, jitter=0.02, seed=3)
    kit.blob('mark', kit.team(), (0.06, 0.09, 0.02), at=(0, 0.12, 0.305), subdiv=1, jitter=0)
    kit.blob('thorax', ch, (0.08, 0.09, 0.06), at=(0, -0.05, 0.16), subdiv=2 if f.HI else 1, jitter=0.02, seed=4)
    kit.blob('head', ch2, (0.05, 0.05, 0.045), at=(0, -0.14, 0.15), subdiv=1, jitter=0.02, seed=5)
    eye = kit.mat('#d8c8f0', glow=1.5)
    for k, (x, z) in enumerate(((-0.02, 0.17), (0.02, 0.17), (-0.035, 0.16), (0.035, 0.16)) if f.HI else ((-0.02, 0.17), (0.02, 0.17))):
        kit.blob(f'eye{k}', eye, (0.009, 0.007, 0.009), at=(x, -0.185, z), subdiv=1, jitter=0)
    for k, s in enumerate((-1, 1)):
        kit.cone(f'fang{k}', kit.mat('#d8d0c0'), 0.008, 0, 0.035, seg=4, at=(s * 0.015, -0.185, 0.14)).rotation_euler = (3.0, 0, 0)
        for j in range(4):
            a = -0.9 + j * 0.55
            root = (s * 0.05, -0.08 + j * 0.03, 0.17)
            knee = (s * (0.15 + 0.02 * math.cos(a)), root[1] + math.sin(a) * 0.12, 0.27)
            foot = (s * (0.25 + 0.02 * math.cos(a)), root[1] + math.sin(a) * 0.22, 0.04)
            f.pole(kit, f'lu{k}{j}', root, knee, 0.014, ch, 0.011)
            f.pole(kit, f'll{k}{j}', knee, foot, 0.011, ch2, 0.004)
    if f.HI:
        for k in range(6): f.pole(kit, f'hair{k}', (0, 0.05 + k * 0.03, 0.3 - abs(k - 2.5) * 0.01), ((k % 2 - 0.5) * 0.04, 0.05 + k * 0.03, 0.33), 0.003, ch2)
def _detail(kit):
    """Close up: knee joints, bristles on the legs, chelicerae, a pattern of pale spots and silk threads on the base."""
    import math
    if not f.HI: return
    ch2 = kit.mat('#1a161e', rough=0.4); pale = kit.mat('#c8c0d8'); silk = kit.mat('#e8e6f0')
    for k, s in enumerate((-1, 1)):
        for j in range(4):
            a = -0.9 + j * 0.55
            knee = (s * (0.15 + 0.02 * math.cos(a)), -0.08 + j * 0.03 + math.sin(a) * 0.12, 0.27)
            kit.blob(f'knee{k}{j}', ch2, (0.016, 0.016, 0.016), at=knee, subdiv=1, jitter=0)
            for q in range(2): f.pole(kit, f'bristle{k}{j}{q}', knee, (knee[0] + s * 0.02, knee[1] + (q - 0.5) * 0.02, knee[2] + 0.025), 0.002, ch2)
    for k in range(5):
        kit.blob(f'spot{k}', pale, (0.01, 0.012, 0.004), at=((k % 2 - 0.5) * 0.06, 0.04 + k * 0.035, 0.3 - abs(k - 2) * 0.012), subdiv=1, jitter=0)
    for k in range(4):
        a = k / 4 * math.tau + 0.4
        f.pole(kit, f'silk{k}', (0, 0.12, 0.12), (math.cos(a) * 0.26, math.sin(a) * 0.26, 0.035), 0.0015, silk)
_draw0 = draw
def draw(kit): _draw0(kit); _detail(kit)
make, far = b.detailed(draw)
