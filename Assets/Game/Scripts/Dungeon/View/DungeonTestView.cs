using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// Dev panel (F2). Dungeon Test: calls the chosen monster in front of the adventurer, or takes every monster away.
    /// Hub: lifts the character to the level cap; no monsters there.
    public sealed class DungeonTestView : DisplayableView
    {
        [SerializeField]
        private DungeonContext _context;

        [SerializeField]
        private Rect _area = new(20f, 120f, 260f, 600f);

        [SerializeField]
        private bool _isHub;

        private void OnGUI()
        {
            PlayerSessionComponent session = _context.LocalSession;

            if (session == null || (!_isHub && _context.Director == null))
                return;

            GUILayout.BeginArea(_area, _isHub ? "Dev · F2" : "Dungeon Test · F2", GUI.skin.window);

            if (_isHub)
            {
                if (GUILayout.Button("Max Level"))
                    session.RpcMaxLevel();
            }
            else
            {
                IReadOnlyList<NetworkObject> monsters = _context.Director.TestMonsters;

                for (int i = 0; i < monsters.Count; i++)
                {
                    if (GUILayout.Button(monsters[i].name))
                        session.RpcSpawnTestMonster((byte)i);
                }

                if (GUILayout.Button("Clear monsters"))
                    session.RpcSpawnTestMonster(byte.MaxValue);
            }

            GUILayout.EndArea();
        }
    }
}
