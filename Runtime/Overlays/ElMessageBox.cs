using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Specifies the required decision in a message box.</summary>
    public enum ElMessageBoxMode
    {
        Alert,
        Confirm,
        Prompt
    }

    /// <summary>Records how the message box ended and the current prompt value.</summary>
    public readonly struct ElMessageBoxResult
    {
        /// <summary>Gets the action that ended the message box.</summary>
        public ElDismissReason Reason { get; }

        /// <summary>Gets the text supplied in prompt mode.</summary>
        public string Value { get; }

        public ElMessageBoxResult(ElDismissReason reason, string value)
        {
            Reason = reason;
            Value = value;
        }
    }

    /// <summary>Provides alert, confirmation and validated prompt dialogs.</summary>
    [UxmlElement]
    public partial class ElMessageBox : ElDialog
    {
        private readonly Label _message = new Label();
        private readonly TextField _input = new TextField();
        private readonly Label _error = new Label();
        private readonly ElButton _cancel = new ElButton();
        private readonly ElButton _confirm = new ElButton();
        private ElMessageBoxMode _mode;
        private TaskCompletionSource<ElMessageBoxResult> _response;

        /// <summary>Gets or sets the native controls used for decision and input.</summary>
        [UxmlAttribute]
        public ElMessageBoxMode Mode
        {
            get => _mode;
            set
            {
                _mode = value;
                _cancel.style.display = value == ElMessageBoxMode.Alert ? DisplayStyle.None : DisplayStyle.Flex;
                _input.style.display = value == ElMessageBoxMode.Prompt ? DisplayStyle.Flex : DisplayStyle.None;
                ShowError(null);
            }
        }

        /// <summary>Gets or sets the message shown above the actions.</summary>
        [UxmlAttribute]
        public string Message
        {
            get => _message.text;
            set => _message.text = value;
        }

        /// <summary>Gets or sets the current prompt value.</summary>
        [UxmlAttribute]
        public string InputValue
        {
            get => _input.value;
            set => _input.value = value;
        }

        /// <summary>Gets or sets the prompt field caption.</summary>
        [UxmlAttribute]
        public string InputLabel
        {
            get => _input.label;
            set => _input.label = value;
        }

        /// <summary>Gets or sets the confirm label.</summary>
        [UxmlAttribute]
        public string ConfirmText
        {
            get => _confirm.text;
            set => _confirm.text = value;
        }

        /// <summary>Gets or sets the cancel label.</summary>
        [UxmlAttribute]
        public string CancelText
        {
            get => _cancel.text;
            set => _cancel.text = value;
        }

        /// <summary>Gets or sets a prompt validator returning the error text, or an empty string on success.</summary>
        public Func<string, string> ValidateInput { get; set; }

        /// <summary>Creates a confirmation dialog with distinct confirm, cancel and close decisions.</summary>
        public ElMessageBox()
        {
            AddToClassList("el-message-box");
            _message.AddToClassList("el-message-box__message");
            _error.AddToClassList("el-message-box__error");
            _confirm.Tone = ElementTone.Primary;
            AlignCenter = true;
            ConfirmText = "Confirm";
            CancelText = "Cancel";
            contentContainer.Add(_message);
            contentContainer.Add(_input);
            contentContainer.Add(_error);
            Footer.Add(_cancel);
            Footer.Add(_confirm);
            Mode = ElMessageBoxMode.Confirm;
            _confirm.clicked += Confirm;
            _cancel.clicked += () => RequestClose(ElDismissReason.Cancel);
            _input.RegisterCallback<KeyDownEvent>(OnPromptKey);
            Closed += OnClosed;
        }

        /// <summary>Shows the message box and completes when the user makes or dismisses the decision.</summary>
        public Task<ElMessageBoxResult> ShowAsync(VisualElement origin)
        {
            if (_response != null)
            {
                return _response.Task;
            }

            var response = new TaskCompletionSource<ElMessageBoxResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            _response = response;
            ShowError(null);
            if (!Show(origin))
            {
                _response = null;
                response.SetException(new InvalidOperationException("A message box requires an attached panel."));
            }

            return response.Task;
        }

        protected override VisualElement InitialFocus() => _mode == ElMessageBoxMode.Prompt ? (VisualElement)_input : _confirm;

        private void ShowError(string error)
        {
            _error.text = error;
            _error.style.display = string.IsNullOrEmpty(error) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private void Confirm()
        {
            string error = _mode == ElMessageBoxMode.Prompt ? ValidateInput?.Invoke(InputValue) : null;
            ShowError(error);
            if (!string.IsNullOrEmpty(error))
            {
                _input.Focus();
                return;
            }

            RequestClose(ElDismissReason.Confirm);
        }

        private void OnPromptKey(KeyDownEvent change)
        {
            if (change.keyCode == KeyCode.Return || change.keyCode == KeyCode.KeypadEnter)
            {
                Confirm();
                change.StopImmediatePropagation();
            }
        }

        private void OnClosed(ElDismissReason reason)
        {
            TaskCompletionSource<ElMessageBoxResult> response = _response;
            _response = null;
            response?.TrySetResult(new ElMessageBoxResult(reason, _mode == ElMessageBoxMode.Prompt ? InputValue : null));
        }
    }
}
