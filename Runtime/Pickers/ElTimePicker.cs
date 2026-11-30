using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Edits an arbitrary time or an inclusive time-of-day range.</summary>
    [UxmlElement]
    public partial class ElTimePicker : BaseField<IReadOnlyList<TimeSpan>>
    {
        private readonly VisualElement _editor;
        private readonly VisualElement _spinners;
        private readonly TextField _input;
        private readonly Button _clear;
        private readonly Button _confirm;
        private readonly PickerPopup _popup = new();
        private TimeSpinner[] _draft = Array.Empty<TimeSpinner>();
        private string _format = @"hh\:mm\:ss";
        private bool _range;
        private bool _clearable = true;

        /// <summary>Reports whether the editor popup is open.</summary>
        public event Action<bool> ExpandedChanged;

        /// <summary>Gets or sets whether two ordered endpoints are required.</summary>
        [UxmlAttribute]
        public bool Range
        {
            get => _range;
            set
            {
                if (_range == value)
                {
                    return;
                }

                ClosePicker();
                _range = value;
                SetValueWithoutNotify(Array.Empty<TimeSpan>());
            }
        }

        /// <summary>Gets or sets the .NET TimeSpan format for text input and display.</summary>
        [UxmlAttribute]
        public string Format
        {
            get => _format;
            set
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(value);
                _ = TimeSpan.Zero.ToString(value, CultureInfo.InvariantCulture);
                _format = value;
                RefreshText();
            }
        }

        /// <summary>Gets or sets whether clear is available for a nonempty value.</summary>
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

        /// <summary>Gets or sets whether the displayed value can be typed.</summary>
        [UxmlAttribute]
        public bool Editable
        {
            get => !_input.isReadOnly;
            set => _input.isReadOnly = !value;
        }

        /// <summary>Gets or sets whether the popup exposes seconds.</summary>
        [UxmlAttribute]
        public bool ShowSeconds { get; set; } = true;

        /// <summary>Gets or sets a predicate for disabling a time at a given endpoint.</summary>
        public Func<int, TimeSpan, bool> DisabledTime { get; set; }

        /// <summary>Creates a time picker with a typed value and separate draft.</summary>
        public ElTimePicker() : this(new VisualElement())
        {
        }

        private ElTimePicker(VisualElement input) : base(null, input)
        {
            AddToClassList("el-picker");
            input.AddToClassList("el-picker__row");
            _input = new TextField { isDelayed = true };
            _input.AddToClassList("el-picker__input");
            _input.RegisterValueChangedCallback(OnTextChanged);
            input.Add(_input);
            input.Add(new Button(Toggle) { text = "◷", tooltip = "Choose time" });
            _clear = new Button(ClearSelection) { text = "×", tooltip = "Clear time" };
            input.Add(_clear);

            _editor = new VisualElement();
            _spinners = new VisualElement();
            _spinners.AddToClassList("el-time-spinners");
            _editor.Add(_spinners);
            var actions = new VisualElement();
            actions.AddToClassList("el-picker__actions");
            actions.Add(new Button(SetNow) { text = "Now" });
            actions.Add(new Button(ClosePicker) { text = "Cancel" });
            _confirm = new Button(CommitDraft) { text = "OK" };
            actions.Add(_confirm);
            _editor.Add(actions);
            _popup.Closed += () => ExpandedChanged?.Invoke(false);
            SetValueWithoutNotify(Array.Empty<TimeSpan>());
        }

        /// <summary>Opens the popup with the committed endpoints or the current time.</summary>
        public bool OpenPicker()
        {
            if (_popup.IsOpen)
            {
                return true;
            }

            _spinners.Clear();
            _draft = new TimeSpinner[_range ? 2 : 1];
            for (int endpoint = 0; endpoint < _draft.Length; endpoint++)
            {
                TimeSpan time = endpoint < value.Count ? value[endpoint] : DateTime.Now.TimeOfDay;
                if (!ShowSeconds)
                {
                    time = new TimeSpan(time.Hours, time.Minutes, 0);
                }

                var spinner = new TimeSpinner(time, ShowSeconds, ValidateDraft);
                _draft[endpoint] = spinner;
                _spinners.Add(spinner);
            }

            ValidateDraft();
            if (!_popup.Show(this, _editor, _draft[0].FirstField))
            {
                return false;
            }

            ExpandedChanged?.Invoke(true);
            return true;
        }

        /// <summary>Closes the popup and discards unconfirmed endpoint edits.</summary>
        public void ClosePicker()
        {
            _popup.Close(true);
        }

        /// <summary>Removes the committed value.</summary>
        public void ClearSelection()
        {
            Commit(Array.Empty<TimeSpan>());
            ClosePicker();
        }

        /// <summary>Applies valid typed endpoints and reports whether they were accepted.</summary>
        public bool TrySetTimes(IReadOnlyList<TimeSpan> times)
        {
            if (!IsValid(times))
            {
                return false;
            }

            Commit(times ?? Array.Empty<TimeSpan>());
            return true;
        }

        /// <inheritdoc />
        public override void SetValueWithoutNotify(IReadOnlyList<TimeSpan> newValue)
        {
            if (!IsValid(newValue))
            {
                throw new ArgumentException("Time selection is not allowed.", nameof(newValue));
            }

            base.SetValueWithoutNotify(newValue == null ? Array.Empty<TimeSpan>() : Array.AsReadOnly(newValue.ToArray()));
            RefreshText();
        }

        private bool IsValid(IReadOnlyList<TimeSpan> times)
        {
            if (times == null || times.Count == 0)
            {
                return true;
            }

            if (times.Count != (_range ? 2 : 1) || _range && times[0] > times[1])
            {
                return false;
            }

            for (int index = 0; index < times.Count; index++)
            {
                if (times[index] < TimeSpan.Zero || times[index] >= TimeSpan.FromDays(1) || DisabledTime?.Invoke(index, times[index]) == true)
                {
                    return false;
                }
            }

            return true;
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

        private void SetNow()
        {
            TimeSpan now = DateTime.Now.TimeOfDay;
            foreach (var spinner in _draft)
            {
                spinner.SetTime(now);
            }

            ValidateDraft();
        }

        private void ValidateDraft()
        {
            _confirm.SetEnabled(IsValid(_draft.Select(spinner => spinner.Time).ToArray()));
        }

        private void CommitDraft()
        {
            if (TrySetTimes(_draft.Select(spinner => spinner.Time).ToArray()))
            {
                ClosePicker();
            }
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

            var parts = change.newValue.Split(" – ", StringSplitOptions.TrimEntries);
            var times = new TimeSpan[parts.Length];
            for (int index = 0; index < parts.Length; index++)
            {
                if (!TimeSpan.TryParseExact(parts[index], _format, CultureInfo.InvariantCulture, out times[index]))
                {
                    EnableInClassList("el-picker--invalid", true);
                    return;
                }
            }

            EnableInClassList("el-picker--invalid", !TrySetTimes(times));
        }

        private void Commit(IReadOnlyList<TimeSpan> times)
        {
            if (value.SequenceEqual(times))
            {
                RefreshText();
            }
            else
            {
                value = times;
            }
        }

        private void RefreshText()
        {
            if (_input == null)
            {
                return;
            }

            _input.SetValueWithoutNotify(string.Join(" – ", value.Select(time => time.ToString(_format, CultureInfo.InvariantCulture))));
            _clear.style.display = _clearable && value.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            EnableInClassList("el-picker--invalid", false);
        }

        /// <summary>Edits the component parts of a time while keeping each inside clock boundaries.</summary>
        private sealed class TimeSpinner : VisualElement
        {
            private readonly IntegerField _hour;
            private readonly IntegerField _minute;
            private readonly IntegerField _second;

            internal IntegerField FirstField => _hour;
            internal TimeSpan Time => new TimeSpan(_hour.value, _minute.value, _second?.value ?? 0);

            internal TimeSpinner(TimeSpan time, bool showSeconds, Action changed)
            {
                AddToClassList("el-picker__row");
                _hour = AddField("Hour", 24, changed);
                _minute = AddField("Minute", 60, changed);
                if (showSeconds)
                {
                    _second = AddField("Second", 60, changed);
                }

                SetTime(time);
            }

            internal void SetTime(TimeSpan time)
            {
                _hour.SetValueWithoutNotify(time.Hours);
                _minute.SetValueWithoutNotify(time.Minutes);
                _second?.SetValueWithoutNotify(time.Seconds);
            }

            private IntegerField AddField(string title, int cycle, Action changed)
            {
                var field = new IntegerField { isDelayed = true, tooltip = title };
                field.RegisterValueChangedCallback(change =>
                {
                    change.StopPropagation();
                    field.SetValueWithoutNotify(Math.Clamp(change.newValue, 0, cycle - 1));
                    changed();
                });
                var column = new VisualElement();
                column.AddToClassList("el-time-spinner");
                column.Add(new Label(title));
                column.Add(new Button(() => field.value = (field.value + 1) % cycle) { text = "▴", tooltip = $"Increase {title}" });
                column.Add(field);
                column.Add(new Button(() => field.value = (field.value + cycle - 1) % cycle) { text = "▾", tooltip = $"Decrease {title}" });
                Add(column);
                return field;
            }
        }
    }
}
