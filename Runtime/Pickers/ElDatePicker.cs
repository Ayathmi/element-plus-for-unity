using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Edits dates, periods, or ranges with a text input and a calendar popup.</summary>
    [UxmlElement]
    public partial class ElDatePicker : BaseField<IReadOnlyList<DateTime>>
    {
        private readonly TextField _input;
        private readonly Button _clear;
        private readonly Button _open;
        private readonly ElDatePickerPanel _calendar;
        private readonly VisualElement _editor;
        private readonly VisualElement _times;
        private readonly VisualElement _shortcuts;
        private readonly PickerPopup _popup = new();
        private string _dateFormat;
        private bool _clearable = true;

        /// <summary>Reports whether the calendar popup is visible.</summary>
        public event Action<bool> ExpandedChanged;

        /// <summary>Gets the reusable calendar, including bounds, disabled dates and culture.</summary>
        public ElDatePickerPanel Calendar => _calendar;

        /// <summary>Gets or sets the picker mode and resets the current selection when the mode changes.</summary>
        [UxmlAttribute]
        public ElementDateMode SelectionMode
        {
            get => _calendar.SelectionMode;
            set
            {
                if (_calendar.SelectionMode == value)
                {
                    return;
                }

                ClosePicker();
                _calendar.SelectionMode = value;
                SetValueWithoutNotify(Array.Empty<DateTime>());
            }
        }

        /// <summary>Gets or sets the .NET date format for display and typed input.</summary>
        [UxmlAttribute]
        public string DateFormat
        {
            get => _dateFormat;
            set
            {
                _dateFormat = value;
                RefreshText();
            }
        }

        /// <summary>Gets or sets whether the keyboard can edit the text value.</summary>
        [UxmlAttribute]
        public bool Editable
        {
            get => !_input.isReadOnly;
            set => _input.isReadOnly = !value;
        }

        /// <summary>Gets or sets whether the clear action is available.</summary>
        [UxmlAttribute]
        public bool Clearable
        {
            get => _clearable;
            set
            {
                _clearable = value;
                RefreshText();
            }
        }

        /// <summary>Gets or sets whether a single calendar is shown for ranges.</summary>
        [UxmlAttribute]
        public bool SinglePanel
        {
            get => _calendar.SinglePanel;
            set => _calendar.SinglePanel = value;
        }

        /// <summary>Gets or sets whether week numbers are shown in the popup.</summary>
        [UxmlAttribute]
        public bool ShowWeekNumber
        {
            get => _calendar.ShowWeekNumber;
            set => _calendar.ShowWeekNumber = value;
        }

        /// <summary>Gets or sets whether the popup waits for confirmation on single-date selection.</summary>
        [UxmlAttribute]
        public bool ConfirmSingleSelection { get; set; }

        /// <summary>Gets whether the popup is open.</summary>
        public bool IsOpen => _popup.IsOpen;

        /// <summary>Creates a date field and its standalone calendar panel.</summary>
        public ElDatePicker() : this(new VisualElement())
        {
        }

        private ElDatePicker(VisualElement input) : base(null, input)
        {
            AddToClassList("el-picker");
            input.AddToClassList("el-picker__row");
            _input = new TextField { isDelayed = true };
            _input.AddToClassList("el-picker__input");
            _input.RegisterValueChangedCallback(OnTextChanged);
            _open = new Button(TogglePicker) { text = "▦", tooltip = "Choose date" };
            _clear = new Button(ClearSelection) { text = "×", tooltip = "Clear date" };
            input.Add(_input);
            input.Add(_open);
            input.Add(_clear);

            _editor = new VisualElement();
            _shortcuts = new VisualElement();
            _shortcuts.AddToClassList("el-picker__row");
            _editor.Add(_shortcuts);
            _calendar = new ElDatePickerPanel();
            _calendar.SelectionCompleted += OnSelectionCompleted;
            _editor.Add(_calendar);
            _times = new VisualElement();
            _times.AddToClassList("el-picker__row");
            _editor.Add(_times);
            var actions = new VisualElement();
            actions.AddToClassList("el-picker__actions");
            actions.Add(new Button(ClosePicker) { text = "Cancel" });
            actions.Add(new Button(ConfirmSelection) { text = "OK" });
            _editor.Add(actions);
            _popup.Closed += () => ExpandedChanged?.Invoke(false);
            SetValueWithoutNotify(Array.Empty<DateTime>());
        }

        /// <summary>Adds a named shortcut evaluated when chosen.</summary>
        public void AddShortcut(string label, Func<IReadOnlyList<DateTime>> getSelection)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(label);
            ArgumentNullException.ThrowIfNull(getSelection);
            _shortcuts.Add(new Button(() =>
            {
                if (_calendar.TrySetSelection(getSelection()))
                {
                    OnSelectionCompleted();
                }
            }) { text = label });
        }

        /// <summary>Updates both the popup limits and the validity of the committed selection.</summary>
        public void SetDateBounds(DateTime? minimum, DateTime? maximum)
        {
            ClosePicker();
            _calendar.SetValueWithoutNotify(value);
            _calendar.SetDateBounds(minimum, maximum);
            Commit(_calendar.value);
        }

        /// <summary>Shows the popup and prepares a draft based on the committed value.</summary>
        public bool OpenPicker()
        {
            if (_popup.IsOpen)
            {
                return true;
            }

            _calendar.SetValueWithoutNotify(value);
            if (value.Count > 0)
            {
                _calendar.NavigateTo(value[0]);
            }

            RefreshTimes();
            if (!_popup.Show(this, _editor, _calendar))
            {
                return false;
            }

            ExpandedChanged?.Invoke(true);
            return true;
        }

        /// <summary>Dismisses the popup without committing its draft.</summary>
        public void ClosePicker()
        {
            _popup.Close(true);
        }

        /// <summary>Clears the committed value and dismisses the popup.</summary>
        public void ClearSelection()
        {
            Commit(Array.Empty<DateTime>());
            ClosePicker();
        }

        /// <inheritdoc />
        public override void SetValueWithoutNotify(IReadOnlyList<DateTime> newValue)
        {
            if (_calendar == null)
            {
                base.SetValueWithoutNotify(newValue);
                return;
            }

            _calendar.SetValueWithoutNotify(newValue);
            base.SetValueWithoutNotify(_calendar.value);
            RefreshText();
        }

        private void TogglePicker()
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

        private void OnSelectionCompleted()
        {
            RefreshTimes();
            if (!ConfirmSingleSelection && !CalendarGrid.HasTime(SelectionMode) && !CalendarGrid.IsMultiple(SelectionMode))
            {
                ConfirmSelection();
            }
        }

        private string EffectiveFormat()
        {
            if (!string.IsNullOrWhiteSpace(_dateFormat))
            {
                return _dateFormat;
            }

            return CalendarGrid.Period(SelectionMode) switch
            {
                CalendarGrid.Unit.Year => "yyyy",
                CalendarGrid.Unit.Month => "yyyy-MM",
                _ => CalendarGrid.HasTime(SelectionMode) ? "yyyy-MM-dd HH:mm:ss" : "yyyy-MM-dd"
            };
        }

        private void OnTextChanged(ChangeEvent<string> change)
        {
            if (change.target != _input)
            {
                return;
            }

            change.StopPropagation();
            if (string.IsNullOrWhiteSpace(change.newValue))
            {
                ClearSelection();
                return;
            }

            var separator = CalendarGrid.IsRange(SelectionMode) ? " – " : ", ";
            var parts = change.newValue.Split(separator, StringSplitOptions.TrimEntries);
            var parsed = new List<DateTime>(parts.Length);
            foreach (var part in parts)
            {
                if (!TryParseValue(part, out var date))
                {
                    EnableInClassList("el-picker--invalid", true);
                    return;
                }

                parsed.Add(date);
            }

            if (_calendar.TrySetSelection(parsed))
            {
                ConfirmSelection();
                return;
            }

            EnableInClassList("el-picker--invalid", true);
        }

        private bool TryParseValue(string text, out DateTime date)
        {
            if (string.IsNullOrWhiteSpace(_dateFormat) && CalendarGrid.Period(SelectionMode) == CalendarGrid.Unit.Quarter)
            {
                if (text.Length == 7 && text[4] == '-' && (text[5] == 'Q' || text[5] == 'q') &&
                    text[6] is >= '1' and <= '4' &&
                    int.TryParse(text.AsSpan(0, 4), NumberStyles.None, CultureInfo.InvariantCulture, out int year) && year > 0)
                {
                    date = new DateTime(year, (text[6] - '1') * 3 + 1, 1);
                    return true;
                }

                date = default;
                return false;
            }

            return DateTime.TryParseExact(text, EffectiveFormat(), _calendar.Culture, DateTimeStyles.None, out date);
        }

        private string FormatValue(DateTime date)
        {
            if (string.IsNullOrWhiteSpace(_dateFormat) && CalendarGrid.Period(SelectionMode) == CalendarGrid.Unit.Quarter)
            {
                return FormattableString.Invariant($"{date.Year:0000}-Q{1 + (date.Month - 1) / 3}");
            }

            return date.ToString(EffectiveFormat(), _calendar.Culture);
        }

        private void RefreshText()
        {
            if (_input == null)
            {
                return;
            }

            var separator = CalendarGrid.IsRange(SelectionMode) ? " – " : ", ";
            _input.SetValueWithoutNotify(string.Join(separator, value.Select(FormatValue)));
            _clear.style.display = _clearable && value.Count != 0 ? DisplayStyle.Flex : DisplayStyle.None;
            EnableInClassList("el-picker--invalid", false);
        }

        private void RefreshTimes()
        {
            _times.Clear();
            if (!CalendarGrid.HasTime(SelectionMode))
            {
                return;
            }

            for (int index = 0; index < _calendar.value.Count; index++)
            {
                int endpoint = index;
                var time = new ElTimePicker { Format = @"hh\:mm\:ss" };
                time.SetValueWithoutNotify(new[] { _calendar.value[endpoint].TimeOfDay });
                time.RegisterValueChangedCallback(change =>
                {
                    if (change.target == time && change.newValue.Count == 1 && !_calendar.TrySetTime(endpoint, change.newValue[0]))
                    {
                        time.SetValueWithoutNotify(new[] { _calendar.value[endpoint].TimeOfDay });
                    }
                });
                _times.Add(time);
            }
        }

        private void ConfirmSelection()
        {
            if (_calendar.HasPendingRange)
            {
                return;
            }

            Commit(_calendar.value);
            ClosePicker();
        }

        private void Commit(IReadOnlyList<DateTime> dates)
        {
            if (!value.SequenceEqual(dates))
            {
                value = dates;
            }
            else
            {
                RefreshText();
            }
        }
    }
}
