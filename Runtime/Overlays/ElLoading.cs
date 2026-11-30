using System;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Covers a target with a status message and an animated loading indicator.</summary>
    [UxmlElement]
    public partial class ElLoading : ElOverlay
    {
        private readonly VisualElement _spinner = new VisualElement();
        private readonly Label _text = new Label();
        private IVisualElementScheduledItem _rotation;
        private float _angle;

        /// <summary>Raised when the loading mask is closed.</summary>
        public event Action Closed;

        /// <summary>Gets or sets the message below the spinner.</summary>
        [UxmlAttribute]
        public string Text
        {
            get => _text.text;
            set
            {
                _text.text = value;
                _text.style.display = string.IsNullOrEmpty(value) ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }

        /// <summary>Gets or sets a function that can defer closing the mask.</summary>
        public Func<bool> BeforeClose { get; set; }

        /// <summary>Creates a loading overlay with its default spinner.</summary>
        public ElLoading()
        {
            AddToClassList("el-loading");
            _spinner.AddToClassList("el-loading__spinner");
            _text.AddToClassList("el-loading__text");
            _spinner.pickingMode = PickingMode.Ignore;
            _text.pickingMode = PickingMode.Ignore;
            Add(_spinner);
            Add(_text);
            Text = string.Empty;
            RegisterCallback<AttachToPanelEvent>(OnAttached);
            RegisterCallback<DetachFromPanelEvent>(OnDetached);
        }

        /// <summary>Attaches the mask to the supplied target or its entire panel.</summary>
        public bool Show(VisualElement origin, bool fullscreen = false)
        {
            if (origin?.panel == null)
            {
                return false;
            }

            VisualElement target = fullscreen ? origin.panel.visualTree : origin;
            OverlayPortal.CopyStyles(origin, this);
            target.Add(this);
            return true;
        }

        /// <summary>Closes the mask if the close callback accepts it.</summary>
        public bool Close()
        {
            if (parent == null || BeforeClose?.Invoke() == false)
            {
                return false;
            }

            RemoveFromHierarchy();
            Closed?.Invoke();
            return true;
        }

        private void OnAttached(AttachToPanelEvent change)
        {
            _rotation = schedule.Execute(RotateSpinner).Every(40);
        }

        private void OnDetached(DetachFromPanelEvent change)
        {
            _rotation?.Pause();
            _rotation = null;
        }

        private void RotateSpinner()
        {
            _angle = (_angle + 16f) % 360f;
            _spinner.style.rotate = new Rotate(new Angle(_angle));
        }
    }
}
