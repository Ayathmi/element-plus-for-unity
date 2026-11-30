using System;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Displays a calendar with month navigation and caller-defined day content.</summary>
    [UxmlElement]
    public partial class ElCalendar : ElDatePickerPanel
    {
        /// <summary>Gets the selected calendar day, or null before selection.</summary>
        public DateTime? SelectedDay => value.Count == 0 ? null : value[0];

        /// <summary>Creates a standalone single-day calendar with a Today action.</summary>
        public ElCalendar()
        {
            AddToClassList("el-calendar");
            SelectionMode = ElementDateMode.Date;
            ShowToday = true;
        }
    }
}
