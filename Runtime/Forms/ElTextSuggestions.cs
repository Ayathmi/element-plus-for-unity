using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Matches typed text against options and exposes a keyboard-operable suggestion list.</summary>
    [UxmlElement]
    public partial class ElAutocomplete : BindableElement, INotifyValueChanged<string>
    {
        /// <summary>Raised when the user chooses a suggested option.</summary>
        public event Action<string> SuggestionSelected;

        private readonly ElInput _input;
        private readonly ScrollView _suggestions;
        private readonly List<Button> _visible = new List<Button>();
        private string[] _options = Array.Empty<string>();
        private int _active = -1;
        private int _maximumSuggestions = 8;
        private int _replaceStart;
        private int _replaceEnd;

        /// <summary>Gets or sets the entered text.</summary>
        [UxmlAttribute]
        public string value
        {
            get => _input.value;
            set
            {
                string previous = _input.value;
                SetValueWithoutNotify(value);
                NotifyChange(previous);
            }
        }

        /// <summary>Gets or sets the comma-separated UXML suggestions.</summary>
        [UxmlAttribute]
        public string Suggestions
        {
            get => string.Join(",", _options);
            set => SetOptions((value ?? string.Empty).Split(','));
        }

        /// <summary>Gets or sets the prompt displayed before typing.</summary>
        [UxmlAttribute]
        public string Hint
        {
            get => _input.Hint;
            set => _input.Hint = value;
        }

        /// <summary>Gets or sets the maximum number of suggestions rendered in the list.</summary>
        [UxmlAttribute]
        public int MaximumSuggestions
        {
            get => _maximumSuggestions;
            set
            {
                _maximumSuggestions = Math.Clamp(value, 1, 128);
                CloseSuggestions();
            }
        }

        /// <summary>Creates the input and suggestion view.</summary>
        public ElAutocomplete()
        {
            AddToClassList("el-autocomplete");
            _input = new ElInput();
            _input.RegisterValueChangedCallback(OnInputChanged);
            _input.RegisterCallback<KeyDownEvent>(OnInputKey, TrickleDown.TrickleDown);
            _suggestions = new ScrollView();
            _suggestions.AddToClassList("el-autocomplete__suggestions");
            hierarchy.Add(_input);
            hierarchy.Add(_suggestions);
            RegisterCallback<FocusOutEvent>(OnFocusOut);
            CloseSuggestions();
        }

        /// <summary>Replaces the list of choices with unique, nonempty items.</summary>
        public void SetOptions(IEnumerable<string> options)
        {
            ArgumentNullException.ThrowIfNull(options);
            _options = options.Where(option => !string.IsNullOrWhiteSpace(option))
                .Select(option => option.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            CloseSuggestions();
        }

        /// <summary>Updates the text without notifying consumers.</summary>
        public void SetValueWithoutNotify(string newValue)
        {
            _input.SetValueWithoutNotify(newValue ?? string.Empty);
            CloseSuggestions();
        }

        /// <summary>Opens the matching suggestions for the current input and caret.</summary>
        public void OpenSuggestions()
        {
            string input = _input.value;
            int caret = Math.Clamp(_input.textSelection.cursorIndex, 0, input.Length);

            if (!TryGetSearch(input, caret, out string search, out _replaceStart, out _replaceEnd))
            {
                CloseSuggestions();
                return;
            }

            _suggestions.Clear();
            _visible.Clear();
            _active = -1;

            foreach (string option in _options.Where(text => text.Contains(search, StringComparison.OrdinalIgnoreCase))
                .Take(_maximumSuggestions))
            {
                var button = new Button(() => SelectSuggestion(option)) { text = option };
                button.AddToClassList("el-autocomplete__option");
                _visible.Add(button);
                _suggestions.Add(button);
            }

            _suggestions.style.display = _visible.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Closes the suggestion menu and clears its transient state.</summary>
        public void CloseSuggestions()
        {
            _suggestions.style.display = DisplayStyle.None;
            _suggestions.Clear();
            _visible.Clear();
            _active = -1;
        }

        /// <summary>Identifies the text replaced when a suggestion is selected.</summary>
        protected virtual bool TryGetSearch(string input, int caret, out string search, out int start, out int end)
        {
            search = input;
            start = 0;
            end = input.Length;
            return true;
        }

        /// <summary>Formats the chosen option before inserting it.</summary>
        protected virtual string FormatSelection(string option)
        {
            return option;
        }

        /// <summary>Refreshes the menu and republishes the native child change from the composite field.</summary>
        private void OnInputChanged(ChangeEvent<string> change)
        {
            change.StopPropagation();
            OpenSuggestions();
            NotifyChange(change.previousValue);
        }

        /// <summary>Reports a value change from the public control.</summary>
        private void NotifyChange(string previous)
        {
            if (panel != null && previous != _input.value)
            {
                using var change = ChangeEvent<string>.GetPooled(previous, _input.value);
                change.target = this;
                SendEvent(change);
            }
        }

        /// <summary>Moves the active option or commits it without requiring pointer input.</summary>
        private void OnInputKey(KeyDownEvent eventData)
        {
            switch (eventData.keyCode)
            {
                case KeyCode.DownArrow:
                    if (_visible.Count == 0)
                    {
                        OpenSuggestions();
                    }

                    Highlight(_active + 1);
                    break;
                case KeyCode.UpArrow:
                    Highlight(_active - 1);
                    break;
                case KeyCode.Escape:
                    CloseSuggestions();
                    break;
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    if (_active < 0)
                    {
                        return;
                    }

                    SelectSuggestion(_visible[_active].text);
                    break;
                default:
                    return;
            }

            eventData.StopImmediatePropagation();
        }

        /// <summary>Closes the menu when focus moves outside the input and its suggestions.</summary>
        private void OnFocusOut(FocusOutEvent eventData)
        {
            if (eventData.relatedTarget is not VisualElement next || !Contains(next))
            {
                CloseSuggestions();
            }
        }

        /// <summary>Marks the current keyboard selection and scrolls it into view.</summary>
        private void Highlight(int index)
        {
            if (_visible.Count == 0)
            {
                return;
            }

            if (_active >= 0)
            {
                _visible[_active].RemoveFromClassList("el-autocomplete__option--active");
            }

            _active = Math.Clamp(index, 0, _visible.Count - 1);
            Button active = _visible[_active];
            active.AddToClassList("el-autocomplete__option--active");
            _suggestions.ScrollTo(active);
        }

        /// <summary>Applies the selected suggestion without altering the text outside its range.</summary>
        private void SelectSuggestion(string option)
        {
            string current = _input.value;
            string replacement = FormatSelection(option);
            int caret = _replaceStart + replacement.Length;
            value = current[.._replaceStart] + replacement + current[_replaceEnd..];
            _input.Focus();
            _input.SelectRange(caret, caret);
            SuggestionSelected?.Invoke(option);
        }
    }

    /// <summary>Matches suggestions after a mention prefix and replaces the active mention token.</summary>
    [UxmlElement]
    public partial class ElMention : ElAutocomplete
    {
        private string _trigger = "@";

        /// <summary>Gets or sets the single-character prefix that opens a mention.</summary>
        [UxmlAttribute]
        public string Trigger
        {
            get => _trigger;
            set
            {
                if (value?.Length != 1 || char.IsWhiteSpace(value[0]))
                {
                    throw new ArgumentException("A mention trigger requires one non-space character.", nameof(value));
                }

                _trigger = value;
                CloseSuggestions();
            }
        }

        /// <summary>Creates a mention field using an at sign by default.</summary>
        public ElMention()
        {
            AddToClassList("el-mention");
        }

        /// <inheritdoc />
        protected override bool TryGetSearch(string input, int caret, out string search, out int start, out int end)
        {
            start = caret;
            end = caret;
            search = string.Empty;

            while (start > 0 && !char.IsWhiteSpace(input[start - 1]))
            {
                start--;
            }

            if (start == caret || input[start] != _trigger[0])
            {
                return false;
            }

            while (end < input.Length && !char.IsWhiteSpace(input[end]))
            {
                end++;
            }

            search = input[(start + 1)..caret];
            return true;
        }

        /// <inheritdoc />
        protected override string FormatSelection(string option)
        {
            return _trigger + option + " ";
        }
    }
}
