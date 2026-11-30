using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Specifies the panel edge from which a drawer opens.</summary>
    public enum ElDrawerDirection
    {
        Left,
        Right,
        Top,
        Bottom
    }

    /// <summary>Displays an edge-aligned modal with optional pointer resizing.</summary>
    [UxmlElement]
    public partial class ElDrawer : ElDialog
    {
        private readonly VisualElement _resizeHandle = new VisualElement();
        private ElDrawerDirection _direction;
        private float _sizePercent = 30f;
        private int _resizePointer = -1;

        /// <summary>Gets or sets the drawer edge.</summary>
        [UxmlAttribute]
        public ElDrawerDirection Direction
        {
            get => _direction;
            set
            {
                ElementAppearance.SetModifier(this, "el-drawer--", ref _direction, value);
                ApplySize();
            }
        }

        /// <summary>Gets or sets the size as a percentage of the parent extent.</summary>
        [UxmlAttribute]
        public float SizePercent
        {
            get => _sizePercent;
            set
            {
                _sizePercent = Mathf.Clamp(value, 0f, 100f);
                ApplySize();
            }
        }

        /// <summary>Gets or sets the minimum size allowed when resizing.</summary>
        [UxmlAttribute]
        public float MinimumPercent { get; set; } = 15f;

        /// <summary>Gets or sets the maximum size allowed when resizing.</summary>
        [UxmlAttribute]
        public float MaximumPercent { get; set; } = 90f;

        /// <summary>Gets or sets whether the edge handle can resize the drawer.</summary>
        [UxmlAttribute]
        public bool Resizable
        {
            get => _resizeHandle.style.display == DisplayStyle.Flex;
            set => _resizeHandle.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Creates a drawer attached to the right edge by default.</summary>
        public ElDrawer()
        {
            AddToClassList("el-drawer");
            _resizeHandle.AddToClassList("el-drawer__resize");
            Frame.Add(_resizeHandle);
            Direction = ElDrawerDirection.Right;
            Resizable = false;
            _resizeHandle.RegisterCallback<PointerDownEvent>(OnResizeStart);
            _resizeHandle.RegisterCallback<PointerMoveEvent>(OnResize);
            _resizeHandle.RegisterCallback<PointerUpEvent>(OnResizeEnd);
            _resizeHandle.RegisterCallback<PointerCaptureOutEvent>(_ => _resizePointer = -1);
        }

        private bool IsHorizontal() => _direction == ElDrawerDirection.Left || _direction == ElDrawerDirection.Right;

        private void ApplySize()
        {
            bool horizontal = IsHorizontal();
            Frame.style.width = Length.Percent(horizontal ? _sizePercent : 100f);
            Frame.style.height = Length.Percent(horizontal ? 100f : _sizePercent);
        }

        private void OnResizeStart(PointerDownEvent change)
        {
            if (change.button != 0 || _resizePointer >= 0)
            {
                return;
            }

            _resizePointer = change.pointerId;
            _resizeHandle.CapturePointer(_resizePointer);
            change.StopImmediatePropagation();
        }

        private void OnResize(PointerMoveEvent change)
        {
            if (change.pointerId != _resizePointer)
            {
                return;
            }

            Vector2 local = this.WorldToLocal(change.position);
            float extent = IsHorizontal() ? contentRect.width : contentRect.height;
            if (extent <= 0f)
            {
                return;
            }

            float size;
            switch (_direction)
            {
                case ElDrawerDirection.Left:
                    size = local.x;
                    break;
                case ElDrawerDirection.Top:
                    size = local.y;
                    break;
                case ElDrawerDirection.Bottom:
                    size = extent - local.y;
                    break;
                default:
                    size = extent - local.x;
                    break;
            }

            float min = Mathf.Clamp(MinimumPercent, 0f, 100f);
            float max = Mathf.Clamp(MaximumPercent, min, 100f);
            SizePercent = Mathf.Clamp(size * 100f / extent, min, max);
            change.StopImmediatePropagation();
        }

        private void OnResizeEnd(PointerUpEvent change)
        {
            if (change.pointerId == _resizePointer)
            {
                _resizeHandle.ReleasePointer(_resizePointer);
                _resizePointer = -1;
                change.StopImmediatePropagation();
            }
        }
    }
}
