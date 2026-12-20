"""Feet pass: ankles and toes marked again in the side and top views, where the first pass had the front view only.
Marks are in the pixels of the standard crop of the view (the same as mocap.py), the zoomed crop here keeps that grid.
  py feet.py crop out.jpg <view> <absFrame> [x0 y0 x1 y1 zoom]   zoomed part of the standard crop, grid labels = standard crop pixels
  py feet.py check out.jpg main.json feet.json <key> <view>      the foot marks of a key (both files) over the zoomed crop
  py feet.py fit main.json feet.json                             feet triangulated from all marks: residuals, places key by key
main.json may be several files joined by + (a motion split between workers by frame range).
"""
import cv2, sys, json, numpy as np, mocap
FEET = ["ran", "lan", "rtoe", "ltoe"]
PART = {"side": (100, 560, 760, 1220, 2.0), "top": (100, 150, 950, 1000, 1.5), "front": (0, 660, 928, 1360, 1.5)}
def merged(paths):  # marks of several files, joint by joint; later files win
    out = None
    for p in [q for p in paths for q in p.split("+")]:  # main.json may be split by frame range: a.json+b.json
        d = json.load(open(p))
        if out is None: out = d; continue
        for k, views in d["keys"].items():
            for v, marks in views.items():
                if v == "air" or not isinstance(marks, dict): out["keys"].setdefault(k, {})[v] = marks
                else: out["keys"].setdefault(k, {}).setdefault(v, {}).update(marks)
    return out
def zoom(view, n, box=None, pts=None):
    x0, y0, x1, y1, z = box or PART[view]; S = mocap.SC[view]; bx, by = mocap.BOX[view][:2]
    f = mocap.frame(n)[int(by + y0 / S):int(by + y1 / S), int(bx + x0 / S):int(bx + x1 / S)]
    g = cv2.resize(f, (int((x1 - x0) * z), int((y1 - y0) * z)), interpolation=cv2.INTER_CUBIC); g = (255 * (g / 255.0) ** 0.6).astype(np.uint8)
    for x in range(int(np.ceil(x0 / 50)) * 50, int(x1), 50):
        X = int((x - x0) * z); cv2.line(g, (X, 0), (X, g.shape[0]), (255, 255, 255), 1); mocap.text(g, str(x), X + 3, 13); mocap.text(g, str(x), X + 3, g.shape[0] - 5)
    for y in range(int(np.ceil(y0 / 50)) * 50, int(y1), 50):
        Y = int((y - y0) * z); cv2.line(g, (0, Y), (g.shape[1], Y), (255, 255, 255), 1); mocap.text(g, str(y), 2, Y - 3); mocap.text(g, str(y), g.shape[1] - 40, Y - 3)
    for x in range(int(np.ceil(x0 / 10)) * 10, int(x1), 10):
        for y in range(int(np.ceil(y0 / 10)) * 10, int(y1), 10):
            if x % 50 == 0 or y % 50 == 0: g[int((y - y0) * z):int((y - y0) * z) + 2, int((x - x0) * z):int((x - x0) * z) + 2] = (0, 255, 255)
    mocap.text(g, f"{view} frame {n}", g.shape[1] // 2 - 60, 30, (255, 255, 255))
    if pts: mocap.draw(g, {j: ((q[0] - x0) * z, (q[1] - y0) * z) for j, q in pts.items()})
    return g
if __name__ == "__main__":
    cmd = sys.argv[1]
    if cmd == "crop":
        box = [float(a) for a in sys.argv[5:10]] if len(sys.argv) > 9 else None
        cv2.imwrite(sys.argv[2], zoom(sys.argv[3], int(sys.argv[4]), box), [1, 88])
    if cmd == "check":
        d = merged(sys.argv[3:5]); k, v = sys.argv[5], sys.argv[6]
        marks = {j: q for j, q in d["keys"][k].get(v, {}).items() if j in FEET + ["rkn", "lkn", "rshin", "lshin"]}
        cv2.imwrite(sys.argv[2], zoom(v, d["start"][v] + int(float(k)), pts=marks), [1, 88])
    if cmd == "fit":
        d = merged(sys.argv[2:4]); rows = {j: [] for j in FEET}
        for k in sorted(d["keys"], key=float):
            views = d["keys"][k]
            for j in FEET:
                obs = {v: mocap.src(v, views[v][j]) for v in mocap.CAMS if j in views.get(v, {})}
                if len(obs) >= 2: P, r = mocap.triangulate(obs)
                elif len(obs) == 1: (v, xy), = obs.items(); p, dr = mocap.ray(mocap.CAMS[v], xy); P = p + dr * (mocap.GROUND[j] - p[1]) / dr[1]; r = -1
                else: rows[j].append(f"  key {k:>5}: NOT MARKED"); continue
                flag = (" !! residual" if r > 8 else "") + (" !! one view only" if r < 0 else "") + (" !! under the floor" if P[1] < -0.03 else "")
                rows[j].append(f"  key {k:>5}: ({P[0]:+.2f}, {P[1]:.2f}, {P[2]:+.2f}) views {','.join(obs)} res {r:.0f}px{flag}")
        for j in FEET: print(j, "(x = the character's right, y = up, z = the way it faces; metres)"); print("\n".join(rows[j]))
