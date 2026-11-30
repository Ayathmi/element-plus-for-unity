using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Defines a labeled branch or leaf for cascading selection.</summary>
    public sealed class ElementCascaderNode
    {
        /// <summary>Gets the stable value within the parent level.</summary>
        public string Value { get; }

        /// <summary>Gets the displayed label.</summary>
        public string Label { get; }

        /// <summary>Gets whether this branch or leaf is unavailable.</summary>
        public bool Disabled { get; }

        /// <summary>Gets the child choices.</summary>
        public IReadOnlyList<ElementCascaderNode> Children { get; }

        /// <summary>Creates a choice with optional children.</summary>
        public ElementCascaderNode(string value, string label, IEnumerable<ElementCascaderNode> children = null, bool disabled = false)
        {
            ArgumentException.ThrowIfNullOrEmpty(value);
            Value = value;
            Label = label ?? value;
            Disabled = disabled;
            Children = Array.AsReadOnly((children ?? Array.Empty<ElementCascaderNode>()).ToArray());
            ValidateLevel(Children);
        }

        /// <summary>Requires non-null choices with unique keys within a level.</summary>
        internal static void ValidateLevel(IEnumerable<ElementCascaderNode> nodes)
        {
            var values = new HashSet<string>(StringComparer.Ordinal);

            foreach (ElementCascaderNode node in nodes)
            {
                if (node == null || !values.Add(node.Value))
                {
                    throw new ArgumentException("Cascader nodes require distinct sibling keys.", nameof(nodes));
                }
            }
        }
    }

    /// <summary>Displays a hierarchy as columns of progressively narrower choices.</summary>
    [UxmlElement]
    public partial class ElCascaderPanel : VisualElement
    {
        /// <summary>Raised when the user or caller commits a valid path.</summary>
        public event Action<IReadOnlyList<ElementCascaderNode>> PathSelected;

        private readonly VisualElement _definitions;
        private readonly VisualElement _columns;
        private readonly List<ElementCascaderNode> _visited = new List<ElementCascaderNode>();
        private ElementCascaderNode[] _roots = Array.Empty<ElementCascaderNode>();
        private ElementCascaderNode[] _selection = Array.Empty<ElementCascaderNode>();
        private bool _providedNodes;
        private bool _allowBranchSelection;

        /// <inheritdoc />
        public override VisualElement contentContainer => _definitions;

        /// <summary>Gets a snapshot of the committed node path.</summary>
        public IReadOnlyList<ElementCascaderNode> SelectedPath => Array.AsReadOnly(_selection);

        /// <summary>Gets or sets whether a branch can be selected without visiting its descendants.</summary>
        [UxmlAttribute]
        public bool AllowBranchSelection
        {
            get => _allowBranchSelection;
            set
            {
                _allowBranchSelection = value;
                BuildColumns();
            }
        }

        /// <summary>Creates a cascading panel with a hidden UXML definition slot.</summary>
        public ElCascaderPanel()
        {
            AddToClassList("el-cascader-panel");
            _columns = new VisualElement();
            _columns.AddToClassList("el-cascader-panel__columns");
            _definitions = new VisualElement { pickingMode = PickingMode.Ignore };
            _definitions.style.display = DisplayStyle.None;
            hierarchy.Add(_columns);
            hierarchy.Add(_definitions);
            RegisterCallback<AttachToPanelEvent>(_ => RefreshNodes());
        }

        /// <summary>Replaces the hierarchy and resets traversal and selection.</summary>
        public void SetNodes(IEnumerable<ElementCascaderNode> nodes)
        {
            ArgumentNullException.ThrowIfNull(nodes);
            ElementCascaderNode[] roots = nodes.ToArray();
            ElementCascaderNode.ValidateLevel(roots);
            _providedNodes = true;
            UpdateNodes(roots);
        }

        /// <summary>Rebuilds the hierarchy from nested option groups and options when using UXML.</summary>
        public void RefreshNodes()
        {
            if (!_providedNodes)
            {
                ElementCascaderNode[] roots = BuildNodes(_definitions).ToArray();
                ElementCascaderNode.ValidateLevel(roots);
                UpdateNodes(roots);
            }
        }

        /// <summary>Attempts to commit a path of keys starting at the first column.</summary>
        public bool SelectPath(params string[] values)
        {
            if (values == null || values.Length == 0)
            {
                return false;
            }

            if (_roots.Length == 0)
            {
                RefreshNodes();
            }

            var path = new List<ElementCascaderNode>();
            IReadOnlyList<ElementCascaderNode> column = _roots;

            foreach (string key in values)
            {
                ElementCascaderNode node = column.FirstOrDefault(candidate => candidate.Value == key && !candidate.Disabled);

                if (node == null)
                {
                    return false;
                }

                path.Add(node);
                column = node.Children;
            }

            if (!AllowBranchSelection && column.Count > 0)
            {
                return false;
            }

            _visited.Clear();
            _visited.AddRange(path);
            CommitPath();
            BuildColumns();
            return true;
        }

        /// <summary>Converts declarative option groups into navigation branches.</summary>
        private static IEnumerable<ElementCascaderNode> BuildNodes(VisualElement definitions)
        {
            foreach (VisualElement definition in definitions.Children())
            {
                if (definition is ElOptionGroup group)
                {
                    yield return new ElementCascaderNode(group.OptionValue ?? group.Title, group.Title,
                        BuildNodes(group.contentContainer), group.Disabled);
                }
                else if (definition is ElOption option)
                {
                    yield return new ElementCascaderNode(option.OptionValue ?? option.text, option.text, disabled: option.Disabled);
                }
            }
        }

        /// <summary>Updates the root level and clears stale navigation state.</summary>
        private void UpdateNodes(ElementCascaderNode[] roots)
        {
            _roots = roots;
            _visited.Clear();
            _selection = Array.Empty<ElementCascaderNode>();
            BuildColumns();
        }

        /// <summary>Builds the visible columns for the current navigation path.</summary>
        private void BuildColumns()
        {
            _columns.Clear();
            IReadOnlyList<ElementCascaderNode> nodes = _roots;

            for (int index = 0; nodes.Count > 0; index++)
            {
                _columns.Add(CreateColumn(nodes, index));

                if (index >= _visited.Count)
                {
                    return;
                }

                nodes = _visited[index].Children;
            }
        }

        /// <summary>Creates one column of available choices.</summary>
        private ScrollView CreateColumn(IReadOnlyList<ElementCascaderNode> nodes, int level)
        {
            var column = new ScrollView();
            column.AddToClassList("el-cascader-panel__column");

            foreach (ElementCascaderNode node in nodes)
            {
                var row = new VisualElement();
                row.AddToClassList("el-cascader-panel__row");
                bool branch = node.Children.Count > 0;
                bool current = level < _visited.Count && _visited[level] == node;
                var open = new Button(() => Visit(node, level, !branch))
                {
                    text = branch ? node.Label + "  ›" : node.Label,
                    name = "cascader-option-" + node.Value
                };
                open.AddToClassList("el-select__option");
                open.EnableInClassList("el-select__option--selected", current);
                open.SetEnabled(!node.Disabled);
                row.Add(open);

                if (branch && AllowBranchSelection)
                {
                    var choose = new Button(() => Visit(node, level, true)) { text = "✓", tooltip = $"Select {node.Label}" };
                    choose.SetEnabled(!node.Disabled);
                    row.Add(choose);
                }

                column.Add(row);
            }

            return column;
        }

        /// <summary>Visits a branch or commits the choice when a leaf is chosen.</summary>
        private void Visit(ElementCascaderNode node, int level, bool commit)
        {
            if (level < _visited.Count)
            {
                _visited.RemoveRange(level, _visited.Count - level);
            }

            _visited.Add(node);

            if (commit)
            {
                CommitPath();
            }

            BuildColumns();
        }

        /// <summary>Publishes the current path as an immutable snapshot.</summary>
        private void CommitPath()
        {
            _selection = _visited.ToArray();
            PathSelected?.Invoke(SelectedPath);
        }
    }

    /// <summary>Opens a cascading selector from a compact button.</summary>
    [UxmlElement]
    public partial class ElCascader : ElDropdown
    {
        /// <summary>Raised when a cascader path is committed.</summary>
        public event Action<IReadOnlyList<ElementCascaderNode>> PathSelected;

        private readonly ElCascaderPanel _panel;
        private string _pathSeparator = " / ";
        private string _placeholder = "Select path";

        /// <inheritdoc />
        public override VisualElement contentContainer => _panel.contentContainer;

        /// <summary>Gets the selected hierarchy path.</summary>
        public IReadOnlyList<ElementCascaderNode> SelectedPath => _panel.SelectedPath;

        /// <summary>Gets or sets the prompt while no path is selected.</summary>
        [UxmlAttribute]
        public string Placeholder
        {
            get => _placeholder;
            set
            {
                _placeholder = value;
                if (SelectedPath.Count == 0)
                {
                    Text = value;
                }
            }
        }

        /// <summary>Gets or sets the separator used to display the path.</summary>
        [UxmlAttribute]
        public string PathSeparator
        {
            get => _pathSeparator;
            set
            {
                _pathSeparator = value;
                if (SelectedPath.Count > 0)
                {
                    Text = string.Join(_pathSeparator, SelectedPath.Select(node => node.Label));
                }
            }
        }

        /// <summary>Gets or sets whether branches can be selected directly.</summary>
        [UxmlAttribute]
        public bool AllowBranchSelection
        {
            get => _panel.AllowBranchSelection;
            set => _panel.AllowBranchSelection = value;
        }

        /// <summary>Creates a selectable hierarchy in a collapsed dropdown.</summary>
        public ElCascader()
        {
            AddToClassList("el-cascader");
            Text = _placeholder;
            _panel = new ElCascaderPanel();
            _panel.PathSelected += CommitSelection;
            base.contentContainer.Add(_panel);
        }

        /// <summary>Assigns the root hierarchy options.</summary>
        public void SetNodes(IEnumerable<ElementCascaderNode> nodes)
        {
            _panel.SetNodes(nodes);
            Text = _placeholder;
        }

        /// <summary>Selects an available path by key.</summary>
        public bool SelectPath(params string[] values)
        {
            return _panel.SelectPath(values);
        }

        /// <summary>Updates the compact label, closes the list, and publishes the chosen path.</summary>
        private void CommitSelection(IReadOnlyList<ElementCascaderNode> path)
        {
            Text = string.Join(_pathSeparator, path.Select(node => node.Label));
            Select(string.Join("/", path.Select(node => node.Value)));
            PathSelected?.Invoke(path);
        }
    }

    /// <summary>Lists searchable tree nodes in a virtualized single or multiple selector.</summary>
    [UxmlElement]
    public partial class ElTreeSelect : ElSelectV2
    {
        private Dictionary<string, ElementTreeNode> _nodeByKey = new Dictionary<string, ElementTreeNode>(StringComparer.Ordinal);
        private ElementTreeNode[] _nodes = Array.Empty<ElementTreeNode>();
        private bool _leafOnly;

        /// <summary>Gets the selected node when using a programmatic tree source.</summary>
        public ElementTreeNode SelectedNode => value == null ? null : _nodeByKey.GetValueOrDefault(value);

        /// <summary>Gets or sets whether parent nodes are unavailable as choices.</summary>
        [UxmlAttribute]
        public bool LeafOnly
        {
            get => _leafOnly;
            set
            {
                _leafOnly = value;
                if (_nodes.Length > 0)
                {
                    RefreshTreeOptions(_nodes);
                }
            }
        }

        /// <summary>Creates a filtered selector for hierarchical data.</summary>
        public ElTreeSelect()
        {
            AddToClassList("el-tree-select");
            Filterable = true;
        }

        /// <summary>Assigns tree data shared with the Element Plus tree views.</summary>
        public void SetNodes(IEnumerable<ElementTreeNode> nodes)
        {
            ArgumentNullException.ThrowIfNull(nodes);
            RefreshTreeOptions(nodes.ToArray());
        }

        /// <summary>Builds a virtual option snapshot and associates each option key with its node.</summary>
        private void RefreshTreeOptions(ElementTreeNode[] roots)
        {
            var nodeByKey = new Dictionary<string, ElementTreeNode>(StringComparer.Ordinal);
            var options = new List<ElementSelectOption>();
            AddTreeOptions(roots, options, nodeByKey, 0, false);
            _nodes = roots;
            _nodeByKey = nodeByKey;
            SetOptions(options);
        }

        /// <summary>Preserves tree order and indentation while projecting available choices.</summary>
        private void AddTreeOptions(
            IEnumerable<ElementTreeNode> nodes,
            ICollection<ElementSelectOption> options,
            IDictionary<string, ElementTreeNode> nodeByKey,
            int depth,
            bool parentDisabled)
        {
            foreach (ElementTreeNode node in nodes)
            {
                string key = node.Id.ToString(CultureInfo.InvariantCulture);
                nodeByKey.Add(key, node);
                bool disabled = node.Disabled || parentDisabled;
                string label = new string('\u00a0', depth * 2) + node.Label;
                options.Add(new ElementSelectOption(key, label, disabled || (_leafOnly && node.Children.Count > 0)));
                AddTreeOptions(node.Children, options, nodeByKey, depth + 1, disabled);
            }
        }
    }
}
