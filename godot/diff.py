#!/usr/bin/env python3
"""Shows where the C# world first differs from the TypeScript one, from the two dump files of a match."""
import re, sys
name = sys.argv[1]
ts = dict(l.rstrip('\n').split('\t', 1) for l in open(f'godot/traces/{name}.ts-dump.txt') if '\t' in l)
cs = dict(l.rstrip('\n').split('\t', 1) for l in open(f'godot/traces/{name}.cs-dump.txt') if '\t' in l)
for n in sorted(ts, key=int):
    if n not in cs:
        print('no C# state for', n); break
    a, b = ts[n], cs[n]
    if a == b: continue
    i = next((k for k in range(min(len(a), len(b))) if a[k] != b[k]), min(len(a), len(b)))
    print(f'first difference after action {n}, at character {i}')
    # which top-level path
    depth, path = 0, []
    for m in re.finditer(r'([A-Za-z_0-9]+):|[\[\]{}]', a[:i]):
        pass
    print('TS:', a[max(0, i - 300):i] + ' >>> ' + a[i:i + 200])
    print('C#:', b[max(0, i - 300):i] + ' >>> ' + b[i:i + 200])
    break
else:
    print('dumps agree over', len(ts), 'states')
