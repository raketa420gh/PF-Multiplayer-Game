using UnityEngine;
using UnityEngine.UI;

namespace Game.Scripts.Dungeon
{
    /// Run Details window over the run result: a stub until its contents are decided.
    public sealed class RunDetailsView : DisplayableView
    {
        [SerializeField]
        private Button _closeButton;

        private void Awake()
        {
            _closeButton.onClick.AddListener(OnCloseClicked);
        }

        private void OnCloseClicked()
        {
            DungeonAudioComponent.PlayUi(DungeonSound.Click, 0.5f);
            Hide();
        }
    }
}
