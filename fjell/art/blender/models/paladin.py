# Paladin: a holy knight in bright plate with a gold-trimmed white tabard and a soft halo, a great warhammer raised, on a
# mount in a white and gold caparison; a banner in the realm's colour.
from . import _figure as f, _arms as a
def draw(kit):
    def rider(seat):
        z0 = seat - 0.13
        top = f.person(kit, tag='r', at=(0, 0.01, z0), scale=0.92, armour=f.STEEL, legs=f.STEEL, helm=f.STEEL, pauldrons='#e0b840', tunic=None, hands=[(0.1, -0.04, seat + 0.25), (-0.07, -0.06, seat + 0.05)])
        a.hammer(kit, 'h', (0.1, -0.04, seat + 0.05), (0.11, -0.05, top + 0.22), w=0.08)
        kit.cone('halo', kit.mat('#ffe9a0', glow=1.2), 0.06, 0.06, 0.006, seg=16 if f.HI else 8, at=(0, 0.03, top + 0.16)).rotation_euler = (0.3, 0, 0)
        kit.banner('flag', (-0.08, 0.1, seat + 0.0), pole_h=0.34, size=0.08)
        a.legs_astride(kit, seat, f.STEEL)
    a.mounted(kit, rider, barding='white')
make, far = f.detailed(draw)
RACED = True
