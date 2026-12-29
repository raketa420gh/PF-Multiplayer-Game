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
  guardIn: footage frames in which the riposte comes out of the guard (default 14);
  clear: {"by": [x, y, z], "at", "wide": footage frames} the riposte of a swung weapon passes this much further off the body on its
  way out of the guard, where the fist would come against the shoulder;
  slides, guardSlides: metres from the butt to the right and the left fist in those two poses;
  return: {id: {after: frames past the hit, bulge: [x, y, z]}} how a blow that is not followed by the next one goes back into the
  rest: how long it stays in its stop and how far aside the haft passes halfway, metres;
  phase: {} a weapon that is swung (halberd, hammer): the way is the smoothed capture, shifted in time to where the marks have it and
  moved by them on the screen, both evenly. Frames without marks (the weapon out of the view, an attack the footage does not show in
  the first person) are the capture's alone, and so is the way back into the rest. Inside: far: frames of shift at most,
  slow: weight of the capture away from the hit (less = smoother), marks: how evenly the marks move the way (more = smoother);
  still: ids of the motions on which the fists do not slide along the haft, whatever the capture's do;
  strike: [from, to] metres from the butt, the part of the weapon that has to meet the crosshair (default: all of it), or
  {id: [from, to]} for a weapon that strikes with either end (a staff);
  follow: {"over": metres, "turn": footage frames} a blow that is stopped dead and thrown back in the footage: here it runs out
  this much further the way it went and turns back gently, that many frames late (default: as the footage has it);
  snap: {id: {"from", "to": footage frames of the blow in the capture, "stroke": how many it takes here, "sharp": how late it gathers
  its speed (2 = evenly), "draw": metres it is drawn back before, "over": metres it runs on by its own weight after}} a blow that is
  slow to start and whips: its way is the same, the frames before it wait. The body keeps the footage's time and so leads the weapon;
  grips: {id: [[footage frame, right, left], ...]} the places of the fists on the haft (metres from the butt) as the footage shows them:
  they stay where they are and go over to the next place smoothly between two entries that differ, nowhere else;
  push: {id: metres} the hit goes this much deeper along the player's line of sight than the capture has it.
weapon.json: "modelLength": the weapon of the game is this long (the tip stays on the marks, the fists where they are); "handover":
footage frames after the hit of each attack at which the next clip takes over.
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
    chain = dict(read('handoff.json').get('chain', {})) if os.path.exists(os.path.join(folder, 'handoff.json')) else {}
    length, joints = mocap['length'], mocap['joints']
    weapon = read('weapon.json')
    model, handover = weapon.get('modelLength', length), weapon.get('handover', [])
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

    def seen(k, frame, mark, pose=None):
        butt, tip = captured(k, frame) if pose is None else pose
        hit = entries[k]['hit']
        near = math.exp(-0.5 * (max(hit[0] + 2 - frame, 0, frame - hit[1] - 4) / 4) ** 2)
        nudge = np.array(own['hold'].get(k, [0, 0])) * near
        # Only the back end of a staff is in the view: it goes on its pixel as the tip does.
        back = 'wb' in mark and 'wt' not in mark
        if back: butt, tip, mark = tip, butt, {**mark, 'wt': mark['wb']}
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
        pose = np.array([tip + (butt - tip) * length / np.linalg.norm(butt - tip), tip])
        return pose[::-1] if back else pose

    start = {k: camera['start'][k] - camera['start']['a1'] for k in camera['start']}
    ids = sorted(k for k in entries if k[0] == 'a')
    for before, k in zip(ids, ids[1:]):
        # Not said: the frame after the hit before whose skeleton is nearest the next motion's first (as FootageMocap.Chain).
        after = entries[before]['hit'][1]
        chain.setdefault(k, after + int(((points[before][after:] - points[k][0]) ** 2).sum((1, 2)).argmin()))
        start.setdefault(k, start[before] + chain[k])
    clocks_of = {}
    first, last = -12, int(start[ids[-1]] + motions[ids[-1]]['frames'] + 6)

    def lay(a, b, t):
        """From one pose of the shaft to another: the grip point goes straight, the shaft turns about it."""
        ways = [(p[1] - p[0]) / np.linalg.norm(p[1] - p[0]) for p in (a, b)]
        angle = math.acos(np.clip(ways[0] @ ways[1], -1, 1)); held = mocap['grip']
        along = ways[0] if angle < 1e-4 else (ways[0] * math.sin((1 - t) * angle) + ways[1] * math.sin(t * angle)) / math.sin(angle)
        fist = (a[0] + ways[0] * held) * (1 - t) + (b[0] + ways[1] * held) * t
        return np.array([fist - along * held, fist + along * (length - held)])

    def followed(k, way):
        """The way of a blow with a soft end (see `follow`); up to the stop it is untouched."""
        if 'follow' not in own: return way
        over, turn = own['follow']['over'], own['follow']['turn']
        span = np.arange(entries[k]['hit'][0], entries[k]['hit'][1] + 8, 0.25)
        tips = np.array([way(f)[1] for f in span]); speed = np.linalg.norm(np.diff(tips, axis=0), axis=1)
        fastest = int(speed.argmax()); stop = fastest + int(speed[fastest:fastest + 48].argmin())
        # It begins to run out where the blow has spent most of its speed: there the way on still is the blow's own.
        spent = fastest + int(np.argmax(speed[fastest:stop + 1] < speed[fastest] * 0.35))
        a, b = way(span[spent - 4]), way(span[spent])
        onward = (b - a) / np.linalg.norm(b[1] - a[1]) * over
        rest_at, begin = span[stop], span[spent]
        print(k, 'stops at', rest_at, 'runs out from', begin)

        def soft(f):
            if f <= begin: return way(f)
            t = max(f - rest_at, 0); x = (f - begin) / turn
            pose = way(min(f, rest_at) + t * t / (t + turn)) + onward * x * x * math.exp(2 * (1 - x))
            return lay(pose, pose, 0)
        return soft

    def swung(k):
        """An attack of a swung weapon by its own frames (see `phase`)."""
        mode, hit, frames = own['phase'], entries[k]['hit'], motions[k]['frames']
        x = np.arange(frames, dtype=float)
        weight = [1 if hit[0] - 6 <= f <= hit[1] + 4 else mode.get('slow', 0.1) for f in x]
        clean = smooth((frames - 1) * STEP + 1, x * STEP, np.array([captured(k, f).ravel() for f in x]), weight, mode.get('stiffness', 2))
        grid = np.arange(len(clean)) / STEP
        cap = lambda f: np.array([np.interp(f, grid, clean[:, a]) for a in range(6)]).reshape(2, 3)
        marks = read(f'v2_fp_{k}.json') if k in camera['start'] else dict(keys={}, frames={})
        found = [(marks['frames'][f] - camera['start'][k], mark) for f, mark in marks['keys'].items()]
        found += [(entry['frame'] - camera['start'][k], entry['marks']) for entry in marks.get('excluded_keys', {}).values()]
        # A mark without two points of the shaft (only a hand is in view) says nothing of the weapon's way.
        found = sorted(((f, m) for f, m in found if sum(n in m for n in ('wt', 'wb', 'wc', 'h1', 'h2')) > 1), key=lambda item: item[0])
        late = lambda f: np.clip(f + shift(f) + max(-shift(0), 0) * math.exp(-max(f, 0) / 6), 0, frames - 1)
        shift, move = lambda f: 0.0, lambda f: np.zeros((2, 3))

        if found:
            focal = 540 / math.tan(math.radians(camera['fov'] / 2)); p, y = math.radians(camera['pitch']), math.radians(camera['yaw'])
            ahead = np.array([math.sin(y) * math.cos(p), -math.sin(p), math.cos(y) * math.cos(p)]); right = np.array([math.cos(y), 0, -math.sin(y)]); up = np.cross(ahead, right)
            stand = EYE - SKULL_EYE + np.array(camera['eye'])

            def error(f, mark):
                """How far the capture's shaft on a frame passes by the marks, in the footage's own camera, hundreds of pixels."""
                pose = cap(np.clip(f, 0, frames - 1)); line = pose[0] + np.linspace(0, 1, 60)[:, None] * (pose[1] - pose[0]) - stand
                depth = line @ ahead; seen_part = depth > 0.08
                if seen_part.sum() < 2: return 6.0
                xy = np.stack([960 + line @ right / np.maximum(depth, 0.08) * focal, 540 - line @ up / np.maximum(depth, 0.08) * focal], -1)
                out = [np.linalg.norm(xy[seen_part] - np.array(mark[n]), axis=1).min() for n in ('wc', 'h1', 'h2') if n in mark]
                if 'wt' in mark: out.append(np.linalg.norm(xy[-1] - np.array(mark['wt'])) if seen_part[-1] else 600)
                if 'wb' in mark: out.append(np.linalg.norm(xy[0] - np.array(mark['wb'])) if seen_part[0] else 600)
                return min(float(np.mean(out)) / 100, 6.0)
            far = mode.get('far', 6); options = np.arange(-far, far + 0.01, 0.5)
            costs = [[error(f + d, m) + 0.02 * d * d for d in options] for f, m in found]
            total, back = np.array(costs[0]), []
            for (f0, _), (f1, _), cost in zip(found, found[1:], costs[1:]):
                step = total[:, None] + (options[:, None] - options[None]) ** 2 / max(f1 - f0, 1) * 1.0
                back.append(step.argmin(0)); total = step.min(0) + cost
            path = [int(total.argmin())]
            for best in reversed(back): path.append(int(best[path[-1]]))
            shifts = options[path[::-1]]; at = [f for f, _ in found]
            print(k, 'shift', dict(zip(np.round(at).astype(int).tolist(), shifts.tolist())))
            pad = [(-12, 0, 1)] if at[0] > 12 else []; tail = [(f, 0, 1) for f in (min(at[-1] + 25, frames + 5), frames + 6) if f > at[-1]]
            line = pad + [(f, d, 1) for f, d in zip(at, shifts)] + tail
            even = PchipInterpolator([v[0] for v in line], [v[1] for v in line])
            span = np.arange(-12, frames + 7, 1.0); raw = even(np.clip(span, line[0][0], frames + 6)); bell = np.exp(-0.5 * (np.arange(-9, 10) / 3) ** 2); bell /= bell.sum()
            raw = np.convolve(np.pad(raw, 9, 'edge'), bell, 'valid'); shift = lambda f: float(np.interp(f, span, raw))
            moves = [(f, seen(k, f, m, cap(late(f))) - cap(late(f))) for f, m in found]
            # A pose whose shaft the mark throws far off is a mark misread or out of phase: it counts for less.
            power = [1 / (1 + (np.linalg.norm(v, axis=1).max() / 0.35) ** 4) for _, v in moves]
            print(k, 'moved, cm', {int(round(f)): (np.linalg.norm(v, axis=1) * 100).round().astype(int).tolist() for f, v in moves})
            free = [f for f in np.arange(-12, frames + 6, 2.0) if min(abs(f - n) for n in at) > 6]
            field = smooth((frames + 18) * STEP + 1, [(f + 12) * STEP for f in at + free], np.array([v.ravel() for _, v in moves] + [np.zeros(6)] * len(free)), power + [0.05] * len(free), mode.get('marks', 20))
            place = np.arange(len(field)) / STEP - 12
            move = lambda f: np.array([np.interp(f, place, field[:, a]) for a in range(6)]).reshape(2, 3)

        def way(f):
            pose = cap(late(f)) + move(f)
            return lay(pose, pose, 0)
        way = followed(k, way)
        first_pose, begin = way(0), hit[1] + 0.4 * (frames - hit[1])

        clocks_of[k] = late

        def done(f):
            pose = way(f)
            if k == 'a1': pose = pose + (rest - first_pose) * (1 - ease(f / 16))
            return lay(pose, rest, ease((f - begin) / (frames - 1 - begin)))
        return done

    # The whole series on the footage's clock.
    keys = [(-12, rest, 1), (-6, rest, 1), (0, rest, 1)]
    for k in ids if 'phase' not in own else []:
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

    def snapped(k, lead, way):
        """The blow with its own run of speed (see `snap`): clip footage frame -> the frame of the way it is at, and the pose."""
        if k not in own.get('snap', {}): return lambda at: at, way
        s = own['snap'][k]
        begin, stop, stroke = s['from'] + lead, s['to'] + lead, s['stroke']
        fine = np.linspace(begin, stop, 200); tips = np.array([cut(way(f))[1] for f in fine])
        arc = np.append(0, np.cumsum(np.linalg.norm(np.diff(tips, axis=0), axis=1))); arc /= arc[-1]
        wait = max(begin - 14, 0)

        def clock(at):
            if at <= wait or at >= stop: return at
            if at < stop - stroke:
                x = (at - wait) / (stop - stroke - wait)
                # Goes on as it went and comes to a stand where the blow sets off.
                slope = (stop - stroke - wait) / (begin - wait)
                return wait + (begin - wait) * min(1 - (1 - x) ** slope if slope > 1 else x, 1)
            x = (at - stop + stroke) / stroke
            return float(np.interp(1 - (1 - x ** s['sharp']) ** 1.8, arc, fine))

        def pose(at):
            p = way(clock(at)); along = (p[1] - p[0]) / np.linalg.norm(p[1] - p[0])
            back = s.get('draw', 0) * math.exp(-0.5 * ((at - (stop - stroke)) / (3.5 if at < stop - stroke else 1.5)) ** 2)
            x = max(at - stop, 0) / 4
            return p + along * (s.get('over', 0) * x * math.exp(1 - x) - back)
        return clock, pose

    def cut(p):
        """The model's weapon in the footage's fists: as long as it is, the tip on the line of sight of the footage's while that is in view."""
        if model == length: return p
        along = (p[1] - p[0]) / np.linalg.norm(p[1] - p[0]); short = p[0] + along * model
        sight = (p[1] - EYE) / np.linalg.norm(p[1] - EYE); from_eye = EYE - p[0]
        b = sight @ from_eye; root = b * b - from_eye @ from_eye + model * model
        t = ease((sight[2] - 0.55) / 0.35)
        if t <= 0 or root <= 0: return np.array([p[0], short])
        seen_tip = EYE + sight * (math.sqrt(root) - b)
        way_on = along * (1 - t) + (seen_tip - p[0]) / model * t
        return np.array([p[0], p[0] + way_on / np.linalg.norm(way_on) * model])

    series = track(keys, first, last, own.get('stiffness', 0.02))
    clips = []

    # Footage frames after the hit before at which the clip of an attack begins.
    cuts = {k: handover[n] for n, k in enumerate(ids[1:]) if n < len(handover)}

    def hands(k, frame, side):
        if k in own.get('grips', {}):
            # The marks shift the capture in time (`late`): the fists go by the same clock as the haft.
            frame = clocks_of[k](frame) if k in clocks_of else frame
            held = own['grips'][k]; n = max(sum(entry[0] <= frame for entry in held), 1)
            a, b = held[n - 1], held[min(n, len(held) - 1)]
            t = np.clip((frame - a[0]) / max(b[0] - a[0], 1), 0, 1); index = 1 if side == 'r' else 2
            return a[index] + (b[index] - a[index]) * t * t * (3 - 2 * t)
        if side not in motions[k].get('hands', {}): return mocap['grip']
        a = np.array(motions[k]['hands'][side]['at']); kernel = np.exp(-0.5 * (np.arange(-9, 10) / 3) ** 2); kernel /= kernel.sum()
        return float(np.interp(frame, np.arange(len(a)), np.convolve(np.pad(a, 9, 'edge'), kernel, 'valid')))

    def emit(name, k, lead, before, way):
        clock, way = snapped(k, lead, way)
        after = cuts.get(k, 0)
        hit, frames = entries[k]['hit'], motions[k]['frames']
        duration = (lead + frames - 1) * PACE; count = math.ceil(duration - 1e-3) + 1
        poses, slides, clocks = [], [], []
        for i in range(count):
            at = min(i, duration) / PACE
            poses.append(cut(way(at)))
            clocks.append(clock(at)); at = clocks[-1]
            j = (ease(at / (lead + 10)) if 'phase' in own and after else ease((at - lead + 5) / 10)) if before else 1
            slides.append([hands(k, at - lead, s) * j + (hands(before, entries[before]['hit'][1] + after + at, s) * (1 - j) if before else 0) for s in 'rl'])
            if k in own.get('grips', {}): continue
            idle = np.array(own['slides'])
            out = ease((at - lead - hit[1] - 0.35 * (frames - hit[1])) / (0.6 * (frames - hit[1])))
            slides[-1] = np.array(slides[-1]) * (1 - out) + idle * out
            if not before:
                t = ease(at / 14); slides[-1] = slides[-1] * t + (idle if k != 'rip' else np.array(own['guardSlides'])) * (1 - t)
        poses, slides = np.array(poses), np.array(slides)
        window = range(math.ceil((lead + hit[0]) * PACE - 1e-3), math.floor((lead + hit[1]) * PACE - 1e-3) + 1)

        reach = own.get('strike', [0, model])

        def off(i):
            b, t = poses[i] - EYE; along = (t - b) / model
            low, high = (model * 0.85, model) if k in mocap_thrusts else reach.get(k, [0, model]) if isinstance(reach, dict) else reach
            b, t = b + along * low, b + along * high; d = (t - b)[:2]
            return b[:2] + d * np.clip(-b[:2] @ d / max(d @ d, 1e-9), 0, 1)

        def miss(i):
            return float(np.linalg.norm(off(i)))
        deepest = max(poses[i][1][2] for i in window) if k in mocap_thrusts else -9
        peak = min((i for i in window if poses[i][1][2] > deepest - 0.2), key=miss)
        # What is left there goes out over the frames round the peak.
        first_miss = miss(peak)
        for _ in range(3):
            poses = poses - np.append(off(peak), 0) * np.exp(-0.5 * ((np.arange(count) - peak) / 5) ** 2)[:, None, None]
        print(f'{name}: {count} frames, window {window[0]}-{window[-1]}, peak {peak}, corrected {first_miss:.4f}, miss {miss(peak):.4f}, tip z {poses[peak][1][2]:.2f}')
        clips.append(dict(id=k, frames=count, peak=peak, butt=poses[:, 0].round(5).ravel().tolist(), tip=poses[:, 1].round(5).ravel().tolist(), right=slides[:, 0].round(4).tolist(), left=slides[:, 1].round(4).tolist(), still=k in own.get('still', []) or k in own.get('grips', {}), given=k in own.get('grips', {}), **(dict(clock=np.round(clocks, 3).tolist()) if k in own.get('snap', {}) else {})))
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
    if 'phase' in own:
        ways = {k: swung(k) for k in ids}
        for n, k in enumerate(ids):
            gone = cuts.get(k, 0)
            lead = max(chain[k] - entries[previous]['hit'][1] - gone, 0) if previous else 0

            def joined(at):
                f = at - lead
                # A clip that takes over in the middle of the way back begins exactly where the one before is.
                t = ease(at / (lead + 10)) if gone else ease((f + 4) / (16 if 'follow' in own else 10))
                return lay(ways[previous](entries[previous]['hit'][1] + gone + at), ways[k](max(f, 0)), t) if previous else ways[k](f)
            result[k] = emit(f'Attack{n}', k, lead, previous, joined)
            previous = k

    for n, k in enumerate(ids if 'phase' not in own else []):
        hit = entries[k]['hit']; lead = max(chain[k] - entries[previous]['hit'][1] - cuts.get(k, 0), 0) if previous else 0
        way = series if k == ids[-1] else recovery(k)
        begin = start[previous] + entries[previous]['hit'][1] + cuts.get(k, 0) if previous else 0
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
            a, b = ease(f / own.get('guardIn', 14)), ease((f - 62) / (frames - 62))
            onward = np.array([0, 0, own['push'].get('rip', 0) * math.exp(-0.5 * (max(entries['rip']['hit'][0] - f, 0, f - entries['rip']['hit'][1]) / 7) ** 2)])
            if 'phase' in own:
                if 'clear' in own: onward = onward + np.array(own['clear']['by']) * math.exp(-0.5 * ((f - own['clear']['at']) / own['clear']['wide']) ** 2)
                keys.append((f, lay(lay(guard, captured('rip', f) + onward, ease(f / (entries['rip']['hit'][0] * 0.6))), rest, b), 0.25))
                continue
            if 'guardIn' in own:
                keys.append((f, lay(lay(guard, captured('rip', f) + onward, a), rest, b), 0.25))
                continue
            keys.append((f, (captured('rip', f) + onward + (guard - captured('rip', 0)) * (1 - a)) * (1 - b) + rest * b, 0.25))
        keys += [(frames - 1, rest, 1), (frames, rest, 1), (frames + 3, rest, 1)]
        result['rip'] = emit('Riposte', 'rip', 0, None, followed('rip', track(keys, -8, frames + 3, own.get('stiffnessRip', 0.5))))

    json.dump(dict(length=model, clips=clips), open(os.path.join(folder, 'fp_path.json'), 'w'))

    if '--table' in sys.argv:
        for k, p in result.items():
            speed = np.linalg.norm(np.diff(p[:, 1], axis=0, prepend=p[:1, 1]), axis=1) * FPS
            for i, (b, t) in enumerate(p):
                s = (t - EYE)[:2] / max((t - EYE)[2], .05) * FOCAL
                print(k, i, t.round(2), f'{speed[i]:.1f}', (960 + s[0]).round(), (540 - s[1]).round(), b.round(2))


main()
