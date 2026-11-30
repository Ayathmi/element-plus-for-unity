using System;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Asks for confirmation next to the action that initiated it.</summary>
    [UxmlElement]
    public partial class ElPopconfirm : ElPopover
    {
        private readonly ElButton _confirm = new ElButton();
        private readonly ElButton _cancel = new ElButton();

        /// <summary>Raised when the operation is confirmed.</summary>
        public event Action Confirmed;

        /// <summary>Raised when the cancel button is chosen.</summary>
        public event Action Canceled;

        /// <summary>Gets or sets the confirm button label.</summary>
        [UxmlAttribute]
        public string ConfirmText
        {
            get => _confirm.text;
            set => _confirm.text = value;
        }

        /// <summary>Gets or sets the cancel button label.</summary>
        [UxmlAttribute]
        public string CancelText
        {
            get => _cancel.text;
            set => _cancel.text = value;
        }

        /// <summary>Gets or sets whether to omit the cancel button.</summary>
        [UxmlAttribute]
        public bool HideCancel
        {
            get => _cancel.style.display == DisplayStyle.None;
            set => _cancel.style.display = value ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>Creates a compact confirm or cancel action.</summary>
        public ElPopconfirm()
        {
            AddToClassList("el-popconfirm");
            var actions = new VisualElement();
            actions.AddToClassList("el-popconfirm__actions");
            _confirm.Tone = ElementTone.Primary;
            _confirm.Size = ElementSize.Small;
            _cancel.Size = ElementSize.Small;
            ConfirmText = "Confirm";
            CancelText = "Cancel";
            actions.Add(_cancel);
            actions.Add(_confirm);
            Surface.Add(actions);
            _confirm.clicked += Confirm;
            _cancel.clicked += Cancel;
            Opened += () => _confirm.Focus();
        }

        private void Confirm()
        {
            Hide(restoreFocus: true);
            Confirmed?.Invoke();
        }

        private void Cancel()
        {
            Hide(restoreFocus: true);
            Canceled?.Invoke();
        }
    }
}
