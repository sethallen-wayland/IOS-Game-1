# Less mud (Seth, 20 December 2026): the ground and the troops' materials had broad dark-brown blotches (mud, grime, stains)
# that read as mud everywhere. This pass flattens the broad blotches of a packed `<name>_ar.png` (albedo + roughness in alpha)
# while keeping its fine grain, and can move its average colour (greener forest floor and jungle earth, cleaner cloth).
# The blur is done in the frequency domain, which wraps, so the maps stay tileable.
# Run once on freshly packed maps (it is not idempotent):  python3 source/clean.py [names...]  (from art/grim)
import numpy as np
from PIL import Image

def blur(a, sigma):
    h, w = a.shape[:2]
    fy = np.fft.fftfreq(h)[:, None]; fx = np.fft.fftfreq(w)[None, :]
    g = np.exp(-2 * (np.pi * sigma) ** 2 * (fx * fx + fy * fy))
    return np.stack([np.real(np.fft.ifft2(np.fft.fft2(a[..., c]) * g)) for c in range(a.shape[2])], -1)

def srgb2lin(c): return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
def lin2srgb(c): c = np.clip(c, 0, 1); return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)

# name: (how much of the broad blotches to keep, how much of the fine grain, a colour to move the average towards, how far, lift)
PLAN = {
    # the ground
    'turf':        (0.25, 1.0, '#4d6a34', 0.35, 1.08),
    'steppe':      (0.25, 1.0, '#8a8a48', 0.3, 1.05),
    'needles':     (0.35, 0.9, '#4a5a30', 0.55, 1.15),
    'jungleearth': (0.4, 0.9, '#4a5230', 0.35, 1.3),
    'dirt':        (0.45, 0.9, None, 0, 1.05),
    'tundra':      (0.6, 1.0, None, 0, 1.0),
    'mud':         (0.5, 0.8, '#4a4232', 0.35, 1.2),
    # the troops (also their realm-coloured cloth, painted flesh and scales, which reuse these pictures)
    'hide':        (0.35, 0.9, None, 0, 1.05),
    'sackcloth':   (0.3, 0.85, '#b09a74', 0.3, 1.08),
    'leather':     (0.3, 0.9, None, 0, 1.05),
    'bone':        (0.3, 0.9, '#d8ccac', 0.3, 1.05),
    'iron':        (0.45, 1.0, None, 0, 1.0),
    'timber':      (0.7, 1.0, None, 0, 1.0),
}

def hexlin(h): return srgb2lin(np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]))

if __name__ == '__main__':
    import sys
    for name, (keep, grain, toward, amt, lift) in PLAN.items():
        if len(sys.argv) > 1 and name not in sys.argv[1:]: continue
        im = np.asarray(Image.open(f'{name}_ar.png').convert('RGBA')).astype(np.float64) / 255
        a = srgb2lin(im[..., :3])
        low = blur(a, 14); high = a - low; mean = a.reshape(-1, 3).mean(0)
        target = mean if toward is None else mean * (1 - amt) + hexlin(toward) * amt
        out = (target + (low - mean) * keep) * lift + high * grain * lift
        im[..., :3] = lin2srgb(out)
        Image.fromarray((np.clip(im, 0, 1) * 255 + 0.5).astype(np.uint8), 'RGBA').save(f'{name}_ar.png', optimize=True)
        print('cleaned', name)
