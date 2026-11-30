using System;
using System.Collections.Generic;
using System.Globalization;

namespace ElementPlus.UI
{
    /// <summary>Defines the calendar period and selection cardinality.</summary>
    public enum ElementDateMode
    {
        Date,
        Dates,
        DateRange,
        DateTime,
        DateTimeRange,
        Week,
        Month,
        Months,
        MonthRange,
        Quarter,
        Quarters,
        QuarterRange,
        Year,
        Years,
        YearRange
    }

    /// <summary>Controls how the visible month and year are navigated.</summary>
    public enum ElementCalendarNavigation
    {
        Buttons,
        Select
    }

    /// <summary>Describes a date cell for a caller-provided renderer.</summary>
    public readonly struct ElementCalendarCell
    {
        /// <summary>Gets the date represented by the cell.</summary>
        public DateTime Date { get; }

        /// <summary>Gets whether the cell belongs to the current displayed month.</summary>
        public bool InCurrentMonth { get; }

        /// <summary>Gets whether the date or its period is selected.</summary>
        public bool Selected { get; }

        internal ElementCalendarCell(DateTime date, bool inCurrentMonth, bool selected)
        {
            Date = date;
            InCurrentMonth = inCurrentMonth;
            Selected = selected;
        }
    }

    /// <summary>Provides Gregorian period arithmetic without relying on the machine's current culture.</summary>
    internal static class CalendarGrid
    {
        internal enum Unit
        {
            Day,
            Week,
            Month,
            Quarter,
            Year
        }

        internal static bool HasTime(ElementDateMode mode)
        {
            return mode is ElementDateMode.DateTime or ElementDateMode.DateTimeRange;
        }

        internal static bool IsRange(ElementDateMode mode)
        {
            return mode is ElementDateMode.DateRange or ElementDateMode.DateTimeRange or ElementDateMode.MonthRange
                or ElementDateMode.QuarterRange or ElementDateMode.YearRange;
        }

        internal static bool IsMultiple(ElementDateMode mode)
        {
            return mode is ElementDateMode.Dates or ElementDateMode.Months or ElementDateMode.Quarters or ElementDateMode.Years;
        }

        internal static Unit Period(ElementDateMode mode)
        {
            return mode switch
            {
                ElementDateMode.Week => Unit.Week,
                ElementDateMode.Month or ElementDateMode.Months or ElementDateMode.MonthRange => Unit.Month,
                ElementDateMode.Quarter or ElementDateMode.Quarters or ElementDateMode.QuarterRange => Unit.Quarter,
                ElementDateMode.Year or ElementDateMode.Years or ElementDateMode.YearRange => Unit.Year,
                _ => Unit.Day
            };
        }

        internal static DateTime Start(DateTime date, Unit unit, DayOfWeek firstDay)
        {
            return unit switch
            {
                Unit.Week => AtDayOffset(date, -((7 + (int)date.DayOfWeek - (int)firstDay) % 7)) ?? DateTime.MinValue,
                Unit.Month => new DateTime(date.Year, date.Month, 1),
                Unit.Quarter => new DateTime(date.Year, 1 + (date.Month - 1) / 3 * 3, 1),
                Unit.Year => new DateTime(date.Year, 1, 1),
                _ => date.Date
            };
        }

        internal static DateTime End(DateTime start, Unit unit)
        {
            if (unit == Unit.Week)
            {
                return AtDayOffset(start, 6) ?? DateTime.MaxValue.Date;
            }

            int month = unit switch
            {
                Unit.Quarter => start.Month + 2,
                Unit.Year => 12,
                _ => start.Month
            };

            if (unit == Unit.Day)
            {
                return start;
            }

            return new DateTime(start.Year, month, DateTime.DaysInMonth(start.Year, month));
        }

        internal static DateTime? AtDayOffset(DateTime date, int offset)
        {
            var ticks = date.Date.Ticks + (long)offset * TimeSpan.TicksPerDay;
            return ticks >= 0 && ticks <= DateTime.MaxValue.Ticks ? new DateTime(ticks) : null;
        }

        internal static DateTime? AtMonthOffset(DateTime date, int offset)
        {
            var monthIndex = (date.Year - 1L) * 12 + date.Month - 1 + offset;
            if (monthIndex < 0 || monthIndex >= 9999 * 12)
            {
                return null;
            }

            return new DateTime((int)(monthIndex / 12) + 1, (int)(monthIndex % 12) + 1, 1);
        }

        internal static IEnumerable<DateTime?> Days(DateTime month, DayOfWeek firstDay)
        {
            var first = new DateTime(month.Year, month.Month, 1);
            int offset = (7 + (int)first.DayOfWeek - (int)firstDay) % 7;
            for (int cell = 0; cell < 42; cell++)
            {
                yield return AtDayOffset(first, cell - offset);
            }
        }

        internal static int WeekNumber(DateTime date, CultureInfo culture, DayOfWeek firstDay)
        {
            return new GregorianCalendar().GetWeekOfYear(date, culture.DateTimeFormat.CalendarWeekRule, firstDay);
        }
    }
}
