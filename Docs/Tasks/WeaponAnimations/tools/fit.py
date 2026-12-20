"""Marks of one motion -> ONE skeleton per key: every key is solved together with the others, as a body whose bones keep
their length, whose feet stand on the floor and stay where they stand, and which moves smoothly. A joint triangulated on
its own (mocap.py fit) takes all the noise of its marks; here a hidden or mis-read joint is held by its neighbours.
  py fit.py keys.json [more.json ...]      report: mark residuals per view, bone lengths, feet key by key
Marks of several files are merged joint by joint (later files win). Views: the cameras of mocap.CAMS, `air` = feet off the floor, `moves` = feet that stepped since the previous key.
"""
import json, sys, numpy as np, mocap, feet
from scipy.optimize import least_squares
from scipy.sparse import lil_matrix

J = mocap.JOINTS; JI = {j: i for i, j in enumerate(J)}; N = len(J)
# The golden skeleton of video 1 (the same character under every weapon), metres: (length, how hard it holds).
BONES = {("head", "neck"): (0.185, 0.01), ("neck", "rsh"): (0.225, 0.015), ("neck", "lsh"): (0.225, 0.015), ("rsh", "lsh"): (0.445, 0.015),
         ("rsh", "rel"): (0.335, 0.006), ("lsh", "lel"): (0.335, 0.006), ("rel", "rwr"): (0.30, 0.006), ("lel", "lwr"): (0.30, 0.006),
         ("neck", "pel"): (0.59, 0.02), ("pel", "rhip"): (0.125, 0.005), ("pel", "lhip"): (0.125, 0.005), ("rhip", "lhip"): (0.25, 0.005),
         ("rhip", "rkn"): (0.46, 0.02), ("lhip", "lkn"): (0.46, 0.02), ("rkn", "ran"): (0.43, 0.02), ("lkn", "lan"): (0.43, 0.02),
         ("ran", "rtoe"): (0.165, 0.006), ("lan", "ltoe"): (0.165, 0.006)}
LEG = 0.89                       # thigh + shin: where the knee sits along the leg is read worse than how long the leg is
FEET = ["ran", "lan", "rtoe", "ltoe"]
FLOOR = -0.03                    # the rug the skeleton stands on, in the measure of the cameras
ANKLE, TOE = FLOOR + 0.09, FLOOR + 0.01  # where a planted foot has its ankle and its toe tip
WEIGHT = {"rkn": 0.5, "lkn": 0.5, "ran": 1.5, "lan": 1.5, "rtoe": 1.5, "ltoe": 1.5}  # a knee is a wide knob read along the leg by guess, a foot is small and sharp
MARK = 4.0                       # px a mark is trusted to
WRIST = 0.075                    # the wrist's distance from the middle of the fist on the haft
# Metres per frame^2 a joint may change its speed by between keys before it costs: the trunk is heavy, the weapon is not.
ACCEL = {"pel": 0.0006, "rhip": 0.0006, "lhip": 0.0006, "neck": 0.0008, "head": 0.001, "rsh": 0.0015, "lsh": 0.0015, "rkn": 0.0015, "lkn": 0.0015,
         "rel": 0.006, "lel": 0.004, "rwr": 0.012, "lwr": 0.006, "wb": 0.02, "wt": 0.06, "ran": 0.002, "lan": 0.002, "rtoe": 0.003, "ltoe": 0.003}

def huber(r, d=1.0):  # as r while small, as sqrt(2 d |r|) when large: a wrong mark pulls by its side, not by its size
    return np.sign(r) * d * np.sqrt(2 * (np.sqrt(1 + (r / d) ** 2) - 1))

class Motion:
    def __init__(self, paths, weapon=(0.87, 0.13), hand="r", offhand=None):  # hand: "r" / "l" = the hand that holds the weapon (weapon.json "hand"); "none" = no fixed grip (a staff the hands hold, let go and slide on): only a key's "hold" list ties wrists to the shaft line. offhand: weapon.json "offhand" (build.onhaft): its keys inside a hand's on-frames hold that wrist as a "hold" list does
        sw = {"r": "l", "l": "r"}; self.wr = JI[hand + "wr"] if hand in sw else None; self.accel = ACCEL if hand != "l" else {(sw[j[0]] + j[1:] if j in ("rel", "rwr", "lel", "lwr") else j): a for j, a in ACCEL.items()}
        self.d = feet.merged(paths); self.keys = sorted(self.d["keys"], key=float); self.t = np.array([float(k) for k in self.keys])
        self.K = len(self.keys); self.length, self.grip = weapon
        self.marks = {v: ([], [], []) for v in mocap.CAMS}; self.shins = []; self.air = np.zeros((self.K, N), bool); self.moves = np.zeros((self.K, N), bool); self.hold = []
        for ki, k in enumerate(self.keys):
            views = self.d["keys"][k]
            for j in views.get("air", []): self.air[ki, JI[j]] = True
            for j in views.get("moves", []): self.moves[ki, JI[j]] = True  # optional: a foot that stepped since the previous key (on the floor in both): its stay-put cost to that key is dropped
            for s_ in views.get("hold", []): self.hold.append((ki, JI[s_ + "wr"]))  # optional: hands ("r", "l") on the shaft in this key
            for v in mocap.CAMS:
                for j, q in views.get(v, {}).items():
                    if j in JI: self.marks[v][0].append(ki * N + JI[j]); self.marks[v][1].append(mocap.src(v, q)); self.marks[v][2].append((0.63 if v == "top" else 1.0) * WEIGHT.get(j, 1.0))
                    elif j in ("rshin", "lshin"): self.shins.append((v, ki * N + JI[j[0] + "kn"], ki * N + JI[j[0] + "an"], mocap.src(v, q)))
        for s_, spans in (offhand or {}).items():
            for ki, t in enumerate(self.t):
                if any(a <= t <= b for a, b in spans.get(self.d["motion"], [])) and (ki, JI[s_ + "wr"]) not in self.hold: self.hold.append((ki, JI[s_ + "wr"]))
        self.marks = {v: (np.array(a, int), np.array(b, float).reshape(-1, 2), np.array(c, float)) for v, (a, b, c) in self.marks.items()}
        self.x0 = self.start()

    def start(self):  # every joint triangulated on its own; what no key shows comes from the keys around it
        X = np.full((self.K, N, 3), np.nan)
        for ki, k in enumerate(self.keys):
            views = self.d["keys"][k]
            for j in J:
                obs = {v: mocap.src(v, views[v][j]) for v in mocap.CAMS if j in views.get(v, {})}
                if len(obs) >= 2: X[ki, JI[j]] = mocap.triangulate(obs)[0]
                elif len(obs) == 1 and j in mocap.GROUND:
                    (v, xy), = obs.items(); p, dr = mocap.ray(mocap.CAMS[v], xy); X[ki, JI[j]] = p + dr * ((ANKLE if j.endswith("an") else TOE) - p[1]) / dr[1]
            for s_ in "rl":  # a foot seen whole in one view only: its other end is a foot's length away along that view's ray
                for one, two in ((s_ + "an", s_ + "toe"), (s_ + "toe", s_ + "an")):
                    obs = [(v, mocap.src(v, views[v][one])) for v in mocap.CAMS if one in views.get(v, {})]; far = [v for v in mocap.CAMS if two in views.get(v, {})]
                    if len(obs) == 1 and len(far) >= 2:
                        p, dr = mocap.ray(mocap.CAMS[obs[0][0]], obs[0][1]); q = X[ki, JI[two]]; along = (q - p) @ dr; off = np.linalg.norm(p + dr * along - q)
                        reach = np.sqrt(max(BONES[(s_ + "an", s_ + "toe")][0] ** 2 - off ** 2, 0)); ends = [p + dr * (along - reach), p + dr * (along + reach)]
                        X[ki, JI[one]] = min(ends, key=lambda e: e[2]) if one.endswith("an") else max(ends, key=lambda e: e[2])  # the heel is behind the toes
        for j in range(N):
            ok = ~np.isnan(X[:, j, 0])
            if not ok.any(): raise SystemExit(f"joint {J[j]} is not marked in any key")
            for c in range(3): X[~ok, j, c] = np.interp(self.t[~ok], self.t[ok], X[ok, j, c])
        return X

    def residuals(self, x, deps=None):
        X = x.reshape(-1, 3); out = []
        def add(r, *idx):  # idx: per residual, the joints (flat index key * N + joint) it depends on
            out.append(r)
            if deps is not None: deps.append(np.stack([np.asarray(i) for i in idx], 1))
        # the marks
        for v, (idx, xy, w) in self.marks.items():
            if len(idx): add(huber(((mocap.project(mocap.CAMS[v], X[idx]) - xy) * (w / MARK)[:, None]), 2.0).reshape(-1), np.repeat(idx, 2))
        for v, kn, an, q in self.shins:  # the lowest shin point seen lies on the line from the knee to the ankle
            a, b = mocap.project(mocap.CAMS[v], X[kn]), mocap.project(mocap.CAMS[v], X[an]); n = np.array([-(b - a)[1], (b - a)[0]]); n /= np.linalg.norm(n) + 1e-9
            add(huber(np.array([(np.array(q) - a) @ n]) / MARK, 2.0), np.array([kn]), np.array([an]))
        base = np.arange(self.K) * N
        # the bones keep their length
        for (a, b), (L, s) in BONES.items():
            add((np.linalg.norm(X[base + JI[a]] - X[base + JI[b]], axis=1) - L) / s, base + JI[a], base + JI[b])
        for s_ in "rl":
            hip, kn, an = (base + JI[s_ + n] for n in ("hip", "kn", "an"))
            add((np.linalg.norm(X[hip] - X[kn], axis=1) + np.linalg.norm(X[kn] - X[an], axis=1) - LEG) / 0.006, hip, kn, an)
        add((X[base + JI["pel"]] - (X[base + JI["rhip"]] + X[base + JI["lhip"]]) / 2).reshape(-1) / 0.006, np.repeat(base + JI["pel"], 3), np.repeat(base + JI["rhip"], 3), np.repeat(base + JI["lhip"], 3))
        # the weapon keeps its length, and the wrist stays by the fist
        haft = X[base + JI["wt"]] - X[base + JI["wb"]]; length = np.linalg.norm(haft, axis=1)
        add((length - self.length) / 0.005, base + JI["wb"], base + JI["wt"])
        if self.wr is not None:
            fist = X[base + JI["wb"]] + haft / length[:, None] * self.grip
            add((np.linalg.norm(X[base + self.wr] - fist, axis=1) - WRIST) / 0.015, base + self.wr, base + JI["wb"], base + JI["wt"])
        if self.hold:  # a wrist of a hand on the shaft stays a wrist's distance from the shaft's line, anywhere along it
            ki, w = (np.array(a) for a in zip(*self.hold)); b, t = ki * N + JI["wb"], ki * N + JI["wt"]; u = haft[ki] / length[ki][:, None]; d = X[ki * N + w] - X[b]
            add((np.linalg.norm(d - u * (d * u).sum(1, keepdims=True), axis=1) - WRIST) / 0.015, ki * N + w, b, t)
        # the floor: nothing under it, and a foot that is not in the air stands on it
        for j in FEET:
            y = X[base + JI[j], 1]; rest = ANKLE if j.endswith("an") else TOE; air = self.air[:, JI[j]]
            add(np.minimum(0, y - (rest - 0.015)) / 0.003, base + JI[j])
            add(np.where(air, 0, huber((y - rest) / (0.03 if j.endswith("an") else 0.012))), base + JI[j])
        # a foot stays where it stands: moves between keys cost by their size, so noise is not a move and a slide is
        for j in FEET:
            p = X[base + JI[j]]; still = ~(self.air[1:, JI[j]] | self.air[:-1, JI[j]] | self.moves[1:, JI[j]])
            add(np.where(still[:, None], huber((p[1:] - p[:-1]) / 0.008), 0).reshape(-1), np.repeat(base[1:] + JI[j], 3), np.repeat(base[:-1] + JI[j], 3))
        # the body does not change its speed at once
        if self.K > 2:
            h1 = (self.t[1:-1] - self.t[:-2])[:, None]; h2 = (self.t[2:] - self.t[1:-1])[:, None]
            for j in J:
                p = X[base + JI[j]]; a = 2 * ((p[2:] - p[1:-1]) / h2 - (p[1:-1] - p[:-2]) / h1) / (h1 + h2)
                add((a / self.accel[j]).reshape(-1), np.repeat(base[2:] + JI[j], 3), np.repeat(base[1:-1] + JI[j], 3), np.repeat(base[:-2] + JI[j], 3))
        return np.concatenate(out)

    def solve(self):
        deps = []; r0 = self.residuals(self.x0.ravel(), deps); S = lil_matrix((len(r0), self.x0.size), dtype=int); row = 0
        for block in deps:
            for joints in block:
                for jf in joints: S[row, jf * 3:jf * 3 + 3] = 1
                row += 1
        sol = least_squares(self.residuals, self.x0.ravel(), jac_sparsity=S, method="trf", x_scale=0.05, max_nfev=300)
        self.X = sol.x.reshape(self.K, N, 3); self.cost = (0.5 * (r0 ** 2).sum(), sol.cost)
        return self.X

    def report(self):
        X = self.X; print(f"{self.d['motion']}: {self.K} keys, cost {self.cost[0]:.0f} -> {self.cost[1]:.0f}")
        for v, (idx, xy, w) in self.marks.items():
            if not len(idx): continue
            e = np.linalg.norm(mocap.project(mocap.CAMS[v], X.reshape(-1, 3)[idx]) - xy, axis=1)
            worst = np.argsort(-e)[:4]
            print(f"  {v:5s} {len(e):4d} marks: median {np.median(e):.1f} px, p90 {np.percentile(e, 90):.1f}, max {e.max():.0f} |", " ".join(f"{self.keys[idx[i] // N]}:{J[idx[i] % N]}={e[i]:.0f}" for i in worst))
        for (a, b), (L, s) in BONES.items():
            l = np.linalg.norm(X[:, JI[a]] - X[:, JI[b]], axis=1)
            if abs(l - L).max() > 2.5 * s: print(f"  bone {a}-{b}: {l.min():.3f}..{l.max():.3f} (model {L})")
        for j in FEET: print(f"  {j:4s}", " ".join(f"{k}:({p[0]:+.2f},{p[1]:.2f},{p[2]:+.2f})" for k, p in zip(self.keys, X[:, JI[j]])))

if __name__ == "__main__":
    m = Motion(sys.argv[1:]); m.solve(); m.report()
