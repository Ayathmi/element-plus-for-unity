using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Displays a semantic alert with an optional close action.</summary>
    [UxmlElement]
    public partial class ElAlert : VisualElement
    {
        /// <summary>Raised after the close action hides the alert.</summary>
        public event Action Closed;

        private readonly Label _title;
        private readonly Label _description;
        private readonly Button _close;
        private ElementTone _tone;

        /// <summary>Gets or sets the alert heading.</summary>
        [UxmlAttribute]
        public string Title
        {
            get => _title.text;
            set => _title.text = value;
        }

        /// <summary>Gets or sets the alert description.</summary>
        [UxmlAttribute]
        public string Description
        {
            get => _description.text;
            set => _description.text = value;
        }

        /// <summary>Gets or sets the semantic alert color.</summary>
        [UxmlAttribute]
        public ElementTone Tone
        {
            get => _tone;
            set => ElementAppearance.SetModifier(this, "el-tone--", ref _tone, value);
        }

        /// <summary>Gets or sets whether to use a filled background.</summary>
        [UxmlAttribute]
        public bool Dark
        {
            get => ClassListContains("el-alert--dark");
            set => EnableInClassList("el-alert--dark", value);
        }

        /// <summary>Gets or sets whether the alert can be closed by the user.</summary>
        [UxmlAttribute]
        public bool Closable
        {
            get => _close.style.display.value == DisplayStyle.Flex;
            set => _close.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Gets or sets the visible close action label.</summary>
        [UxmlAttribute]
        public string CloseText
        {
            get => _close.text;
            set => _close.text = value;
        }

        /// <summary>Creates a dismissible informational alert.</summary>
        public ElAlert()
        {
            AddToClassList("el-alert");
            var content = new VisualElement();
            content.AddToClassList("el-alert__content");
            _title = new Label();
            _title.AddToClassList("el-alert__title");
            _description = new Label();
            _description.AddToClassList("el-alert__description");
            content.Add(_title);
            content.Add(_description);
            hierarchy.Add(content);
            _close = new Button(Close) { text = "×", tooltip = "Close alert" };
            _close.AddToClassList("el-alert__close");
            hierarchy.Add(_close);
            Tone = ElementTone.Info;
            Closable = true;
        }

        /// <summary>Makes a closed alert visible again.</summary>
        public void Show()
        {
            style.display = DisplayStyle.Flex;
        }

        /// <summary>Hides the alert and raises its close event.</summary>
        public void Close()
        {
            if (style.display.value != DisplayStyle.None)
            {
                style.display = DisplayStyle.None;
                Closed?.Invoke();
            }
        }
    }

    /// <summary>Displays an avatar texture and an optional text fallback.</summary>
    [UxmlElement]
    public partial class ElAvatar : Label
    {
        private Texture2D _image;
        private ElementSize _size;

        /// <summary>Gets or sets the avatar texture.</summary>
        [UxmlAttribute]
        public Texture2D Image
        {
            get => _image;
            set
            {
                _image = value;
                style.backgroundImage = new StyleBackground(value);
                EnableInClassList("el-avatar--image", value != null);
            }
        }

        /// <summary>Gets or sets the avatar size.</summary>
        [UxmlAttribute]
        public ElementSize Size
        {
            get => _size;
            set => ElementAppearance.SetModifier(this, "el-size--", ref _size, value);
        }

        /// <summary>Gets or sets whether the avatar uses square corners.</summary>
        [UxmlAttribute]
        public bool Square
        {
            get => ClassListContains("el-avatar--square");
            set => EnableInClassList("el-avatar--square", value);
        }

        /// <summary>Creates a circular avatar with a text fallback.</summary>
        public ElAvatar()
        {
            AddToClassList("el-avatar");
            Size = ElementSize.Default;
        }
    }

    /// <summary>Displays a compact sequence of avatars.</summary>
    [UxmlElement]
    public partial class ElAvatarGroup : VisualElement
    {
        /// <summary>Creates the avatar group.</summary>
        public ElAvatarGroup()
        {
            AddToClassList("el-avatar-group");
        }
    }

    /// <summary>Positions a short status indicator over its content.</summary>
    [UxmlElement]
    public partial class ElBadge : VisualElement
    {
        private readonly VisualElement _content;
        private readonly Label _badge;
        private ElementTone _tone;
        private string _badgeValue;
        private int _count;
        private int _max = 99;
        private bool _showZero = true;
        private bool _dot;
        private bool _hidden;

        /// <inheritdoc />
        public override VisualElement contentContainer => _content;

        /// <summary>Gets or sets custom badge text, which takes priority over the count.</summary>
        [UxmlAttribute]
        public string Value
        {
            get => _badgeValue;
            set
            {
                _badgeValue = value;
                RefreshBadge();
            }
        }

        /// <summary>Gets or sets the nonnegative badge count.</summary>
        [UxmlAttribute]
        public int Count
        {
            get => _count;
            set
            {
                _count = Math.Max(0, value);
                RefreshBadge();
            }
        }

        /// <summary>Gets or sets the count displayed before adding a plus suffix.</summary>
        [UxmlAttribute]
        public int Max
        {
            get => _max;
            set
            {
                _max = Math.Max(0, value);
                RefreshBadge();
            }
        }

        /// <summary>Gets or sets whether to render an empty numeric count.</summary>
        [UxmlAttribute]
        public bool ShowZero
        {
            get => _showZero;
            set
            {
                _showZero = value;
                RefreshBadge();
            }
        }

        /// <summary>Gets or sets whether to render the badge as a dot.</summary>
        [UxmlAttribute]
        public bool Dot
        {
            get => _dot;
            set
            {
                _dot = value;
                _badge.EnableInClassList("el-badge__label--dot", value);
                RefreshBadge();
            }
        }

        /// <summary>Gets or sets whether the indicator is hidden.</summary>
        [UxmlAttribute]
        public bool Hidden
        {
            get => _hidden;
            set
            {
                _hidden = value;
                RefreshBadge();
            }
        }

        /// <summary>Gets or sets the badge tone.</summary>
        [UxmlAttribute]
        public ElementTone Tone
        {
            get => _tone;
            set => ElementAppearance.SetModifier(this, "el-tone--", ref _tone, value);
        }

        /// <summary>Creates the content container and its count indicator.</summary>
        public ElBadge()
        {
            AddToClassList("el-badge");
            _content = new VisualElement();
            hierarchy.Add(_content);
            _badge = new Label { pickingMode = PickingMode.Ignore };
            _badge.AddToClassList("el-badge__label");
            hierarchy.Add(_badge);
            Tone = ElementTone.Danger;
            RefreshBadge();
        }

        /// <summary>Updates the badge label when its value or visibility changes.</summary>
        private void RefreshBadge()
        {
            bool visible = !_hidden && (_dot || _showZero || _count > 0 || !string.IsNullOrEmpty(_badgeValue));
            _badge.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

            if (_dot)
            {
                _badge.text = string.Empty;
            }
            else if (!string.IsNullOrEmpty(_badgeValue))
            {
                _badge.text = _badgeValue;
            }
            else
            {
                _badge.text = _count > _max
                    ? _max.ToString(CultureInfo.CurrentCulture) + "+"
                    : _count.ToString(CultureInfo.CurrentCulture);
            }
        }
    }

    /// <summary>Composes content with an optional header and footer.</summary>
    [UxmlElement]
    public partial class ElCard : VisualElement
    {
        private readonly Label _header;
        private readonly VisualElement _body;
        private readonly Label _footer;

        /// <inheritdoc />
        public override VisualElement contentContainer => _body;

        /// <summary>Gets or sets the card heading.</summary>
        [UxmlAttribute]
        public string Header
        {
            get => _header.text;
            set
            {
                _header.text = value;
                _header.style.display = string.IsNullOrEmpty(value) ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }

        /// <summary>Gets or sets the card footer text.</summary>
        [UxmlAttribute]
        public string Footer
        {
            get => _footer.text;
            set
            {
                _footer.text = value;
                _footer.style.display = string.IsNullOrEmpty(value) ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }

        /// <summary>Creates the card and its content slots.</summary>
        public ElCard()
        {
            AddToClassList("el-card");
            _header = new Label();
            _header.AddToClassList("el-card__header");
            hierarchy.Add(_header);
            _body = new VisualElement();
            _body.AddToClassList("el-card__body");
            hierarchy.Add(_body);
            _footer = new Label();
            _footer.AddToClassList("el-card__footer");
            hierarchy.Add(_footer);
            Header = string.Empty;
            Footer = string.Empty;
        }
    }

    /// <summary>Groups description fields with an optional heading.</summary>
    [UxmlElement]
    public partial class ElDescriptions : ElCard
    {
        /// <summary>Gets or sets whether the fields are laid out in rows.</summary>
        [UxmlAttribute]
        public bool Horizontal
        {
            get => ClassListContains("el-descriptions--horizontal");
            set => EnableInClassList("el-descriptions--horizontal", value);
        }

        /// <summary>Creates a descriptions view.</summary>
        public ElDescriptions()
        {
            AddToClassList("el-descriptions");
            Horizontal = true;
        }
    }

    /// <summary>Displays a label and content as one description field.</summary>
    [UxmlElement]
    public partial class ElDescriptionsItem : VisualElement
    {
        private readonly Label _caption;
        private readonly VisualElement _body;
        private readonly Label _value;

        /// <inheritdoc />
        public override VisualElement contentContainer => _body;

        /// <summary>Gets or sets the description field name.</summary>
        [UxmlAttribute]
        public string Caption
        {
            get => _caption.text;
            set => _caption.text = value;
        }

        /// <summary>Gets or sets the optional textual value of the description.</summary>
        [UxmlAttribute]
        public string Value
        {
            get => _value.text;
            set
            {
                _value.text = value;
                _value.style.display = string.IsNullOrEmpty(value) ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }

        /// <summary>Creates a description field accepting text or nested elements.</summary>
        public ElDescriptionsItem()
        {
            AddToClassList("el-descriptions-item");
            _caption = new Label();
            _caption.AddToClassList("el-descriptions-item__caption");
            hierarchy.Add(_caption);
            var values = new VisualElement();
            hierarchy.Add(values);
            _body = new VisualElement();
            _value = new Label();
            values.Add(_value);
            values.Add(_body);
            Value = string.Empty;
        }
    }

    /// <summary>Displays an optional illustration, description, and supplied empty-state actions.</summary>
    [UxmlElement]
    public partial class ElEmpty : VisualElement
    {
        private readonly Image _illustration;
        private readonly Label _description;
        private readonly VisualElement _actions;

        /// <inheritdoc />
        public override VisualElement contentContainer => _actions;

        /// <summary>Gets or sets the empty-state illustration.</summary>
        [UxmlAttribute]
        public Texture2D Illustration
        {
            get => _illustration.image as Texture2D;
            set
            {
                _illustration.image = value;
                _illustration.style.display = value == null ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }

        /// <summary>Gets or sets the description shown below the illustration.</summary>
        [UxmlAttribute]
        public string Description
        {
            get => _description.text;
            set => _description.text = value;
        }

        /// <summary>Creates an empty state with a description and action slot.</summary>
        public ElEmpty()
        {
            AddToClassList("el-empty");
            _illustration = new Image { scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            _illustration.AddToClassList("el-empty__illustration");
            _description = new Label();
            _description.AddToClassList("el-empty__description");
            _actions = new VisualElement();
            _actions.AddToClassList("el-empty__actions");
            hierarchy.Add(_illustration);
            hierarchy.Add(_description);
            hierarchy.Add(_actions);
            Illustration = null;
            Description = "No data";
        }
    }

    /// <summary>Displays a result heading and semantic outcome with optional follow-up actions.</summary>
    [UxmlElement]
    public partial class ElResult : ElEmpty
    {
        private readonly Label _title;
        private ElementTone _tone;

        /// <summary>Gets or sets the outcome title.</summary>
        [UxmlAttribute]
        public string Title
        {
            get => _title.text;
            set => _title.text = value;
        }

        /// <summary>Gets or sets the outcome tone.</summary>
        [UxmlAttribute]
        public ElementTone Tone
        {
            get => _tone;
            set => ElementAppearance.SetModifier(this, "el-tone--", ref _tone, value);
        }

        /// <summary>Creates the result and its heading.</summary>
        public ElResult()
        {
            AddToClassList("el-result");
            _title = new Label();
            _title.AddToClassList("el-result__title");
            hierarchy.Insert(1, _title);
            Tone = ElementTone.Info;
            Description = string.Empty;
        }
    }
}
