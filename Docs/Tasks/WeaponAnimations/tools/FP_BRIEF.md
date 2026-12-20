# First-person pass: the mace in the first-person clip of video 2

Video 2 shows the same attacks from the player's eyes. Your marks tie that view to the three-camera capture: they
calibrate the first-person camera and then pin the weapon and the hand. Marks are FULL-FRAME pixels (1920x1080).

Run from `Docs/Tasks/WeaponAnimations/tools`; do not edit tools. Scratch images go to your scratch folder.
- `py v2.py crop out.jpg <absFrame>` — whole frame at 0.75 with a 100 px grid (labels = frame pixels, ticks every 20 px);
  `py v2.py crop out.jpg <absFrame> x0 y0 x1 y1 zoom` — a part, zoomed (finer grid): use it for every mark.
- `py v2.py check out.jpg <marks.json> <key> [x0 y0 x1 y1 zoom]` — your marks of a key over its frame.
Read images with the Read tool; if it says the image is displayed scaled, multiply your readings as it says.

What is on screen: a corridor; the player's skeleton right arm and a flanged mace (shaft + a flanged head with a spike on
top); HUD panels bottom-left (x 0–395, y 762–1080), a minimap bottom-right (x 1660–1900, y 790–1075) and a caption top
centre hide what is behind them. The mace often is partly or wholly outside the frame.

Marks per key (only what is really visible, never guess; a point may be marked right at the frame edge if the shaft leaves there):
- `wt` — the very top of the mace: the tip of the spike/cap on the head, on the shaft's axis.
- `wc` — the collar: where the shaft enters the head (lower end of the flanged head), on the axis.
- `h1`, `h2` — two points on the CENTRE LINE of the shaft, as far apart as you can see it (e.g. just under the head and
  where the shaft meets the fist or leaves the frame). They only fix the line, so any two points on the axis do.
- `fist` — the centre of the right fist on the shaft (middle of the four fingers), if the fist is in view.
- `rwr` — the right wrist joint (where the hand bones meet the forearm bones), if in view.
- `rel` — the right elbow, if in view (rare).
- `lwr` — the left wrist, if the left hand is in view.
Fast frames are motion-blurred: mark the middle of the blur and add the key to `"blurred"`.

File: `{"motion": "<id>", "frames": {"<key>": <absFrame>, ...}, "keys": {"<key>": {"wt": [x, y], ...}}, "blurred": ["<key>", ...], "hidden": ["<key>", ...]}`.
`frames` is given in your task: copy it. A key where no part of the mace or arm is visible goes to `"hidden"` with no marks.
Save after every key. Check every key with `check` on a zoomed part before moving on.

Deliverable: the file with every key done and a final message: per key what is visible, what you marked, what is uncertain.
