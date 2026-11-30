using System;
using System.Globalization;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Displays native progress with semantic color and optional numeric text.</summary>
    [UxmlElement]
    public partial class ElProgress : BindableElement, INotifyValueChanged<float>
    {
        private readonly ProgressBar _bar;
        private ElementTone _tone;
        private bool _showPercentage = true;

        /// <summary>Gets or sets the progress percentage and dispatches a change event.</summary>
        [UxmlAttribute]
        public float value
        {
            get => _bar.value;
            set
            {
                float previous = _bar.value;
                SetValueWithoutNotify(value);

                if (previous != _bar.value && panel != null)
                {
                    using var changed = ChangeEvent<float>.GetPooled(previous, _bar.value);
                    changed.target = this;
                    SendEvent(changed);
                }
            }
        }

        /// <summary>Gets or sets the indicator's semantic color.</summary>
        [UxmlAttribute]
        public ElementTone Tone
        {
            get => _tone;
            set => ElementAppearance.SetModifier(this, "el-tone--", ref _tone, value);
        }

        /// <summary>Gets or sets whether to display the progress as a percentage.</summary>
        [UxmlAttribute]
        public bool ShowPercentage
        {
            get => _showPercentage;
            set
            {
                _showPercentage = value;
                RefreshTitle();
            }
        }

        /// <summary>Creates a progress bar spanning zero to one hundred.</summary>
        public ElProgress()
        {
            AddToClassList("el-progress");
            _bar = new ProgressBar { lowValue = 0f, highValue = 100f };
            hierarchy.Add(_bar);
            Tone = ElementTone.Primary;
            RefreshTitle();
        }

        /// <summary>Updates the bar and its label without dispatching a value change event.</summary>
        public void SetValueWithoutNotify(float newValue)
        {
            _bar.SetValueWithoutNotify(Math.Clamp(newValue, 0f, 100f));
            RefreshTitle();
        }

        /// <summary>Formats the current progress for the label.</summary>
        private void RefreshTitle()
        {
            float fraction = value / 100f;
            _bar.title = _showPercentage ? fraction.ToString("P0", CultureInfo.CurrentCulture) : string.Empty;
        }
    }

    /// <summary>Controls the placeholder shape in a skeleton.</summary>
    public enum ElementSkeletonShape
    {
        Text,
        Circle,
        Rectangle
    }

    /// <summary>Displays a placeholder until the real content is ready.</summary>
    [UxmlElement]
    public partial class ElSkeleton : VisualElement
    {
        private readonly VisualElement _placeholders;
        private readonly VisualElement _content;
        private int _rows;
        private bool _loading;

        /// <inheritdoc />
        public override VisualElement contentContainer => _content;

        /// <summary>Gets or sets the generated number of placeholder rows.</summary>
        [UxmlAttribute]
        public int Rows
        {
            get => _rows;
            set
            {
                _rows = Math.Clamp(value, 0, 64);
                _placeholders.Clear();

                for (int i = 0; i < _rows; i++)
                {
                    _placeholders.Add(new ElSkeletonItem());
                }
            }
        }

        /// <summary>Gets or sets whether to show placeholders in place of the content.</summary>
        [UxmlAttribute]
        public bool Loading
        {
            get => _loading;
            set
            {
                _loading = value;
                _placeholders.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
                _content.style.display = value ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }

        /// <summary>Creates the content and placeholder regions.</summary>
        public ElSkeleton()
        {
            AddToClassList("el-skeleton");
            _placeholders = new VisualElement { pickingMode = PickingMode.Ignore };
            _content = new VisualElement();
            hierarchy.Add(_placeholders);
            hierarchy.Add(_content);
            Rows = 3;
            Loading = true;
        }
    }

    /// <summary>Renders one configurable placeholder for loading content.</summary>
    [UxmlElement]
    public partial class ElSkeletonItem : VisualElement
    {
        private ElementSkeletonShape _shape;

        /// <summary>Gets or sets the placeholder shape.</summary>
        [UxmlAttribute]
        public ElementSkeletonShape Shape
        {
            get => _shape;
            set => ElementAppearance.SetModifier(this, "el-skeleton-item--", ref _shape, value);
        }

        /// <summary>Creates a text placeholder.</summary>
        public ElSkeletonItem()
        {
            AddToClassList("el-skeleton-item");
            pickingMode = PickingMode.Ignore;
            Shape = ElementSkeletonShape.Text;
        }
    }

    /// <summary>Formats a numeric statistic with a heading, prefix, and suffix.</summary>
    [UxmlElement]
    public partial class ElStatistic : VisualElement
    {
        private readonly Label _title;
        private readonly Label _formatted;
        private double _value;
        private string _format = "N0";
        private string _prefix;
        private string _suffix;

        /// <summary>Gets or sets the heading.</summary>
        [UxmlAttribute]
        public string Title
        {
            get => _title.text;
            set => _title.text = value;
        }

        /// <summary>Gets or sets the value that the statistic displays.</summary>
        [UxmlAttribute]
        public double Value
        {
            get => _value;
            set
            {
                _value = value;
                RefreshValue();
            }
        }

        /// <summary>Gets or sets a .NET numeric format string.</summary>
        [UxmlAttribute]
        public string Format
        {
            get => _format;
            set
            {
                _format = value;
                RefreshValue();
            }
        }

        /// <summary>Gets or sets the text preceding the number.</summary>
        [UxmlAttribute]
        public string Prefix
        {
            get => _prefix;
            set
            {
                _prefix = value;
                RefreshValue();
            }
        }

        /// <summary>Gets or sets the text following the number.</summary>
        [UxmlAttribute]
        public string Suffix
        {
            get => _suffix;
            set
            {
                _suffix = value;
                RefreshValue();
            }
        }

        /// <summary>Creates a statistic using the current culture for numeric formatting.</summary>
        public ElStatistic()
        {
            AddToClassList("el-statistic");
            _title = new Label();
            _title.AddToClassList("el-statistic__title");
            _formatted = new Label();
            _formatted.AddToClassList("el-statistic__value");
            hierarchy.Add(_title);
            hierarchy.Add(_formatted);
            RefreshValue();
        }

        /// <summary>Refreshes the formatted number.</summary>
        internal void RefreshValue()
        {
            _formatted.text = _prefix + _value.ToString(_format, ElConfigProvider.GetCulture(this)) + _suffix;
        }
    }

    /// <summary>Displays time remaining until a UTC deadline.</summary>
    [UxmlElement]
    public partial class ElCountdown : Label
    {
        /// <summary>Raised when the active countdown reaches zero.</summary>
        public event Action Finished;

        private readonly IVisualElementScheduledItem _ticker;
        private DateTimeOffset? _deadline;
        private int _durationSeconds;
        private string _format = @"hh\:mm\:ss";

        /// <summary>Gets the remaining time measured against the current UTC clock.</summary>
        public TimeSpan Remaining
        {
            get
            {
                TimeSpan remaining = _deadline.GetValueOrDefault() - DateTimeOffset.UtcNow;
                return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
            }
        }

        /// <summary>Gets or sets a duration in whole seconds and starts the countdown.</summary>
        [UxmlAttribute]
        public int DurationSeconds
        {
            get => _durationSeconds;
            set
            {
                _durationSeconds = Math.Max(value, 0);
                Start(DateTimeOffset.UtcNow.AddSeconds(_durationSeconds));
            }
        }

        /// <summary>Gets or sets a .NET TimeSpan format string.</summary>
        [UxmlAttribute]
        public string Format
        {
            get => _format;
            set
            {
                _format = value;
                UpdateText();
            }
        }

        /// <summary>Creates a countdown label without a running deadline.</summary>
        public ElCountdown()
        {
            AddToClassList("el-countdown");
            _ticker = schedule.Execute(UpdateClock).Every(100);
            _ticker.Pause();
            UpdateText();
        }

        /// <summary>Starts or replaces the countdown deadline.</summary>
        public void Start(DateTimeOffset deadline)
        {
            _deadline = deadline;
            _ticker.Resume();
            UpdateClock();
        }

        /// <summary>Cancels the countdown and resets its displayed time.</summary>
        public void Stop()
        {
            _deadline = null;
            _ticker.Pause();
            UpdateText();
        }

        /// <summary>Updates the label and notifies consumers when the deadline is reached.</summary>
        private void UpdateClock()
        {
            UpdateText();

            if (_deadline.HasValue && Remaining == TimeSpan.Zero)
            {
                _deadline = null;
                _ticker.Pause();
                Finished?.Invoke();
            }
        }

        /// <summary>Rounds positive time up to the next second for display.</summary>
        internal void UpdateText()
        {
            TimeSpan displayed = TimeSpan.FromSeconds(Math.Ceiling(Remaining.TotalSeconds));
            text = displayed.ToString(_format, ElConfigProvider.GetCulture(this));
        }
    }

    /// <summary>Arranges timeline entries in chronological or reverse order.</summary>
    [UxmlElement]
    public partial class ElTimeline : VisualElement
    {
        /// <summary>Gets or sets whether to reverse the timeline's display order.</summary>
        [UxmlAttribute]
        public bool Reverse
        {
            get => ClassListContains("el-timeline--reverse");
            set => EnableInClassList("el-timeline--reverse", value);
        }

        /// <summary>Creates a timeline for nested entries.</summary>
        public ElTimeline()
        {
            AddToClassList("el-timeline");
        }
    }

    /// <summary>Displays a timeline marker, timestamp, and entry content.</summary>
    [UxmlElement]
    public partial class ElTimelineItem : VisualElement
    {
        private readonly Label _timestamp;
        private readonly VisualElement _body;
        private ElementTone _tone;

        /// <inheritdoc />
        public override VisualElement contentContainer => _body;

        /// <summary>Gets or sets the displayed timestamp.</summary>
        [UxmlAttribute]
        public string Timestamp
        {
            get => _timestamp.text;
            set => _timestamp.text = value;
        }

        /// <summary>Gets or sets the marker color.</summary>
        [UxmlAttribute]
        public ElementTone Tone
        {
            get => _tone;
            set => ElementAppearance.SetModifier(this, "el-tone--", ref _tone, value);
        }

        /// <summary>Creates the marker and entry slots.</summary>
        public ElTimelineItem()
        {
            AddToClassList("el-timeline-item");
            var marker = new VisualElement { pickingMode = PickingMode.Ignore };
            marker.AddToClassList("el-timeline-item__marker");
            _timestamp = new Label();
            _timestamp.AddToClassList("el-timeline-item__time");
            _body = new VisualElement();
            hierarchy.Add(marker);
            hierarchy.Add(_timestamp);
            hierarchy.Add(_body);
            Tone = ElementTone.Primary;
        }
    }
}
