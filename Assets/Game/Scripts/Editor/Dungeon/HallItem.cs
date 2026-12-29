using System;
using UnityEngine;

namespace Game.Scripts.Editor.Dungeon
{
    /// One object of a room's mockup (Docs/LevelMockups/Atlas/data): Unity room-local metres from the middle of the cell (of the
    /// hall's first cell, +Z running into its second one), pivot at the bottom middle, size X × Y × Z, yaw in degrees.
    [Serializable]
    internal sealed class HallItem
    {
        public string id;
        public string cat;
        public string name;
        public float[] p;
        public float[] s;
        public float ry;
        /// A tilted prop: its rotation as a Unity quaternion (x, y, z, w) in place of the yaw.
        public float[] q;
        public bool round;
        public string color;
        public float i;
        public float r;
        /// What a lamp is for: "bake" steady and baked, "switch" anyone puts out; a room with none has its lamps shared at random.
        public string role;
        /// A shaft light's aim point and the full angle of its cone.
        public float[] at;
        public float a;
        /// Place in a room's sequence, offset of an opening slab, what a lever drives and how far a lift goes.
        public int order;
        /// One of the room's levers that open its secret once all are pulled, in any order: its number from 1.
        public int gear;
        public float[] open;
        public string action;
        public float travel;
        /// The lift is an iron cage, not a plank deck.
        public bool cage;
        /// Look key of the mockup (rock, stone, planks…): the PBR surface of a kit block.
        public string m;
        /// A natural boulder: the game puts a turned DungeonRock of the block's size in its place.
        public bool boulder;
        /// A ready model: the game puts this piece of DungeonPillarBuilder in the block's place.
        public string model;
        /// The mockup draws this prop of detail pieces: its block body is not drawn.
        public bool hide;

        public Vector3 Position => new(p[0], p[1], p[2]);
        public Vector3 Size => s is { Length: 3 } ? new Vector3(s[0], s[1], s[2]) : Vector3.zero;
        public Quaternion Rotation => Quaternion.Euler(0f, ry, 0f);
    }
}
