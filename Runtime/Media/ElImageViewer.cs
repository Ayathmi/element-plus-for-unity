using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Displays a sequence of textures in a modal with zoom, rotate and pan controls.</summary>
    [UxmlElement]
    public partial class ElImageViewer : ElDialog
    {
        private readonly VisualElement _viewport = new VisualElement();
        private readonly Image _image = new Image();
        private readonly Label _progress = new Label();
        private readonly ElButton _previous;
        private readonly ElButton _next;
        private Texture2D[] _sources = Array.Empty<Texture2D>();
        private int _index;
        private float _scale = 1f;
        private float _rotation;
        private Vector2 _pan;
        private Vector2 _pointerPosition;
        private int _pointer = -1;

        /// <summary>Raised after navigating to another texture.</summary>
        public event Action<int> Switched;

        /// <summary>Raised with the new clockwise rotation in degrees.</summary>
        public event Action<float> Rotated;

        /// <summary>Gets the zero-based displayed index.</summary>
        public int Index => _index;

        /// <summary>Gets or sets whether navigation wraps around.</summary>
        [UxmlAttribute]
        public bool Infinite { get; set; } = true;

        /// <summary>Gets or sets the multiplier used by each zoom operation.</summary>
        [UxmlAttribute]
        public float ZoomRate { get; set; } = 1.2f;

        /// <summary>Gets or sets the minimum zoom.</summary>
        [UxmlAttribute]
        public float MinScale { get; set; } = 0.2f;

        /// <summary>Gets or sets the maximum zoom.</summary>
        [UxmlAttribute]
        public float MaxScale { get; set; } = 7f;

        /// <summary>Gets or sets whether the current image and total are visible.</summary>
        [UxmlAttribute]
        public bool ShowProgress
        {
            get => _progress.style.display == DisplayStyle.Flex;
            set => _progress.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Creates a gallery surface with keyboard and pointer controls.</summary>
        public ElImageViewer()
        {
            AddToClassList("el-image-viewer");
            AlignCenter = true;
            CloseOnClickModal = false;
            _viewport.AddToClassList("el-image-viewer__viewport");
            _image.AddToClassList("el-image-viewer__image");
            _progress.AddToClassList("el-image-viewer__progress");
            _image.pickingMode = PickingMode.Ignore;
            _image.scaleMode = ScaleMode.ScaleToFit;
            _viewport.Add(_image);
            contentContainer.Add(_viewport);
            Footer.Add(_progress);
            _previous = AddAction("Previous", () => Move(-1));
            _next = AddAction("Next", () => Move(1));
            AddAction("Zoom in", () => Zoom(true));
            AddAction("Zoom out", () => Zoom(false));
            AddAction("Rotate left", () => Rotate(-90f));
            AddAction("Rotate right", () => Rotate(90f));
            AddAction("Reset", ResetTransform);
            ShowProgress = true;
            DisplayCurrent();

            RegisterCallback<KeyDownEvent>(OnViewerKey);
            _viewport.RegisterCallback<WheelEvent>(OnWheel);
            _viewport.RegisterCallback<PointerDownEvent>(OnPanStart);
            _viewport.RegisterCallback<PointerMoveEvent>(OnPanMove);
            _viewport.RegisterCallback<PointerUpEvent>(OnPanEnd);
            _viewport.RegisterCallback<PointerCaptureOutEvent>(_ => _pointer = -1);
        }

        /// <summary>Replaces the gallery sequence and displays the selected starting index.</summary>
        public void SetImages(IReadOnlyList<Texture2D> sources, int initialIndex = 0)
        {
            if (sources == null)
            {
                throw new ArgumentNullException(nameof(sources));
            }

            _sources = new Texture2D[sources.Count];
            for (int index = 0; index < sources.Count; index++)
            {
                _sources[index] = sources[index];
            }

            _index = Mathf.Clamp(initialIndex, 0, Mathf.Max(0, _sources.Length - 1));
            DisplayCurrent();
        }

        /// <summary>Displays the previous or next image relative to the current index.</summary>
        public void Move(int offset)
        {
            if (_sources.Length == 0)
            {
                return;
            }

            long requested = (long)_index + offset;
            int next = Infinite
                ? (int)((requested % _sources.Length + _sources.Length) % _sources.Length)
                : (int)Math.Min(_sources.Length - 1, Math.Max(0, requested));
            if (next == _index)
            {
                return;
            }

            _index = next;
            DisplayCurrent();
            Switched?.Invoke(_index);
        }

        /// <summary>Applies a single zoom step to the preview.</summary>
        public void Zoom(bool inward)
        {
            float factor = Mathf.Max(1.01f, ZoomRate);
            float min = Mathf.Max(0.01f, MinScale);
            _scale = Mathf.Clamp(inward ? _scale * factor : _scale / factor, min, Mathf.Max(min, MaxScale));
            ApplyTransform();
        }

        /// <summary>Rotates the preview by the supplied angle.</summary>
        public void Rotate(float degrees)
        {
            _rotation = (_rotation + degrees) % 360f;
            ApplyTransform();
            Rotated?.Invoke(_rotation);
        }

        private ElButton AddAction(string label, Action action)
        {
            var button = new ElButton { text = label, Size = ElementSize.Small };
            button.clicked += action;
            Footer.Add(button);
            return button;
        }

        private void DisplayCurrent()
        {
            _image.image = _sources.Length == 0 ? null : _sources[_index];
            _progress.text = _sources.Length == 0 ? "0 / 0" : $"{_index + 1} / {_sources.Length}";
            _previous.SetEnabled(_sources.Length > 1 && (Infinite || _index > 0));
            _next.SetEnabled(_sources.Length > 1 && (Infinite || _index + 1 < _sources.Length));
            ResetTransform();
        }

        private void ResetTransform()
        {
            _rotation = 0f;
            _scale = Mathf.Clamp(1f, Mathf.Max(0.01f, MinScale), Mathf.Max(MinScale, MaxScale));
            _pan = Vector2.zero;
            ApplyTransform();
        }

        private void ApplyTransform()
        {
            _image.style.scale = new Scale(new Vector3(_scale, _scale, 1f));
            _image.style.rotate = new UnityEngine.UIElements.Rotate(new Angle(_rotation));
            _image.style.translate = new Translate(_pan.x, _pan.y);
        }

        private void OnViewerKey(KeyDownEvent change)
        {
            if (change.keyCode == KeyCode.LeftArrow || change.keyCode == KeyCode.RightArrow)
            {
                Move(change.keyCode == KeyCode.LeftArrow ? -1 : 1);
                change.StopImmediatePropagation();
            }
        }

        private void OnWheel(WheelEvent change)
        {
            if (change.delta.y != 0f)
            {
                Zoom(change.delta.y < 0f);
                change.StopPropagation();
            }
        }

        private void OnPanStart(PointerDownEvent change)
        {
            if (change.button == 0 && _pointer < 0 && _sources.Length > 0)
            {
                _pointer = change.pointerId;
                _pointerPosition = change.localPosition;
                _viewport.CapturePointer(_pointer);
            }
        }

        private void OnPanMove(PointerMoveEvent change)
        {
            if (change.pointerId == _pointer)
            {
                Vector2 position = change.localPosition;
                _pan += position - _pointerPosition;
                _pointerPosition = position;
                ApplyTransform();
            }
        }

        private void OnPanEnd(PointerUpEvent change)
        {
            if (change.pointerId == _pointer)
            {
                _viewport.ReleasePointer(_pointer);
                _pointer = -1;
            }
        }
    }
}
