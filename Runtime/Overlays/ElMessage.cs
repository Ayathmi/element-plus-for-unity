using System;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Displays a timed standalone advisory in a stack near the top of the panel.</summary>
    [UxmlElement]
    public partial class ElMessage : VisualElement
    {
        private readonly Label _caption = new Label();
        private readonly Label _message = new Label();
        private readonly ElButton _close = new ElButton();
        private VisualElement _stack;
        private IVisualElementScheduledItem _timer;
        private ElementTone _tone;
        private int _duration = 3000;

        /// <summary>Raised when the notice is removed by its timer or close action.</summary>
        public event Action Closed;

        /// <summary>Gets or sets the notice message.</summary>
        [UxmlAttribute]
        public string Message
        {
            get => _message.text;
            set => _message.text = value;
        }

        /// <summary>Gets or sets the semantic appearance of the notice.</summary>
        [UxmlAttribute]
        public ElementTone Tone
        {
            get => _tone;
            set => ElementAppearance.SetModifier(this, "el-tone--", ref _tone, value);
        }

        /// <summary>Gets or sets whether a close button is displayed.</summary>
        [UxmlAttribute]
        public bool ShowClose
        {
            get => _close.style.display == DisplayStyle.Flex;
            set => _close.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Gets or sets the timeout in milliseconds. Zero keeps the notice until dismissed.</summary>
        [UxmlAttribute]
        public int Duration
        {
            get => _duration;
            set
            {
                _duration = Math.Max(0, value);
                StartTimer();
            }
        }

        /// <summary>Gets or sets the optional caption used by notification variants.</summary>
        protected string Caption
        {
            get => _caption.text;
            set
            {
                _caption.text = value;
                _caption.style.display = string.IsNullOrEmpty(value) ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }

        /// <summary>Creates an info notice with an optional close action.</summary>
        public ElMessage()
        {
            AddToClassList("el-message");
            var copy = new VisualElement();
            copy.AddToClassList("el-message__copy");
            _caption.AddToClassList("el-message__caption");
            _message.AddToClassList("el-message__text");
            _close.AddToClassList("el-message__close");
            _close.Appearance = ElementButtonAppearance.Text;
            _close.text = "×";
            _close.tooltip = "Close";
            _close.clicked += Close;
            copy.Add(_caption);
            copy.Add(_message);
            Add(copy);
            Add(_close);
            Caption = string.Empty;
            ShowClose = false;
            Tone = ElementTone.Info;
            RegisterCallback<AttachToPanelEvent>(_ => StartTimer());
            RegisterCallback<DetachFromPanelEvent>(OnDetached);
            RegisterCallback<PointerEnterEvent>(_ => PauseTimer());
            RegisterCallback<PointerLeaveEvent>(_ => StartTimer());
        }

        /// <summary>Shows this notice in the stack associated with the supplied panel.</summary>
        public bool Show(VisualElement origin)
        {
            VisualElement root = origin?.panel?.visualTree;
            if (root == null)
            {
                return false;
            }

            if (_stack != null)
            {
                return true;
            }

            string stackName = "element-plus-notices-" + StackLocation();
            _stack = root.Q<VisualElement>(stackName);
            if (_stack == null)
            {
                _stack = new VisualElement { name = stackName, pickingMode = PickingMode.Ignore };
                _stack.AddToClassList("el-notice-stack");
                _stack.AddToClassList("el-notice-stack--" + StackLocation());
                OverlayPortal.CopyStyles(origin, _stack);
                root.Add(_stack);
            }

            OverlayPortal.CopyStyles(origin, this);
            _stack.Add(this);
            return true;
        }

        /// <summary>Closes the notice if it is displayed.</summary>
        public void Close()
        {
            if (parent == null)
            {
                return;
            }

            PauseTimer();
            VisualElement stack = _stack;
            _stack = null;
            RemoveFromHierarchy();
            if (stack?.childCount == 0)
            {
                stack.RemoveFromHierarchy();
            }

            Closed?.Invoke();
        }

        protected virtual string StackLocation() => "top-center";

        private void OnDetached(DetachFromPanelEvent change)
        {
            PauseTimer();
            _stack = null;
        }

        private void StartTimer()
        {
            PauseTimer();
            if (_duration > 0 && panel != null)
            {
                _timer = schedule.Execute(Close).StartingIn(_duration);
            }
        }

        private void PauseTimer()
        {
            _timer?.Pause();
            _timer = null;
        }
    }
}
