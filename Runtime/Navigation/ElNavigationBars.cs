using System;
using System.Linq;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Displays a path with a separator between adjacent breadcrumbs.</summary>
    [UxmlElement]
    public partial class ElBreadcrumb : VisualElement
    {
        private string _separator = "/";

        /// <summary>Gets or sets the text between breadcrumb items.</summary>
        [UxmlAttribute]
        public string Separator
        {
            get => _separator;
            set
            {
                _separator = value;
                RefreshItems();
            }
        }

        /// <summary>Creates a horizontal path of links.</summary>
        public ElBreadcrumb()
        {
            AddToClassList("el-breadcrumb");
            RegisterCallback<AttachToPanelEvent>(_ => RefreshItems());
            RegisterCallback<GeometryChangedEvent>(_ => RefreshItems());
        }

        /// <summary>Refreshes separator placement and the terminal breadcrumb styling.</summary>
        public void RefreshItems()
        {
            ElBreadcrumbItem[] items = Children().OfType<ElBreadcrumbItem>().ToArray();

            for (int index = 0; index < items.Length; index++)
            {
                items[index].SetTrailingSeparator(_separator, index == items.Length - 1);
            }
        }
    }

    /// <summary>Represents one link or text segment of a breadcrumb path.</summary>
    [UxmlElement]
    public partial class ElBreadcrumbItem : VisualElement
    {
        /// <summary>Raised when the breadcrumb link is activated.</summary>
        public event Action Activated;

        private readonly ElLink _link;
        private readonly Label _separator;

        /// <summary>Gets or sets the segment text.</summary>
        [UxmlAttribute]
        public string Text
        {
            get => _link.text;
            set => _link.text = value;
        }

        /// <summary>Gets or sets the optional web address opened by the link.</summary>
        [UxmlAttribute]
        public string Href
        {
            get => _link.Href;
            set => _link.Href = value;
        }

        /// <summary>Creates a breadcrumb segment and separator.</summary>
        public ElBreadcrumbItem()
        {
            AddToClassList("el-breadcrumb-item");
            _link = new ElLink();
            _link.clicked += () => Activated?.Invoke();
            _separator = new Label { pickingMode = PickingMode.Ignore };
            _separator.AddToClassList("el-breadcrumb-item__separator");
            hierarchy.Add(_link);
            hierarchy.Add(_separator);
            SetTrailingSeparator(null, true);
        }

        /// <summary>Shows the separator only when another breadcrumb follows this segment.</summary>
        internal void SetTrailingSeparator(string text, bool terminal)
        {
            _separator.text = text;
            _separator.style.display = terminal || string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
            EnableInClassList("el-breadcrumb-item--current", terminal);
        }
    }

    /// <summary>Shows a back action, a page title, and arbitrary trailing content.</summary>
    [UxmlElement]
    public partial class ElPageHeader : VisualElement
    {
        /// <summary>Raised when the user chooses the back action.</summary>
        public event Action BackRequested;

        private readonly ElButton _back;
        private readonly Label _title;
        private readonly VisualElement _content;

        /// <inheritdoc />
        public override VisualElement contentContainer => _content;

        /// <summary>Gets or sets the page title.</summary>
        [UxmlAttribute]
        public string Title
        {
            get => _title.text;
            set => _title.text = value;
        }

        /// <summary>Gets or sets the back action caption.</summary>
        [UxmlAttribute]
        public string BackText
        {
            get => _back.text;
            set => _back.text = value;
        }

        /// <summary>Gets or sets whether the back action should be visible.</summary>
        [UxmlAttribute]
        public bool ShowBack
        {
            get => _back.style.display.value == DisplayStyle.Flex;
            set => _back.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Creates a page header with a keyboard-operable back action.</summary>
        public ElPageHeader()
        {
            AddToClassList("el-page-header");
            _back = new ElButton { Appearance = ElementButtonAppearance.Link, text = "Back" };
            _back.clicked += () => BackRequested?.Invoke();
            _title = new Label();
            _title.AddToClassList("el-page-header__title");
            _content = new VisualElement();
            _content.AddToClassList("el-page-header__content");
            hierarchy.Add(_back);
            hierarchy.Add(_title);
            hierarchy.Add(_content);
            ShowBack = true;
        }
    }

    /// <summary>Tracks the active item across a navigation menu and its groups.</summary>
    [UxmlElement]
    public partial class ElMenu : VisualElement
    {
        /// <summary>Raised when a menu item is selected by the user or a call to Select.</summary>
        public event Action<ElMenuItem> SelectionChanged;

        private string _activeKey;

        /// <summary>Gets or sets the key of the active item without invoking its action.</summary>
        [UxmlAttribute]
        public string ActiveKey
        {
            get => _activeKey;
            set
            {
                _activeKey = value;
                RefreshItems();
            }
        }

        /// <summary>Gets or sets whether top-level menu groups are laid out horizontally.</summary>
        [UxmlAttribute]
        public bool Horizontal
        {
            get => ClassListContains("el-menu--horizontal");
            set => EnableInClassList("el-menu--horizontal", value);
        }

        /// <summary>Creates a vertical menu.</summary>
        public ElMenu()
        {
            AddToClassList("el-menu");
            RegisterCallback<AttachToPanelEvent>(_ => RefreshItems());
        }

        /// <summary>Selects the first enabled menu item with the given key.</summary>
        public bool Select(string key)
        {
            ElMenuItem item = this.Query<ElMenuItem>().ToList().FirstOrDefault(candidate =>
                candidate.GetFirstAncestorOfType<ElMenu>() == this && candidate.Key == key && candidate.enabledInHierarchy);

            if (item == null)
            {
                return false;
            }

            Activate(item);
            return true;
        }

        /// <summary>Updates the selected key and invokes the action for a chosen entry.</summary>
        internal void Activate(ElMenuItem item)
        {
            ActiveKey = item.Key;
            SelectionChanged?.Invoke(item);
        }

        /// <summary>Styles the active item without selecting items from nested menus.</summary>
        private void RefreshItems()
        {
            this.Query<ElMenuItem>().ForEach(item =>
            {
                if (item.GetFirstAncestorOfType<ElMenu>() == this)
                {
                    item.EnableInClassList("el-menu-item--active", _activeKey != null && item.Key == _activeKey);
                }
            });
        }
    }

    /// <summary>Exposes one selectable entry in a menu.</summary>
    [UxmlElement]
    public partial class ElMenuItem : ElButton
    {
        /// <summary>Gets or sets the item's stable key.</summary>
        [UxmlAttribute]
        public string Key { get; set; }

        /// <summary>Creates a menu entry with native keyboard and pointer handling.</summary>
        public ElMenuItem()
        {
            AddToClassList("el-menu-item");
            Appearance = ElementButtonAppearance.Text;
            clicked += () => GetFirstAncestorOfType<ElMenu>()?.Activate(this);
        }
    }

    /// <summary>Groups several menu entries under a labeled heading.</summary>
    [UxmlElement]
    public partial class ElMenuItemGroup : VisualElement
    {
        /// <summary>Contains the menu entries below the heading.</summary>
        protected readonly VisualElement Items;

        private readonly Label _title;

        /// <inheritdoc />
        public override VisualElement contentContainer => Items;

        /// <summary>Gets or sets the group heading.</summary>
        [UxmlAttribute]
        public string Title
        {
            get => _title.text;
            set
            {
                _title.text = value;
                OnTitleChanged(value);
            }
        }

        /// <summary>Creates a permanently visible group of menu entries.</summary>
        public ElMenuItemGroup()
        {
            AddToClassList("el-menu-item-group");
            _title = new Label();
            _title.AddToClassList("el-menu-item-group__title");
            Items = new VisualElement();
            Items.AddToClassList("el-menu-item-group__items");
            hierarchy.Add(_title);
            hierarchy.Add(Items);
        }

        /// <summary>Updates alternative heading presentations when the text changes.</summary>
        protected virtual void OnTitleChanged(string title)
        {
        }
    }

    /// <summary>Reveals a nested menu group through a heading button.</summary>
    [UxmlElement]
    public partial class ElSubMenu : ElMenuItemGroup
    {
        /// <summary>Raised when the submenu is expanded or collapsed.</summary>
        public event Action<bool> ExpandedChanged;

        private readonly ElButton _toggle;

        /// <summary>Gets or sets whether the submenu entries are visible.</summary>
        [UxmlAttribute]
        public bool Expanded
        {
            get => Items.style.display.value == DisplayStyle.Flex;
            set
            {
                if (Expanded != value)
                {
                    Items.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
                    EnableInClassList("el-sub-menu--expanded", value);
                    ExpandedChanged?.Invoke(value);
                }
            }
        }

        /// <summary>Creates a collapsible group with a keyboard-operable heading.</summary>
        public ElSubMenu()
        {
            AddToClassList("el-sub-menu");
            _toggle = new ElButton { Appearance = ElementButtonAppearance.Text };
            _toggle.AddToClassList("el-sub-menu__trigger");
            _toggle.clicked += () => Expanded = !Expanded;
            hierarchy.Insert(0, _toggle);
            Items.style.display = DisplayStyle.None;
        }

        /// <inheritdoc />
        protected override void OnTitleChanged(string title)
        {
            _toggle.text = title;
        }
    }

    /// <summary>Opens a list of actions from a trigger button.</summary>
    [UxmlElement]
    public partial class ElDropdown : VisualElement
    {
        /// <summary>Raised when a command is chosen from the dropdown.</summary>
        public event Action<string> Commanded;

        private readonly ElButton _trigger;
        private readonly VisualElement _menu;
        private VisualElement _panelRoot;

        /// <inheritdoc />
        public override VisualElement contentContainer => _menu;

        /// <summary>Gets or sets the trigger button text.</summary>
        [UxmlAttribute]
        public string Text
        {
            get => _trigger.text;
            set => _trigger.text = value;
        }

        /// <summary>Gets or sets whether pointer hover can open the dropdown.</summary>
        [UxmlAttribute]
        public bool OpenOnHover { get; set; }

        /// <summary>Gets whether the menu is currently expanded.</summary>
        public bool IsOpen => _menu.style.display.value == DisplayStyle.Flex;

        /// <summary>Creates a dropdown that supports native trigger input and Escape.</summary>
        public ElDropdown()
        {
            AddToClassList("el-dropdown");
            _trigger = new ElButton { text = "Actions", Tone = ElementTone.Primary };
            _trigger.clicked += ToggleMenu;
            _menu = new VisualElement();
            _menu.AddToClassList("el-dropdown__menu");
            _menu.style.display = DisplayStyle.None;
            hierarchy.Add(_trigger);
            hierarchy.Add(_menu);
            RegisterCallback<PointerEnterEvent>(_ =>
            {
                if (OpenOnHover)
                {
                    Open();
                }
            });
            RegisterCallback<PointerLeaveEvent>(_ =>
            {
                if (OpenOnHover)
                {
                    Close();
                }
            });
            RegisterCallback<NavigationCancelEvent>(OnCancel);
            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                if (IsOpen)
                {
                    BindOutsidePointer();
                }
            });
            RegisterCallback<DetachFromPanelEvent>(_ => Close());
        }

        /// <summary>Reveals the available commands.</summary>
        public void Open()
        {
            if (!IsOpen)
            {
                _menu.style.display = DisplayStyle.Flex;
                BindOutsidePointer();
            }
        }

        /// <summary>Closes the command list and detaches the outside pointer listener.</summary>
        public void Close()
        {
            _menu.style.display = DisplayStyle.None;
            _panelRoot?.UnregisterCallback<PointerDownEvent>(OnPanelPointerDown, TrickleDown.TrickleDown);
            _panelRoot = null;
        }

        /// <summary>Closes the list and publishes the selected command.</summary>
        internal void Select(string command)
        {
            Close();
            _trigger.Focus();
            Commanded?.Invoke(command);
        }

        /// <summary>Alternates between the expanded and collapsed menu states.</summary>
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

        /// <summary>Observes pointer input outside the menu while it is visible.</summary>
        private void BindOutsidePointer()
        {
            _panelRoot = panel?.visualTree;
            _panelRoot?.RegisterCallback<PointerDownEvent>(OnPanelPointerDown, TrickleDown.TrickleDown);
        }

        /// <summary>Closes the menu when pointer input occurs outside the dropdown.</summary>
        private void OnPanelPointerDown(PointerDownEvent eventData)
        {
            if (eventData.target is VisualElement target && target != this && !Contains(target))
            {
                Close();
            }
        }

        /// <summary>Returns focus to the trigger after closing the menu with Escape.</summary>
        private void OnCancel(NavigationCancelEvent eventData)
        {
            if (IsOpen)
            {
                Close();
                _trigger.Focus();
                eventData.StopPropagation();
            }
        }
    }

    /// <summary>Groups declarative dropdown actions.</summary>
    [UxmlElement]
    public partial class ElDropdownMenu : VisualElement
    {
        /// <summary>Creates the dropdown action container.</summary>
        public ElDropdownMenu()
        {
            AddToClassList("el-dropdown-menu");
        }
    }

    /// <summary>Represents a native dropdown action with an optional separator.</summary>
    [UxmlElement]
    public partial class ElDropdownItem : ElButton
    {
        /// <summary>Gets or sets the command reported on activation.</summary>
        [UxmlAttribute]
        public string Command { get; set; }

        /// <summary>Gets or sets whether a separator appears before the action.</summary>
        [UxmlAttribute]
        public bool Divided
        {
            get => ClassListContains("el-dropdown-item--divided");
            set => EnableInClassList("el-dropdown-item--divided", value);
        }

        /// <summary>Creates a dropdown action and connects it to the enclosing menu.</summary>
        public ElDropdownItem()
        {
            AddToClassList("el-dropdown-item");
            Appearance = ElementButtonAppearance.Text;
            clicked += () => GetFirstAncestorOfType<ElDropdown>()?.Select(Command ?? text);
        }
    }
}
