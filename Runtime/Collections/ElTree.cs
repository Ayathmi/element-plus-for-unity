using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Shows tree data with stable ids, native expansion, filtering, and hierarchical checks.</summary>
    [UxmlElement]
    public partial class ElTree : VisualElement
    {
        private readonly TreeView _view = new();
        private readonly Label _empty = new("No data");
        private List<NodeState> _ordered = new();
        private Dictionary<int, NodeState> _states = new();
        private HashSet<int> _visibleIds = new();
        private HashSet<int> _unfilteredExpansion;
        private Predicate<ElementTreeNode> _filter;
        private bool _showCheckbox;
        private bool _checkStrictly;

        /// <summary>Reports check-state changes after cascading and recomputing ancestors.</summary>
        public event Action<int, ElementTreeCheckState> CheckChanged;

        /// <summary>Reports the latest native row selection.</summary>
        public event Action<IReadOnlyList<ElementTreeNode>> SelectionChanged;

        /// <summary>Reports row activation, for example from Enter or double click.</summary>
        public event Action<IReadOnlyList<ElementTreeNode>> NodesChosen;

        /// <summary>Gets the underlying Unity tree control.</summary>
        public TreeView View => _view;

        /// <summary>Gets or sets whether checkbox controls are shown.</summary>
        [UxmlAttribute]
        public bool ShowCheckbox
        {
            get => _showCheckbox;
            set
            {
                _showCheckbox = value;
                _view.RefreshItems();
            }
        }

        /// <summary>Gets or sets whether checks affect only the selected node.</summary>
        [UxmlAttribute]
        public bool CheckStrictly
        {
            get => _checkStrictly;
            set
            {
                if (_checkStrictly == value)
                {
                    return;
                }

                _checkStrictly = value;
                if (value)
                {
                    foreach (var state in _ordered.Where(item => item.Check == ElementTreeCheckState.Mixed))
                    {
                        state.Check = ElementTreeCheckState.Unchecked;
                    }
                }
                else
                {
                    RecomputeHierarchy();
                }

                _view.RefreshItems();
            }
        }

        /// <summary>Gets or sets the placeholder for an empty tree or filter.</summary>
        [UxmlAttribute]
        public string EmptyText
        {
            get => _empty.text;
            set => _empty.text = value;
        }

        /// <summary>Gets or sets the nominal row height in panel pixels.</summary>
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

        /// <summary>Gets or sets whether more than one tree node can be selected.</summary>
        [UxmlAttribute]
        public bool MultipleSelection
        {
            get => _view.selectionType == SelectionType.Multiple;
            set => _view.selectionType = value ? SelectionType.Multiple : SelectionType.Single;
        }

        /// <summary>Gets or sets a binder used to add custom content to recycled row labels.</summary>
        public Action<Label, ElementTreeNode> BindLabel { get; set; }

        /// <summary>Gets the total number of visible models after filtering, including collapsed descendants.</summary>
        public int FilteredCount => _visibleIds.Count;

        /// <summary>Creates a tree backed by Unity's recycled visual rows.</summary>
        public ElTree()
        {
            AddToClassList("el-collection");
            _view.AddToClassList("el-collection__view");
            _view.fixedItemHeight = 26;
            _view.virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;
            _view.makeItem = () => new TreeRow(OnToggle);
            _view.bindItem = BindRow;
            _view.unbindItem = (element, _) => ((TreeRow)element).Unbind();
            _view.selectionChanged += selection => SelectionChanged?.Invoke(ToNodes(selection));
            _view.itemsChosen += selection => NodesChosen?.Invoke(ToNodes(selection));
            Add(_view);
            _empty.AddToClassList("el-collection__empty");
            Add(_empty);
        }

        /// <summary>Replaces tree nodes while retaining check, expansion, and selection for shared ids.</summary>
        public void SetNodes(IEnumerable<ElementTreeNode> roots)
        {
            ArgumentNullException.ThrowIfNull(roots);
            var rootsArray = roots.ToArray();
            var nextStates = new Dictionary<int, NodeState>();
            var nextOrder = new List<NodeState>();
            var stack = new Stack<(ElementTreeNode Node, NodeState Parent)>();
            for (int index = rootsArray.Length - 1; index >= 0; index--)
            {
                stack.Push((rootsArray[index], null));
            }

            while (stack.TryPop(out var candidate))
            {
                if (candidate.Node == null || nextStates.ContainsKey(candidate.Node.Id))
                {
                    throw new ArgumentException("Every tree node must have a unique id.", nameof(roots));
                }

                var state = new NodeState(candidate.Node, candidate.Parent);
                if (_states.TryGetValue(candidate.Node.Id, out var previous))
                {
                    state.Check = previous.Check;
                }

                nextStates.Add(candidate.Node.Id, state);
                nextOrder.Add(state);
                candidate.Parent?.Children.Add(state);
                for (int index = candidate.Node.Children.Count - 1; index >= 0; index--)
                {
                    stack.Push((candidate.Node.Children[index], state));
                }
            }

            var expanded = ExpandedIds();
            var selected = SelectionIds();
            _ordered = nextOrder;
            _states = nextStates;
            RecomputeHierarchy();
            Rebuild(expanded, selected);
        }

        /// <summary>Filters by label or other data and retains ancestors of matching descendants.</summary>
        public void SetFilter(Predicate<ElementTreeNode> filter)
        {
            if (_filter == null && filter != null)
            {
                _unfilteredExpansion = ExpandedIds();
            }

            var expanded = filter == null && _unfilteredExpansion != null ? _unfilteredExpansion : ExpandedIds();
            var selected = SelectionIds();
            _filter = filter;
            Rebuild(expanded, selected);
            if (filter == null)
            {
                _unfilteredExpansion = null;
            }
        }

        /// <summary>Gets the current check state for the given id.</summary>
        public ElementTreeCheckState GetCheckState(int id)
        {
            return _states[id].Check;
        }

        /// <summary>Gets a snapshot of the checked ids in source order.</summary>
        public IReadOnlyList<int> GetCheckedIds(bool leavesOnly = false)
        {
            return Array.AsReadOnly(_ordered.Where(state => state.Check == ElementTreeCheckState.Checked &&
                (!leavesOnly || state.Children.Count == 0)).Select(state => state.Node.Id).ToArray());
        }

        /// <summary>Checks or clears an enabled node and, in cascade mode, enabled descendants.</summary>
        public bool TrySetChecked(int id, bool isChecked)
        {
            if (!_states.TryGetValue(id, out var state) || state.Node.Disabled)
            {
                return false;
            }

            var target = isChecked ? ElementTreeCheckState.Checked : ElementTreeCheckState.Unchecked;
            var changes = new List<NodeState>();
            SetCheck(state, target, changes);
            if (!_checkStrictly)
            {
                var stack = new Stack<NodeState>(state.Children);
                while (stack.TryPop(out var child))
                {
                    if (child.Node.Disabled)
                    {
                        continue;
                    }

                    SetCheck(child, target, changes);
                    foreach (var descendant in child.Children)
                    {
                        stack.Push(descendant);
                    }
                }

                var parent = state.Parent;
                while (parent != null)
                {
                    SetCheck(parent, Aggregate(parent), changes);
                    parent = parent.Parent;
                }
            }

            _view.RefreshItems();
            var notifications = changes.Select(change => (change.Node.Id, change.Check)).ToArray();
            foreach (var (changedId, value) in notifications)
            {
                CheckChanged?.Invoke(changedId, value);
            }

            return true;
        }

        private static IReadOnlyList<ElementTreeNode> ToNodes(IEnumerable<object> items)
        {
            return Array.AsReadOnly(items.OfType<NodeState>().Select(state => state.Node).ToArray());
        }

        private static void SetCheck(NodeState state, ElementTreeCheckState value, List<NodeState> changes)
        {
            if (state.Check != value && !state.Node.Disabled)
            {
                state.Check = value;
                changes.Add(state);
            }
        }

        private static ElementTreeCheckState Aggregate(NodeState state)
        {
            ElementTreeCheckState? first = null;
            foreach (var child in state.Children)
            {
                if (child.Node.Disabled)
                {
                    continue;
                }

                if (child.Check == ElementTreeCheckState.Mixed || first.HasValue && child.Check != first)
                {
                    return ElementTreeCheckState.Mixed;
                }

                first = child.Check;
            }

            return first ?? state.Check;
        }

        private void RecomputeHierarchy()
        {
            if (_checkStrictly)
            {
                return;
            }

            for (int index = _ordered.Count - 1; index >= 0; index--)
            {
                var state = _ordered[index];
                if (!state.Node.Disabled)
                {
                    state.Check = Aggregate(state);
                }
            }
        }

        private HashSet<int> ExpandedIds()
        {
            return _visibleIds.Where(_view.IsExpanded).ToHashSet();
        }

        private int[] SelectionIds()
        {
            return _view.selectedItems.OfType<NodeState>().Select(item => item.Node.Id).ToArray();
        }

        private void Rebuild(HashSet<int> expanded, int[] selected)
        {
            var treeById = new Dictionary<int, TreeViewItemData<NodeState>>();
            var visible = new HashSet<int>();
            for (int index = _ordered.Count - 1; index >= 0; index--)
            {
                var state = _ordered[index];
                var subtree = new List<TreeViewItemData<NodeState>>();
                foreach (var child in state.Children)
                {
                    if (treeById.TryGetValue(child.Node.Id, out var data))
                    {
                        subtree.Add(data);
                    }
                }

                if (_filter == null || _filter(state.Node) || subtree.Count > 0)
                {
                    visible.Add(state.Node.Id);
                    treeById.Add(state.Node.Id, new TreeViewItemData<NodeState>(state.Node.Id, state, subtree));
                }
            }

            var roots = _ordered.Where(state => state.Parent == null && visible.Contains(state.Node.Id))
                .Select(state => treeById[state.Node.Id]).ToList();
            _visibleIds = visible;
            _view.SetRootItems(roots);
            if (_filter != null)
            {
                _view.ExpandAll();
            }
            else
            {
                _view.CollapseAll();
                foreach (var item in _ordered.Where(state => expanded.Contains(state.Node.Id) && visible.Contains(state.Node.Id)))
                {
                    _view.ExpandItem(item.Node.Id, false, false);
                }

                _view.RefreshItems();
            }

            _view.SetSelectionByIdWithoutNotify(selected.Where(visible.Contains));
            _empty.style.display = visible.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void BindRow(VisualElement element, int index)
        {
            var state = _view.GetItemDataForIndex<NodeState>(index);
            ((TreeRow)element).Bind(state, _showCheckbox, BindLabel);
        }

        private void OnToggle(int id, bool state)
        {
            TrySetChecked(id, state);
        }

        /// <summary>Holds the mutable check state for an immutable node.</summary>
        private sealed class NodeState
        {
            internal ElementTreeNode Node { get; }
            internal NodeState Parent { get; }
            internal List<NodeState> Children { get; } = new();
            internal ElementTreeCheckState Check { get; set; }

            internal NodeState(ElementTreeNode node, NodeState parent)
            {
                Node = node;
                Parent = parent;
            }
        }

        /// <summary>Reuses one toggle and associated label for visible tree rows.</summary>
        private sealed class TreeRow : VisualElement
        {
            private readonly Toggle _toggle = new();
            private readonly Label _label = new();
            private int _id = -1;

            internal TreeRow(Action<int, bool> toggleChanged)
            {
                AddToClassList("el-tree__row");
                _toggle.RegisterValueChangedCallback(change =>
                {
                    change.StopPropagation();
                    if (_id >= 0)
                    {
                        toggleChanged(_id, change.newValue);
                    }
                });
                Add(_toggle);
                Add(_label);
            }

            internal void Bind(NodeState state, bool showCheckbox, Action<Label, ElementTreeNode> bindLabel)
            {
                _id = state.Node.Id;
                _label.text = state.Node.Label;
                _toggle.style.display = showCheckbox ? DisplayStyle.Flex : DisplayStyle.None;
                _toggle.SetEnabled(!state.Node.Disabled);
                _toggle.SetValueWithoutNotify(state.Check == ElementTreeCheckState.Checked);
                _toggle.showMixedValue = state.Check == ElementTreeCheckState.Mixed;
                bindLabel?.Invoke(_label, state.Node);
            }

            internal void Unbind()
            {
                _id = -1;
                _label.Clear();
                _label.tooltip = null;
            }
        }
    }

    /// <summary>Uses fixed-height rows for virtualized trees with large item counts.</summary>
    [UxmlElement]
    public partial class ElTreeV2 : ElTree
    {
        /// <summary>Creates a fixed-row-height tree.</summary>
        public ElTreeV2()
        {
            View.virtualizationMethod = CollectionVirtualizationMethod.FixedHeight;
        }
    }
}
