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
