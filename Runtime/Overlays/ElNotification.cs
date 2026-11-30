using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Specifies the corner at which notifications stack.</summary>
    public enum ElNotificationPosition
    {
        TopRight,
        TopLeft,
        BottomRight,
        BottomLeft
    }

    /// <summary>Displays a titled notification in one of the panel's corners.</summary>
    [UxmlElement]
    public partial class ElNotification : ElMessage
    {
        /// <summary>Gets or sets the headline above the notification message.</summary>
        [UxmlAttribute]
        public string Title
        {
            get => Caption;
            set => Caption = value;
        }

        /// <summary>Gets or sets the placement used the next time this notification is shown.</summary>
        [UxmlAttribute]
        public ElNotificationPosition Position { get; set; }

        /// <summary>Creates a dismissible notification in the top-right corner.</summary>
        public ElNotification()
        {
            AddToClassList("el-notification");
            Duration = 4500;
            ShowClose = true;
        }

        protected override string StackLocation()
        {
            switch (Position)
            {
                case ElNotificationPosition.TopLeft:
                    return "top-left";
                case ElNotificationPosition.BottomRight:
                    return "bottom-right";
                case ElNotificationPosition.BottomLeft:
                    return "bottom-left";
                default:
                    return "top-right";
            }
        }
    }
}
