using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Shows descriptive text when its trigger is hovered or focused.</summary>
    [UxmlElement]
    public partial class ElTooltip : ElPopover
    {
        /// <summary>Gets or sets whether the popup uses the dark tooltip appearance.</summary>
        [UxmlAttribute]
        public bool Dark
        {
            get => Surface.ClassListContains("el-tooltip__surface--dark");
            set => Surface.EnableInClassList("el-tooltip__surface--dark", value);
        }

        /// <summary>Creates a dark tooltip above its trigger.</summary>
        public ElTooltip()
        {
            AddToClassList("el-tooltip");
            Surface.AddToClassList("el-tooltip__surface");
            Trigger = ElPopoverTrigger.Hover;
            Placement = ElPopoverPlacement.Top;
            Dark = true;
        }
    }
}
