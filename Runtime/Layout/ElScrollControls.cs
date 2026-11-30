using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Provides native horizontal and vertical scrollbars for UI Toolkit content.</summary>
    [UxmlElement]
    public partial class ElScrollbar : ScrollView
    {
        /// <summary>Creates a scroll view with the Element Plus scrollbar styling.</summary>
        public ElScrollbar()
        {
            AddToClassList("el-scrollbar");
        }
    }

    /// <summary>Moves with a vertical scroll view to remain at a configured viewport edge.</summary>
    [UxmlElement]
    public partial class ElAffix : VisualElement
    {
        /// <summary>Raised when the element enters or leaves the affixed state.</summary>
        public event Action<bool> AffixedChanged;

        private ScrollView _scroll;
        private float _offset;
        private float _translated;
        private bool _bottom;

        /// <summary>Gets whether the element is currently affixed.</summary>
        public bool Affixed { get; private set; }

        /// <summary>Gets or sets the inset from the viewport edge in pixels.</summary>
        [UxmlAttribute]
        public float Offset
        {
            get => _offset;
            set
            {
                _offset = Math.Max(value, 0f);
                UpdateOffset();
            }
        }

        /// <summary>Gets or sets whether to affix to the lower edge of the viewport.</summary>
        [UxmlAttribute]
        public bool Bottom
        {
            get => _bottom;
            set
            {
                _bottom = value;
                UpdateOffset();
            }
        }

        /// <summary>Creates an element that affixes to the top of its containing scroll view.</summary>
        public ElAffix()
        {
            AddToClassList("el-affix");
            RegisterCallback<AttachToPanelEvent>(_ => BindScroll());
            RegisterCallback<DetachFromPanelEvent>(_ => UnbindScroll());
            RegisterCallback<GeometryChangedEvent>(_ => UpdateOffset());
        }

        /// <summary>Observes the nearest containing scroll view.</summary>
        private void BindScroll()
        {
            _scroll = GetFirstAncestorOfType<ScrollView>();

            if (_scroll != null)
            {
                _scroll.verticalScroller.valueChanged += OnScroll;
                _scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(OnViewportGeometryChanged);
                UpdateOffset();
            }
        }

        /// <summary>Removes viewport and scrollbar subscriptions when detached.</summary>
        private void UnbindScroll()
        {
            if (_scroll != null)
            {
                _scroll.verticalScroller.valueChanged -= OnScroll;
                _scroll.contentViewport.UnregisterCallback<GeometryChangedEvent>(OnViewportGeometryChanged);
                _scroll = null;
            }

            SetOffset(0f);
        }

        /// <summary>Recomputes the sticky position when the scroll offset changes.</summary>
        private void OnScroll(float scrollValue)
        {
            UpdateOffset();
        }

        /// <summary>Recomputes the sticky position when the viewport changes size.</summary>
        private void OnViewportGeometryChanged(GeometryChangedEvent eventData)
        {
            UpdateOffset();
        }

        /// <summary>Calculates the screen distance between the natural position and the viewport edge.</summary>
        private void UpdateOffset()
        {
            if (_scroll == null)
            {
                return;
            }

            Rect viewport = _scroll.contentViewport.worldBound;
            Rect bounds = worldBound;
            float adjustment = _bottom
                ? Math.Min(0f, viewport.yMax - _offset - bounds.yMax + _translated)
                : Math.Max(0f, viewport.yMin + _offset - bounds.yMin + _translated);

            if (float.IsFinite(adjustment))
            {
                SetOffset(adjustment);
            }
        }

        /// <summary>Applies a translation and reports changes to the affixed state.</summary>
        private void SetOffset(float offset)
        {
            _translated = offset;
            style.translate = new Translate(0f, offset, 0f);
            bool affixed = offset != 0f;

            if (Affixed != affixed)
            {
                Affixed = affixed;
                EnableInClassList("el-affix--active", affixed);
                AffixedChanged?.Invoke(affixed);
            }
        }
    }

    /// <summary>Scrolls a named or containing scroll view back to the top.</summary>
    [UxmlElement]
    public partial class ElBacktop : ElButton
    {
        private ScrollView _scroll;
        private string _targetName;
        private float _visibilityHeight = 200f;

        /// <summary>Gets or sets the target scroll view's UXML name.</summary>
        [UxmlAttribute]
        public string TargetName
        {
            get => _targetName;
            set
            {
                _targetName = value;
                BindScroll();
            }
        }

        /// <summary>Gets or sets the minimum vertical offset that shows the button.</summary>
        [UxmlAttribute]
        public float VisibilityHeight
        {
            get => _visibilityHeight;
            set
            {
                _visibilityHeight = Math.Max(0f, value);
                RefreshVisibility(_scroll?.scrollOffset.y ?? 0f);
            }
        }

        /// <summary>Creates a keyboard-operable scroll-to-top control.</summary>
        public ElBacktop()
        {
            AddToClassList("el-backtop");
            text = "Top";
            clicked += ScrollToTop;
            RegisterCallback<AttachToPanelEvent>(_ => BindScroll());
            RegisterCallback<DetachFromPanelEvent>(_ => UnbindScroll());
        }

        /// <summary>Moves the vertical scroll offset to zero while preserving the horizontal offset.</summary>
        public void ScrollToTop()
        {
            if (_scroll != null)
            {
                _scroll.scrollOffset = new Vector2(_scroll.scrollOffset.x, 0f);
            }
        }

        /// <summary>Subscribes to the configured scroll view.</summary>
        private void BindScroll()
        {
            UnbindScroll();
            _scroll = string.IsNullOrEmpty(_targetName)
                ? GetFirstAncestorOfType<ScrollView>()
                : panel?.visualTree.Q<ScrollView>(_targetName);

            if (_scroll != null)
            {
                _scroll.verticalScroller.valueChanged += RefreshVisibility;
            }

            RefreshVisibility(_scroll?.scrollOffset.y ?? 0f);
        }

        /// <summary>Stops observing the previous scroll view.</summary>
        private void UnbindScroll()
        {
            if (_scroll != null)
            {
                _scroll.verticalScroller.valueChanged -= RefreshVisibility;
                _scroll = null;
            }
        }

        /// <summary>Shows the control after the target reaches the configured scroll distance.</summary>
        private void RefreshVisibility(float offset)
        {
            style.display = _scroll != null && offset >= _visibilityHeight ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }

    /// <summary>Groups in-view navigation links and records the active target.</summary>
    [UxmlElement]
    public partial class ElAnchor : VisualElement
    {
        /// <summary>Raised when a link selects a different target.</summary>
        public event Action<string> ActiveChanged;

        private string _activeTarget;

        /// <summary>Gets or sets the scroll container's UXML name.</summary>
        [UxmlAttribute]
        public string ScrollViewName { get; set; }

        /// <summary>Gets or sets the active anchor target without scrolling.</summary>
        [UxmlAttribute]
        public string ActiveTarget
        {
            get => _activeTarget;
            set
            {
                if (_activeTarget != value)
                {
                    _activeTarget = value;
                    RefreshSelection();
                    ActiveChanged?.Invoke(value);
                }
            }
        }

        /// <summary>Creates a navigation group for anchor links.</summary>
        public ElAnchor()
        {
            AddToClassList("el-anchor");
            RegisterCallback<AttachToPanelEvent>(_ => RefreshSelection());
        }

        /// <summary>Selects an existing target and moves that element into the viewport.</summary>
        public bool ScrollTo(string targetName)
        {
            if (string.IsNullOrEmpty(targetName))
            {
                return false;
            }

            VisualElement target = panel?.visualTree.Q<VisualElement>(targetName);
            ScrollView view = string.IsNullOrEmpty(ScrollViewName)
                ? target?.GetFirstAncestorOfType<ScrollView>()
                : panel?.visualTree.Q<ScrollView>(ScrollViewName);

            if (target == null || view == null || !view.contentContainer.Contains(target))
            {
                return false;
            }

            view.ScrollTo(target);
            ActiveTarget = targetName;
            return true;
        }

        /// <summary>Updates the active style of each owned link.</summary>
        private void RefreshSelection()
        {
            this.Query<ElAnchorLink>().ForEach(link =>
            {
                bool selected = !string.IsNullOrEmpty(_activeTarget) && link.TargetName == _activeTarget;
                link.EnableInClassList("el-anchor-link--active", selected);
            });
        }
    }

    /// <summary>Targets a named element from the containing anchor group.</summary>
    [UxmlElement]
    public partial class ElAnchorLink : ElLink
    {
        /// <summary>Gets or sets the target element's UXML name.</summary>
        [UxmlAttribute]
        public string TargetName { get; set; }

        /// <summary>Creates a focusable link within an anchor group.</summary>
        public ElAnchorLink()
        {
            AddToClassList("el-anchor-link");
            Tone = ElementTone.Default;
            clicked += ActivateAnchor;
        }

        /// <summary>Requests scrolling through the closest anchor group.</summary>
        private void ActivateAnchor()
        {
            GetFirstAncestorOfType<ElAnchor>()?.ScrollTo(TargetName);
        }
    }
}
