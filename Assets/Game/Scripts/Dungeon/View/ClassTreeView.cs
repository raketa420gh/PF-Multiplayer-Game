using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Scripts.Dungeon
{
    /// "Class Tree" tab of the skills page, laid out from ClassConfig.Tree at run time: a row per tier with its level on the left, branch
    /// columns named at the top, elbow lines from parents. LMB learns the next rank of a lit node, RMB takes the last rank back.
    public sealed class ClassTreeView : MonoBehaviour
    {
        [SerializeField]
        private RectTransform _content;

        [SerializeField, Tooltip("Weapon, perk, skill, spell")]
        private AbilityIconView[] _nodePrefabs;

        [SerializeField]
        private Image _linePrefab;

        [SerializeField]
        private TMP_Text _labelPrefab;

        [SerializeField]
        private TMP_Text _header;

        [SerializeField]
        private Button _reset;

        [SerializeField]
        private RectTransform _tooltip;

        [SerializeField]
        private TMP_Text _tooltipText;

        private const int Columns = 13;
        private const float NodeScale = 0.5f;
        private const float LineWidth = 3f;

        private static readonly Color s_learned = new(1f, 0.82f, 0.45f);
        private static readonly Color s_open = new(0.55f, 0.95f, 0.6f);
        private static readonly Color s_reachable = new(0.5f, 0.42f, 0.3f);
        private static readonly Color s_closed = new(0.22f, 0.2f, 0.18f);
        private static readonly Color s_lineLearned = new(0.95f, 0.75f, 0.4f);
        private static readonly Color s_lineIdle = new(0.36f, 0.33f, 0.28f);
        private static readonly Color s_lineClosed = new(0.16f, 0.15f, 0.13f);
        private static readonly string[] s_kinds = { "Weapon mastery", "Perk", "Skill", "Spell" };

        private readonly List<AbilityIconView> _nodes = new();
        private readonly List<Image[]> _lines = new();
        private readonly List<GameObject> _built = new();
        private readonly List<Image> _bands = new();
        private PlayerSessionComponent _session;
        private int _shownClass = -1;
        private (int, int) _shownState = (-1, -1);

        private void Awake()
        {
            _reset.onClick.AddListener(OnResetClicked);
            _tooltip.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            _tooltip.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (_session == null || _session.Object == null || !_session.Object.IsValid)
                return;

            ClassConfig config = _session.Class;

            if (_shownClass != config.Id)
            {
                _shownClass = config.Id;
                Build(config);
                _shownState = (-1, -1);
            }

            (int, int) state = (_session.TreeVersion, _session.Level);

            if (_shownState == state)
                return;

            _shownState = state;
            Refresh(config);
        }

        public void Bind(PlayerSessionComponent session)
        {
            _session = session;
            _shownClass = -1;
        }

        private float CellWidth => _content.rect.width / Columns;

        private float RowHeight(ClassConfig config) => _content.rect.height / Mathf.Max(1, config.TierLevels.Length);

        private Vector2 Place(ClassConfig config, int x, int tier)
        {
            Rect area = _content.rect;

            return new Vector2(area.xMin + (x + 0.5f) * CellWidth, area.yMin + (tier + 0.5f) * RowHeight(config));
        }

        private void Build(ClassConfig config)
        {
            foreach (GameObject built in _built)
                Destroy(built);

            _built.Clear();
            _nodes.Clear();
            _lines.Clear();
            _bands.Clear();
            float row = RowHeight(config);

            // Tier bands first, so lines and nodes lie on top of them.
            for (int tier = 0; tier < config.TierLevels.Length; tier++)
            {
                Image band = Line(new Vector2(_content.rect.center.x, Place(config, 0, tier).y), new Vector2(_content.rect.width, row - 4f), Color.clear);
                _bands.Add(band);
                TMP_Text level = Label($"Lv {config.TierLevels[tier]}", new Vector2(_content.rect.xMin - 34f, Place(config, 0, tier).y), 15f);
                level.alignment = TextAlignmentOptions.Right;
            }

            for (int b = 0; b < config.Branches.Length; b++)
            {
                TreeBranch branch = config.Branches[b];
                int column = BranchColumn(config, b);

                if (column < 0)
                    continue;

                TMP_Text name = Label(branch.Name, new Vector2(Place(config, column, 0).x, _content.rect.yMax + 16f), 17f);
                name.color = branch.Color;
            }

            for (int i = 0; i < config.Tree.Length; i++)
                _lines.Add(config.Tree[i].Parent >= 0 ? Elbow(config, config.Tree[config.Tree[i].Parent], config.Tree[i]) : null);

            for (int i = 0; i < config.Tree.Length; i++)
            {
                ClassTreeNode node = config.Tree[i];
                AbilityIconView view = Instantiate(_nodePrefabs[Mathf.Clamp(ShapeOf(node), 0, _nodePrefabs.Length - 1)], _content);
                view.gameObject.SetActive(true);
                RectTransform rect = (RectTransform)view.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Place(config, node.X, node.Tier);
                rect.localScale = Vector3.one * NodeScale;
                view.Set(i, IconOf(config, node), GlyphOf(NameOf(config, node)), config.Color, null);
                view.OnClicked += OnNodeClicked;
                view.OnHovered += OnNodeHovered;
                _nodes.Add(view);
                _built.Add(view.gameObject);
            }
        }

        private void Refresh(ClassConfig config)
        {
            byte[] ranks = _session.TreeRanks;
            int level = _session.Level;
            bool isGateOpen = config.IsGateOpen(ranks);

            for (int tier = 0; tier < _bands.Count; tier++)
                _bands[tier].color = config.IsTierOpen(tier, level) ? new Color(1f, 1f, 1f, tier % 2 == 0 ? 0.03f : 0.06f) : new Color(0f, 0f, 0f, 0.45f);

            for (int i = 0; i < _nodes.Count; i++)
            {
                ClassTreeNode node = config.Tree[i];
                int rank = config.NodeRank(ranks, i);
                bool isClosed = node.Kind == TreeNodeKind.Pending || !config.IsTierOpen(node.Tier, level) || config.IsGated(ranks, i);
                Color frame = rank > 0 ? s_learned : config.CanLearn(ranks, i, level) ? s_open : isClosed ? s_closed : s_reachable;
                _nodes[i].SetState(rank > 0 && config.CanLearn(ranks, i, level) ? s_open : frame, rank > 0 ? 1f : isClosed ? 0.25f : 0.55f);
                _nodes[i].SetBadge(node.Kind == TreeNodeKind.Pending ? "soon" : node.Ranks > 1 ? $"{rank}/{node.Ranks}" : string.Empty);

                if (_lines[i] == null)
                    continue;

                bool isParentLearned = config.IsParentLearned(ranks, i);
                Color line = rank > 0 ? s_lineLearned : isParentLearned && !isClosed ? s_lineIdle : s_lineClosed;

                foreach (Image segment in _lines[i])
                    segment.color = line;
            }

            int free = ClassTreeView.FreePoints(config, ranks, level);
            string title = config.TreeTitle(ranks);
            string gate = isGateOpen ? string.Empty : "  ·  learn the three first picks to open the rest";
            _header.text = $"Class Lv {level}  ·  {free} point{(free == 1 ? string.Empty : "s")} free{(title.Length > 0 ? $"  ·  {title}" : string.Empty)}{gate}";
            _reset.interactable = config.SpentPoints(ranks) > 0;
        }

        private static int FreePoints(ClassConfig config, byte[] ranks, int level)
        {
            return Mathf.Max(0, ClassConfig.TreePoints(level) - config.SpentPoints(ranks));
        }

        /// The column of the branch's first node: its name stands above it.
        private static int BranchColumn(ClassConfig config, int branch)
        {
            int column = -1;
            int tier = int.MaxValue;

            foreach (ClassTreeNode node in config.Tree)
            {
                if (node.Branch == branch && node.Tier < tier)
                {
                    tier = node.Tier;
                    column = node.X;
                }
            }

            return column;
        }

        /// Up from the parent to the middle between the rows, across, then up into the child.
        private Image[] Elbow(ClassConfig config, ClassTreeNode parent, ClassTreeNode child)
        {
            Vector2 from = Place(config, parent.X, parent.Tier);
            Vector2 to = Place(config, child.X, child.Tier);
            float turn = to.y - RowHeight(config) * 0.5f;

            return new[]
            {
                Segment(from, new Vector2(from.x, turn)),
                Segment(new Vector2(from.x, turn), new Vector2(to.x, turn)),
                Segment(new Vector2(to.x, turn), to)
            };
        }

        private Image Segment(Vector2 a, Vector2 b)
        {
            Vector2 size = new(Mathf.Abs(b.x - a.x) + LineWidth, Mathf.Abs(b.y - a.y) + LineWidth);

            return Line((a + b) * 0.5f, size, s_lineIdle);
        }

        private Image Line(Vector2 center, Vector2 size, Color color)
        {
            Image line = Instantiate(_linePrefab, _content);
            line.gameObject.SetActive(true);
            line.raycastTarget = false;
            line.rectTransform.anchorMin = line.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            line.rectTransform.anchoredPosition = center;
            line.rectTransform.sizeDelta = size;
            line.color = color;
            _built.Add(line.gameObject);

            return line;
        }

        private TMP_Text Label(string text, Vector2 position, float size)
        {
            TMP_Text label = Instantiate(_labelPrefab, _content);
            label.gameObject.SetActive(true);
            label.raycastTarget = false;
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            label.rectTransform.anchoredPosition = position;
            label.rectTransform.sizeDelta = new Vector2(140f, 24f);
            label.fontSize = size;
            label.text = text;
            _built.Add(label.gameObject);

            return label;
        }

        /// A pending node is drawn in the shape of what it will be: its Entry keeps that kind.
        private static int ShapeOf(ClassTreeNode node)
        {
            return node.Kind == TreeNodeKind.Pending ? node.Entry : (int)node.Kind;
        }

        private static string NameOf(ClassConfig config, ClassTreeNode node)
        {
            return node.Kind switch
            {
                TreeNodeKind.Perk => config.Perks[node.Entry].Name,
                TreeNodeKind.Skill => config.Skills[node.Entry].DisplayName,
                TreeNodeKind.Spell => config.Spells[node.Entry].DisplayName,
                _ => node.Name
            };
        }

        private static string DescriptionOf(ClassConfig config, ClassTreeNode node)
        {
            return node.Kind switch
            {
                TreeNodeKind.Perk => config.Perks[node.Entry].Description,
                TreeNodeKind.Skill => config.Skills[node.Entry].Description,
                TreeNodeKind.Spell => config.Spells[node.Entry].Description,
                _ => node.Description
            };
        }

        private static Sprite IconOf(ClassConfig config, ClassTreeNode node)
        {
            return node.Kind switch
            {
                TreeNodeKind.Perk => config.Perks[node.Entry].Icon,
                TreeNodeKind.Skill => config.Skills[node.Entry].Icon,
                TreeNodeKind.Spell => config.Spells[node.Entry].Icon,
                _ => node.Icon
            };
        }

        private static string GlyphOf(string name)
        {
            string[] words = name.Split(' ');

            return words.Length > 1 ? $"{words[0][0]}{words[1][0]}" : name.Substring(0, Mathf.Min(2, name.Length));
        }

        /// What the node is, what its ranks give, and why it cannot be learned now.
        private string Describe(ClassConfig config, int index)
        {
            ClassTreeNode node = config.Tree[index];
            byte[] ranks = _session.TreeRanks;
            int level = _session.Level;
            int rank = config.NodeRank(ranks, index);
            string branch = node.Branch >= 0 && node.Branch < config.Branches.Length ? $" · {config.Branches[node.Branch].Name}" : string.Empty;
            string kind = s_kinds[Mathf.Clamp(ShapeOf(node), 0, s_kinds.Length - 1)];
            string state = node.IsRoot ? "Known from level 1"
                : node.Kind == TreeNodeKind.Pending ? "In development: not in the game yet"
                : !config.IsTierOpen(node.Tier, level) ? $"Opens at level {config.TierLevels[Mathf.Clamp(node.Tier, 0, config.TierLevels.Length - 1)]}"
                : !config.IsParentLearned(ranks, index) ? $"Learn {NameOf(config, config.Tree[node.Parent])} first"
                : config.IsGated(ranks, index) ? "Opens once the three first picks are learned"
                : rank >= node.Ranks ? "Learned in full  ·  RMB takes a rank back"
                : config.CanLearn(ranks, index, level) ? $"LMB: learn rank {rank + 1} for a point{(rank > 0 ? "  ·  RMB takes a rank back" : string.Empty)}"
                : "No free points";
            string ranksLine = node.Ranks > 1 ? $"Rank {rank} of {node.Ranks}{RankHint(node)}  ·  " : string.Empty;

            return $"<b>{NameOf(config, node)}</b>\n<size=80%><color=#9a927f>{kind}{branch}</color></size>\n{DescriptionOf(config, node)}\n<size=80%><color=#9a927f>{ranksLine}{state}</color></size>";
        }

        private static string RankHint(ClassTreeNode node)
        {
            return node.Kind switch
            {
                TreeNodeKind.Spell => " (rank 2: +1 charge)",
                TreeNodeKind.Skill => " (rank 2: cooldown 25% shorter)",
                _ => string.Empty
            };
        }

        private void OnResetClicked()
        {
            DungeonAudioComponent.PlayUi(DungeonSound.Click, 0.5f);
            _session?.RpcResetTree();
        }

        private void OnNodeClicked(AbilityIconView view, PointerEventData.InputButton button)
        {
            if (_session == null || view.Index < 0)
                return;

            DungeonAudioComponent.PlayUi(DungeonSound.Click, 0.5f);

            if (button == PointerEventData.InputButton.Right)
                _session.RpcForgetNode((byte)view.Index);
            else
                _session.RpcLearnNode((byte)view.Index);
        }

        private void OnNodeHovered(AbilityIconView view, bool isHovered)
        {
            _tooltip.gameObject.SetActive(isHovered && _session != null);

            if (!isHovered || _session == null)
                return;

            // The tooltip opens towards the middle of the tree so it never leaves the screen.
            bool isLeft = view.transform.position.x < _content.position.x;
            _tooltipText.text = Describe(_session.Class, view.Index);
            _tooltip.pivot = new Vector2(isLeft ? 0f : 1f, 0.5f);
            _tooltip.position = view.transform.position;
            _tooltip.anchoredPosition += new Vector2(isLeft ? 40f : -40f, 0f);
            _tooltip.SetAsLastSibling();
        }
    }
}
