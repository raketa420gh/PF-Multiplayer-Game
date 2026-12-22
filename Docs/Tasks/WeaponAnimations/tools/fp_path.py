"""The weapon's way through a series as the first-person footage shows it (FootageRail takes it: fp_path.json).

py fp_path.py <weapon folder> [--table]

The first-person marks (v2_fp_a*.json) say where the tip and the shaft are on the screen; the three-camera capture (mocap.json)
says how deep. Every mark becomes a pose of the shaft that lies on the marked line, with its tip on the marked pixel of the GAME's
camera; between the marks the way is the one with the least jerk. The riposte, which the footage has no first-person view of, is the
capture itself, smoothed the same way; the recovery of a single attack goes into the rest by itself. fp_rail.json in the folder holds what is not measured:
  rest, guard: butt and tip of the weapon in the game's idle and at the end of its block, model space;
  hold: {id: [x, y]} pixels added to the marks round the hit (a thrust stops within a few pixels of the crosshair: on it);
  collar: metres from the tip to the mark `wc`; unseen: weight of a mark made with the tip out of the view;
  weights: {id: {frame: weight}} of marks to trust less than 1 (a blended frame of the video);
  slides, guardSlides: metres from the butt to the right and the left fist in those two poses;
  return: {id: {after: frames past the hit, bulge: [x, y, z]}} how a blow that is not followed by the next one goes back into the
  rest: how long it stays in its stop and how far aside the haft passes halfway, metres;
  push: {id: metres} the hit goes this much deeper along the player's line of sight than the capture has it.
"""
import json, math, os, sys
import numpy as np
from scipy.interpolate import PchipInterpolator
from scipy.sparse import diags

PACE, FPS = 0.75, 60
EYE = np.array([0, 1.67, 0.115])
FOCAL = 540 / math.tan(math.radians(75 / 2))
# The eyes of the footage's character off the middle of its skull.
SKULL_EYE = np.array([0, 0.03, 0.055])
STEP = 4  # samples of a footage frame


def ray(pixel):
    return np.array([(pixel[0] - 960) / FOCAL, (540 - pixel[1]) / FOCAL, 1.0])


def smooth(count, at, values, weights, stiffness):
    """The track of `count` samples nearest the values at the given samples with the least jerk (sample = 1/STEP frame)."""
    at = np.asarray(at, float); low = np.clip(np.floor(at).astype(int), 0, count - 2); t = at - low
    A = np.zeros((len(at), count)); A[np.arange(len(at)), low] = 1 - t; A[np.arange(len(at)), low + 1] = t
    D = diags([-1., 3., -3., 1.], [0, 1, 2, 3], shape=(count - 3, count)) * STEP ** 3
    w = np.asarray(weights)[:, None]
    return np.linalg.solve(A.T @ (A * w) + stiffness * (D.T @ D).toarray() / STEP, A.T @ (np.asarray(values) * w))


def ease(x):
    x = np.clip(x, 0, 1)
    return x * x * x * (x * (6 * x - 15) + 10)


def main():
    folder = sys.argv[1]
    read = lambda name: json.load(open(os.path.join(folder, name), encoding='utf8'))
    mocap, camera, entries, own = read('mocap.json'), read('fp_cam.json'), {e['id']: e for e in read('motions.json')}, read('fp_rail.json')
    chain = read('handoff.json').get('chain', {})
    length, joints = mocap['length'], mocap['joints']
    motions = {m['id']: m for m in mocap['motions']}
    points = {k: np.array(m['data']).reshape(m['frames'], len(joints), 3) for k, m in motions.items()}
    joint = lambda k, name: points[k][:, joints.index(name)]
    rest, guard = np.array(own['rest']), np.array(own['guard'])

    def captured(k, frame):
        """Butt and tip as the capture has them from the player's eyes, on the game's."""
        i = np.clip(frame, 0, motions[k]['frames'] - 1)
        x = np.arange(motions[k]['frames'])
        at = lambda name: np.array([np.interp(i, x, joint(k, name)[:, a]) for a in range(3)])
        eye = at('head') + SKULL_EYE
        return np.array([at('wb') - eye + EYE, at('wt') - eye + EYE])

    def seen(k, frame, mark):
        butt, tip = captured(k, frame)
        hit = entries[k]['hit']
        near = math.exp(-0.5 * (max(hit[0] + 2 - frame, 0, frame - hit[1] - 4) / 4) ** 2)
        nudge = np.array(own['hold'].get(k, [0, 0])) * near
        line = [np.array(mark[n], float) + nudge for n in ('wt', 'wc', 'h1', 'h2') if n in mark]
        far = max(line, key=lambda p: np.linalg.norm(p - line[0]))
        normal = np.cross(ray(line[0]), ray(far)); normal /= np.linalg.norm(normal)
        butt, tip = [p - normal * np.dot(p - EYE, normal) for p in (butt, tip)]
        if 'wt' in mark:
            tip = EYE + ray(line[0]) * (tip[2] - EYE[2] + own['push'].get(k, 0) * near)
        elif 'wc' in mark:
            # Only the collar is seen (the tip is lost against the wall): it goes on its pixel and carries the tip.
            along = (tip - butt) / np.linalg.norm(tip - butt)
            collar = tip - along * own['collar']
            tip = EYE + ray(line[0]) * (collar[2] - EYE[2]) + along * own['collar']
        return np.array([tip + (butt - tip) * length / np.linalg.norm(butt - tip), tip])

    start = {k: camera['start'][k] - camera['start']['a1'] for k in camera['start']}
    ids = sorted(start)
    first, last = -12, int(start[ids[-1]] + motions[ids[-1]]['frames'] + 6)

    # The whole series on the footage's clock.
    keys = [(-12, rest, 1), (-6, rest, 1), (0, rest, 1)]
    for k in ids:
        marks = read(f'v2_fp_{k}.json')
        for f, mark in marks['keys'].items():
            if int(f) > 0 and mark and (int(f) < 101):
                T = marks['frames'][f] - camera['start']['a1']
                # The game's idle is not the footage's to the pixel: the difference goes out over the first frames.
                away = (rest - seen(k, 0, marks['keys']['0'])) * (1 - ease(int(f) / 16)) if k == ids[0] else 0
                # Without the tip in view the mark holds the shaft's line, but where along it is the capture's guess.
                keys.append((T, seen(k, int(f), mark) + away, own.get('weights', {}).get(k, {}).get(f, 1 if 'wt' in mark or 'wc' in mark else own['unseen'])))
    keys = [key for key in keys if key[0] < last - 12] + [(last - 5, rest, 1), (last - 2, rest, 1), (last, rest, 1)]
    keys.sort(key=lambda key: key[0])
    # Between sparse marks (the slow parts) the way goes straight from one to the next: a free curve would swing past them.
    monotone = PchipInterpolator([key[0] for key in keys], [key[1].ravel() for key in keys])
    keys += [(T, monotone(T).reshape(2, 3), 0.3) for a, b in zip(keys, keys[1:]) if b[0] - a[0] > 3 for T in np.linspace(a[0], b[0], int((b[0] - a[0]) // 1.5) + 1)[1:-1]]

    def track(keys, first, last, stiffness):
        values = smooth((last - first) * STEP + 1, [(k[0] - first) * STEP for k in keys], np.array([k[1].reshape(6) for k in keys]), [k[2] for k in keys], stiffness)

        def at(T):
            x = np.arange(len(values)) / STEP + first
            v = np.array([np.interp(T, x, values[:, a]) for a in range(6)]).reshape(2, 3)
            return np.array([v[1] + (v[0] - v[1]) * length / np.linalg.norm(v[0] - v[1]), v[1]])
        return at

    series = track(keys, first, last, own.get('stiffness', 0.02))
    clips = []

    def hands(k, frame, side):
        a = np.array(motions[k]['hands'][side]['at']); kernel = np.exp(-0.5 * (np.arange(-9, 10) / 3) ** 2); kernel /= kernel.sum()
        return float(np.interp(frame, np.arange(len(a)), np.convolve(np.pad(a, 9, 'edge'), kernel, 'valid')))

    def emit(name, k, lead, before, way):
        hit, frames = entries[k]['hit'], motions[k]['frames']
        duration = (lead + frames - 1) * PACE; count = math.ceil(duration - 1e-3) + 1
        poses, slides = [], []
        for i in range(count):
            at = min(i, duration) / PACE
            poses.append(way(at))
            j = ease((at - lead + 5) / 10) if before else 1
            slides.append([hands(k, at - lead, s) * j + (hands(before, entries[before]['hit'][1] + at, s) * (1 - j) if before else 0) for s in 'rl'])
            idle = np.array(own['slides'])
            out = ease((at - lead - hit[1] - 0.35 * (frames - hit[1])) / (0.6 * (frames - hit[1])))
            slides[-1] = np.array(slides[-1]) * (1 - out) + idle * out
            if not before:
                t = ease(at / 14); slides[-1] = slides[-1] * t + (idle if k != 'rip' else np.array(own['guardSlides'])) * (1 - t)
        poses, slides = np.array(poses), np.array(slides)
        window = range(math.ceil((lead + hit[0]) * PACE - 1e-3), math.floor((lead + hit[1]) * PACE - 1e-3) + 1)

        def miss(i):
            b, t = poses[i] - EYE; d = (t - b)[:2]
            if k in mocap_thrusts: b = b + (t - b) * 0.85; d = (t - b)[:2]
            u = np.clip(-b[:2] @ d / max(d @ d, 1e-9), 0, 1)
            return float(np.linalg.norm(b[:2] + d * u))
        deepest = max(poses[i][1][2] for i in window)
        peak = min((i for i in window if poses[i][1][2] > deepest - 0.2), key=miss)
        # What is left there goes out over the frames round the peak.
        for _ in range(3):
            b, t = poses[peak] - EYE; d = (t - b)[:2]; u = np.clip(-b[:2] @ d / max(d @ d, 1e-9), 0, 1); off = np.append(b[:2] + d * u, 0)
            poses = poses - off * np.exp(-0.5 * ((np.arange(count) - peak) / 5) ** 2)[:, None, None]
        print(f'{name}: {count} frames, window {window[0]}-{window[-1]}, peak {peak}, corrected {np.linalg.norm(off):.4f}, miss {miss(peak):.4f}, tip z {poses[peak][1][2]:.2f}')
        clips.append(dict(id=k, frames=count, peak=peak, butt=poses[:, 0].round(5).ravel().tolist(), tip=poses[:, 1].round(5).ravel().tolist(), right=slides[:, 0].round(4).tolist(), left=slides[:, 1].round(4).tolist()))
        return poses

    mocap_thrusts = read('weapon.json').get('thrusts', [])

    def recovery(k):
        """After the marks of a blow that is not followed by the next one the haft comes back into the rest. The capture draws it far
        behind the back with a turn of the pelvis the model does not make: here it goes the short way, aside by `bulge`."""
        begin, end = entries[k]['hit'][1] + own['return'][k]['after'], motions[k]['frames'] - 1
        T0, bulge = start[k], np.array(own['return'][k]['bulge'])
        out = [(T0 + f, series(T0 + f), 1) for f in range(entries[k]['hit'][0] - 20, begin)]
        left = series(T0 + begin)
        a, b = [(p[1] - p[0]) / length for p in (left, rest)]
        angle = math.acos(np.clip(a @ b, -1, 1))
        for f in np.arange(begin, end + 0.1, 2):
            t = ease((f - begin) / (end - begin))
            butt = left[0] * (1 - t) + rest[0] * t + bulge * 4 * t * (1 - t)
            out.append((T0 + f, np.array([butt, butt + (a * math.sin((1 - t) * angle) + b * math.sin(t * angle)) / math.sin(angle) * length]), 0.3))
        out += [(T0 + end + d, rest, 1) for d in (-1, 0, 2, 4)]
        way = track(out, int(out[0][0]) - 1, int(out[-1][0]) + 2, own.get('stiffnessOut', 1.0))

        def joined(T):
            t = ease((T - T0 - entries[k]['hit'][1]) / 8)
            a, b = series(T), way(T)
            v = a * (1 - t) + b * t
            return np.array([v[1] + (v[0] - v[1]) * length / np.linalg.norm(v[0] - v[1]), v[1]])
        return joined

    result, previous, prior = {}, None, None
    for n, k in enumerate(ids):
        hit = entries[k]['hit']; lead = max(chain[k] - entries[previous]['hit'][1], 0) if previous else 0
        way = series if k == ids[-1] else recovery(k)
        begin = start[previous] + entries[previous]['hit'][1] if previous else 0
        strike = start[k] + hit[0]; at0 = lead + hit[0]
        end = last - 3 - (start[k] + motions[k]['frames'] - 1) if k == ids[-1] else 0

        def clock(at):
            if at < at0: return begin + at * (strike - begin) / at0
            late = (at - at0) / (motions[k]['frames'] - 1 - hit[0])
            return strike + at - at0 + end * ease((late - 0.3) / 0.7)
        result[k] = emit(f'Attack{n}', k, lead, previous, lambda at: (series if at < at0 else way)(clock(at)))
        previous = k

    if 'rip' in entries:
        frames = motions['rip']['frames'] - 1
        keys = [(-8, guard, 1), (-4, guard, 1), (0, guard, 1)]
        for f in np.arange(1, frames, 1.0):
            a, b = ease(f / 14), ease((f - 62) / (frames - 62))
            keys.append((f, (captured('rip', f) + (guard - captured('rip', 0)) * (1 - a)) * (1 - b) + rest * b, 0.25))
        keys += [(frames - 1, rest, 1), (frames, rest, 1), (frames + 3, rest, 1)]
        result['rip'] = emit('Riposte', 'rip', 0, None, track(keys, -8, frames + 3, own.get('stiffnessRip', 0.5)))

    json.dump(dict(length=length, clips=clips), open(os.path.join(folder, 'fp_path.json'), 'w'))

    if '--table' in sys.argv:
        for k, p in result.items():
            speed = np.linalg.norm(np.diff(p[:, 1], axis=0, prepend=p[:1, 1]), axis=1) * FPS
            for i, (b, t) in enumerate(p):
                s = (t - EYE)[:2] / max((t - EYE)[2], .05) * FOCAL
                print(k, i, t.round(2), f'{speed[i]:.1f}', (960 + s[0]).round(), (540 - s[1]).round(), b.round(2))


main()
