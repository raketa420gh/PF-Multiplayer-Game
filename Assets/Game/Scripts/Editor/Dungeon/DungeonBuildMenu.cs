using Game.Scripts.Editor.Battle;
using UnityEditor;

namespace Game.Scripts.Editor.Dungeon
{
    internal static class DungeonBuildMenu
    {
        [MenuItem("Tools/Game/Dungeon/Build All")]
        public static void BuildAll()
        {
            BattleAnimationBuilder.Build();
            BattleAudioBuilder.Build();
            DungeonAudioBuilder.Build();
            DungeonTextureBuilder.Build();
            WeaponTextureBuilder.Build();
            DungeonUiSpriteBuilder.Build();
            BattleContentBuilder.Build();
            DungeonContentBuilder.Build();
            CombatSoundBuilder.Build();
            DungeonSceneBuilder.Build();
            HubSceneBuilder.Build();
            CharacterSelectSceneBuilder.Build();
        }

        [MenuItem("Tools/Game/Dungeon/Build Audio")]
        public static void BuildAudio()
        {
            BattleAudioBuilder.Build();
            DungeonAudioBuilder.Build();
        }

        [MenuItem("Tools/Game/Dungeon/Build Textures")]
        public static void BuildTextures()
        {
            DungeonTextureBuilder.Build();
            WeaponTextureBuilder.Build();
            DungeonUiSpriteBuilder.Build();
        }

        [MenuItem("Tools/Game/Dungeon/Build Battle Content")]
        public static void BuildBattleContent()
        {
            BattleContentBuilder.Build();
        }

        [MenuItem("Tools/Game/Dungeon/Build Kit")]
        public static void BuildKit()
        {
            DungeonMedievalBuilder.Build();
        }

        [MenuItem("Tools/Game/Dungeon/Build Content")]
        public static void BuildContent()
        {
            DungeonContentBuilder.Build();
        }

        /// The classes (skills, spells, perks, subclasses, starting kits, their icons), without the full content build.
        [MenuItem("Tools/Game/Dungeon/Build Classes")]
        public static void BuildClasses()
        {
            DungeonContentBuilder.BuildClasses();
        }

        /// The soul heart item and the altar of resurrection, without the full content build.
        [MenuItem("Tools/Game/Dungeon/Build Resurrection")]
        public static void BuildResurrection()
        {
            DungeonContentBuilder.BuildResurrection();
        }

        /// The map item (DD-038), without the full content build; its slot is in the UI of the dungeon and hub scenes.
        [MenuItem("Tools/Game/Dungeon/Build Map")]
        public static void BuildMap()
        {
            DungeonContentBuilder.BuildMap();
        }

        /// The player's braies (the default underwear) on the character, without the full content build.
        [MenuItem("Tools/Game/Dungeon/Build Player Braies")]
        public static void BuildBraies()
        {
            DungeonContentBuilder.BuildBraies();
        }

        /// The pauper set (model parts, items, looks, wares, loot), without the full content build.
        [MenuItem("Tools/Game/Dungeon/Build Pauper Set")]
        public static void BuildPauper()
        {
            DungeonContentBuilder.BuildPauper();
        }

        /// The class sets, the cloaks and the rings (model parts, items, looks, wares, loot), without the full content build.
        [MenuItem("Tools/Game/Dungeon/Build Wardrobe")]
        public static void BuildWardrobe()
        {
            DungeonContentBuilder.BuildWardrobe();
        }

        /// The leather coif (prefab with cloth straps, item, look, wares, loot), without the full content build.
        [MenuItem("Tools/Game/Dungeon/Build Leather Coif")]
        public static void BuildLeatherCoif()
        {
            DungeonContentBuilder.BuildLeatherCoif();
        }

        /// The skeleton monsters (clips, controllers, weapons, prefabs), without the full content build.
        [MenuItem("Tools/Game/Dungeon/Build Skeletons")]
        public static void BuildSkeletons()
        {
            DungeonContentBuilder.RebuildSkeletons();
        }

        [MenuItem("Tools/Game/Dungeon/Build Scene")]
        public static void BuildScene()
        {
            DungeonSceneBuilder.Build();
        }

        [MenuItem("Tools/Game/Dungeon/Build Hub Scene")]
        public static void BuildHubScene()
        {
            HubSceneBuilder.Build();
        }

        /// The whole hub from the mockup export: content it relies on, the blockout prefab (overwritten) and the scene.
        [MenuItem("Tools/Game/Dungeon/Hub/Rebuild Hub From Mockup")]
        public static void RebuildHub()
        {
            DungeonContentBuilder.BuildHubContent();
            HubBlockoutBuilder.Build();
            HubSceneBuilder.Build();
            CharacterSelectSceneBuilder.Build();
        }

        [MenuItem("Tools/Game/Dungeon/Build Character Select Scene")]
        public static void BuildCharacterSelectScene()
        {
            CharacterSelectSceneBuilder.Build();
        }
    }
}
