"""The first-person clip of video 2 as a fourth camera: the eyes ride on the head joint and keep their aim.
  py fp.py fit cam.json mocap.json marks1.json [marks2.json ...]   camera (eye offset from the head joint, pitch, yaw, fov) + the video frame of frame 0 of every motion
  py fp.py check out.jpg cam.json mocap.json marks.json <key>      the captured weapon and arm drawn over the footage frame of a key
Marks (v2.py, FP_BRIEF.md) are full-frame pixels: wt, wc/h1/h2 (points of the shaft's axis), fist, rwr, rel."""
import cv2, sys, json, numpy as np, v2
from scipy.optimize import least_squares
W, H = 1920, 1080
SIGMA = {"wt": 1.0, "wb": 1.0, "line": 1.0, "fist": 2.5, "rwr": 3.0, "rel": 4.0, "lwr": 3.0, "lel": 4.0}  # in units of 10 px; only the weapon hand's wrist/elbow count (mocap.json "hand")
def load(path):
    d = json.load(open(path)); J = d["joints"]
    return d, {m["id"]: np.array(m["data"], float).reshape(m["frames"], len(J), 3) for m in d["motions"]}, {j: i for i, j in enumerate(J)}
def at(a, t):  # joints at a fractional frame, held at the ends
    t = float(np.clip(t, 0, len(a) - 1)); i = min(int(t), len(a) - 2); return a[i] + (a[i + 1] - a[i]) * (t - i)
def axes(pitch, yaw):
    p, y = np.radians(pitch), np.radians(yaw); f = np.array([np.sin(y) * np.cos(p), -np.sin(p), np.cos(y) * np.cos(p)]); r = np.array([np.cos(y), 0, -np.sin(y)])
    return r, np.cross(f, r), f
def project(cam, head, P):  # cam = [dx, dy, dz, pitch, yaw, fov]
    r, u, f = axes(cam[3], cam[4]); d = np.asarray(P, float) - (head + cam[:3]); z = np.maximum(d @ f, 1e-3); F = H / 2 / np.tan(np.radians(cam[5]) / 2)
    return np.stack([W / 2 + (d @ r) / z * F, H / 2 - (d @ u) / z * F], -1), d @ f
def shaft(cam, q, JI, grip, n=24):  # points of the weapon's axis that are in front of the eyes
    pts = q[JI["wb"]] + np.linspace(0, 1, n)[:, None] * (q[JI["wt"]] - q[JI["wb"]]); xy, z = project(cam, q[JI["head"]], pts)
    return xy[z > 0.08]
def residuals(x, sets, data, JI, grip, hand="r"):
    cam, out = x[:6], []
    for i, d in enumerate(sets):
        a = data[d["motion"]]
        for k, marks in d["keys"].items():
            q = at(a, d["frames"][k] - x[6 + i]); head = q[JI["head"]]; line = shaft(cam, q, JI, grip)
            for name, m in marks.items():
                m = np.array(m, float)
                if name in ("wc", "h1", "h2"):
                    if len(line) < 2: out.append(30.0); continue  # the shaft is seen, so a capture that has it behind the eyes is far off
                    a0, b0 = line[0], line[-1]; n = np.array([-(b0 - a0)[1], (b0 - a0)[0]]); out.append((m - a0) @ n / (np.linalg.norm(n) + 1e-6) / 10 / SIGMA["line"])
                elif name in ("wt", "wb", "fist", hand + "wr", hand + "el"):  # wb: the other end of a staff (hand "none"), when that is the end in view
                    P = q[JI["wb"]] + (q[JI["wt"]] - q[JI["wb"]]) * grip if name == "fist" else q[JI[name]]
                    xy, z = project(cam, head, P)
                    out.extend((xy - m) / 10 / SIGMA[name] if z > 0.08 else (30.0, 30.0))
    return np.array(out)
def fit(cam_path, mocap_path, mark_paths):
    file, data, JI = load(mocap_path); grip = file["grip"] / file["length"]; sets = [json.load(open(p)) for p in mark_paths]; best = None
    t0 = [min(d["frames"][k] - int(k) for k in d["frames"]) for d in sets]
    for shift in (-6, -3, 0, 3, 6):
        x0 = np.array([0, 0.07, 0.1, 10, 0, 58.7] + [t + shift for t in t0], float)
        lo = [-0.15, -0.1, -0.1, -15, -15, 45] + [t - 14 for t in t0]; hi = [0.15, 0.25, 0.3, 35, 15, 80] + [t + 14 for t in t0]
        r = least_squares(residuals, x0, bounds=(lo, hi), loss="soft_l1", f_scale=1.5, args=(sets, data, JI, grip, file.get("hand", "r")), diff_step=1e-3)
        if best is None or r.cost < best.cost: best = r
    x = best.x; res = np.abs(residuals(x, sets, data, JI, grip, file.get("hand", "r"))) * 10
    out = {"eye": [round(v, 4) for v in x[:3]], "pitch": round(x[3], 2), "yaw": round(x[4], 2), "fov": round(x[5], 2), "start": {d["motion"]: round(x[6 + i], 2) for i, d in enumerate(sets)},
           "view": "fp_%.2f_%.3f_%.3f_%.3f_%.2f_%.2f" % (x[5], x[0], x[1], x[2], x[3], x[4])}
    json.dump(out, open(cam_path, "w"), indent=1); print(out); print("residual px (weighted): median %.1f, 90%% %.1f, n %d" % (np.median(res), np.percentile(res, 90), len(res)))
def check(out, cam_path, mocap_path, mark_path, key):
    c = json.load(open(cam_path)); cam = np.array(c["eye"] + [c["pitch"], c["yaw"], c["fov"]]); file, data, JI = load(mocap_path); d = json.load(open(mark_path))
    n = d["frames"][key]; q = at(data[d["motion"]], n - c["start"][d["motion"]]); g = cv2.resize(v2.frame(n), (W, H)); head = q[JI["head"]]
    line = shaft(cam, q, JI, file["grip"] / file["length"])
    if len(line) > 1: cv2.polylines(g, [line.astype(np.int32)], False, (0, 255, 0), 3)
    for name, col in (("wt", (0, 255, 0)), ("rwr", (0, 0, 255)), ("rel", (0, 0, 255)), ("lwr", (255, 128, 0))):
        xy, z = project(cam, head, q[JI[name]])
        if z > 0.08: cv2.circle(g, (int(xy[0]), int(xy[1])), 9, col, 2); cv2.putText(g, name, (int(xy[0]) + 10, int(xy[1])), 0, 0.7, col, 2)
    for name, m in d["keys"].get(key, {}).items(): cv2.drawMarker(g, (int(m[0]), int(m[1])), (0, 255, 255), cv2.MARKER_CROSS, 22, 2); cv2.putText(g, name, (int(m[0]) + 8, int(m[1]) - 8), 0, 0.6, (0, 255, 255), 2)
    cv2.putText(g, f"{d['motion']} key {key} = frame {n - c['start'][d['motion']]:.1f}", (700, 1040), 0, 0.9, (255, 255, 255), 2); cv2.imwrite(out, cv2.resize(g, (960, 540)), [1, 85])
if __name__ == "__main__":
    if sys.argv[1] == "fit": fit(sys.argv[2], sys.argv[3], sys.argv[4:])
    if sys.argv[1] == "check": check(*sys.argv[2:7])
