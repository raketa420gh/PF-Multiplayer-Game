using Fusion;
using UnityEngine;

namespace Game.Scripts.Dungeon
{
    /// Base for anything the adventurer can hold F on. Progress is tracked by the interacting player.
    public abstract class InteractableComponent : NetworkBehaviour
    {
        public virtual string Prompt => _prompt;
        public virtual float HoldTime => _holdTime;
        public virtual bool IsAvailable => true;
        /// Altars: held at Magical Interaction speed instead of Interaction speed.
        public virtual bool IsMagical => false;
        /// The adventurer stands still instead of holding F; turning away cancels.
        public virtual bool IsRooting => false;
        /// Which busy animation the adventurer plays while holding F.
        public virtual byte BusyKind => AdventurerComponent.BusyInteract;
        /// The adventurer puts away whatever is in hand while holding F.
        public virtual bool IsHandsOccupied => false;

        [SerializeField]
        private string _prompt = "Interact";

        [SerializeField]
        private float _holdTime = 1f;

        /// Whether this very adventurer may hold F on it: an altar of resurrection asks for a soul heart and the health to pay.
        public virtual bool CanUse(AdventurerComponent adventurer) => IsAvailable;

        /// Called on the state authority when the hold completes.
        public abstract void Complete(AdventurerComponent adventurer);

        /// The hold has started; it completes at the given tick unless cancelled.
        public virtual void Begin(AdventurerComponent adventurer, int completeTick)
        {
        }

        public virtual void Cancel(AdventurerComponent adventurer)
        {
        }
    }
}
