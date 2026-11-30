using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Selects a color in a popup and commits only confirmed changes.</summary>
    [UxmlElement]
    public partial class ElColorPicker : BaseField<Color?>
    {
        private readonly PickerPopup _popup = new();
        private readonly Button _button;
        private readonly Button _clear;
        private readonly VisualElement _swatch;
        private readonly Label _label;
        private readonly VisualElement _editor;
        private bool _clearable = true;

        /// <summary>Reports visibility changes for the color editor.</summary>
        public event Action<bool> ExpandedChanged;

        /// <summary>Gets the editing panel, including access to its preset swatches.</summary>
        public ElColorPickerPanel ColorPanel { get; }

        /// <summary>Gets the committed color in the selected string representation, or an empty string.</summary>
        public string ColorText => value.HasValue ? PickerColor.Format(value.Value, ColorFormat, ShowAlpha) : string.Empty;

        /// <summary>Gets or sets whether transparency can be edited.</summary>
        [UxmlAttribute]
        public bool ShowAlpha
        {
            get => ColorPanel.ShowAlpha;
            set
            {
                ColorPanel.ShowAlpha = value;
                SetValueWithoutNotify(this.value);
            }
        }

        /// <summary>Gets or sets the CSS-style string representation.</summary>
        [UxmlAttribute]
        public ElementColorFormat ColorFormat
        {
            get => ColorPanel.ColorFormat;
            set
            {
                ColorPanel.ColorFormat = value;
                Refresh();
            }
        }

        /// <summary>Gets or sets whether a chosen color can be cleared.</summary>
        [UxmlAttribute]
        public bool Clearable
        {
            get => _clearable;
            set
            {
                _clearable = value;
                Refresh();
            }
        }

        /// <summary>Creates a nullable color field and a separate editing panel.</summary>
        public ElColorPicker() : this(new VisualElement())
        {
        }

        private ElColorPicker(VisualElement input) : base(null, input)
        {
            AddToClassList("el-picker");
            input.AddToClassList("el-picker__row");
            _button = new Button(Toggle) { tooltip = "Choose color" };
            _button.AddToClassList("el-color-picker__trigger");
            _swatch = new VisualElement { pickingMode = PickingMode.Ignore };
            _swatch.AddToClassList("el-color-picker__swatch");
            _label = new Label { pickingMode = PickingMode.Ignore };
            _button.Add(_swatch);
            _button.Add(_label);
            input.Add(_button);
            _clear = new Button(ClearColor) { text = "×", tooltip = "Clear color" };
            input.Add(_clear);

            _editor = new VisualElement();
            ColorPanel = new ElColorPickerPanel();
            _editor.Add(ColorPanel);
            var actions = new VisualElement();
            actions.AddToClassList("el-picker__actions");
            actions.Add(new Button(ClosePicker) { text = "Cancel" });
            actions.Add(new Button(ConfirmColor) { text = "OK" });
            _editor.Add(actions);
            _popup.Closed += () => ExpandedChanged?.Invoke(false);
            Refresh();
        }

        /// <summary>Opens the color editor using the committed color as its draft.</summary>
        public bool OpenPicker()
        {
            if (_popup.IsOpen)
            {
                return true;
            }

            ColorPanel.SetValueWithoutNotify(value ?? Color.red);
            if (!_popup.Show(this, _editor, ColorPanel.Q(className: "el-color-panel__plane")))
            {
                return false;
            }

            ExpandedChanged?.Invoke(true);
            return true;
        }

        /// <summary>Closes the editor and discards its draft.</summary>
        public void ClosePicker()
        {
            _popup.Close(true);
        }

        /// <summary>Accepts a CSS-style color and updates the committed value.</summary>
        public bool TrySetColor(string text)
        {
            if (!PickerColor.TryParse(text, out var color))
            {
                return false;
            }

            value = color;
            return true;
        }

        /// <summary>Clears the committed color and closes the editor.</summary>
        public void ClearColor()
        {
            value = null;
            ClosePicker();
        }

        /// <inheritdoc />
        public override void SetValueWithoutNotify(Color? newValue)
        {
            if (newValue.HasValue && ColorPanel != null)
            {
                ColorPanel.SetValueWithoutNotify(newValue.Value);
                newValue = ColorPanel.value;
            }

            base.SetValueWithoutNotify(newValue);
            Refresh();
        }

        private void Toggle()
        {
            if (_popup.IsOpen)
            {
                ClosePicker();
            }
            else
            {
                OpenPicker();
            }
        }

        private void ConfirmColor()
        {
            value = ColorPanel.value;
            ClosePicker();
        }

        private void Refresh()
        {
            if (_swatch == null || ColorPanel == null)
            {
                return;
            }

            _swatch.style.backgroundColor = value ?? Color.clear;
            _label.text = value.HasValue ? ColorText : "Choose color";
            _clear.style.display = _clearable && value.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
