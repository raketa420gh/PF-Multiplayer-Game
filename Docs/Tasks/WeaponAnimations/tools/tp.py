"""The third-person clip of video 2 (a fixed camera in front of the character) as a camera of the capture.
  py tp.py fit cam.json mocap.json bounds marks1.json [marks2.json ...]   bounds "a1:20283,a2:20356,a3:20415" = the video frame each attack begins at
  py tp.py check out.jpg cam.json mocap.json marks.json <key>
The clip plays the attacks at its own pace (another character, another action speed): video frame = start[motion] + frame / pace.
Marks (v2.py, TP_BRIEF.md) are full-frame pixels of the capture's joints."""
import cv2, sys, json, numpy as np, mocap, v2, fp
from scipy.optimize import least_squares
SIGMA = {"wt": 2.0, "wb": 2.0, "rwr": 1.5, "rel": 1.5, "lwr": 1.5, "lel": 1.5}
def attack(bounds, n): return [m for m, s in bounds if n >= s][-1]
def cam_of(x): return (x[:3], x[3:6], x[6])
def residuals(x, sets, data, JI, bounds):
    out = []; ids = [m for m, _ in bounds]
    for d in sets:
        for k, marks in d["keys"].items():
            n = d["frames"][k]; m = attack(bounds, n); q = fp.at(data[m], (n - x[8 + ids.index(m)]) * x[7])
            for name, p in marks.items():
                if name in JI: out.extend((mocap.project(cam_of(x), q[JI[name]]) - np.array(p, float)) / 10 / SIGMA.get(name, 1.0))
    return np.array(out)
def fit(cam_path, mocap_path, bounds, mark_paths, fov=58.7):
    file, data, JI = fp.load(mocap_path); sets = [json.load(open(p)) for p in mark_paths]; bounds = [(b.split(":")[0], int(b.split(":")[1])) for b in bounds.split(",")]; best = None
    for pace in (1.0, 1.1, 1.2):
        for shift in (-6, 0, 6):
            x0 = np.array([0, 1.5, 4.5, 0, 1.0, 0, fov, pace] + [s + shift for _, s in bounds], float)
            lo = [-3, 0.5, 2, -1, 0.5, -0.01, fov - 0.01, 0.9] + [s - 25 for _, s in bounds]; hi = [3, 3, 9, 1, 1.5, 0.01, fov + 0.01, 1.3] + [s + 25 for _, s in bounds]
            r = least_squares(residuals, x0, bounds=(lo, hi), loss="soft_l1", f_scale=1.5, args=(sets, data, JI, bounds), diff_step=1e-3)
            if best is None or r.cost < best.cost: best = r
    x = best.x; res = np.abs(residuals(x, sets, data, JI, bounds)) * 10
    out = {"pos": [round(v, 3) for v in x[:3]], "target": [round(v, 3) for v in x[3:6]], "fov": fov, "pace": round(x[7], 4), "start": {m: round(x[8 + i], 2) for i, (m, _) in enumerate(bounds)}, "bounds": bounds,
           "view": "c_" + "_".join("%.3f" % v for v in x[:6]) + "_%.1f" % fov}
    json.dump(out, open(cam_path, "w"), indent=1); print(out); print("residual px (weighted): median %.1f, 90%% %.1f, n %d" % (np.median(res), np.percentile(res, 90), len(res)))
def check(out, cam_path, mocap_path, mark_path, key):
    c = json.load(open(cam_path)); file, data, JI = fp.load(mocap_path); d = json.load(open(mark_path)); n = d["frames"][key]; m = attack(c["bounds"], n)
    f = (n - c["start"][m]) * c["pace"]; q = fp.at(data[m], f); cam = (c["pos"], c["target"], c["fov"]); g = v2.frame(n).copy(); pts = {j: mocap.project(cam, q[JI[j]]) for j in JI}
    for a, b in mocap.BONES + [("wb", "wt")]: cv2.line(g, tuple(int(v) for v in pts[a]), tuple(int(v) for v in pts[b]), (0, 255, 0), 2)
    for name, p in d["keys"].get(key, {}).items(): cv2.drawMarker(g, (int(p[0]), int(p[1])), (0, 255, 255), cv2.MARKER_CROSS, 12, 2)
    cv2.putText(g, f"{m} frame {f:.1f}", (700, 1040), 0, 0.9, (255, 255, 255), 2); cv2.imwrite(out, g[150:930, 620:1320], [1, 88])
if __name__ == "__main__":
    if sys.argv[1] == "fit": fit(sys.argv[2], sys.argv[3], sys.argv[4], sys.argv[5:])
    if sys.argv[1] == "check": check(*sys.argv[2:7])
