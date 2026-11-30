using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Defines an identifiable record for the source or target panel.</summary>
    public sealed class ElementTransferOption
    {
        /// <summary>Gets the unique option key.</summary>
        public string Key { get; }

        /// <summary>Gets the visible text.</summary>
        public string Label { get; }

        /// <summary>Gets whether users can transfer the record.</summary>
        public bool Disabled { get; }

        /// <summary>Creates an option with an optional movement restriction.</summary>
        public ElementTransferOption(string key, string label, bool disabled = false)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);
            ArgumentNullException.ThrowIfNull(label);
            Key = key;
            Label = label;
            Disabled = disabled;
        }
    }

    /// <summary>Determines where newly transferred records appear in the target list.</summary>
    public enum ElementTransferOrder
    {
        SourceOrder,
        Append,
        Prepend
    }

    /// <summary>Moves checked items between two filtered, recycled option lists.</summary>
    [UxmlElement]
    public partial class ElTransfer : BaseField<IReadOnlyList<string>>
    {
        private readonly Side _source;
        private readonly Side _target;
        private readonly Button _toTarget;
        private readonly Button _toSource;
        private ElementTransferOption[] _options = Array.Empty<ElementTransferOption>();
        private Dictionary<string, ElementTransferOption> _byKey = new(StringComparer.Ordinal);

        /// <summary>Gets or sets the source panel heading.</summary>
        [UxmlAttribute]
        public string SourceTitle
        {
            get => _source.Header.label;
            set => _source.Header.label = value;
        }

        /// <summary>Gets or sets the target panel heading.</summary>
        [UxmlAttribute]
        public string TargetTitle
        {
            get => _target.Header.label;
            set => _target.Header.label = value;
        }

        /// <summary>Gets or sets whether filtering inputs are shown.</summary>
        [UxmlAttribute]
        public bool Filterable
        {
            get => _source.Filter.style.display.value != DisplayStyle.None;
            set
            {
                var display = value ? DisplayStyle.Flex : DisplayStyle.None;
                _source.Filter.style.display = display;
                _target.Filter.style.display = display;
                if (!value)
                {
                    _source.Filter.SetValueWithoutNotify(string.Empty);
                    _target.Filter.SetValueWithoutNotify(string.Empty);
                    Refresh();
                }
            }
        }

        /// <summary>Gets or sets ordering of records inserted into the target list.</summary>
        [UxmlAttribute]
        public ElementTransferOrder TargetOrder { get; set; }

        /// <summary>Gets or sets the predicate used by both search fields.</summary>
        public Func<string, ElementTransferOption, bool> FilterPredicate { get; set; }

        /// <summary>Creates a source and target list with explicit move controls.</summary>
        public ElTransfer() : this(new VisualElement())
        {
        }

        private ElTransfer(VisualElement input) : base(null, input)
        {
            AddToClassList("el-transfer");
            input.AddToClassList("el-transfer__layout");
            _source = new Side("Source", RefreshSelections, Refresh);
            _target = new Side("Target", RefreshSelections, Refresh);
            var actions = new VisualElement();
            actions.AddToClassList("el-transfer__actions");
            _toSource = new Button(() => MoveToSource(_target.Checked)) { text = "←", tooltip = "Move to source" };
            _toTarget = new Button(() => MoveToTarget(_source.Checked)) { text = "→", tooltip = "Move to target" };
            actions.Add(_toSource);
            actions.Add(_toTarget);
            input.Add(_source);
            input.Add(actions);
            input.Add(_target);
            SetValueWithoutNotify(Array.Empty<string>());
            Filterable = false;
        }

        /// <summary>Replaces the available source records while preserving valid target keys.</summary>
        public void SetOptions(IEnumerable<ElementTransferOption> options)
        {
            ArgumentNullException.ThrowIfNull(options);
            var next = options.ToArray();
            var map = new Dictionary<string, ElementTransferOption>(StringComparer.Ordinal);
            foreach (var option in next)
            {
                if (option == null || !map.TryAdd(option.Key, option))
                {
                    throw new ArgumentException("Transfer options must have unique keys.", nameof(options));
                }
            }

            _options = next;
            _byKey = map;
            var stillAvailable = value.Where(map.ContainsKey).ToArray();
            if (stillAvailable.SequenceEqual(value))
            {
                Refresh();
            }
            else
            {
                value = stillAvailable;
            }
        }

        /// <summary>Moves enabled source records to the target list.</summary>
        public void MoveToTarget(IEnumerable<string> keys)
        {
            ArgumentNullException.ThrowIfNull(keys);
            var existing = value.ToHashSet(StringComparer.Ordinal);
            var moved = keys.Where(key => !existing.Contains(key) && CanMove(key)).Distinct(StringComparer.Ordinal).ToArray();
            if (moved.Length == 0)
            {
                return;
            }

            var wanted = existing.Concat(moved).ToHashSet(StringComparer.Ordinal);
            value = TargetOrder switch
            {
                ElementTransferOrder.Prepend => moved.Concat(value).ToArray(),
                ElementTransferOrder.Append => value.Concat(moved).ToArray(),
                _ => _options.Where(option => wanted.Contains(option.Key)).Select(option => option.Key).ToArray()
            };
        }

        /// <summary>Moves enabled target records back to the source list.</summary>
        public void MoveToSource(IEnumerable<string> keys)
        {
            ArgumentNullException.ThrowIfNull(keys);
            var removals = keys.Where(CanMove).ToHashSet(StringComparer.Ordinal);
            var next = value.Where(key => !removals.Contains(key)).ToArray();
            if (next.Length != value.Count)
            {
                value = next;
            }
        }

        /// <inheritdoc />
        public override void SetValueWithoutNotify(IReadOnlyList<string> newValue)
        {
            var snapshot = newValue?.Distinct(StringComparer.Ordinal).ToArray() ?? Array.Empty<string>();
            if (snapshot.Any(key => key == null || !_byKey.ContainsKey(key)))
            {
                throw new ArgumentException("Every target key must identify an available option.", nameof(newValue));
            }

            base.SetValueWithoutNotify(Array.AsReadOnly(snapshot));
            Refresh();
        }

        private bool CanMove(string key)
        {
            return key != null && _byKey.TryGetValue(key, out var option) && !option.Disabled;
        }

        private IEnumerable<ElementTransferOption> Filter(IEnumerable<ElementTransferOption> options, string search)
        {
            return string.IsNullOrWhiteSpace(search) ? options : options.Where(option =>
                FilterPredicate?.Invoke(search, option) ?? option.Label.Contains(search, StringComparison.CurrentCultureIgnoreCase));
        }

        private void Refresh()
        {
            if (_source == null || _target == null)
            {
                return;
            }

            var wanted = value.ToHashSet(StringComparer.Ordinal);
            _source.Rebind(Filter(_options.Where(option => !wanted.Contains(option.Key)), _source.Filter.value));
            _target.Rebind(Filter(value.Select(key => _byKey[key]), _target.Filter.value));
            RefreshSelections();
        }

        private void RefreshSelections()
        {
            _toSource.SetEnabled(_target.Checked.Count > 0);
            _toTarget.SetEnabled(_source.Checked.Count > 0);
        }

        /// <summary>Manages a filter and checked keys for one side of the transfer.</summary>
        private sealed class Side : VisualElement
        {
            private readonly ListView _list = new();
            private readonly Action _changed;
            private List<ElementTransferOption> _visible = new();

            internal HashSet<string> Checked { get; } = new(StringComparer.Ordinal);
            internal TextField Filter { get; } = new();
            internal Toggle Header { get; } = new();

            internal Side(string title, Action changed, Action filterChanged)
            {
                _changed = changed;
                AddToClassList("el-transfer__side");
                Header.label = title;
                Header.RegisterValueChangedCallback(change =>
                {
                    change.StopPropagation();
                    foreach (var option in _visible.Where(option => !option.Disabled))
                    {
                        SetChecked(option.Key, change.newValue);
                    }

                    _list.RefreshItems();
                    UpdateHeader();
                });
                Add(Header);
                Filter.RegisterValueChangedCallback(change =>
                {
                    change.StopPropagation();
                    filterChanged();
                });
                Add(Filter);
                _list.fixedItemHeight = 26;
                _list.selectionType = SelectionType.None;
                _list.AddToClassList("el-transfer__list");
                _list.makeItem = MakeRow;
                _list.bindItem = BindRow;
                _list.unbindItem = (element, _) => element.userData = null;
                Add(_list);
            }

            internal void Rebind(IEnumerable<ElementTransferOption> options)
            {
                _visible = options.ToList();
                Checked.IntersectWith(_visible.Where(option => !option.Disabled).Select(option => option.Key));
                _list.itemsSource = _visible;
                UpdateHeader();
            }

            private VisualElement MakeRow()
            {
                var row = new Toggle();
                row.RegisterValueChangedCallback(change =>
                {
                    change.StopPropagation();
                    if (row.userData is ElementTransferOption { Disabled: false } option)
                    {
                        SetChecked(option.Key, change.newValue);
                        UpdateHeader();
                    }
                });
                return row;
            }

            private void BindRow(VisualElement element, int index)
            {
                var option = _visible[index];
                var row = (Toggle)element;
                row.userData = option;
                row.label = option.Label;
                row.SetEnabled(!option.Disabled);
                row.SetValueWithoutNotify(Checked.Contains(option.Key));
            }

            private void SetChecked(string key, bool check)
            {
                if (check)
                {
                    Checked.Add(key);
                }
                else
                {
                    Checked.Remove(key);
                }
            }

            private void UpdateHeader()
            {
                int eligible = _visible.Count(option => !option.Disabled);
                Header.SetEnabled(eligible > 0);
                Header.showMixedValue = Checked.Count > 0 && Checked.Count < eligible;
                Header.SetValueWithoutNotify(eligible > 0 && Checked.Count == eligible);
                _changed();
            }
        }
    }
}
