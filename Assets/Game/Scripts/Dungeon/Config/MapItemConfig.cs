using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// The map every adventurer carries: it lies in its own slot for good and is never moved, dropped, stored or sold.
    /// The one thing done with a map is taking it out of the body of the fallen (InventoryActionsComponent.RpcStealMap).
    [CreateAssetMenu(menuName = "Game/Dungeon/Map Item")]
    public sealed class MapItemConfig : ItemConfig
    {
        public override ItemKind Kind => ItemKind.Map;

        public override bool CanEquip(EquipSlot slot)
        {
            return slot == EquipSlot.Map;
        }
    }
}
