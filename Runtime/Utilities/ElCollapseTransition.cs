using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Expands and collapses its native content with a measured height and opacity animation.</summary>
    [UxmlElement]
    public partial class ElCollapseTransition : VisualElement
    {
        private readonly VisualElement _body = new();
        private IVisualElementScheduledItem _animation;
        private double _started;
        private float _fromHeight;
        private float _fromOpacity;
        private float _toHeight;
        private bool _open = true;
        private bool _measured;

        /// <summary>Gets the content that participates in the transition.</summary>
        public override VisualElement contentContainer => _body;

        /// <summary>Gets or sets the intended expanded state.</summary>
        [UxmlAttribute]
        public bool Open
        {
            get => _open;
            set => SetOpen(value, animate: true);
        }

        /// <summary>Gets or sets the transition duration in milliseconds.</summary>
        [UxmlAttribute]
        public int Duration { get; set; } = 220;

        /// <summary>Creates an expanded, clipped host for arbitrary content.</summary>
        public ElCollapseTransition()
        {
            AddToClassList("el-collapse-transition");
            _body.AddToClassList("el-collapse-transition__body");
            hierarchy.Add(_body);
            RegisterCallback<DetachFromPanelEvent>(OnDetach);
        }

        /// <summary>Sets the expanded state with optional animation.</summary>
        public void SetOpen(bool open, bool animate)
        {
            if (_open == open && animate)
            {
                return;
            }

            bool wasDisplayed = style.display != DisplayStyle.None;
            _open = open;
            _animation?.Pause();
            _animation = null;
            if (!animate || panel == null || Duration <= 0)
            {
                Complete();
                return;
            }

            _fromHeight = wasDisplayed && float.IsFinite(layout.height) ? Mathf.Max(0f, layout.height) : 0f;
            _fromOpacity = wasDisplayed ? resolvedStyle.opacity : 0f;
            _measured = false;
            style.display = DisplayStyle.Flex;
            style.height = _fromHeight;
            style.opacity = _fromOpacity;
            _animation = schedule.Execute(Tick).StartingIn(16).Every(16);
        }

        private void OnDetach(DetachFromPanelEvent change)
        {
            if (change.target == this)
            {
                Complete();
            }
        }

        private void Tick()
        {
            double time = Time.realtimeSinceStartupAsDouble;
            if (!_measured)
            {
                float measured = _body.layout.height;
                if (_open && (!float.IsFinite(measured) || measured <= 0f))
                {
                    Complete();
                    return;
                }

                _toHeight = _open ? measured : 0f;
                _started = time;
                _measured = true;
            }

            float progress = Mathf.Clamp01((float)((time - _started) * 1000d / Mathf.Max(1, Duration)));
            float eased = 1f - Mathf.Pow(1f - progress, 3);
            style.height = Mathf.Lerp(_fromHeight, _toHeight, eased);
            style.opacity = Mathf.Lerp(_fromOpacity, _open ? 1f : 0f, eased);
            if (progress >= 1f)
            {
                Complete();
            }
        }

        private void Complete()
        {
            _animation?.Pause();
            _animation = null;
            style.display = _open ? DisplayStyle.Flex : DisplayStyle.None;
            style.height = StyleKeyword.Null;
            style.opacity = _open ? 1f : 0f;
        }
    }
}
