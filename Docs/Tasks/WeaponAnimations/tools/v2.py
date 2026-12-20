"""Video 2 ("Every Melee Weapon Attack Pattern"): gridded crops and mark checks. Marks are FULL-FRAME pixels (1920x1080).
  py v2.py crop out.jpg <absFrame> [x0 y0 x1 y1 zoom]     part of the frame (default: all of it, zoom 0.75), grid labels = frame pixels
  py v2.py check out.jpg marks.json <key> [x0 y0 x1 y1 zoom]   the marks of a key over its frame (frame = marks["frames"][key])
"""
import cv2, sys, json, numpy as np, mocap
VID = "D:/GameDevelopment/animations_refs/Every Melee Weapon Attack Pattern _ Dark and Darker.mp4"
def frame(n):
    c = cv2.VideoCapture(VID); c.set(1, n); ok, f = c.read(); return f
def zoom(n, box=None, pts=None):
    x0, y0, x1, y1, z = box or (0, 0, 1920, 1080, 0.75)
    f = frame(n)[int(y0):int(y1), int(x0):int(x1)]
    g = cv2.resize(f, None, fx=z, fy=z, interpolation=cv2.INTER_CUBIC if z > 1 else cv2.INTER_AREA); g = (255 * (g / 255.0) ** 0.75).astype(np.uint8)
    step = 100 if z < 1.5 else 50 if z < 3 else 20; tick = step // 5
    for x in range(int(np.ceil(x0 / step)) * step, int(x1), step):
        X = int((x - x0) * z); cv2.line(g, (X, 0), (X, g.shape[0]), (255, 255, 255), 1); mocap.text(g, str(x), X + 3, 13); mocap.text(g, str(x), X + 3, g.shape[0] - 5)
    for y in range(int(np.ceil(y0 / step)) * step, int(y1), step):
        Y = int((y - y0) * z); cv2.line(g, (0, Y), (g.shape[1], Y), (255, 255, 255), 1); mocap.text(g, str(y), 2, Y - 3); mocap.text(g, str(y), g.shape[1] - 40, Y - 3)
    for x in range(int(np.ceil(x0 / tick)) * tick, int(x1), tick):
        for y in range(int(np.ceil(y0 / tick)) * tick, int(y1), tick):
            if x % step == 0 or y % step == 0: g[int((y - y0) * z):int((y - y0) * z) + 2, int((x - x0) * z):int((x - x0) * z) + 2] = (0, 255, 255)
    mocap.text(g, f"video 2 frame {n}", g.shape[1] // 2 - 70, 30, (255, 255, 255))
    if pts: mocap.draw(g, {j: ((q[0] - x0) * z, (q[1] - y0) * z) for j, q in pts.items()})
    return g
if __name__ == "__main__":
    if sys.argv[1] == "crop":
        box = [float(a) for a in sys.argv[4:9]] if len(sys.argv) > 8 else None
        cv2.imwrite(sys.argv[2], zoom(int(sys.argv[3]), box), [1, 88])
    if sys.argv[1] == "check":
        d = json.load(open(sys.argv[3])); k = sys.argv[4]; box = [float(a) for a in sys.argv[5:10]] if len(sys.argv) > 9 else None
        cv2.imwrite(sys.argv[2], zoom(d["frames"][k], box, d["keys"][k]), [1, 88])
