using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Specifies how an Element Plus tag renders its background.</summary>
    public enum ElementTagEffect
    {
        Light,
        Dark,
        Plain
    }

    /// <summary>Renders a short tag with an optional close action.</summary>
    [UxmlElement]
    public partial class ElTag : VisualElement
    {
        private readonly Label _label;
        private readonly Button _closeButton;
        private ElementTone _tone;
        private ElementSize _size;
        private ElementTagEffect _effect;
        private Color _customColor = Color.clear;

        /// <summary>Raised when the user activates the close button.</summary>
        public event Action<ElTag> CloseRequested;

        /// <summary>Raised when a pointer or keyboard action activates the tag body.</summary>
        public event Action<ElTag> Clicked;

        /// <summary>Gets or sets the visible tag text.</summary>
        [UxmlAttribute]
        public string Text
        {
            get => _label.text;
            set => _label.text = value;
        }

        /// <summary>Gets or sets the semantic color.</summary>
        [UxmlAttribute]
        public ElementTone Tone
        {
            get => _tone;
            set => ElementAppearance.SetModifier(this, "el-tone--", ref _tone, value);
        }

        /// <summary>Gets or sets the size.</summary>
        [UxmlAttribute]
        public ElementSize Size
        {
            get => _size;
            set => ElementAppearance.SetModifier(this, "el-size--", ref _size, value);
        }

        /// <summary>Gets or sets the background treatment.</summary>
        [UxmlAttribute]
        public ElementTagEffect Effect
        {
            get => _effect;
            set => ElementAppearance.SetModifier(this, "el-tag--", ref _effect, value);
        }

        /// <summary>Gets or sets whether the close button is visible.</summary>
        [UxmlAttribute]
        public bool Closable
        {
            get => _closeButton.style.display.value == DisplayStyle.Flex;
            set => _closeButton.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Gets or sets the close button tooltip.</summary>
        [UxmlAttribute]
        public string CloseLabel
        {
            get => _closeButton.tooltip;
            set => _closeButton.tooltip = value;
        }

        /// <summary>Gets or sets whether the tag has rounded ends.</summary>
        [UxmlAttribute]
        public bool Round
        {
            get => ClassListContains("el-tag--round");
            set => EnableInClassList("el-tag--round", value);
        }

        /// <summary>Gets or sets whether the border is highlighted with the tag tone.</summary>
        [UxmlAttribute]
        public bool Hit
        {
            get => ClassListContains("el-tag--hit");
            set => EnableInClassList("el-tag--hit", value);
        }

        /// <summary>Gets or sets a background override. A transparent value restores the tone background.</summary>
        [UxmlAttribute]
        public Color CustomColor
        {
            get => _customColor;
            set
            {
                _customColor = value;
                style.backgroundColor = value.a > 0 ? new StyleColor(value) : new StyleColor(StyleKeyword.Null);
            }
        }

        /// <summary>Gets or sets whether appearance changes skip their transitions.</summary>
        [UxmlAttribute]
        public bool DisableTransitions
        {
            get => ClassListContains("el-tag--no-transition");
            set => EnableInClassList("el-tag--no-transition", value);
        }

        /// <summary>Gets or sets whether the tag body participates in keyboard navigation.</summary>
        [UxmlAttribute]
        public bool Interactive
        {
            get => focusable;
            set => focusable = value;
        }

        /// <summary>Creates a tag with a native label and close button.</summary>
        public ElTag()
        {
            AddToClassList("el-tag");

            _label = new Label { pickingMode = PickingMode.Ignore };
            _label.AddToClassList("el-tag__label");
            hierarchy.Add(_label);

            _closeButton = new Button(RequestClose) { text = "×", tooltip = "Close tag" };
            _closeButton.AddToClassList("el-tag__close");
            hierarchy.Add(_closeButton);

            Tone = ElementTone.Primary;
            Size = ElementSize.Default;
            Effect = ElementTagEffect.Light;
            Closable = false;
            RegisterCallback<ClickEvent>(OnClick);
            RegisterCallback<NavigationSubmitEvent>(OnSubmit);
            _closeButton.RegisterCallback<ClickEvent>(change => change.StopPropagation());
        }

        /// <summary>Notifies consumers that the close action was activated.</summary>
        private void RequestClose()
        {
            CloseRequested?.Invoke(this);
        }

        private void OnClick(ClickEvent change)
        {
            if (change.target == this)
            {
                Clicked?.Invoke(this);
            }
        }

        private void OnSubmit(NavigationSubmitEvent change)
        {
            if (change.target == this)
            {
                Clicked?.Invoke(this);
                change.StopPropagation();
            }
        }
    }
}
