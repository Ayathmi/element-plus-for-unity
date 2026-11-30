using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Displays a localized calendar with single, multiple, and range selection.</summary>
    [UxmlElement]
    public partial class ElDatePickerPanel : BaseField<IReadOnlyList<DateTime>>
    {
        private readonly VisualElement _layout;
        private readonly VisualElement _pages;
        private readonly VisualElement _footer;
        private readonly Label _heading;
        private readonly Button _previous;
        private readonly Button _next;
        private readonly DropdownField _monthChoice;
        private readonly DropdownField _yearChoice;
        private readonly List<Button> _cells = new();
        private CultureInfo _culture = CultureInfo.CurrentCulture;
        private DateTime _visibleDate = DateTime.Today;
        private DateTime _minDate = DateTime.MinValue.Date;
        private DateTime _maxDate = DateTime.MaxValue.Date;
        private DateTime? _pendingRangeStart;
        private DayOfWeek? _firstDayOfWeek;
        private Func<DateTime, bool> _disabledDate;
        private Func<ElementCalendarCell, VisualElement> _renderDay;
        private ElementDateMode _selectionMode;
        private ElementCalendarNavigation _navigation;
        private bool _showWeekNumber;
        private bool _singlePanel;
        private bool _showToday;

        /// <summary>Reports a completed selection, including a replacement with the same value.</summary>
        public event Action SelectionCompleted;

        /// <summary>Reports changes to the period visible on the left.</summary>
        public event Action<DateTime> VisibleDateChanged;

        /// <summary>Gets or sets the active selection mode.</summary>
        [UxmlAttribute]
        public ElementDateMode SelectionMode
        {
            get => _selectionMode;
            set
            {
                if (_selectionMode == value)
                {
                    return;
                }

                _selectionMode = value;
                SetValueWithoutNotify(Array.Empty<DateTime>());
            }
        }

        /// <summary>Gets or sets the culture used for day and month labels and week numbers.</summary>
        public CultureInfo Culture
        {
            get => _culture;
            set
            {
                _culture = value ?? throw new ArgumentNullException(nameof(value));
                Refresh();
            }
        }

        /// <summary>Gets or sets a week-start override. Null uses the active culture.</summary>
        public DayOfWeek? FirstDayOfWeek
        {
            get => _firstDayOfWeek;
            set
            {
                _firstDayOfWeek = value;
                Refresh();
            }
        }

        /// <summary>Gets or sets whether to display a localized week number beside each week.</summary>
        [UxmlAttribute]
        public bool ShowWeekNumber
        {
            get => _showWeekNumber;
            set
            {
                _showWeekNumber = value;
                Refresh();
            }
        }

        /// <summary>Gets or sets whether only one period is shown in range modes.</summary>
        [UxmlAttribute]
        public bool SinglePanel
        {
            get => _singlePanel;
            set
            {
                _singlePanel = value;
                Refresh();
            }
        }

        /// <summary>Gets or sets whether the panel includes a shortcut to today.</summary>
        [UxmlAttribute]
        public bool ShowToday
        {
            get => _showToday;
            set
            {
                _showToday = value;
                _footer.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        /// <summary>Gets or sets calendar navigation with buttons or year and month choices.</summary>
        [UxmlAttribute]
        public ElementCalendarNavigation Navigation
        {
            get => _navigation;
            set
            {
                _navigation = value;
                Refresh();
            }
        }

        /// <summary>Gets the anchor date of the visible period.</summary>
        public DateTime VisibleDate => _visibleDate;

        /// <summary>Gets whether a range selection is waiting for its second endpoint.</summary>
        public bool HasPendingRange => _pendingRangeStart.HasValue;

        /// <summary>Gets or sets a predicate that disables individual calendar days.</summary>
        public Func<DateTime, bool> DisabledDate
        {
            get => _disabledDate;
            set
            {
                _disabledDate = value;
                Refresh();
            }
        }

        /// <summary>Gets or sets the renderer for day cells, such as event or deadline indicators.</summary>
        public Func<ElementCalendarCell, VisualElement> RenderDay
        {
            get => _renderDay;
            set
            {
                _renderDay = value;
                Refresh();
            }
        }

        /// <summary>Gets or sets the time assigned to a newly selected first endpoint in time modes.</summary>
        public TimeSpan DefaultStartTime { get; set; }

        /// <summary>Gets or sets the time assigned to a newly selected second endpoint in time modes.</summary>
        public TimeSpan DefaultEndTime { get; set; }

        private DayOfWeek WeekStart => _firstDayOfWeek ?? _culture.DateTimeFormat.FirstDayOfWeek;
        private CalendarGrid.Unit Period => CalendarGrid.Period(_selectionMode);

        /// <summary>Creates a calendar panel usable on its own or in a picker popup.</summary>
        public ElDatePickerPanel() : this(new VisualElement())
        {
        }

        private ElDatePickerPanel(VisualElement input) : base(null, input)
        {
            _layout = input;
            AddToClassList("el-date-panel");
            _layout.AddToClassList("el-date-panel__content");
            var navigation = new VisualElement();
            navigation.AddToClassList("el-picker__row");
            navigation.AddToClassList("el-calendar__navigation");
            _previous = new Button(() => MovePeriod(-1)) { text = "‹", tooltip = "Previous period" };
            _next = new Button(() => MovePeriod(1)) { text = "›", tooltip = "Next period" };
            _heading = new Label { pickingMode = PickingMode.Ignore };
            _heading.AddToClassList("el-calendar__heading");
            _yearChoice = new DropdownField();
            _monthChoice = new DropdownField();
            _yearChoice.RegisterValueChangedCallback(_ => SelectHeader());
            _monthChoice.RegisterValueChangedCallback(_ => SelectHeader());
            navigation.Add(_previous);
            navigation.Add(_heading);
            navigation.Add(_yearChoice);
            navigation.Add(_monthChoice);
            navigation.Add(_next);
            _layout.Add(navigation);

            _pages = new VisualElement();
            _pages.AddToClassList("el-calendar__pages");
            _layout.Add(_pages);
            _footer = new VisualElement();
            _footer.AddToClassList("el-picker__row");
            _footer.Add(new Button(() => NavigateTo(DateTime.Today)) { text = "Today" });
            _layout.Add(_footer);
            _layout.RegisterCallback<KeyDownEvent>(OnKeyDown);
            ShowToday = false;
            SetValueWithoutNotify(Array.Empty<DateTime>());
        }

        /// <summary>Restricts selectable days and navigable months to the given inclusive bounds.</summary>
        public void SetDateBounds(DateTime? minimum, DateTime? maximum)
        {
            var min = minimum?.Date ?? DateTime.MinValue.Date;
            var max = maximum?.Date ?? DateTime.MaxValue.Date;
            if (min > max)
            {
                throw new ArgumentException("The minimum date must not be later than the maximum date.");
            }

            _minDate = min;
            _maxDate = max;
            if (!TryNormalize(value, out _))
            {
                value = Array.Empty<DateTime>();
            }

            NavigateTo(_visibleDate);
        }

        /// <summary>Changes the viewed period without changing the selection.</summary>
        public void NavigateTo(DateTime date)
        {
            var previous = _visibleDate;
            _visibleDate = date.Date;
            if (_visibleDate < _minDate)
            {
                _visibleDate = _minDate;
            }
            else if (_visibleDate > _maxDate)
            {
                _visibleDate = _maxDate;
            }

            Refresh();
            if (previous != _visibleDate)
            {
                VisibleDateChanged?.Invoke(_visibleDate);
            }
        }

        /// <summary>Applies a click-style selection using the current mode and date constraints.</summary>
        public bool TrySelect(DateTime date)
        {
            var period = Period;
            var start = CalendarGrid.Start(date, period, WeekStart);
            if (!IsAvailable(start, period))
            {
                return false;
            }

            if (CalendarGrid.IsRange(_selectionMode))
            {
                if (!_pendingRangeStart.HasValue)
                {
                    _pendingRangeStart = start;
                    Refresh();
                    return true;
                }

                var from = start < _pendingRangeStart.Value ? start : _pendingRangeStart.Value;
                var to = start > _pendingRangeStart.Value ? start : _pendingRangeStart.Value;
                if (CalendarGrid.HasTime(_selectionMode))
                {
                    from = WithTime(from, DefaultStartTime);
                    to = WithTime(to, DefaultEndTime);
                }

                return ApplySelection(new[] { from, to });
            }

            if (CalendarGrid.IsMultiple(_selectionMode))
            {
                return ApplySelection(value.Contains(start)
                    ? value.Where(item => item != start).ToArray()
                    : value.Append(start).ToArray());
            }

            var selected = CalendarGrid.HasTime(_selectionMode) ? WithTime(start, DefaultStartTime) : start;
            return ApplySelection(new[] { selected });
        }

        /// <summary>Updates the chosen time of a date-time endpoint if it preserves an ordered range.</summary>
        public bool TrySetTime(int endpoint, TimeSpan time)
        {
            if (!CalendarGrid.HasTime(_selectionMode) || endpoint < 0 || endpoint >= value.Count)
            {
                return false;
            }

            var prior = value.ToArray();
            prior[endpoint] = WithTime(prior[endpoint], time);
            if (prior.Length == 2 && prior[0] > prior[1])
            {
                return false;
            }

            SetSelection(prior);
            return true;
        }

        /// <summary>Replaces the selection if all dates satisfy this panel's mode and bounds.</summary>
        public bool TrySetSelection(IReadOnlyList<DateTime> dates)
        {
            if (!TryNormalize(dates, out var normalized))
            {
                return false;
            }

            SetSelection(normalized);
            return true;
        }

        /// <summary>Clears the selection and any pending range endpoint.</summary>
        public void ClearSelection()
        {
            SetSelection(Array.Empty<DateTime>());
        }

        /// <inheritdoc />
        public override void SetValueWithoutNotify(IReadOnlyList<DateTime> newValue)
        {
            if (!TryNormalize(newValue, out var normalized))
            {
                throw new ArgumentException("The date selection does not match the mode or allowed dates.", nameof(newValue));
            }

            _pendingRangeStart = null;
            base.SetValueWithoutNotify(normalized);
            Refresh();
        }

        private static TimeSpan CheckTime(TimeSpan time)
        {
            if (time < TimeSpan.Zero || time >= TimeSpan.FromDays(1))
            {
                throw new ArgumentOutOfRangeException(nameof(time));
            }

            return time;
        }

        private static DateTime WithTime(DateTime date, TimeSpan time)
        {
            return date.Date.Add(CheckTime(time));
        }

        private bool ApplySelection(IReadOnlyList<DateTime> dates)
        {
            if (!TrySetSelection(dates))
            {
                return false;
            }

            SelectionCompleted?.Invoke();
            return true;
        }

        private void SetSelection(IReadOnlyList<DateTime> dates)
        {
            _pendingRangeStart = null;
            if (value.SequenceEqual(dates))
            {
                Refresh();
                return;
            }

            value = dates;
        }

        private bool TryNormalize(IReadOnlyList<DateTime> dates, out IReadOnlyList<DateTime> normalized)
        {
            normalized = Array.Empty<DateTime>();
            if (dates == null || dates.Count == 0)
            {
                return true;
            }

            if (CalendarGrid.IsRange(_selectionMode) ? dates.Count != 2 : !CalendarGrid.IsMultiple(_selectionMode) && dates.Count != 1)
            {
                return false;
            }

            var result = new List<DateTime>(dates.Count);
            foreach (var date in dates)
            {
                var start = CalendarGrid.Start(date, Period, WeekStart);
                if (!IsAvailable(start, Period))
                {
                    return false;
                }

                result.Add(CalendarGrid.HasTime(_selectionMode) ? start.Add(date.TimeOfDay) : start);
            }

            result.Sort();
            if (CalendarGrid.IsMultiple(_selectionMode))
            {
                result = result.Distinct().ToList();
            }

            normalized = Array.AsReadOnly(result.ToArray());
            return true;
        }

        private bool IsAvailable(DateTime start, CalendarGrid.Unit unit)
        {
            var end = CalendarGrid.End(start, unit);
            if (end < _minDate || start > _maxDate)
            {
                return false;
            }

            if (_disabledDate == null)
            {
                return true;
            }

            var low = start > _minDate ? start : _minDate;
            var high = end < _maxDate ? end : _maxDate;
            for (var ticks = low.Ticks; ticks <= high.Ticks; ticks += TimeSpan.TicksPerDay)
            {
                if (!_disabledDate(new DateTime(ticks)))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsSelected(DateTime start)
        {
            if (_pendingRangeStart == start)
            {
                return true;
            }

            if (CalendarGrid.IsRange(_selectionMode) && value.Count == 2)
            {
                return value[0].Date <= start && start <= value[1].Date;
            }

            return value.Any(date => date.Date == start);
        }

        private int MonthsPerPage()
        {
            return Period switch
            {
                CalendarGrid.Unit.Year => 120,
                CalendarGrid.Unit.Month or CalendarGrid.Unit.Quarter => 12,
                _ => 1
            };
        }

        private DateTime FirstPage()
        {
            return Period switch
            {
                CalendarGrid.Unit.Year => new DateTime(Math.Max(1, _visibleDate.Year / 10 * 10), 1, 1),
                CalendarGrid.Unit.Month or CalendarGrid.Unit.Quarter => new DateTime(_visibleDate.Year, 1, 1),
                _ => new DateTime(_visibleDate.Year, _visibleDate.Month, 1)
            };
        }

        private DateTime? AdjacentPage(int direction)
        {
            var first = FirstPage();
            var months = MonthsPerPage();
            if (Period == CalendarGrid.Unit.Year && direction < 0 && first.Year == 10)
            {
                return new DateTime(1, 1, 1);
            }

            if (Period == CalendarGrid.Unit.Year && direction > 0 && first.Year == 1)
            {
                return new DateTime(10, 1, 1);
            }

            return CalendarGrid.AtMonthOffset(first, direction * months);
        }

        private bool PageAllowed(DateTime? page)
        {
            if (!page.HasValue || page.Value > _maxDate)
            {
                return false;
            }

            var end = CalendarGrid.AtMonthOffset(page.Value, MonthsPerPage());
            return end == null || end.Value > _minDate;
        }

        private void MovePeriod(int direction)
        {
            var page = AdjacentPage(direction);
            if (PageAllowed(page))
            {
                NavigateTo(page.Value);
            }
        }

        private void Refresh()
        {
            if (_pages == null)
            {
                return;
            }

            var first = FirstPage();
            RefreshHeader(first);
            _previous.SetEnabled(PageAllowed(AdjacentPage(-1)));
            _next.SetEnabled(PageAllowed(AdjacentPage(1)));
            _cells.Clear();
            _pages.Clear();
            AddPage(first, false);
            var second = AdjacentPage(1);
            if (CalendarGrid.IsRange(_selectionMode) && !_singlePanel && PageAllowed(second))
            {
                AddPage(second.Value, true);
            }
        }

        private void RefreshHeader(DateTime first)
        {
            _heading.text = FormatPage(first);
            bool dropdowns = _navigation == ElementCalendarNavigation.Select && MonthsPerPage() == 1;
            _heading.style.display = dropdowns ? DisplayStyle.None : DisplayStyle.Flex;
            _yearChoice.style.display = dropdowns ? DisplayStyle.Flex : DisplayStyle.None;
            _monthChoice.style.display = dropdowns ? DisplayStyle.Flex : DisplayStyle.None;
            if (!dropdowns)
            {
                return;
            }

            var firstYear = Math.Max(_minDate.Year, first.Year - 10);
            var lastYear = Math.Min(_maxDate.Year, first.Year + 10);
            _yearChoice.choices = Enumerable.Range(firstYear, lastYear - firstYear + 1)
                .Select(year => year.ToString(CultureInfo.InvariantCulture)).ToList();
            _monthChoice.choices = Enumerable.Range(1, 12).Select(GetMonthName).ToList();
            _yearChoice.SetValueWithoutNotify(first.Year.ToString(CultureInfo.InvariantCulture));
            _monthChoice.SetValueWithoutNotify(GetMonthName(first.Month));
        }

        private void SelectHeader()
        {
            if (int.TryParse(_yearChoice.value, NumberStyles.None, CultureInfo.InvariantCulture, out int year) && _monthChoice.index >= 0)
            {
                NavigateTo(new DateTime(year, _monthChoice.index + 1, 1));
            }
        }

        private string FormatPage(DateTime page)
        {
            if (Period == CalendarGrid.Unit.Year)
            {
                return $"{page.Year}–{Math.Min(page.Year == 1 ? 9 : page.Year + 9, 9999)}";
            }

            return MonthsPerPage() == 1 ? $"{GetMonthName(page.Month)} {page.Year}" : page.Year.ToString(_culture);
        }

        private string GetMonthName(int month)
        {
            return _culture.DateTimeFormat.GetMonthName(month);
        }

        private void AddPage(DateTime month, bool isSecond)
        {
            var grid = new VisualElement();
            grid.AddToClassList("el-calendar__grid");
            if (isSecond)
            {
                grid.AddToClassList("el-calendar__grid--second");
                grid.Add(new Label(FormatPage(month)));
            }

            if (MonthsPerPage() == 1)
            {
                AddDays(grid, month);
            }
            else
            {
                AddPeriods(grid, month);
            }

            _pages.Add(grid);
        }

        private void AddDays(VisualElement grid, DateTime month)
        {
            var titles = NewRow(grid);
            if (_showWeekNumber)
            {
                AddCaption(titles, "#");
            }

            for (int weekday = 0; weekday < 7; weekday++)
            {
                AddCaption(titles, _culture.DateTimeFormat.GetShortestDayName((DayOfWeek)(((int)WeekStart + weekday) % 7)));
            }

            var days = CalendarGrid.Days(month, WeekStart).ToArray();
            for (int week = 0; week < 6; week++)
            {
                var row = NewRow(grid);
                var first = week * 7;
                if (_showWeekNumber)
                {
                    AddCaption(row, days[first].HasValue ? CalendarGrid.WeekNumber(days[first].Value, _culture, WeekStart).ToString(_culture) : string.Empty);
                }

                for (int offset = 0; offset < 7; offset++)
                {
                    var date = days[first + offset];
                    if (!date.HasValue)
                    {
                        AddCaption(row, string.Empty);
                        continue;
                    }

                    AddCell(row, date.Value, date.Value.Day.ToString(_culture), date.Value.Month == month.Month);
                }
            }
        }

        private void AddPeriods(VisualElement grid, DateTime first)
        {
            var yearMode = Period == CalendarGrid.Unit.Year;
            var quarterMode = Period == CalendarGrid.Unit.Quarter;
            var step = yearMode ? 12 : quarterMode ? 3 : 1;
            var count = yearMode ? first.Year == 1 ? 9 : 10 : quarterMode ? 4 : 12;
            var columns = quarterMode ? 2 : 3;
            VisualElement row = null;
            for (int index = 0; index < count; index++)
            {
                if (index % columns == 0)
                {
                    row = NewRow(grid);
                }

                var date = CalendarGrid.AtMonthOffset(first, index * step).Value;
                string title = yearMode ? date.Year.ToString(_culture) : quarterMode ? $"Q{index + 1}" : _culture.DateTimeFormat.GetAbbreviatedMonthName(date.Month);
                AddCell(row, date, title, true);
            }
        }

        private static VisualElement NewRow(VisualElement grid)
        {
            var row = new VisualElement();
            row.AddToClassList("el-calendar__row");
            grid.Add(row);
            return row;
        }

        private static void AddCaption(VisualElement row, string text)
        {
            var label = new Label(text);
            label.AddToClassList("el-calendar__caption");
            row.Add(label);
        }

        private void AddCell(VisualElement row, DateTime date, string title, bool inMonth)
        {
            var key = CalendarGrid.Start(date, Period, WeekStart);
            var active = IsSelected(key);
            var button = new Button(() => OnCellClicked(date)) { text = title, tooltip = date.ToString("D", _culture), userData = date };
            button.AddToClassList("el-calendar__cell");
            button.EnableInClassList("el-calendar__cell--outside", !inMonth);
            button.EnableInClassList("el-calendar__cell--selected", active);
            button.EnableInClassList("el-calendar__cell--today", date == DateTime.Today && MonthsPerPage() == 1);
            button.SetEnabled(IsAvailable(key, Period));
            if (MonthsPerPage() == 1 && _renderDay?.Invoke(new ElementCalendarCell(date, inMonth, active)) is { } custom)
            {
                button.text = string.Empty;
                button.Add(custom);
            }

            row.Add(button);
            _cells.Add(button);
        }

        private void OnCellClicked(DateTime date)
        {
            TrySelect(date);
            FocusCell(date);
        }

        private void OnKeyDown(KeyDownEvent change)
        {
            if (change.target is not Button { userData: DateTime date })
            {
                return;
            }

            var stride = MonthsPerPage() == 1 ? 7 : Period == CalendarGrid.Unit.Quarter ? 2 : 3;
            int offset = change.keyCode switch
            {
                KeyCode.LeftArrow => -1,
                KeyCode.RightArrow => 1,
                KeyCode.UpArrow => -stride,
                KeyCode.DownArrow => stride,
                _ => 0
            };
            if (offset == 0)
            {
                return;
            }

            change.StopPropagation();
            var next = Period switch
            {
                CalendarGrid.Unit.Year => CalendarGrid.AtMonthOffset(date, 12 * offset),
                CalendarGrid.Unit.Quarter => CalendarGrid.AtMonthOffset(date, 3 * offset),
                CalendarGrid.Unit.Month => CalendarGrid.AtMonthOffset(date, offset),
                _ => CalendarGrid.AtDayOffset(date, offset)
            };
            if (next.HasValue && IsAvailable(CalendarGrid.Start(next.Value, Period, WeekStart), Period))
            {
                if (!FocusCell(next.Value))
                {
                    NavigateTo(next.Value);
                    FocusCell(next.Value);
                }
            }
        }

        private bool FocusCell(DateTime date)
        {
            var match = _cells.FirstOrDefault(cell => cell.enabledInHierarchy && Equals(cell.userData, date));
            match?.Focus();
            return match != null;
        }
    }
}
