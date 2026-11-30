using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Guides a user through targets on an attached UI Toolkit panel.</summary>
    [UxmlElement]
    public partial class ElTour : VisualElement, INotifyValueChanged<int>
    {
        private readonly VisualElement _steps = new();
        private readonly OverlayPortalSurface _surface = new();
        private readonly VisualElement _card = new();
        private readonly VisualElement _arrow = new();
        private readonly VisualElement _targetBlocker = new();
        private readonly VisualElement _outline = new();
        private readonly VisualElement _customHeader = new();
        private readonly VisualElement _customBody = new();
        private readonly VisualElement _indicators = new();
        private readonly VisualElement[] _maskPanels = { new(), new(), new(), new() };
        private readonly Label _title = new();
        private readonly Label _description = new();
        private readonly ElButton _close = new();
        private readonly ElButton _previous = new();
        private readonly ElButton _next = new();
        private IVisualElementScheduledItem _followTarget;
        private VisualElement _root;
        private VisualElement _panelRoot;
        private VisualElement _target;
        private VisualElement _previousFocus;
        private ElTourStep _activeStep;
        private int _current;
        private bool _open;

        /// <summary>Raised after switching to a different step.</summary>
        public event Action<int> Changed;

        /// <summary>Raised with the current step index after dismissal.</summary>
        public event Action<int> Closed;

        /// <summary>Raised after advancing from the final step.</summary>
        public event Action Finished;

        /// <summary>Gets the collection of declarative tour steps.</summary>
        public override VisualElement contentContainer => _steps;

        /// <summary>Gets the panel-mounted guide card for additional styling.</summary>
        public VisualElement Card => _card;

        /// <summary>Gets the element used as the current anchor.</summary>
        public VisualElement ResolvedTarget => _target;

        /// <summary>Gets the approximate bounds of the open guide card in panel coordinates.</summary>
        public Rect PopupBounds => _card.worldBound;

        /// <summary>Gets the number of available steps.</summary>
        public int StepCount => _steps.Children().OfType<ElTourStep>().Count();

        /// <summary>Gets or sets the optional attached host for the guide overlay.</summary>
        public VisualElement AppendTo { get; set; }

        /// <summary>Gets or sets a factory for custom indicators with a zero-based step index and a step count.</summary>
        public Func<int, int, VisualElement> BuildIndicator { get; set; }

        /// <summary>Gets or sets the bindable current step index.</summary>
        public int value
        {
            get => Current;
            set => Current = value;
        }

        /// <summary>Gets or sets the current step index.</summary>
        [UxmlAttribute]
        public int Current
        {
            get => _current;
            set => SetCurrent(value, notify: true);
        }

        /// <summary>Gets or sets whether the guide is visible.</summary>
        [UxmlAttribute]
        public bool Open
        {
            get => _open;
            set
            {
                if (value == _open)
                {
                    return;
                }

                if (value)
                {
                    _open = true;
                    Mount();
                }
                else
                {
                    Close();
                }
            }
        }

        /// <summary>Gets or sets the requested placement for steps that inherit it.</summary>
        [UxmlAttribute]
        public ElTourPlacement Placement { get; set; } = ElTourPlacement.Bottom;

        /// <summary>Gets or sets whether unhighlighted areas are shaded and blocked.</summary>
        [UxmlAttribute]
        public bool Mask { get; set; } = true;

        /// <summary>Gets or sets the shading color used outside the highlight.</summary>
        [UxmlAttribute]
        public Color MaskColor { get; set; } = new(0f, 0f, 0f, 0.5f);

        /// <summary>Gets or sets the padding in panel units around the target.</summary>
        [UxmlAttribute]
        public float Gap { get; set; } = 6f;

        /// <summary>Gets or sets the highlight outline's radius in panel units.</summary>
        [UxmlAttribute]
        public float GapRadius { get; set; } = 2f;

        /// <summary>Gets or sets whether to use a primary guide surface.</summary>
        [UxmlAttribute]
        public bool Primary { get; set; }

        /// <summary>Gets or sets whether to render a directional arrow.</summary>
        [UxmlAttribute]
        public bool ShowArrow { get; set; } = true;

        /// <summary>Gets or sets whether to render a close control.</summary>
        [UxmlAttribute]
        public bool ShowClose { get; set; } = true;

        /// <summary>Gets or sets whether Escape or a navigation cancel closes the guide.</summary>
        [UxmlAttribute]
        public bool CloseOnPressEscape { get; set; } = true;

        /// <summary>Gets or sets whether the highlighted element can receive pointer input.</summary>
        [UxmlAttribute]
        public bool TargetAreaClickable { get; set; } = true;

        /// <summary>Gets or sets whether an enclosing ScrollView brings the target into view.</summary>
        [UxmlAttribute]
        public bool ScrollIntoView { get; set; } = true;

        /// <summary>Creates a closed tour with a card, a mask and keyboard-accessible actions.</summary>
        public ElTour()
        {
            style.display = DisplayStyle.None;
            hierarchy.Add(_steps);
            _surface.Origin = this;
            _surface.pickingMode = PickingMode.Ignore;
            _surface.AddToClassList("el-tour");
            _card.AddToClassList("el-tour__card");
            _card.focusable = true;
            _card.tabIndex = -1;
            _arrow.AddToClassList("el-tour__arrow");
            _arrow.pickingMode = PickingMode.Ignore;
            _outline.AddToClassList("el-tour__outline");
            _outline.pickingMode = PickingMode.Ignore;
            _targetBlocker.AddToClassList("el-tour__target-blocker");
            foreach (VisualElement rectangle in _maskPanels)
            {
                rectangle.AddToClassList("el-tour__mask");
                _surface.Add(rectangle);
            }

            _surface.Add(_targetBlocker);
            _surface.Add(_outline);
            _surface.Add(_arrow);
            _surface.Add(_card);
            BuildCard();
            RegisterCallback<AttachToPanelEvent>(OnAttach);
            RegisterCallback<DetachFromPanelEvent>(OnDetach);
        }

        /// <summary>Starts an available step of the tour.</summary>
        public bool Start(int index = 0)
        {
            if (index < 0 || index >= StepCount)
            {
                return false;
            }

            Current = index;
            Open = true;
            return true;
        }

        /// <summary>Dismisses the guide and restores focus to its original element.</summary>
        public bool Close()
        {
            if (!_open)
            {
                return false;
            }

            ElTourStep step = _activeStep;
            _open = false;
            Unmount(restoreFocus: true);
            step?.NotifyClosed();
            Closed?.Invoke(_current);
            return true;
        }

        /// <summary>Moves backward if a previous step exists.</summary>
        public bool Previous()
        {
            if (!_open || _current == 0)
            {
                return false;
            }

            Current--;
            return true;
        }

        /// <summary>Advances the tour or finishes it after the final step.</summary>
        public bool Next()
        {
            if (!_open || StepCount == 0)
            {
                return false;
            }

            if (_current + 1 < StepCount)
            {
                Current++;
            }
            else
            {
                Close();
                Finished?.Invoke();
            }

            return true;
        }

        /// <summary>Reapplies active step properties after a programmatic update.</summary>
        public void Refresh()
        {
            if (_root != null)
            {
                RenderStep();
            }
        }

        /// <summary>Sets the step without dispatching binding or step-change events.</summary>
        public void SetValueWithoutNotify(int newValue)
        {
            SetCurrent(newValue, notify: false);
        }

        private void BuildCard()
        {
            var header = new VisualElement();
            header.AddToClassList("el-tour__header");
            _title.AddToClassList("el-tour__title");
            _description.AddToClassList("el-tour__description");
            _close.text = "×";
            _close.tooltip = "Close";
            _close.Appearance = ElementButtonAppearance.Text;
            _close.AddToClassList("el-tour__close");
            _close.clicked += () => Close();
            header.Add(_title);
            header.Add(_close);
            _card.Add(header);
            _card.Add(_customHeader);
            _card.Add(_description);
            _card.Add(_customBody);

            var footer = new VisualElement();
            footer.AddToClassList("el-tour__footer");
            _indicators.AddToClassList("el-tour__indicators");
            footer.Add(_indicators);
            _previous.clicked += () => Previous();
            _next.Tone = ElementTone.Primary;
            _next.clicked += () => Next();
            footer.Add(_previous);
            footer.Add(_next);
            _card.Add(footer);
        }

        private void OnAttach(AttachToPanelEvent change)
        {
            if (change.target == this && _open)
            {
                schedule.Execute(Mount);
            }
        }

        private void OnDetach(DetachFromPanelEvent change)
        {
            if (change.target == this)
            {
                Unmount(restoreFocus: false);
            }
        }

        private void Mount()
        {
            var panelRoot = panel?.visualTree;
            if (!_open || panelRoot == null || _root != null || StepCount == 0)
            {
                return;
            }

            _root = AppendTo?.panel == panel ? AppendTo : panelRoot;
            _panelRoot = panelRoot;
            _previousFocus = panel.focusController.focusedElement as VisualElement;
            OverlayPortal.CopyStyles(this, _surface);
            _root.Add(_surface);
            panelRoot.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            panelRoot.RegisterCallback<NavigationCancelEvent>(OnNavigationCancel, TrickleDown.TrickleDown);
            _followTarget = _surface.schedule.Execute(UpdateLayout).Every(34);
            RenderStep();
        }

        private void Unmount(bool restoreFocus)
        {
            if (_root == null)
            {
                return;
            }

            _followTarget?.Pause();
            _followTarget = null;
            _panelRoot?.UnregisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            _panelRoot?.UnregisterCallback<NavigationCancelEvent>(OnNavigationCancel, TrickleDown.TrickleDown);
            _panelRoot = null;
            _activeStep?.RestoreContent();
            _surface.RemoveFromHierarchy();
            _root = null;
            _activeStep = null;
            _target = null;
            if (restoreFocus && _previousFocus?.panel != null)
            {
                _previousFocus.Focus();
            }

            _previousFocus = null;
        }

        private void SetCurrent(int requested, bool notify)
        {
            int count = StepCount;
            int next = count == 0 ? Mathf.Max(0, requested) : Mathf.Clamp(requested, 0, count - 1);
            if (next == _current)
            {
                return;
            }

            int previous = _current;
            _current = next;
            Refresh();
            if (notify)
            {
                Changed?.Invoke(_current);
                if (panel != null)
                {
                    using ChangeEvent<int> change = ChangeEvent<int>.GetPooled(previous, _current);
                    change.target = this;
                    SendEvent(change);
                }
            }
        }

        private void RenderStep()
        {
            ElTourStep[] steps = _steps.Children().OfType<ElTourStep>().ToArray();
            _activeStep?.RestoreContent();
            if (steps.Length == 0)
            {
                Close();
                return;
            }

            _current = Mathf.Clamp(_current, 0, steps.Length - 1);
            _activeStep = steps[_current];
            _target = _activeStep.TargetResolver?.Invoke() ?? _activeStep.Target;
            if (_target == null && !string.IsNullOrEmpty(_activeStep.TargetName))
            {
                _target = panel.visualTree.Q(_activeStep.TargetName);
            }

            if (_target != null && Resolve(_activeStep.ScrollIntoView, ScrollIntoView))
            {
                _target.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(_target);
            }

            _title.text = _activeStep.Title;
            _description.text = _activeStep.Description;
            _description.style.display = string.IsNullOrEmpty(_description.text) ? DisplayStyle.None : DisplayStyle.Flex;
            _customHeader.Add(_activeStep.Header);
            _customBody.Add(_activeStep.contentContainer);
            _close.style.display = Resolve(_activeStep.ShowClose, ShowClose) ? DisplayStyle.Flex : DisplayStyle.None;
            _previous.style.display = _current > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _previous.text = _activeStep.PreviousText ?? "Previous";
            _next.text = _activeStep.NextText ?? (_current == steps.Length - 1 ? "Finish" : "Next");
            _surface.EnableInClassList("el-tour--primary", Resolve(_activeStep.Primary, Primary));
            RefreshIndicators(steps.Length);
            UpdateLayout();
            _surface.schedule.Execute(() =>
            {
                if (_surface.panel != null)
                {
                    _next.Focus();
                }
            });
        }

        private void RefreshIndicators(int count)
        {
            _indicators.Clear();
            VisualElement custom = BuildIndicator?.Invoke(_current, count);
            if (custom != null)
            {
                _indicators.Add(custom);
                return;
            }

            for (int index = 0; index < count; index++)
            {
                var dot = new VisualElement { pickingMode = PickingMode.Ignore };
                dot.AddToClassList("el-tour__indicator");
                dot.EnableInClassList("el-tour__indicator--current", index == _current);
                _indicators.Add(dot);
            }
        }

        private void UpdateLayout()
        {
            if (_activeStep == null || !float.IsFinite(_surface.layout.width) || _surface.layout.width <= 0f)
            {
                return;
            }

            var viewport = new Rect(Vector2.zero, _surface.layout.size);
            bool hasTarget = _target != null && _target.panel == _surface.panel && IsDisplayed(_target);
            Rect highlight = default;
            if (hasTarget)
            {
                Rect bounds = _surface.WorldToLocal(_target.worldBound);
                float gap = Mathf.Max(0f, Gap);
                highlight = Rect.MinMaxRect(
                    Mathf.Clamp(bounds.xMin - gap, 0, viewport.width), Mathf.Clamp(bounds.yMin - gap, 0, viewport.height),
                    Mathf.Clamp(bounds.xMax + gap, 0, viewport.width), Mathf.Clamp(bounds.yMax + gap, 0, viewport.height));
                hasTarget = highlight.width > 0f && highlight.height > 0f;
            }

            DrawMask(viewport, highlight, hasTarget);
            PositionCard(viewport, highlight, hasTarget);
        }

        private void DrawMask(Rect viewport, Rect hole, bool hasTarget)
        {
            bool masked = Resolve(_activeStep.Mask, Mask);
            foreach (VisualElement rectangle in _maskPanels)
            {
                rectangle.style.backgroundColor = MaskColor;
                rectangle.style.display = masked ? DisplayStyle.Flex : DisplayStyle.None;
            }

            _outline.style.display = masked && hasTarget ? DisplayStyle.Flex : DisplayStyle.None;
            _targetBlocker.style.display = masked && hasTarget && !TargetAreaClickable ? DisplayStyle.Flex : DisplayStyle.None;
            if (!masked)
            {
                return;
            }

            if (!hasTarget)
            {
                Place(_maskPanels[0], viewport);
                for (int index = 1; index < _maskPanels.Length; index++)
                {
                    _maskPanels[index].style.display = DisplayStyle.None;
                }

                return;
            }

            Place(_maskPanels[0], Rect.MinMaxRect(0, 0, viewport.width, hole.yMin));
            Place(_maskPanels[1], Rect.MinMaxRect(0, hole.yMax, viewport.width, viewport.height));
            Place(_maskPanels[2], Rect.MinMaxRect(0, hole.yMin, hole.xMin, hole.yMax));
            Place(_maskPanels[3], Rect.MinMaxRect(hole.xMax, hole.yMin, viewport.width, hole.yMax));
            Place(_outline, hole);
            Place(_targetBlocker, hole);
            float radius = Mathf.Max(0f, GapRadius);
            _outline.style.borderTopLeftRadius = radius;
            _outline.style.borderTopRightRadius = radius;
            _outline.style.borderBottomLeftRadius = radius;
            _outline.style.borderBottomRightRadius = radius;
        }

        private void PositionCard(Rect viewport, Rect target, bool hasTarget)
        {
            const float margin = 8f;
            _card.style.maxWidth = Mathf.Max(0, viewport.width - margin * 2);
            _card.style.maxHeight = Mathf.Max(0, viewport.height - margin * 2);
            Vector2 size = _card.layout.size;
            if (!float.IsFinite(size.x) || !float.IsFinite(size.y) || size.x <= 0 || size.y <= 0)
            {
                return;
            }

            _arrow.style.display = hasTarget && Resolve(_activeStep.ShowArrow, ShowArrow) ? DisplayStyle.Flex : DisplayStyle.None;
            if (!hasTarget)
            {
                _card.style.left = viewport.center.x - size.x / 2;
                _card.style.top = viewport.center.y - size.y / 2;
                return;
            }

            ElTourPlacement placement = _activeStep.Placement == ElTourPlacement.Inherit ? Placement : _activeStep.Placement;
            Rect position = ElTourPosition.Place(viewport, target, size, placement, out Vector2 arrow);
            _card.style.left = position.x;
            _card.style.top = position.y;
            _arrow.style.left = arrow.x - 5f;
            _arrow.style.top = arrow.y - 5f;
        }

        private void OnKeyDown(KeyDownEvent key)
        {
            if (!IsTopmost())
            {
                return;
            }

            if (key.keyCode == KeyCode.Escape && CloseOnPressEscape)
            {
                Close();
                key.StopImmediatePropagation();
                return;
            }

            if (key.keyCode == KeyCode.Tab && Resolve(_activeStep.Mask, Mask))
            {
                FocusAction(key.shiftKey);
                panel.focusController.IgnoreEvent(key);
                key.StopImmediatePropagation();
                return;
            }

            var focused = panel.focusController.focusedElement as VisualElement;
            if ((focused == _card || focused == _next || focused == _previous || focused == _close) &&
                (key.keyCode == KeyCode.LeftArrow || key.keyCode == KeyCode.RightArrow))
            {
                if (key.keyCode == KeyCode.LeftArrow)
                {
                    Previous();
                }
                else
                {
                    Next();
                }

                key.StopImmediatePropagation();
            }
        }

        private void OnNavigationCancel(NavigationCancelEvent change)
        {
            if (CloseOnPressEscape && IsTopmost())
            {
                Close();
                change.StopImmediatePropagation();
            }
        }

        private void FocusAction(bool moveBackward)
        {
            List<VisualElement> actions = _card.Query<VisualElement>().ToList()
                .Where(element => element.focusable && element.tabIndex >= 0 && element.enabledInHierarchy && IsDisplayed(element))
                .ToList();
            if (actions.Count == 0)
            {
                _card.Focus();
                return;
            }

            int focused = actions.IndexOf(panel.focusController.focusedElement as VisualElement);
            int index = focused < 0 ? (moveBackward ? actions.Count - 1 : 0)
                : (focused + (moveBackward ? -1 : 1) + actions.Count) % actions.Count;
            actions[index].Focus();
        }

        private bool IsTopmost()
        {
            return _activeStep != null && _root != null && _root.childCount > 0 && _root[_root.childCount - 1] == _surface;
        }

        private static bool Resolve(ElTourOption choice, bool fallback)
        {
            return choice == ElTourOption.Inherit ? fallback : choice == ElTourOption.Enabled;
        }

        private static bool IsDisplayed(VisualElement element)
        {
            for (VisualElement current = element; current != null; current = current.parent)
            {
                if (current.resolvedStyle.display == DisplayStyle.None || current.resolvedStyle.visibility == Visibility.Hidden)
                {
                    return false;
                }
            }

            return true;
        }

        private static void Place(VisualElement element, Rect bounds)
        {
            element.style.left = bounds.x;
            element.style.top = bounds.y;
            element.style.width = bounds.width;
            element.style.height = bounds.height;
        }
    }
}
