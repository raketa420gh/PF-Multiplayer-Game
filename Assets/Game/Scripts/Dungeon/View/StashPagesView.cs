using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Scripts.Dungeon
{
    /// Page tabs (book bookmarks on the stash's left edge) and the sell counter of the hub stash: a click on a tab opens that page, an item dropped on a tab moves
    /// to that page, an item dropped on the counter is sold for coins that land in the stash. The station decides what is shown:
    /// the character's own pages, the page shared by the account, the appraiser's counter or no stash at all.
    public sealed class StashPagesView : MonoBehaviour
    {
        [SerializeField]
        private InventoryView _inventory;

        [SerializeField]
        private Button[] _tabs;

        [SerializeField, Tooltip("Moves the whole bag (not what is worn) into the stash pages, first page first")]
        private Button _unloadButton;

        [SerializeField, Tooltip("Repacks the open page")]
        private Button _sortButton;

        [SerializeField]
        private ItemDropZone _sellZone;

        [SerializeField]
        private TMP_Text _sellText;

        [SerializeField]
        private TMP_Text _coinsText;

        [SerializeField]
        private TMP_Text _usedText;

        [SerializeField]
        private TMP_Text _hintText;

        [SerializeField]
        private Color _activeTab = new(0.6f, 0.45f, 0.15f);

        [SerializeField]
        private Color _idleTab = new(0.16f, 0.14f, 0.12f);

        [SerializeField]
        private Color _activeLabel = new(0.85f, 0.72f, 0.45f);

        [SerializeField]
        private Color _idleLabel = new(0.62f, 0.58f, 0.5f);

        [SerializeField, Tooltip("Width of the open tab; the others are narrower by 6 px")]
        private float _activeTabWidth = 46f;

        private const string SellHint = "Drop an item here to sell it";

        private static readonly string[] s_numerals = { "I", "II", "III", "IV", "V" };
        private PlayerSessionComponent _session;
        private int _page;

        private void Awake()
        {
            for (int i = 0; i < _tabs.Length; i++)
            {
                int page = i;
                _tabs[i].GetComponentInChildren<TMP_Text>().text = Numeral(page);
                _tabs[i].onClick.AddListener(() => OnTabClicked(page));
                _tabs[i].GetComponent<ItemDropZone>().OnDropped += item => MoveToPage(item, page);
            }

            _unloadButton.onClick.AddListener(OnUnloadClicked);
            _sortButton.onClick.AddListener(OnSortClicked);
            _sellZone.OnPreview += OnSellPreview;
            _sellZone.OnDropped += Sell;
            _sellText.text = SellHint;
        }

        private void Update()
        {
            if (_session == null || _session.Object == null || !_session.Object.IsValid)
                return;

            _coinsText.text = $"{_session.Coins} gold";
            InventoryComponent stash = _session.Stashes[_page];
            _usedText.text = $"{stash.CountUsedCells()} / {stash.Width * stash.Height} cells used";
        }

        public void Bind(PlayerSessionComponent session)
        {
            _session = session;
        }

        public void Open(HubStation station)
        {
            bool isShared = station == HubStation.SharedStash;
            _sellZone.gameObject.SetActive(station == HubStation.Appraiser);
            _hintText.gameObject.SetActive(station != HubStation.Appraiser);

            for (int i = 0; i < _tabs.Length; i++)
                _tabs[i].gameObject.SetActive(!isShared && i < PlayerSessionComponent.SharedStashPage);

            if (station == HubStation.Character)
                _inventory.SetOther(null, string.Empty);
            else
                Select(isShared ? PlayerSessionComponent.SharedStashPage : 0);
        }

        private void Select(int page)
        {
            _page = page;
            _inventory.SetOther(_session.Stashes[page], page == PlayerSessionComponent.SharedStashPage ? "Shared chest" : $"Stash · page {Numeral(page)}");

            for (int i = 0; i < _tabs.Length; i++)
            {
                bool isOpen = i == page;
                _tabs[i].image.color = isOpen ? _activeTab : _idleTab;
                ((RectTransform)_tabs[i].transform).sizeDelta = new Vector2(isOpen ? _activeTabWidth : _activeTabWidth - 6f, ((RectTransform)_tabs[i].transform).sizeDelta.y);
                _tabs[i].transform.Find("Accent").gameObject.SetActive(isOpen);
                _tabs[i].GetComponentInChildren<TMP_Text>().color = isOpen ? _activeLabel : _idleLabel;
            }
        }

        private static string Numeral(int page)
        {
            return page < s_numerals.Length ? s_numerals[page] : (page + 1).ToString();
        }

        private void MoveToPage(ItemView item, int page)
        {
            InventoryComponent target = _session.Stashes[page];

            if (item.Inventory == target)
                return;

            for (int y = 0; y < target.Rows; y++)
            {
                for (int x = 0; x < target.Width; x++)
                {
                    if (!target.CanPlace(item.Config, x, y))
                        continue;

                    if (item.IsEquipped)
                        _session.Actions.RpcUnequip(item.Slot, target.Id, x, y);
                    else
                        _session.Actions.RpcMove(item.Inventory.Id, item.BagIndex, target.Id, x, y);

                    return;
                }
            }
        }

        private void Sell(ItemView item)
        {
            _sellText.text = SellHint;

            if (!_session.CanSell(item.Stack))
                return;

            DungeonAudioComponent.PlayUi(DungeonSound.Click, 0.5f);

            if (item.IsEquipped)
                _session.RpcSellEquipped(item.Slot);
            else
                _session.RpcSell(item.Inventory.Id, item.BagIndex);
        }

        private void OnTabClicked(int page)
        {
            DungeonAudioComponent.PlayUi(DungeonSound.Click, 0.4f);
            Select(page);
        }

        /// The own pages in order, then the shared chest: what does not fit on one page goes on to the next.
        private void OnUnloadClicked()
        {
            DungeonAudioComponent.PlayUi(DungeonSound.Click, 0.4f);

            foreach (InventoryComponent stash in _session.Stashes)
                _session.Actions.RpcStoreAll(stash.Id);
        }

        private void OnSortClicked()
        {
            DungeonAudioComponent.PlayUi(DungeonSound.Click, 0.4f);
            _session.Actions.RpcSort(_session.Stashes[_page].Id);
        }

        private void OnSellPreview(ItemView item)
        {
            _sellText.text = item == null ? SellHint
                : _session.CanSell(item.Stack) ? $"Sell for <color=#fd6>{DungeonFormulas.SellPrice(item.Config, item.Stack)}g</color>"
                : "<color=#f66>Cannot be sold</color>";
        }
    }
}
