using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Displays the selected panel in a set of labeled tabs.</summary>
    [UxmlElement]
    public partial class ElTabs : VisualElement
    {
        /// <summary>Raised when a user selects a different tab.</summary>
        public event Action<ElTabPane> TabChanged;

        /// <summary>Raised when the user requests closure of a tab.</summary>
        public event Action<ElTabPane> CloseRequested;

        private readonly VisualElement _headers;
        private readonly VisualElement _panes;
        private readonly List<ElButton> _tabButtons = new List<ElButton>();
        private ElTabPane[] _tabs = Array.Empty<ElTabPane>();
        private string _activeKey;

        /// <inheritdoc />
        public override VisualElement contentContainer => _panes;

        /// <summary>Gets or sets the tab requested by its key.</summary>
        [UxmlAttribute]
        public string ActiveKey
        {
            get => _activeKey;
            set
            {
                _activeKey = value;
                ApplyVisibility();
            }
        }

        /// <summary>Gets or sets whether the tab list occupies the left edge.</summary>
        [UxmlAttribute]
        public bool Vertical
        {
            get => ClassListContains("el-tabs--vertical");
            set => EnableInClassList("el-tabs--vertical", value);
        }

        /// <summary>Creates tabs with focusable headers and a panel content slot.</summary>
        public ElTabs()
        {
            AddToClassList("el-tabs");
            _headers = new VisualElement();
            _headers.AddToClassList("el-tabs__headers");
            _panes = new VisualElement();
            _panes.AddToClassList("el-tabs__panes");
            _headers.RegisterCallback<KeyDownEvent>(OnTabKey);
            hierarchy.Add(_headers);
            hierarchy.Add(_panes);
            RegisterCallback<AttachToPanelEvent>(_ => RefreshTabs());
            RegisterCallback<GeometryChangedEvent>(_ => EnsureTabList());
        }

        /// <summary>Rebuilds headers to reflect the current panes and tab configuration.</summary>
        public void RefreshTabs()
        {
            _tabs = _panes.Children().OfType<ElTabPane>().ToArray();
            _headers.Clear();
            _tabButtons.Clear();

            foreach (ElTabPane pane in _tabs)
            {
                var item = new VisualElement();
                item.AddToClassList("el-tabs__item");
                var select = new ElButton { text = pane.Caption, Appearance = ElementButtonAppearance.Text, Disabled = pane.Disabled };
                select.AddToClassList("el-tabs__select");
                select.clicked += () => Select(pane);
                _tabButtons.Add(select);
                item.Add(select);

                if (pane.Closable)
                {
                    var close = new Button(() => CloseRequested?.Invoke(pane)) { text = "×", tooltip = $"Close {pane.Caption}" };
                    close.AddToClassList("el-tabs__close");
                    close.SetEnabled(!pane.Disabled);
                    item.Add(close);
                }

                _headers.Add(item);
            }

            ApplyVisibility();
        }

        /// <summary>Activates a tab by key if the pane exists and is enabled.</summary>
        public bool Select(string key)
        {
            EnsureTabList();
            ElTabPane pane = _tabs.FirstOrDefault(candidate => ResolveKey(candidate) == key && !candidate.Disabled);

            if (pane == null)
            {
                return false;
            }

            Select(pane);
            return true;
        }

        /// <summary>Updates the pane set after content is added or removed.</summary>
        private void EnsureTabList()
        {
            if (!_tabs.SequenceEqual(_panes.Children().OfType<ElTabPane>()))
            {
                RefreshTabs();
            }
        }

        /// <summary>Updates the panel shown for the active tab and selects its header styling.</summary>
        private void ApplyVisibility()
        {
            ElTabPane active = _tabs.FirstOrDefault(pane => ResolveKey(pane) == _activeKey && !pane.Disabled)
                ?? _tabs.FirstOrDefault(pane => !pane.Disabled);
            _activeKey = active == null ? _activeKey : ResolveKey(active);

            for (int index = 0; index < _tabs.Length; index++)
            {
                ElTabPane pane = _tabs[index];
                bool selected = ReferenceEquals(active, pane);
                pane.style.display = selected ? DisplayStyle.Flex : DisplayStyle.None;
                _tabButtons[index].EnableInClassList("el-tabs__select--active", selected);
            }
        }

        /// <summary>Activates the specified tab and publishes its selection.</summary>
        private void Select(ElTabPane pane)
        {
            string key = ResolveKey(pane);

            if (_activeKey != key)
            {
                ActiveKey = key;
                TabChanged?.Invoke(pane);
            }
        }

        /// <summary>Uses the pane's name or caption if it has no explicit key.</summary>
        private static string ResolveKey(ElTabPane pane)
        {
            return pane.Key ?? (string.IsNullOrEmpty(pane.name) ? pane.Caption : pane.name);
        }

        /// <summary>Supports arrow-key movement between tab headers.</summary>
        private void OnTabKey(KeyDownEvent eventData)
        {
            int direction = eventData.keyCode switch
            {
                KeyCode.LeftArrow when !Vertical => -1,
                KeyCode.RightArrow when !Vertical => 1,
                KeyCode.UpArrow when Vertical => -1,
                KeyCode.DownArrow when Vertical => 1,
                _ => 0
            };

            if (direction == 0 || _tabs.Length == 0)
            {
                return;
            }

            int current = Array.FindIndex(_tabs, pane => ResolveKey(pane) == _activeKey);

            for (int offset = 1; offset <= _tabs.Length; offset++)
            {
                int next = (current + direction * offset + _tabs.Length * 2) % _tabs.Length;

                if (!_tabs[next].Disabled)
                {
                    Select(_tabs[next]);
                    _tabButtons[next].Focus();
                    eventData.StopPropagation();
                    return;
                }
            }
        }
    }

    /// <summary>Defines the label, availability, and content of one tab.</summary>
    [UxmlElement]
    public partial class ElTabPane : VisualElement
    {
        private string _caption = "Tab";
        private string _key;
        private bool _disabled;
        private bool _closable;

        /// <summary>Gets or sets the visible tab label.</summary>
        [UxmlAttribute]
        public string Caption
        {
            get => _caption;
            set
            {
                _caption = value;
                RefreshOwner();
            }
        }

        /// <summary>Gets or sets the key used to select the tab.</summary>
        [UxmlAttribute]
        public string Key
        {
            get => _key;
            set
            {
                _key = value;
                RefreshOwner();
            }
        }

        /// <summary>Gets or sets whether the tab is unavailable.</summary>
        [UxmlAttribute]
        public bool Disabled
        {
            get => _disabled;
            set
            {
                _disabled = value;
                RefreshOwner();
            }
        }

        /// <summary>Gets or sets whether to display a close action.</summary>
        [UxmlAttribute]
        public bool Closable
        {
            get => _closable;
            set
            {
                _closable = value;
                RefreshOwner();
            }
        }

        /// <summary>Creates a tab pane.</summary>
        public ElTabPane()
        {
            AddToClassList("el-tab-pane");
        }

        /// <summary>Updates header presentation after a pane property changes.</summary>
        private void RefreshOwner()
        {
            GetFirstAncestorOfType<ElTabs>()?.RefreshTabs();
        }
    }

    /// <summary>Arranges steps and marks them as complete, current, or upcoming.</summary>
    [UxmlElement]
    public partial class ElSteps : VisualElement
    {
        private int _activeIndex;

        /// <summary>Gets or sets the zero-based active step. Use the step count to complete every step.</summary>
        [UxmlAttribute]
        public int ActiveIndex
        {
            get => _activeIndex;
            set
            {
                _activeIndex = Math.Max(0, value);
                RefreshSteps();
            }
        }

        /// <summary>Gets or sets whether to show steps vertically.</summary>
        [UxmlAttribute]
        public bool Vertical
        {
            get => ClassListContains("el-steps--vertical");
            set => EnableInClassList("el-steps--vertical", value);
        }

        /// <summary>Creates a horizontal step indicator.</summary>
        public ElSteps()
        {
            AddToClassList("el-steps");
            RegisterCallback<AttachToPanelEvent>(_ => RefreshSteps());
            RegisterCallback<GeometryChangedEvent>(_ => RefreshSteps());
        }

        /// <summary>Updates the state and one-based display number of each step.</summary>
        public void RefreshSteps()
        {
            int index = 0;

            foreach (ElStep step in Children().OfType<ElStep>())
            {
                step.SetState(index, _activeIndex);
                index++;
            }
        }
    }

    /// <summary>Displays a step label, description, and progress marker.</summary>
    [UxmlElement]
    public partial class ElStep : VisualElement
    {
        private readonly Label _marker;
        private readonly Label _title;
        private readonly Label _description;

        /// <summary>Gets or sets the step title.</summary>
        [UxmlAttribute]
        public string Title
        {
            get => _title.text;
            set => _title.text = value;
        }

        /// <summary>Gets or sets the accompanying description.</summary>
        [UxmlAttribute]
        public string Description
        {
            get => _description.text;
            set => _description.text = value;
        }

        /// <summary>Creates a step with a marker and labels.</summary>
        public ElStep()
        {
            AddToClassList("el-step");
            var content = new VisualElement();
            _marker = new Label();
            _marker.AddToClassList("el-step__marker");
            _title = new Label();
            _title.AddToClassList("el-step__title");
            _description = new Label();
            _description.AddToClassList("el-step__description");
            content.Add(_title);
            content.Add(_description);
            hierarchy.Add(_marker);
            hierarchy.Add(content);
        }

        /// <summary>Displays the step as complete, current, or upcoming.</summary>
        internal void SetState(int index, int activeIndex)
        {
            _marker.text = index < activeIndex ? "✓" : (index + 1).ToString();
            EnableInClassList("el-step--completed", index < activeIndex);
            EnableInClassList("el-step--active", index == activeIndex);
        }
    }

    /// <summary>Provides a single choice among visible segments.</summary>
    [UxmlElement]
    public partial class ElSegmented : RadioButtonGroup
    {
        /// <summary>Gets or sets the comma-separated option labels.</summary>
        [UxmlAttribute]
        public string Items
        {
            get => string.Join(",", choices);
            set => choices = (value ?? string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        }

        /// <summary>Creates a segmented group using native radio selection.</summary>
        public ElSegmented()
        {
            AddToClassList("el-segmented");
        }
    }
}
