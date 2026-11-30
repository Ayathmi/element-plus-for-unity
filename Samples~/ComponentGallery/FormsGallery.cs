using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI.Samples
{
    /// <summary>Wires the sample form's submission action and feedback.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class FormsGallery : MonoBehaviour
    {
        private ElForm _form;
        private ElButton _submit;
        private ElText _status;

        /// <summary>Connects the sample document to the runtime form.</summary>
        private void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            _form = root?.Q<ElForm>("form");
            _submit = root?.Q<ElButton>("submit-form");
            _status = root?.Q<ElText>("form-status");

            if (_form == null || _submit == null || _status == null)
            {
                Debug.LogError("Assign FormsGallery.uxml to the gallery UIDocument.", this);
                return;
            }

            _submit.clicked += SubmitForm;
        }

        /// <summary>Removes the callback when the example document is disabled.</summary>
        private void OnDisable()
        {
            if (_submit != null)
            {
                _submit.clicked -= SubmitForm;
            }
        }

        /// <summary>Submits the form and reports the result.</summary>
        private void SubmitForm()
        {
            bool valid = _form.Submit();
            _status.Tone = valid ? ElementTone.Success : ElementTone.Danger;
            _status.text = valid ? "Form submitted." : "Complete the required fields.";
        }
    }
}
