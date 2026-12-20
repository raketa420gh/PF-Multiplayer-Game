# Third-person pass: the skeleton in the front view of video 2

Video 2 also shows the attacks from a fixed camera in front of the character (another player's eyes). Your marks
calibrate that camera against the three-camera capture. Marks are FULL-FRAME pixels (1920x1080).

Run from `Docs/Tasks/WeaponAnimations/tools`; do not edit tools. Scratch images go to your scratch folder.
- `py v2.py crop out.jpg <absFrame> x0 y0 x1 y1 zoom` — a part of the frame, zoomed, with a grid (labels = frame pixels).
  The character is at about x 770–1200, y 180–880: e.g. `700 150 1250 900 2.4` for the body, tighter and at zoom 4–5 for feet or hands.
- `py v2.py check out.jpg <marks.json> <key> [x0 y0 x1 y1 zoom]` — your marks of a key over its frame.
Read images with the Read tool; if it says the image is displayed scaled, multiply your readings as it says.

The character is a pale skeleton that FACES THE CAMERA: image-left = its RIGHT side. It holds a flanged mace in its right
hand, has a round shield on its back and something long at its left hip. Two torch flames on the floor wash out parts of
the shins and feet; the wall behind is pale. Other bare hands at the bottom edge are the cameraman's: ignore them.

Joints (names fixed, the same as in the main capture): head (centre of the skull), neck (base of the neck on the shoulder
line), rsh/lsh (shoulder joints), rel/lel (elbows), rwr/lwr (wrists), pel (centre of the pelvis between the hip joints),
rhip/lhip (hip joints), rkn/lkn (knees), ran/lan (ankles), rtoe/ltoe (toe tips), wb (butt end of the mace shaft, below the
fist), wt (top of the mace head). r = the character's right = image-left. Only what is really visible; never guess a hidden joint.

File: `{"motion": "<id>", "frames": {"<key>": <absFrame>, ...}, "keys": {"<key>": {"head": [x, y], ...}}}`. `frames` is given in
your task: copy it. Save after every key; check every key with `check` (zoomed) before moving on: every mark must sit on its joint.

Deliverable: the file with every key done and a final message: per key which joints are missing and what is uncertain.
