# A fir: a bare trunk under five tiers of needles, each turned against the last, uneven at the rim and drooping a little,
# darkest at the bottom where the light does not reach. About 1.1 tall; the map scales each tree a little up or down.
def make(kit, snow=False):
    bark = kit.mat('#6b4630')
    tiers = [  # (bottom, height, radius at the bottom, radius at the top, colour)
        (0.20, 0.30, 0.36, 0.15, '#1f5a36'),
        (0.36, 0.28, 0.31, 0.12, '#276640'),
        (0.52, 0.26, 0.25, 0.09, '#30734a'),
        (0.67, 0.24, 0.18, 0.05, '#3a8052'),
        (0.82, 0.28, 0.11, 0.0, '#468c5a'),
    ]
    kit.cone('trunk', bark, 0.06, 0.035, 0.36, seg=6)
    for k, (z, h, r0, r1, col) in enumerate(tiers):
        # the rim of each tier hangs a little below where the tier starts, so the tiers overlap like boughs
        kit.cone(f'tier{k}', kit.mat(col), r0, r1, h, seg=8, at=(0, 0, z - 0.03), rot=k * 0.4, jitter=0.035, seed=k + 3)
        if snow:
            # snow lying on the upper part of the tier: a shell just outside it, from half way up to the top
            f = 0.45
            kit.cone(f'snow{k}', kit.mat('#eef4f8', rough=0.6), (r0 + (r1 - r0) * f) * 1.06, r1 * 1.06, h * (1 - f), seg=8,
                     at=(0, 0, z - 0.03 + h * f), rot=k * 0.4, jitter=0.0, seed=k + 9)
