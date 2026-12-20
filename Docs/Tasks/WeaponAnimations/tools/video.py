"""The comparison video of a motion, frame by frame: video 1 (front, side, top) over our renders from the same cameras, next to
video 2 (first person, third person from the front) over our renders from its cameras.
  build(out, weaponDir, motion, folder, title)   folder holds the renders {motion}_{view}_{frame}.png (views front, side, top, fp, tp)
weaponDir holds motions.json, the keys (start frames of video 1), fp_cam.json and tp_cam.json (fp.py, tp.py: where the motion is in video 2)."""
import cv2, sys, json, os, numpy as np, mocap, compare, v2
from PIL import Image, ImageDraw, ImageFont
H = 400
TP_BOX = (680, 140, 1260, 920)
FONT = ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf", 17)
def label(g, s, x=8, y=6, color=(255, 255, 255)):
    im = Image.fromarray(g); d = ImageDraw.Draw(im); d.text((x + 1, y + 1), s, font=FONT, fill=(0, 0, 0)); d.text((x, y), s, font=FONT, fill=color[::-1]); g[:] = np.asarray(im)
def fit(im, box=None):
    if box: im = im[box[1]:box[3], box[0]:box[2]]
    return cv2.resize(im, (int(H * im.shape[1] / im.shape[0]) // 2 * 2, H), interpolation=cv2.INTER_AREA)
def lift(im): return (255 * (im / 255.0) ** 0.75).astype(np.uint8)
def render(folder, motion, view, f, old):  # ours: FootageMocap.Render names its files by the view, the game's motions (SwordFootage.Run) by the camera
    for p in (f"{folder}/{motion}_{view}_{f}.png", f"{folder}/g_{compare.OLD[motion]}_{old}_{f}.png"):
        if os.path.exists(p): return cv2.imread(p)
def square(folder, motion, view, f, old):  # a square render laid into a 1920x1080 frame, as the footage cameras see it
    r = render(folder, motion, view, f, old); full = np.zeros((1080, 1920, 3), np.uint8)
    if r is not None: full[:, 420:1500] = cv2.resize(r, (1080, 1080))
    return full
def wide(folder, motion, f):
    r = render(folder, motion, "fp", f, "fpd"); return np.zeros((1080, 1920, 3), np.uint8) if r is None else cv2.resize(r, (1920, 1080))
class Clip:  # frames of a video by number, read in order when they come in order
    def __init__(self, path): self.cap = cv2.VideoCapture(path); self.at = -1; self.last = None
    def get(self, n):
        if n != self.at:
            if n != self.at + 1: self.cap.set(1, n)
            ok, self.last = self.cap.read(); self.at = n
        return self.last
def build(out, folder_w, m, folder, title):
    d = json.load(open(f"{folder_w}/{m['keys']}")); mid = m["id"]; one = {v: Clip(mocap.VID) for v in ("front", "side", "top")}; two = Clip(v2.VID); w = None; views = mocap.views()
    cams = {k: json.load(open(f"{folder_w}/{k}_cam.json")) if os.path.exists(f"{folder_w}/{k}_cam.json") else None for k in ("fp", "tp")}
    for f in range(m["frames"]):
        top = [fit(lift(one[v].get(d["start"][v] + f)), mocap.BOX[v]) for v in ("front", "side", "top")]
        low = [fit(square(folder, mid, v, f, views[v]), mocap.BOX[v]) for v in ("front", "side", "top")]
        label(top[0], "Видео 1 · Dark and Darker"); label(low[0], title)
        for k, box, name in (("fp", None, "Видео 2 · от первого лица"), ("tp", TP_BOX, "Видео 2 · спереди")):
            c = cams[k]; ours = fit(wide(folder, mid, f) if k == "fp" else square(folder, mid, k, f, c["view"] if c else ""), box)
            if c and mid in c["start"]:
                n = int(round(c["start"][mid] + f / c.get("pace", 1.0))); ref = fit(two.get(n), box); label(ref, name)
                later = [s for s in c["start"].values() if s > c["start"][mid]]
                if later and n >= min(later): label(ref, "уже следующий удар комбо", 8, H - 30, (80, 200, 255))
            else: ref = np.zeros_like(ours); label(ref, name + ": этого движения в видео нет", 8, H // 2 - 10, (150, 150, 150))
            top.append(ref); low.append(ours)
        g = np.vstack([np.hstack(top), np.hstack(low)]); hit = m.get("hit") and m["hit"][0] <= f < m["hit"][1]
        label(g, f"{f:3d}" + ("  HIT" if hit else ""), top[0].shape[1] + top[1].shape[1] + top[2].shape[1] - 90, 6, (0, 255, 255) if hit else (255, 255, 255))
        if w is None: w = cv2.VideoWriter(out, cv2.VideoWriter_fourcc(*"VP90"), 60, (g.shape[1], g.shape[0]))
        w.write(g)
    w.release()
if __name__ == "__main__":
    folder_w, mid, folder, title, out = sys.argv[1:6]
    build(out, folder_w, next(m for m in json.load(open(f"{folder_w}/motions.json")) if m["id"] == mid), folder, title)
