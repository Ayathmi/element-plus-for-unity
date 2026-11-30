using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Specifies the motion axis of the carousel.</summary>
    public enum ElCarouselDirection
    {
        Horizontal,
        Vertical
    }

    /// <summary>Specifies where the slide indicators are rendered.</summary>
    public enum ElCarouselIndicators
    {
        Inside,
        Outside,
        None
    }

    /// <summary>Specifies when navigation arrows appear.</summary>
    public enum ElCarouselArrows
    {
        Hover,
        Always,
        Never
    }

    /// <summary>Specifies whether indicators select a slide on hover or on activation.</summary>
    public enum ElCarouselTrigger
    {
        Hover,
        Click
    }

    /// <summary>Displays custom, navigable, optionally auto-playing slide content.</summary>
    [UxmlElement]
    public partial class ElCarousel : VisualElement, INotifyValueChanged<int>
    {
        private readonly VisualElement _viewport = new();
        private readonly VisualElement _slides = new();
        private readonly VisualElement _indicators = new();
        private readonly Button _previous = new();
        private readonly Button _next = new();
        private ElCarouselItem[] _items = Array.Empty<ElCarouselItem>();
        private IVisualElementScheduledItem _timer;
        private ElCarouselItem _measuredSlide;
        private ElCarouselDirection _direction;
        private ElCarouselIndicators _indicatorPosition;
        private ElCarouselArrows _arrowMode;
        private int _activeIndex;
        private int _interval = 3000;
        private float _height = 240;
        private float _cardScale = 0.83f;
        private bool _hovered;
        private bool _autoPlay = true;
        private bool _card;
        private bool _loop = true;

        /// <summary>Raised with the new and previous zero-based slide indices.</summary>
        public event Action<int, int> Changed;

        /// <summary>Gets the slide container for declarative children.</summary>
        public override VisualElement contentContainer => _slides;

        /// <summary>Gets the active slide index.</summary>
        public int ActiveIndex => _activeIndex;

        /// <summary>Gets the number of registered slide elements.</summary>
        public int ItemCount => _items.Length;

        /// <summary>Gets or sets the index exposed for value binding.</summary>
        public int value
        {
            get => _activeIndex;
            set => Select(value, notify: true);
        }

        /// <summary>Gets or sets the initial zero-based slide index.</summary>
        [UxmlAttribute]
        public int InitialIndex
        {
            get => _activeIndex;
            set => SetValueWithoutNotify(value);
        }

        /// <summary>Gets or sets the viewport height. Zero measures the active slide.</summary>
        [UxmlAttribute]
        public float Height
        {
            get => _height;
            set
            {
                _height = float.IsFinite(value) ? Mathf.Max(0, value) : 240;
                ApplyPresentation();
            }
        }

        /// <summary>Gets or sets whether scheduled navigation is enabled.</summary>
        [UxmlAttribute("autoplay")]
        public bool AutoPlay
        {
            get => _autoPlay;
            set
            {
                _autoPlay = value;
                ResetTimer();
            }
        }

        /// <summary>Gets or sets the delay between automatic transitions in milliseconds.</summary>
        [UxmlAttribute]
        public int Interval
        {
            get => _interval;
            set
            {
                _interval = Mathf.Max(1, value);
                ResetTimer();
            }
        }

        /// <summary>Gets or sets whether hovering the carousel suspends automatic advance.</summary>
        [UxmlAttribute]
        public bool PauseOnHover { get; set; } = true;

        /// <summary>Gets or sets whether previous and next wrap at the ends of the slide list.</summary>
        [UxmlAttribute]
        public bool Loop
        {
            get => _loop;
            set
            {
                _loop = value;
                ApplyPresentation();
            }
        }

        /// <summary>Gets or sets the slide axis.</summary>
        [UxmlAttribute]
        public ElCarouselDirection Direction
        {
            get => _direction;
            set
            {
                _direction = value;
                ApplyPresentation();
            }
        }

        /// <summary>Gets or sets the slide indicator position.</summary>
        [UxmlAttribute]
        public ElCarouselIndicators IndicatorPosition
        {
            get => _indicatorPosition;
            set
            {
                _indicatorPosition = value;
                ApplyPresentation();
            }
        }

        /// <summary>Gets or sets when the arrows are visible.</summary>
        [UxmlAttribute]
        public ElCarouselArrows Arrow
        {
            get => _arrowMode;
            set
            {
                _arrowMode = value;
                RefreshArrows();
            }
        }

        /// <summary>Gets or sets whether hovering an indicator selects its slide.</summary>
        [UxmlAttribute]
        public ElCarouselTrigger Trigger { get; set; }

        /// <summary>Gets or sets whether adjacent slides appear as selectable cards.</summary>
        [UxmlAttribute]
        public bool Card
        {
            get => _card;
            set
            {
                _card = value;
                ApplyPresentation();
            }
        }

        /// <summary>Gets or sets the scale of inactive neighboring cards.</summary>
        [UxmlAttribute]
        public float CardScale
        {
            get => _cardScale;
            set
            {
                _cardScale = float.IsFinite(value) ? Mathf.Clamp(value, 0.1f, 1f) : 0.83f;
                ApplyPresentation();
            }
        }

        /// <summary>Creates an empty carousel with slide, indicator and navigation regions.</summary>
        public ElCarousel()
        {
            AddToClassList("el-carousel");
            focusable = true;
            _viewport.AddToClassList("el-carousel__viewport");
            _slides.AddToClassList("el-carousel__slides");
            _indicators.AddToClassList("el-carousel__indicators");
            _previous.AddToClassList("el-carousel__arrow");
            _previous.AddToClassList("el-carousel__arrow--previous");
            _previous.tooltip = "Previous slide";
            _previous.clicked += () => Previous();
            _next.AddToClassList("el-carousel__arrow");
            _next.AddToClassList("el-carousel__arrow--next");
            _next.tooltip = "Next slide";
            _next.clicked += () => Next();
            _viewport.Add(_slides);
            _viewport.Add(_previous);
            _viewport.Add(_next);
            hierarchy.Add(_viewport);
            hierarchy.Add(_indicators);
            _slides.RegisterCallback<PointerDownEvent>(OnSlideClick, TrickleDown.TrickleDown);
            RegisterCallback<AttachToPanelEvent>(OnAttach);
            RegisterCallback<DetachFromPanelEvent>(OnDetach);
            RegisterCallback<PointerEnterEvent>(OnEnter);
            RegisterCallback<PointerLeaveEvent>(OnLeave);
            RegisterCallback<KeyDownEvent>(OnKeyDown);
            ApplyPresentation();
        }

        /// <summary>Moves to the previous slide when one is available.</summary>
        public bool Previous()
        {
            return Move(-1);
        }

        /// <summary>Moves to the next slide when one is available.</summary>
        public bool Next()
        {
            return Move(1);
        }

        /// <summary>Selects a slide by its zero-based index.</summary>
        public bool SetActiveItem(int index)
        {
            EnsureItems();
            return index >= 0 && index < _items.Length && Select(index, notify: true);
        }

        /// <summary>Selects a slide by its explicit identifier or UXML name.</summary>
        public bool SetActiveItem(string itemId)
        {
            EnsureItems();
            int index = Array.FindIndex(_items, item => (item.ItemId ?? item.name) == itemId);
            return index >= 0 && Select(index, notify: true);
        }

        /// <summary>Sets a bound slide value without sending a change notification.</summary>
        public void SetValueWithoutNotify(int newValue)
        {
            Select(newValue, notify: false);
        }

        /// <summary>Refreshes the controls after slides have been added, removed or renamed.</summary>
        public void RefreshItems()
        {
            _items = _slides.Children().OfType<ElCarouselItem>().ToArray();
            if (_items.Length != 0)
            {
                _activeIndex = Mathf.Clamp(_activeIndex, 0, _items.Length - 1);
            }

            _indicators.Clear();
            for (int index = 0; index < _items.Length; index++)
            {
                int selection = index;
                Button button = new(() => SetActiveItem(selection))
                {
                    text = _items[index].Label,
                    tooltip = $"Slide {index + 1}"
                };
                button.AddToClassList("el-carousel__indicator");
                button.EnableInClassList("el-carousel__indicator--label", !string.IsNullOrEmpty(button.text));
                button.RegisterCallback<PointerEnterEvent>(_ =>
                {
                    if (Trigger == ElCarouselTrigger.Hover)
                    {
                        SetActiveItem(selection);
                    }
                });
                _indicators.Add(button);
            }

            ApplyPresentation();
            ResetTimer();
        }

        private void OnAttach(AttachToPanelEvent change)
        {
            if (change.target == this)
            {
                schedule.Execute(RefreshItems);
            }
        }

        private void OnDetach(DetachFromPanelEvent change)
        {
            if (change.target == this)
            {
                _timer?.Pause();
                _timer = null;
                _measuredSlide?.UnregisterCallback<GeometryChangedEvent>(OnSlideMeasured);
                _measuredSlide = null;
                _hovered = false;
            }
        }

        private void OnEnter(PointerEnterEvent change)
        {
            if (change.target == this)
            {
                _hovered = true;
                RefreshArrows();
            }
        }

        private void OnLeave(PointerLeaveEvent change)
        {
            if (change.target == this)
            {
                _hovered = false;
                RefreshArrows();
            }
        }

        private void OnKeyDown(KeyDownEvent change)
        {
            if (change.target != this && change.target != _previous && change.target != _next)
            {
                return;
            }

            KeyCode before = Direction == ElCarouselDirection.Horizontal ? KeyCode.LeftArrow : KeyCode.UpArrow;
            KeyCode after = Direction == ElCarouselDirection.Horizontal ? KeyCode.RightArrow : KeyCode.DownArrow;
            if (change.keyCode == before && Previous() || change.keyCode == after && Next())
            {
                change.StopPropagation();
            }
        }

        private void OnSlideClick(PointerDownEvent change)
        {
            if (!Card || change.button != 0 || change.target is not VisualElement element)
            {
                return;
            }

            ElCarouselItem item = element as ElCarouselItem ?? element.GetFirstAncestorOfType<ElCarouselItem>();
            int index = Array.IndexOf(_items, item);
            if (index >= 0 && Select(index, notify: true))
            {
                change.StopImmediatePropagation();
            }
        }

        private bool Move(int direction)
        {
            EnsureItems();
            if (_items.Length < 2)
            {
                return false;
            }

            int next = _activeIndex + direction;
            return Select(Loop ? (next + _items.Length) % _items.Length : next, notify: true);
        }

        private bool Select(int index, bool notify)
        {
            EnsureItems();
            if (_items.Length == 0)
            {
                _activeIndex = Mathf.Max(0, index);
                return false;
            }

            if (index < 0 || index >= _items.Length || index == _activeIndex)
            {
                return false;
            }

            int old = _activeIndex;
            _activeIndex = index;
            ApplyPresentation();
            if (notify)
            {
                Changed?.Invoke(index, old);
                if (panel != null)
                {
                    using ChangeEvent<int> change = ChangeEvent<int>.GetPooled(old, index);
                    change.target = this;
                    SendEvent(change);
                }
            }

            ResetTimer();
            return true;
        }

        private void EnsureItems()
        {
            if (_slides.childCount != _items.Length)
            {
                RefreshItems();
            }
        }

        private void ApplyPresentation()
        {
            bool vertical = Direction == ElCarouselDirection.Vertical;
            EnableInClassList("el-carousel--vertical", vertical);
            EnableInClassList("el-carousel--indicators-inside", IndicatorPosition == ElCarouselIndicators.Inside);
            _indicators.style.display = IndicatorPosition != ElCarouselIndicators.None && _items.Length > 1
                ? DisplayStyle.Flex : DisplayStyle.None;
            _previous.text = vertical ? "↑" : "‹";
            _next.text = vertical ? "↓" : "›";
            for (int index = 0; index < _items.Length; index++)
            {
                int distance = GetDistance(index);
                ElCarouselItem slide = _items[index];
                slide.Active = distance == 0;
                slide.EnableInClassList("el-carousel-item--active", slide.Active);
                slide.style.visibility = Mathf.Abs(distance) <= 1 ? Visibility.Visible : Visibility.Hidden;
                ConfigureSlide(slide, distance, vertical);
                _indicators[index].EnableInClassList("el-carousel__indicator--active", slide.Active);
            }

            RefreshHeight();
            RefreshArrows();
        }

        private void ConfigureSlide(ElCarouselItem slide, int distance, bool vertical)
        {
            bool scales = Card && distance != 0;
            float offset = Card ? distance * 82f : distance * 100f;
            slide.style.left = Card && !vertical ? Length.Percent(22f) : 0f;
            slide.style.top = Card && vertical ? Length.Percent(22f) : 0f;
            slide.style.width = Length.Percent(Card && !vertical ? 56f : 100f);
            slide.style.height = Height == 0f && slide.Active
                ? new StyleLength(StyleKeyword.Auto) : new StyleLength(Length.Percent(Card && vertical ? 56f : 100f));
            slide.style.translate = new Translate(Length.Percent(vertical ? 0f : offset), Length.Percent(vertical ? offset : 0f), 0f);
            float scale = scales ? CardScale : 1f;
            slide.style.scale = new Scale(new Vector3(scale, scale, 1));
            slide.style.opacity = scales ? 0.62f : 1f;
            slide.pickingMode = Card || slide.Active ? PickingMode.Position : PickingMode.Ignore;
        }

        private int GetDistance(int index)
        {
            int distance = index - _activeIndex;
            if (Loop && Mathf.Abs(distance) > _items.Length / 2f)
            {
                distance += distance < 0 ? _items.Length : -_items.Length;
            }

            return distance;
        }

        private void RefreshHeight()
        {
            _measuredSlide?.UnregisterCallback<GeometryChangedEvent>(OnSlideMeasured);
            _measuredSlide = Height == 0f && _items.Length > 0 ? _items[_activeIndex] : null;
            if (_measuredSlide != null)
            {
                _measuredSlide.RegisterCallback<GeometryChangedEvent>(OnSlideMeasured);
                if (float.IsFinite(_measuredSlide.layout.height) && _measuredSlide.layout.height > 0)
                {
                    _viewport.style.height = _measuredSlide.layout.height;
                }
            }
            else
            {
                _viewport.style.height = Height;
            }
        }

        private void OnSlideMeasured(GeometryChangedEvent change)
        {
            _viewport.style.height = change.newRect.height;
        }

        private void RefreshArrows()
        {
            bool visible = _items.Length > 1 && (Arrow == ElCarouselArrows.Always || Arrow == ElCarouselArrows.Hover && _hovered);
            _previous.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            _next.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            _previous.SetEnabled(Loop || _activeIndex > 0);
            _next.SetEnabled(Loop || _activeIndex + 1 < _items.Length);
        }

        private void ResetTimer()
        {
            _timer?.Pause();
            _timer = AutoPlay && panel != null && _items.Length > 1
                ? schedule.Execute(AutoAdvance).StartingIn(Interval).Every(Interval)
                : null;
        }

        private void AutoAdvance()
        {
            if (!PauseOnHover || !_hovered)
            {
                Next();
            }
        }
    }
}
