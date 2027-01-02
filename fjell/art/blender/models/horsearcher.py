# Horse Archer: a rider turned in the saddle drawing a short recurve bow, a quiver at the hip and a pointed cap; a light
# saddle cloth.
from . import _figure as f, _arms as a
def draw(kit):
    def rider(seat):
        z0 = seat - 0.13
        top = f.person(kit, tag='r', at=(0, 0.01, z0), scale=0.88, armour='#8a6a3a', hood='#7a4a2a', hands=[(-0.02, -0.16, seat + 0.15), (0.06, -0.04, seat + 0.15)])
        a.bow(kit, 'b', -0.02, -0.17, seat + 0.02, seat + 0.28, bend=0.035)
        kit.cone('quiver', kit.mat(f.LEATHER), 0.025, 0.025, 0.12, seg=8 if f.HI else 5, at=(0.1, 0.05, seat - 0.04)).rotation_euler = (0.4, 0, 0)
        if f.HI:
            for k in range(4):
                kit.spiky(f'fl{k}', kit.mat(['#e8e0d0', '#c04030'][k % 2]), 0.01, 0.0, 0.02, seg=3, at=(0.1 + (k - 1.5) * 0.008, 0.1, seat + 0.08), inner=0.2)
        a.legs_astride(kit, seat, '#5a4530')
    a.mounted(kit, rider)
make, far = f.detailed(draw)
RACED = True
