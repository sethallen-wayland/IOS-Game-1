# Makes one of Meridian's models, or all of them:
#   blender -b --factory-startup --python fjell/art/blender/build.py -- <name|all> <out folder>
import sys, os, importlib
here = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, here)
import kit
args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
name, out = (args + ['all', 'build/art/models'])[:2]
os.makedirs(out, exist_ok=True)
names = sorted(f[:-3] for f in os.listdir(os.path.join(here, 'models')) if f.endswith('.py') and not f.startswith('_')) if name == 'all' else [name]
# A model may also have far(kit): a plainer version the game shows when the model is too far off for fine detail to show.
# A unit (RACED = True) is also made once for each race in its look, as NAME.RACE.glb (see _figure.LOOKS).
only = args[2] if len(args) > 2 else None   # a unit's races to make: a comma list, or "none"; all when left out
from models import _figure
for n in names:
    mod = importlib.import_module('models.' + n)
    races = [None]
    if getattr(mod, 'RACED', False):
        races += [r for r in _figure.LOOKS if r != 'humans' and (only is None or r in only.split(','))]
    for race in races:
        _figure.look(race)
        for fn, file in (('make', n), ('far', n + '_far')):
            if not hasattr(mod, fn): continue
            if race: file = n + '.' + race + file[len(n):]
            kit.reset(); kit._mats.clear()
            getattr(mod, fn)(kit)
            kit.export(os.path.join(out, file + '.glb'))
            print('made', file)
    _figure.look(None)
