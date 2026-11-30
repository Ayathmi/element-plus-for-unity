using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Describes a request to dismiss an interactive overlay.</summary>
    public enum ElDismissReason
    {
        Programmatic,
        CloseButton,
        Backdrop,
        Keyboard,
        Confirm,
        Cancel
    }

    /// <summary>Displays a dialog with body and footer slots, modal dismissal and focus restoration.</summary>
    [UxmlElement]
    public partial class ElDialog : ElOverlay
    {
        private readonly VisualElement _frame = new VisualElement();
        private readonly VisualElement _header = new VisualElement();
        private readonly VisualElement _body = new VisualElement();
        private readonly VisualElement _footer = new VisualElement();
        private readonly Label _title = new Label();
        private readonly ElButton _close = new ElButton();
        private VisualElement _focusRoot;
        private VisualElement _previousFocus;
        private VisualElement _origin;
        private bool _open;
        private bool _portal;

        /// <summary>Raised after the dialog becomes visible.</summary>
        public event Action Opened;

        /// <summary>Raised after the dialog closes.</summary>
        public event Action<ElDismissReason> Closed;

        /// <summary>Gets the dialog body used for UXML children.</summary>
        public override VisualElement contentContainer => _body;

        /// <summary>Gets the footer slot for footer actions.</summary>
        public VisualElement Footer => _footer;

        /// <summary>Gets or sets a function that can veto a close request.</summary>
        public Func<ElDismissReason, bool> BeforeClose { get; set; }

        /// <summary>Gets or sets the dialog title.</summary>
        [UxmlAttribute]
        public string Title
        {
            get => _title.text;
            set => _title.text = value;
        }

        /// <summary>Gets or sets the visibility of an inline dialog.</summary>
        [UxmlAttribute]
        public bool Open
        {
            get => _open;
            set => SetOpen(value, ElDismissReason.Programmatic);
        }

        /// <summary>Gets or sets whether a close action is present in the header.</summary>
        [UxmlAttribute]
        public bool ShowClose
        {
            get => _close.style.display != DisplayStyle.None;
            set => _close.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Gets or sets whether clicking the mask requests dismissal.</summary>
        [UxmlAttribute]
        public bool CloseOnClickModal { get; set; } = true;

        /// <summary>Gets or sets whether Escape and navigation cancel request dismissal.</summary>
        [UxmlAttribute]
        public bool CloseOnPressEscape { get; set; } = true;

        /// <summary>Gets or sets whether the topmost modal dialog keeps focus inside its frame.</summary>
        [UxmlAttribute]
        public bool TrapFocus { get; set; } = true;

        /// <summary>Gets or sets whether the frame is vertically centered.</summary>
        [UxmlAttribute]
        public bool AlignCenter
        {
            get => ClassListContains("el-dialog--centered");
            set => EnableInClassList("el-dialog--centered", value);
        }

        /// <summary>Gets or sets the width in panel units, or zero to use the style sheet.</summary>
        [UxmlAttribute]
        public float Width
        {
            get => _frame.style.width.value.value;
            set => _frame.style.width = value > 0 ? new StyleLength(value) : new StyleLength(StyleKeyword.Null);
        }

        /// <summary>Gets the frame used by specialized modal surfaces.</summary>
        protected VisualElement Frame => _frame;

        /// <summary>Creates a closed modal dialog.</summary>
        public ElDialog()
        {
            AddToClassList("el-dialog");
            _frame.AddToClassList("el-dialog__frame");
            _header.AddToClassList("el-dialog__header");
            _title.AddToClassList("el-dialog__title");
            _body.AddToClassList("el-dialog__body");
            _footer.AddToClassList("el-dialog__footer");
            _close.AddToClassList("el-dialog__close");
            _frame.focusable = true;
            _frame.tabIndex = -1;
            _close.text = "×";
            _close.tooltip = "Close";
            _close.Appearance = ElementButtonAppearance.Text;
            _close.clicked += () => RequestClose(ElDismissReason.CloseButton);
            _header.Add(_title);
            _header.Add(_close);
            _frame.Add(_header);
            _frame.Add(_body);
            _frame.Add(_footer);
            hierarchy.Add(_frame);
            style.display = DisplayStyle.None;

            BackdropClicked += OnBackdrop;
            RegisterCallback<AttachToPanelEvent>(OnAttached);
            RegisterCallback<DetachFromPanelEvent>(OnDetached);
            RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            RegisterCallback<NavigationCancelEvent>(OnCancel, TrickleDown.TrickleDown);
        }

        /// <summary>Opens this dialog above an attached origin and restores focus when it closes.</summary>
        public bool Show(VisualElement origin)
        {
            var root = origin?.panel?.visualTree;
            if (root == null)
            {
                return false;
            }

            if (parent != root)
            {
                OverlayPortal.CopyStyles(origin, this);
                _portal = true;
                root.Add(this);
            }

            if (_origin != origin)
            {
                UnregisterOrigin();
                _origin = origin;
                _origin.RegisterCallback<DetachFromPanelEvent>(OnOriginDetached);
            }

            SetOpen(true, ElDismissReason.Programmatic);
            return true;
        }

        /// <summary>Closes the dialog if its close callback accepts the reason.</summary>
        public bool RequestClose(ElDismissReason reason = ElDismissReason.Programmatic)
        {
            if (!_open || BeforeClose?.Invoke(reason) == false)
            {
                return false;
            }

            SetOpen(false, reason);
            return true;
        }

        /// <summary>Gets the element that receives focus when the dialog opens.</summary>
        protected virtual VisualElement InitialFocus() => ShowClose ? _close : _frame;

        private void SetOpen(bool value, ElDismissReason reason)
        {
            if (_open == value)
            {
                return;
            }

            _open = value;
            style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
            if (value)
            {
                StartFocus();
                Opened?.Invoke();
                return;
            }

            StopFocus(restore: true);
            UnregisterOrigin();
            if (_portal)
            {
                _portal = false;
                RemoveFromHierarchy();
            }

            Closed?.Invoke(reason);
        }

        private void OnBackdrop()
        {
            if (CloseOnClickModal)
            {
                RequestClose(ElDismissReason.Backdrop);
            }
        }

        private void OnKeyDown(KeyDownEvent change)
        {
            if (change.keyCode == KeyCode.Escape && CloseOnPressEscape && IsTopDialog())
            {
                RequestClose(ElDismissReason.Keyboard);
                change.StopImmediatePropagation();
            }
        }

        private void OnCancel(NavigationCancelEvent change)
        {
            if (CloseOnPressEscape && IsTopDialog())
            {
                RequestClose(ElDismissReason.Keyboard);
                change.StopImmediatePropagation();
            }
        }

        private void OnAttached(AttachToPanelEvent change)
        {
            if (_open)
            {
                StartFocus();
            }
        }

        private void OnDetached(DetachFromPanelEvent change)
        {
            StopFocus(restore: false);
            UnregisterOrigin();
            if (_open)
            {
                _open = false;
                _portal = false;
                style.display = DisplayStyle.None;
                Closed?.Invoke(ElDismissReason.Programmatic);
            }
        }

        private void OnOriginDetached(DetachFromPanelEvent change) => SetOpen(false, ElDismissReason.Programmatic);

        private void UnregisterOrigin()
        {
            _origin?.UnregisterCallback<DetachFromPanelEvent>(OnOriginDetached);
            _origin = null;
        }

        private void StartFocus()
        {
            if (_focusRoot != null || panel == null)
            {
                return;
            }

            _focusRoot = panel.visualTree;
            _previousFocus = focusController?.focusedElement as VisualElement;
            _focusRoot.RegisterCallback<FocusInEvent>(KeepFocus, TrickleDown.TrickleDown);
            schedule.Execute(() =>
            {
                if (_open && IsTopDialog())
                {
                    InitialFocus().Focus();
                }
            });
        }

        private void StopFocus(bool restore)
        {
            _focusRoot?.UnregisterCallback<FocusInEvent>(KeepFocus, TrickleDown.TrickleDown);
            _focusRoot = null;
            VisualElement previous = _previousFocus;
            _previousFocus = null;
            if (restore && previous?.panel != null)
            {
                previous.Focus();
            }
        }

        private void KeepFocus(FocusInEvent change)
        {
            if (TrapFocus && !Penetrable && change.target is VisualElement next &&
                !Contains(OverlayPortal.ResolveOrigin(next)) && IsTopDialog())
            {
                change.StopImmediatePropagation();
                schedule.Execute(() =>
                {
                    if (_open && IsTopDialog())
                    {
                        InitialFocus().Focus();
                    }
                });
            }
        }

        private bool IsTopDialog()
        {
            ElDialog top = _focusRoot?.Query<ElDialog>().Where(dialog => dialog.Open).Last();
            return top == this;
        }
    }
}
