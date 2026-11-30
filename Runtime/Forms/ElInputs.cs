using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Provides a native text field with an optional clear button.</summary>
    [UxmlElement]
    public partial class ElInput : TextField
    {
        private readonly Button _clear;

        /// <summary>Gets or sets whether to show the clear button.</summary>
        [UxmlAttribute]
        public bool Clearable
        {
            get => _clear.style.display.value == DisplayStyle.Flex;
            set => _clear.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Gets or sets the prompt displayed before text is entered.</summary>
        [UxmlAttribute]
        public string Hint
        {
            get => textEdition.placeholder;
            set => textEdition.placeholder = value;
        }

        /// <summary>Creates a native input with a keyboard-operable clear action.</summary>
        public ElInput()
        {
            AddToClassList("el-input");
            _clear = new Button(ClearValue) { text = "×", tooltip = "Clear input" };
            _clear.AddToClassList("el-input__clear");
            hierarchy.Add(_clear);
            Clearable = false;
        }

        /// <summary>Clears the text and returns focus to the input.</summary>
        public void ClearValue()
        {
            value = string.Empty;
            Focus();
        }
    }

    /// <summary>Provides a bounded number field with decrement and increment buttons.</summary>
    [UxmlElement]
    public partial class ElInputNumber : BindableElement, INotifyValueChanged<double>
    {
        private readonly DoubleField _field;
        private readonly Button _decrement;
        private readonly Button _increment;
        private double _minimum = double.MinValue;
        private double _maximum = double.MaxValue;
        private double _step = 1d;
        private double _value;
        private int _precision = -1;

        /// <summary>Gets or sets the validated number and sends a change event.</summary>
        [UxmlAttribute]
        public double value
        {
            get => _value;
            set
            {
                double previous = _value;
                SetValueWithoutNotify(value);

                if (previous != _value && panel != null)
                {
                    using var change = ChangeEvent<double>.GetPooled(previous, _value);
                    change.target = this;
                    SendEvent(change);
                }
            }
        }

        /// <summary>Gets or sets the lower inclusive bound.</summary>
        [UxmlAttribute]
        public double Minimum
        {
            get => _minimum;
            set
            {
                if (!double.IsFinite(value) || value > _maximum)
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }

                _minimum = value;
                this.value = _value;
            }
        }

        /// <summary>Gets or sets the upper inclusive bound.</summary>
        [UxmlAttribute]
        public double Maximum
        {
            get => _maximum;
            set
            {
                if (!double.IsFinite(value) || value < _minimum)
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }

                _maximum = value;
                this.value = _value;
            }
        }

        /// <summary>Gets or sets the positive increment applied by the buttons.</summary>
        [UxmlAttribute]
        public double Step
        {
            get => _step;
            set
            {
                if (!double.IsFinite(value) || value <= 0d)
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }

                _step = value;
            }
        }

        /// <summary>Gets or sets the number of decimal places. Use minus one to retain precision.</summary>
        [UxmlAttribute]
        public int Precision
        {
            get => _precision;
            set
            {
                _precision = Math.Clamp(value, -1, 15);
                this.value = _value;
            }
        }

        /// <summary>Gets or sets whether to show the decrement and increment controls.</summary>
        [UxmlAttribute]
        public bool Controls
        {
            get => _decrement.style.display.value == DisplayStyle.Flex;
            set
            {
                DisplayStyle visibility = value ? DisplayStyle.Flex : DisplayStyle.None;
                _decrement.style.display = visibility;
                _increment.style.display = visibility;
            }
        }

        /// <summary>Creates the number input with numeric keyboard and pointer controls.</summary>
        public ElInputNumber()
        {
            AddToClassList("el-input-number");
            _decrement = new Button(Decrement) { text = "−", tooltip = "Decrement" };
            _decrement.AddToClassList("el-input-number__control");
            _increment = new Button(Increment) { text = "+", tooltip = "Increment" };
            _increment.AddToClassList("el-input-number__control");
            _field = new DoubleField { isDelayed = true };
            _field.AddToClassList("el-input-number__field");
            _field.RegisterValueChangedCallback(OnFieldChanged);
            hierarchy.Add(_decrement);
            hierarchy.Add(_field);
            hierarchy.Add(_increment);
            Controls = true;
        }

        /// <summary>Increases the value by the configured step.</summary>
        public void Increment()
        {
            value = _value + _step;
        }

        /// <summary>Decreases the value by the configured step.</summary>
        public void Decrement()
        {
            value = _value - _step;
        }

        /// <summary>Normalizes the number and refreshes the controls without sending an event.</summary>
        public void SetValueWithoutNotify(double newValue)
        {
            if (double.IsNaN(newValue))
            {
                newValue = _value;
            }

            if (_precision >= 0 && double.IsFinite(newValue))
            {
                newValue = Math.Round(newValue, _precision, MidpointRounding.AwayFromZero);
            }

            _value = Math.Clamp(newValue, _minimum, _maximum);
            _field.SetValueWithoutNotify(_value);
            _decrement.SetEnabled(_value > _minimum);
            _increment.SetEnabled(_value < _maximum);
        }

        /// <summary>Applies numeric constraints before exposing the field change.</summary>
        private void OnFieldChanged(ChangeEvent<double> change)
        {
            change.StopPropagation();
            value = change.newValue;
        }
    }

    /// <summary>Collects a fixed-length numeric verification code in separate cells.</summary>
    [UxmlElement]
    public partial class ElInputOtp : BindableElement, INotifyValueChanged<string>
    {
        /// <summary>Raised when the code reaches the configured length.</summary>
        public event Action<string> Completed;

        private readonly List<TextField> _cells = new List<TextField>();
        private string _value = string.Empty;
        private int _length;
        private bool _masked;

        /// <summary>Gets or sets the code, filtering input to ASCII digits.</summary>
        [UxmlAttribute]
        public string value
        {
            get => _value;
            set
            {
                string previous = _value;
                SetValueWithoutNotify(value);

                if (previous == _value)
                {
                    return;
                }

                if (panel != null)
                {
                    using var change = ChangeEvent<string>.GetPooled(previous, _value);
                    change.target = this;
                    SendEvent(change);
                }

                if (_value.Length == _length)
                {
                    Completed?.Invoke(_value);
                }
            }
        }

        /// <summary>Gets or sets a code length from one to sixteen digits.</summary>
        [UxmlAttribute]
        public int Length
        {
            get => _length;
            set
            {
                int length = Math.Clamp(value, 1, 16);

                if (length != _length)
                {
                    _length = length;
                    RebuildCells();
                    SetValueWithoutNotify(_value);
                }
            }
        }

        /// <summary>Gets or sets whether cell contents are masked.</summary>
        [UxmlAttribute]
        public bool Masked
        {
            get => _masked;
            set
            {
                _masked = value;

                foreach (TextField cell in _cells)
                {
                    cell.isPasswordField = value;
                }
            }
        }

        /// <summary>Creates a six-digit verification field.</summary>
        public ElInputOtp()
        {
            AddToClassList("el-input-otp");
            Length = 6;
        }

        /// <summary>Updates all cells without sending a change event.</summary>
        public void SetValueWithoutNotify(string newValue)
        {
            _value = new string((newValue ?? string.Empty).Where(char.IsAsciiDigit).Take(_length).ToArray());

            for (int index = 0; index < _cells.Count; index++)
            {
                string digit = index < _value.Length ? _value[index].ToString() : string.Empty;
                _cells[index].SetValueWithoutNotify(digit);
            }
        }

        /// <summary>Creates native text inputs for the configured length.</summary>
        private void RebuildCells()
        {
            Clear();
            _cells.Clear();

            for (int index = 0; index < _length; index++)
            {
                int position = index;
                var field = new TextField { isPasswordField = _masked, tooltip = $"Digit {position + 1}" };
                field.textSelection.selectAllOnFocus = true;
                field.AddToClassList("el-input-otp__cell");
                field.RegisterValueChangedCallback(change => OnCellChanged(position, change));
                field.RegisterCallback<KeyDownEvent>(eventData => OnCellKey(position, eventData), TrickleDown.TrickleDown);
                _cells.Add(field);
                hierarchy.Add(field);
            }
        }

        /// <summary>Updates the code and advances focus after typing or pasting digits.</summary>
        private void OnCellChanged(int position, ChangeEvent<string> change)
        {
            change.StopPropagation();
            string input = new string(change.newValue.Where(char.IsAsciiDigit).ToArray());
            int prefixLength = Math.Min(position, _value.Length);
            int removed = Math.Min(Math.Max(1, input.Length), _value.Length - prefixLength);
            value = _value[..prefixLength] + input + _value[(prefixLength + removed)..];

            if (input.Length > 0)
            {
                TextField next = _cells[Math.Min(_length - 1, prefixLength + input.Length)];
                next.Focus();
                next.SelectAll();
            }
        }

        /// <summary>Allows backspace from an empty cell to erase the preceding digit.</summary>
        private void OnCellKey(int position, KeyDownEvent eventData)
        {
            if (eventData.keyCode == KeyCode.Backspace && position > 0 && string.IsNullOrEmpty(_cells[position].value))
            {
                int previous = Math.Min(position - 1, _value.Length - 1);

                if (previous >= 0)
                {
                    value = _value.Remove(previous, 1);
                }

                _cells[position - 1].Focus();
                eventData.StopImmediatePropagation();
            }
        }
    }

    /// <summary>Collects a list of text tags with keyboard insertion and individual removal.</summary>
    [UxmlElement]
    public partial class ElInputTag : VisualElement
    {
        /// <summary>Raised when the user or caller adds or removes a tag.</summary>
        public event Action<IReadOnlyList<string>> TagsChanged;

        private readonly List<string> _tags = new List<string>();
        private readonly TextField _entry;
        private readonly VisualElement _items;
        private int _maximum;

        /// <summary>Gets the entered tags in insertion order.</summary>
        public IReadOnlyList<string> Tags => _tags.AsReadOnly();

        /// <summary>Gets or sets the maximum tag count. Zero allows any count.</summary>
        [UxmlAttribute]
        public int Maximum
        {
            get => _maximum;
            set
            {
                _maximum = Math.Max(0, value);
                RefreshEntry();
            }
        }

        /// <summary>Gets or sets the comma-separated initial tag values.</summary>
        [UxmlAttribute]
        public string InitialTags
        {
            get => string.Join(",", _tags);
            set
            {
                _tags.Clear();
                _items.Clear();

                foreach (string item in (value ?? string.Empty).Split(','))
                {
                    AddTag(item);
                }

                RefreshEntry();
            }
        }

        /// <summary>Creates the tag area and text input.</summary>
        public ElInputTag()
        {
            AddToClassList("el-input-tag");
            _items = new VisualElement();
            _items.AddToClassList("el-input-tag__items");
            _entry = new TextField { tooltip = "Type a tag and press Enter" };
            _entry.AddToClassList("el-input-tag__entry");
            _entry.RegisterCallback<KeyDownEvent>(OnEntryKey, TrickleDown.TrickleDown);
            hierarchy.Add(_items);
            hierarchy.Add(_entry);
        }

        /// <summary>Adds a unique nonempty trimmed tag when capacity permits.</summary>
        public bool AddTag(string text)
        {
            string tagText = text?.Trim();

            if (string.IsNullOrEmpty(tagText) || _tags.Contains(tagText) || (_maximum > 0 && _tags.Count >= _maximum))
            {
                return false;
            }

            _tags.Add(tagText);
            var tag = new ElTag { Text = tagText, Closable = true };
            tag.CloseRequested += _ => RemoveTag(tagText);
            _items.Add(tag);
            RefreshEntry();
            TagsChanged?.Invoke(Tags);
            return true;
        }

        /// <summary>Removes an existing tag and reports whether it was found.</summary>
        public bool RemoveTag(string tag)
        {
            int index = _tags.IndexOf(tag);

            if (index < 0)
            {
                return false;
            }

            _tags.RemoveAt(index);
            _items.RemoveAt(index);
            RefreshEntry();
            TagsChanged?.Invoke(Tags);
            return true;
        }

        /// <summary>Commits tags on Enter and removes the preceding tag on empty backspace.</summary>
        private void OnEntryKey(KeyDownEvent eventData)
        {
            if (eventData.keyCode == KeyCode.Return || eventData.keyCode == KeyCode.KeypadEnter)
            {
                if (AddTag(_entry.value))
                {
                    _entry.value = string.Empty;
                }

                eventData.StopImmediatePropagation();
            }
            else if (eventData.keyCode == KeyCode.Backspace && string.IsNullOrEmpty(_entry.value) && _tags.Count > 0)
            {
                RemoveTag(_tags[^1]);
                eventData.StopImmediatePropagation();
            }
        }

        /// <summary>Updates whether the input can accept additional tags.</summary>
        private void RefreshEntry()
        {
            _entry.SetEnabled(_maximum == 0 || _tags.Count < _maximum);
        }
    }
}
