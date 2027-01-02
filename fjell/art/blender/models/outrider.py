# Outrider: light cavalry, a bareheaded rider in a long scarf in the realm's colour, a bundle of javelins at the saddle and
# one raised to throw; a lean mount with no armour.
from . import _figure as f, _arms as a
def draw(kit):
    def rider(seat):
        z0 = seat - 0.13
        top = f.person(kit, tag='r', at=(0, 0.01, z0), scale=0.88, armour=f.LEATHER, tabard=False, hands=[(0.1, 0.04, seat + 0.24), (-0.05, -0.1, seat + 0.03)])
        f.pole(kit, 'jav', (0.1, 0.12, seat + 0.22), (0.1, -0.16, seat + 0.3), 0.007, kit.mat(f.WOOD))
        kit.cone('javtip', kit.mat(f.STEEL), 0.01, 0.0, 0.04, seg=4, at=(0.1, -0.16, seat + 0.3)).rotation_euler = (1.3, 0, 0)
        kit.box('scarf', kit.team(), (0.03, 0.14, 0.012), at=(0, 0.1, top + 0.0)).rotation_euler = (-0.5, 0, 0)
        for k in range(4 if f.HI else 2):
            f.pole(kit, f'bundle{k}', (-0.1 + k * 0.006, 0.12, seat - 0.05), (-0.1 + k * 0.006, -0.08, seat + 0.05), 0.005, kit.mat(f.WOOD))
        a.legs_astride(kit, seat, f.LEATHER)
    a.mounted(kit, rider)
make, far = f.detailed(draw)
RACED = True
