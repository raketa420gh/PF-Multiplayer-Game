"""video.py out.webm keys.json frames folder title [hitFrom-hitTo] -> footage (top row) over our renders (bottom row), three cameras, frame by frame."""
import cv2, sys, json, numpy as np, mocap, compare
def build(out, keys, frames, folder, title, hit=None, h=380):
    d = json.load(open(keys)); caps = {}; w = None
    for f in range(frames):
        rows = []
        for src in ("footage", folder):
            tiles = []
            for v in ("front", "side", "top"):
                if src == "footage":
                    if v not in caps: caps[v] = cv2.VideoCapture(mocap.VID); caps[v].set(1, d["start"][v])
                    ok, im = caps[v].read()
                    im = (255 * (im / 255.0) ** 0.75).astype(np.uint8)
                else: im = compare.render(folder, d["motion"], v, f)
                x0, y0, x1, y1 = mocap.BOX[v]; t = cv2.resize(im[y0:y1, x0:x1], (int(h * (x1 - x0) / (y1 - y0)) // 2 * 2, h), interpolation=cv2.INTER_AREA); tiles.append(t)
            rows.append(np.hstack(tiles))
        g = np.vstack(rows)
        mocap.text(g, "Dark and Darker", 6, 16, (255, 255, 255)); mocap.text(g, title, 6, h + 16, (255, 255, 255))
        lab = f"{f:3d}" + ("  HIT" if hit and hit[0] <= f < hit[1] else ""); mocap.text(g, lab, g.shape[1] - 80, 16, (0, 255, 255) if "HIT" in lab else (255, 255, 255))
        if w is None: w = cv2.VideoWriter(out, cv2.VideoWriter_fourcc(*"VP90"), 60, (g.shape[1], g.shape[0]))
        w.write(g)
    w.release()
if __name__ == "__main__":
    hit = [int(x) for x in sys.argv[6].split("-")] if len(sys.argv) > 6 else None
    build(sys.argv[1], sys.argv[2], int(sys.argv[3]), sys.argv[4], sys.argv[5], hit)
