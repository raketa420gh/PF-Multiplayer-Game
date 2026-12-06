using System;
using Game.Scripts.Battle;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    [CreateAssetMenu(menuName = "Game/Dungeon/Treasure Item")]
    public sealed class TreasureItemConfig : ItemConfig
    {
        public override ItemKind Kind => ItemKind.Treasure;
        /// Coin purses: how many coins fit inside (ItemStack.Coins); 0 = a plain treasure.
        public int CoinCapacity => _coinCapacity;
        /// The coins a purse holds.
        public ItemConfig Coin => _coin;

        [SerializeField]
        private int _coinCapacity;

        [SerializeField]
        private ItemConfig _coin;

        /// The purse config of an item, null when it is not one.
        public static TreasureItemConfig PurseOf(ItemConfig config) => config is TreasureItemConfig { _coinCapacity: > 0 } purse ? purse : null;
    }
}
