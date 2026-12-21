# Off hand on the haft + left-handed weapons — Unity side (DESIGN, NOT APPLIED, NOT COMPILED)

State 2026-12-21 (work paused by the user): Part 1 (data) is done and committed; Part 2 (left-hand contract) is decided
(below) and the data is complete. "Off hand" items 1–7 are IMPLEMENTED in `FootageMocap.cs` (2026-12-21, measured on Zweihander,
Battle Axe, War Maul, Staff; departures: the left plan also searches the elbow swing and the lean both ways, Swing takes the
planned swing on haft frames, the elbow hint keeps the marks' bend side — wiki pipelines/weapon-animations "Вторая рука на древке — Unity").
Item 8 (Spear) and "Left-handed weapon" are still design only.

## Data the Unity side reads
- `mocap.json` motion `"hands": {"l": {"on": [w per frame 0..1], "at": [fist middle, metres from wb]}}` (`"r"` too when `hand` is `"none"`).
- `weapon.json` `"hand"`: `"r"` (default) / `"l"` / `"none"`; `"reverse": true` = thumb toward wb (Poniard); `"offhand"` = source ranges.

## Off hand (FootageMocap.cs)
1. `MocapMotion`: `[Serializable] class HandTrack { public float[] on; public float[] at; }`, `class Hands { public HandTrack l; public HandTrack r; }`,
   field `public Hands hands;` (JsonUtility builds empty instances when absent: test `on != null && on.Length > 0`).
2. Target: `offFist = grip + haft * (at[f] - file.grip)` (grip = main fist point in model space, `haft` = pose.Main.Forward; the real weapon is rigid in the fist, so distances along it are not arm-scaled).
3. `Body`: `OffOpen = Mathf.Lerp(FreeHandOpen, file.open, w)`; `pose.Off` position = Lerp(marks, offFist, w) (collar turn).
4. `Arms`: left socket `localPosition = rest + rest*up*(palmDepth - PalmOffset)` when w > 0 (bind value read in `Read`), `localRotation = rig.GetSocketRotation(LeftHand, offLean)`;
   `offHand = LookRotation(haft, offKnuckles) * Inverse(leftSocket.localRotation)`; `onWrist = offFist - offHand * leftSocket.localPosition`;
   wrist = Lerp(marksWrist, onWrist, w); `SolveArm(..., 0, wrist, hint, offHand, w)` with a new `handWeight` param: `tip.rotation = Slerp(forearm*bind, hand, handWeight)`.
5. `Plan` gets `OffKnuckles`, `OffLeans`; `PlanHand` plans the left after the right with the right fixed: same states/Path, costs from
   `Left Forearm Twist In-Out`, `Left Hand Down-Up`, `Left Hand In-Out`, multiplied by w (free frames cost 0).
6. `Pose` grip passes: also shift the left target by `offFist - leftSocket.position` while w >= 0.99.
7. `Measure`: columns `offOn offMiss elbowTwistL` (generalise `ElbowTwist` by side); summary `off fist X mm @f` over w >= 0.99.
8. `hand: "none"` (Spear): main fist slides too (`hands.r.at`) — needs the weapon to slide in the right socket (socket localPosition -= forward*(at - grip)) and Pose's grip check against that point. Not designed further.

## Left-handed weapon (route: mirror the capture, bake right-handed, mirror the clips)
Why: the game already authors the Poniard right-handed and bakes it mirrored (`IsLeftHanded`, `BakeLeftHanded` → `ClipMirror`); the tuned solver
(PlanHand, Swing, edge, aim) stays one-sided; a humanoid mirror is exact in muscle space. A native left solve would touch every right-side constant.
1. `Load`: if weapon.json `hand == "l"`: x → -x of every joint, swap `l*`/`r*` joint names, swap `hands.l`/`hands.r`. `reverse`: `pose.Main.Forward` (and the
   haft used by PlanHand/Cuts zero) = (wb - wt) instead of (wt - wb); Measure's strike point at -z.
2. `Bake` (runs AFTER `BakeLeftHanded`, so `<Prefix>_Idle`/`_Block` are already mirrored): read rest/guard/idle-carried sockets from `ClipMirror`ed copies
   (Instantiate + Apply; the mirror is an involution), write all clips right-handed, run trace.Miss, then `ClipMirror.Apply` on every written clip (upper, legs, deflect) last.
3. `Render`: mirror the cameras (x, fp dx, yaw) and flip the PNG horizontally, so the page shows the left hand.
4. Game: `CreatePoniard` → `FromFootage` + `FootageMocap.Apply` like the others; weapon.json `"game": "Poniard"`.

## To measure in Unity when applied (FootageMocap.Measure)
- left fist on the haft: miss mm on w >= 0.99 frames (target ≤ 3 mm like the right), every two-handed motion;
- all muscles within JointLimits (max muscle ≤ ~1.05 before clamp, as the mace), left arm included;
- twist jumps: elbow twist L/R per frame step, muscle step ≤ 0.4 in let-go / re-grip ramps;
- Poniard: mirrored bake vs footage overlay on the page (left hand), peaks.json, CheckPeak.
