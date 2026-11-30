using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Scripts.Dungeon
{
    /// Shown after death or extraction until the player returns to the hub: the title between two ornamental rules,
    /// Show details (a window whose contents are not decided yet) and Return to the hub.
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

        private PlayerSessionComponent _session;

        private void Awake()
        {
            _returnButton.onClick.AddListener(Return);
            _detailsButton.onClick.AddListener(OnDetailsClicked);
            _details.Hide();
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
