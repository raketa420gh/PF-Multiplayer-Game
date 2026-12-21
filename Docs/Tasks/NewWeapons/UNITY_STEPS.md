# New weapon in the game — Unity checklist (one weapon at a time)

Inputs per weapon: `Docs/Tasks/NewWeapons/<Weapon>/data.json` (every number + why), `model.json`, `card_v2.jpg`,
`footage_rest_guard.jpg` (video 1: attack 1 frame 0 = rest, riposte frame 0 = guard), `fp_rest.jpg` (video 2 first person),
`icon_preview.png`. Capture: `Docs/Tasks/WeaponAnimations/<weapon>/`. Recipe: wiki `pipelines/weapon-animations` → «Внедрение в игру».
Order (CBT plan): **Falchion first** (one-handed, works with today's FootageMocap), then Spear, Halberd, Quarterstaff (need the
second hand on the haft in `FootageMocap.Arms`, parallel lane). Commit after each weapon.

| | Prefix / catalog entries | Motions file from | Sound set | Draw |
|---|---|---|---|---|
| Falchion | `Falchion`, `FalchionShield`, `FalchionEcu` | `FlangedMaceMotions` | `viking` (existing) | `LiftFromBelow` (auto, one-handed) |
| Spear | `Spear` | `WarMaulMotions` | `spear` new → parent `dagger` | `s_drawnOverShoulder` |
| Halberd | `Halberd` | `WarMaulMotions` | `halberd` new → parent `zweihander` | `s_drawnOverShoulder` |
| Quarterstaff | `Quarterstaff` | `WarMaulMotions` | `staff` (existing) | `s_drawnOverShoulder` |

## 0. Before touching anything
- [ ] Capture ready: `mocap.json` built, the page approved (or the user's go), `motions.json` final. `FootageMocap.Apply` **throws** when no capture folder has `"game": "<Prefix>"` + `mocap.json` → the whole Battle build fails. Do not add the definition before the capture exists.
- [ ] Two-handed only: `FootageMocap.Arms` puts the left hand on the haft (wiki: «Двуручным нужна вторая рука на древке»). Without it the left arm hangs free in every captured clip.
- [ ] Reconcile the model with the capture (`data.json` → `model.conflict`): mesh length/grip vs `weapon.json` `length`/`grip`. Use `handoff.json` if the marking lane wrote one (`Butt = -grip`, `Tip = length - grip` in `NewWeaponMeshes`), else write the mesh numbers into `weapon.json` and rebuild `mocap.json` (`build.py`).
- [ ] `git status` noted: ~490 unrelated modified files are in the tree — commit only your paths.

## 1. Model code drop-in
- [ ] `Docs/Tasks/NewWeapons/NewWeaponMeshes.cs.txt` → `Assets/Game/Scripts/Editor/Dungeon/NewWeaponMeshes.cs` (all four methods at once is fine).
- [ ] `DungeonWeaponPrefabBuilder.snippet.cs.txt` → paste `Build<Weapon>()` (+ `BuildGenerated` once) into `DungeonWeaponPrefabBuilder` after `BuildWarMaul`.
- [ ] `BattleContentBuilder.BuildWeapons`: `GameObject x = DungeonWeaponPrefabBuilder.Build<Weapon>();` + `attachments[DungeonWeaponLibrary.<Weapon>] = new[] { (x, WeaponSocket.RightHand) }`. Shield pairs get theirs from the `ShieldPairs` loop.
- [ ] `RebuildVerify.Run("Verify")` — compiles.

## 2. Definition (`DungeonWeaponLibrary`, numbers from `data.json` → `game`)
- [ ] Constants `public const string <Weapon> = "<Weapon>";` (+ `FalchionShield`, `FalchionEcu`).
- [ ] `CatalogOrder`: **append at the end** (after `SkeletonStaff`) — the index is networked and baked into prefabs.
- [ ] `CreateAll()`: add `Create<Weapon>()`. Falchion: `ShieldPairs` line `(Falchion, CreateFalchion, new[] { FalchionShield, FalchionEcu })` before the Fists line (pairs are generated — never author them).
- [ ] Two-handed: add the prefix to `s_drawnOverShoulder`; no `equip` motion in the Motions file.
- [ ] `s_force["<Display Name>"] = (impact, stability)`, `s_propPower["<Display Name>"] = card Impact Power` (keys are display names).
- [ ] `<Weapon>Motions.cs` in `Editor/Battle` (copy the template from the table): `s_spec` from `data.json` → `game.spec` (`Prefix`, `Base = "ArmingSword"`, `Strike`, `BladeBase`, `BladeTip`, `OffHand`, `MaxLean`, `Model = "<Prefix>"`, `Pace = DungeonWeaponLibrary.FootagePace`, `Mock` boxes for haft/head); keys **only** `idle`, `block`, `blockLower` (two-handed: keep `lh` on the haft); no attack/riposte keys.
- [ ] `Create<Weapon>()` as `CreateFlangedMace`: `FromFootage(<Weapon>Motions.Read(), <Weapon>Motions.Spec, null, 0, 0f)` → `Prefix` → `FootageMocap.Apply(w, damage_series, damage_riposte, attack_move_multiplier)` → `DisplayName`, `Kind`, `IsRound`, `Reach`, `DeflectDuration`, staggers (`Attacks[i].Stagger`, `Riposte.Stagger`), `BlockImpact`, `BlockRecovery`, `BlockMove`.
- [ ] Quarterstaff: 4 damages (a1..a4). Halberd: the capture's `rip` is DaD's Riposte 1.
- [ ] **Pitfall — left fist ahead (Spear −0.63, Halberd −0.75, Quarterstaff −0.6):** `SwordFootage.IsTwoHanded => s_spec.OffHand > 0f`; a negative OffHand makes the keyed idle/block one-handed. Make it `!= 0f` and check the uses (`IsLeftFree`, the gap at line ~1394, `hilt` at ~1770: `Socket.position - Socket.forward * OffHand` already goes ahead for a negative value). Same convention in `weapon.json` for the capture's left grip.
- [ ] Idle/block keys: model space, +Z ahead, +X right, shoulders (±0.17, 1.46, 0), eye (0, 1.67, 0.115). The first-person view rules: idle follows `fp_rest.jpg` (as War Maul / Flanged Mace), the guard follows riposte frame 0 of `footage_rest_guard.jpg` (riposte sets off from it). Spear's footage numbers are in `data.json` → `motions_plan` (triangulated); for the others run `py mocap.py fit ../<weapon>/keys_a1.json` / `keys_rip.json` once key 0 is marked (read-only, prints 3D joints).

## 3. Capture bake (wiki recipe, steps 5–8)
- [ ] `weapon.json`: `"game": "<Prefix>"`; optional `handoff.json` `{"chain": {"a2": N, "a3": N}}`.
- [ ] One `RebuildVerify.Run("Battle")` early: a new prefix gets `Configs/Battle/<Prefix>.asset` and its clips only from a rebuild (SwingPreview draws no weapon before that); the bake writes into the clips the build made.
- [ ] Quick re-bake while tuning (~15 s): `FootageMocap.Bake("Docs/Tasks/WeaponAnimations/<folder>", DungeonWeaponLibrary.CreateAll())` by reflection — read the report: peak frame, miss before/after aim (> 6° = "capped", look at the motion), clip lengths, entry/rest gaps, max muscle step. Commit `peaks.json`.
- [ ] `FootageMocap.Measure(json, folder)` — fist on the grip (mm), muscles within `JointLimits`.
- [ ] `RebuildVerify.Run("Battle")` (12–19 min) → no `BattleContentBuilder` errors for the prefix ("spins", "peak misses the crosshair").
- [ ] Pitfall: a builder edit + rebuild in the same breath ran the OLD compiled code (daggers 2026-12-09) — `Verify` after the edit, then rebuild; check the weapon prefab's MeshFilter mesh is the new one.

## 4. Other motions (check in SwingPreview / FP render, not by eye of the keys)
- [ ] Idle, block, blockLower from the Motions file; block impact (`BlockHit` = guard −3 cm) and deflect (`_Deflect`, from attack 1) are generated — nothing to author.
- [ ] Take-out / put-away 0.5 s: one-handed → `LiftFromBelow` (rises from below the view, item shown at 0.2 s) — automatic; two-handed → over-the-shoulder draw retimed to 0.5 s (shown 0.18 s). Spear / Halberd: at the reach key a 2.2–2.3 m point goes ~40–50 cm into the floor behind the back — if it shows in TP, author an `equip` motion like `WarMaulMotions` with `shown` = 0.4 × frames.
- [ ] Shield pairs (Falchion): swings = the weapon's clips + the shield arm (Bake writes `FalchionShield_*`, `FalchionEcu_*`), block = the shield's.

## 5. Sounds (`Editor/Battle/CombatSoundBuilder.cs`, `data.json` → `sounds`)
- [ ] New sets only (Spear, Halberd): copy the takes listed in `own_takes_copy` into `Assets/Game/Audio/Battle/Weapons/<set>/` (plain file copies of `warmaul/handle|drop|pickup|drag|place|equip|unequip_NN.wav`), then `s_sets` **append** (`spear` = id 15, `halberd` = id 16 — ids count from 0, `warmaul` = 14; order is the network id), `s_parents`, `s_handleShares`.
- [ ] `s_weapons`: every catalog entry → its set (Falchion + both pairs → `viking`; `Quarterstaff` → `staff`).
- [ ] `Tools/Game/Battle/Build Combat Sounds` (or the full build), then **`Tools/Game/Battle/Apply Combat Sounds To Scenes`** — a new set reaches the game only through it. It opens every build scene: reopen the user's scene after; saving DungeonScene rewrites two `repeatInterval` lines — put them back.

## 6. Item, icon, merchant, classes (`DungeonItemLibrary`, `DungeonClassLibrary`; `data.json` → `item`, `class_access`)
- [ ] `items.Add(Weapon(name, DungeonWeaponLibrary.<Weapon>, WeaponClass.X, w, h, movePenalty, glyph, color, value, description, twoHanded: ...))` **at the end of `CreateItems`** (item id = list position, saved stashes refer to it).
- [ ] Icon: nothing to draw — Build Content renders `Assets/Game/Textures/Icons/<Name>.png` from the prefab (`DungeonIconBuilder.Render`); compare with `icon_preview.png`.
- [ ] Carry on the back: baked by `DungeonContentBuilder.SetCarry` inside Build Content (zero bounds without it). All four ≥ 0.6 m → back.
- [ ] Merchant: the Weaponsmith sells every weapon item not in `s_shelved` — nothing to add.
- [ ] Class tree texts: Mercenary `sword` node → "…Arming Sword, Viking Sword, Falchion, Zweihander."; Huntsman `spear` node → icon item `"Spear"`, text "Mastery of spears: Spear, Halberd.". Quarterstaff: **no playable class can use it** (no `WeaponClass.Staff` node) — ask the user before adding one (see `data.json`).
- [ ] `RebuildVerify.Run("Dungeon")` (~3.5 min) is enough for item asset, icon, ItemDatabase, Weaponsmith, carry data.

## 7. Full rebuild
- [ ] `RebuildVerify.Run("All")` → OK; then `RebuildVerify.Run("Verify")` once more (recompile).

## 8. In-hands check in Dungeon Test (play-test recipes)
- [ ] Throwaway account `kittest.` (or back up the save), `Verify` right before `isPlaying = true` (a late compile kills the Fusion session), no MCP calls in the first 20 s of play.
- [ ] Hub → Dungeon Test (`HubBoardView.ShowDestination(0)` + `StartRun()`); give the item: `Inventory.SetEquipment(EquipSlot.Weapon1Main, new ItemStack { ItemId, Count = 1, Rarity = 1 })`.
- [ ] Take out (0.5 s, item shown at ~0.2 s, one-hander from below the view), series 1→2→3(→4) with a held button, hits land inside Active (state time vs window), head/point on the crosshair at each peak, riposte after a weapon block (needs an attacker: a skeleton warrior), block raise/lower, blocked hit, put away, drop on the floor (ground pose), pick up, weapon on the back (TP; spear/halberd point and head clear of the floor and legs).
- [ ] Sounds play: swing, flesh/bone hit, block, take-out, put-away, drop, pickup; handle hit for spear/halberd.
- [ ] Falchion with Round Shield and Écu: swings same as alone, shield blocks.
- [ ] Tooltip numbers (damage, move penalty), icon in bag and merchant, item size in the bag.
- [ ] Restore: clear the equip slots, stop, reopen the user's scene, remove `kittest.` keys.

## 9. Commit (together, one weapon)
- [ ] Code: `NewWeaponMeshes.cs`, `DungeonWeaponPrefabBuilder.cs`, `BattleContentBuilder.cs`, `DungeonWeaponLibrary.cs`, `<Weapon>Motions.cs`, `DungeonItemLibrary.cs`, `DungeonClassLibrary.cs`, `CombatSoundBuilder.cs`, any `SwordFootage`/`FootageMocap` fix.
- [ ] Assets: `Prefabs/Battle/<Prefix>.prefab`, `Meshes/Battle/Weapons/<Prefix>.asset`, `Configs/Battle/<Prefix>*.asset`, `Animations/Battle/<Prefix>*_*.anim` (Idle, Equip, Block, BlockImpact, BlockLower, Deflect, Attack0..N, AttackLegs0..N, AttackRiposte, AttackLegsRiposte), `Fighter.controller`, `Configs/Dungeon/Items/<Name>.asset`, `ItemDatabase.asset`, `Merchants/Weaponsmith.asset`, `Textures/Icons/<Name>.png`, `Configs/Battle/Sounds/<set>.asset` + `Audio/Battle/Weapons/<set>/` (new sets), scenes touched by Apply Combat Sounds, class assets if the tree changed (all with `.meta`).
- [ ] **The weapon catalog is baked into `Prefabs/Battle/Fighter.prefab`, `Prefabs/Dungeon/Adventurer.prefab` and the `Skeleton*` prefabs (Archer, Crossbowman, Swordsman, Warrior; check Mage in `git status`) — commit them with the weapon.**
- [ ] Capture folder: `weapon.json`, `handoff.json`, `peaks.json` (not the marking files of other weapons).
- [ ] Leave out rebuild noise: other weapons' re-baked clips/configs (ArmingSword / VikingSword / Spellbook hand-edited clips re-bake into a different diff even untouched).
- [ ] Wiki: `catalog/weapons.md` (new section: card numbers, game numbers, picks), `pipelines/weapon-animations.md` (numbers table like Club / Morning Star), `py Docs/Site/server.py --bundle`; mark the weapon in `plan/sleeping-tasks.md` when all four are in.
- [ ] `git add -- <paths>` + `git commit -m "..." -- <paths>` (retry on `.git/index.lock`).

## Additions: Felling Axe, Double Axe, Ceremonial Staff, Bardiche
| | Prefix | Motions file from | Sound set | OffHand (left fist from the right) |
|---|---|---|---|---|
| Felling Axe | `FellingAxe` | `WarMaulMotions` | `axe` (existing) | +0.36 (toward the butt) |
| Double Axe | `DoubleAxe` | `WarMaulMotions` | `axe` (existing) | +0.63 (by the butt) |
| Ceremonial Staff | `CeremonialStaff` | `WarMaulMotions` (+ the Magic Staff's one-hand idle, `IsCarriedOneHanded`) | `staff` (existing) | +0.75 (in the guard) |
| Bardiche | `Bardiche` | `WarMaulMotions` (or `HalberdMotions`) | `halberd` (new with Halberd; `zweihander` until then) | +0.45 (toward the butt, unmeasured) |
- [ ] **Felling Axe = a series of one** (card + video 1: one Slash 100% + riposte): `motions.json` has only `a1` + `rip`, no `chain` in `handoff.json`; `FootageMocap.Apply(w, new[] { 44 }, 66, 0.65f)` → `Attacks` of length 1. Runtime already copes (`CombatComponent`: `isLast` at index 0, the next click starts a1 again after recovery — as `FistsShield`, which keeps only `Attacks[0]`). Check in Dungeon Test that a held button repeats the chop instead of stalling, and `BotBrainComponent` plans chains of 1.
- [ ] **Ceremonial Staff:** rest is held in ONE hand with the butt planted (as the Magic Staff's `IsCarriedOneHanded` idle), only the swings and the guard take both hands; numbers = Magic Staff (no DaD card), see its `data.json`.
- [ ] **Bardiche, video 1:** attack 1's side/top passes (3558/3714) are other cameras (not calibrated) — mark a1 from the front view with the depth of a2's frame 0; a2, a3 and the riposte use all three.

## Additions: Castillon Dagger, Kris Dagger, Hatchet, Horseman's Axe, Warhammer
| | Prefix / catalog entries | Motions file from | Sound set | Hand |
|---|---|---|---|---|
| Castillon Dagger | `CastillonDagger` | `FlangedMaceMotions` | `dagger` (existing) | LEFT, off hand (`offHand: true`, no pairs) |
| Kris Dagger | `KrisDagger`, `KrisDaggerShield`, `KrisDaggerEcu` | `FlangedMaceMotions` | `dagger` (existing) | right + shield pairs |
| Hatchet | `Hatchet` | `FlangedMaceMotions` | `axe` (existing) | LEFT, off hand (`offHand: true`, no pairs) |
| Horseman's Axe | `HorsemansAxe`, `HorsemansAxeShield`, `HorsemansAxeEcu` | `FlangedMaceMotions` | `axe` (existing) | right + shield pairs |
| Warhammer | `Warhammer`, `WarhammerShield`, `WarhammerEcu` | `FlangedMaceMotions` | `flanged` (existing) | right + shield pairs |
- [ ] **Left-handed bake (Castillon Dagger, Hatchet):** `FootageMocap` has no left-hand path yet. Route = `Docs/Tasks/WeaponAnimations/tools/unity_patches/DESIGN.md` «Left-handed weapon» (weapon.json `"hand": "l"` → `Load` mirrors x and swaps l/r joints, bake right-handed, `ClipMirror.Apply` on every written clip, Bake after `BakeLeftHanded`). Definition: `IsLeftHanded = true` (as `CreatePoniard`), `Motions` keys authored right-handed; item `offHand: true` → beside a main-hand weapon it strikes on RMB with no block (runtime two-weapon path), alone LMB + parry. SwingPreview FP renders of them are right-handed → `footage.py fp --mirror`. Do the Poniard first if the route is new (DESIGN step 4).
- [ ] **Kris Dagger = four attacks:** video 1 «Attack 3 + 4» (frames 45696–46524: front, side, top, 0.1x passes) is ONE clip with two hits — the marking lane splits it into `a3`/`a4` (motions.json slots `^a\d+$`), `handoff.json` `chain` gets `a4`; `FootageMocap.Apply(w, new[] { 24, 25, 25, 25 }, 42, 0.85f)`. «Riposte 1 + 2» is one clip too: `rip` = its first window. Warhammer is four attacks as well (`new[] { 32, 34, 35, 37 }, 48, 0.7f`); a4 carries the stagger.
- [ ] **Warhammer = video 1 only:** no card, no first-person footage, no video-2 third person — capture from the three video-1 cameras only (skip the `fp.py`/`tp.py` passes); first-person idle keys from `FlangedMaceMotions` idle (no `fp_rest.jpg`). Numbers from the Flanged Mace (`data.json` → `game`).
- [ ] Daggers: `PalmDepth = 0.08` (Poniard/Misericorde, else the grip sits at the fingertips). Kris and Castillon `IsRound = false` (they cut); Warhammer `IsRound = true` (blunt, the face leads +Y).
- [ ] Class texts (user's open decision, `data.json` → `class_access`): Huntsman `hdagger` → "…Misericorde, Poniard, Castillon Dagger, Kris Dagger…"; Confessor `cmace` → "…Morning Star, Flanged Mace, Warhammer."; Hatchet / Horseman's Axe — no axe node (Anything Sharp only).

## Additions: Longsword, Rapier, Short Sword, Cutlass, Crystal Sword
| | Prefix / catalog entries | Motions file from | Sound set | Hand |
|---|---|---|---|---|
| Longsword | `Longsword` | `ZweihanderMotions` | `zweihander` (existing) | two hands, OffHand +0.15; the rest one-handed on the shoulder |
| Rapier | `Rapier`, `RapierShield`, `RapierEcu` | `FlangedMaceMotions` | `dagger` (existing) | right + shield pairs |
| Short Sword | `ShortSword` | `FlangedMaceMotions` | `arming` (existing) | LEFT, off hand (`offHand: true`, no pairs) |
| Cutlass | `Cutlass`, `CutlassShield`, `CutlassEcu` | `FlangedMaceMotions` | `viking` (existing) | right + shield pairs |
| Crystal Sword | `CrystalSword` | `ZweihanderMotions` | `zweihander` (existing) | two hands, OffHand +0.09; the rest one-handed upright |
- [ ] **New material first (Crystal Sword):** `NewWeaponMeshes.CrystalSword` uses `WeaponMaterials.Crystal`, which does not exist — add it to `Editor/Battle/WeaponMaterials.cs` before dropping `NewWeaponMeshes.cs` in, or the whole file fails to compile (recipe in `CrystalSword/model.json` → `material`: teal tint over the steel set + emission).
- [ ] **Four attacks, Rapier and Cutlass:** `a1..a4` + `rip` (video 1 Riposte 1 of two); `handoff.json` `chain` gets `a4`; `FootageMocap.Apply(w, new[] { 23, 24, 25, 26 }, 35, 0.75f)` (Rapier), `new[] { 27, 28, 30, 31 }, 41, 0.75f` (Cutlass); a4 carries the stagger. Rapier `IsRound = true` (thrusts only).
- [ ] **Cutlass = video 1 only:** no card (numbers from the Arming Sword), no first-person footage, no video-2 third person — three video-1 cameras only, first-person idle keys from the Falchion/Arming idle. video1_map's attack-1 side pass is 216 frames (20784–21000): check its start before marking. The point sits 10 cm toward the spine (−Y): look at the trace tip in SwingPreview.
- [ ] **Short Sword = left-handed bake** (same route as Castillon Dagger / Hatchet above).
- [ ] **Longsword, Crystal Sword:** two-handed in the swings and the guard but the rest (attack 1 frame 0) is ONE hand — the marking lane's `weapon.json` `offhand` intervals carry it, as Zweihander; both into `s_drawnOverShoulder`. Longsword's two ripostes: Riposte 1.
- [ ] **Crystal Sword damage is a flagged pick** (physical 12 + magical 10 summed, `data.json` → `game.damage_why`); focus/casting and the class limit are the user's open decisions (`data.json` → `game.magic`, `class_access`).
- [ ] Class text (user's open decision): Mercenary `sword` node → "…Arming Sword, Viking Sword, Falchion, Longsword, Short Sword, Cutlass, Rapier, Zweihander."
