"""make.py weaponDir newRenders oldRenders [sheets|motionId ...] -> videos {motion}_{new|old}.webm and sheets sheet_{motion}_{view}.jpg in weaponDir.
weaponDir holds motions.json: [{"id", "keys": "keys_a1.json", "frames", "hit": [from, to], "shots": [frames of the sheet]}]."""
import cv2, sys, json, numpy as np, mocap, compare, video
def sheet(out, d, shots, new, old, view, w=1280):
    x0, y0, x1, y1 = mocap.BOX[view]; tw = w // len(shots); th = int(tw * (y1 - y0) / (x1 - x0)); rows = []
    for name, folder in (("Dark and Darker", None), ("after", new), ("before", old)):
        tiles = []
        for f in shots:
            im = (255 * (mocap.frame(d["start"][view] + f) / 255.0) ** 0.75).astype(np.uint8) if folder is None else compare.render(folder, d["motion"], view, f)
            t = cv2.resize(im[y0:y1, x0:x1], (tw, th), interpolation=cv2.INTER_AREA); mocap.text(t, f"{name}  {f}", 6, 16, (255, 255, 255)); tiles.append(t)
        rows.append(np.hstack(tiles))
    cv2.imwrite(out, np.vstack(rows), [1, 86])
if __name__ == "__main__":  # make.py weaponDir newRenders oldRenders [sheets|motionId ...]: all of it, the sheets only, or the videos of these motions
    folder, new, old = sys.argv[1:4]; only = sys.argv[4:]
    for m in json.load(open(f"{folder}/motions.json")):
        d = json.load(open(f"{folder}/{m['keys']}"))
        if not only or "sheets" in only:
            for view in ("front", "side", "top"): sheet(f"{folder}/sheet_{m['id']}_{view}.jpg", d, m["shots"], new, old, view)
        if not only or m["id"] in only:
            video.build(f"{folder}/{m['id']}_new.webm", folder, m, new, "после: съём с двух видео")
            video.build(f"{folder}/{m['id']}_old.webm", folder, m, old, "до: анимация в игре сейчас")
        print(m["id"], "done")
