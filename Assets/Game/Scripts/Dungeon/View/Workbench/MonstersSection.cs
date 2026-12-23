using System.Collections.Generic;
using Fusion;
using UnityEngine.UIElements;

namespace Game.Scripts.Dungeon
{
    /// Dungeon Test: calls the chosen monster in front of the adventurer, or takes every monster away.
    public sealed class MonstersSection : WorkbenchSection
    {
        public override string Title => "Monsters";
        public override bool IsAvailable => Context.Director != null && Context.Match != null && Context.Match.IsTest;

        private bool _isBuilt;

        public MonstersSection(DungeonContext context) : base(context)
        {
        }

        public override void Refresh()
        {
            if (_isBuilt || !IsAvailable)
                return;

            _isBuilt = true;
            VisualElement bar = WorkbenchUi.Box("wb-bar", Root);
            WorkbenchUi.Text("Call a monster in front of you", "wb-group-title", bar);
            WorkbenchUi.Action("Clear all", "wb-button", () => Session.RpcSpawnTestMonster(byte.MaxValue), bar);
            ScrollView list = WorkbenchUi.Scroll("wb-list", Root);
            IReadOnlyList<NetworkObject> monsters = Context.Director.TestMonsters;

            for (int i = 0; i < monsters.Count; i++)
            {
                byte index = (byte)i;
                WorkbenchUi.Action(monsters[i].GetComponent<MonsterComponent>().Config.DisplayName, "wb-line", () => Session.RpcSpawnTestMonster(index), list);
            }
        }
    }
}
