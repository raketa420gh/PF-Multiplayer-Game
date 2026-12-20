# Footage mocap: marking joints of one motion

Goal: 3D joint positions of the golden skeleton character for a list of key frames of ONE attack motion, by marking the
same joints in two or three calibrated camera views of a video. Accuracy matters: the result drives a full-body animation
that is compared to the footage in every view.

Tool (run from `Docs/Tasks/WeaponAnimations/tools`, `py mocap.py ...`; do NOT edit mocap.py; `work/` = any scratch folder for crops):
- `py mocap.py crop work/<m>_f.jpg front:<absFrame>` — gridded crop of a view (views: front, side, top). Grid labels and
  the yellow ticks (every 20 px) are CROP IMAGE PIXELS. All marks are in these crop pixels of that view.
  absFrame = start[view] + key (start per view is in your keys file).
- `py mocap.py check work/<m>_c.jpg <keys.json> <key> <view>` — draws your 2D marks of one view over its crop.
- `py mocap.py fit <keys.json>` — triangulates; prints per joint the 3D point (metres; character faces +Z, +X = ITS right,
  Y up) and the worst reprojection residual `eN` in source pixels; lists joints over 8 px and bone lengths that jump.
- `py mocap.py overlay work/<m>_o.jpg <keys.json> <key> front,side,top` — the triangulated skeleton reprojected onto all
  views. This is the real check: every stick must lie on its bone in EVERY view.
Read images with the Read tool. If the Read tool says the image is displayed scaled, multiply your coordinates as it says.

Views: front = camera in front of the character (image left = the character's RIGHT side). side = camera at the
character's right, the character faces image-right; the table hides the feet there. top = camera above and in front,
the character faces DOWN the picture, image left = the character's right; it is the view that shows the left arm, which
the side view hides behind the body.

Joints (names fixed): head (centre of the skull, not the crown), neck (base of the neck where the spine meets the
shoulder line), rsh/lsh (shoulder joints = heads of the upper-arm bones), rel/lel (elbows), rwr/lwr (wrists),
pel (centre of the pelvis between the two hip joints), rhip/lhip (hip joints = heads of the thigh bones),
rkn/lkn (knees), ran/lan (ankles), rtoe/ltoe (toe tips), wb (butt end of the mace haft, below the fist),
wt (top of the mace head). r = the character's right. The mace is in the RIGHT hand.

Keys file format: see `key0_example.json` (a solved example of attack 1 key 0: study its marks with `check`, and
its `overlay`, before starting). `"keys": {"<frame>": {"front": {joint: [x, y], ...}, "side": {...}, "top": {...}}}`.
A joint needs marks in at least two views. A joint you cannot see in a view: leave it out of that view (do not guess a
hidden joint; give it in the other two views instead). Feet: an ankle or toe marked in the front view only is put on the
floor automatically (planted foot); if that foot is in the air, add `"air": ["ran", ...]` to the key and mark it in two views.

Method per key: crop front and side (and top), mark every joint, run `fit`, fix joints over 8 px by re-reading the
crops (a big residual means one of the views is mis-read, or left/right are swapped, or the views show different
joints), then look at the `overlay` with all three views and correct what does not sit on the bones. Typical mistakes:
reading a grid label instead of the pixel position; swapping the character's left and right in the front view;
marking the knee too low; marking the hand instead of the wrist. Fast frames are motion-blurred: mark the middle of
the blur. Bone lengths must stay nearly constant over the keys (upper arm ~0.30, forearm ~0.30, thigh ~0.47,
shin ~0.45, mace wb-wt ~0.87, neck-pel ~0.54): a key where a bone is 15% off has a wrong mark.

Deliverable: the keys file with every listed key solved (all 19 joints where physically visible in two views, residuals
under ~8 px, overlays checked in all three views), and a final message: per key the worst residual, joints you could not
solve, and anything uncertain. Work key by key and save the file after each key. Do not stop early.

Learned on the Flanged Mace (2026-12-20):
- The three passes are out of phase by up to half a frame. On the fastest strike frames (the weapon moves tens of pixels per
  frame) the weapon and right-arm marks of the lagging view do not fit: average that view's marks over frames k and k+1, or
  leave the view out for those joints, and say so in the report.
- A weapon butt hidden under the fist: put it on the line from the weapon top through the fist at the weapon's length, as
  marks in two views, and note it in the keys file.
- Hips are hidden in the side view: place them from the visible femur tops; the top view shows no skull centre (crown only),
  leave `head` out of the top view.
- A foot the table hides in the side view and the shadow hides in the top view is marked in the front view only (floor rule).
- One motion can be split between workers by frame range, each with a keys file of its own; `build.py` merges them
  (`id=frames:keys1.json+keys2.json`, later files win).

## Where exactly (settled on the Flanged Mace)
- Knee: the centre of the dark knob between the thigh's end and the shin's top band, on the leg's axis — not the gold bulb of the thigh above it and not the lit rim.
- Ankle: the block at the shin's end; in the top view the heel-side end of the instep piece, not the bright knob where the toes fan out.
- Toe: the tip of the middle (3rd) toe, the same toe in every view.
- Feet get a pass of their own after this one (FEET_BRIEF.md): do not spend long on a foot the table or the body hides.
