using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Scripts.Dungeon
{
    /// Workbench (F2): the developer's panel over a running game, one tab per section. It holds the cursor while it is in use; a click
    /// on the game gives the control back and leaves the panel on the screen, so a change is tried at once.
    public sealed class WorkbenchView : DisplayableView
    {
        /// The panel holds the cursor; otherwise it only shows and the game is played.
        public bool IsFocused => IsShown && _isFocused;
        public bool IsTyping => IsFocused && _isTyping;

        [SerializeField]
        private DungeonContext _context;

        [SerializeField]
        private PanelSettings _panel;

        private const string FocusedText = "click the game to play  ·  F2 closes";
        private const string PlayingText = "playing  ·  F2 gives the cursor back";

        private readonly List<WorkbenchSection> _sections = new();
        private readonly List<Button> _tabs = new();
        private UIDocument _document;
        private VisualElement _frame;
        private VisualElement _body;
        private Label _status;
        private Label _hint;
        private WorkbenchSection _section;
        private bool _isFocused = true;
        private bool _isTyping;

        private void Awake()
        {
            _document = gameObject.AddComponent<UIDocument>();
            _document.panelSettings = _panel;
            _sections.Add(new GameFeelSection(_context));
            _sections.Add(new PlayerSection(_context));
            _sections.Add(new MonstersSection(_context));
            BuildFrame();
            Open(_sections[0]);
        }

        private void OnDisable()
        {
            _isTyping = false;
            _context.Battle.Input.SetTyping(false);
            _context.Battle.Input.SetAttackHeld(false);
        }

        private void Update()
        {
            // The document makes a new root every time its object is switched on.
            if (_document.rootVisualElement != null && _frame.parent != _document.rootVisualElement)
                Attach(_document.rootVisualElement);

            if (_context.LocalSession == null || _context.LocalSession.Object == null || !_context.LocalSession.Object.IsValid)
                return;

            for (int i = 0; i < _sections.Count; i++)
                WorkbenchUi.SetShown(_tabs[i], _sections[i].IsAvailable);

            _context.Battle.Input.SetTyping(IsTyping);
            _section.Refresh();
        }

        public override void Show()
        {
            SetFocused(true);
            base.Show();
        }

        /// F2: opens the panel, takes the cursor back from the game, closes the panel.
        public void Toggle()
        {
            if (IsShown && !_isFocused)
                SetFocused(true);
            else
                SetShown(!IsShown);
        }

        /// Escape does the same but never opens it.
        public void Escape()
        {
            if (IsTyping)
                Blur();
            else
                Toggle();
        }

        /// A click past the panel goes on with the game.
        public void ReleaseOnClick()
        {
            if (IsFocused && Input.GetMouseButtonDown(0) && !IsPointerOver())
                SetFocused(false);
        }

        private bool IsPointerOver()
        {
            IPanel panel = _frame.panel;

            if (panel == null)
                return false;

            Vector2 screen = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);

            return panel.Pick(RuntimePanelUtils.ScreenToPanel(panel, screen)) != null;
        }

        private void SetFocused(bool isFocused)
        {
            _isFocused = isFocused;

            if (_frame == null)
                return;

            Blur();
            _status.text = isFocused ? FocusedText : PlayingText;
            _frame.EnableInClassList("wb-frame--playing", !isFocused);
        }

        private void Blur()
        {
            (_frame.focusController?.focusedElement as VisualElement)?.Blur();
        }

        private void BuildFrame()
        {
            _frame = WorkbenchUi.Box("wb-frame");
            VisualElement header = WorkbenchUi.Box("wb-header", _frame);
            WorkbenchUi.Text("Workbench", "wb-title", header);
            _status = WorkbenchUi.Text(FocusedText, "wb-status", header);
            VisualElement tabs = WorkbenchUi.Box("wb-tabs", _frame);

            foreach (WorkbenchSection section in _sections)
            {
                _tabs.Add(WorkbenchUi.Action(section.Title, "wb-tab", () => Open(section), tabs));
                section.OnHint += OnHint;
            }

            _body = WorkbenchUi.Box("wb-body", _frame);
            _hint = WorkbenchUi.Text(string.Empty, "wb-hint", _frame);

            // Only text fields take the focus here.
            _frame.RegisterCallback<FocusInEvent>(_ => _isTyping = true);
            _frame.RegisterCallback<FocusOutEvent>(_ => _isTyping = false);
        }

        private void Attach(VisualElement root)
        {
            root.pickingMode = PickingMode.Ignore;
            root.Add(_frame);
            // The walking keys are also the ones that move the focus between controls and turn a slider.
            VisualElement tree = root.panel.visualTree;
            tree.RegisterCallback<NavigationMoveEvent>(Swallow, TrickleDown.TrickleDown);
            tree.RegisterCallback<NavigationSubmitEvent>(Swallow, TrickleDown.TrickleDown);
        }

        private static void Swallow(EventBase evt)
        {
            evt.StopImmediatePropagation();
            ((VisualElement)evt.currentTarget).focusController?.IgnoreEvent(evt);
        }

        private void Open(WorkbenchSection section)
        {
            _section = section;
            _body.Clear();
            _body.Add(section.Root);
            _hint.text = string.Empty;

            for (int i = 0; i < _tabs.Count; i++)
                WorkbenchUi.SetOn(_tabs[i], _sections[i] == section);
        }

        private void OnHint(string text)
        {
            _hint.text = text;
        }
    }
}
