using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Arranges page regions in a row or column.</summary>
    [UxmlElement]
    public partial class ElContainer : VisualElement
    {
        /// <summary>Gets or sets whether to stack the regions vertically.</summary>
        [UxmlAttribute]
        public bool Vertical
        {
            get => ClassListContains("el-container--vertical");
            set => EnableInClassList("el-container--vertical", value);
        }

        /// <summary>Creates the page region layout.</summary>
        public ElContainer()
        {
            AddToClassList("el-container");
        }
    }

    /// <summary>Provides a fixed-height header region.</summary>
    [UxmlElement]
    public partial class ElHeader : VisualElement
    {
        /// <summary>Gets or sets the header height in pixels.</summary>
        [UxmlAttribute]
        public float Height
        {
            get => style.height.value.value;
            set => style.height = Math.Max(0f, value);
        }

        /// <summary>Creates a standard page header.</summary>
        public ElHeader()
        {
            AddToClassList("el-header");
            Height = 60f;
        }
    }

    /// <summary>Provides a fixed-width sidebar region.</summary>
    [UxmlElement]
    public partial class ElAside : VisualElement
    {
        /// <summary>Gets or sets the sidebar width in pixels.</summary>
        [UxmlAttribute]
        public float Width
        {
            get => style.width.value.value;
            set => style.width = Math.Max(0f, value);
        }

        /// <summary>Creates a page sidebar.</summary>
        public ElAside()
        {
            AddToClassList("el-aside");
            Width = 300f;
        }
    }

    /// <summary>Provides the flexible main region of a page layout.</summary>
    [UxmlElement]
    public partial class ElMain : VisualElement
    {
        /// <summary>Creates a region that occupies available space.</summary>
        public ElMain()
        {
            AddToClassList("el-main");
        }
    }

    /// <summary>Provides a fixed-height footer region.</summary>
    [UxmlElement]
    public partial class ElFooter : VisualElement
    {
        /// <summary>Gets or sets the footer height in pixels.</summary>
        [UxmlAttribute]
        public float Height
        {
            get => style.height.value.value;
            set => style.height = Math.Max(0f, value);
        }

        /// <summary>Creates a standard page footer.</summary>
        public ElFooter()
        {
            AddToClassList("el-footer");
            Height = 60f;
        }
    }

    /// <summary>Places columns in a wrapping 24-unit grid.</summary>
    [UxmlElement]
    public partial class ElRow : VisualElement
    {
        private float _gutter;

        /// <summary>Gets or sets the spacing in pixels between column contents.</summary>
        [UxmlAttribute]
        public float Gutter
        {
            get => _gutter;
            set
            {
                _gutter = Math.Max(0f, value);
                ApplyGutter();
            }
        }

        /// <summary>Gets or sets how columns are distributed horizontally.</summary>
        [UxmlAttribute]
        public Justify JustifyContent
        {
            get => style.justifyContent.value;
            set => style.justifyContent = value;
        }

        /// <summary>Gets or sets how columns are aligned across the row.</summary>
        [UxmlAttribute]
        public Align AlignItems
        {
            get => style.alignItems.value;
            set => style.alignItems = value;
        }

        /// <summary>Creates the grid row.</summary>
        public ElRow()
        {
            AddToClassList("el-row");
            JustifyContent = Justify.FlexStart;
            AlignItems = Align.Stretch;
        }

        /// <summary>Applies the inherited gutter when columns move between rows.</summary>
        private void ApplyGutter()
        {
            foreach (ElCol column in Children().OfType<ElCol>())
            {
                column.SetGutter(_gutter);
            }
        }
    }

    /// <summary>Occupies a configurable fraction of a 24-unit row.</summary>
    [UxmlElement]
    public partial class ElCol : VisualElement
    {
        private int _span;
        private int _offset;

        /// <summary>Gets or sets the number of units allocated to the column.</summary>
        [UxmlAttribute]
        public int Span
        {
            get => _span;
            set
            {
                _span = Math.Clamp(value, 0, 24);
                Length width = Length.Percent(100f * _span / 24f);
                style.flexBasis = width;
                style.maxWidth = width;
                style.display = _span == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }

        /// <summary>Gets or sets the number of empty units preceding this column.</summary>
        [UxmlAttribute]
        public int Offset
        {
            get => _offset;
            set
            {
                _offset = Math.Clamp(value, 0, 24);
                style.marginLeft = Length.Percent(100f * _offset / 24f);
            }
        }

        /// <summary>Creates a full-width column.</summary>
        public ElCol()
        {
            AddToClassList("el-col");
            Span = 24;
            RegisterCallback<AttachToPanelEvent>(OnAttach);
            RegisterCallback<DetachFromPanelEvent>(_ => SetGutter(0f));
        }

        /// <summary>Allocates half the gutter to each side of a column.</summary>
        internal void SetGutter(float gutter)
        {
            style.paddingLeft = gutter * 0.5f;
            style.paddingRight = gutter * 0.5f;
        }

        /// <summary>Reads the parent row's gutter when attached.</summary>
        private void OnAttach(AttachToPanelEvent eventData)
        {
            if (parent is ElRow row)
            {
                SetGutter(row.Gutter);
            }
        }
    }

    /// <summary>Arranges arbitrary children with preset spacing.</summary>
    [UxmlElement]
    public partial class ElSpace : VisualElement
    {
        private ElementSize _size;

        /// <summary>Gets or sets the gap preset.</summary>
        [UxmlAttribute]
        public ElementSize Size
        {
            get => _size;
            set => ElementAppearance.SetModifier(this, "el-size--", ref _size, value);
        }

        /// <summary>Gets or sets whether to stack the children vertically.</summary>
        [UxmlAttribute]
        public bool Vertical
        {
            get => ClassListContains("el-space--vertical");
            set => EnableInClassList("el-space--vertical", value);
        }

        /// <summary>Gets or sets whether children can wrap into additional lines.</summary>
        [UxmlAttribute]
        public bool Wrap
        {
            get => style.flexWrap.value == UnityEngine.UIElements.Wrap.Wrap;
            set => style.flexWrap = value ? UnityEngine.UIElements.Wrap.Wrap : UnityEngine.UIElements.Wrap.NoWrap;
        }

        /// <summary>Creates a horizontal spacing container.</summary>
        public ElSpace()
        {
            AddToClassList("el-space");
            Size = ElementSize.Default;
        }
    }

    /// <summary>Draws a horizontal or vertical separator.</summary>
    [UxmlElement]
    public partial class ElDivider : VisualElement
    {
        private readonly Label _caption;

        /// <summary>Gets or sets the divider's visible caption.</summary>
        [UxmlAttribute]
        public string Text
        {
            get => _caption.text;
            set
            {
                _caption.text = value;
                _caption.style.display = string.IsNullOrEmpty(value) ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }

        /// <summary>Gets or sets whether to draw a vertical separator.</summary>
        [UxmlAttribute]
        public bool Vertical
        {
            get => ClassListContains("el-divider--vertical");
            set => EnableInClassList("el-divider--vertical", value);
        }

        /// <summary>Creates a divider with an optional caption between its line segments.</summary>
        public ElDivider()
        {
            AddToClassList("el-divider");
            var before = new VisualElement { pickingMode = PickingMode.Ignore };
            before.AddToClassList("el-divider__line");
            _caption = new Label { pickingMode = PickingMode.Ignore };
            _caption.AddToClassList("el-divider__caption");
            var after = new VisualElement { pickingMode = PickingMode.Ignore };
            after.AddToClassList("el-divider__line");
            hierarchy.Add(before);
            hierarchy.Add(_caption);
            hierarchy.Add(after);
            Text = string.Empty;
        }
    }

    /// <summary>Provides a flexible region that can be resized by a splitter.</summary>
    [UxmlElement]
    public partial class ElSplitterPanel : VisualElement
    {
        /// <summary>Gets or sets the starting size in pixels. Zero shares available space.</summary>
        [UxmlAttribute]
        public float Size { get; set; }

        /// <summary>Gets or sets the minimum size applied when dragging a grip.</summary>
        [UxmlAttribute]
        public float MinimumSize { get; set; } = 32f;

        /// <summary>Gets or sets the maximum size applied when dragging. Zero means no maximum.</summary>
        [UxmlAttribute]
        public float MaximumSize { get; set; }

        /// <summary>Creates a splitter region for arbitrary child controls.</summary>
        public ElSplitterPanel()
        {
            AddToClassList("el-splitter-panel");
        }
    }

    /// <summary>Resizes neighboring panels using pointer-operated grips.</summary>
    [UxmlElement]
    public partial class ElSplitter : VisualElement
    {
        private ElSplitterPanel[] _panels = Array.Empty<ElSplitterPanel>();
        private bool _vertical;

        /// <summary>Gets or sets whether the panels are stacked vertically.</summary>
        [UxmlAttribute]
        public bool Vertical
        {
            get => _vertical;
            set
            {
                _vertical = value;
                EnableInClassList("el-splitter--vertical", value);
                ApplyPanelSizes();
            }
        }

        /// <summary>Creates a horizontal splitter.</summary>
        public ElSplitter()
        {
            AddToClassList("el-splitter");
            RegisterCallback<AttachToPanelEvent>(_ => RefreshPanels());
            RegisterCallback<GeometryChangedEvent>(_ => RefreshPanels());
        }

        /// <summary>Rebuilds the grips when the set or order of panes changes.</summary>
        public void RefreshPanels()
        {
            ElSplitterPanel[] panels = Children().OfType<ElSplitterPanel>().ToArray();

            if (_panels.SequenceEqual(panels))
            {
                return;
            }

            foreach (VisualElement grip in Children().Where(child => child.ClassListContains("el-splitter__grip")).ToArray())
            {
                grip.RemoveFromHierarchy();
            }

            _panels = panels;
            ApplyPanelSizes();

            for (int index = 1; index < _panels.Length; index++)
            {
                ElSplitterPanel next = _panels[index];
                VisualElement grip = CreateGrip(_panels[index - 1], next);
                Insert(IndexOf(next), grip);
            }
        }

        /// <summary>Applies the configured size of each pane on the splitter axis.</summary>
        private void ApplyPanelSizes()
        {
            foreach (ElSplitterPanel panelView in _panels)
            {
                panelView.style.minWidth = _vertical ? 0f : Math.Max(0f, panelView.MinimumSize);
                panelView.style.minHeight = _vertical ? Math.Max(0f, panelView.MinimumSize) : 0f;
                panelView.style.flexBasis = panelView.Size > 0f ? new StyleLength(panelView.Size) : StyleKeyword.Auto;
                panelView.style.flexGrow = panelView.Size > 0f ? 0f : 1f;
            }
        }

        /// <summary>Constructs a grip that moves the boundary between two panes.</summary>
        private VisualElement CreateGrip(ElSplitterPanel before, ElSplitterPanel after)
        {
            var grip = new VisualElement();
            grip.AddToClassList("el-splitter__grip");
            float origin = 0f;
            float beforeSize = 0f;
            float afterSize = 0f;

            grip.RegisterCallback<PointerDownEvent>(eventData =>
            {
                if (eventData.button != 0)
                {
                    return;
                }

                origin = _vertical ? eventData.position.y : eventData.position.x;
                beforeSize = _vertical ? before.layout.height : before.layout.width;
                afterSize = _vertical ? after.layout.height : after.layout.width;
                grip.CapturePointer(eventData.pointerId);
                eventData.StopPropagation();
            });

            grip.RegisterCallback<PointerMoveEvent>(eventData =>
            {
                if (!grip.HasPointerCapture(eventData.pointerId))
                {
                    return;
                }

                float position = _vertical ? eventData.position.y : eventData.position.x;
                ResizePair(before, after, beforeSize, afterSize, position - origin);
                eventData.StopPropagation();
            });

            grip.RegisterCallback<PointerUpEvent>(eventData => grip.ReleasePointer(eventData.pointerId));
            grip.RegisterCallback<PointerCancelEvent>(eventData => grip.ReleasePointer(eventData.pointerId));
            return grip;
        }

        /// <summary>Changes two pane sizes while maintaining their combined extent.</summary>
        private static void ResizePair(ElSplitterPanel before, ElSplitterPanel after, float beforeSize, float afterSize, float delta)
        {
            float total = beforeSize + afterSize;
            float minimum = Math.Max(0f, before.MinimumSize);
            float maximum = total - Math.Max(0f, after.MinimumSize);

            if (before.MaximumSize > 0f)
            {
                maximum = Math.Min(maximum, before.MaximumSize);
            }

            if (after.MaximumSize > 0f)
            {
                minimum = Math.Max(minimum, total - after.MaximumSize);
            }

            if (minimum <= maximum)
            {
                float nextBefore = Mathf.Clamp(beforeSize + delta, minimum, maximum);
                before.style.flexBasis = nextBefore;
                after.style.flexBasis = total - nextBefore;
                before.style.flexGrow = 0f;
                after.style.flexGrow = 0f;
            }
        }
    }
}
