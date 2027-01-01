# Spice: three baskets heaped with red, saffron and brown spice.
def make(kit):
    for k, (x, y, col) in enumerate(((-0.11, -0.02, '#d9482b'), (0.09, 0.05, '#e8a020'), (0.02, -0.14, '#8a5a2a'))):
        kit.cone(f'bk{k}', kit.mat('#c9b48a'), 0.06, 0.075, 0.09, seg=6, at=(x, y, 0))
        kit.blob(f'sp{k}', kit.mat(col), (0.065, 0.065, 0.04), at=(x, y, 0.09), jitter=0.1, seed=k)
