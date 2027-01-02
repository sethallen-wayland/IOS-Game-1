# The casters of the four schools (and the Archmage and Sage): one robed figure, each in its school's robe and colours,
# with its own headwear and focus. The race's build and features still apply, and a sash and mantle in the realm's colour.
import math
from . import _figure as f, _arms as a

def caster(kit, robe, trim, glow, head=None, beard=None, hands=None, scale=1.0):
    f.base(kit, r=0.2 * max(1.0, scale))
    T = 0.33 * scale
    kw = dict(robe=True, tunic=robe, trim=trim, scale=scale, hands=hands or [(0.12, -0.035, T - 0.08), (-0.09, -0.06, T - 0.14)])
    if head == 'hat': kw['hat'] = kit.shade(robe, -0.35)
    elif head == 'hood': kw['hood'] = kit.shade(robe, -0.2)
    elif head == 'hood_dark': kw['hood'] = kit.shade(robe, -0.5)
    if beard and f.HI: kw['beard'] = beard
    if not f.HI and 'hat' in kw: kw['hood'] = kw.pop('hat')
    return f.person(kit, **kw), T
