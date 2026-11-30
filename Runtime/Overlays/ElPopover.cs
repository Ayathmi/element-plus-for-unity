using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Displays a titled popup with a native trigger and an optional content slot.</summary>
    [UxmlElement]
    public partial class ElPopover : ElPopper
    {
        private readonly ElButton _triggerButton = new ElButton();
        private readonly Label _title = new Label();
        private readonly Label _text = new Label();

        /// <summary>Gets the native trigger supplied with this popover.</summary>
        public ElButton TriggerButton => _triggerButton;

        /// <summary>Gets or sets the trigger label.</summary>
        [UxmlAttribute]
        public string TriggerText
        {
            get => _triggerButton.text;
            set => _triggerButton.text = value;
        }

        /// <summary>Gets or sets the popup title.</summary>
        [UxmlAttribute]
        public string Title
        {
            get => _title.text;
            set => SetLabel(_title, value);
        }

        /// <summary>Gets or sets plain text displayed before the content slot.</summary>
        [UxmlAttribute]
        public string Text
        {
            get => _text.text;
            set => SetLabel(_text, value);
        }

        /// <summary>Creates a popover with a click trigger.</summary>
        public ElPopover()
        {
            AddToClassList("el-popover");
            _title.AddToClassList("el-popover__title");
            _text.AddToClassList("el-popover__text");
            Surface.Insert(0, _title);
            Surface.Insert(1, _text);
            hierarchy.Add(_triggerButton);
            Anchor = _triggerButton;
            Trigger = ElPopoverTrigger.Click;
            Title = string.Empty;
            Text = string.Empty;
        }

        private static void SetLabel(Label label, string value)
        {
            label.text = value;
            label.style.display = string.IsNullOrEmpty(value) ? DisplayStyle.None : DisplayStyle.Flex;
        }
    }
}
