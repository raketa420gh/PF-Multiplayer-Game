using System.Collections.Generic;
using Game.Scripts.Battle;
using Game.Scripts.Dungeon;
using Game.Scripts.Editor.Battle;
using UnityEditor;
using UnityEngine;

namespace Game.Scripts.Editor.Dungeon
{
    internal enum AxeStyle
    {
        Battle,
        Hatchet,
        Felling
    }

    /// Extra weapon visuals for the dungeon catalog, generated meshes like the battle weapons.
    internal static class DungeonWeaponPrefabBuilder
    {
        /// The écu's frame in the shield socket: the forearm lies in the two straps, slanting up across the board from the lower
        /// left, the back of the hand to the board and the fingers closed over the upper strap toward the bearer.
        public static readonly Quaternion EcuTurn = EcuSocket();
        /// The shield socket from the middle of the écu's face, in the écu's frame.
        public static readonly Vector3 EcuFist = new Vector3(0f, EcuHeight * 0.5f, -EcuThickness) + EcuStrap + Quaternion.Inverse(EcuTurn) * EcuSocketOffset;
        /// How far the thumb on the shut book points up from across it, in degrees: the hands pinch its sides with the
        /// thumbs slanting up and in over the front cover.
        public const float BookThumb = 45f;
        /// The staff's crystal ahead of the fist along the haft, metres: where a caster's spell leaves it.
        public const float StaffCrystal = 0.33f;

        private const float EcuHeight = 0.66f;
        private const float EcuThickness = 0.0154f;
        /// The middle of the upper strap from the middle of the écu's top rim (+x the bearer's right, +z the face), read off the model.
        private static Vector3 EcuStrap => new(-0.0099f, -0.1562f, -0.0495f);
        /// The shield socket (7 cm off the back of the hand, at the wrist) from the strap in the closed fist, in the socket's frame: the
        /// strap is a wide band the fingers go over from above, so its middle is nearer the wrist than a haft would be.
        private static Vector3 EcuSocketOffset => new(-0.048f, 0.02f, 0.098f);
        /// The forearm across the board, in degrees up from its level (the straps' own slant), and in from behind it: an arm
        /// long enough to lie flat on a board held before the chest would not reach the strap.
        private const float EcuSlant = 59f;
        private const float EcuRise = 32f;

        public static GameObject BuildAxe(string name, float handleLength, float headSize, AxeStyle style)
        {
            Material iron = WeaponMaterials.Iron;
            Material steel = WeaponMaterials.Steel;
            GameObject root = new GameObject(name);
            WeaponMesh mesh = new WeaponMesh();
            float head = handleLength - 0.12f;
            float h = headSize;
            // A long axe is held in both hands, the off hand at the butt. The haft of the double axe is a stout one.
            float butt = style == AxeStyle.Hatchet ? -0.13f : -0.48f;
            float g = style == AxeStyle.Battle ? 1.25f : 1f;

            // Oval haft with a knob at the butt, so the hand does not slip off.
            mesh.Revolve(style == AxeStyle.Battle ? WeaponMaterials.DarkWood : WeaponMaterials.Wood, new[]
            {
                new Vector2(butt, 0.014f * g), new Vector2(butt + 0.012f, 0.0215f * g), new Vector2(butt + 0.04f, 0.0185f * g), new Vector2(head - h * 0.4f, 0.017f * g),
                new Vector2(head + h * 0.2f, 0.019f * g), new Vector2(head + h * 0.2f + 0.012f, 0.014f * g)
            }, 10, 0.78f);

            if (style != AxeStyle.Battle)
                WeaponParts.Grip(mesh, WeaponMaterials.Leather, butt + 0.045f, style == AxeStyle.Hatchet ? 0.1f : butt + 0.19f, 0.0195f, 0.03f, 0.8f);

            // The eye wraps the haft; the blade is a wedge drawn from it down to the cutting edge.
            mesh.Revolve(iron, new[]
            {
                new Vector2(head - h * 0.2f, 0.021f * g), new Vector2(head - h * 0.17f, 0.025f * g), new Vector2(head + h * 0.17f, 0.025f * g), new Vector2(head + h * 0.2f, 0.021f * g)
            }, 10, 0.8f);

            Vector2[] blade = style switch
            {
                AxeStyle.Felling => new Vector2[]
                {
                    new(0.012f, head + h * 0.17f), new(h * 0.45f, head + h * 0.2f), new(h * 0.92f, head + h * 0.36f), new(h * 1.02f, head + h * 0.16f),
                    new(h * 1.04f, head - h * 0.04f), new(h * 1.0f, head - h * 0.24f), new(h * 0.9f, head - h * 0.42f), new(h * 0.45f, head - h * 0.22f), new(0.012f, head - h * 0.17f)
                },
                // A crescent on a narrow neck, the same above and below: the bit of a double axe.
                AxeStyle.Battle => new Vector2[]
                {
                    new(0.012f, head + h * 0.15f), new(h * 0.2f, head + h * 0.15f), new(h * 0.42f, head + h * 0.27f), new(h * 0.6f, head + h * 0.6f),
                    new(h * 0.7f, head + h * 0.34f), new(h * 0.745f, head + h * 0.115f), new(h * 0.745f, head - h * 0.115f), new(h * 0.7f, head - h * 0.34f),
                    new(h * 0.6f, head - h * 0.6f), new(h * 0.42f, head - h * 0.27f), new(h * 0.2f, head - h * 0.15f), new(0.012f, head - h * 0.15f)
                },
                _ => new Vector2[]
                {
                    new(0.012f, head + h * 0.17f), new(h * 0.35f, head + h * 0.2f), new(h * 0.8f, head + h * 0.44f), new(h * 0.93f, head + h * 0.22f),
                    new(h * 0.98f, head - h * 0.05f), new(h * 0.93f, head - h * 0.32f), new(h * 0.78f, head - h * 0.56f), new(h * 0.45f, head - h * 0.24f), new(0.012f, head - h * 0.17f)
                }
            };
            float[] wedge = style == AxeStyle.Battle
                ? new[] { 0.017f, 0.012f, 0.006f, 0f, 0f, 0f, 0f, 0f, 0f, 0.006f, 0.012f, 0.017f }
                : new[] { 0.017f, 0.009f, 0f, 0f, 0f, 0f, 0f, 0.009f, 0.017f };
            Vector2 middle = new Vector2(h * 0.42f, style == AxeStyle.Battle ? head : head - h * 0.02f);
            mesh.Plate(steel, blade, wedge, middle, 0.0095f);

            switch (style)
            {
                case AxeStyle.Battle:
                    // The second bit on the back of the eye, a finial on top, a pair of rings under the langets and an iron shoe on the butt.
                    mesh.Matrix = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 180f));
                    mesh.Plate(steel, blade, wedge, middle, 0.0095f);
                    mesh.Matrix = Matrix4x4.identity;
                    WeaponParts.Spike(mesh, iron, new Vector3(0f, 0f, head + h * 0.2f + 0.008f), new Vector3(0f, 0f, head + h * 0.2f + 0.06f), 0.015f, 6);
                    Langets(mesh, iron, head - h * 0.2f - 0.14f, head - h * 0.2f, 0.0135f * g);
                    WeaponParts.Band(mesh, iron, head - h * 0.2f - 0.17f, 0.0225f * g, 0.009f, 0.003f, 0.8f);
                    WeaponParts.Band(mesh, iron, head - h * 0.2f - 0.2f, 0.0225f * g, 0.009f, 0.003f, 0.8f);
                    mesh.Revolve(iron, new[]
                    {
                        new Vector2(butt - 0.004f, 0.012f * g), new Vector2(butt + 0.006f, 0.023f * g), new Vector2(butt + 0.085f, 0.0215f * g), new Vector2(butt + 0.092f, 0.0185f * g)
                    }, 10, 0.8f);
                    break;
                case AxeStyle.Felling:
                    WeaponParts.Box(mesh, iron, head - h * 0.16f, head + h * 0.16f, new Vector2(0.02f, 0.022f), new Vector2(0.02f, 0.022f), new Vector2(0f, -0.036f), new Vector2(0f, -0.036f));
                    break;
            }

            mesh.Attach(root.transform, name);
            root.AddComponent<WeaponVisual>();

            return Save(root);
        }

        /// The Tripo morning star: the ball's middle 55 cm ahead of the fist, which takes the lower half of the wrap; the butt
        /// 10 cm behind it.
        public static GameObject BuildMorningStar()
        {
            return BattleWeaponPrefabBuilder.BuildTripo("MorningStar", "MorningStar", BattleWeaponPrefabBuilder.TripoRod, 0.737f, new Vector3(0f, 0.884f, 0f), new Vector3(0f, 0f, 0.55f));
        }

        /// The Tripo staff (StaffMeshBuilder): a gnarled stick 1.6 m long, a leather wrap under the fist, the claws of its head
        /// shut on a crystal.
        public static GameObject BuildStaff()
        {
            GameObject root = new GameObject("Staff");
            // Gripped a third of the way down from the head, like a walking stick.
            Transform parent = BattleEditorUtility.CreateChild("Grip", root.transform, Vector3.zero).transform;
            GameObject model = BattleEditorUtility.CreateChild("Model", parent);
            model.AddComponent<MeshFilter>().sharedMesh = StaffMeshBuilder.Build("Staff", out Material[] materials);
            MeshRenderer renderer = model.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;

            // The staff is dark by itself: a spell cast through it burns at the crystal and lights it in its own colour
            // (SpellChargeComponent), the crystal being the emissive part of the head's material.
            SerializedObject visual = new SerializedObject(root.AddComponent<WeaponVisual>());
            BattleEditorUtility.Set(visual, "_castTip", BattleEditorUtility.CreateChild("Tip", parent, new Vector3(0f, 0f, StaffCrystal)).transform);
            BattleEditorUtility.Set(visual, "_glow", renderer);
            BattleEditorUtility.Set(visual, "_glowSlot", 0);
            visual.ApplyModifiedPropertiesWithoutUndo();

            return Save(root);
        }

        /// The Tripo club at the size of Dark and Darker's mesh (SK_Club): 0.79 m long, the fist 16 cm over the butt, head ~10.5 cm.
        /// The grip is ~4 cm (the fingers close round it) and swells smoothly into the head. The hitbox (0.88 m) stays as the
        /// footage triangulated it, past the mesh's tip, as in DaD.
        public static GameObject BuildClub()
        {
            return BattleWeaponPrefabBuilder.BuildTripo(DungeonWeaponLibrary.Club, "Club", BattleWeaponPrefabBuilder.TripoRod, Vector3.one * 0.808f, new Vector3(0f, 0.1955f, 0f),
                Vector3.zero, BattleWeaponPrefabBuilder.ProfileHaft("Club", 0.27f, 0.8f, 0.0235f, 0.065f));
        }

        /// Dark and Darker's flanged mace, 0.87 m long: a thick hewn wooden haft cut off square at the butt, rougher where the fist
        /// holds it, one iron ring at its top; over it the iron head, a socket that opens like a tulip into seven flat flanges
        /// (13 cm across near the top, each drawn out to a knuckle) under a knob with a small point.
        public static GameObject BuildFlangedMace()
        {
            const int flanges = 7;
            const int steps = 10;
            const float haft = 0.0175f;
            float from = FlangedMaceMotions.HeadFrom, to = FlangedMaceMotions.HeadTo, back = FlangedMaceMotions.Back;
            float socket = from - 0.07f;

            Material iron = WeaponMaterials.Iron;
            Material steel = WeaponMaterials.Steel;
            GameObject root = new GameObject("FlangedMace");
            Transform parent = BattleEditorUtility.CreateChild("Grip", root.transform, Vector3.zero).transform;
            WeaponMesh mesh = new WeaponMesh();
            List<Vector3> path = new(steps + 1);
            List<Vector2> radii = new(steps + 1);

            // A hewn stick: it wanders a hair and is a little thicker toward the butt.
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                path.Add(new Vector3(Mathf.Sin(t * 8f) * 0.002f, Mathf.Sin(t * 5f + 1f) * 0.002f, Mathf.Lerp(back, socket + 0.02f, t)));
                radii.Add(new Vector2(Mathf.Lerp(haft + 0.0015f, haft - 0.001f, t), Mathf.Lerp(haft + 0.0015f, haft - 0.001f, t) * 0.95f));
            }

            mesh.Tube(WeaponMaterials.DarkWood, path, radii, 9, Vector3.up, WeaponMesh.Hard);
            // The lower third is rougher and darker under the fist.
            WeaponParts.Grip(mesh, WeaponMaterials.DarkLeather, back + 0.012f, 0.13f, haft + 0.002f, 0.03f, 0.96f);
            WeaponParts.Band(mesh, iron, socket, haft + 0.004f, 0.008f, 0.002f);
            // The socket widens into the core the flanges are forged to; a knob and a small point close it.
            mesh.Revolve(iron, new[]
            {
                new Vector2(socket + 0.006f, haft + 0.001f), new Vector2(from - 0.015f, haft + 0.002f), new Vector2(from + 0.03f, haft + 0.008f), new Vector2(to - 0.04f, haft + 0.014f),
                new Vector2(to - 0.012f, haft + 0.01f), new Vector2(to, haft - 0.002f)
            }, flanges * 2);
            mesh.Revolve(iron, new[]
            {
                new Vector2(to - 0.004f, 0.012f), new Vector2(to + 0.006f, 0.016f), new Vector2(to + 0.014f, 0.013f), new Vector2(to + 0.02f, 0.006f),
                new Vector2(FlangedMaceMotions.Tip, 0.0015f)
            }, 8);

            // A flange: a flat plate narrow at the socket and widest near the top, cut back to the knob; thick at the root, thin and bright at the rim.
            Vector2[] outline =
            {
                new Vector2(haft, from - 0.012f), new Vector2(haft + 0.012f, from + 0.005f), new Vector2(0.046f, from + 0.055f), new Vector2(0.066f, to - 0.042f),
                new Vector2(0.058f, to - 0.026f), new Vector2(0.036f, to - 0.008f), new Vector2(haft - 0.004f, to + 0.002f)
            };
            float[] thickness = { 0.0045f, 0.004f, 0.0028f, 0.0014f, 0.0016f, 0.003f, 0.0045f };
            Matrix4x4 matrix = mesh.Matrix;

            for (int i = 0; i < flanges; i++)
            {
                mesh.Matrix = matrix * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, i * 360f / flanges));
                mesh.Plate(i % 2 == 0 ? iron : steel, outline, thickness, new Vector2(0.03f, (from + to) * 0.5f), 0.0055f);
            }

            mesh.Matrix = matrix;
            mesh.Attach(parent, "FlangedMace");
            root.AddComponent<WeaponVisual>();

            return Save(root);
        }

        /// The Tripo war maul scaled to the 1.36 m of Dark and Darker's: a square haft, the head a block bound with crossed
        /// straps between two iron faces, its middle at the strike point. The faces look along the knuckles' line: the way
        /// the maul is swung. At this size the model's haft is 6 cm thick and swallows the fingers: below the collar it is
        /// made as thick as the fists close.
        public static GameObject BuildWarMaul()
        {
            return BattleWeaponPrefabBuilder.BuildTripo("WarMaul", "WarMaul", BattleWeaponPrefabBuilder.TripoRod, Vector3.one * 1.385f, new Vector3(0f, 0.911f, 0f),
                new Vector3(0f, 0f, (WarMaulMotions.HeadFrom + WarMaulMotions.HeadTo) * 0.5f), BattleWeaponPrefabBuilder.SlimHaft("WarMaul", 0.8f, 0.835f, 0.72f));
        }

        /// Dark and Darker's spear cut to 1.76 m (generated, NewWeaponMeshes.Spear): the right fist 15 cm over the butt.
        public static GameObject BuildSpear()
        {
            return BuildGenerated("Spear", NewWeaponMeshes.Spear);
        }

        /// Dark and Darker's falchion, 0.99 m (generated, NewWeaponMeshes.Falchion): the guard 8.5 cm ahead of the fist, the edge leading.
        public static GameObject BuildFalchion()
        {
            return BuildGenerated("Falchion", NewWeaponMeshes.Falchion);
        }

        /// Dark and Darker's halberd cut to 1.87 m as the spear is (generated, NewWeaponMeshes.Halberd): the right fist 22 cm over the butt, the axe's edge leading.
        public static GameObject BuildHalberd()
        {
            return BuildGenerated("Halberd", NewWeaponMeshes.Halberd);
        }

        /// The pitchfork, 1.76 m (Tools/WeaponGen/pitchfork.py): the right fist 15 cm over the butt, the middle tine on
        /// the line of the shaft, the tines side by side in the first thrust.
        public static GameObject BuildPitchfork()
        {
            return BattleWeaponPrefabBuilder.BuildTripo("Pitchfork", "Pitchfork", BattleWeaponPrefabBuilder.TripoRod * Quaternion.Euler(0f, 90f, 0f), 1f, new Vector3(0f, -NewWeaponMeshes.SpearButt, 0f), Vector3.zero);
        }

        /// The quarterstaff, 1.83 m (Tools/WeaponGen/quarterstaff.py): the right fist 30 cm over the butt.
        public static GameObject BuildQuarterstaff()
        {
            return BattleWeaponPrefabBuilder.BuildTripo("Quarterstaff", "Quarterstaff", BattleWeaponPrefabBuilder.TripoRod, 1f, new Vector3(0f, QuarterstaffMotions.Butt, 0f), Vector3.zero);
        }

        private static GameObject BuildGenerated(string name, System.Action<WeaponMesh> build)
        {
            GameObject root = new GameObject(name);
            WeaponMesh mesh = new WeaponMesh();
            build(mesh);
            mesh.Attach(root.transform, name);
            root.AddComponent<WeaponVisual>();

            return Save(root);
        }

        /// Below the muzzle line, how far the knuckles of the fist on the crossbow's grip point (degrees): the fist holds the
        /// wrist of the stock as a pistol grip, the stock over the thumb and running on past the knuckles, so a level stock
        /// leaves the wrist straight on a forearm that rises to it.
        public const float CrossbowGrip = 40f;

        /// Socket space of the right hand (y = the knuckles, z = the thumb) from the crossbow's own (z = the muzzle, y = the top).
        public static Matrix4x4 CrossbowInHand
        {
            get
            {
                Quaternion turn = Quaternion.AngleAxis(-CrossbowGrip, Vector3.right);

                return Matrix4x4.TRS(turn * new Vector3(0f, 0f, 0.035f), Quaternion.LookRotation(turn * Vector3.up, turn * Vector3.forward), Vector3.one);
            }
        }

        public static GameObject BuildCrossbow()
        {
            const int steps = 12;
            const float span = 0.36f;

            Material wood = WeaponMaterials.DarkWood;
            Material iron = WeaponMaterials.Iron;
            GameObject root = new GameObject("Crossbow");
            WeaponMesh mesh = new WeaponMesh { Matrix = CrossbowInHand };

            // Tiller: slim at the butt, deepest under the lock, with a groove rail on top for the bolt.
            mesh.Loft(wood, new[]
            {
                WeaponParts.BoxRing(-0.18f, new Vector2(0.017f, 0.026f), new Vector2(0f, -0.034f)), WeaponParts.BoxRing(-0.02f, new Vector2(0.02f, 0.03f), new Vector2(0f, -0.026f)),
                WeaponParts.BoxRing(0.2f, new Vector2(0.023f, 0.03f), new Vector2(0f, -0.02f)), WeaponParts.BoxRing(0.48f, new Vector2(0.022f, 0.022f), new Vector2(0f, -0.012f)),
                WeaponParts.BoxRing(0.56f, new Vector2(0.018f, 0.016f), new Vector2(0f, -0.008f))
            }, WeaponMesh.Hard);
            WeaponParts.Box(mesh, WeaponMaterials.Horn, 0.2f, 0.55f, new Vector2(0.006f, 0.002f), new Vector2(0.006f, 0.002f), new Vector2(0f, 0.011f), new Vector2(0f, 0.009f));

            // Steel prod swept back to the nocks, braced by the string.
            List<Vector3> prod = new(steps + 1);
            List<Vector2> radii = new(steps + 1);

            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps * 2f - 1f;
                prod.Add(new Vector3(t * span, 0.004f, 0.5f - 0.12f * t * t));
                radii.Add(new Vector2(Mathf.Lerp(0.015f, 0.009f, Mathf.Abs(t)), Mathf.Lerp(0.0065f, 0.004f, Mathf.Abs(t))));
            }

            mesh.Tube(WeaponMaterials.Steel, prod, radii, 6, Vector3.forward, WeaponMesh.Hard);
            mesh.Rod(WeaponMaterials.String, prod[0] + Vector3.back * 0.004f, prod[steps] + Vector3.back * 0.004f, 0.0022f, 0.0022f, 5);
            WeaponParts.Box(mesh, WeaponMaterials.String, 0.47f, 0.53f, new Vector2(0.027f, 0.022f), new Vector2(0.027f, 0.022f), new Vector2(0f, -0.006f), new Vector2(0f, -0.006f), 0.5f);

            // Stirrup, lock nut and the long trigger lever under the tiller.
            List<Vector3> stirrup = new();
            List<Vector2> stirrupRadii = new();

            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI * 2f / 12f;
                stirrup.Add(new Vector3(Mathf.Cos(angle) * 0.045f, -0.004f, 0.6f + Mathf.Sin(angle) * 0.05f));
                stirrupRadii.Add(Vector2.one * 0.004f);
            }

            mesh.Tube(iron, stirrup, stirrupRadii, 5, Vector3.up, WeaponMesh.Soft, true);
            mesh.Rod(WeaponMaterials.Horn, new Vector3(-0.012f, 0.008f, 0.2f), new Vector3(0.012f, 0.008f, 0.2f), 0.011f, 0.011f, 8);
            mesh.Tube(iron, new[] { new Vector3(0f, -0.05f, 0.19f), new Vector3(0f, -0.066f, 0.1f), new Vector3(0f, -0.07f, -0.08f) },
                new[] { new Vector2(0.004f, 0.005f), new Vector2(0.004f, 0.004f), new Vector2(0.004f, 0.003f) }, 5, Vector3.up);

            mesh.Attach(root.transform, "Crossbow");
            root.AddComponent<WeaponVisual>();

            return Save(root);
        }

        /// The spellbook rides in the left hand socket (x = the back of the hand, y = the fingers, z = the thumb). Open, it
        /// lies on the palm with its spine along the fingers and the pages up; closed, it stands between both hands, which
        /// pinch its sides below the middle: the spine in the book hand, the fore-edge with the brass corners in the other,
        /// across the book from the thumb turned BookThumb down.
        public static GameObject BuildBook()
        {
            Material cover = WeaponMaterials.BookCover;
            Material pages = BattleEditorUtility.GetMaterial("BookPages", new Color(0.85f, 0.8f, 0.65f), 0f, 0.1f);
            Material brass = WeaponMaterials.Brass;
            Material glow = BattleEditorUtility.GetUnlitMaterial("Crystal", new Color(0.5f, 0.75f, 1f, 0.9f));
            GameObject root = new GameObject("Book");
            WeaponMesh open = new WeaponMesh();
            Matrix4x4 palm = Matrix4x4.TRS(new Vector3(-0.04f, -0.16f, 0f), Quaternion.LookRotation(Vector3.up, Vector3.left), Vector3.one);

            // Two boards hinged on the spine, each with its block of pages and brass corners.
            for (int side = -1; side <= 1; side += 2)
            {
                open.Matrix = palm * Matrix4x4.TRS(new Vector3(0f, -0.012f, 0f), Quaternion.Euler(0f, 0f, side * 12f), Vector3.one);
                WeaponParts.Box(open, cover, 0f, 0.24f, new Vector2(0.078f, 0.005f), new Vector2(0.078f, 0.005f), new Vector2(side * 0.082f, 0f), new Vector2(side * 0.082f, 0f));
                WeaponParts.Box(open, pages, 0.008f, 0.232f, new Vector2(0.07f, 0.011f), new Vector2(0.07f, 0.011f), new Vector2(side * 0.076f, 0.016f), new Vector2(side * 0.076f, 0.016f), 0.5f);

                foreach (float z in new[] { 0.004f, 0.212f })
                    WeaponParts.Box(open, brass, z, z + 0.024f, new Vector2(0.014f, 0.0065f), new Vector2(0.014f, 0.0065f), new Vector2(side * 0.148f, 0f), new Vector2(side * 0.148f, 0f));
            }

            open.Matrix = palm;
            WeaponParts.Shaft(open, cover, -0.002f, 0.242f, 0.012f, 0.012f, 8);
            open.Loft(glow, new[]
            {
                WeaponMesh.Ellipse(new Vector3(0f, 0.035f, 0.12f), Vector3.right, Vector3.forward, 0.001f, 0.001f, 6),
                WeaponMesh.Ellipse(new Vector3(0f, 0.06f, 0.12f), Vector3.right, Vector3.forward, 0.022f, 0.022f, 6),
                WeaponMesh.Ellipse(new Vector3(0f, 0.095f, 0.12f), Vector3.right, Vector3.forward, 0.001f, 0.001f, 6)
            }, WeaponMesh.Hard);

            // Shut, pinched at its side a quarter of the way up: the head of the book toward +x, the front cover under the
            // thumb (-y), the fingers round the back cover, the spine in this hand.
            WeaponMesh closed = new WeaponMesh { Matrix = Matrix4x4.Rotate(Quaternion.Euler(0f, -BookThumb, 0f)) };
            const float top = 0.15f;
            const float bottom = -0.05f;
            const float width = 0.17f;
            Vector2 boards = new Vector2((top - bottom) * 0.5f, 0.004f);
            Vector2 middle = new Vector2((top + bottom) * 0.5f, 0.01f);

            foreach (float y in new[] { -0.013f, 0.033f })
                WeaponParts.Box(closed, cover, 0f, width, boards, boards, new Vector2(middle.x, y), new Vector2(middle.x, y));

            Vector2 block = new Vector2(boards.x - 0.006f, 0.019f);
            WeaponParts.Box(closed, pages, 0.006f, width - 0.006f, block, block, middle, middle, 0.5f);
            // The spine sits nearly flush with the boards: one standing out by its radius showed its round side to the eye in
            // the block and read as a book turned sideways.
            closed.Rod(cover, new Vector3(bottom, middle.y, 0.02f), new Vector3(top, middle.y, 0.02f), 0.024f, 0.024f, 10);

            foreach (float x in new[] { bottom + 0.012f, top - 0.012f })
            {
                foreach (float y in new[] { -0.013f, 0.033f })
                    WeaponParts.Box(closed, brass, width - 0.024f, width + 0.002f, new Vector2(0.014f, 0.0065f), new Vector2(0.014f, 0.0065f), new Vector2(x, y), new Vector2(x, y));
            }

            closed.Loft(glow, new[]
            {
                WeaponMesh.Ellipse(new Vector3(middle.x, -0.016f, width * 0.5f), Vector3.right, Vector3.forward, 0.001f, 0.001f, 6),
                WeaponMesh.Ellipse(new Vector3(middle.x, -0.034f, width * 0.5f), Vector3.right, Vector3.forward, 0.022f, 0.022f, 6),
                WeaponMesh.Ellipse(new Vector3(middle.x, -0.052f, width * 0.5f), Vector3.right, Vector3.forward, 0.001f, 0.001f, 6)
            }, WeaponMesh.Hard);

            WeaponVisual visual = root.AddComponent<WeaponVisual>();
            BattleEditorUtility.Set(visual, "_bookOpen", open.Attach(root.transform, "Book", "Open"));
            BattleEditorUtility.Set(visual, "_bookClosed", closed.Attach(root.transform, "BookClosed", "Closed"));
            // The strike of the footage folds the book shut by video frame 7 and opens it again from frame 90 (clip = x0.75).
            BattleEditorUtility.Set(visual, "_attackShut", new Vector2(7f, 90f) * 0.75f / BattleAnimationBuilder.FrameRate);
            BattleEditorUtility.Set(visual, "_equipOpen", DungeonWeaponLibrary.BookEquipOpen);
            BattleEditorUtility.Set(visual, "_unequipShut", DungeonWeaponLibrary.BookUnequipShut);
            visual.SetClosed(false);

            return Save(root);
        }

        /// The Tripo écu, 53 cm across, its upper strap in the fist: turned in the shield socket (+X along the forearm, +Y the
        /// thumb, +Z the back of the hand) as the forearm lies in it slanting up to the fist.
        public static GameObject BuildEcu()
        {
            return BattleWeaponPrefabBuilder.BuildTripo("Ecu", "Ecu", EcuTurn, 0.7304f, new Vector3(0f, 0.977f, 0.03f), -(EcuTurn * EcuStrap + EcuSocketOffset));
        }

        public static GameObject BuildMagicOrb()
        {
            Material glow = BattleEditorUtility.GetUnlitMaterial("MagicOrb", new Color(0.6f, 0.7f, 1f, 1f));
            GameObject root = new GameObject("MagicOrb");
            BattleEditorUtility.CreatePrimitive(PrimitiveType.Sphere, "Core", root.transform, Vector3.zero, Vector3.zero, Vector3.one * 0.22f, glow);

            Light light = root.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 5f;
            light.intensity = 2.5f;
            DungeonLightLayers.Set(light, DungeonLightLayers.Everything);
            light.shadows = LightShadows.None;

            TrailRenderer trail = root.AddComponent<TrailRenderer>();
            trail.time = 0.25f;
            trail.widthCurve = AnimationCurve.Linear(0f, 0.12f, 1f, 0f);
            trail.sharedMaterial = glow;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            return Save(root);
        }

        /// Iron straps nailed along both flats of a haft to keep the head on and the wood from being cut.
        private static void Langets(WeaponMesh mesh, Material material, float from, float to, float offset)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                WeaponParts.Box(mesh, material, from, to, new Vector2(0.0018f, 0.007f), new Vector2(0.0018f, 0.008f), new Vector2(side * offset, 0f), new Vector2(side * offset, 0f));

                for (float z = from + 0.03f; z < to - 0.01f; z += 0.07f)
                    WeaponParts.Rivet(mesh, material, new Vector3(side * (offset + 0.0018f), 0f, z), Vector3.right * side, 0.0035f);
            }
        }

        /// The shield socket in the écu's frame, turned into the écu's frame in the socket: +x along the forearm toward the
        /// fingers, +z the back of the hand, toward the board.
        private static Quaternion EcuSocket()
        {
            Vector3 slant = Quaternion.Euler(0f, 0f, EcuSlant) * Vector3.right;
            Vector3 forearm = slant * Mathf.Cos(EcuRise * Mathf.Deg2Rad) + Vector3.forward * Mathf.Sin(EcuRise * Mathf.Deg2Rad);
            Vector3 back = Vector3.ProjectOnPlane(Vector3.forward, forearm).normalized;

            return Quaternion.Inverse(Quaternion.LookRotation(back, Vector3.Cross(back, forearm)));
        }

        private static GameObject Save(GameObject root)
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
                renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{BattleEditorUtility.PrefabsFolder}/{root.name}.prefab");
            Object.DestroyImmediate(root);

            return prefab;
        }
    }
}
