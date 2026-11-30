using System;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Covers a parent with an optionally penetrable modal mask.</summary>
    [UxmlElement]
    public partial class ElOverlay : VisualElement
    {
        /// <summary>Raised when a user clicks the exposed mask.</summary>
        public event Action BackdropClicked;

        /// <summary>Gets or sets whether the overlay draws its dimming surface.</summary>
        [UxmlAttribute]
        public bool Mask
        {
            get => ClassListContains("el-overlay--masked");
            set => EnableInClassList("el-overlay--masked", value);
        }

        /// <summary>Gets or sets whether unoccupied mask areas allow pointer input through.</summary>
        [UxmlAttribute]
        public bool Penetrable
        {
            get => pickingMode == PickingMode.Ignore;
            set => pickingMode = value ? PickingMode.Ignore : PickingMode.Position;
        }

        /// <summary>Creates a parent-filling modal surface.</summary>
        public ElOverlay()
        {
            AddToClassList("el-overlay");
            Mask = true;
            style.position = Position.Absolute;
            style.left = 0;
            style.top = 0;
            style.right = 0;
            style.bottom = 0;
            RegisterCallback<ClickEvent>(OnClick);
        }

        private void OnClick(ClickEvent change)
        {
            if (change.target == this)
            {
                BackdropClicked?.Invoke();
                change.StopPropagation();
            }
        }
    }
}
