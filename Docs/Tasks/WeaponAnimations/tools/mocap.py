"""Footage mocap: joints marked on gridded crops of the calibrated views -> 3D joints.
Marks are in CROP IMAGE PIXELS (what you see in the crop written by `crop`), per view.
  py mocap.py crop  out.jpg <view>:<absFrame> [...]          gridded crop(s), grid labels = crop pixels
  py mocap.py check out.jpg keys.json <key> <view>           your 2D marks of one view drawn over its crop
  py mocap.py fit   keys.json                                3D joints, residuals (source px), bone lengths
  py mocap.py overlay out.jpg keys.json <key> [views]        triangulated skeleton reprojected onto the views
"""
import cv2, sys, json, numpy as np
VID = "D:/GameDevelopment/animations_refs/All Hitboxes and Attacks Datamined_ Dark and Darker.mp4"
W, H = 1920, 1080
SC = {"front": 1.6, "side": 1.6, "top": 2.4}
# model space (Unity): character at the origin facing +Z, +X = its right, metres. pos, look-at, vertical fov
CAMS = {"front": ((0, 1.63, 3.46), (0, 1.09, 0), 54.2), "side": ((2.94, 1.6, 0.63), (-0.03, 1.09, 0.51), 60.5), "top": ((-0.003, 4.556, 1.01), (-0.004, 0, 0.655), 62.6)}
BOX = {"front": (680, 130, 1260, 980), "side": (420, 100, 1140, 950), "top": (700, 130, 1200, 630)}
JOINTS = ["head", "neck", "rsh", "lsh", "rel", "lel", "rwr", "lwr", "pel", "rhip", "lhip", "rkn", "lkn", "ran", "lan", "rtoe", "ltoe", "wb", "wt"]
BONES = [("head", "neck"), ("neck", "rsh"), ("neck", "lsh"), ("rsh", "rel"), ("rel", "rwr"), ("lsh", "lel"), ("lel", "lwr"), ("neck", "pel"), ("pel", "rhip"), ("pel", "lhip"), ("rhip", "rkn"), ("rkn", "ran"), ("ran", "rtoe"), ("lhip", "lkn"), ("lkn", "lan"), ("lan", "ltoe"), ("wb", "wt")]
GROUND = {"ran": 0.09, "lan": 0.09, "rtoe": 0.03, "ltoe": 0.03}
def basis(cam):
    p, t, fov = np.array(cam[0], float), np.array(cam[1], float), cam[2]
    f = t - p; f /= np.linalg.norm(f); r = np.cross([0, 1, 0], f); r /= np.linalg.norm(r); u = np.cross(f, r)
    return p, r, u, f, (H / 2) / np.tan(np.radians(fov) / 2)
def project(cam, P):
    p, r, u, f, F = basis(cam); d = np.asarray(P, float) - p; z = d @ f
    return np.stack([W / 2 + (d @ r) / z * F, H / 2 - (d @ u) / z * F], -1)
def ray(cam, xy):
    p, r, u, f, F = basis(cam); d = f + r * (xy[0] - W / 2) / F - u * (xy[1] - H / 2) / F
    return p, d / np.linalg.norm(d)
def src(view, q): return (BOX[view][0] + q[0] / SC[view], BOX[view][1] + q[1] / SC[view])
def img(view, q): return ((q[0] - BOX[view][0]) * SC[view], (q[1] - BOX[view][1]) * SC[view])
def triangulate(obs):  # obs: {view: source px} -> point closest to all rays, worst residual in source px
    A = np.zeros((3, 3)); b = np.zeros(3)
    for v, xy in obs.items():
        p, d = ray(CAMS[v], xy); M = (np.eye(3) - np.outer(d, d)) * (0.4 if v == "top" and len(obs) > 2 else 1); A += M; b += M @ p
    P = np.linalg.solve(A, b)
    return P, max(np.linalg.norm(project(CAMS[v], P) - np.array(xy)) for v, xy in obs.items())
def frame(n):
    c = cv2.VideoCapture(VID); c.set(1, n); ok, f = c.read(); return f
def text(g, s, x, y, c=(0, 255, 255)):
    cv2.putText(g, s, (x, y), 0, 0.42, (0, 0, 0), 3); cv2.putText(g, s, (x, y), 0, 0.42, c, 1)
def crop(view, n, pts=None, gamma=0.7, grid=True):
    x0, y0, x1, y1 = BOX[view]; S = SC[view]
    g = cv2.resize(frame(n)[y0:y1, x0:x1], None, fx=S, fy=S, interpolation=cv2.INTER_CUBIC)
    g = (255 * (g / 255.0) ** gamma).astype(np.uint8)
    if grid:
        for x in range(100, g.shape[1], 100):
            cv2.line(g, (x, 0), (x, g.shape[0]), (255, 255, 255), 1)
            for y in (13, g.shape[0] - 5): text(g, str(x), x + 3, y)
        for y in range(100, g.shape[0], 100):
            cv2.line(g, (0, y), (g.shape[1], y), (255, 255, 255), 1)
            for x in (2, g.shape[1] - 34): text(g, str(y), x, y - 3)
        for x in range(0, g.shape[1], 20):
            for y in range(0, g.shape[0], 20):
                if x % 100 == 0 or y % 100 == 0: g[y:y + 2, x:x + 2] = (0, 255, 255)
    text(g, f"{view} frame {n}", g.shape[1] // 2 - 60, 30, (255, 255, 255))
    if pts is not None: draw(g, pts)
    return g
def draw(g, pts):
    col = lambda n: (0, 0, 255) if n[0] == "r" else (255, 128, 0) if n[0] == "l" else (0, 255, 0) if n[0] == "w" else (255, 0, 255)
    for a, b in BONES:
        if a in pts and b in pts: cv2.line(g, tuple(int(v) for v in pts[a]), tuple(int(v) for v in pts[b]), col(b), 1)
    for n, q in pts.items():
        t = (int(q[0]), int(q[1])); cv2.circle(g, t, 3, col(n), -1); cv2.circle(g, t, 4, (255, 255, 255), 1); text(g, n, t[0] + 6, t[1] - 4, (255, 255, 255))
def solve(path):
    d = json.load(open(path)); out = {}
    for k, views in d["keys"].items():
        P = {}; res = {}
        for j in JOINTS:
            obs = {v: src(v, views[v][j]) for v in CAMS if j in views.get(v, {})}
            if len(obs) >= 2: P[j], res[j] = triangulate(obs)
            elif len(obs) == 1 and j in GROUND and j not in views.get("air", []):  # a planted foot seen by one camera: its ray down to the floor
                (v, xy), = obs.items(); p, dr = ray(CAMS[v], xy); P[j] = p + dr * (GROUND[j] - p[1]) / dr[1]; res[j] = -1
        out[k] = (P, res)
    return d, out
def stack(tiles):
    h = max(t.shape[0] for t in tiles)
    return np.hstack([cv2.copyMakeBorder(t, 0, h - t.shape[0], 0, 6, cv2.BORDER_CONSTANT) for t in tiles])
if __name__ == "__main__":
    cmd = sys.argv[1]
    if cmd == "crop":
        cv2.imwrite(sys.argv[2], stack([crop(v.split(":")[0], int(v.split(":")[1])) for v in sys.argv[3:]]), [1, 88])
    if cmd == "check":
        d = json.load(open(sys.argv[3])); k, v = sys.argv[4], sys.argv[5]
        cv2.imwrite(sys.argv[2], crop(v, d["start"][v] + int(float(k)), pts=d["keys"][k].get(v, {})), [1, 88])
    if cmd == "fit":
        d, out = solve(sys.argv[2]); L = {}
        for k, (P, res) in out.items():
            print("key", k, " ".join(f"{j}=({p[0]:+.2f},{p[1]:.2f},{p[2]:+.2f})e{res[j]:.0f}" for j, p in P.items()))
            bad = [f"{j}:{res[j]:.0f}px" for j in P if res[j] > 8]; miss = [j for j in JOINTS if j not in P]
            if bad or miss: print("   !! residual over 8 px:", " ".join(bad), "| not solved:", " ".join(miss))
            for a, b in BONES:
                if a in P and b in P: L.setdefault((a, b), {})[k] = np.linalg.norm(P[a] - P[b])
        print("bone lengths (median; keys off by more than 12%):")
        for (a, b), v in L.items():
            m = np.median(list(v.values())); off = [f"{k}:{x:.2f}" for k, x in v.items() if abs(x - m) > 0.12 * m]
            print(f"   {a}-{b} {m:.3f}", " ".join(off))
    if cmd == "overlay":
        d, out = solve(sys.argv[3]); k = sys.argv[4]; P, res = out[k]
        views = sys.argv[5].split(",") if len(sys.argv) > 5 else ["front", "side"]
        cv2.imwrite(sys.argv[2], stack([crop(v, d["start"][v] + int(float(k)), pts={j: img(v, project(CAMS[v], p)) for j, p in P.items()}, grid=False) for v in views]), [1, 88])
