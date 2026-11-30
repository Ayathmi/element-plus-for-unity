using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Defines the inclusive row and column indices currently realized in a virtual viewport.</summary>
    public readonly record struct ElementVirtualRange(int FirstRow, int LastRow, int FirstColumn, int LastColumn);

    /// <summary>Recycles cells in an independently scrolling horizontal and vertical viewport.</summary>
    public abstract class ElementVirtualViewport : ScrollView
    {
        private readonly VisualElement _surface = new();
        private readonly Dictionary<(int Row, int Column), VisualElement> _realized = new();
        private readonly Stack<VisualElement> _pool = new();
        private VirtualAxis _rows = new(0, 28);
        private VirtualAxis _columns = new(0, 96);
        private Func<VisualElement> _makeCell = () => new Label();
        private Action<VisualElement, int, int> _bindCell;
        private Action<VisualElement, int, int> _unbindCell;
        private ElementVirtualRange? _range;
        private bool _queued;
        private int _overscan = 2;

        /// <summary>Reports a change to the range of recycled cells.</summary>
        public event Action<ElementVirtualRange> RangeChanged;

        /// <summary>Gets the current number of realized cell visuals.</summary>
        public int RealizedCount => _realized.Count;

        /// <summary>Gets the total logical row count.</summary>
        public int RowCount => _rows.Count;

        /// <summary>Gets the total logical column count.</summary>
        public int ColumnCount => _columns.Count;

        /// <summary>Gets or sets how many extra rows and columns are realized around the viewport.</summary>
        public int Overscan
        {
            get => _overscan;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
                _overscan = value;
                RefreshSoon();
            }
        }

        /// <summary>Creates a viewport whose data surface can exceed the realized cells on both axes.</summary>
        protected ElementVirtualViewport() : base(ScrollViewMode.VerticalAndHorizontal)
        {
            AddToClassList("el-collection");
            _surface.AddToClassList("el-virtual__surface");
            _surface.style.position = Position.Relative;
            Add(_surface);
            horizontalScroller.valueChanged += _ => RefreshSoon();
            verticalScroller.valueChanged += _ => RefreshSoon();
            contentViewport.RegisterCallback<GeometryChangedEvent>(_ => RefreshSoon());
            RegisterCallback<AttachToPanelEvent>(_ => RefreshSoon());
            RegisterCallback<DetachFromPanelEvent>(_ => ClearVisible());
        }

        /// <summary>Sets the factory, binding callback, and optional recycle callback.</summary>
        public void SetRenderer(Func<VisualElement> makeCell, Action<VisualElement, int, int> bindCell,
            Action<VisualElement, int, int> unbindCell = null)
        {
            ArgumentNullException.ThrowIfNull(makeCell);
            ArgumentNullException.ThrowIfNull(bindCell);
            ClearVisible();
            _pool.Clear();
            _makeCell = makeCell;
            _bindCell = bindCell;
            _unbindCell = unbindCell;
            RefreshSoon();
        }

        /// <summary>Scrolls to the beginning of a logical cell.</summary>
        public void ScrollToCell(int row, int column)
        {
            ValidateIndex(row, RowCount);
            ValidateIndex(column, ColumnCount);
            scrollOffset = new Vector2((float)_columns.Start(column), (float)_rows.Start(row));
            RefreshSoon();
        }

        /// <summary>Invalidates bindings after content data changes.</summary>
        public void RefreshCells()
        {
            ClearVisible();
            RefreshSoon();
        }

        /// <summary>Replaces the model size and its nominal cell dimensions.</summary>
        protected void SetDimensions(int rows, int columns, float rowHeight, float columnWidth)
        {
            var newRows = new VirtualAxis(rows, rowHeight);
            var newColumns = new VirtualAxis(columns, columnWidth);
            ClearVisible();
            _rows = newRows;
            _columns = newColumns;
            UpdateSurface();
            RefreshSoon();
        }

        /// <summary>Changes a row size while retaining other measurements.</summary>
        protected void ResizeRowCore(int row, float height)
        {
            _rows.Resize(row, height);
            UpdateSurface();
            RefreshSoon();
        }

        /// <summary>Changes a column size while retaining other measurements.</summary>
        protected void ResizeColumnCore(int column, float width)
        {
            _columns.Resize(column, width);
            UpdateSurface();
            RefreshSoon();
        }

        private static void ValidateIndex(int index, int count)
        {
            if (index < 0 || index >= count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }

        private void UpdateSurface()
        {
            _surface.style.width = (float)_columns.Start(ColumnCount);
            _surface.style.height = (float)_rows.Start(RowCount);
        }

        private void RefreshSoon()
        {
            if (_queued || panel == null)
            {
                return;
            }

            _queued = true;
            schedule.Execute(Render);
        }

        private void Render()
        {
            _queued = false;
            var visible = contentViewport.contentRect;
            if (RowCount == 0 || ColumnCount == 0 || _bindCell == null || !(visible.width > 0) || !(visible.height > 0))
            {
                return;
            }

            Vector2 position = scrollOffset;
            var range = new ElementVirtualRange(
                Math.Max(0, _rows.At(position.y) - _overscan),
                (int)Math.Min(RowCount - 1, (long)_rows.At(position.y + visible.height) + _overscan),
                Math.Max(0, _columns.At(position.x) - _overscan),
                (int)Math.Min(ColumnCount - 1, (long)_columns.At(position.x + visible.width) + _overscan));
            foreach (var key in _realized.Keys.Where(key => key.Row < range.FirstRow || key.Row > range.LastRow ||
                         key.Column < range.FirstColumn || key.Column > range.LastColumn).ToArray())
            {
                Recycle(key);
            }

            for (var row = range.FirstRow; row <= range.LastRow; row++)
            {
                for (var column = range.FirstColumn; column <= range.LastColumn; column++)
                {
                    PositionCell(row, column);
                }
            }

            if (_range != range)
            {
                _range = range;
                RangeChanged?.Invoke(range);
            }
        }

        private void PositionCell(int row, int column)
        {
            var key = (row, column);
            bool bind = !_realized.TryGetValue(key, out var cell);
            if (bind)
            {
                cell = _pool.TryPop(out var recycled) ? recycled : _makeCell();
                cell.style.position = Position.Absolute;
                _surface.Add(cell);
                _realized.Add(key, cell);
            }

            cell.style.top = (float)_rows.Start(row);
            cell.style.left = (float)_columns.Start(column);
            cell.style.height = _rows.SizeAt(row);
            cell.style.width = _columns.SizeAt(column);
            if (bind)
            {
                _bindCell(cell, row, column);
            }
        }

        private void Recycle((int Row, int Column) key)
        {
            var cell = _realized[key];
            _unbindCell?.Invoke(cell, key.Row, key.Column);
            cell.RemoveFromHierarchy();
            _realized.Remove(key);
            _pool.Push(cell);
        }

        private void ClearVisible()
        {
            _range = null;
            foreach (var key in _realized.Keys.ToArray())
            {
                Recycle(key);
            }
        }

        /// <summary>Indexes measured axis sizes while keeping fixed and unmeasured ranges allocation-free.</summary>
        private sealed class VirtualAxis
        {
            private readonly float _estimate;
            private readonly Dictionary<int, float> _measurements = new();
            private readonly Dictionary<int, double> _prefixChanges = new();

            internal int Count { get; }

            internal VirtualAxis(int count, float estimate)
            {
                ArgumentOutOfRangeException.ThrowIfNegative(count);
                CheckSize(estimate);
                Count = count;
                _estimate = estimate;
            }

            internal float SizeAt(int index)
            {
                return _measurements.TryGetValue(index, out var size) ? size : _estimate;
            }

            internal double Start(int index)
            {
                var coordinate = index * (double)_estimate;
                for (int node = index; node > 0; node -= node & -node)
                {
                    coordinate += _prefixChanges.GetValueOrDefault(node);
                }

                return coordinate;
            }

            internal int At(float coordinate)
            {
                var low = 0;
                var high = Count - 1;
                while (low < high)
                {
                    var middle = low + (high - low + 1) / 2;
                    if (Start(middle) <= coordinate)
                    {
                        low = middle;
                    }
                    else
                    {
                        high = middle - 1;
                    }
                }

                return low;
            }

            internal void Resize(int index, float size)
            {
                ValidateIndex(index, Count);
                CheckSize(size);
                var previous = SizeAt(index);
                var delta = (double)size - previous;
                if (delta == 0)
                {
                    return;
                }

                if (size == _estimate)
                {
                    _measurements.Remove(index);
                }
                else
                {
                    _measurements[index] = size;
                }

                for (int node = index + 1; node <= Count;)
                {
                    var next = _prefixChanges.GetValueOrDefault(node) + delta;
                    if (next == 0)
                    {
                        _prefixChanges.Remove(node);
                    }
                    else
                    {
                        _prefixChanges[node] = next;
                    }

                    int stride = node & -node;
                    if (stride > Count - node)
                    {
                        break;
                    }

                    node += stride;
                }
            }

            private static void CheckSize(float size)
            {
                if (!float.IsFinite(size) || size <= 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(size));
                }
            }
        }
    }

    /// <summary>Virtualizes a grid of uniform logical cells in two axes.</summary>
    [UxmlElement]
    public partial class ElFixedSizeGrid : ElementVirtualViewport
    {
        /// <summary>Sets row and column counts and uniform dimensions.</summary>
        public void SetGridSize(int rows, int columns, float rowHeight, float columnWidth)
        {
            SetDimensions(rows, columns, rowHeight, columnWidth);
        }
    }

    /// <summary>Virtualizes a grid with independently measured rows and columns.</summary>
    [UxmlElement]
    public partial class ElDynamicSizeGrid : ElementVirtualViewport
    {
        /// <summary>Initializes estimated dimensions before individual measurements arrive.</summary>
        public void SetGridSize(int rows, int columns, float estimatedHeight, float estimatedWidth)
        {
            SetDimensions(rows, columns, estimatedHeight, estimatedWidth);
        }

        /// <summary>Changes a single measured row height.</summary>
        public void ResizeRow(int row, float height)
        {
            ResizeRowCore(row, height);
        }

        /// <summary>Changes a single measured column width.</summary>
        public void ResizeColumn(int column, float width)
        {
            ResizeColumnCore(column, width);
        }
    }

    /// <summary>Supplies a one-dimensional facade over the virtual viewport.</summary>
    public abstract class ElementVirtualList : ElementVirtualViewport
    {
        /// <summary>Gets whether items are arranged in columns.</summary>
        public bool Horizontal { get; private set; }

        /// <summary>Sets the item count, nominal main-axis size, and cross-axis size.</summary>
        public void SetListSize(int count, float itemSize, float crossSize, bool horizontal = false)
        {
            SetDimensions(horizontal ? 1 : count, horizontal ? count : 1, horizontal ? crossSize : itemSize,
                horizontal ? itemSize : crossSize);
            Horizontal = horizontal;
        }

        /// <summary>Sets callbacks with one logical item index.</summary>
        public void SetItemRenderer(Func<VisualElement> makeItem, Action<VisualElement, int> bindItem,
            Action<VisualElement, int> unbindItem = null)
        {
            ArgumentNullException.ThrowIfNull(bindItem);
            SetRenderer(makeItem, (cell, row, column) => bindItem(cell, Horizontal ? column : row),
                unbindItem == null ? null : (cell, row, column) => unbindItem(cell, Horizontal ? column : row));
        }

        /// <summary>Scrolls to a logical item.</summary>
        public void ScrollToItem(int index)
        {
            ScrollToCell(Horizontal ? 0 : index, Horizontal ? index : 0);
        }
    }

    /// <summary>Virtualizes a one-dimensional list with uniform item sizes.</summary>
    [UxmlElement]
    public partial class ElFixedSizeList : ElementVirtualList
    {
    }

    /// <summary>Virtualizes a one-dimensional list with individually measured sizes.</summary>
    [UxmlElement]
    public partial class ElDynamicSizeList : ElementVirtualList
    {
        /// <summary>Changes the main-axis size of a logical item.</summary>
        public void ResizeItem(int index, float size)
        {
            if (Horizontal)
            {
                ResizeColumnCore(index, size);
            }
            else
            {
                ResizeRowCore(index, size);
            }
        }
    }
}
