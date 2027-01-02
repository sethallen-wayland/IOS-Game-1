# Man-of-war: a tall three-masted ship of the line, two rows of gunports down each side, a high stern castle with
# windows, square sails in the realm's colour and a long pennant.
from . import _figure as f, _ship as s
def draw(kit):
    L, W, H = 0.5, 0.15, 0.17
    s.hull(kit, 'h', L, W, H, wood='#5a3a22', rise=0.06, stern=0.08)
    kit.box('band', kit.mat('#d8b860'), (2 * L * 0.8, 2 * W * 0.86, 0.01), at=(-0.06, 0, H * 0.7))
    for k, (x, h, sw) in enumerate(((0.2, 0.44, 0.24), (0.0, 0.52, 0.3), (-0.22, 0.4, 0.22))):
        top = s.mast(kit, f'm{k}', x, H, h, sw, 0.16, yaw=0.6)
        if f.HI: kit.box(f'top{k}', kit.team('#e0e0e0'), (0.01, sw * 0.8, 0.1), at=(x + 0.01, 0, top - 0.02 + 0.0)).rotation_euler = (0, 0, -0.6)
    kit.box('stern', kit.mat('#6e4a2c'), (0.18, 2 * W * 0.85, 0.12), at=(-L * 0.78, 0, H))
    kit.box('pennant', kit.team(), (0.12, 0.004, 0.02), at=(0.06, 0, H + 0.53))
    s.ports(kit, 'p', L, W, H, 6, rows=2 if f.HI else 1)
    f.pole(kit, 'bowsprit', (L * 1.05, 0, H + 0.06), (L * 1.35, 0, H + 0.18), 0.01, kit.mat('#5e3f2a'))
    if f.HI:
        for k in range(4): kit.box(f'win{k}', kit.mat('#ffd070', glow=0.4), (0.006, 0.02, 0.025), at=(-L * 0.87 - 0.003, -0.06 + k * 0.04, H + 0.06))
        kit.box('sternrail', kit.mat('#4a2e1a'), (0.19, 2 * W * 0.87, 0.01), at=(-L * 0.78, 0, H + 0.12))
        for k in range(2): f.pole(kit, f'stay{k}', (0.0, 0, H + 0.52), ((0.5 if k == 0 else -0.45) * L * 1.2, 0, H + 0.08), 0.003, kit.mat('#c8b080'))
        kit.blob('figure', kit.mat('#d8b860'), (0.03, 0.02, 0.04), at=(L * 1.1, 0, H + 0.04), subdiv=1, jitter=0.1)
make, far = f.detailed(draw)
RACED = True
