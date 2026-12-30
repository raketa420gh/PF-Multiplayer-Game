using Fusion;
using Game.Scripts.Battle;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// A monster that has noticed nobody stands and roams slack, and shakes itself now and then; one with a target takes its fighting stance.
    public sealed class MonsterCalmComponent : NetworkBehaviour
    {
        private static readonly Vector2 s_shakePause = new(8f, 20f);

        [SerializeField]
        private MonsterComponent _monster;

        [SerializeField]
        private FighterAnimComponent _anim;

        private float _nextShake;

        public override void Spawned()
        {
            _nextShake = Time.time + Random.Range(s_shakePause.x, s_shakePause.y);
        }

        public override void Render()
        {
            // A folded skeleton gets up straight into the fight.
            _anim.SetCalm(_monster.IsRisen && !_monster.IsAlerted);

            if (Time.time < _nextShake)
                return;

            _nextShake = Time.time + Random.Range(s_shakePause.x, s_shakePause.y);
            _anim.PlayCalmShake();
        }
    }
}
