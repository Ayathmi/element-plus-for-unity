using System;
using System.Globalization;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Renders Element Plus inline text with a native label.</summary>
    /// <remarks>Text remains a UI Toolkit label. Rich-text line limits use clipping to preserve complete markup.</remarks>
    [UxmlElement]
    public partial class ElText : Label
    {
        private ElementTone _tone;
        private ElementSize _size;
        private string _source;
        private int _lineClamp;
        private bool _limitedRichText;

        /// <summary>Gets or sets the semantic color.</summary>
        [UxmlAttribute]
        public ElementTone Tone
        {
            get => _tone;
            set => ElementAppearance.SetModifier(this, "el-tone--", ref _tone, value);
        }

        /// <summary>Gets or sets the text size.</summary>
        [UxmlAttribute]
        public ElementSize Size
        {
            get => _size;
            set
            {
                ElementAppearance.SetModifier(this, "el-size--", ref _size, value);
                schedule.Execute(ApplyText);
            }
        }

        /// <summary>Gets or sets the complete string while the label renders the configured visible portion.</summary>
        public override string text
        {
            get => _source ?? base.text;
            set
            {
                _source = value ?? string.Empty;
                ApplyText();
            }
        }

        /// <summary>Gets or sets whether the label truncates to a single line.</summary>
        [UxmlAttribute]
        public bool Truncated
        {
            get => ClassListContains("el-text--truncated");
            set
            {
                EnableInClassList("el-text--truncated", value);
                UpdateOverflow();
            }
        }

        /// <summary>Gets or sets the maximum displayed lines. Zero keeps unrestricted wrapping.</summary>
        [UxmlAttribute]
        public int LineClamp
        {
            get => _lineClamp;
            set
            {
                _lineClamp = Math.Max(0, value);
                UpdateOverflow();
            }
        }

        /// <summary>Gets or sets whether native single-line truncation shows the full text as a tooltip.</summary>
        [UxmlAttribute]
        public bool TooltipWhenElided
        {
            get => displayTooltipWhenElided;
            set => displayTooltipWhenElided = value;
        }

        /// <summary>Creates a native label with Element Plus modifiers.</summary>
        public ElText()
        {
            AddToClassList("el-text");
            Tone = ElementTone.Default;
            Size = ElementSize.Default;
            RegisterCallback<GeometryChangedEvent>(_ => ApplyText());
        }

        private void UpdateOverflow()
        {
            EnableInClassList("el-text--single-line", Truncated || _lineClamp == 1);
            EnableInClassList("el-text--clamped", !Truncated && _lineClamp > 1);
            ApplyText();
        }

        private void ApplyText()
        {
            string display = _source ?? base.text;
            float width = contentRect.width;
            if (ClassListContains("el-text--clamped") && panel != null && width > 0 && !string.IsNullOrEmpty(display))
            {
                float firstLine = MeasureHeight("Ag", width);
                float lineStep = MeasureHeight("Ag\nAg", width) - firstLine;
                if (lineStep > 0)
                {
                    float limit = firstLine + lineStep * (_lineClamp - 1) + 0.5f;
                    if (enableRichText && display.Contains("<"))
                    {
                        style.maxHeight = limit;
                        _limitedRichText = true;
                        SetRenderedText(display);
                        return;
                    }

                    if (MeasureHeight(display, width) > limit)
                    {
                        display = Shorten(display, width, limit);
                    }
                }
            }

            if (_limitedRichText)
            {
                style.maxHeight = StyleKeyword.Null;
                _limitedRichText = false;
            }

            SetRenderedText(display);
        }

        private float MeasureHeight(string content, float width)
        {
            return MeasureTextSize(content, width, MeasureMode.Exactly, 0, MeasureMode.Undefined).y;
        }

        private string Shorten(string source, float width, float height)
        {
            int[] boundaries = StringInfo.ParseCombiningCharacters(source);
            int low = 0;
            int high = boundaries.Length - 1;
            while (low < high)
            {
                int middle = low + (high - low + 1) / 2;
                string candidate = source.Substring(0, boundaries[middle]).TrimEnd() + "…";
                if (MeasureHeight(candidate, width) <= height)
                {
                    low = middle;
                }
                else
                {
                    high = middle - 1;
                }
            }

            return source.Substring(0, boundaries[low]).TrimEnd() + "…";
        }

        private void SetRenderedText(string display)
        {
            if (!string.Equals(base.text, display, StringComparison.Ordinal))
            {
                base.text = display;
            }
        }
    }
}
