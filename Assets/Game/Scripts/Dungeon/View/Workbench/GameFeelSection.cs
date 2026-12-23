using System.Collections.Generic;
using System.Linq;
using Game.Scripts.Battle;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Scripts.Dungeon
{
    /// Game Feel Hub: timings, pauses and slows of the weapon in the hand (or any other), the walk and the tempo of the whole fight.
    /// A change goes to the server and works on every peer at once; Save keeps it for the next runs.
    public sealed class GameFeelSection : WorkbenchSection
    {
        private const int WeaponPage = 0;
        private const int MovementPage = 1;
        private const string ComboStartKey = "/ComboStart";
        private const string ComboEndKey = "/ComboEnd";

        public override string Title => "Game Feel Hub";

        private static readonly string[] s_pages = { "Weapon", "Movement", "Tempo" };

        private readonly List<Button> _pageTabs = new();
        private readonly List<Button> _groupTabs = new();
        private readonly List<FeelParameterRow> _rows = new();
        private readonly VisualElement _weaponBox;
        private readonly VisualElement _groupBar;
        private readonly VisualElement _swingBar;
        private readonly DropdownField _picker;
        private readonly Button _follow;
        private readonly Button _swing;
        private readonly AttackTimeline _timeline;
        private readonly Label _rest;
        private readonly Label _unsaved;
        private readonly Button _reset;
        private readonly Button _save;
        private readonly ScrollView _list;
        private WeaponConfig _weapon;
        private FeelGroup _group;
        private int _page;
        private bool _isFollowing = true;
        private bool _isSwinging;

        private GameFeelConfig Feel => Context.Feel;

        public GameFeelSection(DungeonContext context) : base(context)
        {
            VisualElement pages = WorkbenchUi.Box("wb-chips", Root);

            for (int i = 0; i < s_pages.Length; i++)
            {
                int page = i;
                _pageTabs.Add(WorkbenchUi.Action(s_pages[i], "wb-chip", () => SetPage(page), pages));
            }

            _weaponBox = WorkbenchUi.Box("wb-card", Root);
            VisualElement bar = WorkbenchUi.Box("wb-bar", _weaponBox);
            _picker = new DropdownField(Feel.Weapons.Select(weapon => weapon.name).ToList(), -1) { focusable = false };
            _picker.AddToClassList("wb-picker");
            _picker.RegisterValueChangedCallback(evt => PickWeapon(Feel.Weapons.First(weapon => weapon.name == evt.newValue)));
            bar.Add(_picker);
            _follow = WorkbenchUi.Action("In hand", "wb-button", () => _isFollowing = !_isFollowing, bar);
            Describe(_follow, () => "Always show the weapon the adventurer holds");
            _groupBar = WorkbenchUi.Box("wb-chips", _weaponBox);
            _timeline = new AttackTimeline();
            _weaponBox.Add(_timeline);
            _swingBar = WorkbenchUi.Box("wb-bar", _weaponBox);
            _swing = WorkbenchUi.Action("Swing by itself", "wb-button", ToggleSwing, _swingBar);
            Describe(_swing, () => "The adventurer repeats the series while the cursor is in the panel");
            _rest = WorkbenchUi.Text("Weapons rest here: go to the fencing hall or Dungeon Test", "wb-warning", _swingBar);

            _list = WorkbenchUi.Scroll("wb-list", Root);

            VisualElement footer = WorkbenchUi.Box("wb-footer", Root);
            _unsaved = WorkbenchUi.Text(string.Empty, "wb-unsaved", footer);
            _reset = WorkbenchUi.Action("Reset page", "wb-button", ResetPage, footer);
            Describe(_reset, () => "Back to the values of the weapon configs, this page only");
            WorkbenchUi.Action("Revert", "wb-button", Revert, footer);
            _save = WorkbenchUi.Action("Save", "wb-button", Save, footer);
            _save.AddToClassList("wb-button--main");
            Describe(_save, () => "Keep the tuning in GameFeel.asset: it survives content rebuilds and works in every run");
            WorkbenchUi.SetShown(_save, Application.isEditor);
            SetPage(WeaponPage);
        }

        public override void Refresh()
        {
            CombatComponent combat = Adventurer != null ? Adventurer.Fighter.Combat : null;

            if (_page == WeaponPage && _isFollowing && combat != null && combat.AttackWeapon != _weapon && Feel.GetGroups(combat.AttackWeapon).Count > 0)
                ShowWeapon(combat.AttackWeapon);

            if (_page == WeaponPage && _weapon == null)
                ShowWeapon(Feel.Weapons[0]);

            foreach (FeelParameterRow row in _rows)
                row.Refresh();

            WorkbenchUi.SetOn(_follow, _isFollowing);
            WorkbenchUi.SetOn(_swing, _isSwinging);
            WorkbenchUi.SetShown(_rest, combat != null && combat.IsPeaceful);
            Context.Battle.Input.SetAttackHeld(_isSwinging);
            RefreshTimeline(combat);
            int unsaved = Feel.UnsavedCount;
            _unsaved.text = unsaved > 0 ? $"{unsaved} not saved" : "all saved";
            WorkbenchUi.SetOn(_unsaved, unsaved > 0);
        }

        private void RefreshTimeline(CombatComponent combat)
        {
            MeleeAttackConfig attack = _group?.Target as MeleeAttackConfig;
            WorkbenchUi.SetShown(_timeline, _page == WeaponPage && attack != null);

            if (attack == null)
                return;

            bool isLast = _weapon.Attacks.Length > 0 && attack == _weapon.Attacks[^1];
            _timeline.Refresh(attack, Find(ComboStartKey), Find(ComboEndKey), !isLast, _weapon.ComboCooldown, combat);
            IReadOnlyList<FeelGroup> groups = Feel.GetGroups(_weapon);

            for (int i = 0; i < _groupTabs.Count; i++)
                _groupTabs[i].EnableInClassList("wb-chip--live", combat != null && combat.State == CombatState.Attack && combat.Attack == groups[i].Target);
        }

        private float Find(string suffix)
        {
            return _group.Parameters.First(parameter => parameter.Key.EndsWith(suffix)).Value;
        }

        private void SetPage(int page)
        {
            _page = page;

            for (int i = 0; i < _pageTabs.Count; i++)
                WorkbenchUi.SetOn(_pageTabs[i], i == page);

            WorkbenchUi.SetShown(_weaponBox, page == WeaponPage);

            if (page != WeaponPage)
                ShowGroup(page == MovementPage ? Feel.Movement : Feel.Tempo);
            else if (_weapon != null)
                ShowWeapon(_weapon);
        }

        private void PickWeapon(WeaponConfig weapon)
        {
            _isFollowing = false;
            ShowWeapon(weapon);
        }

        private void ShowWeapon(WeaponConfig weapon)
        {
            _weapon = weapon;
            _picker.SetValueWithoutNotify(weapon.name);
            _groupBar.Clear();
            _groupTabs.Clear();
            IReadOnlyList<FeelGroup> groups = Feel.GetGroups(weapon);

            foreach (FeelGroup group in groups)
                _groupTabs.Add(WorkbenchUi.Action(group.Title, "wb-chip", () => ShowGroup(group), _groupBar));

            ShowGroup(groups[Mathf.Min(1, groups.Count - 1)]);
        }

        private void ShowGroup(FeelGroup group)
        {
            _group = group;
            _list.Clear();
            _rows.Clear();

            foreach (FeelParameter parameter in group.Parameters)
            {
                FeelParameterRow row = new FeelParameterRow(parameter, Tune);
                Describe(row, () => $"{parameter.Hint}  ·  config value {parameter.Default:0.###}");
                _rows.Add(row);
                _list.Add(row);
            }

            if (_page != WeaponPage)
                return;

            IReadOnlyList<FeelGroup> groups = Feel.GetGroups(_weapon);

            for (int i = 0; i < _groupTabs.Count; i++)
                WorkbenchUi.SetOn(_groupTabs[i], groups[i] == group);
        }

        /// Here at once, so a dragged slider does not wait for the server, and on every other peer through it.
        private void Tune(FeelParameter parameter, float value)
        {
            int index = Feel.IndexOf(parameter);
            Feel.Set(index, value);
            Session.RpcTuneFeel((short)index, parameter.Value);
        }

        private void ToggleSwing()
        {
            _isSwinging = !_isSwinging;
        }

        private void ResetPage()
        {
            foreach (FeelParameter parameter in _group.Parameters)
            {
                if (parameter.IsChanged)
                    Tune(parameter, parameter.Default);
            }
        }

        private void Revert()
        {
            foreach (FeelParameter parameter in Feel.Parameters)
            {
                if (parameter.IsUnsaved)
                    Tune(parameter, parameter.Saved);
            }
        }

        private void Save()
        {
#if UNITY_EDITOR
            Feel.Save();
#endif
        }
    }
}
