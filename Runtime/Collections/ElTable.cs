using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Displays a sortable and filterable table with native header, scrolling, and cell recycling.</summary>
    [UxmlElement]
    public partial class ElTable : VisualElement
    {
        private readonly VisualElement _descriptors = new();
        private readonly MultiColumnListView _view = new();
        private readonly Label _empty = new("No data");
        private readonly Dictionary<string, ElTableColumn> _columnByKey = new(StringComparer.Ordinal);
        private readonly List<(ElTableColumn Column, bool Descending)> _sorting = new();
        private List<SourceRow> _source = new();
        private List<SourceRow> _displayed = new();
        private Predicate<object> _filter;
        private bool _updating;

        /// <summary>Reports the selected source records.</summary>
        public event Action<IReadOnlyList<object>> SelectionChanged;

        /// <summary>Raises activation for one row or the explicitly selected group of rows.</summary>
        public event Action<IReadOnlyList<object>> RowsChosen;

        /// <summary>Gets the native collection for integration with Unity focus and viewport tools.</summary>
        public MultiColumnListView View => _view;

        /// <summary>Gets or sets the message for an empty collection.</summary>
        [UxmlAttribute]
        public string EmptyText
        {
            get => _empty.text;
            set => _empty.text = value;
        }

        /// <summary>Gets or sets alternate row styling.</summary>
        [UxmlAttribute]
        public bool Stripe
        {
            get => _view.showAlternatingRowBackgrounds != AlternatingRowBackground.None;
            set => _view.showAlternatingRowBackgrounds = value ? AlternatingRowBackground.ContentOnly : AlternatingRowBackground.None;
        }

        /// <summary>Gets or sets whether users can select multiple rows.</summary>
        [UxmlAttribute]
        public bool MultipleSelection
        {
            get => _view.selectionType == SelectionType.Multiple;
            set => _view.selectionType = value ? SelectionType.Multiple : SelectionType.Single;
        }

        /// <summary>Gets or sets the nominal row height for recycled rows.</summary>
        [UxmlAttribute]
        public float RowHeight
        {
            get => _view.fixedItemHeight;
            set
            {
                if (!float.IsFinite(value) || value <= 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }

                _view.fixedItemHeight = value;
            }
        }

        /// <summary>Gets the displayed source records in current filter and sort order.</summary>
        public IReadOnlyList<object> DisplayedRows => Array.AsReadOnly(_displayed.Select(row => row.Value).ToArray());

        /// <inheritdoc />
        public override VisualElement contentContainer => _descriptors;

        /// <summary>Creates a multi-column table with native variable-height virtualization.</summary>
        public ElTable()
        {
            AddToClassList("el-collection");
            _descriptors.style.display = DisplayStyle.None;
            _view.AddToClassList("el-collection__view");
            _view.sortingMode = ColumnSortingMode.Custom;
            _view.virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;
            _view.fixedItemHeight = 30;
            _view.columnSortingChanged += OnColumnSortingChanged;
            _view.selectionChanged += items =>
            {
                if (!_updating)
                {
                    SelectionChanged?.Invoke(UserRecords(items));
                }
            };
            _view.itemsChosen += items => RowsChosen?.Invoke(UserRecords(items));
            hierarchy.Add(_view);
            hierarchy.Add(_empty);
            hierarchy.Add(_descriptors);
            _empty.AddToClassList("el-collection__empty");
            RegisterCallback<AttachToPanelEvent>(_ => RefreshColumns());
        }

        /// <summary>Sets source rows in their initial order and refreshes the view.</summary>
        public void SetItems(IEnumerable items)
        {
            ArgumentNullException.ThrowIfNull(items);
            _source = items.Cast<object>().Select((record, index) => new SourceRow(index, record)).ToList();
            _view.ClearSelection();
            ApplyView();
        }

        /// <summary>Filters records without modifying the source list.</summary>
        public void SetFilter(Predicate<object> predicate)
        {
            _filter = predicate;
            ApplyView();
        }

        /// <summary>Replaces the table descriptors and rebuilds the header.</summary>
        public void SetColumns(IEnumerable<ElTableColumn> columns)
        {
            ArgumentNullException.ThrowIfNull(columns);
            var descriptors = columns.ToArray();
            ValidateColumns(descriptors);
            _descriptors.Clear();
            foreach (var descriptor in descriptors)
            {
                _descriptors.Add(descriptor);
            }

            RefreshColumns();
        }

        /// <summary>Rebuilds the native header after editing UXML or programmatic descriptors.</summary>
        public void RefreshColumns()
        {
            var descriptors = _descriptors.Children().OfType<ElTableColumn>().ToArray();
            ValidateColumns(descriptors);
            _columnByKey.Clear();
            _sorting.Clear();
            _view.sortColumnDescriptions.Clear();
            _view.columns.Clear();
            foreach (var descriptor in descriptors)
            {
                _columnByKey.Add(descriptor.Key, descriptor);
                _view.columns.Add(MakeColumn(descriptor));
            }

            ApplyView();
        }

        /// <summary>Sets a single-column sort by its descriptor name or field.</summary>
        public void SortBy(string columnKey, bool descending = false)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(columnKey);
            if (!_columnByKey.TryGetValue(columnKey, out var column) || !column.Sortable)
            {
                throw new ArgumentException("The column is missing or cannot be sorted.", nameof(columnKey));
            }

            _view.sortColumnDescriptions.Clear();
            _view.sortColumnDescriptions.Add(new SortColumnDescription(columnKey, descending ? SortDirection.Descending : SortDirection.Ascending));
            OnColumnSortingChanged();
        }

        /// <summary>Restores the source order.</summary>
        public void ClearSort()
        {
            _view.sortColumnDescriptions.Clear();
            OnColumnSortingChanged();
        }

        private static void ValidateColumns(IReadOnlyList<ElTableColumn> descriptors)
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var definition in descriptors)
            {
                if (definition == null || string.IsNullOrWhiteSpace(definition.Key) || !keys.Add(definition.Key))
                {
                    throw new ArgumentException("Table columns require unique, nonempty names or fields.", nameof(descriptors));
                }

                if (!float.IsFinite(definition.ColumnWidth) || !float.IsFinite(definition.MinimumWidth) ||
                    definition.MinimumWidth <= 0 || definition.ColumnWidth < definition.MinimumWidth)
                {
                    throw new ArgumentException($"Invalid width for column '{definition.Key}'.", nameof(descriptors));
                }
            }
        }

        private static IReadOnlyList<object> UserRecords(IEnumerable<object> records)
        {
            return Array.AsReadOnly(records.OfType<SourceRow>().Select(row => row.Value).ToArray());
        }

        private Column MakeColumn(ElTableColumn descriptor)
        {
            return new Column
            {
                name = descriptor.Key,
                title = descriptor.Title ?? descriptor.Field ?? descriptor.Key,
                width = descriptor.ColumnWidth,
                minWidth = descriptor.MinimumWidth,
                sortable = descriptor.Sortable,
                resizable = descriptor.Resizable,
                stretchable = descriptor.Stretch,
                makeCell = descriptor.MakeCell ?? (() => new Label()),
                bindCell = (cell, index) => BindCell(descriptor, cell, index),
                unbindCell = (cell, _) => UnbindCell(descriptor, cell)
            };
        }

        private void BindCell(ElTableColumn descriptor, VisualElement cell, int index)
        {
            var record = _displayed[index];
            cell.userData = record;
            var value = descriptor.GetValue(record.Value);
            if (descriptor.BindCell != null)
            {
                descriptor.BindCell(cell, record.Value, value);
            }
            else if (cell is Label label)
            {
                label.text = ElTableColumn.Format(value);
            }
        }

        private static void UnbindCell(ElTableColumn descriptor, VisualElement cell)
        {
            if (cell.userData is SourceRow record)
            {
                descriptor.UnbindCell?.Invoke(cell, record.Value);
                cell.userData = null;
            }
        }

        private void OnColumnSortingChanged()
        {
            _sorting.Clear();
            foreach (var sort in _view.sortColumnDescriptions)
            {
                var name = sort.columnName;
                if (string.IsNullOrEmpty(name) && sort.columnIndex >= 0 && sort.columnIndex < _view.columns.Count)
                {
                    name = _view.columns[sort.columnIndex].name;
                }

                if (!string.IsNullOrEmpty(name) && _columnByKey.TryGetValue(name, out var column))
                {
                    _sorting.Add((column, sort.direction == SortDirection.Descending));
                }
            }

            ApplyView();
        }

        private void ApplyView()
        {
            var selected = _view.selectedItems.OfType<SourceRow>().Select(row => row.Index).ToHashSet();
            var next = _filter == null ? new List<SourceRow>(_source) : _source.Where(row => _filter(row.Value)).ToList();
            if (_sorting.Count != 0)
            {
                next.Sort(CompareRows);
            }

            _displayed = next;
            _updating = true;
            try
            {
                _view.itemsSource = _displayed;
                _view.SetSelectionWithoutNotify(_displayed.Select((row, index) => (row, index))
                    .Where(pair => selected.Contains(pair.row.Index)).Select(pair => pair.index));
            }
            finally
            {
                _updating = false;
            }

            _empty.style.display = _displayed.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private int CompareRows(SourceRow left, SourceRow right)
        {
            foreach (var (column, descending) in _sorting)
            {
                var result = column.Compare(left.Value, right.Value);
                if (result != 0)
                {
                    return descending ? -result : result;
                }
            }

            return left.Index.CompareTo(right.Index);
        }

        /// <summary>Preserves row identity across sorting and filtering, including duplicate records.</summary>
        private sealed class SourceRow
        {
            internal int Index { get; }
            internal object Value { get; }

            internal SourceRow(int index, object value)
            {
                Index = index;
                Value = value;
            }
        }
    }

    /// <summary>Uses fixed-height native virtualization for large data tables.</summary>
    [UxmlElement]
    public partial class ElTableV2 : ElTable
    {
        /// <summary>Creates a table with fixed-height row recycling.</summary>
        public ElTableV2()
        {
            View.virtualizationMethod = CollectionVirtualizationMethod.FixedHeight;
        }
    }
}
