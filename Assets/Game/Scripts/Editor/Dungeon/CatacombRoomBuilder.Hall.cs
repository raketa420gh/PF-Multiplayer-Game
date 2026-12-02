using System.Collections.Generic;
using Game.Scripts.Dungeon;
using UnityEditor;
using UnityEngine;

namespace Game.Scripts.Editor.Dungeon
{
    /// The Great Hall, the shaft of Mornheim: the key room of the catacombs, two cells long (the middle cell and the one along its
    /// local +Z), built like every mockup room from its file in the atlas (ApplyMockup). Its own are the six outer sides with
    /// both doorways open, which the generator blinds where they face rock (the mockup's shell draws the same sides), and the
    /// map of two cells.
    internal static partial class CatacombRoomBuilder
    {
        public const string HallName = "GreatHallShaft";
        public const string HallTitle = "Great Hall";

        /// The six outer sides of the hall: the middle of each and its yaw, local +Z running out of the room.
        private static readonly (Vector3 position, float yaw)[] s_hallSides =
        {
            (new Vector3(0f, 0f, -Pitch * 0.5f), 180f), (new Vector3(Pitch * 0.5f, 0f, 0f), 90f), (new Vector3(-Pitch * 0.5f, 0f, 0f), 270f),
            (new Vector3(0f, 0f, Pitch * 1.5f), 0f), (new Vector3(Pitch * 0.5f, 0f, Pitch), 90f), (new Vector3(-Pitch * 0.5f, 0f, Pitch), 270f)
        };

        /// The hall has no layout of the page, only its mockup.
        private static Layout HallLayout => new() { Name = HallName, Title = HallTitle, Items = new List<Item>() };

        /// The key room's prefab, built from its mockup when missing.
        public static CatacombRoomComponent BuildHall()
        {
            HallMarkers();
            CatacombRoomComponent existing = AssetDatabase.LoadAssetAtPath<CatacombRoomComponent>($"{Folder}/{HallName}.prefab");

            return existing != null && !IsOverwriting ? existing : ApplyMockup(HallLayout).Prefab;
        }

        /// Map of the hall's two cells stacked, its first cell at the bottom, as the generator cuts it.
        public static Texture2D RenderHallMap(Transform hall)
        {
            Texture2D[] cells =
            {
                DungeonMinimapBuilder.Render(hall, hall.position, Pitch * 0.5f, MapPixels, $"Catacomb{HallName}A", true),
                DungeonMinimapBuilder.Render(hall, hall.TransformPoint(Vector3.forward * Pitch), Pitch * 0.5f, MapPixels, $"Catacomb{HallName}B", true)
            };
            Texture2D map = new Texture2D(MapPixels, MapPixels * 2, TextureFormat.RGBA32, false);

            for (int i = 0; i < cells.Length; i++)
                map.SetPixels(0, i * MapPixels, MapPixels, MapPixels, cells[i].GetPixels());

            map.Apply();
            Texture2D saved = DungeonMinimapBuilder.Save(map, $"Catacomb{HallName}", true);
            Object.DestroyImmediate(map);

            foreach (Texture2D cell in cells)
                AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(cell));

            return saved;
        }

        /// Markers of the networked pieces first made for the hall.
        private static void HallMarkers()
        {
            Marker("Trap Vent", CatacombMarkerKind.Trap, GreatHallContentBuilder.Vent);
            Marker("Trap Collapse", CatacombMarkerKind.Trap, GreatHallContentBuilder.Collapse);
            Marker("Container GoldPile", CatacombMarkerKind.Container, GreatHallContentBuilder.GoldPile);
        }

        /// The two doorways of each of the six outer sides, as the generator expects of the key room.
        private static void HallSides(Transform hall)
        {
            foreach ((Vector3 position, float yaw) in s_hallSides)
                DungeonMapBuilder.Place(Prefab("CatacombSide3"), hall, position, yaw).name = "Wall Doorways";
        }
    }
}
