using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Collects named fields and validates them before submission.</summary>
    [UxmlElement]
    public partial class ElForm : VisualElement
    {
        /// <summary>Raised when the form passes field validation.</summary>
        public event Action<IReadOnlyDictionary<string, object>> Submitted;

        /// <summary>Creates a form containing nested form items.</summary>
        public ElForm()
        {
            AddToClassList("el-form");
        }

        /// <summary>Returns a snapshot of the named field values.</summary>
        public IReadOnlyDictionary<string, object> ReadValues()
        {
            return GetItems().Where(item => !string.IsNullOrWhiteSpace(item.FieldName))
                .ToDictionary(item => item.FieldName, item => item.ReadValue(), StringComparer.Ordinal);
        }

        /// <summary>Runs validation for each owned item and returns whether all items passed.</summary>
        public bool Validate()
        {
            bool valid = true;

            foreach (ElFormItem formItem in GetItems())
            {
                valid &= formItem.Validate();
            }

            return valid;
        }

        /// <summary>Validates the form and dispatches its named values when valid.</summary>
        public bool Submit()
        {
            if (!Validate())
            {
                return false;
            }

            Submitted?.Invoke(ReadValues());
            return true;
        }

        /// <summary>Clears any error messages on this form's own fields.</summary>
        public void ClearValidation()
        {
            foreach (ElFormItem formItem in GetItems())
            {
                formItem.ClearValidation();
            }
        }

        /// <summary>Enumerates the form items that belong to this form.</summary>
        private IEnumerable<ElFormItem> GetItems()
        {
            return this.Query<ElFormItem>().ToList().Where(item => item.GetFirstAncestorOfType<ElForm>() == this);
        }
    }

    /// <summary>Associates a field with a caption, a value reader, and validation feedback.</summary>
    [UxmlElement]
    public partial class ElFormItem : VisualElement
    {
        private readonly Label _caption;
        private readonly VisualElement _editor;
        private readonly Label _error;

        /// <inheritdoc />
        public override VisualElement contentContainer => _editor;

        /// <summary>Gets or sets the key identifying the value in the form.</summary>
        [UxmlAttribute]
        public string FieldName { get; set; }

        /// <summary>Gets or sets the caption above the editing control.</summary>
        [UxmlAttribute]
        public string Caption
        {
            get => _caption.text;
            set => _caption.text = value;
        }

        /// <summary>Gets or sets whether this field must contain a value.</summary>
        [UxmlAttribute]
        public bool Required
        {
            get => ClassListContains("el-form-item--required");
            set => EnableInClassList("el-form-item--required", value);
        }

        /// <summary>Gets or sets the localized error for a missing required field.</summary>
        [UxmlAttribute]
        public string RequiredMessage { get; set; } = "This field is required.";

        /// <summary>Gets the message produced by the last validation.</summary>
        public string Error => _error.text;

        /// <summary>Gets or sets a custom reader for content with multiple or unusual controls.</summary>
        public Func<VisualElement, object> ValueReader { get; set; }

        /// <summary>Gets or sets a synchronous validator that returns an error message on failure.</summary>
        public Func<object, string> Validator { get; set; }

        /// <summary>Creates the caption, the field container, and the validation label.</summary>
        public ElFormItem()
        {
            AddToClassList("el-form-item");
            _caption = new Label();
            _caption.AddToClassList("el-form-item__caption");
            _editor = new VisualElement();
            _editor.AddToClassList("el-form-item__editor");
            _error = new Label();
            _error.AddToClassList("el-form-item__error");
            hierarchy.Add(_caption);
            hierarchy.Add(_editor);
            hierarchy.Add(_error);
            ClearValidation();
        }

        /// <summary>Reads the custom value or the first supported descendant field.</summary>
        public object ReadValue()
        {
            if (ValueReader != null)
            {
                return ValueReader(_editor);
            }

            FindValue(_editor, out object value);
            return value;
        }

        /// <summary>Validates the current field and updates its visible error.</summary>
        public bool Validate()
        {
            object value = ReadValue();
            string error = Required && IsEmpty(value) ? RequiredMessage : Validator?.Invoke(value);
            ShowError(error);
            return string.IsNullOrEmpty(error);
        }

        /// <summary>Clears the current validation error.</summary>
        public void ClearValidation()
        {
            ShowError(null);
        }

        /// <summary>Updates the error label and the field's validation styling.</summary>
        private void ShowError(string error)
        {
            bool invalid = !string.IsNullOrEmpty(error);
            _error.text = error ?? string.Empty;
            _error.style.display = invalid ? DisplayStyle.Flex : DisplayStyle.None;
            EnableInClassList("el-form-item--invalid", invalid);
        }

        /// <summary>Finds the first supported control without descending into nested form items.</summary>
        private static bool FindValue(VisualElement root, out object value)
        {
            foreach (VisualElement child in root.Children())
            {
                switch (child)
                {
                    case ElForm:
                    case ElFormItem:
                        continue;
                    case ElCheckboxGroup checkboxGroup:
                        value = checkboxGroup.Selection;
                        return true;
                    case ElRadioGroup radioGroup:
                        value = radioGroup.SelectedValue;
                        return true;
                    case ElInputTag tags:
                        value = tags.Tags;
                        return true;
                    case INotifyValueChanged<string> text:
                        value = text.value;
                        return true;
                    case INotifyValueChanged<double> real:
                        value = real.value;
                        return true;
                    case INotifyValueChanged<float> single:
                        value = single.value;
                        return true;
                    case INotifyValueChanged<int> integer:
                        value = integer.value;
                        return true;
                    case INotifyValueChanged<bool> flag:
                        value = flag.value;
                        return true;
                }

                if (FindValue(child, out value))
                {
                    return true;
                }
            }

            value = null;
            return false;
        }

        /// <summary>Identifies empty text, absent values, unchecked flags, and empty groups.</summary>
        private static bool IsEmpty(object value)
        {
            return value == null
                || (value is string text && string.IsNullOrWhiteSpace(text))
                || value is false
                || (value is IReadOnlyCollection<string> selection && selection.Count == 0);
        }
    }
}
