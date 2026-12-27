"""The pitchfork's motions out of the spear's: py pitchfork.py (writes ../pitchfork).

The series is the spear's first two thrusts, untouched. The spear's riposte is a sweep and a fork only thrusts, so its riposte is the
first thrust from the frame CUT on: just as long and struck just as soon as the spear's, its way led out of the guard."""
import json, os
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
SPEAR, FORK = os.path.join(HERE, '../spear'), os.path.join(HERE, '../pitchfork')
CUT = 12  # footage frames; 9 of the clip
PACE = 0.75
OUT = 17  # clip frames in which the shaft comes down from the guard onto the thrust's way


def ease(x):
    x = np.clip(x, 0, 1)
    return x * x * x * (x * (6 * x - 15) + 10)


read = lambda name: json.load(open(os.path.join(SPEAR, name), encoding='utf8'))
os.makedirs(FORK, exist_ok=True)


def write(name, data):
    json.dump(data, open(os.path.join(FORK, name), 'w', encoding='utf8'))


weapon = read('weapon.json')
write('weapon.json', {**{k: v for k, v in weapon.items() if k != 'offhand'}, 'prefab': 'Pitchfork', 'game': 'Pitchfork', 'thrusts': ['a1', 'a2', 'rip']})
entries = {e['id']: e for e in read('motions.json')}
first = entries['a1']
write('motions.json', [first, entries['a2'], {**first, 'id': 'rip', 'frames': first['frames'] - CUT, 'hit': [f - CUT for f in first['hit']], 'shots': [0, 20, 31, 35, 50]}])
write('handoff.json', {'chain': {'a2': read('handoff.json')['chain']['a2']}})

mocap = read('mocap.json')
motions = {m['id']: m for m in mocap['motions']}
rip = json.loads(json.dumps(motions['a1']))
rip['id'], rip['frames'] = 'rip', rip['frames'] - CUT
rip['data'] = rip['data'][CUT * len(mocap['joints']) * 3:]
for hand in rip.get('hands', {}).values():
    for key, values in hand.items():
        if isinstance(values, list):
            hand[key] = values[CUT:]
mocap['motions'] = [motions['a1'], motions['a2'], rip]
write('mocap.json', mocap)

path, rail = read('fp_path.json'), read('fp_rail.json')
clips = {c['id']: c for c in path['clips']}
source, cut, length = clips['a1'], round(CUT * PACE), path['length']
butt, tip = [np.array(source[k]).reshape(-1, 3)[cut:] for k in ('butt', 'tip')]
guard = np.array(rail['guard'])
t = ease(np.arange(len(butt)) / OUT)[:, None]
ways = (tip - butt) / length
stood = (guard[1] - guard[0]) / np.linalg.norm(guard[1] - guard[0])
angle = np.arccos(np.clip(ways @ stood, -1, 1))[:, None]
turned = (stood * np.sin((1 - t) * angle) + ways * np.sin(t * angle)) / np.maximum(np.sin(angle), 1e-6)
turned = np.where(angle < 1e-4, ways, turned)
turned /= np.linalg.norm(turned, axis=1, keepdims=True)
# The fist goes straight from the guard to the way, the shaft turns about it.
held = mocap['grip']
fist = (guard[0] + stood * held) * (1 - t) + (butt + ways * held) * t
butt = fist - turned * held
slides = [np.array(source[side][cut:]) * t[:, 0] + rail['guardSlides'][i] * (1 - t[:, 0]) for i, side in enumerate(('right', 'left'))]
riposte = dict(id='rip', frames=len(butt), peak=source['peak'] - cut, butt=butt.round(5).ravel().tolist(), tip=(butt + turned * length).round(5).ravel().tolist(),
               right=slides[0].round(4).tolist(), left=slides[1].round(4).tolist(), still=False)
write('fp_path.json', dict(length=length, clips=[clips['a1'], clips['a2'], riposte]))
print('riposte', riposte['frames'], 'frames, peak', riposte['peak'], 'tip', (butt + turned * length)[::4].round(2).tolist())
