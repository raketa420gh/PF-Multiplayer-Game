using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Scripts.Dungeon
{
    /// Shown after death or extraction until the player returns to the hub: the title between two ornamental rules,
    /// Show details (a window whose contents are not decided yet) and Return to the hub. A fallen member of a party that is
    /// still inside may stay on it and wait for an altar of resurrection: the screen says so and lets the ally be watched.
    public sealed class ResultView : DisplayableView
    {
        [SerializeField]
        private TMP_Text _titleText;

        [SerializeField]
        private Graphic[] _ornaments;

        [SerializeField]
        private Button _detailsButton;

        [SerializeField]
        private RunDetailsView _details;

        [SerializeField]
        private Button _returnButton;

        [SerializeField]
        private Color _escapedColor = new(0.4f, 0.8f, 1f);

        [SerializeField]
        private Color _diedColor = new(0.9f, 0.2f, 0.15f);

        [SerializeField, Tooltip("Shown while a living ally may still carry the soul heart to an altar")]
        private TMP_Text _hintText;

        [SerializeField]
        private Graphic _back;

        [SerializeField, Tooltip("Opacity of the backdrop, and while waiting for a resurrection: the ally is watched through it")]
        private float _dim = 0.85f;

        [SerializeField]
        private float _waitingDim = 0.45f;

        private PlayerSessionComponent _session;

        private void Awake()
        {
            _returnButton.onClick.AddListener(Return);
            _detailsButton.onClick.AddListener(OnDetailsClicked);
            _details.Hide();
        }

        private void Update()
        {
            bool isWaiting = _session != null && _session.Object != null && _session.Object.IsValid && _session.State == SessionState.Dead
                && _session.FindLivingAlly() != null;

            if (_hintText.gameObject.activeSelf == isWaiting)
                return;

            _hintText.gameObject.SetActive(isWaiting);
            Color back = _back.color;
            back.a = isWaiting ? _waitingDim : _dim;
            _back.color = back;
        }

        public void Bind(PlayerSessionComponent session)
        {
            _session = session;

            if (session == null)
                return;

            bool isExtracted = session.State == SessionState.Extracted;
            Color color = isExtracted ? _escapedColor : _diedColor;
            _titleText.text = isExtracted ? "ESCAPED" : "YOU DIED";
            _titleText.color = color;

            foreach (Graphic ornament in _ornaments)
                ornament.color = color;
        }

        private void OnDetailsClicked()
        {
            DungeonAudioComponent.PlayUi(DungeonSound.Click, 0.5f);
            _details.Show();
        }

        private void Return()
        {
            DungeonAudioComponent.PlayUi(DungeonSound.Click, 0.5f);

            if (_session == null)
                return;

            NetworkLaunch.Arrival = _session.State == SessionState.Dead ? HubArrival.Infirmary : HubArrival.Anchor;
            _session.SaveLocal();
            SceneTravel.Load(_session.Runner, SceneTravel.HubScene, SceneTravel.HubTitle);
        }
    }
}
