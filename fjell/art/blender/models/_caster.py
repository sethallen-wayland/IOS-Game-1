# The casters of the four schools (and the Archmage and Sage): one robed figure, each in its school's robe and colours,
# with its own headwear and focus. The race's build and features still apply, and a sash and mantle in the realm's colour.
import math
from . import _figure as f, _arms as a

def caster(kit, school, trim, glow, head=None, beard=None, hands=None, scale=1.0):
    """`school` is the school's own colour: the robe itself is the race's (as the Battlemage's is), and the school shows in a
    long stole down the front, the trim, the headwear and the glow of what it holds."""
    from .mage import ROBES
    robe = ROBES.get(f.RACE, ROBES[None])
    f.base(kit, r=0.2 * max(1.0, scale))
    T = 0.33 * scale
    kw = dict(robe=True, tunic=robe, trim=trim, scale=scale, hands=hands or [(0.12, -0.035, T - 0.08), (-0.09, -0.06, T - 0.14)])
    if head == 'hat': kw['hat'] = kit.shade(school, -0.2)
    elif head == 'hood': kw['hood'] = kit.shade(school, -0.1)
    elif head == 'hood_dark': kw['hood'] = kit.shade(school, -0.4)
    if beard and f.HI: kw['beard'] = beard
    if not f.HI and 'hat' in kw: kw['hood'] = kw.pop('hat')
    top = f.person(kit, **kw)
    st = kit.mat(school)
    for k, side in enumerate((-1, 1)):   # the stole in the school's colour, hanging from the shoulders down the front
        kit.box(f'stole{k}', st, (0.026 * scale, 0.008 * scale, 0.23 * scale), at=(side * 0.03 * scale, -0.113 * scale, 0.05 * scale + 0.03)).rotation_euler = (-0.14, 0, 0)
        if f.HI: kit.box(f'stoleend{k}', kit.mat(trim), (0.028 * scale, 0.009 * scale, 0.014 * scale), at=(side * 0.03 * scale, -0.114 * scale, 0.045 * scale + 0.03)).rotation_euler = (-0.14, 0, 0)
    return top, T
