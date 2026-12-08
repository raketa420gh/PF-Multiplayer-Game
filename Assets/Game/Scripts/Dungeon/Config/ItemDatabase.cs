using System;
using Game.Scripts.Battle;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    [CreateAssetMenu(menuName = "Game/Dungeon/Item Database")]
    public sealed class ItemDatabase : ScriptableObject
    {
        public ItemConfig[] Items => _items;
        public ItemConfig SoulHeart => _soulHeart;
        public MapItemConfig Map => _map;

        [SerializeField]
        private ItemConfig[] _items = Array.Empty<ItemConfig>();

        [SerializeField, Tooltip("Left in the body of a fallen adventurer; ItemStack.Seed keeps the PlayerId of its owner")]
        private ItemConfig _soulHeart;

        [SerializeField, Tooltip("Lies in the map slot of every character")]
        private MapItemConfig _map;

        [SerializeField]
        private Color[] _rarityColors =
        {
            new(0.55f, 0.55f, 0.55f), new(0.85f, 0.85f, 0.85f), new(0.35f, 0.75f, 0.35f), new(0.3f, 0.5f, 0.95f),
            new(0.65f, 0.35f, 0.9f), new(0.95f, 0.65f, 0.2f), new(0.95f, 0.35f, 0.25f)
        };

        public ItemConfig Get(int id)
        {
            return id > 0 && id <= _items.Length ? _items[id - 1] : null;
        }

        public T Get<T>(int id) where T : ItemConfig
        {
            return Get(id) as T;
        }

        public bool IsSoulHeart(in ItemStack stack)
        {
            return _soulHeart != null && stack.ItemId == _soulHeart.Id;
        }

        public bool IsMap(in ItemStack stack)
        {
            return _map != null && stack.ItemId == _map.Id;
        }

        public ItemConfig Find(string displayName)
        {
            foreach (ItemConfig item in _items)
            {
                if (item.DisplayName == displayName)
                    return item;
            }

            return null;
        }

        public Color GetRarityColor(ItemRarity rarity)
        {
            return _rarityColors[Mathf.Clamp((int)rarity, 0, _rarityColors.Length - 1)];
        }
    }
}
