"""Puts each preview render (render.py) next to the footage: video 2's HUD weapon icon and video 1's hitbox showcase, all at
1080 px high, into <NewWeapons>/<Weapon>/compare.jpg.  py compare.py <renderDir>"""
import os, sys, cv2, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
V1 = "D:/GameDevelopment/animations_refs/All Hitboxes and Attacks Datamined_ Dark and Darker.mp4"
V2 = "D:/GameDevelopment/animations_refs/Every Melee Weapon Attack Pattern _ Dark and Darker.mp4"
# weapon: (video 2 time of a frame with its HUD icon, icon box), (video 1 showcase frame, box of the standing weapon)
SRC = {"Spear": (("11:39.0", (0, 770, 50, 1080)), (65400, (880, 0, 1040, 1080))),
       "Halberd": (("10:41.5", (0, 0, 70, 320)), (35442, (880, 0, 1040, 1080))),
       "Falchion": (("1:24.5", (0, 0, 90, 320)), (27818, (800, 0, 1100, 1080))),
       "Quarterstaff": (("6:27.0", (0, 0, 50, 320)), (53748, (880, 0, 1040, 1080)))}
SRC.update({"FellingAxe": ((50660, (0, 0, 90, 320)), (30450, (840, 0, 1160, 1080))), "DoubleAxe": ((47072, (0, 0, 90, 320)), (24420, (800, 0, 1120, 1080))),
            "CeremonialStaff": ((("v1", 12350), (550, 0, 1350, 1080)), (11900, (880, 0, 1060, 1080))),
            "Bardiche": ((35780, (0, 0, 90, 320)), (3400, (880, 0, 1080, 1080)))})  # video 2 times as frame numbers work too
SRC.update({"Hatchet": ((52130, (1480, 0, 1590, 310)), (39540, (780, 0, 1100, 1080))), "HorsemansAxe": ((53984, (0, 0, 95, 310)), (42002, (860, 0, 1080, 1080))),
            "KrisDagger": ((31460, (5, 0, 75, 310)), (44541, (860, 100, 1160, 1080))), "CastillonDagger": ((29870, (1420, 0, 1500, 310)), (8878, (880, 40, 1080, 960))),
            "Warhammer": ((("v1", 73444), (700, 40, 1100, 380)), (73529, (700, 0, 1100, 1080)))})  # no video-2 card: a second showcase frame ("v1", frame)
SRC.update({"Longsword": ((6938, (0, 760, 90, 1080)), (47598, (880, 0, 1040, 1080))), "Rapier": ((10700, (0, 0, 90, 330)), (57178, (860, 0, 1060, 1080))),
            "ShortSword": ((12500, (0, 0, 90, 330)), (62622, (860, 0, 1060, 1080))), "CrystalSword": ((55900, (0, 0, 90, 330)), (17530, (880, 0, 1040, 1080))),
            "Cutlass": ((("v1", 20280), (760, 60, 1080, 1060)), (20538, (860, 0, 1060, 1080)))})
def frame(video, at):
    c = cv2.VideoCapture(video)
    if isinstance(at, str): m, s = at.split(":"); c.set(cv2.CAP_PROP_POS_MSEC, (int(m) * 60 + float(s)) * 1000)
    else: c.set(1, at)
    return c.read()[1]
def tall(img, h=1080): return cv2.resize(img, (max(1, round(img.shape[1] * h / img.shape[0])), h), interpolation=cv2.INTER_CUBIC)
def label(img, text):
    cv2.putText(img, text, (8, 28), 0, 0.7, (0, 0, 0), 4); cv2.putText(img, text, (8, 28), 0, 0.7, (255, 255, 255), 2); return img
for name, ((t2, b2), (f1, b1)) in SRC.items():
    render = os.path.join(sys.argv[1], name + ".png")
    if not os.path.exists(render): continue
    x0, y0, x1, y1 = b2; icon = tall((frame(V1, t2[1]) if isinstance(t2, tuple) else frame(V2, t2))[y0:y1, x0:x1])
    x0, y0, x1, y1 = b1; show = tall(frame(V1, f1)[y0:y1, x0:x1])
    tiles = [label(cv2.imread(render), "ours"), label(icon, "DaD icon"), label(show, "DaD hitbox")]
    out = os.path.join(HERE, "..", name, "compare.jpg"); os.makedirs(os.path.dirname(out), exist_ok=True)
    cv2.imwrite(out, np.hstack([cv2.copyMakeBorder(t, 0, 0, 0, 8, cv2.BORDER_CONSTANT, value=(30, 30, 30)) for t in tiles]), [1, 85])
    print(out)
