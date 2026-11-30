using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Specifies how an Element Plus button renders its background and border.</summary>
    public enum ElementButtonAppearance
    {
        Default,
        Plain,
        Text,
        Link
    }

    /// <summary>Renders an Element Plus action using a native UI Toolkit button.</summary>
    /// <remarks>Use the native clicked event for form submission, reset, or other host actions.</remarks>
    [UxmlElement]
    public partial class ElButton : Button
    {
        private ElementTone _tone;
        private ElementSize _size;
        private ElementButtonAppearance _appearance;
        private readonly VisualElement _spinner = new VisualElement();
        private Texture2D _icon;
        private Texture2D _loadingIcon;
        private Color _customColor = Color.clear;
        private string _label;
        private bool _autoInsertSpace;
        private bool _autofocus;
        private bool _ownsColor;
        private bool _dark;
        private bool _hovered;
        private bool _pressed;
        private bool _loading;
        private bool _ownsIcon;
        private Background _iconBeforeLoading;
        private IVisualElementScheduledItem _rotation;
        private float _angle;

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

        /// <summary>Gets or sets the background and border treatment.</summary>
        [UxmlAttribute]
        public ElementButtonAppearance Appearance
        {
            get => _appearance;
            set
            {
                ElementAppearance.SetModifier(this, "el-button--", ref _appearance, value);
                ApplyCustomColor();
            }
        }

        /// <summary>Gets or sets the authored text. Display spacing is applied without changing this value.</summary>
        public override string text
        {
            get => _label ?? base.text;
            set
            {
                _label = value;
                ApplyDisplayText();
            }
        }

        /// <summary>Gets or sets whether the button has rounded ends.</summary>
        [UxmlAttribute]
        public bool Round
        {
            get => ClassListContains("el-button--round");
            set => EnableInClassList("el-button--round", value);
        }

        /// <summary>Gets or sets whether the button uses a compact circular shape.</summary>
        [UxmlAttribute]
        public bool Circle
        {
            get => ClassListContains("el-button--circle");
            set => EnableInClassList("el-button--circle", value);
        }

        /// <summary>Gets or sets whether to paint the button border with dashes.</summary>
        [UxmlAttribute]
        public bool Dashed
        {
            get => ClassListContains("el-button--dashed");
            set
            {
                EnableInClassList("el-button--dashed", value);
                ApplyCustomColor();
                MarkDirtyRepaint();
            }
        }

        /// <summary>Gets or sets whether a text-style button has a resting background.</summary>
        [UxmlAttribute]
        public bool TextBackground
        {
            get => ClassListContains("el-button--text-background");
            set => EnableInClassList("el-button--text-background", value);
        }

        /// <summary>Gets or sets the icon shown alongside the native label.</summary>
        [UxmlAttribute]
        public Texture2D Icon
        {
            get => _icon;
            set
            {
                _ownsIcon = true;
                _icon = value;
                RefreshLoading();
            }
        }

        /// <summary>Gets or sets a replacement for the standard loading spinner.</summary>
        [UxmlAttribute]
        public Texture2D LoadingIcon
        {
            get => _loadingIcon;
            set
            {
                _loadingIcon = value;
                RefreshLoading();
            }
        }

        /// <summary>Gets or sets whether loading feedback suppresses pointer and keyboard activation.</summary>
        [UxmlAttribute]
        public bool Loading
        {
            get => _loading;
            set
            {
                if (_loading == value)
                {
                    return;
                }

                if (value)
                {
                    _iconBeforeLoading = iconImage;
                }

                _loading = value;
                if (value)
                {
                    _pressed = false;
                    ApplyCustomColor();
                }
                else if (!_ownsIcon)
                {
                    iconImage = _iconBeforeLoading;
                }

                RefreshLoading();
            }
        }

        /// <summary>Gets or sets an accent whose hover and pressed colors are derived automatically.</summary>
        /// <remarks>A transparent value delegates the appearance to the selected semantic tone.</remarks>
        [UxmlAttribute]
        public Color CustomColor
        {
            get => _customColor;
            set
            {
                _customColor = value;
                ApplyCustomColor();
            }
        }

        /// <summary>Gets or sets whether to derive custom accents for dark surfaces.</summary>
        [UxmlAttribute]
        public bool Dark
        {
            get => _dark;
            set
            {
                _dark = value;
                ApplyCustomColor();
            }
        }

        /// <summary>Gets or sets whether the button requests focus on panel attachment.</summary>
        [UxmlAttribute]
        public bool Autofocus
        {
            get => _autofocus;
            set
            {
                _autofocus = value;
                if (value && panel != null)
                {
                    schedule.Execute(FocusIfRequested);
                }
            }
        }

        /// <summary>Gets or sets the spacing adaptation for labels with two Chinese characters.</summary>
        [UxmlAttribute]
        public bool AutoInsertSpace
        {
            get => _autoInsertSpace;
            set
            {
                if (_label == null)
                {
                    _label = base.text;
                }

                _autoInsertSpace = value;
                ApplyDisplayText();
            }
        }

        /// <summary>Gets or sets whether the button is disabled.</summary>
        [UxmlAttribute]
        public bool Disabled
        {
            get => !enabledSelf;
            set => SetEnabled(!value);
        }

        /// <summary>Creates a native button with Element Plus modifiers.</summary>
        public ElButton()
        {
            AddToClassList("el-button");
            Tone = ElementTone.Default;
            Size = ElementSize.Default;
            Appearance = ElementButtonAppearance.Default;
            _spinner.AddToClassList("el-button__spinner");
            _spinner.pickingMode = PickingMode.Ignore;
            _spinner.style.display = DisplayStyle.None;
            hierarchy.Add(_spinner);
            generateVisualContent += DrawDashedBorder;

            RegisterCallback<AttachToPanelEvent>(OnAttached);
            RegisterCallback<DetachFromPanelEvent>(_ => PauseSpinner());
            RegisterCallback<PointerDownEvent>(GuardActivation<PointerDownEvent>, TrickleDown.TrickleDown);
            RegisterCallback<ClickEvent>(GuardActivation<ClickEvent>, TrickleDown.TrickleDown);
            RegisterCallback<NavigationSubmitEvent>(GuardActivation<NavigationSubmitEvent>, TrickleDown.TrickleDown);
            RegisterCallback<KeyDownEvent>(GuardKey, TrickleDown.TrickleDown);
            RegisterCallback<PointerEnterEvent>(_ => UpdatePointer(hovered: true, pressed: _pressed));
            RegisterCallback<PointerLeaveEvent>(_ => UpdatePointer(hovered: false, pressed: false));
            RegisterCallback<PointerDownEvent>(change => UpdatePointer(hovered: true, pressed: change.button == 0));
            RegisterCallback<PointerUpEvent>(_ => UpdatePointer(hovered: _hovered, pressed: false));
            RegisterCallback<PointerCaptureOutEvent>(_ => UpdatePointer(hovered: _hovered, pressed: false));
        }

        private static bool IsChinese(Rune rune)
        {
            int value = rune.Value;
            return (value >= 0x3400 && value <= 0x4dbf) || (value >= 0x4e00 && value <= 0x9fff) ||
                (value >= 0x20000 && value <= 0x323af);
        }

        private static void SetBorder(IStyle target, StyleColor value)
        {
            target.borderTopColor = value;
            target.borderRightColor = value;
            target.borderBottomColor = value;
            target.borderLeftColor = value;
        }

        private static void DrawDashes(Painter2D painter, Vector2 start, Vector2 end)
        {
            float length = Vector2.Distance(start, end);
            Vector2 direction = length > 0 ? (end - start) / length : Vector2.zero;
            for (float offset = 0; offset < length; offset += 6f)
            {
                painter.MoveTo(start + direction * offset);
                painter.LineTo(start + direction * Mathf.Min(offset + 3f, length));
            }
        }

        private void OnAttached(AttachToPanelEvent change)
        {
            RefreshLoading();
            if (_autofocus)
            {
                schedule.Execute(FocusIfRequested);
            }
        }

        private void FocusIfRequested()
        {
            if (_autofocus && enabledInHierarchy && !_loading)
            {
                Focus();
            }
        }

        private void ApplyDisplayText()
        {
            string label = _label ?? string.Empty;
            if (_autoInsertSpace)
            {
                StringRuneEnumerator characters = label.EnumerateRunes();
                if (characters.MoveNext() && IsChinese(characters.Current))
                {
                    int split = characters.Current.Utf16SequenceLength;
                    if (characters.MoveNext() && IsChinese(characters.Current) && !characters.MoveNext())
                    {
                        label = label.Insert(split, " ");
                    }
                }
            }

            base.text = label;
        }

        private void RefreshLoading()
        {
            EnableInClassList("el-button--loading", _loading);
            Texture2D image = _loading ? _loadingIcon : _icon;
            if (_loading || _ownsIcon)
            {
                iconImage = image == null ? default : Background.FromTexture2D(image);
            }

            bool spin = _loading && image == null;
            EnableInClassList("el-button--spinner", spin);
            if (_spinner.parent != this)
            {
                hierarchy.Add(_spinner);
            }

            _spinner.style.display = spin ? DisplayStyle.Flex : DisplayStyle.None;
            if (spin && panel != null)
            {
                if (_rotation == null)
                {
                    _rotation = schedule.Execute(RotateSpinner).Every(40);
                }
            }
            else
            {
                PauseSpinner();
            }
        }

        private void PauseSpinner()
        {
            _rotation?.Pause();
            _rotation = null;
        }

        private void RotateSpinner()
        {
            _angle = (_angle + 16f) % 360f;
            _spinner.style.rotate = new Rotate(new Angle(_angle));
        }

        private void GuardActivation<TEvent>(TEvent change) where TEvent : EventBase<TEvent>, new()
        {
            if (_loading)
            {
                change.StopImmediatePropagation();
            }
        }

        private void GuardKey(KeyDownEvent change)
        {
            if (change.keyCode == KeyCode.Space || change.keyCode == KeyCode.Return || change.keyCode == KeyCode.KeypadEnter)
            {
                GuardActivation(change);
            }
        }

        private void UpdatePointer(bool hovered, bool pressed)
        {
            _hovered = hovered;
            _pressed = pressed;
            ApplyCustomColor();
        }

        private void ApplyCustomColor()
        {
            if (_customColor.a <= 0)
            {
                if (_ownsColor)
                {
                    style.backgroundColor = StyleKeyword.Null;
                    style.color = StyleKeyword.Null;
                    SetBorder(style, new StyleColor(StyleKeyword.Null));
                    _ownsColor = false;
                }

                return;
            }

            _ownsColor = true;
            var darkBase = new Color(0.08f, 0.08f, 0.08f, _customColor.a);
            Color lighter = Color.Lerp(_customColor, Color.white, 0.3f);
            Color darker = Color.Lerp(_customColor, darkBase, 0.3f);
            Color hover = _dark ? darker : lighter;
            Color active = _dark ? lighter : darker;
            if (_appearance == ElementButtonAppearance.Text || _appearance == ElementButtonAppearance.Link)
            {
                style.backgroundColor = StyleKeyword.Null;
                SetBorder(style, new StyleColor(StyleKeyword.Null));
                style.color = _pressed ? active : _hovered ? hover : _customColor;
                return;
            }

            bool restPlain = _appearance == ElementButtonAppearance.Plain && !_pressed && !_hovered;
            Color fill = _pressed ? active : _hovered ? hover : _customColor;
            style.backgroundColor = restPlain ? Color.Lerp(_customColor, _dark ? darkBase : Color.white, 0.9f) : fill;
            float luminance = 0.2126f * fill.r + 0.7152f * fill.g + 0.0722f * fill.b;
            style.color = restPlain ? _customColor : luminance > 0.7f ? Color.black : Color.white;
            SetBorder(style, Dashed ? Color.clear : fill);
            MarkDirtyRepaint();
        }

        private void DrawDashedBorder(MeshGenerationContext context)
        {
            if (!Dashed || layout.width < 3f || layout.height < 3f)
            {
                return;
            }

            Painter2D painter = context.painter2D;
            painter.strokeColor = _customColor.a > 0 ? _customColor : resolvedStyle.color;
            painter.lineWidth = 1f;
            painter.BeginPath();
            if (Circle)
            {
                Vector2 center = layout.size * 0.5f;
                float radius = Mathf.Min(center.x, center.y) - 0.5f;
                for (int degrees = 0; degrees < 360; degrees += 20)
                {
                    float radians = Mathf.Deg2Rad * degrees;
                    painter.MoveTo(center + radius * new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)));
                    painter.Arc(center, radius, new Angle(degrees), new Angle(degrees + 10));
                }

                painter.Stroke();
                return;
            }

            float right = layout.width - 0.5f;
            float bottom = layout.height - 0.5f;
            float inset = Mathf.Min(resolvedStyle.borderTopLeftRadius, Mathf.Min(right, bottom) / 2f);
            DrawDashes(painter, new Vector2(inset, 0.5f), new Vector2(right - inset, 0.5f));
            DrawDashes(painter, new Vector2(right, inset), new Vector2(right, bottom - inset));
            DrawDashes(painter, new Vector2(inset, bottom), new Vector2(right - inset, bottom));
            DrawDashes(painter, new Vector2(0.5f, inset), new Vector2(0.5f, bottom - inset));
            painter.Stroke();
        }
    }
}
