"""compare.py out.jpg keys.json frame folderNew [folderOld] -> rows of views: footage | new | old, same camera, same crop."""
import cv2, sys, json, os, numpy as np, mocap
def tile(img, view, lab, h=560):
    x0, y0, x1, y1 = mocap.BOX[view]; g = img[y0:y1, x0:x1]; g = cv2.resize(g, (int(h * g.shape[1] / g.shape[0]), h), interpolation=cv2.INTER_AREA)
    mocap.text(g, lab, 6, 16, (255, 255, 255)); return g
OLD = {"a1": 2, "a2": 3, "a3": 4, "rip": 7}
OLDVIEW = mocap.views()
def render(folder, m, view, f):
    p = f"{folder}/{m}_{view}_{f}.png"
    r = cv2.imread(p) if os.path.exists(p) else cv2.imread(f"{folder}/g_{OLD[m]}_{OLDVIEW[view]}_{f}.png")
    if r is None: return np.zeros((1080, 1920, 3), np.uint8)
    r = cv2.resize(r, (1080, 1080)); full = np.zeros((1080, 1920, 3), np.uint8); full[:, 420:1500] = r; return full
def row(d, f, folders, views=("front", "side", "top"), h=560):
    tiles = []
    for v in views:
        ref = (255 * (mocap.frame(d["start"][v] + f) / 255.0) ** 0.75).astype(np.uint8)
        tiles.append(tile(ref, v, f"{v} {f}: footage", h))
        for name, folder in folders: tiles.append(tile(render(folder, d["motion"], v, f), v, name, h))
    return mocap.stack(tiles)
if __name__ == "__main__":
    d = json.load(open(sys.argv[2])); folders = [("new", sys.argv[4])] + ([("old", sys.argv[5])] if len(sys.argv) > 5 else [])
    cv2.imwrite(sys.argv[1], np.vstack([row(d, int(f), folders) for f in sys.argv[3].split(",")]), [1, 88])
