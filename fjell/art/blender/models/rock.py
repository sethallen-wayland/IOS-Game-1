# A boulder with a smaller stone leaning on it and pebbles at its foot: faceted, grey, with lichen on top. Far off, far().
# About 0.6 across before the map scales it (to about a tenth).
def make(kit):
    kit.blob('rock', kit.mat('#868790'), (1.0, 0.8, 0.62), at=(0, 0, 0.42), subdiv=2, jitter=0.16, seed=77)
    kit.blob('lichen', kit.mat('#8d9a6a'), (0.55, 0.45, 0.16), at=(-0.1, 0.05, 0.92), subdiv=1, jitter=0.2, seed=79)
    kit.blob('stone', kit.mat('#71707a'), (0.45, 0.4, 0.32), at=(0.75, 0.35, 0.2), subdiv=2, jitter=0.18, seed=78)
    for k, (x, y, s) in enumerate(((-0.8, 0.3, 0.14), (0.4, -0.7, 0.12), (-0.5, -0.6, 0.1), (1.1, -0.1, 0.09))):
        kit.blob(f'pebble{k}', kit.mat(['#7c7d86', '#6a6a73'][k % 2]), (s, s * 0.9, s * 0.6), at=(x, y, s * 0.4), subdiv=1, jitter=0.2, seed=80 + k)

def far(kit):
    kit.blob('rock', kit.mat('#868790'), (1.0, 0.8, 0.62), at=(0, 0, 0.42), subdiv=1, jitter=0.2, seed=77)
    kit.blob('stone', kit.mat('#71707a'), (0.45, 0.4, 0.32), at=(0.75, 0.35, 0.2), subdiv=1, jitter=0.22, seed=78)
