# Grain: three sheaves of wheat, bound at the waist.
from . import _res as r
def make(kit):
    for k, (x, y) in enumerate(((-0.12, -0.04), (0.1, 0.06), (0.02, -0.16))):
        kit.cone(f'st{k}', kit.mat('#e3c35c'), 0.075, 0.04, 0.17, seg=6, at=(x, y, 0))
        kit.cone(f'ear{k}', kit.mat('#f0d878'), 0.04, 0.085, 0.09, seg=6, at=(x, y, 0.17))
        kit.cone(f'band{k}', kit.mat('#a8744a'), 0.048, 0.048, 0.03, seg=6, at=(x, y, 0.15))
