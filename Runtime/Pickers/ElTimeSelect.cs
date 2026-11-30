using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Offers a fixed-step list of selectable times with optional inclusive lower and upper limits.</summary>
    [UxmlElement]
    public partial class ElTimeSelect : BaseField<TimeSpan?>
    {
        private readonly PopupField<TimeSpan?> _select;
        private readonly Button _clear;
        private TimeSpan _start = TimeSpan.FromHours(9);
        private TimeSpan _end = TimeSpan.FromHours(18);
        private TimeSpan _step = TimeSpan.FromMinutes(30);
        private TimeSpan? _minimum;
        private TimeSpan? _maximum;
        private bool _clearable = true;
        private bool _includeEnd;
        private string _format = @"hh\:mm";

        /// <summary>Gets or sets the first list time in hour and minute notation.</summary>
        [UxmlAttribute]
        public string Start
        {
            get => FormatTime(_start);
            set
            {
                _start = ParseTime(value);
                RefreshChoices();
            }
        }

        /// <summary>Gets or sets the last list time in hour and minute notation.</summary>
        [UxmlAttribute]
        public string End
        {
            get => FormatTime(_end);
            set
            {
                _end = ParseTime(value);
                RefreshChoices();
            }
        }

        /// <summary>Gets or sets the nonzero increment in hour and minute notation.</summary>
        [UxmlAttribute]
        public string Step
        {
            get => FormatTime(_step);
            set
            {
                var step = ParseTime(value);
                if (step < TimeSpan.FromMinutes(1))
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }

                _step = step;
                RefreshChoices();
            }
        }

        /// <summary>Gets or sets whether the end is included even when it is not on the step grid.</summary>
        [UxmlAttribute]
        public bool IncludeEnd
        {
            get => _includeEnd;
            set
            {
                _includeEnd = value;
                RefreshChoices();
            }
        }

        /// <summary>Gets or sets whether a selected time can be cleared.</summary>
        [UxmlAttribute]
        public bool Clearable
        {
            get => _clearable;
            set
            {
                _clearable = value;
                RefreshClear();
            }
        }

        /// <summary>Gets or sets the .NET TimeSpan display format.</summary>
        [UxmlAttribute]
        public string Format
        {
            get => _format;
            set
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(value);
                _ = TimeSpan.Zero.ToString(value, CultureInfo.InvariantCulture);
                _format = value;
                RefreshChoices();
            }
        }

        /// <summary>Gets a read-only snapshot of the available time slots.</summary>
        public IReadOnlyList<TimeSpan?> Choices => _select.choices.AsReadOnly();

        /// <summary>Creates a fixed-step selector with native popup keyboard navigation.</summary>
        public ElTimeSelect() : this(new VisualElement())
        {
        }

        private ElTimeSelect(VisualElement input) : base(null, input)
        {
            AddToClassList("el-picker");
            input.AddToClassList("el-picker__row");
            _select = new PopupField<TimeSpan?>();
            _select.AddToClassList("el-picker__input");
            _select.formatListItemCallback = Display;
            _select.formatSelectedValueCallback = Display;
            _select.RegisterValueChangedCallback(change =>
            {
                if (change.target == _select)
                {
                    change.StopPropagation();
                    value = change.newValue;
                }
            });
            _clear = new Button(() => value = null) { text = "×", tooltip = "Clear time" };
            input.Add(_select);
            input.Add(_clear);
            RefreshChoices();
        }

        /// <summary>Applies optional inclusive bounds to the step list.</summary>
        public void SetTimeBounds(TimeSpan? minimum, TimeSpan? maximum)
        {
            if (minimum.HasValue && !IsClock(minimum.Value) || maximum.HasValue && !IsClock(maximum.Value) || minimum > maximum)
            {
                throw new ArgumentException("Time bounds must be ordered and contained within one day.");
            }

            _minimum = minimum;
            _maximum = maximum;
            RefreshChoices();
        }

        /// <inheritdoc />
        public override void SetValueWithoutNotify(TimeSpan? newValue)
        {
            if (newValue.HasValue && _select != null && !_select.choices.Contains(newValue))
            {
                throw new ArgumentOutOfRangeException(nameof(newValue));
            }

            base.SetValueWithoutNotify(newValue);
            _select?.SetValueWithoutNotify(newValue);
            RefreshClear();
        }

        private static bool IsClock(TimeSpan time)
        {
            return time >= TimeSpan.Zero && time < TimeSpan.FromDays(1);
        }

        private static string FormatTime(TimeSpan time)
        {
            return time.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
        }

        private static TimeSpan ParseTime(string text)
        {
            return TimeSpan.ParseExact(text, @"hh\:mm", CultureInfo.InvariantCulture);
        }

        private string Display(TimeSpan? time)
        {
            return time?.ToString(_format, CultureInfo.InvariantCulture) ?? "Choose time";
        }

        private bool InBounds(TimeSpan time)
        {
            return (!_minimum.HasValue || time >= _minimum.Value) && (!_maximum.HasValue || time <= _maximum.Value);
        }

        private void RefreshChoices()
        {
            var choices = new List<TimeSpan?>();
            for (var time = _start; time <= _end; time += _step)
            {
                if (InBounds(time))
                {
                    choices.Add(time);
                }
            }

            if (_includeEnd && _end >= _start && InBounds(_end) && !choices.Contains(_end))
            {
                choices.Add(_end);
            }

            _select.choices = choices;
            if (value.HasValue && !choices.Contains(value))
            {
                value = null;
            }
            else
            {
                _select.SetValueWithoutNotify(value);
            }

            _select.SetEnabled(choices.Count > 0);
            RefreshClear();
        }

        private void RefreshClear()
        {
            if (_clear != null)
            {
                _clear.style.display = _clearable && value.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }
    }
}
