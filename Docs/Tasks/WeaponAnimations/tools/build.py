"""keys_*.json (marks) -> mocap.json for FootageMocap: joints of every frame, model space, metres."""
import json, sys, numpy as np, mocap
from scipy.interpolate import PchipInterpolator, UnivariateSpline
SLOW = {"head", "neck", "rsh", "lsh", "pel", "rhip", "lhip", "rkn", "lkn", "ran", "lan", "rtoe", "ltoe"}
LENGTH, GRIP = 0.87, 0.13
def track(frames, pts, n, slow):
    f = np.array(frames, float); p = np.array(pts); t = np.arange(n)
    if len(f) == 1: return np.repeat(p, n, 0)
    out = np.zeros((n, 3))
    for c in range(3):
        if slow and len(f) > 5:
            s = UnivariateSpline(f, p[:, c], k=3, s=len(f) * 0.012 ** 2); v = s(np.clip(t, f[0], f[-1]))
        else:
            v = PchipInterpolator(f, p[:, c])(np.clip(t, f[0], f[-1]))
        out[:, c] = v
    return out
def plant(frames, pts, tol=0.05):  # runs of keys where a foot stays put -> one place
    p = np.array(pts); i = 0
    while i < len(p):
        j = i
        while j + 1 < len(p) and np.linalg.norm(p[j + 1] - p[i:j + 1].mean(0)) < tol: j += 1
        if j > i: p[i:j + 1] = p[i:j + 1].mean(0)
        i = j + 1
    return list(p)
def motion(paths, frames=None):
    out = {}
    for path in paths:  # the keys of one motion may come in several files
        d, part = mocap.solve(path); out.update(part)
    keys = sorted(out, key=float)
    n = frames or int(float(keys[-1])) + 1; data = {}
    for j in mocap.JOINTS:
        fr = [float(k) for k in keys if j in out[k][0]]; pts = [out[k][0][j] for k in keys if j in out[k][0]]
        if not fr: raise SystemExit(f"{paths}: joint {j} is not solved in any key")
        if j in mocap.GROUND: pts = plant(fr, pts)
        data[j] = track(fr, pts, n, j in SLOW)
    for a, b in (("ran", "rtoe"), ("lan", "ltoe")):  # a toe keeps its distance from the ankle
        v = data[b] - data[a]; data[b] = data[a] + v / np.linalg.norm(v, axis=1, keepdims=True) * 0.17
    v = data["wt"] - data["wb"]; v /= np.linalg.norm(v, axis=1, keepdims=True)
    grip = data["wb"] + v * GRIP * np.linalg.norm(data["wt"] - data["wb"], axis=1, keepdims=True) / LENGTH  # the fist's place on the haft is what is seen best
    data["wb"] = grip - v * GRIP; data["wt"] = data["wb"] + v * LENGTH
    return {"id": d["motion"], "frames": n, "data": np.stack([data[j] for j in mocap.JOINTS], 1).round(4).reshape(-1).tolist()}, data
if __name__ == "__main__":
    # build.py out.json id=frames:keys1.json+keys2.json ...
    out = sys.argv[1]; motions = [motion(a.split(":", 1)[1].split("+"), int(a.split("=")[1].split(":")[0]))[0] for a in sys.argv[2:]]
    json.dump({"prefab": "FlangedMace", "grip": GRIP, "length": LENGTH, "joints": mocap.JOINTS, "motions": motions}, open(out, "w"))
    print(out, [(m["id"], m["frames"]) for m in motions])
