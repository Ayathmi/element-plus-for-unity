using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI.Samples
{
    /// <summary>Shows the change in state after activating the sample button or tag.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class ComponentGallery : MonoBehaviour
    {
        private ElButton _primaryButton;
        private ElTag _closableTag;
        private ElText _status;

        /// <summary>Subscribes to the interactive controls in the gallery document.</summary>
        private void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            _primaryButton = root?.Q<ElButton>("primary-button");
            _closableTag = root?.Q<ElTag>("closable-tag");
            _status = root?.Q<ElText>("status");

            if (_primaryButton == null || _closableTag == null || _status == null)
            {
                Debug.LogError("Assign ComponentGallery.uxml to the gallery UIDocument.", this);
                return;
            }

            _primaryButton.clicked += ActivatePrimary;
            _closableTag.CloseRequested += CloseTag;
        }

        /// <summary>Removes the sample subscriptions when the document is disabled.</summary>
        private void OnDisable()
        {
            if (_primaryButton != null)
            {
                _primaryButton.clicked -= ActivatePrimary;
            }

            if (_closableTag != null)
            {
                _closableTag.CloseRequested -= CloseTag;
            }
        }

        /// <summary>Restores the removable tag and updates the gallery status.</summary>
        private void ActivatePrimary()
        {
            _closableTag.style.display = DisplayStyle.Flex;
            _status.text = "Primary activated.";
        }

        /// <summary>Hides the tag and updates the gallery status.</summary>
        private void CloseTag(ElTag tag)
        {
            tag.style.display = DisplayStyle.None;
            _status.text = "Tag closed. Activate Primary to restore it.";
        }
    }
}
