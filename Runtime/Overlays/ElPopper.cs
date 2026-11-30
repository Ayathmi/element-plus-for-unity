using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Specifies the preferred side of a trigger surface.</summary>
    public enum ElPopoverPlacement
    {
        Top,
        Bottom,
        Left,
        Right
    }

    /// <summary>Specifies how a popup opens from its trigger.</summary>
    public enum ElPopoverTrigger
    {
        Click,
        Hover,
        Focus,
        Manual
    }

    /// <summary>Anchors a configurable portal surface to a panel element.</summary>
    [UxmlElement]
    public partial class ElPopper : VisualElement
    {
        private readonly OverlayPortalSurface _surface = new OverlayPortalSurface();
        private readonly VisualElement _body = new VisualElement();
        private VisualElement _anchor;
        private VisualElement _root;
        private IVisualElementScheduledItem _pending;
        private ElPopoverPlacement _placement = ElPopoverPlacement.Bottom;
        private string _anchorName;

        /// <summary>Raised when this popup becomes visible.</summary>
        public event Action Opened;

        /// <summary>Raised when this popup is dismissed.</summary>
        public event Action Closed;

        /// <summary>Gets the popup body used for UXML children.</summary>
        public override VisualElement contentContainer => _body;

        /// <summary>Gets or sets the existing element that defines position and input.</summary>
        public VisualElement Anchor
        {
            get => _anchor;
            set
            {
                if (_anchor == value)
                {
                    return;
                }

                Hide();
                DisconnectAnchor();
                _anchor = value;
                ConnectAnchor();
            }
        }

        /// <summary>Gets or sets the name resolved from the panel after attachment.</summary>
        [UxmlAttribute]
        public string AnchorName
        {
            get => _anchorName;
            set
            {
                _anchorName = value;
                ResolveNamedAnchor();
            }
        }

        /// <summary>Gets or sets the preferred popup side.</summary>
        [UxmlAttribute]
        public ElPopoverPlacement Placement
        {
            get => _placement;
            set
            {
                _placement = value;
                Place();
            }
        }

        /// <summary>Gets or sets the action used to open the popup.</summary>
        [UxmlAttribute]
        public ElPopoverTrigger Trigger { get; set; } = ElPopoverTrigger.Manual;

        /// <summary>Gets or sets the gap between the surface and the trigger.</summary>
        [UxmlAttribute]
        public float Offset { get; set; } = 8f;

        /// <summary>Gets or sets the delay for automatic opening.</summary>
        [UxmlAttribute]
        public int ShowAfter { get; set; }

        /// <summary>Gets or sets the delay for automatic dismissal.</summary>
        [UxmlAttribute]
        public int HideAfter { get; set; } = 120;

        /// <summary>Gets whether the surface is attached to the panel.</summary>
        public bool IsOpen => _root != null;

        /// <summary>Gets the popup surface used by specialized controls.</summary>
        protected VisualElement Surface => _surface;

        /// <summary>Creates a manually controlled popup surface.</summary>
        public ElPopper()
        {
            AddToClassList("el-popper");
            _surface.AddToClassList("el-popover__surface");
            _surface.style.position = Position.Absolute;
            _surface.Add(_body);

            _surface.RegisterCallback<PointerEnterEvent>(OnSurfaceEnter);
            _surface.RegisterCallback<PointerLeaveEvent>(OnSurfaceLeave);
            _surface.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            RegisterCallback<AttachToPanelEvent>(_ => schedule.Execute(ResolveNamedAnchor));
            RegisterCallback<DetachFromPanelEvent>(OnDetached);
        }

        /// <summary>Opens the popup above the panel content.</summary>
        public bool Show()
        {
            CancelPending();
            if (_root != null)
            {
                return true;
            }

            _root = _anchor?.panel?.visualTree;
            if (_root == null || !_anchor.enabledInHierarchy || !enabledInHierarchy)
            {
                _root = null;
                return false;
            }

            OverlayPortal.CopyStyles(_anchor, _surface);
            OverlayPortal.CopyStyles(this, _surface);
            _surface.Origin = _anchor;
            _root.Add(_surface);
            _root.RegisterCallback<PointerDownEvent>(OnOutsidePointer, TrickleDown.TrickleDown);
            _root.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            _root.RegisterCallback<NavigationCancelEvent>(OnCancel, TrickleDown.TrickleDown);
            _root.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            Place();
            Opened?.Invoke();
            return true;
        }

        /// <summary>Dismisses the popup and optionally returns focus to the trigger.</summary>
        public void Hide(bool restoreFocus = false)
        {
            CancelPending();
            if (_root == null)
            {
                return;
            }

            VisualElement root = _root;
            _root = null;
            root.UnregisterCallback<PointerDownEvent>(OnOutsidePointer, TrickleDown.TrickleDown);
            root.UnregisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            root.UnregisterCallback<NavigationCancelEvent>(OnCancel, TrickleDown.TrickleDown);
            root.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            _surface.RemoveFromHierarchy();
            _surface.Origin = null;
            _surface.styleSheets.Clear();
            if (restoreFocus && _anchor?.panel != null)
            {
                _anchor.Focus();
            }

            Closed?.Invoke();
        }

        private void Place()
        {
            if (_root == null)
            {
                return;
            }

            Rect anchor = _root.WorldToLocal(_anchor.worldBound);
            Vector2 viewport = _root.contentRect.size;
            Vector2 surfaceSize = _surface.layout.size;
            surfaceSize.x = float.IsNaN(surfaceSize.x) ? 0 : surfaceSize.x;
            surfaceSize.y = float.IsNaN(surfaceSize.y) ? 0 : surfaceSize.y;
            const float margin = 6f;
            _surface.style.maxWidth = Mathf.Max(0f, viewport.x - 2f * margin);
            _surface.style.maxHeight = Mathf.Max(0f, viewport.y - 2f * margin);

            ElPopoverPlacement side = _placement;
            switch (side)
            {
                case ElPopoverPlacement.Top when anchor.yMin < surfaceSize.y + Offset && viewport.y - anchor.yMax > anchor.yMin:
                    side = ElPopoverPlacement.Bottom;
                    break;
                case ElPopoverPlacement.Bottom when viewport.y - anchor.yMax < surfaceSize.y + Offset && anchor.yMin > viewport.y - anchor.yMax:
                    side = ElPopoverPlacement.Top;
                    break;
                case ElPopoverPlacement.Left when anchor.xMin < surfaceSize.x + Offset && viewport.x - anchor.xMax > anchor.xMin:
                    side = ElPopoverPlacement.Right;
                    break;
                case ElPopoverPlacement.Right when viewport.x - anchor.xMax < surfaceSize.x + Offset && anchor.xMin > viewport.x - anchor.xMax:
                    side = ElPopoverPlacement.Left;
                    break;
            }

            Vector2 position = anchor.center - surfaceSize / 2f;
            switch (side)
            {
                case ElPopoverPlacement.Top:
                    position.y = anchor.yMin - surfaceSize.y - Offset;
                    break;
                case ElPopoverPlacement.Bottom:
                    position.y = anchor.yMax + Offset;
                    break;
                case ElPopoverPlacement.Left:
                    position.x = anchor.xMin - surfaceSize.x - Offset;
                    break;
                default:
                    position.x = anchor.xMax + Offset;
                    break;
            }

            _surface.style.left = Mathf.Clamp(position.x, margin, Mathf.Max(margin, viewport.x - surfaceSize.x - margin));
            _surface.style.top = Mathf.Clamp(position.y, margin, Mathf.Max(margin, viewport.y - surfaceSize.y - margin));
        }

        private void ScheduleVisibility(bool visible, int delay)
        {
            CancelPending();
            if (delay <= 0)
            {
                SetVisibility(visible);
                return;
            }

            _pending = _anchor?.schedule.Execute(() => SetVisibility(visible)).StartingIn(delay);
        }

        private void CancelPending()
        {
            _pending?.Pause();
            _pending = null;
        }

        private void SetVisibility(bool visible)
        {
            if (visible)
            {
                Show();
            }
            else
            {
                Hide();
            }
        }

        private void OnTriggerClick()
        {
            if (Trigger == ElPopoverTrigger.Click)
            {
                ScheduleVisibility(!IsOpen, IsOpen ? HideAfter : ShowAfter);
            }
        }

        private void OnAnchorClick(ClickEvent change) => OnTriggerClick();

        private void OnAnchorSubmit(NavigationSubmitEvent change) => OnTriggerClick();

        private void OnTriggerEnter(PointerEnterEvent change)
        {
            if (Trigger == ElPopoverTrigger.Hover)
            {
                ScheduleVisibility(true, ShowAfter);
            }
        }

        private void OnTriggerLeave(PointerLeaveEvent change)
        {
            if (Trigger == ElPopoverTrigger.Hover)
            {
                ScheduleVisibility(false, HideAfter);
            }
        }

        private void OnTriggerFocus(FocusInEvent change)
        {
            if (Trigger == ElPopoverTrigger.Focus || Trigger == ElPopoverTrigger.Hover)
            {
                ScheduleVisibility(true, ShowAfter);
            }
        }

        private void OnTriggerBlur(FocusOutEvent change)
        {
            if ((Trigger == ElPopoverTrigger.Focus || Trigger == ElPopoverTrigger.Hover) &&
                (!(change.relatedTarget is VisualElement next) || !_surface.Contains(next)))
            {
                ScheduleVisibility(false, HideAfter);
            }
        }

        private void OnSurfaceEnter(PointerEnterEvent change)
        {
            if (Trigger == ElPopoverTrigger.Hover)
            {
                CancelPending();
            }
        }

        private void OnSurfaceLeave(PointerLeaveEvent change) => OnTriggerLeave(change);

        private void OnOutsidePointer(PointerDownEvent change)
        {
            if (change.target is VisualElement target && !_anchor.Contains(target) && !Contains(target) &&
                !_surface.Contains(target))
            {
                Hide();
            }
        }

        private void OnKeyDown(KeyDownEvent change)
        {
            if (change.keyCode == KeyCode.Escape && IsPopupTarget(change.target))
            {
                Hide(restoreFocus: true);
                change.StopImmediatePropagation();
            }
        }

        private void OnCancel(NavigationCancelEvent change)
        {
            if (IsPopupTarget(change.target))
            {
                Hide(restoreFocus: true);
                change.StopImmediatePropagation();
            }
        }

        private bool IsPopupTarget(IEventHandler target)
        {
            return target is VisualElement element && (_anchor.Contains(element) || Contains(element) || _surface.Contains(element));
        }

        private void OnDetached(DetachFromPanelEvent change) => Hide();

        private void OnGeometryChanged(GeometryChangedEvent change) => Place();

        private void ResolveNamedAnchor()
        {
            if (panel != null && !string.IsNullOrEmpty(_anchorName))
            {
                Anchor = panel.visualTree.Q<VisualElement>(_anchorName);
            }
        }

        private void ConnectAnchor()
        {
            if (_anchor == null)
            {
                return;
            }

            if (_anchor is Button button)
            {
                button.clicked += OnTriggerClick;
            }
            else
            {
                _anchor.RegisterCallback<ClickEvent>(OnAnchorClick);
                _anchor.RegisterCallback<NavigationSubmitEvent>(OnAnchorSubmit);
            }

            _anchor.RegisterCallback<PointerEnterEvent>(OnTriggerEnter);
            _anchor.RegisterCallback<PointerLeaveEvent>(OnTriggerLeave);
            _anchor.RegisterCallback<FocusInEvent>(OnTriggerFocus);
            _anchor.RegisterCallback<FocusOutEvent>(OnTriggerBlur);
            _anchor.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            _anchor.RegisterCallback<DetachFromPanelEvent>(OnDetached);
        }

        private void DisconnectAnchor()
        {
            if (_anchor == null)
            {
                return;
            }

            if (_anchor is Button button)
            {
                button.clicked -= OnTriggerClick;
            }
            else
            {
                _anchor.UnregisterCallback<ClickEvent>(OnAnchorClick);
                _anchor.UnregisterCallback<NavigationSubmitEvent>(OnAnchorSubmit);
            }

            _anchor.UnregisterCallback<PointerEnterEvent>(OnTriggerEnter);
            _anchor.UnregisterCallback<PointerLeaveEvent>(OnTriggerLeave);
            _anchor.UnregisterCallback<FocusInEvent>(OnTriggerFocus);
            _anchor.UnregisterCallback<FocusOutEvent>(OnTriggerBlur);
            _anchor.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            _anchor.UnregisterCallback<DetachFromPanelEvent>(OnDetached);
        }
    }
}
