# Feet pass: ankles, toes and shins of one motion

The first pass marked the feet of the golden skeleton in the FRONT view only, so their depth is a guess and the feet of
the rebuilt animation slide and jitter. Your job: for every key of ONE motion add foot marks in the TOP view and shin
marks in the SIDE view, and fix front marks that are off. The feet of this character mostly stand still: the same planted
foot must come out at the same place (within 2–3 cm) key after key, and a real slide or heel lift must be a smooth run.

Run from `Docs/Tasks/WeaponAnimations/tools` (`py feet.py ...`); do not edit the tools or the main keys file. Scratch images go
to a folder of your own under the scratchpad given in your task. Read images with the Read tool; if it says the image is
displayed scaled, multiply your readings as it says.

- `py feet.py crop out.jpg <view> <absFrame>` — zoomed crop of the leg area; grid lines every 50 px with labels, yellow
  ticks every 10 px. ALL coordinates are pixels of the STANDARD crop of that view (the labels show them): mark in those.
  `absFrame = start[view] + key` (`start` is in the main keys file). Optional box and zoom: `... <view> <absFrame> x0 y0 x1 y1 zoom`
  (standard crop pixels), e.g. a tighter `300 950 800 1200 4` on a foot.
- `py feet.py check out.jpg <main.json> <feet.json> <key> <view>` — your marks of the key drawn over the zoomed crop.
- `py feet.py fit <main.json> <feet.json>` — feet triangulated from the marks of both files: residual and place per key.

Views. front: camera in front, image-left = the character's RIGHT. top: camera above, the character faces DOWN the
picture, image-left = the character's RIGHT; the left foot is usually the front one (lower in the picture), the right
foot the rear one (higher, often partly under the body or in its shadow). side: camera at the character's right, it
faces image-right; a table hides both feet and the lower shins; the near leg is the RIGHT one, the far one the LEFT.

Marks (write them to YOUR feet file, same layout as the main file):
- top view: `ran`, `lan` = ankle joint (where the shin meets the foot — NOT the heel end, NOT the middle of the foot),
  `rtoe`, `ltoe` = tip of the middle toes. Only what is really visible; never guess a hidden one.
- side view: `rshin`, `lshin` = the LOWEST VISIBLE point of the shin bone's centre line (where it goes behind the table).
  Only when the shin is visible below the knee for at least ~40 px; the right shin is usually hidden entirely — skip it then.
- front view: look at the existing `ran`, `lan`, `rtoe`, `ltoe` marks with `check`; if one is more than ~5 px off the
  ankle joint / toe tip, put the corrected mark in your file (your file overrides the main one joint by joint).
- a foot that is clearly off the floor (whole foot in the air): add `"air": ["ran", "rtoe"]` to the key. A lifted heel
  with the toes on the floor is NOT air.

File layout: `{"motion": "<id>", "start": {copy from the main file}, "keys": {"<key>": {"top": {"lan": [x, y], ...},
"side": {"lshin": [x, y]}, "front": {...only corrections...}}}}`. Key names exactly as in the main file. Save after every key.

Method per key: crop top and side (and front), mark, `check` each view, then `fit` and look at the places: a planted
foot that moves more than ~3 cm between neighbouring keys, a residual over 8 px, or a point under the floor means a
mis-read mark — re-read the crops and fix it (or report it as a real move of the foot, saying what the picture shows).

Deliverable: the feet file with every key done, and a final message: per foot, what it really does over the motion
(stands still / slides how far and when / heel lifts when / steps), which marks were impossible, which front marks you corrected.
