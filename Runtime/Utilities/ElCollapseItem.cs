using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Identifies which side of a collapse header displays its expander icon.</summary>
    public enum ElCollapseIconPosition
    {
        Left,
        Right
    }

    /// <summary>Displays a keyboard-operable collapse header and an animated content body.</summary>
    [UxmlElement]
    public partial class ElCollapseItem : VisualElement
    {
        private readonly Button _header = new();
        private readonly Label _title = new();
        private readonly Label _icon = new("›");
        private readonly VisualElement _caption = new();
        private readonly VisualElement _iconSlot = new();
        private readonly ElCollapseTransition _transition = new();
        private bool _expanded;
        private bool _disabled;

        /// <summary>Gets the body used for declarative children.</summary>
        public override VisualElement contentContainer => _transition.contentContainer;

        /// <summary>Gets a custom title slot next to the title label.</summary>
        public VisualElement TitleContent => _caption;

        /// <summary>Gets the slot for replacing the default icon.</summary>
        public VisualElement IconContent => _iconSlot;

        /// <summary>Gets or sets the identifier used by the parent collapse group.</summary>
        [UxmlAttribute]
        public string ItemId { get; set; }

        /// <summary>Gets or sets the header title.</summary>
        [UxmlAttribute]
        public string Title
        {
            get => _title.text;
            set => _title.text = value;
        }

        /// <summary>Gets or sets the displayed icon glyph.</summary>
        [UxmlAttribute]
        public string Icon
        {
            get => _icon.text;
            set => _icon.text = value;
        }

        /// <summary>Gets or sets whether interaction with the header is disabled.</summary>
        [UxmlAttribute]
        public bool Disabled
        {
            get => _disabled;
            set
            {
                _disabled = value;
                _header.SetEnabled(!value);
            }
        }

        /// <summary>Gets or sets the expanded state, respecting the parent group's accordion mode.</summary>
        [UxmlAttribute]
        public bool Expanded
        {
            get => _expanded;
            set
            {
                ElCollapse group = GetFirstAncestorOfType<ElCollapse>();
                if (group != null)
                {
                    group.SetExpanded(this, value);
                }
                else
                {
                    ApplyExpanded(value, animate: true);
                }
            }
        }

        /// <summary>Creates a collapsed item.</summary>
        public ElCollapseItem()
        {
            AddToClassList("el-collapse-item");
            _header.AddToClassList("el-collapse-item__header");
            _title.AddToClassList("el-collapse-item__title");
            _caption.AddToClassList("el-collapse-item__caption");
            _icon.AddToClassList("el-collapse-item__icon");
            _iconSlot.AddToClassList("el-collapse-item__icon-slot");
            _iconSlot.Add(_icon);
            _caption.Add(_title);
            _header.Add(_caption);
            _header.Add(_iconSlot);
            _header.clicked += ToggleFromHeader;
            _transition.AddToClassList("el-collapse-item__body");
            hierarchy.Add(_header);
            hierarchy.Add(_transition);
            _transition.SetOpen(false, animate: false);
        }

        /// <summary>Applies state from the owning group and updates the header appearance.</summary>
        internal void ApplyExpanded(bool expanded, bool animate)
        {
            _expanded = expanded;
            EnableInClassList("el-collapse-item--expanded", expanded);
            _header.tooltip = expanded ? "Collapse " + Title : "Expand " + Title;
            _transition.SetOpen(expanded, animate);
        }

        /// <summary>Places the icon on the configured side of the header.</summary>
        internal void SetIconPosition(ElCollapseIconPosition position)
        {
            EnableInClassList("el-collapse-item--icon-leading", position == ElCollapseIconPosition.Left);
        }

        private async void ToggleFromHeader()
        {
            if (_disabled)
            {
                return;
            }

            ElCollapse group = GetFirstAncestorOfType<ElCollapse>();
            if (group != null)
            {
                await group.ToggleAsync(this);
            }
            else
            {
                ApplyExpanded(!_expanded, animate: true);
            }
        }
    }
}
