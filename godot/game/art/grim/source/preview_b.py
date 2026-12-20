import numpy as np, sys
from PIL import Image, ImageDraw, ImageFont

mats = ['daub','plaster','terracotta','cobbles','ashlar','slate','flagstone','froststone','iceroof','basalt','scaletile','ash']
labels = {'daub':'Gorrakh: daub + bone','plaster':'Human: plaster + beams','terracotta':'Human: terracotta roof','cobbles':'Human: cobbles','ashlar':'Durn: granite ashlar','slate':'Durn: slate roof','flagstone':'Durn: flagstones','froststone':'Rimeborn: frost stone','iceroof':'Rimeborn: snowed roof','basalt':'Drakkull: ember basalt','scaletile':'Drakkull: scale tiles','ash':'Drakkull: ash yard','hide': 'Hide (skin)', 'iron': 'Rusted iron', 'leather': 'Battered leather', 'sackcloth': 'Bloodied sackcloth',
          'bone': 'Trophy bone', 'timber': 'Charred timber', 'stonewall': 'Fieldstone + mud', 'mud': 'War-camp mud'}
OUT = sys.argv[1]
S = 440  # cell px
metal_iron = np.asarray(Image.open('out/iron_metal.png'), np.float32) / 255


def shade(alb, n, r, met, L_list, V):
    col = np.zeros(alb.shape, np.float32)
    F0 = 0.04 * (1 - met[..., None]) + alb * met[..., None]
    diff = alb * (1 - met[..., None])
    a = np.clip(r, 0.05, 1) ** 2
    for L, lc in L_list:
        L = L / np.linalg.norm(L); H = (L + V) / np.linalg.norm(L + V)
        nl = np.clip((n * L).sum(-1), 0, 1); nh = np.clip((n * H).sum(-1), 0, 1); nv = np.clip((n * V).sum(-1), 1e-3, 1)
        D = a ** 2 / (np.pi * ((nh ** 2) * (a ** 2 - 1) + 1) ** 2)
        k = (a + 1e-3) / 2
        G = nl / (nl * (1 - k) + k) * nv / (nv * (1 - k) + k)
        F = F0 + (1 - F0) * (1 - np.clip((H * V).sum(-1), 0, 1))[..., None] ** 5
        spec = (D * G / (4 * nl * nv + 1e-4))[..., None] * F
        col += (diff / np.pi * (1 - F) + spec) * nl[..., None] * lc
    col += alb * np.array([0.05, 0.055, 0.06]) * (1 - met[..., None] * 0.7)  # dim cold ambient
    return col


def tonemap(c):
    c = c * 1.6; c = c / (1 + c)  # reinhard
    return np.clip(c ** (1 / 2.2), 0, 1)


lights = [(np.array([-0.6, 0.7, 0.5]), np.array([2.2, 2.3, 2.6])),   # overcast key
          (np.array([0.9, -0.2, 0.3]), np.array([2.4, 0.9, 0.35]))]  # firelight rim

sheet = Image.new('RGB', (S * 4, (S * 2 + 40) * 3), (12, 11, 10))
draw = ImageDraw.Draw(sheet)
try: font = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 20)
except Exception: font = ImageFont.load_default()

for i, m in enumerate(mats):
    d = np.load(f'/tmp/tex_{m}.npy', allow_pickle=True).item()
    alb, nt, rough = d['alb'], d['n'], d['r']
    met = metal_iron if m == 'iron' else np.zeros_like(rough)
    T = alb.shape[0]
    # --- sphere ---
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    px = (xx - S / 2) / (S * 0.45); py = -(yy - S / 2) / (S * 0.45)
    rr = px ** 2 + py ** 2; inside = rr < 1
    pz = np.sqrt(np.clip(1 - rr, 0, 1))
    N0 = np.stack([px, py, pz], -1)
    u = (np.arctan2(px, pz) / (2 * np.pi) + 0.5) * 2; v = (np.arccos(np.clip(py, -1, 1)) / np.pi)
    iu = ((u * T).astype(int)) % T; iv = ((v * T).astype(int)) % T
    a_s = alb[iv, iu]; t_n = nt[iv, iu]; r_s = rough[iv, iu]; m_s = met[iv, iu]
    Tn = np.stack([pz, np.zeros_like(pz), -px], -1); Tn /= np.linalg.norm(Tn, axis=-1, keepdims=True) + 1e-6
    B = np.cross(N0, Tn)
    Nw = Tn * t_n[..., 0:1] + B * t_n[..., 1:2] + N0 * t_n[..., 2:3]
    Nw /= np.linalg.norm(Nw, axis=-1, keepdims=True) + 1e-6
    col = tonemap(shade(a_s, Nw, r_s, m_s, lights, np.array([0, 0, 1.0])))
    bg = np.full((S, S, 3), 0.05, np.float32)
    col = np.where(inside[..., None], col, bg)
    # --- flat swatch, one full tile, grazing light ---
    crop = slice(0, T, T // S if T >= S else 1)
    a2 = alb[::T // S + (T % S > 0), ::T // S + (T % S > 0)][:S, :S]
    idx = (np.arange(S) * T // S)
    a2 = alb[np.ix_(idx, idx)]; n2 = nt[np.ix_(idx, idx)]; r2 = rough[np.ix_(idx, idx)]; m2 = met[np.ix_(idx, idx)]
    flat = tonemap(shade(a2, n2, r2, m2, [(np.array([-0.8, 0.5, 0.45]), np.array([2.6, 2.6, 2.8])),
                                          (np.array([0.7, -0.3, 0.6]), np.array([1.2, 0.5, 0.2]))], np.array([0, 0, 1.0])))
    cx = (i % 4) * S; cy = (i // 4) * (S * 2 + 40)
    sheet.paste(Image.fromarray((col * 255).astype(np.uint8)), (cx, cy + 40))
    sheet.paste(Image.fromarray((flat * 255).astype(np.uint8)), (cx, cy + 40 + S))
    draw.text((cx + 12, cy + 10), labels[m], fill=(214, 200, 170), font=font)
    print('preview', m, flush=True)

sheet.save(OUT)
