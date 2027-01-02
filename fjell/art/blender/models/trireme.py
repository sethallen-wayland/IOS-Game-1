# Trireme: a slim ranged warship with three banks of oars, a bronze ram, an eye painted on the bow, archers on deck and a
# pale sail with a band in the realm's colour.
from . import _figure as f, _ship as s
def draw(kit):
    L, W, H = 0.44, 0.1, 0.12
    s.hull(kit, 'h', L, W, H, wood='#9a6a40', rise=0.04, stern=0.1, ram='#b07a3a')
    s.mast(kit, 'm', 0.02, H, 0.36, 0.28, 0.2, sail='#ece6d8')
    kit.box('sailband', kit.team(), (0.012, 0.29, 0.05), at=(0.03, 0, H + 0.2)).rotation_euler = (0, 0, -0.75)
    s.oars(kit, 'o', L, W, H, 5, banks=3 if f.HI else 2)
    for side in (-1, 1): kit.blob(f'eye{side}', kit.mat('#f0ece0'), (0.02, 0.004, 0.012), at=(L * 0.82, side * W * 0.35, H * 0.75), subdiv=1, jitter=0)
    f.pole(kit, 'sternpost', (-L * 0.95, 0, H + 0.08), (-L * 1.02, 0, H + 0.2), 0.012, kit.mat('#c9a66b'), 0.005)
    if f.HI:
        for side in (-1, 1): kit.blob(f'pupil{side}', kit.mat('#1a1410'), (0.008, 0.005, 0.008), at=(L * 0.83, side * (W * 0.35 + 0.003), H * 0.75), subdiv=1, jitter=0)
        for k, x in enumerate((-0.15, 0.12)):
            f.person(kit, tag=f'arch{k}', at=(x, 0, H - 0.02), scale=0.42, hood='#4f6b3a', armour='#4f8f4a')
        kit.box('rail', kit.mat('#c9a66b'), (2 * L * 0.9, 2 * W * 0.9, 0.01), at=(-0.03, 0, H))
make, far = f.detailed(draw)
RACED = True
