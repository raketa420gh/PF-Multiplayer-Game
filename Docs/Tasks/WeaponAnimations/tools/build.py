"""Marks -> mocap.json for FootageMocap: the skeleton of every frame, model space, metres.
  py build.py out.json <weapon.json> id=frames:keys1.json+keys2.json ...
The keys of a motion are solved together (fit.py), then every frame is made between them: feet stand still while they
stand, the trunk moves smoothly, limbs keep their length (the elbow and the knee are placed between the ends of the limb),
the weapon rides in the fist. weapon.json: {"prefab", "length", "grip", "palmDepth", "open", "lean"}, optional "accel".
"""
import json, sys, numpy as np, mocap, fit
from scipy.interpolate import PchipInterpolator, Akima1DInterpolator
from scipy.ndimage import gaussian_filter1d
JI = fit.JI
SLOW = {"head": 1.5, "neck": 1.5, "rsh": 1.5, "lsh": 1.5, "pel": 2.0, "rhip": 2.0, "lhip": 2.0, "rkn": 2.0, "lkn": 2.0, "lel": 1.0, "lwr": 1.0}  # frames of smoothing
STILL = 0.025  # a foot that stays within this over a run of keys stands still there
RAMP = 5       # frames over which a hand lets go of the haft or takes it again (weapon.json "offhand"): inside the frames it is off
SLIDE = 3.0    # frames of smoothing of where such a hand sits along the haft: the footage's slide stays, the marks' jitter goes

def plateaus(p):  # runs of keys within STILL of each other become one place
    p = p.copy(); i = 0
    while i < len(p):
        j = i
        while j + 1 < len(p) and np.abs(p[i:j + 2] - p[i:j + 2].mean(0)).max() < STILL: j += 1
        p[i:j + 1] = p[i:j + 1].mean(0); i = j + 1
    return p

def between(a, b, hint, la, lb):  # the middle joint of a limb with these bone lengths, on the side the hint is on
    d = b - a; dist = np.linalg.norm(d, axis=1, keepdims=True); reach = np.minimum(dist, (la + lb) * 0.999); u = d / dist
    along = (la * la - lb * lb + reach * reach) / (2 * reach); out = np.sqrt(np.maximum(la * la - along * along, 0))
    side = hint - a; side -= u * (side * u).sum(1, keepdims=True); n = np.linalg.norm(side, axis=1, keepdims=True)
    return a + u * along + side / np.maximum(n, 1e-6) * out

def smooth_dirs(v, sigma):
    v = gaussian_filter1d(v, sigma, axis=0, mode="nearest"); return v / np.linalg.norm(v, axis=1, keepdims=True)

def marks_px(m, D, joints, n):  # median / p90 px of these joints' marks against the frames built (keys at their frames)
    e = [np.linalg.norm(mocap.project(mocap.CAMS[v], D[JN][min(int(round(m.t[k // fit.N])), n - 1)]) - q) for v, (idx, xy, w) in m.marks.items() for k, q in zip(idx, xy) if (JN := fit.J[k % fit.N]) in joints]
    return (np.median(e), np.percentile(e, 90)) if e else (0, 0)

def onhaft(D, weapon, m, n, L):
    """weapon.json "offhand": {hand: {motion: [[first, last], ...]}} = the frames a hand other than the fixed grip ("hand") holds the
    haft. There its wrist goes where a fist on the haft puts it: fit.WRIST off the fist's middle, square to the haft, on the side the
    marks have it, the fist where along the haft the marks have it, smoothed (a slide stays); off the haft the marks stand, eased
    over RAMP frames. The elbow goes between. Returns per hand mocap.json "hands": "on" (0..1) and "at" (the fist's middle, metres from wb)."""
    out = {}; u = D["wt"] - D["wb"]; u /= np.linalg.norm(u, axis=1, keepdims=True); f = np.arange(n)
    def square(p): d = p - D["wb"]; return d - u * (d * u).sum(1, keepdims=True)  # from the haft's line to p
    for s, spans in weapon["offhand"].items():
        on = np.zeros(n, bool)
        for a, b in spans.get(m.d["motion"], []): on[max(a, 0):b + 1] = True
        w = np.clip(1 - np.abs(f[:, None] - f[on][None, :]).min(1) / (RAMP + 1), 0, 1) if on.any() else np.zeros(n); w = w * w * (3 - 2 * w)
        wr, el, sh = D[s + "wr"], D[s + "el"], D[s + "sh"]; px0 = marks_px(m, D, (s + "el", s + "wr"), n)
        at = np.clip(((wr - D["wb"]) * u).sum(1), 0, weapon["length"])
        if on.any(): at = np.interp(f, f[on], at[on])  # off the haft: where it lets go / takes it again, so a blend has a target
        at = gaussian_filter1d(at, SLIDE, mode="nearest"); side = square(wr)
        side = smooth_dirs(side / np.maximum(np.linalg.norm(side, axis=1, keepdims=True), 1e-6), 2.0); side -= u * (side * u).sum(1, keepdims=True)
        side /= np.linalg.norm(side, axis=1, keepdims=True)  # smoothed over time, then square to the haft of its own frame again
        before = np.abs(np.linalg.norm(square(wr), axis=1) - fit.WRIST)
        D[s + "wr"] = wr + (D["wb"] + u * at[:, None] + side * fit.WRIST - wr) * w[:, None]
        la, lb = L[(s + "sh", s + "el")], L[(s + "el", s + "wr")]; D[s + "el"] = between(sh, D[s + "wr"], el, la, lb)
        after = np.abs(np.linalg.norm(square(D[s + "wr"]), axis=1) - fit.WRIST); over = np.linalg.norm(D[s + "wr"] - sh, axis=1) - (la + lb)
        px1 = marks_px(m, D, (s + "el", s + "wr"), n); step = np.abs(np.diff(at))[on[1:] & on[:-1]]; off = np.flatnonzero(w < 0.5)
        runs = [f"{r[0]}-{r[-1]}" for r in np.split(off, np.flatnonzero(np.diff(off) > 1) + 1) if len(r)]
        print(f"  {s} hand on the haft {on.sum()}/{n} frames, off {','.join(runs) or 'none'}; fist off the haft (on frames) median {np.median(before[on]) * 100 if on.any() else 0:.1f} max {before[on].max() * 100 if on.any() else 0:.1f} cm -> {after[on].max() * 100 if on.any() else 0:.1f}; "
              f"at {at[on].min() if on.any() else 0:.2f}..{at[on].max() if on.any() else 0:.2f} m, slide {step.sum():.2f} m (max {step.max() if len(step) else 0:.3f} m/frame); {s}el+{s}wr marks {px0[0]:.1f}/{px0[1]:.1f} -> {px1[0]:.1f}/{px1[1]:.1f} px; "
              f"past the arm's reach {np.sum(over > 0.001)} frames (max {max(over.max(), 0) * 100:.1f} cm)")
        out[s] = {"on": w.round(3).tolist(), "at": at.round(4).tolist()}
    return out

def motion(paths, n, weapon):
    h = weapon.get("hand", "r"); slow = SLOW if h == "r" else {{"lel": "rel", "lwr": "rwr"}.get(j, j): s for j, s in SLOW.items()} if h == "l" else {j: s for j, s in SLOW.items() if j not in ("lel", "lwr")}  # the off arm is smoothed, not the weapon arm ("none": both arms hold the weapon by turns)
    k, acc = weapon.get("accel", 1), fit.ACCEL  # optional: how much faster than the mace the weapon arm, the weapon and the upper trunk may change speed (a dagger's snap thrust)
    if k != 1: fit.ACCEL = {j: a * (k if j in ("rel", "rwr", "wb", "wt", "rsh", "lsh", "neck", "head") else 1) for j, a in acc.items()}
    m = fit.Motion(paths, (weapon["length"], weapon["grip"]), h, weapon.get("offhand"))
    X = m.solve(); fit.ACCEL = acc; m.report(); t = m.t; T = np.clip(np.arange(n), t[0], t[-1]); D = {}
    for j in mocap.JOINTS:
        p = X[:, JI[j]]
        if j in fit.FEET: D[j] = PchipInterpolator(t, plateaus(p))(T)
        else:
            D[j] = Akima1DInterpolator(t, p)(T) if len(t) > 4 else PchipInterpolator(t, p)(T)
            if j in slow: D[j] = gaussian_filter1d(D[j], slow[j], axis=0, mode="nearest")
    L = {k: v[0] for k, v in fit.BONES.items()}
    # the pelvis is rigid; a foot is rigid and never under the floor
    across = D["rhip"] - D["lhip"]; across /= np.linalg.norm(across, axis=1, keepdims=True)
    D["rhip"] = D["pel"] + across * L[("pel", "rhip")]; D["lhip"] = D["pel"] - across * L[("pel", "lhip")]
    for s in "rl":
        an, toe = D[s + "an"], D[s + "toe"]; an[:, 1] = np.maximum(an[:, 1], fit.ANKLE); toe[:, 1] = np.maximum(toe[:, 1], fit.TOE)
        flat = toe - an; flat[:, 1] = 0; flat /= np.linalg.norm(flat, axis=1, keepdims=True); flat = smooth_dirs(flat, 2.0)  # where the foot points, seen from above
        drop = np.clip(an[:, 1] - toe[:, 1], -0.165, 0.165); D[s + "toe"] = an + flat * np.sqrt(0.165 ** 2 - drop ** 2)[:, None] - np.array([0, 1, 0]) * drop[:, None]
        # the knee: where the marks have it while the leg is bent, ahead of the foot's line when it is nearly straight
        hip, kn = D[s + "hip"], D[s + "kn"]; leg = an - hip; leg_u = leg / np.linalg.norm(leg, axis=1, keepdims=True)
        seen = kn - hip; seen -= leg_u * (seen * leg_u).sum(1, keepdims=True); bend = np.linalg.norm(seen, axis=1, keepdims=True)
        ahead = flat + across * (0.25 if s == "r" else -0.25); ahead -= leg_u * (ahead * leg_u).sum(1, keepdims=True); ahead /= np.linalg.norm(ahead, axis=1, keepdims=True)
        w = np.clip((bend - 0.03) / 0.06, 0, 1) * 0.7; pole = smooth_dirs(seen / np.maximum(bend, 1e-6) * w + ahead * (1 - w), 2.5)
        D[s + "kn"] = between(hip, an, hip + pole, L[(s + "hip", s + "kn")], L[(s + "kn", s + "an")])
        # the arm: the wrist is what the marks read best, the elbow goes between it and the shoulder
        sh, wr = D[s + "sh"], D[s + "wr"]; reach = wr - sh; far = np.linalg.norm(reach, axis=1, keepdims=True); arm = L[(s + "sh", s + "el")] + L[(s + "el", s + "wr")]
        D[s + "wr"] = sh + reach / far * np.minimum(far, arm * 0.995); D[s + "el"] = between(sh, D[s + "wr"], D[s + "el"], L[(s + "sh", s + "el")], L[(s + "el", s + "wr")])
    # the weapon rides in the fist: the fist stays by the wrist, the haft keeps its length
    haft = D["wt"] - D["wb"]; haft /= np.linalg.norm(haft, axis=1, keepdims=True); fist = D["wb"] + haft * weapon["grip"]
    if h != "none":  # "none": no fixed fist, the haft keeps its middle and its length
        off = fist - D[h + "wr"]; fist = D[h + "wr"] + off / np.linalg.norm(off, axis=1, keepdims=True) * fit.WRIST
    else: fist = (D["wb"] + D["wt"]) / 2 + haft * (weapon["grip"] - weapon["length"] / 2)
    D["wb"] = fist - haft * weapon["grip"]; D["wt"] = D["wb"] + haft * weapon["length"]
    hands = onhaft(D, weapon, m, n, L) if "offhand" in weapon else None
    slide = {s: np.linalg.norm(np.diff(D[s + "an"], axis=0), axis=1) for s in "rl"}
    print(f"  frames {n}: ankle travel R {slide['r'].sum():.2f} m (max {slide['r'].max() * 60:.2f} m/s), L {slide['l'].sum():.2f} m (max {slide['l'].max() * 60:.2f} m/s); heel lift R {D['ran'][:, 1].max() - fit.ANKLE:.2f}, L {D['lan'][:, 1].max() - fit.ANKLE:.2f}")
    trunk = D["neck"] - D["pel"]; pitch = np.degrees(np.arctan2(trunk[:, 2], trunk[:, 1])); print(f"  trunk pitch (forward +): first {pitch[0]:.1f}, min {pitch.min():.1f}, max {pitch.max():.1f}, last {pitch[-1]:.1f}")
    return {"id": m.d["motion"], "frames": n, "data": (np.stack([D[j] for j in mocap.JOINTS], 1) - [0, fit.FLOOR, 0]).round(4).reshape(-1).tolist(), **({"hands": hands} if hands else {})}  # the floor at zero

if __name__ == "__main__":
    weapon = json.load(open(sys.argv[2]))
    motions = [motion(a.split(":", 1)[1].split("+"), int(a.split("=")[1].split(":")[0]), weapon) for a in sys.argv[3:]]
    json.dump({**weapon, "joints": mocap.JOINTS, "motions": motions}, open(sys.argv[1], "w"))
    print(sys.argv[1], [(m["id"], m["frames"]) for m in motions])
