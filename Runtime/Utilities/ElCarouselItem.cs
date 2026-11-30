using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Supplies one carousel slide and its optional indicator label.</summary>
    [UxmlElement]
    public partial class ElCarouselItem : VisualElement
    {
        /// <summary>Gets or sets the identifier used by the carousel's named navigation API.</summary>
        [UxmlAttribute]
        public string ItemId { get; set; }

        /// <summary>Gets or sets the text rendered inside the slide indicator.</summary>
        [UxmlAttribute]
        public string Label { get; set; }

        /// <summary>Gets whether this is the selected slide.</summary>
        public bool Active { get; internal set; }

        /// <summary>Creates an ordinary content container with carousel positioning styles.</summary>
        public ElCarouselItem()
        {
            AddToClassList("el-carousel-item");
        }
    }
}
