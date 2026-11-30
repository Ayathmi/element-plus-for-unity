using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Provides a native checkbox with a value suitable for a checkbox group.</summary>
    [UxmlElement]
    public partial class ElCheckbox : Toggle
    {
        /// <summary>Gets or sets the value returned when the checkbox is selected.</summary>
        [UxmlAttribute]
        public string OptionValue { get; set; }

        /// <summary>Gets or sets whether the checkbox displays an indeterminate mark.</summary>
        [UxmlAttribute]
        public bool Indeterminate
        {
            get => showMixedValue;
            set => showMixedValue = value;
        }

        /// <summary>Creates a checkbox with native keyboard and pointer handling.</summary>
        public ElCheckbox()
        {
            AddToClassList("el-checkbox");
        }
    }

    /// <summary>Presents a checkbox choice as a toggle button.</summary>
    [UxmlElement]
    public partial class ElCheckboxButton : ElCheckbox
    {
        /// <summary>Creates a checkbox with button styling.</summary>
        public ElCheckboxButton()
        {
            AddToClassList("el-choice-button");
        }
    }

    /// <summary>Manages a multiple selection across nested checkbox choices.</summary>
    [UxmlElement]
    public partial class ElCheckboxGroup : VisualElement
    {
        /// <summary>Raised after an accepted user selection change.</summary>
        public event Action<IReadOnlyList<string>> SelectionChanged;

        private HashSet<string> _initialSelection;

        /// <summary>Gets the values of the selected choices in document order.</summary>
        public IReadOnlyList<string> Selection => GetChoices().Where(choice => choice.value)
            .Select(GetChoiceValue)
            .ToArray();

        /// <summary>Gets or sets the minimum number of user-selected choices.</summary>
        [UxmlAttribute]
        public int Minimum { get; set; }

        /// <summary>Gets or sets the maximum number of user-selected choices. Zero permits any number.</summary>
        [UxmlAttribute]
        public int Maximum { get; set; }

        /// <summary>Gets or sets comma-separated values for declarative selection.</summary>
        [UxmlAttribute]
        public string SelectedValues
        {
            get => string.Join(",", Selection);
            set => SetSelection((value ?? string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
        }

        /// <summary>Creates a group that enforces selection limits for user changes.</summary>
        public ElCheckboxGroup()
        {
            AddToClassList("el-checkbox-group");
            RegisterCallback<AttachToPanelEvent>(_ => ApplySelection());
            RegisterCallback<ChangeEvent<bool>>(OnChoiceChanged);
        }

        /// <summary>Updates the selected value set without sending child events.</summary>
        public void SetSelection(IEnumerable<string> values)
        {
            ArgumentNullException.ThrowIfNull(values);
            _initialSelection = new HashSet<string>(values, StringComparer.Ordinal);
            ApplySelection();
        }

        /// <summary>Applies an explicitly assigned selection to the current child choices.</summary>
        private void ApplySelection()
        {
            if (_initialSelection != null)
            {
                foreach (ElCheckbox choice in GetChoices())
                {
                    choice.SetValueWithoutNotify(_initialSelection.Contains(GetChoiceValue(choice)));
                }
            }
        }

        /// <summary>Accepts the child change or returns the choice to its previous state.</summary>
        private void OnChoiceChanged(ChangeEvent<bool> change)
        {
            if (change.target is not ElCheckbox checkbox || checkbox.GetFirstAncestorOfType<ElCheckboxGroup>() != this)
            {
                return;
            }

            change.StopPropagation();
            IReadOnlyList<string> selection = Selection;

            if (selection.Count < Minimum || (Maximum > 0 && selection.Count > Maximum))
            {
                checkbox.SetValueWithoutNotify(change.previousValue);
                return;
            }

            _initialSelection = new HashSet<string>(selection, StringComparer.Ordinal);
            SelectionChanged?.Invoke(selection);
        }

        /// <summary>Finds the choices owned by this group, excluding nested groups.</summary>
        private IEnumerable<ElCheckbox> GetChoices()
        {
            return this.Query<ElCheckbox>().ToList().Where(choice => choice.GetFirstAncestorOfType<ElCheckboxGroup>() == this);
        }

        /// <summary>Uses the displayed text when no distinct choice value is supplied.</summary>
        private static string GetChoiceValue(ElCheckbox choice)
        {
            return choice.OptionValue ?? choice.text;
        }
    }

    /// <summary>Provides a native radio button with a configurable choice value.</summary>
    [UxmlElement]
    public partial class ElRadio : RadioButton
    {
        /// <summary>Gets or sets the value returned when the radio button is selected.</summary>
        [UxmlAttribute]
        public string OptionValue { get; set; }

        /// <summary>Creates a native radio button.</summary>
        public ElRadio()
        {
            AddToClassList("el-radio");
        }
    }

    /// <summary>Presents a radio choice as a segmented button.</summary>
    [UxmlElement]
    public partial class ElRadioButton : ElRadio
    {
        /// <summary>Creates a radio choice with button styling.</summary>
        public ElRadioButton()
        {
            AddToClassList("el-choice-button");
        }
    }

    /// <summary>Groups native radio choices into one single selection.</summary>
    [UxmlElement]
    public partial class ElRadioGroup : GroupBox
    {
        /// <summary>Raised after the user selects a different value.</summary>
        public event Action<string> SelectionChanged;

        private string _selectedValue;
        private bool _selectionAssigned;

        /// <summary>Gets or sets the selected option value.</summary>
        [UxmlAttribute]
        public string SelectedValue
        {
            get => _selectedValue;
            set
            {
                _selectionAssigned = true;
                _selectedValue = value;
                ApplySelection();
            }
        }

        /// <summary>Creates a group that keeps one radio choice selected.</summary>
        public ElRadioGroup()
        {
            AddToClassList("el-radio-group");
            RegisterCallback<AttachToPanelEvent>(_ => ApplySelection());
            RegisterCallback<ChangeEvent<bool>>(OnChoiceChanged);
        }

        /// <summary>Updates the visual selection without sending events from each child.</summary>
        private void ApplySelection()
        {
            bool selected = false;
            List<ElRadio> choices = this.Query<ElRadio>().ToList();

            if (!_selectionAssigned)
            {
                ElRadio initial = choices.FirstOrDefault(radio => radio.value && radio.GetFirstAncestorOfType<ElRadioGroup>() == this);
                _selectedValue = initial != null ? GetChoiceValue(initial) : null;
            }

            foreach (ElRadio radio in choices)
            {
                if (radio.GetFirstAncestorOfType<ElRadioGroup>() == this)
                {
                    bool matches = !selected && _selectedValue != null && GetChoiceValue(radio) == _selectedValue;
                    radio.SetValueWithoutNotify(matches);
                    selected |= matches;
                }
            }
        }

        /// <summary>Reports the active value when a nested radio button becomes selected.</summary>
        private void OnChoiceChanged(ChangeEvent<bool> change)
        {
            if (change.target is ElRadio radio && radio.GetFirstAncestorOfType<ElRadioGroup>() == this)
            {
                change.StopPropagation();

                if (change.newValue && GetChoiceValue(radio) != _selectedValue)
                {
                    SelectedValue = GetChoiceValue(radio);
                    SelectionChanged?.Invoke(_selectedValue);
                }
            }
        }

        /// <summary>Uses the displayed text when no distinct radio value is supplied.</summary>
        private static string GetChoiceValue(ElRadio radio)
        {
            return radio.OptionValue ?? radio.text;
        }
    }

    /// <summary>Displays a binary setting as a native toggle switch.</summary>
    [UxmlElement]
    public partial class ElSwitch : Toggle
    {
        private string _activeText;
        private string _inactiveText;

        /// <summary>Gets or sets the title displayed when the switch is on.</summary>
        [UxmlAttribute]
        public string ActiveText
        {
            get => _activeText;
            set
            {
                _activeText = value;
                RefreshText();
            }
        }

        /// <summary>Gets or sets the title displayed when the switch is off.</summary>
        [UxmlAttribute]
        public string InactiveText
        {
            get => _inactiveText;
            set
            {
                _inactiveText = value;
                RefreshText();
            }
        }

        /// <summary>Creates an off switch.</summary>
        public ElSwitch()
        {
            AddToClassList("el-switch");
            var knob = new VisualElement { pickingMode = PickingMode.Ignore };
            knob.AddToClassList("el-switch__knob");
            this.Q<VisualElement>(className: checkmarkUssClassName).Add(knob);
        }

        /// <inheritdoc />
        public override void SetValueWithoutNotify(bool newValue)
        {
            base.SetValueWithoutNotify(newValue);
            RefreshText();
        }

        /// <summary>Updates the state label based on the native boolean value.</summary>
        private void RefreshText()
        {
            text = (value ? _activeText : _inactiveText) ?? string.Empty;
        }
    }

    /// <summary>Provides a native slider with an optional increment between valid values.</summary>
    [UxmlElement]
    public partial class ElSlider : Slider
    {
        private float _step;

        /// <inheritdoc />
        public override float value
        {
            get => base.value;
            set => base.value = Normalize(value);
        }

        /// <summary>Gets or sets the interval between values. Zero allows continuous motion.</summary>
        [UxmlAttribute]
        public float Step
        {
            get => _step;
            set
            {
                _step = float.IsFinite(value) ? Math.Max(value, 0f) : 0f;
                SetValueWithoutNotify(this.value);
            }
        }

        /// <summary>Creates a zero-to-one-hundred slider.</summary>
        public ElSlider() : base(0f, 100f)
        {
            AddToClassList("el-slider");
        }

        /// <inheritdoc />
        public override void SetValueWithoutNotify(float newValue)
        {
            base.SetValueWithoutNotify(Normalize(newValue));
        }

        /// <summary>Constrains a value to the slider's bounds and step.</summary>
        private float Normalize(float newValue)
        {
            float lower = Math.Min(lowValue, highValue);
            float upper = Math.Max(lowValue, highValue);

            if (_step > 0f && newValue < upper)
            {
                newValue = lower + MathF.Round((newValue - lower) / _step, MidpointRounding.AwayFromZero) * _step;
            }

            return float.IsNaN(newValue) ? lower : Math.Clamp(newValue, lower, upper);
        }
    }

    /// <summary>Lets the user select an integer rating using native star buttons.</summary>
    [UxmlElement]
    public partial class ElRate : BindableElement, INotifyValueChanged<int>
    {
        private readonly List<Button> _stars = new List<Button>();
        private int _value;
        private int _maximum;
        private bool _readOnly;

        /// <summary>Gets or sets the selected rating.</summary>
        [UxmlAttribute]
        public int value
        {
            get => _value;
            set
            {
                int previous = _value;
                SetValueWithoutNotify(value);

                if (panel != null && previous != _value)
                {
                    using var change = ChangeEvent<int>.GetPooled(previous, _value);
                    change.target = this;
                    SendEvent(change);
                }
            }
        }

        /// <summary>Gets or sets the maximum number of selectable stars.</summary>
        [UxmlAttribute]
        public int Maximum
        {
            get => _maximum;
            set
            {
                _maximum = Math.Clamp(value, 1, 20);
                RebuildStars();
                this.value = _value;
            }
        }

        /// <summary>Gets or sets whether clicking the current rating clears it.</summary>
        [UxmlAttribute]
        public bool Clearable { get; set; }

        /// <summary>Gets or sets whether the control displays a rating without editing.</summary>
        [UxmlAttribute]
        public bool ReadOnly
        {
            get => _readOnly;
            set
            {
                _readOnly = value;

                foreach (Button star in _stars)
                {
                    star.SetEnabled(!value);
                }
            }
        }

        /// <summary>Creates a five-star rating.</summary>
        public ElRate()
        {
            AddToClassList("el-rate");
            Maximum = 5;
            RegisterCallback<PointerLeaveEvent>(_ => RefreshStars(_value));
        }

        /// <inheritdoc />
        public void SetValueWithoutNotify(int newValue)
        {
            _value = Math.Clamp(newValue, 0, _maximum);
            RefreshStars(_value);
        }

        /// <summary>Creates keyboard-operable buttons for each rating level.</summary>
        private void RebuildStars()
        {
            _stars.Clear();
            Clear();

            for (int index = 1; index <= _maximum; index++)
            {
                int rating = index;
                var star = new Button(() => value = Clearable && value == rating ? 0 : rating)
                {
                    tooltip = $"Rate {rating} of {_maximum}"
                };
                star.AddToClassList("el-rate__star");
                star.SetEnabled(!_readOnly);
                star.RegisterCallback<PointerEnterEvent>(_ =>
                {
                    if (!_readOnly)
                    {
                        RefreshStars(rating);
                    }
                });
                _stars.Add(star);
                hierarchy.Add(star);
            }
        }

        /// <summary>Renders the active or previewed stars.</summary>
        private void RefreshStars(int shown)
        {
            for (int index = 0; index < _stars.Count; index++)
            {
                bool filled = index < shown;
                Button star = _stars[index];
                star.text = filled ? "★" : "☆";
                star.EnableInClassList("el-rate__star--filled", filled);
            }
        }
    }
}
