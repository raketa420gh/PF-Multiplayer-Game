using System.Collections.Generic;
using Game.Scripts.Editor.Battle;
using UnityEngine;

namespace Game.Scripts.Editor.Dungeon
{
    /// Generated meshes of the weapons of the two Dark and Darker videos, sized to DaD's meshes as video 1 triangulates them;
    /// placeholders for Tripo models. Weapon space as every generated weapon: origin at the (right) fist, +Z up the weapon,
    /// +Y the leading edge, X across the flat. The other staged weapons: Docs/Tasks/NewWeapons/NewWeaponMeshes.cs.txt.
    internal static class NewWeaponMeshes
    {
        /// Spear, 1.76 m, as long as the pitchfork (2.35 m in the capture's solve): the butt 15 cm behind the right fist, the left fist ~78 cm from the butt; a leaf
        /// blade 41 cm from the point to a pair of lugs swept back like barbs, an iron socket under them.
        public const float SpearButt = -0.15f;
        public const float SpearTip = 1.61f;
        public const float SpearLugs = SpearTip - 0.41f;
        public const float SpearOffHand = 0.63f;

        public static void Spear(WeaponMesh mesh)
        {
            const float shaft = 0.015f;
            const float socket = SpearLugs - 0.15f;
            Material iron = WeaponMaterials.Iron;

            // Ash shaft tapering a hair to the socket, an iron shoe on the butt, leather wraps under both fists.
            mesh.Revolve(WeaponMaterials.Wood, new[]
            {
                new Vector2(SpearButt + 0.04f, shaft + 0.0005f), new Vector2(0.6f, shaft), new Vector2(socket + 0.01f, shaft - 0.0015f)
            }, 10);
            mesh.Revolve(iron, new[]
            {
                new Vector2(SpearButt, 0.008f), new Vector2(SpearButt + 0.008f, 0.0135f), new Vector2(SpearButt + 0.055f, shaft + 0.0015f),
                new Vector2(SpearButt + 0.062f, shaft + 0.0005f)
            }, 10);
            WeaponParts.Grip(mesh, WeaponMaterials.Leather, -0.09f, 0.13f, shaft + 0.0015f, 0.04f, 1f);
            WeaponParts.Grip(mesh, WeaponMaterials.Leather, SpearOffHand - 0.12f, SpearOffHand + 0.12f, shaft + 0.0012f, 0.04f, 1f);

            // The socket: a collar, a cone narrowing up to the lugs and two langets nailed down the shaft.
            WeaponParts.Band(mesh, iron, socket, shaft + 0.004f, 0.007f, 0.0015f);
            mesh.Revolve(iron, new[]
            {
                new Vector2(socket, shaft + 0.0025f), new Vector2(socket + 0.05f, shaft + 0.001f), new Vector2(SpearLugs - 0.004f, 0.011f), new Vector2(SpearLugs + 0.01f, 0.009f)
            }, 10);
            Langets(mesh, iron, socket - 0.11f, socket, shaft);

            // A pair of lugs at the foot of the blade swept back like barbs, then the leaf: widest a third of the way up, a ridge down the middle.
            float w = SpearLugs;
            mesh.Plate(iron, new[]
            {
                new Vector2(-0.012f, w - 0.006f), new Vector2(-0.05f, w - 0.036f), new Vector2(-0.058f, w - 0.026f), new Vector2(-0.012f, w + 0.01f),
                new Vector2(0.012f, w + 0.01f), new Vector2(0.058f, w - 0.026f), new Vector2(0.05f, w - 0.036f), new Vector2(0.012f, w - 0.006f)
            }, new[] { 0.0045f, 0.002f, 0.002f, 0.0045f, 0.0045f, 0.002f, 0.002f, 0.0045f }, new Vector2(0f, w), 0.0045f);
            WeaponParts.Blade(mesh, WeaponMaterials.Steel, new[]
            {
                new Vector3(SpearLugs, 0.011f, 0.008f), new Vector3(SpearLugs + 0.05f, 0.021f, 0.0065f), new Vector3(SpearLugs + 0.13f, 0.03f, 0.0055f),
                new Vector3(SpearLugs + 0.22f, 0.028f, 0.0048f), new Vector3(SpearLugs + 0.31f, 0.018f, 0.004f), new Vector3(SpearLugs + 0.37f, 0.008f, 0.0028f),
                new Vector3(SpearTip, 0f, 0f)
            }, 0.12f);
        }

        /// Falchion, 0.99 m (the capture's solve): a broad single-edged blade 78.5 cm from the guard, its edge straight to
        /// the point, its back widening to a hollow clip that runs down to the point on the line of the edge; the guard 19 cm wide, its arms bent toward the blade; a wheel pommel 12 cm
        /// behind the fist.
        public const float FalchionGuard = 0.085f;
        public const float FalchionTip = 0.87f;
        public const float FalchionGripBack = 0.071f;

        public static void Falchion(WeaponMesh mesh)
        {
            const int steps = 16;
            const float edge = 0.02f;
            const float baseBack = -0.03f;
            const float wideBack = -0.052f;
            const float wide = 0.68f;
            Material iron = WeaponMaterials.Iron;
            List<Vector3[]> rings = new(steps + 1);

            // The edge goes straight to the point; the back swells to its widest, then a hollow clip sweeps down to the edge.
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                float z = Mathf.Lerp(FalchionGuard, FalchionTip, t);
                float back = Mathf.Lerp(baseBack, wideBack, Mathf.SmoothStep(0f, 1f, t / wide));
                float thickness = Mathf.Lerp(0.0036f, 0.0024f, t);

                if (t > wide)
                {
                    float s = (t - wide) / (1f - wide);
                    back = edge + (wideBack - edge) * Mathf.Pow(1f - s, 1.35f);
                    thickness *= 1f - s * 0.9f;
                }

                float bevel = Mathf.Lerp(back, edge, 0.55f);
                rings.Add(new[]
                {
                    new Vector3(0f, edge, z), new Vector3(thickness, bevel, z), new Vector3(thickness, back, z), new Vector3(-thickness, back, z), new Vector3(-thickness, bevel, z)
                });
            }

            mesh.Loft(WeaponMaterials.Steel, rings, WeaponMesh.Hard);

            // Guard bent toward the blade over a block round the ricasso, a leather grip with ferrules and a wheel pommel.
            WeaponParts.Box(mesh, iron, FalchionGuard - 0.009f, FalchionGuard + 0.009f, new Vector2(0.0085f, 0.032f), new Vector2(0.0065f, 0.03f), new Vector2(0f, -0.005f), new Vector2(0f, -0.005f));
            WeaponParts.Crossbar(mesh, iron, FalchionGuard, 0.095f, 0.007f, 0.03f, 1.5f);
            WeaponParts.Grip(mesh, WeaponMaterials.Leather, -FalchionGripBack, FalchionGuard - 0.009f, 0.0155f);
            WeaponParts.Band(mesh, iron, FalchionGuard - 0.013f, 0.018f, 0.004f, 0.002f, 0.82f);
            WeaponParts.Band(mesh, iron, -FalchionGripBack + 0.004f, 0.018f, 0.004f, 0.002f, 0.82f);
            mesh.Revolve(iron, WeaponParts.Ball(-FalchionGripBack - 0.024f * 0.85f, 0.024f), 12, 0.5f);
            mesh.Revolve(iron, WeaponParts.Ball(-FalchionGripBack - 0.024f * 1.85f, 0.005f), 6);
        }

        /// Halberd, 1.87 m, to the spear as Dark and Darker's is (2.50 m to 2.35 m in the capture): the butt 22 cm behind the right fist, the left fist ~1 m from the butt; a slender
        /// axe blade 9.5 cm on the shaft (HalberdBlade..HalberdBladeTop), its edge 18 cm long reaching 15-22 cm out to an upswept
        /// horn, a hooked fluke behind it, a 35 cm spike on top; the socket and langets clad the shaft 0.85 m down from the tip.
        public const float HalberdButt = -0.22f;
        public const float HalberdTip = 1.65f;
        public const float HalberdBladeTop = HalberdTip - 0.35f;
        public const float HalberdBlade = HalberdBladeTop - 0.095f;
        public const float HalberdHead = 1.25f;
        public const float HalberdOffHand = 0.72f;

        public static void Halberd(WeaponMesh mesh)
        {
            const float shaft = 0.016f;
            const float socket = HalberdTip - 0.65f;
            const float top = HalberdBladeTop + 0.02f;
            Material iron = WeaponMaterials.Iron;
            Material steel = WeaponMaterials.Steel;

            // An eight-sided shaft with an iron shoe; the head sits on a square socket whose langets clad the upper shaft.
            mesh.Revolve(WeaponMaterials.Wood, new[]
            {
                new Vector2(HalberdButt + 0.05f, shaft), new Vector2(0.5f, shaft), new Vector2(socket + 0.01f, shaft - 0.001f)
            }, 8);
            mesh.Revolve(iron, new[]
            {
                new Vector2(HalberdButt, 0.009f), new Vector2(HalberdButt + 0.008f, 0.0145f), new Vector2(HalberdButt + 0.065f, shaft + 0.0015f),
                new Vector2(HalberdButt + 0.072f, shaft + 0.0005f)
            }, 8);
            WeaponParts.Box(mesh, iron, socket, top, new Vector2(0.0175f, 0.0175f), new Vector2(0.0155f, 0.0155f));
            Langets(mesh, iron, socket - 0.2f, socket, shaft - 0.003f, 0.011f);
            WeaponParts.Band(mesh, iron, socket - 0.004f, shaft + 0.004f, 0.006f, 0.0015f);

            // The axe on the leading edge: short on the socket, a hollow edge slanting out and up to a swept horn. Axe and fluke are
            // drawn at the 1.98 m size and scaled by HalberdHead about the blade's middle.
            float t = HalberdBladeTop, b = t - 0.075f, mid = (b + t) * 0.5f;
            mesh.Matrix = Matrix4x4.TRS(new Vector3(0f, 0f, mid * (1f - HalberdHead)), Quaternion.identity, new Vector3(1f, HalberdHead, HalberdHead));
            mesh.Plate(steel, new[]
            {
                new Vector2(0.016f, b - 0.003f), new Vector2(0.07f, b - 0.02f), new Vector2(0.12f, b - 0.05f), new Vector2(0.124f, b - 0.012f),
                new Vector2(0.14f, b + 0.035f), new Vector2(0.18f, t + 0.02f), new Vector2(0.12f, t - 0.005f), new Vector2(0.06f, t - 0.008f),
                new Vector2(0.016f, t)
            }, new[] { 0.006f, 0.004f, 0f, 0f, 0f, 0f, 0.002f, 0.004f, 0.006f }, new Vector2(0.07f, (b + t) * 0.5f), 0.006f);
            WeaponParts.Rivet(mesh, iron, new Vector3(0.006f, 0.045f, (b + t) * 0.5f), Vector3.right, 0.006f);
            WeaponParts.Rivet(mesh, iron, new Vector3(-0.006f, 0.045f, (b + t) * 0.5f), Vector3.left, 0.006f);

            // The fluke behind: a hook curving down to a point.
            mesh.Plate(steel, new[]
            {
                new Vector2(-0.016f, b + 0.012f), new Vector2(-0.016f, t + 0.005f), new Vector2(-0.05f, b + 0.035f), new Vector2(-0.085f, b - 0.005f),
                new Vector2(-0.11f, b - 0.045f), new Vector2(-0.07f, b - 0.012f), new Vector2(-0.035f, b + 0.008f)
            }, new[] { 0.006f, 0.006f, 0.003f, 0.0015f, 0f, 0.0015f, 0.003f }, new Vector2(-0.04f, b + 0.02f), 0.0055f);
            mesh.Matrix = Matrix4x4.identity;

            // The top spike, square in section and stood on its corner, a little fuller just above the socket.
            WeaponParts.Blade(mesh, steel, new[]
            {
                new Vector3(top, 0.013f, 0.01f), new Vector3(top + 0.05f, 0.015f, 0.0085f), new Vector3(top + 0.15f, 0.01f, 0.006f),
                new Vector3(HalberdTip - 0.04f, 0.0045f, 0.0035f), new Vector3(HalberdTip, 0f, 0f)
            }, 0.3f);
        }

        /// A pair of iron strips nailed down two sides of the shaft.
        private static void Langets(WeaponMesh mesh, Material material, float from, float to, float offset, float halfWidth = 0.006f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                WeaponParts.Box(mesh, material, from, to, new Vector2(0.0018f, halfWidth), new Vector2(0.0018f, halfWidth * 1.25f), new Vector2(side * offset, 0f), new Vector2(side * offset, 0f));

                for (float z = from + 0.03f; z < to - 0.01f; z += 0.07f)
                    WeaponParts.Rivet(mesh, material, new Vector3(side * (offset + 0.0018f), 0f, z), Vector3.right * side, 0.0035f);
            }
        }
    }
}
