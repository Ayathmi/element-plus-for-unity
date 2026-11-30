using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Positions a picker above the panel content and owns its dismissal callbacks.</summary>
    internal sealed class PickerPopup
    {
        private readonly VisualElement _backdrop = new();
        private readonly ScrollView _frame = new();
        private VisualElement _owner;
        private VisualElement _root;

        internal event Action Closed;

        internal bool IsOpen => _root != null;

        internal PickerPopup()
        {
            _backdrop.AddToClassList("el-picker__backdrop");
            _frame.AddToClassList("el-picker__popup");
            _backdrop.style.position = Position.Absolute;
            _backdrop.style.top = 0;
            _backdrop.style.bottom = 0;
            _backdrop.style.left = 0;
            _backdrop.style.right = 0;
            _frame.style.position = Position.Absolute;
            _backdrop.Add(_frame);
            _backdrop.RegisterCallback<PointerDownEvent>(OnPointerDown);
            _backdrop.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            _backdrop.RegisterCallback<NavigationCancelEvent>(OnCancel, TrickleDown.TrickleDown);
            _frame.RegisterCallback<GeometryChangedEvent>(OnGeometry);
        }

        internal bool Show(VisualElement owner, VisualElement content, VisualElement focusTarget)
        {
            var root = owner.panel?.visualTree;
            if (root == null || !owner.enabledInHierarchy)
            {
                return false;
            }

            Close();
            _owner = owner;
            _root = root;
            CopyStyleSheets(owner);
            _frame.Add(content);
            _root.Add(_backdrop);
            _root.RegisterCallback<GeometryChangedEvent>(OnGeometry);
            _owner.RegisterCallback<GeometryChangedEvent>(OnGeometry);
            _owner.RegisterCallback<DetachFromPanelEvent>(OnOwnerDetached);
            Place();
            focusTarget?.Focus();
            return true;
        }

        internal void Close(bool restoreFocus = false)
        {
            if (_root == null)
            {
                return;
            }

            var owner = _owner;
            _root.UnregisterCallback<GeometryChangedEvent>(OnGeometry);
            owner.UnregisterCallback<GeometryChangedEvent>(OnGeometry);
            owner.UnregisterCallback<DetachFromPanelEvent>(OnOwnerDetached);
            _root = null;
            _owner = null;
            _frame.Clear();
            _backdrop.RemoveFromHierarchy();
            _backdrop.styleSheets.Clear();
            if (restoreFocus && owner.panel != null)
            {
                owner.Focus();
            }

            Closed?.Invoke();
        }

        private void CopyStyleSheets(VisualElement element)
        {
            if (element.parent != null)
            {
                CopyStyleSheets(element.parent);
            }

            for (int index = 0; index < element.styleSheets.count; index++)
            {
                var sheet = element.styleSheets[index];
                if (!_backdrop.styleSheets.Contains(sheet))
                {
                    _backdrop.styleSheets.Add(sheet);
                }
            }
        }

        private void OnGeometry(GeometryChangedEvent change)
        {
            Place();
        }

        private void Place()
        {
            if (_owner == null || _root == null)
            {
                return;
            }

            var panelSize = _root.contentRect.size;
            var target = _root.WorldToLocal(_owner.worldBound);
            const float gap = 4;
            var width = float.IsNaN(_frame.layout.width) ? 0 : _frame.layout.width;
            var height = float.IsNaN(_frame.layout.height) ? 0 : _frame.layout.height;
            var below = Mathf.Max(0, panelSize.y - target.yMax - 2 * gap);
            var above = Mathf.Max(0, target.yMin - 2 * gap);
            var useAbove = below < height && above > below;
            var available = useAbove ? above : below;
            _frame.style.maxWidth = Mathf.Max(0, panelSize.x - 2 * gap);
            _frame.style.maxHeight = available;
            _frame.style.left = Mathf.Clamp(target.xMin, gap, Mathf.Max(gap, panelSize.x - width - gap));
            _frame.style.top = useAbove ? Mathf.Max(gap, target.yMin - Mathf.Min(height, above) - gap) : target.yMax + gap;
        }

        private void OnPointerDown(PointerDownEvent change)
        {
            if (change.target == _backdrop)
            {
                Close();
                change.StopPropagation();
            }
        }

        private void OnKeyDown(KeyDownEvent change)
        {
            if (change.keyCode == KeyCode.Escape)
            {
                Close(true);
                change.StopPropagation();
            }
        }

        private void OnCancel(NavigationCancelEvent change)
        {
            Close(true);
            change.StopPropagation();
        }

        private void OnOwnerDetached(DetachFromPanelEvent change)
        {
            Close();
        }
    }
}
