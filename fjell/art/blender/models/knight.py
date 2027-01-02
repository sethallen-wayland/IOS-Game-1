# Knight: a rider in plate with a flat-topped great helm and a kite shield, a lance raised with a pennant, on a mount in a
# long caparison in the realm's colour.
from . import _figure as f, _arms as a
def draw(kit):
    def rider(seat):
        z0 = seat - 0.13
        top = f.person(kit, tag='r', at=(0, 0.01, z0), scale=0.9, armour=f.STEEL, legs=f.STEEL, helm=f.STEEL, hands=[(0.1, -0.02, seat + 0.05), (-0.08, -0.06, seat + 0.1)])
        kit.cone('greathelm', kit.mat(f.STEEL, rough=0.3), 0.055, 0.055, 0.09, seg=12 if f.HI else 6, at=(0, 0.01, top + 0.03))
        f.shield(kit, (-0.11, -0.05, seat + 0.1), r=0.07, round_=False)
        f.pole(kit, 'lance', (0.1, 0.02, seat), (0.12, -0.12, top + 0.32), 0.011, kit.mat('#e8dcc0'))
        kit.cone('vamplate', kit.mat(f.STEEL), 0.03, 0.01, 0.04, seg=8, at=(0.1, 0.0, seat + 0.06))
        kit.spiky('tip', kit.mat(f.STEEL, rough=0.3), 0.018, 0.0, 0.05, seg=2 if f.HI else 4, at=(0.12, -0.12, top + 0.32), inner=0.35)
        kit.box('pennant', kit.team(), (0.004, 0.08, 0.04), at=(0.12, -0.08, top + 0.26))
        if f.HI:
            kit.box('slit', kit.mat('#1a1a20'), (0.06, 0.01, 0.008), at=(0, -0.045, top + 0.08))
            a.legs_astride(kit, seat, f.STEEL)
    a.mounted(kit, rider, barding='cloth')
make, far = f.detailed(draw)
RACED = True
