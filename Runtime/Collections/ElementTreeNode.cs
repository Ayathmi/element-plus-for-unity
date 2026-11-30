using System;
using System.Collections.Generic;
using System.Linq;

namespace ElementPlus.UI
{
    /// <summary>Contains a stable tree key, visible text, payload, and children.</summary>
    public sealed class ElementTreeNode
    {
        /// <summary>Gets the unique nonnegative identifier.</summary>
        public int Id { get; }

        /// <summary>Gets the visible row text.</summary>
        public string Label { get; }

        /// <summary>Gets the caller payload.</summary>
        public object Data { get; }

        /// <summary>Gets whether check interaction is disabled.</summary>
        public bool Disabled { get; }

        /// <summary>Gets the immutable child list for the model snapshot.</summary>
        public IReadOnlyList<ElementTreeNode> Children { get; }

        /// <summary>Describes a tree node with user-provided data and descendants.</summary>
        public ElementTreeNode(int id, string label, IEnumerable<ElementTreeNode> children = null, object data = null, bool disabled = false)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(id);
            ArgumentNullException.ThrowIfNull(label);
            Id = id;
            Label = label;
            Data = data;
            Disabled = disabled;
            Children = Array.AsReadOnly(children?.ToArray() ?? Array.Empty<ElementTreeNode>());
        }
    }

    /// <summary>Identifies the three check states of a hierarchical tree.</summary>
    public enum ElementTreeCheckState
    {
        Unchecked,
        Checked,
        Mixed
    }
}
