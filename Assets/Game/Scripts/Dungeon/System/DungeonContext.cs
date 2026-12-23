using System;
using System.Collections.Generic;
using Game.Scripts.Battle;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// Scene-level service locator for the dungeon: shared configs, local session and local adventurer.
    public sealed class DungeonContext : MonoBehaviour
    {
        public static DungeonContext Instance => s_instance;

        public event Action<PlayerSessionComponent> OnLocalSessionChanged;
        public event Action<AdventurerComponent> OnLocalAdventurerChanged;
        /// A line for the local player's screen (NoticeView).
        public event Action<string> OnNotice;
        /// Points of the floor a taken map has shown the local player (MapFogView clears the fog around them).
        public event Action<IReadOnlyList<Vector3>> OnMapRevealed;

        public BattleContext Battle => _battle;
        public ItemDatabase Items => _items;
        public ClassConfig[] Classes => _classes;
        public DungeonConfig Config => _config;
        /// Hand tuning of the battle configs (the workbench turns it).
        public GameFeelConfig Feel => _feel;
        public PlayerSessionComponent LocalSession => _localSession;
        public AdventurerComponent LocalAdventurer => _localAdventurer;
        public MatchComponent Match => _match;
        public DungeonDirector Director => _director;
        /// Generator of the floor laid out anew every run; null where every floor is fixed.
        public CatacombGenerator Catacombs => _catacombs;

        [SerializeField]
        private BattleContext _battle;

        [SerializeField]
        private ItemDatabase _items;

        [SerializeField]
        private ClassConfig[] _classes;

        [SerializeField]
        private DungeonConfig _config;

        [SerializeField]
        private GameFeelConfig _feel;

        [SerializeField]
        private DungeonDirector _director;

        [SerializeField]
        private CatacombGenerator _catacombs;

        private static DungeonContext s_instance;
        private PlayerSessionComponent _localSession;
        private AdventurerComponent _localAdventurer;
        private MatchComponent _match;

        private void Awake()
        {
            s_instance = this;

            // The character select screen has no fight to tune.
            if (_feel != null)
                _feel.Apply();
        }

        private void OnDestroy()
        {
            if (s_instance == this)
                s_instance = null;
        }

        public ClassConfig GetClass(int id)
        {
            foreach (ClassConfig config in _classes)
            {
                if (config.Id == id)
                    return config;
            }

            return _classes[0];
        }

        public void SetLocalSession(PlayerSessionComponent session)
        {
            _localSession = session;
            OnLocalSessionChanged?.Invoke(session);
        }

        public void SetLocalAdventurer(AdventurerComponent adventurer)
        {
            _localAdventurer = adventurer;
            OnLocalAdventurerChanged?.Invoke(adventurer);
        }

        public void SetMatch(MatchComponent match)
        {
            _match = match;
        }

        public void Notify(string text)
        {
            OnNotice?.Invoke(text);
        }

        public void RevealMap(IReadOnlyList<Vector3> points)
        {
            OnMapRevealed?.Invoke(points);
        }
    }
}
