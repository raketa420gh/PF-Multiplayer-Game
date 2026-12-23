using System;
using UnityEngine.UIElements;

namespace Game.Scripts.Dungeon
{
    /// One tab of the workbench. A new section = a class like this, added to the list in WorkbenchView.
    public abstract class WorkbenchSection
    {
        /// A line about what is under the cursor, shown at the bottom of the panel.
        public event Action<string> OnHint;

        public abstract string Title { get; }
        public virtual bool IsAvailable => true;
        public VisualElement Root { get; } = WorkbenchUi.Box("wb-section");

        protected DungeonContext Context => _context;
        protected PlayerSessionComponent Session => _context.LocalSession;
        protected AdventurerComponent Adventurer => _context.LocalAdventurer != null && _context.LocalAdventurer.Object != null && _context.LocalAdventurer.Object.IsValid ? _context.LocalAdventurer : null;

        private readonly DungeonContext _context;

        protected WorkbenchSection(DungeonContext context)
        {
            _context = context;
        }

        /// Every frame while the section is on the screen.
        public abstract void Refresh();

        protected void Describe(VisualElement element, Func<string> text)
        {
            element.RegisterCallback<PointerEnterEvent>(_ => OnHint?.Invoke(text()));
            element.RegisterCallback<PointerLeaveEvent>(_ => OnHint?.Invoke(string.Empty));
        }
    }
}
