using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Defines a selectable value, label, disabled state, and optional group.</summary>
    public sealed record ElementSelectOption(string Value, string Label, bool Disabled = false, string Group = null);

    /// <summary>Declares a choice for a select component in UXML.</summary>
    [UxmlElement]
    public partial class ElOption : Label
    {
        /// <summary>Gets or sets the stable value returned when this option is selected.</summary>
        [UxmlAttribute]
        public string OptionValue { get; set; }

        /// <summary>Gets or sets whether this option can be selected.</summary>
        [UxmlAttribute]
        public bool Disabled
        {
            get => !enabledSelf;
            set => SetEnabled(!value);
        }

        /// <summary>Creates an option descriptor with a native label.</summary>
        public ElOption()
        {
            AddToClassList("el-option");
        }
    }

    /// <summary>Declares a named group of options inside a selector.</summary>
    [UxmlElement]
    public partial class ElOptionGroup : VisualElement
    {
        private readonly Label _title;
        private readonly VisualElement _choices;

        /// <inheritdoc />
        public override VisualElement contentContainer => _choices;

        /// <summary>Gets or sets the group title.</summary>
        [UxmlAttribute]
        public string Title
        {
            get => _title.text;
            set => _title.text = value;
        }

        /// <summary>Gets or sets a stable group key for hierarchical selection.</summary>
        [UxmlAttribute]
        public string OptionValue { get; set; }

        /// <summary>Gets or sets whether all the choices in this group are unavailable.</summary>
        [UxmlAttribute]
        public bool Disabled
        {
            get => !enabledSelf;
            set => SetEnabled(!value);
        }

        /// <summary>Creates a named option group.</summary>
        public ElOptionGroup()
        {
            AddToClassList("el-option-group");
            _title = new Label();
            _title.AddToClassList("el-option-group__title");
            _choices = new VisualElement();
            _choices.AddToClassList("el-option-group__choices");
            hierarchy.Add(_title);
            hierarchy.Add(_choices);
        }
    }

    /// <summary>Displays a filterable single or multiple choice list.</summary>
    [UxmlElement]
    public partial class ElSelect : BindableElement, INotifyValueChanged<string>
    {
        /// <summary>Raised after the selected values change.</summary>
        public event Action<IReadOnlyList<string>> SelectionChanged;

        private readonly VisualElement _definitions;
        private readonly ElButton _trigger;
        private readonly Button _clear;
        private readonly VisualElement _popup;
        private readonly ElInput _filter;
        private readonly Label _empty;
        private readonly ScrollView _list;
        private readonly List<string> _selection = new List<string>();
        private ElementSelectOption[] _options = Array.Empty<ElementSelectOption>();
        private ElementSelectOption[] _visible = Array.Empty<ElementSelectOption>();
        private VisualElement _panelRoot;
        private ListView _virtualList;
        private int _highlighted = -1;
        private bool _multiple;
        private bool _providedOptions;
        private string _placeholder = "Select";

        /// <inheritdoc />
        public override VisualElement contentContainer => _definitions;

        /// <summary>Gets or sets the single or first selected value.</summary>
        [UxmlAttribute]
        public string value
        {
            get => _selection.Count > 0 ? _selection[0] : null;
            set => SetSelection(value == null ? Array.Empty<string>() : new[] { value });
        }

        /// <summary>Gets a snapshot of all selected values.</summary>
        public IReadOnlyList<string> SelectedValues => _selection.ToArray();

        /// <summary>Gets whether the choice list is visible.</summary>
        public bool IsOpen => _popup.style.display.value == DisplayStyle.Flex;

        /// <summary>Gets or sets text shown while there is no selection.</summary>
        [UxmlAttribute]
        public string Placeholder
        {
            get => _placeholder;
            set
            {
                _placeholder = value;
                RefreshTrigger();
            }
        }

        /// <summary>Gets or sets whether the user can select more than one option.</summary>
        [UxmlAttribute]
        public bool Multiple
        {
            get => _multiple;
            set
            {
                _multiple = value;
                SetSelection(_selection.ToArray());
            }
        }

        /// <summary>Gets or sets comma-separated initial values for UXML use.</summary>
        [UxmlAttribute]
        public string Selection
        {
            get => string.Join(",", _selection);
            set => SetSelection((value ?? string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
        }

        /// <summary>Gets or sets whether to show the filter field when the list opens.</summary>
        [UxmlAttribute]
        public bool Filterable
        {
            get => _filter.style.display.value == DisplayStyle.Flex;
            set
            {
                _filter.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
                _filter.SetValueWithoutNotify(string.Empty);
                RefreshList();
            }
        }

        /// <summary>Gets or sets whether a button can clear the selection.</summary>
        [UxmlAttribute]
        public bool Clearable
        {
            get => ClassListContains("el-select--clearable");
            set
            {
                EnableInClassList("el-select--clearable", value);
                RefreshTrigger();
            }
        }

        /// <summary>Creates a select control with declarative options and native pointer and keyboard input.</summary>
        public ElSelect()
        {
            AddToClassList("el-select");
            var header = new VisualElement();
            header.AddToClassList("el-select__header");
            _trigger = new ElButton();
            _trigger.AddToClassList("el-select__trigger");
            _trigger.clicked += ToggleMenu;
            _clear = new Button(() => value = null) { text = "×", tooltip = "Clear selection" };
            _clear.AddToClassList("el-select__clear");
            header.Add(_trigger);
            header.Add(_clear);
            _popup = new VisualElement();
            _popup.AddToClassList("el-select__popup");
            _filter = new ElInput { Hint = "Filter options" };
            _filter.RegisterValueChangedCallback(change =>
            {
                change.StopPropagation();
                RefreshList();
            });
            _list = new ScrollView();
            _list.AddToClassList("el-select__list");
            _empty = new Label("No options");
            _empty.AddToClassList("el-select__empty");
            _popup.Add(_filter);
            _popup.Add(_list);
            _popup.Add(_empty);
            _definitions = new VisualElement { pickingMode = PickingMode.Ignore };
            _definitions.style.display = DisplayStyle.None;
            hierarchy.Add(header);
            hierarchy.Add(_popup);
            hierarchy.Add(_definitions);
            Filterable = false;
            Close();
            RefreshTrigger();
            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                RefreshOptions();
                if (IsOpen)
                {
                    SubscribeOutside();
                }
            });
            RegisterCallback<DetachFromPanelEvent>(_ => Close());
            RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
        }

        /// <summary>Replaces the option list with a programmatic source.</summary>
        public void SetOptions(IEnumerable<ElementSelectOption> choices)
        {
            ArgumentNullException.ThrowIfNull(choices);
            ElementSelectOption[] options = choices.ToArray();
            ValidateOptions(options);
            _providedOptions = true;
            UpdateOptions(options);
        }

        /// <summary>Reads current UXML options unless the caller assigned a programmatic source.</summary>
        public void RefreshOptions()
        {
            if (!_providedOptions)
            {
                ElementSelectOption[] options = _definitions.Query<ElOption>().ToList().Select(option =>
                {
                    ElOptionGroup group = option.GetFirstAncestorOfType<ElOptionGroup>();
                    bool disabled = option.Disabled || group?.Disabled == true;
                    return new ElementSelectOption(option.OptionValue ?? option.text, option.text, disabled, group?.Title);
                }).ToArray();
                ValidateOptions(options);
                UpdateOptions(options);
            }
        }

        /// <summary>Applies an ordered selection and reports changes.</summary>
        public void SetSelection(IEnumerable<string> selected)
        {
            ArgumentNullException.ThrowIfNull(selected);
            string[] previous = _selection.ToArray();
            ApplySelection(selected);

            if (!previous.SequenceEqual(_selection))
            {
                string previousValue = previous.FirstOrDefault();

                if (panel != null && previousValue != value)
                {
                    using var change = ChangeEvent<string>.GetPooled(previousValue, value);
                    change.target = this;
                    SendEvent(change);
                }

                SelectionChanged?.Invoke(SelectedValues);
            }
        }

        /// <summary>Updates the selection without sending events.</summary>
        public void SetValueWithoutNotify(string newValue)
        {
            ApplySelection(newValue == null ? Array.Empty<string>() : new[] { newValue });
        }

        /// <summary>Chooses an enabled option or toggles it in multiple selection mode.</summary>
        public bool SelectOption(string key)
        {
            if (_options.Length == 0 && !_providedOptions)
            {
                RefreshOptions();
            }

            ElementSelectOption choice = _options.FirstOrDefault(option => option.Value == key);

            if (choice == null || choice.Disabled)
            {
                return false;
            }

            if (_multiple)
            {
                var selected = new List<string>(_selection);
                if (!selected.Remove(key))
                {
                    selected.Add(key);
                }

                SetSelection(selected);
                if (Filterable && IsOpen)
                {
                    _filter.Focus();
                }
                else
                {
                    _trigger.Focus();
                }
            }
            else
            {
                value = key;
                Close();
                _trigger.Focus();
            }

            return true;
        }

        /// <summary>Shows the current options and focuses the filter when enabled.</summary>
        public void Open()
        {
            if (!IsOpen)
            {
                RefreshOptions();
                _popup.style.display = DisplayStyle.Flex;
                SubscribeOutside();
                RefreshList();

                if (Filterable)
                {
                    _filter.Focus();
                }
            }
        }

        /// <summary>Hides the list and clears its transient search and highlight.</summary>
        public void Close()
        {
            _popup.style.display = DisplayStyle.None;
            _filter.SetValueWithoutNotify(string.Empty);
            _panelRoot?.UnregisterCallback<PointerDownEvent>(OnPanelPointer, TrickleDown.TrickleDown);
            _panelRoot = null;
            _highlighted = -1;
        }

        /// <summary>Uses native UI Toolkit recycling to render only visible choices.</summary>
        protected void UseVirtualizedList()
        {
            _list.style.display = DisplayStyle.None;
            _virtualList = new ListView
            {
                fixedItemHeight = 28f,
                selectionType = SelectionType.None,
                makeItem = () => new SelectRow(this),
                bindItem = (row, index) => BindRow((SelectRow)row, index)
            };
            _virtualList.AddToClassList("el-select__virtual-list");
            _popup.Insert(2, _virtualList);
        }

        /// <summary>Ensures each option has a distinct nonempty key.</summary>
        private static void ValidateOptions(IEnumerable<ElementSelectOption> options)
        {
            var values = new HashSet<string>(StringComparer.Ordinal);

            foreach (ElementSelectOption option in options)
            {
                if (string.IsNullOrEmpty(option?.Value) || !values.Add(option.Value))
                {
                    throw new ArgumentException("Select options require unique, nonempty values.", nameof(options));
                }
            }
        }

        /// <summary>Checks the existing selection when the option set changes.</summary>
        private void UpdateOptions(ElementSelectOption[] options)
        {
            _options = options;
            SetSelection(_selection.ToArray());
        }

        /// <summary>Normalizes selection keys before displaying the result.</summary>
        private void ApplySelection(IEnumerable<string> selected)
        {
            string[] values = selected.Where(key => !string.IsNullOrEmpty(key)
                    && (!_providedOptions && _options.Length == 0 || _options.Any(option => option.Value == key)))
                .Distinct(StringComparer.Ordinal)
                .Take(_multiple ? int.MaxValue : 1)
                .ToArray();
            _selection.Clear();
            _selection.AddRange(values);
            RefreshTrigger();
            RefreshList();
        }

        /// <summary>Updates the trigger label and the availability of its clear action.</summary>
        private void RefreshTrigger()
        {
            IEnumerable<string> captions = _selection.Select(key => _options.FirstOrDefault(option => option.Value == key)?.Label ?? key);
            _trigger.text = _selection.Count == 0 ? _placeholder : string.Join(", ", captions);
            _clear.style.display = Clearable && _selection.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Updates the option rows for the current filter.</summary>
        private void RefreshList()
        {
            if (!IsOpen)
            {
                return;
            }

            string search = _filter.value ?? string.Empty;
            _visible = _options.Where(option => (option.Label ?? option.Value).Contains(search, StringComparison.OrdinalIgnoreCase)).ToArray();
            _highlighted = Array.FindIndex(_visible, option => _selection.Contains(option.Value) && !option.Disabled);
            _empty.style.display = _visible.Length == 0 ? DisplayStyle.Flex : DisplayStyle.None;

            if (_virtualList != null)
            {
                _virtualList.itemsSource = _visible;
                _virtualList.style.height = Math.Min(_visible.Length, 7) * 28f;
                _virtualList.Rebuild();
                return;
            }

            _list.Clear();
            string lastGroup = null;

            for (int index = 0; index < _visible.Length; index++)
            {
                string group = _visible[index].Group;

                if (!string.IsNullOrEmpty(group) && group != lastGroup)
                {
                    var heading = new Label(group);
                    heading.AddToClassList("el-option-group__title");
                    _list.Add(heading);
                }

                lastGroup = group;
                var row = new SelectRow(this);
                BindRow(row, index);
                _list.Add(row);
            }
        }

        /// <summary>Applies label, selection, and availability to a new or recycled option row.</summary>
        private void BindRow(SelectRow row, int index)
        {
            ElementSelectOption option = _visible[index];
            string label = option.Label ?? option.Value;
            row.Key = option.Value;
            row.Index = index;
            row.text = _virtualList != null && !string.IsNullOrEmpty(option.Group) ? $"{option.Group} · {label}" : label;
            row.SetEnabled(!option.Disabled);
            row.EnableInClassList("el-select__option--selected", _selection.Contains(option.Value));
            row.EnableInClassList("el-select__option--highlighted", _highlighted == index);
        }

        /// <summary>Reuses the trigger to close an already expanded menu.</summary>
        private void ToggleMenu()
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        /// <summary>Observes pointer activity outside the expanded selector.</summary>
        private void SubscribeOutside()
        {
            _panelRoot = panel?.visualTree;
            _panelRoot?.RegisterCallback<PointerDownEvent>(OnPanelPointer, TrickleDown.TrickleDown);
        }

        /// <summary>Dismisses the selector when the user interacts elsewhere.</summary>
        private void OnPanelPointer(PointerDownEvent eventData)
        {
            if (eventData.target is VisualElement target && target != this && !Contains(target))
            {
                Close();
            }
        }

        /// <summary>Allows the user to choose or dismiss options from the keyboard.</summary>
        private void OnKeyDown(KeyDownEvent eventData)
        {
            if (eventData.keyCode is KeyCode.DownArrow or KeyCode.UpArrow)
            {
                Open();
                HighlightNext(eventData.keyCode == KeyCode.DownArrow ? 1 : -1);
            }
            else if (IsOpen && (eventData.keyCode is KeyCode.Return or KeyCode.KeypadEnter) && _highlighted >= 0)
            {
                SelectOption(_visible[_highlighted].Value);
            }
            else if (IsOpen && eventData.keyCode == KeyCode.Escape)
            {
                Close();
                _trigger.Focus();
            }
            else
            {
                return;
            }

            eventData.StopImmediatePropagation();
        }

        /// <summary>Moves the current highlight to the next available option in the selected direction.</summary>
        private void HighlightNext(int direction)
        {
            int initial = _highlighted < 0 && direction < 0 ? _visible.Length : _highlighted;

            for (int index = initial + direction; index >= 0 && index < _visible.Length; index += direction)
            {
                if (_visible[index].Disabled)
                {
                    continue;
                }

                _highlighted = index;

                if (_virtualList != null)
                {
                    _virtualList.RefreshItems();
                    _virtualList.ScrollToItem(index);
                }
                else
                {
                    SelectRow current = null;
                    _list.Query<SelectRow>().ForEach(row =>
                    {
                        bool highlighted = row.Index == index;
                        row.EnableInClassList("el-select__option--highlighted", highlighted);
                        if (highlighted)
                        {
                            current = row;
                        }
                    });
                    if (current != null)
                    {
                        _list.ScrollTo(current);
                    }
                }

                return;
            }
        }

        /// <summary>Renders one choice and resolves its current key after recycling.</summary>
        private sealed class SelectRow : Button
        {
            public string Key { get; set; }
            public int Index { get; set; }

            public SelectRow(ElSelect owner)
            {
                AddToClassList("el-select__option");
                clicked += () => owner.SelectOption(Key);
            }
        }
    }

    /// <summary>Provides selector behavior with recycling for larger option sources.</summary>
    [UxmlElement]
    public partial class ElSelectV2 : ElSelect
    {
        /// <summary>Creates a selector with a virtualized option view.</summary>
        public ElSelectV2()
        {
            AddToClassList("el-select-v2");
            UseVirtualizedList();
        }
    }
}
