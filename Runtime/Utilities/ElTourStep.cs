using System;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Controls whether a tour step inherits or overrides a boolean option.</summary>
    public enum ElTourOption
    {
        Inherit,
        Enabled,
        Disabled
    }

    /// <summary>Describes the placement and alignment of a guide card relative to its target.</summary>
    public enum ElTourPlacement
    {
        Inherit,
        Top,
        TopStart,
        TopEnd,
        Bottom,
        BottomStart,
        BottomEnd,
        Left,
        LeftStart,
        LeftEnd,
        Right,
        RightStart,
        RightEnd
    }

    /// <summary>Defines one step of a tour, its target and optional custom content.</summary>
    [UxmlElement]
    public partial class ElTourStep : VisualElement
    {
        private readonly VisualElement _header = new();
        private readonly VisualElement _body = new();

        /// <summary>Raised when this step is dismissed through the tour.</summary>
        public event Action Closed;

        /// <summary>Gets the optional custom header slot.</summary>
        public VisualElement Header => _header;

        /// <summary>Gets the body slot used by declarative UXML children.</summary>
        public override VisualElement contentContainer => _body;

        /// <summary>Gets or sets the name of a target in the same panel's visual tree.</summary>
        [UxmlAttribute("target")]
        public string TargetName { get; set; }

        /// <summary>Gets or sets an explicit target element.</summary>
        public VisualElement Target { get; set; }

        /// <summary>Gets or sets a resolver evaluated when the step opens.</summary>
        public Func<VisualElement> TargetResolver { get; set; }

        /// <summary>Gets or sets the step heading.</summary>
        [UxmlAttribute]
        public string Title { get; set; }

        /// <summary>Gets or sets the text displayed before the custom body slot.</summary>
        [UxmlAttribute]
        public string Description { get; set; }

        /// <summary>Gets or sets the step's requested placement.</summary>
        [UxmlAttribute]
        public ElTourPlacement Placement { get; set; }

        /// <summary>Gets or sets the mask override for this step.</summary>
        [UxmlAttribute]
        public ElTourOption Mask { get; set; }

        /// <summary>Gets or sets the arrow override for this step.</summary>
        [UxmlAttribute]
        public ElTourOption ShowArrow { get; set; }

        /// <summary>Gets or sets the close action override for this step.</summary>
        [UxmlAttribute]
        public ElTourOption ShowClose { get; set; }

        /// <summary>Gets or sets whether this step uses the primary surface.</summary>
        [UxmlAttribute]
        public ElTourOption Primary { get; set; }

        /// <summary>Gets or sets the scroll-into-view override for this step.</summary>
        [UxmlAttribute]
        public ElTourOption ScrollIntoView { get; set; }

        /// <summary>Gets or sets a custom title for the previous action.</summary>
        [UxmlAttribute]
        public string PreviousText { get; set; }

        /// <summary>Gets or sets a custom title for the next or finish action.</summary>
        [UxmlAttribute]
        public string NextText { get; set; }

        /// <summary>Creates a hidden step that owns its custom slots between presentations.</summary>
        public ElTourStep()
        {
            style.display = DisplayStyle.None;
            hierarchy.Add(_header);
            hierarchy.Add(_body);
        }

        /// <summary>Restores custom content after it has been presented by the tour.</summary>
        internal void RestoreContent()
        {
            hierarchy.Add(_header);
            hierarchy.Add(_body);
        }

        /// <summary>Notifies consumers that the tour dismissed this step.</summary>
        internal void NotifyClosed()
        {
            Closed?.Invoke();
        }
    }
}
