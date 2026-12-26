using System.Text;
using Fusion;
using Game.Scripts.Battle;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Game.Scripts.Dungeon
{
    /// In-dungeon HUD: health, timer, swarm warning, interaction ring, skills, spells, belt and status effects.
    public sealed class DungeonHudView : DisplayableView
    {
        [System.Serializable]
        private sealed class AbilitySlot
        {
            public GameObject Root;
            public Image Icon;
            public TMP_Text Glyph;
            public TMP_Text Key;
            public TMP_Text Charges;
            public Image Cooldown;
        }

        [System.Serializable]
        private sealed class BeltSlot
        {
            public GameObject Root;
            public Image Icon;
            public TMP_Text Glyph;
            public TMP_Text Count;
            public Image Frame;
            /// Fuel left in a torch: a filled bar under the icon, its parent the bar's back.
            public Image Fuel;
        }

        /// Weapon set key with the tall box of its weapons above: the main one, the off-hand one inset in the corner.
        [System.Serializable]
        private sealed class WeaponSet
        {
            public TMP_Text Key;
            public Image KeyFrame;
            public Image BoxFrame;
            public Image Main;
            public Image Off;
        }

        [System.Serializable]
        private sealed class EffectCell
        {
            public GameObject Root;
            public Image Frame;
            public Image Icon;
            public TMP_Text Glyph;
            public TMP_Text Time;
        }

        [SerializeField]
        private DungeonContext _context;

        [SerializeField]
        private Image _healthFill;

        [SerializeField]
        private Image _recoverableFill;

        [SerializeField]
        private TMP_Text _healthText;

        [SerializeField]
        private Image _healthFlash;

        [SerializeField]
        private float _flashIn = 0.08f;

        [SerializeField]
        private float _flashOut = 0.55f;

        [SerializeField]
        private float _flashAlpha = 0.85f;

        [SerializeField]
        private TMP_Text _nameText;

        [SerializeField]
        private TMP_Text _timerText;

        [SerializeField]
        private TMP_Text _floorText;

        [SerializeField]
        private TMP_Text _swarmText;

        [SerializeField]
        private TMP_Text _weaponText;

        [SerializeField]
        private TMP_Text _effectsText;

        [SerializeField]
        private TMP_Text _promptText;

        [SerializeField]
        private ArcGraphic _promptRing;

        [SerializeField]
        private Image _castBar;

        [SerializeField]
        private TMP_Text _castText;

        [SerializeField]
        private GameObject _castRoot;

        [SerializeField]
        private AbilitySlot[] _skills;

        [SerializeField]
        private AbilitySlot[] _spells;

        [SerializeField]
        private BeltSlot[] _belt;

        [SerializeField]
        [FormerlySerializedAs("_throwCrosshair")]
        private AimCrosshairView _aimCrosshair;

        [SerializeField]
        private Image _vignette;

        [SerializeField]
        private TMP_Text _killText;

        [SerializeField]
        private TMP_Text _readiedText;

        [SerializeField]
        private Image _bossFill;

        [SerializeField]
        private GameObject _bossRoot;

        [SerializeField]
        private TMP_Text _bossText;

        [SerializeField]
        private WeaponSet[] _weaponSets;

        [SerializeField]
        private EffectCell[] _effectCells;

        [SerializeField, Tooltip("Icon of each status effect kind, by its value; an empty one shows the initials")]
        private Sprite[] _effectIcons;

        [SerializeField]
        private Color _debuffColor = new(0.55f, 0.16f, 0.12f);

        [SerializeField]
        private Color _beltSelectedColor = new(1f, 0.85f, 0.4f);

        [SerializeField]
        private Color _beltIdleColor = new(0.45f, 0.36f, 0.22f);

        private readonly StringBuilder _builder = new();

        private SpellMarkerView _marker;
        private int _lastHealth = -1;
        private float _flashTime = float.MaxValue;

        private void Awake()
        {
            _marker = SpellMarkerView.Create();
        }

        private void OnDisable()
        {
            if (_marker != null)
                _marker.Hide();
        }

        private void OnDestroy()
        {
            if (_marker != null)
                Destroy(_marker.gameObject);
        }

        private void Update()
        {
            AdventurerComponent adventurer = _context.LocalAdventurer;

            if (adventurer == null || adventurer.Object == null || !adventurer.Object.IsValid)
                return;

            UpdateHealth(adventurer);
            UpdateMatch(adventurer);
            UpdateCombat(adventurer);
            UpdatePrompt(adventurer);
            UpdateAbilities(adventurer);
            UpdateBelt(adventurer);
            UpdateEffects(adventurer);
            UpdateReadied(adventurer);
            UpdateMarker(adventurer);
            UpdateBoss(adventurer);
            UpdateAimCrosshair(adventurer);
        }

        private void UpdateReadied(AdventurerComponent adventurer)
        {
            AbilityConfig spell = adventurer.ReadiedSpellConfig;

            if (adventurer.Form != ShapeshiftForm.None)
            {
                _readiedText.text = $"<color=#9c6>{adventurer.Form} form</color>  <size=70%>press the form key again to return</size>";

                return;
            }

            if (spell == null)
            {
                _readiedText.text = string.Empty;

                return;
            }

            int index = adventurer.SkillCount + adventurer.ReadiedSpell;
            string charges = spell.IsCooldownBased ? $"{Mathf.CeilToInt(adventurer.GetCooldownLeft(index))}s" : $"{adventurer.GetCharges(index)}/{adventurer.GetMaxCharges(index)}";
            _readiedText.text = adventurer.HasFocus
                ? $"<color=#{ColorUtility.ToHtmlStringRGB(spell.Color)}>{spell.DisplayName}</color>  [RMB] hold and release: {Describe(spell)}   {charges}"
                : $"<color=#f66>{spell.DisplayName}: requires a {(adventurer.Class.Focus == CastFocus.Instrument ? "instrument" : "magical focus")} in hand</color>";
        }

        /// Area spells show their circle while the cast is held: around the caster for a burst or an aura, on the ground for a ground area.
        private void UpdateMarker(AdventurerComponent adventurer)
        {
            AbilityConfig spell = adventurer.ReadiedSpellConfig;
            AbilityTargeting targeting = spell != null ? spell.Targeting : AbilityTargeting.Self;

            if (!adventurer.IsHoldingCast || targeting is not (AbilityTargeting.Ground or AbilityTargeting.Aura))
            {
                _marker.Hide();

                return;
            }

            Vector3 center = targeting == AbilityTargeting.Ground ? adventurer.GetGroundPoint(spell.Range) : adventurer.transform.position;
            _marker.Place(center, spell.Radius, spell.Color, adventurer.CastCharge >= 1f);
        }

        private static string Describe(AbilityConfig spell)
        {
            return spell.Targeting switch
            {
                AbilityTargeting.Hitscan => $"ray, {spell.Range:0}m",
                AbilityTargeting.Ground => $"area on the ground, {spell.Range:0}m",
                AbilityTargeting.Projectile => $"missile, {spell.Range:0}m",
                AbilityTargeting.Aura => spell.AuraTime > 0f ? "aura around you" : "burst around you",
                _ => "on you"
            };
        }

        /// Thrown items aim with the throw; a bow with its draw; a crossbow is drawn while loaded and closes in with the reload.
        private void UpdateAimCrosshair(AdventurerComponent adventurer)
        {
            CombatComponent combat = adventurer.Fighter.Combat;

            if (adventurer.HasBeltItemInHand)
            {
                bool isReleasing = combat.State == CombatState.Busy && combat.BusyKind is AdventurerComponent.BusyThrowRelease or AdventurerComponent.BusyTorchThrow;
                _aimCrosshair.Refresh(adventurer.Inventory.GetEquippedConfig<ItemConfig>((EquipSlot)adventurer.BeltSlot) is { IsAimed: true },
                    adventurer.IsAimingThrow, adventurer.ThrowDraw, isReleasing);

                return;
            }

            WeaponConfig weapon = combat.Weapon;

            if (weapon.IsRanged && weapon.Ranged.IsManualReload)
                _aimCrosshair.Refresh(true, combat.IsLoaded || combat.State == CombatState.Reload, combat.IsLoaded ? 1f : combat.ReloadProgress, combat.State == CombatState.Recoil);
            else
                _aimCrosshair.Refresh(weapon.IsRanged, combat.State == CombatState.Draw, combat.DrawPower, combat.State == CombatState.Reload);
        }

        private void UpdateBoss(AdventurerComponent adventurer)
        {
            MonsterComponent boss = null;
            float best = 22f * 22f;

            foreach (MonsterComponent monster in MonsterComponent.All)
            {
                if (!monster.IsBoss || monster.Fighter.Health.IsDead || monster.Floor != adventurer.Floor)
                    continue;

                float distance = (monster.transform.position - adventurer.transform.position).sqrMagnitude;

                if (distance < best)
                {
                    best = distance;
                    boss = monster;
                }
            }

            _bossRoot.SetActive(boss != null);

            if (boss == null)
                return;

            _bossFill.fillAmount = boss.Fighter.Health.Progress;
            _bossText.text = boss.Config.DisplayName;
        }

        private void UpdateHealth(AdventurerComponent adventurer)
        {
            HealthComponent health = adventurer.Fighter.Health;
            _healthFill.fillAmount = health.Progress;
            _recoverableFill.fillAmount = health.RecoverableProgress;
            _healthText.text = $"{health.CurrentHealth} / {health.MaxHealth}";
            UpdateHealthFlash(health.CurrentHealth);
            PlayerSessionComponent session = adventurer.Session;
            string className = adventurer.SubclassConfig != null ? $"{adventurer.SubclassConfig.Name} {adventurer.Class.DisplayName}" : adventurer.Class.DisplayName;
            _nameText.text = session != null ? $"{session.DisplayName}  ·  {className} {session.Level}" : className;
            int window = DungeonAdmission.WindowLeft(adventurer.Runner);
            _killText.text = $"Kills {adventurer.Kills}   XP +{adventurer.RunExperience}" + (window >= 0 ? $"\n<color=#9ab8d8>Late entry open {window / 60}:{window % 60:00}</color>" : string.Empty);

            _vignette.color = new Color(0.1f, 0f, 0.2f, adventurer.IsInSwarm ? 0.55f : 0f);
        }

        /// Taken damage flashes a red glow under the bar: a quick rise, then a slow fade.
        private void UpdateHealthFlash(int current)
        {
            if (_lastHealth >= 0 && current < _lastHealth)
                _flashTime = 0f;

            _lastHealth = current;
            _flashTime += Time.deltaTime;
            float alpha = _flashTime < _flashIn ? _flashTime / _flashIn : 1f - Mathf.Clamp01((_flashTime - _flashIn) / _flashOut);
            Color color = _healthFlash.color;
            color.a = Mathf.SmoothStep(0f, 1f, alpha) * _flashAlpha;
            _healthFlash.color = color;
        }

        private void UpdateMatch(AdventurerComponent adventurer)
        {
            MatchComponent match = _context.Match;
            DungeonDirector director = _context.Director;
            _floorText.text = director != null && adventurer.Floor <= director.Floors.Count ? director.Floors[adventurer.Floor - 1].Title : "Dungeon";

            if (match == null || !match.IsRunning)
            {
                _timerText.text = "--:--";
                _swarmText.text = string.Empty;

                return;
            }

            float left = match.GetTimeLeft(adventurer.Floor);
            _timerText.text = $"{Mathf.FloorToInt(left / 60f):00}:{Mathf.FloorToInt(left % 60f):00}";
            _timerText.color = left < 60f ? new Color(1f, 0.3f, 0.2f) : Color.white;

            if (!match.Config.IsSwarmEnabled)
            {
                float portal = match.GetTimeToNextPortal(adventurer.Floor);
                _swarmText.text = portal >= 0f ? $"Next portal in {Mathf.FloorToInt(portal / 60f)}:{Mathf.FloorToInt(portal % 60f):00}" : "All portals are open";

                return;
            }

            Vector3 delta = adventurer.transform.position - match.GetSwarmCenter(adventurer.Floor);
            delta.y = 0f;
            float distance = delta.magnitude - match.GetSafeRadius(adventurer.Floor);
            float next = match.GetSwarmTimeToNextStage(adventurer.Floor);

            _swarmText.text = adventurer.IsInSwarm
                ? $"<color=#f55>DARK SWARM  ·  safe zone {distance:0}m away</color>"
                : next > 0f ? $"Swarm {(match.IsSwarmActive(adventurer.Floor) ? "closes" : "rises")} in {Mathf.CeilToInt(next)}s" : "Swarm is closing";
        }

        private void UpdateCombat(AdventurerComponent adventurer)
        {
            CombatComponent combat = adventurer.Fighter.Combat;
            bool isCrossbow = combat.Weapon.Ranged.IsManualReload;
            int ammo = adventurer.CountAmmo(combat.WeaponSlot);
            int bolts = isCrossbow ? ammo : combat.QuiverArrows;
            string count = bolts == int.MaxValue ? string.Empty : isCrossbow ? $"  bolts {bolts}" : ammo < int.MaxValue ? $"  arrows {bolts}/{ammo}" : $"  arrows {bolts}";
            string state = combat.State switch
            {
                CombatState.Idle => (isCrossbow ? !combat.IsLoaded : bolts == 0) ? "[R] reload" : string.Empty,
                CombatState.Attack => combat.IsRiposte ? "Riposte" : $"Attack {combat.AttackIndex + 1}",
                CombatState.Busy => adventurer.Pending.ToString(),
                _ => combat.State.ToString()
            };
            InventoryComponent inventory = adventurer.Inventory;
            ItemConfig held = adventurer.HasBeltItemInHand ? inventory.GetConfig(inventory.GetEquipped((EquipSlot)adventurer.BeltSlot)) : null;
            _weaponText.text = held != null
                ? $"{held.DisplayName}  <size=70%>{(state.Length > 0 ? state : held is ConsumableItemConfig { IsLight: true } ? "[RMB] hold to throw  [X] put away" : "[LMB] use  [RMB] put away")}</size>"
                : $"{combat.Weapon.DisplayName}  <size=70%>{state}{count}</size>";

            int activeSlot = adventurer.HasBeltItemInHand || adventurer.IsHolstered ? -1 : combat.WeaponSlot;

            for (int i = 0; i < _weaponSets.Length; i++)
            {
                WeaponSet set = _weaponSets[i];
                bool isActive = i == activeSlot;
                set.Key.color = isActive ? _beltSelectedColor : new Color(0.55f, 0.5f, 0.42f);
                set.KeyFrame.color = set.BoxFrame.color = isActive ? _beltSelectedColor : _beltIdleColor;
                ShowIcon(set.Main, inventory.GetConfig(inventory.GetEquipped(i == 0 ? EquipSlot.Weapon1Main : EquipSlot.Weapon2Main)), isActive);
                set.Off.transform.parent.gameObject.SetActive(ShowIcon(set.Off, inventory.GetConfig(inventory.GetEquipped(i == 0 ? EquipSlot.Weapon1Off : EquipSlot.Weapon2Off)), isActive));
            }

            bool isCasting = combat.State == CombatState.Busy && !adventurer.IsDrinking && combat.BusyKind is not (AdventurerComponent.BusyAbility or AdventurerComponent.BusyThrowRelease) && adventurer.Pending is PendingAction.Ability or PendingAction.Consumable or PendingAction.Utility or PendingAction.Shapeshift;
            _castRoot.SetActive(isCasting || combat.State == CombatState.Draw);

            if (adventurer.IsHoldingCast)
            {
                AbilityConfig spell = adventurer.ReadiedSpellConfig;
                float charge = adventurer.CastCharge;
                _castBar.fillAmount = charge;
                _castText.text = spell == null ? string.Empty : charge < 1f ? spell.DisplayName : $"{spell.DisplayName}  <size=70%>release to cast</size>";
            }
            // The bar stays full until the spell has left the staff.
            else if (adventurer.IsReleasingCast)
            {
                _castBar.fillAmount = 1f;
                _castText.text = adventurer.CastSpell != null ? adventurer.CastSpell.DisplayName : string.Empty;
            }
            else
            {
                _castBar.fillAmount = combat.State == CombatState.Draw ? combat.DrawPower : combat.BusyProgress;
                _castText.text = adventurer.Pending switch
                {
                    PendingAction.Ability when adventurer.Pending == PendingAction.Ability => "Casting",
                    PendingAction.Consumable => "Using item",
                    PendingAction.Utility => "Using item",
                    PendingAction.Shapeshift => "Shapeshifting",
                    _ => string.Empty
                };
            }
        }

        private void UpdatePrompt(AdventurerComponent adventurer)
        {
            InteractableComponent target = adventurer.LookTarget;
            bool isInteracting = adventurer.IsCancelable;

            if (target == null && !isInteracting)
            {
                _promptText.text = string.Empty;
                _promptRing.enabled = false;

                return;
            }

            _promptText.text = target != null ? (target.CanUse(adventurer) ? $"[F] {target.Prompt}" : target.Prompt) : "[F] Cancel";
            _promptRing.SetFill(adventurer.InteractProgress);
            _promptRing.enabled = adventurer.InteractProgress > 0f;
        }

        private void UpdateAbilities(AdventurerComponent adventurer)
        {
            int skillCount = adventurer.SkillCount;

            for (int i = 0; i < _skills.Length; i++)
            {
                // The spell wheel slot shows the readied spell instead of the wheel itself.
                int ability = adventurer.GetSkillAbility(i);
                bool isWheel = ability >= 0 && adventurer.Abilities[ability].Kind == AbilityKind.SpellMemory && adventurer.ReadiedSpellConfig != null;
                UpdateAbility(_skills[i], adventurer, isWheel ? skillCount + adventurer.ReadiedSpell : ability, ability >= 0);
            }

            for (int i = 0; i < _spells.Length; i++)
                _spells[i].Root.SetActive(false);
        }

        private static void UpdateAbility(AbilitySlot slot, AdventurerComponent adventurer, int index, bool isUsed)
        {
            slot.Root.SetActive(isUsed);

            if (!isUsed)
                return;

            AbilityConfig ability = adventurer.Abilities[index];
            float cooldown = adventurer.GetCooldownLeft(index);
            slot.Icon.enabled = ability.Icon != null;
            slot.Icon.sprite = ability.Icon;
            slot.Glyph.text = ability.Icon != null ? string.Empty : ability.Glyph;
            slot.Glyph.color = ability.Color;
            slot.Cooldown.fillAmount = ability.Has(AbilityFlags.Campfire) ? 1f - adventurer.GetChargeFill(index)
                : ability.Cooldown > 0f ? cooldown / adventurer.GetCooldownDuration(index) : 0f;
            slot.Charges.text = ability.UsesCharges ?adventurer.GetCharges(index).ToString() : cooldown > 0f ? Mathf.CeilToInt(cooldown).ToString() : string.Empty;
        }

        private void UpdateBelt(AdventurerComponent adventurer)
        {
            InventoryComponent inventory = adventurer.Inventory;

            for (int i = 0; i < _belt.Length; i++)
            {
                ItemStack stack = inventory.GetEquipped((EquipSlot)((int)EquipSlot.Utility1 + i));
                ItemConfig config = inventory.GetConfig(stack);
                Sprite icon = config != null ? config.Icon : null;
                _belt[i].Icon.enabled = icon != null;
                _belt[i].Icon.sprite = icon;
                _belt[i].Glyph.text = config != null && icon == null ? config.IconGlyph : string.Empty;
                _belt[i].Glyph.color = config != null ? config.IconColor : Color.white;
                _belt[i].Count.text = config != null && stack.Count > 1 ? stack.Count.ToString() : string.Empty;
                _belt[i].Frame.color = adventurer.BeltSlot == (int)EquipSlot.Utility1 + i ? _beltSelectedColor : _beltIdleColor;
                bool isTorch = config is ConsumableItemConfig { IsLight: true };
                _belt[i].Fuel.transform.parent.gameObject.SetActive(isTorch);

                if (isTorch)
                    _belt[i].Fuel.fillAmount = 1f - stack.Burnt / ((ConsumableItemConfig)config).Duration;
            }
        }

        /// A held item's icon, dimmed on the set not in hand; false when the slot is empty.
        private static bool ShowIcon(Image image, ItemConfig config, bool isActive)
        {
            Sprite icon = config != null ? config.Icon : null;
            image.sprite = icon;
            image.enabled = icon != null;
            image.color = new Color(1f, 1f, 1f, isActive ? 1f : 0.6f);

            return config != null;
        }

        /// Square icons of the active effects in a centred row, debuffs framed red, seconds left in the corner; the class
        /// resource and the resting line go to the text above.
        private void UpdateEffects(AdventurerComponent adventurer)
        {
            int cell = 0;

            for (int i = 0; i < StatusEffectComponent.Capacity && cell < _effectCells.Length; i++)
            {
                StatusEffect effect = adventurer.Effects.Effects[i];

                if (!effect.IsActive)
                    continue;

                EffectCell view = _effectCells[cell++];
                Sprite icon = (int)effect.Kind < _effectIcons.Length ? _effectIcons[(int)effect.Kind] : null;
                view.Root.SetActive(true);
                view.Frame.color = StatusEffectComponent.IsHarmful(effect.Kind) ? _debuffColor : _beltIdleColor;
                view.Icon.sprite = icon;
                view.Icon.enabled = icon != null;
                view.Glyph.text = icon != null ? string.Empty : System.Text.RegularExpressions.Regex.Replace(effect.Kind.ToString(), "[^A-Z]", string.Empty);
                view.Time.text = Mathf.CeilToInt(effect.Remaining).ToString();
            }

            for (; cell < _effectCells.Length; cell++)
                _effectCells[cell].Root.SetActive(false);

            _builder.Clear();
            SubclassDefinition subclass = adventurer.SubclassConfig;

            if (subclass != null && subclass.ResourceMax > 0)
                _builder.AppendLine($"<color=#{ColorUtility.ToHtmlStringRGB(subclass.Color)}>{subclass.ResourceName} {adventurer.Resource}/{subclass.ResourceMax}</color>");

            if (adventurer.IsResting)
                _builder.AppendLine(adventurer.IsByFire ? "Resting by the fire  ·  G to get up" : "Resting (no fire: slow)  ·  G to get up");

            _effectsText.text = _builder.ToString();
        }
    }
}
