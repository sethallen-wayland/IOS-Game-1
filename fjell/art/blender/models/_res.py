# Small signs of what the land holds (resources), each about 0.4 across, standing toward a tile's north-east corner.
import math
from . import _works as w

def crystal(kit, tag, at, h, r, col, lean=0.0, turn=0.0, glow=0.15):
    c = kit.cone(tag, kit.mat(col, rough=0.2, glow=glow), r, 0.0, h, seg=5, at=at)
    c.rotation_euler = (math.radians(lean), 0, math.radians(turn))
    return c

def beast(kit, tag, at, yaw, size, body, belly, horns=False):
    """A four-legged beast: body, neck and head, legs, a tail; horns or antlers if asked."""
    x, y = at; s = size; c, sn = math.cos(yaw), math.sin(yaw)
    def P(dx, dy, z): return (x + c * dx - sn * dy, y + sn * dx + c * dy, z)
    parts = [kit.blob(tag + 'b', kit.mat(body), (0.22 * s, 0.09 * s, 0.09 * s), at=P(0, 0, 0.2 * s), jitter=0.06, seed=len(tag))]
    parts[-1].rotation_euler = (0, 0, yaw)
    kit.blob(tag + 'u', kit.mat(belly), (0.15 * s, 0.07 * s, 0.05 * s), at=P(0, 0, 0.15 * s), jitter=0.04)
    kit.rod(tag + 'n', kit.mat(body), P(0.16 * s, 0, 0.23 * s), P(0.22 * s, 0, 0.31 * s), 0.045 * s, seg=5, r1=0.035 * s)
    hd = kit.blob(tag + 'h', kit.mat(body), (0.075 * s, 0.035 * s, 0.035 * s), at=P(0.27 * s, 0, 0.3 * s), jitter=0.04)
    hd.rotation_euler = (0, math.radians(30), yaw)
    kit.rod(tag + 'm', kit.mat(belly), P(0.19 * s, 0, 0.33 * s), P(0.12 * s, 0, 0.26 * s), 0.012 * s, seg=3)
    for k, (dx, dy) in enumerate(((0.13, 0.05), (0.13, -0.05), (-0.13, 0.05), (-0.13, -0.05))):
        kit.rod(f'{tag}l{k}', kit.mat(body), P(dx * s, dy * s, 0), P(dx * s, dy * s, 0.18 * s), 0.02 * s, seg=4)
    kit.rod(tag + 't', kit.mat(belly), P(-0.21 * s, 0, 0.23 * s), P(-0.27 * s, 0, 0.15 * s), 0.015 * s, seg=3)
    if horns:
        for k in (-1, 1):
            kit.rod(f'{tag}a{k}', kit.mat('#e8dcc0'), P(0.24 * s, k * 0.02 * s, 0.33 * s), P(0.2 * s, k * 0.09 * s, 0.45 * s), 0.008 * s, seg=3)
            kit.rod(f'{tag}b{k}', kit.mat('#e8dcc0'), P(0.215 * s, k * 0.06 * s, 0.4 * s), P(0.26 * s, k * 0.1 * s, 0.44 * s), 0.006 * s, seg=3)
