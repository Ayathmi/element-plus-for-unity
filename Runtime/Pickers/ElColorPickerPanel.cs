using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Edits a color with a saturation/value plane, hue and alpha controls, and optional presets.</summary>
    [UxmlElement]
    public partial class ElColorPickerPanel : BaseField<Color>
    {
        private readonly VisualElement _plane;
        private readonly VisualElement _marker;
        private readonly VisualElement _swatches;
        private readonly Slider _hueSlider;
        private readonly Slider _alphaSlider;
        private readonly TextField _text;
        private float _hue;
        private float _saturation;
        private float _brightness;
        private bool _showAlpha;
        private bool _hsvEdit;
        private ElementColorFormat _colorFormat;

        /// <summary>Gets or sets whether color transparency is available.</summary>
        [UxmlAttribute]
        public bool ShowAlpha
        {
            get => _showAlpha;
            set
            {
                _showAlpha = value;
                _alphaSlider.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
                SetValueWithoutNotify(this.value);
            }
        }

        /// <summary>Gets or sets the CSS-style representation used by the text input.</summary>
        [UxmlAttribute]
        public ElementColorFormat ColorFormat
        {
            get => _colorFormat;
            set
            {
                _colorFormat = value;
                Refresh();
            }
        }

        /// <summary>Gets the formatted color.</summary>
        public string ColorText => PickerColor.Format(value, _colorFormat, _showAlpha);

        /// <summary>Creates a color panel with a keyboard-focusable color plane.</summary>
        public ElColorPickerPanel() : this(new VisualElement())
        {
        }

        private ElColorPickerPanel(VisualElement input) : base(null, input)
        {
            AddToClassList("el-color-panel");
            _plane = new VisualElement { focusable = true, tabIndex = 0, tooltip = "Saturation and brightness" };
            _plane.AddToClassList("el-color-panel__plane");
            _plane.generateVisualContent += DrawPlane;
            _plane.RegisterCallback<PointerDownEvent>(OnPointerDown);
            _plane.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            _plane.RegisterCallback<PointerUpEvent>(OnPointerUp);
            _plane.RegisterCallback<KeyDownEvent>(OnKeyDown);
            _marker = new VisualElement { pickingMode = PickingMode.Ignore };
            _marker.AddToClassList("el-color-panel__marker");
            _plane.Add(_marker);
            input.Add(_plane);

            _hueSlider = new Slider("Hue", 0, 360);
            _hueSlider.RegisterValueChangedCallback(change =>
            {
                change.StopPropagation();
                SetHsv(change.newValue / 360, _saturation, _brightness, this.value.a);
            });
            input.Add(_hueSlider);

            _alphaSlider = new Slider("Alpha", 0, 1);
            _alphaSlider.RegisterValueChangedCallback(change =>
            {
                change.StopPropagation();
                SetHsv(_hue, _saturation, _brightness, change.newValue);
            });
            input.Add(_alphaSlider);
            _text = new TextField { isDelayed = true };
            _text.RegisterValueChangedCallback(change =>
            {
                change.StopPropagation();
                _text.EnableInClassList("el-picker--invalid", !TrySetColor(change.newValue));
            });
            input.Add(_text);

            _swatches = new VisualElement();
            _swatches.AddToClassList("el-color-panel__swatches");
            input.Add(_swatches);
            ShowAlpha = false;
            SetValueWithoutNotify(Color.red);
        }

        /// <summary>Sets predefined color swatches.</summary>
        public void SetPresets(IEnumerable<Color> colors)
        {
            ArgumentNullException.ThrowIfNull(colors);
            _swatches.Clear();
            foreach (var color in colors)
            {
                var swatch = new Button(() => value = color) { tooltip = PickerColor.Format(color, _colorFormat, _showAlpha) };
                swatch.AddToClassList("el-color-panel__swatch");
                swatch.style.backgroundColor = color;
                _swatches.Add(swatch);
            }
        }

        /// <summary>Applies an RGB, hex, HSL, HSV or named color if it is recognized.</summary>
        public bool TrySetColor(string candidate)
        {
            if (!PickerColor.TryParse(candidate, out var parsed))
            {
                return false;
            }

            if (value == parsed)
            {
                Refresh();
            }
            else
            {
                value = parsed;
            }

            return true;
        }

        /// <inheritdoc />
        public override void SetValueWithoutNotify(Color newValue)
        {
            if (!float.IsFinite(newValue.r) || !float.IsFinite(newValue.g) || !float.IsFinite(newValue.b) || !float.IsFinite(newValue.a))
            {
                throw new ArgumentOutOfRangeException(nameof(newValue));
            }

            var clamped = new Color(Mathf.Clamp01(newValue.r), Mathf.Clamp01(newValue.g), Mathf.Clamp01(newValue.b),
                _showAlpha ? Mathf.Clamp01(newValue.a) : 1);
            if (!_hsvEdit)
            {
                Color.RGBToHSV(clamped, out _hue, out _saturation, out _brightness);
            }

            base.SetValueWithoutNotify(clamped);
            Refresh();
        }

        private void Refresh()
        {
            if (_plane == null || _text == null)
            {
                return;
            }

            _hueSlider.SetValueWithoutNotify(_hue * 360);
            _alphaSlider.SetValueWithoutNotify(value.a);
            _text.SetValueWithoutNotify(ColorText);
            _text.EnableInClassList("el-picker--invalid", false);
            _marker.style.left = Length.Percent(_saturation * 100);
            _marker.style.top = Length.Percent((1 - _brightness) * 100);
            _plane.MarkDirtyRepaint();
        }

        private void SetHsv(float hue, float saturation, float brightness, float alpha)
        {
            _hue = Mathf.Clamp01(hue);
            _saturation = Mathf.Clamp01(saturation);
            _brightness = Mathf.Clamp01(brightness);
            var color = Color.HSVToRGB(_hue, _saturation, _brightness);
            color.a = _showAlpha ? Mathf.Clamp01(alpha) : 1;
            _hsvEdit = true;
            try
            {
                value = color;
                Refresh();
            }
            finally
            {
                _hsvEdit = false;
            }
        }

        private void OnPointerDown(PointerDownEvent change)
        {
            if (change.button == 0)
            {
                _plane.CapturePointer(change.pointerId);
                _plane.Focus();
                SetPlanePoint(change.position);
                change.StopPropagation();
            }
        }

        private void OnPointerMove(PointerMoveEvent change)
        {
            if (_plane.HasPointerCapture(change.pointerId))
            {
                SetPlanePoint(change.position);
            }
        }

        private void OnPointerUp(PointerUpEvent change)
        {
            if (_plane.HasPointerCapture(change.pointerId))
            {
                SetPlanePoint(change.position);
                _plane.ReleasePointer(change.pointerId);
            }
        }

        private void SetPlanePoint(Vector2 target)
        {
            var position = _plane.WorldToLocal(target);
            var rect = _plane.contentRect;
            if (rect.width > 0 && rect.height > 0)
            {
                SetHsv(_hue, (position.x - rect.x) / rect.width, 1 - (position.y - rect.y) / rect.height, value.a);
            }
        }

        private void OnKeyDown(KeyDownEvent change)
        {
            const float step = 0.02f;
            switch (change.keyCode)
            {
                case KeyCode.LeftArrow:
                    SetHsv(_hue, _saturation - step, _brightness, value.a);
                    break;
                case KeyCode.RightArrow:
                    SetHsv(_hue, _saturation + step, _brightness, value.a);
                    break;
                case KeyCode.UpArrow:
                    SetHsv(_hue, _saturation, _brightness + step, value.a);
                    break;
                case KeyCode.DownArrow:
                    SetHsv(_hue, _saturation, _brightness - step, value.a);
                    break;
                default:
                    return;
            }

            change.StopPropagation();
        }

        private void DrawPlane(MeshGenerationContext mesh)
        {
            var rect = _plane.contentRect;
            if (rect.width <= 0 || rect.height <= 0)
            {
                return;
            }

            var hue = Color.HSVToRGB(_hue, 1, 1);
            DrawGradient(mesh, rect, Color.white, hue, hue, Color.white);
            DrawGradient(mesh, rect, Color.clear, Color.clear, Color.black, Color.black);
        }

        private static void DrawGradient(MeshGenerationContext mesh, Rect rect, Color upperLeft, Color upperRight,
            Color lowerRight, Color lowerLeft)
        {
            var data = mesh.Allocate(4, 6);
            data.SetNextVertex(new Vertex { position = new Vector3(rect.xMin, rect.yMin, Vertex.nearZ), tint = upperLeft });
            data.SetNextVertex(new Vertex { position = new Vector3(rect.xMax, rect.yMin, Vertex.nearZ), tint = upperRight });
            data.SetNextVertex(new Vertex { position = new Vector3(rect.xMax, rect.yMax, Vertex.nearZ), tint = lowerRight });
            data.SetNextVertex(new Vertex { position = new Vector3(rect.xMin, rect.yMax, Vertex.nearZ), tint = lowerLeft });
            data.SetNextIndex(0);
            data.SetNextIndex(1);
            data.SetNextIndex(2);
            data.SetNextIndex(2);
            data.SetNextIndex(3);
            data.SetNextIndex(0);
        }
    }
}
