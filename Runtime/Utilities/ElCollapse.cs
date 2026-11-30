using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Groups expandable panels with optional accordion semantics.</summary>
    [UxmlElement]
    public partial class ElCollapse : VisualElement
    {
        private bool _accordion;
        private ElCollapseIconPosition _iconPosition = ElCollapseIconPosition.Right;
        private int _revision;

        /// <summary>Raised with the active item identifiers after a state change.</summary>
        public event Action<IReadOnlyList<string>> Changed;

        /// <summary>Gets a snapshot of the currently expanded item identifiers.</summary>
        public IReadOnlyList<string> ActiveNames => Items()
            .Select((item, index) => (item, index))
            .Where(entry => entry.item.Expanded)
            .Select(entry => GetId(entry.item, entry.index))
            .ToArray();

        /// <summary>Gets or sets a synchronous guard for user-initiated changes.</summary>
        public Func<ElCollapseItem, bool, bool> BeforeToggle { get; set; }

        /// <summary>Gets or sets an asynchronous guard for user-initiated changes.</summary>
        public Func<ElCollapseItem, bool, ValueTask<bool>> BeforeToggleAsync { get; set; }

        /// <summary>Gets or sets whether at most one item can be expanded.</summary>
        [UxmlAttribute]
        public bool Accordion
        {
            get => _accordion;
            set
            {
                if (_accordion != value)
                {
                    _accordion = value;
                    RefreshItems();
                }
            }
        }

        /// <summary>Gets or sets the side on which item icons appear.</summary>
        [UxmlAttribute]
        public ElCollapseIconPosition ExpandIconPosition
        {
            get => _iconPosition;
            set
            {
                _iconPosition = value;
                RefreshItems();
            }
        }

        /// <summary>Creates a group for declaratively nested collapse items.</summary>
        public ElCollapse()
        {
            AddToClassList("el-collapse");
            RegisterCallback<AttachToPanelEvent>(OnAttach);
        }

        /// <summary>Sets the expanded items by identifier.</summary>
        public void SetActiveNames(IEnumerable<string> names)
        {
            ArgumentNullException.ThrowIfNull(names);
            var requested = new HashSet<string>(names, StringComparer.Ordinal);
            ElCollapseItem[] items = Items();
            bool alreadyOpened = false;
            bool changed = false;
            for (int index = 0; index < items.Length; index++)
            {
                bool open = requested.Contains(GetId(items[index], index)) && (!Accordion || !alreadyOpened);
                alreadyOpened |= open;
                changed |= items[index].Expanded != open;
                items[index].ApplyExpanded(open, animate: true);
            }

            Publish(changed);
        }

        /// <summary>Refreshes direct children after changing their structure at runtime.</summary>
        public void RefreshItems()
        {
            ElCollapseItem[] items = Items();
            bool hasExpandedItem = false;
            bool changed = false;
            foreach (ElCollapseItem item in items)
            {
                item.SetIconPosition(ExpandIconPosition);
                if (Accordion && hasExpandedItem && item.Expanded)
                {
                    item.ApplyExpanded(false, animate: false);
                    changed = true;
                }

                hasExpandedItem |= item.Expanded;
            }

            Publish(changed);
        }

        /// <summary>Requests a guarded toggle of one of the group's items.</summary>
        public async ValueTask<bool> ToggleAsync(ElCollapseItem item)
        {
            if (item?.parent != this || item.Disabled)
            {
                return false;
            }

            bool expanded = !item.Expanded;
            int revision = _revision;
            try
            {
                if (BeforeToggle?.Invoke(item, expanded) == false ||
                    (BeforeToggleAsync != null && !await BeforeToggleAsync(item, expanded)))
                {
                    return false;
                }
            }
            catch (Exception)
            {
                return false;
            }

            return revision == _revision && item.parent == this && !item.Disabled && SetExpanded(item, expanded);
        }

        /// <summary>Applies an explicit expanded state while preserving accordion exclusivity.</summary>
        internal bool SetExpanded(ElCollapseItem item, bool expanded)
        {
            if (item.parent != this || item.Expanded == expanded)
            {
                return false;
            }

            if (expanded && Accordion)
            {
                foreach (ElCollapseItem other in Items())
                {
                    if (other != item && other.Expanded)
                    {
                        other.ApplyExpanded(false, animate: true);
                    }
                }
            }

            item.ApplyExpanded(expanded, animate: true);
            Publish(true);
            return true;
        }

        private void OnAttach(AttachToPanelEvent change)
        {
            if (change.target == this)
            {
                schedule.Execute(RefreshItems);
            }
        }

        private void Publish(bool changed)
        {
            if (changed)
            {
                _revision++;
                Changed?.Invoke(ActiveNames);
            }
        }

        private ElCollapseItem[] Items()
        {
            return Children().OfType<ElCollapseItem>().ToArray();
        }

        private static string GetId(ElCollapseItem item, int index)
        {
            return !string.IsNullOrEmpty(item.ItemId) ? item.ItemId
                : !string.IsNullOrEmpty(item.name) ? item.name : index.ToString(CultureInfo.InvariantCulture);
        }
    }
}
