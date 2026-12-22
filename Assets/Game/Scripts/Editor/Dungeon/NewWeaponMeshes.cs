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
        /// Spear, 2.35 m (the capture's solve): the butt 15 cm behind the right fist, the left fist ~78 cm from the butt; a leaf
        /// blade 41 cm from the point to a pair of lugs swept back like barbs, an iron socket under them.
        public const float SpearButt = -0.15f;
        public const float SpearTip = 2.2f;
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

        /// A pair of iron strips nailed down two sides of the shaft.
        /// Falchion, 0.99 m (the capture's solve): a broad single-edged blade 78.5 cm from the guard, widening to a hollow clip that
        /// runs up to the point on the line of the spine; the guard 19 cm wide, its arms bent toward the blade; a wheel pommel 12 cm
        /// behind the fist.
        public const float FalchionGuard = 0.085f;
        public const float FalchionTip = 0.87f;
        public const float FalchionGripBack = 0.071f;

        public static void Falchion(WeaponMesh mesh)
        {
            const int steps = 16;
            const float spine = -0.02f;
            const float baseEdge = 0.03f;
            const float wideEdge = 0.052f;
            const float wide = 0.68f;
            Material iron = WeaponMaterials.Iron;
            List<Vector3[]> rings = new(steps + 1);

            // Spine straight to the point; the edge swells to its widest at WideAt, then a hollow clip sweeps up to the spine.
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                float z = Mathf.Lerp(FalchionGuard, FalchionTip, t);
                float edge = Mathf.Lerp(baseEdge, wideEdge, Mathf.SmoothStep(0f, 1f, t / wide));
                float thickness = Mathf.Lerp(0.0036f, 0.0024f, t);

                if (t > wide)
                {
                    float s = (t - wide) / (1f - wide);
                    edge = spine + (wideEdge - spine) * Mathf.Pow(1f - s, 1.35f);
                    thickness *= 1f - s * 0.9f;
                }

                float bevel = Mathf.Lerp(spine, edge, 0.45f);
                rings.Add(new[]
                {
                    new Vector3(0f, edge, z), new Vector3(thickness, bevel, z), new Vector3(thickness, spine, z), new Vector3(-thickness, spine, z), new Vector3(-thickness, bevel, z)
                });
            }

            mesh.Loft(WeaponMaterials.Steel, rings, WeaponMesh.Hard);

            // Guard bent toward the blade over a block round the ricasso, a leather grip with ferrules and a wheel pommel.
            WeaponParts.Box(mesh, iron, FalchionGuard - 0.009f, FalchionGuard + 0.009f, new Vector2(0.0085f, 0.032f), new Vector2(0.0065f, 0.03f), new Vector2(0f, 0.005f), new Vector2(0f, 0.005f));
            WeaponParts.Crossbar(mesh, iron, FalchionGuard, 0.095f, 0.007f, 0.03f, 1.5f);
            WeaponParts.Grip(mesh, WeaponMaterials.Leather, -FalchionGripBack, FalchionGuard - 0.009f, 0.0155f);
            WeaponParts.Band(mesh, iron, FalchionGuard - 0.013f, 0.018f, 0.004f, 0.002f, 0.82f);
            WeaponParts.Band(mesh, iron, -FalchionGripBack + 0.004f, 0.018f, 0.004f, 0.002f, 0.82f);
            mesh.Revolve(iron, WeaponParts.Ball(-FalchionGripBack - 0.024f * 0.85f, 0.024f), 12, 0.5f);
            mesh.Revolve(iron, WeaponParts.Ball(-FalchionGripBack - 0.024f * 1.85f, 0.005f), 6);
        }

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
