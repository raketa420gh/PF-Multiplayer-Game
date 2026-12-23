using Fusion;
using UnityEngine;

namespace Game.Scripts.Battle
{
    public sealed class BattleInputPolling : MonoBehaviour
    {
        public Vector2 LookRotation => _look;
        public bool IsUiOpen => _isUiOpen;
        public bool IsLookFrozen => _isLookFrozen;

        [SerializeField]
        private NetworkEvents _networkEvents;

        private const float MaxPitch = 90f;

        private Vector2 _look;
        private NetworkButtons _buttons;
        private bool _resetButtons;
        private bool _isUiOpen;
        private bool _isLookFrozen;
        private bool _isTyping;
        private bool _isAttackHeld;
        private int _attackPulse;
        private float _yawCenter;
        private float _yawLimit = -1f;

        private bool IsMoving => (Cursor.lockState == CursorLockMode.Locked || _isUiOpen) && !_isTyping;

        private void OnEnable()
        {
            _networkEvents.OnInput.AddListener(OnInput);
        }

        private void OnDisable()
        {
            _networkEvents.OnInput.RemoveListener(OnInput);
        }

        private void Update()
        {
            UpdateCursor();

            if (_resetButtons)
            {
                _buttons = default;
                _resetButtons = false;
            }

            if (!IsMoving)
                return;

            // An open menu frees the cursor but keeps walking, jumping and swapping what is in the hands.
            Accumulate(PlayerInputButtons.Jump, Input.GetKey(KeyCode.Space));
            Accumulate(PlayerInputButtons.Weapon1, Input.GetKey(KeyCode.Alpha1));
            Accumulate(PlayerInputButtons.Weapon2, Input.GetKey(KeyCode.Alpha2));
            Accumulate(PlayerInputButtons.Weapon3, Input.GetKey(KeyCode.Alpha3));
            Accumulate(PlayerInputButtons.Weapon4, Input.GetKey(KeyCode.Alpha4));
            Accumulate(PlayerInputButtons.Holster, Input.GetKey(KeyCode.X));

            if (Cursor.lockState != CursorLockMode.Locked)
                return;

            if (!_isLookFrozen)
            {
                _look.y = Mathf.Repeat(_look.y + Input.GetAxisRaw("Mouse X") * MouseSettings.Sensitivity, 360f);

                if (_yawLimit >= 0f)
                    _look.y = Mathf.Repeat(_yawCenter + Mathf.Clamp(Mathf.DeltaAngle(_yawCenter, _look.y), -_yawLimit, _yawLimit), 360f);

                _look.x = Mathf.Clamp(_look.x - Input.GetAxisRaw("Mouse Y") * MouseSettings.Sensitivity, -MaxPitch, MaxPitch);
            }

            Accumulate(PlayerInputButtons.Primary, Input.GetMouseButton(0));
            Accumulate(PlayerInputButtons.Secondary, Input.GetMouseButton(1));
            Accumulate(PlayerInputButtons.Sprint, Input.GetKey(KeyCode.LeftShift));
            Accumulate(PlayerInputButtons.Crouch, Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C));
            Accumulate(PlayerInputButtons.BotMode, Input.GetKey(KeyCode.B));
            Accumulate(PlayerInputButtons.Interact, Input.GetKey(KeyCode.F));
            Accumulate(PlayerInputButtons.Skill1, Input.GetKey(KeyCode.Q));
            Accumulate(PlayerInputButtons.Skill2, Input.GetKey(KeyCode.E));
            Accumulate(PlayerInputButtons.Spell1, Input.GetKey(KeyCode.Z));
            Accumulate(PlayerInputButtons.Spell3, Input.GetKey(KeyCode.V));
            Accumulate(PlayerInputButtons.Reload, Input.GetKey(KeyCode.R));
            Accumulate(PlayerInputButtons.Spell5, Input.GetKey(KeyCode.T));
            Accumulate(PlayerInputButtons.Rest, Input.GetKey(KeyCode.G));
        }

        public void SetLook(Vector2 look)
        {
            _look = look;
        }

        /// Keeps the camera within `limit` degrees left and right of `center` (sitting by a fire); a negative limit frees it.
        public void SetYawLimit(float center, float limit)
        {
            _yawCenter = center;
            _yawLimit = limit;
        }

        /// A radial menu keeps the cursor locked but stops the camera from turning.
        public void SetLookFrozen(bool isFrozen)
        {
            _isLookFrozen = isFrozen;
        }

        /// Letters go into a text field, not into the walk.
        public void SetTyping(bool isTyping)
        {
            _isTyping = isTyping;
        }

        /// The body swings by itself, series after series, while the hands are busy with a menu (the workbench).
        public void SetAttackHeld(bool isHeld)
        {
            _isAttackHeld = isHeld;
        }

        /// While a menu is open the cursor is free and no gameplay input is produced.
        public void SetUiOpen(bool isOpen)
        {
            _isUiOpen = isOpen;

            if (isOpen)
                Cursor.lockState = CursorLockMode.None;
            else
                Cursor.lockState = CursorLockMode.Locked;

            Cursor.visible = isOpen;
        }

        private void UpdateCursor()
        {
            if (_isUiOpen)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;

                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
                Cursor.lockState = CursorLockMode.None;
            else if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
                Cursor.lockState = CursorLockMode.Locked;

            Cursor.visible = Cursor.lockState != CursorLockMode.Locked;
        }

        private void Accumulate(PlayerInputButtons button, bool isDown)
        {
            _buttons.Set(button, _buttons.IsSet(button) || isDown);
        }

        private void OnInput(NetworkRunner runner, NetworkInput input)
        {
            Vector2 move = IsMoving
                ? new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"))
                : Vector2.zero;

            if (_isAttackHeld && _isUiOpen && BattleContext.Instance.LocalFighter is { } fighter && fighter != null)
            {
                CombatComponent combat = fighter.Combat;
                // A series starts on a press and goes on while the button is held.
                _attackPulse = combat.State is CombatState.Attack or CombatState.Draw ? 0 : _attackPulse + 1;
                bool isDrawn = combat.State == CombatState.Draw && combat.DrawPower >= 1f;
                _buttons.Set(combat.Weapon.AttackButton, !isDrawn && _attackPulse % 4 < 2);
            }

            input.Set(new PlayerInputData
            {
                MoveDirection = Vector2.ClampMagnitude(move, 1f),
                LookRotation = _look,
                Buttons = _buttons
            });

            _resetButtons = true;
        }
    }
}
