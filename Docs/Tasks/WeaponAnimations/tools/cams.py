"""Refits the side and top cameras of video 1 to the marks of whole motions (the front camera stays as the measure):
solve the motions, move a camera so its marks fall on the solved joints, solve again.
  py cams.py keysA.json+feetA.json keysB.json+feetB.json ...   prints the cameras to put into mocap.CAMS and the residuals by body part"""
import sys, json, numpy as np, mocap, fit
from scipy.optimize import least_squares
LOW = {"rkn", "lkn", "ran", "lan", "rtoe", "ltoe"}
def errors(motions, v):
    P = np.concatenate([m.X.reshape(-1, 3)[m.marks[v][0]] for m in motions]); xy = np.concatenate([m.marks[v][1] for m in motions])
    low = np.concatenate([[fit.J[i % fit.N] in LOW for i in m.marks[v][0]] for m in motions]); return P, xy, low
def report(motions):
    for v in mocap.CAMS:
        P, xy, low = errors(motions, v); e = mocap.project(mocap.CAMS[v], P) - xy; n = np.linalg.norm(e, axis=1)
        print(f"  {v:5s} all {np.median(n):.1f} px | legs {np.median(n[low]):.1f} px, mean offset ({e[low, 0].mean():+.1f}, {e[low, 1].mean():+.1f}) | upper {np.median(n[~low]):.1f} px, mean offset ({e[~low, 0].mean():+.1f}, {e[~low, 1].mean():+.1f})")
if __name__ == "__main__":
    motions = [fit.Motion(a.split("+")) for a in sys.argv[1:]]
    for m in motions: m.solve()
    print("before"); report(motions)
    for turn in range(12):
        for v in ("side", "top"):
            P, xy, low = errors(motions, v); c = mocap.CAMS[v]; x0 = np.array(list(c[0]) + list(c[1]) + [c[2]], float)
            def res(x): return fit.huber((mocap.project((x[:3], x[3:6], x[6]), P) - xy).ravel() / fit.MARK, 2.0)
            x = least_squares(res, x0).x; d = x[3:6] - x[:3]; x[3:6] = x[:3] + d * np.linalg.norm(np.array(c[1]) - np.array(c[0])) / np.linalg.norm(d)
            mocap.CAMS[v] = (tuple(x[:3].round(4)), tuple(x[3:6].round(4)), round(float(x[6]), 2))
        for m in motions: m.x0 = m.X.copy(); m.solve()
        if turn % 4 == 3: print("turn", turn + 1); report(motions)
    print(json.dumps({v: [[float(a) for a in c[0]], [float(a) for a in c[1]], float(c[2])] for v, c in mocap.CAMS.items()}))
    print(",".join(f"{v}=c_" + "_".join(str(float(a)) for a in list(c[0]) + list(c[1]) + [c[2]]) for v, c in mocap.CAMS.items()))
