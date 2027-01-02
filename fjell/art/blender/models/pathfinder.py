# Pathfinder (hero): a wide-brimmed hat with a feather, a long travelling coat, a longbow in one hand and a lit lantern
# held up in the other; close up, a rolled map, a rope coil and a satchel.
from . import _figure as f, _arms as a
def draw(kit):
    f.base(kit, r=0.22)
    T = 0.34
    top = f.person(kit, armour='#6a5a40', tabard=False, cloak='team', hat='#4a3a2a', hands=[(0.13, -0.03, T + 0.04), (-0.12, -0.04, T - 0.14)])
    a.bow(kit, 'b', -0.12, -0.04, T - 0.34, T + 0.06)
    kit.box('lantern', kit.mat('#2a2420'), (0.03, 0.03, 0.045), at=(0.13, -0.03, T - 0.01))
    kit.blob('flame', kit.mat('#ffd070', glow=1.5), (0.013, 0.013, 0.018), at=(0.13, -0.03, T + 0.0), subdiv=1, jitter=0)
    if f.HI:
        kit.blob('feather', kit.team(), (0.008, 0.02, 0.06), at=(0.05, 0.02, top + 0.16), subdiv=1, jitter=0).rotation_euler = (0.5, 0.4, 0)
        f.pole(kit, 'map', (-0.07, 0.07, top - 0.08), (0.07, 0.07, top - 0.05), 0.015, kit.mat('#e8dcb8'))
        kit.cone('rope', kit.mat('#c8b080'), 0.035, 0.035, 0.02, seg=12, at=(0.09, -0.01, 0.13)).rotation_euler = (1.4, 0, 0.3)
        kit.box('satchel', kit.mat(f.LEATHER), (0.05, 0.03, 0.05), at=(-0.1, 0.0, 0.14))
make, far = f.detailed(draw)
RACED = True
