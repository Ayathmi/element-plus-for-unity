using System;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Applies popover behavior to an existing document element for a caller-owned lifetime.</summary>
    public sealed class ElPopoverDirective : IDisposable
    {
        private readonly VisualElement _anchor;
        private bool _disposed;

        /// <summary>Gets the attached popover so the owner may configure its appearance or visibility.</summary>
        public ElPopover Popover { get; }

        /// <summary>Connects this popover to the supplied element's pointer and focus input.</summary>
        public ElPopoverDirective(VisualElement anchor, ElPopover popover)
        {
            _anchor = anchor ?? throw new ArgumentNullException(nameof(anchor));
            Popover = popover ?? throw new ArgumentNullException(nameof(popover));
            Popover.Anchor = _anchor;
            _anchor.RegisterCallback<DetachFromPanelEvent>(OnDetached);
        }

        /// <summary>Removes the surface and unregisters the attachment from its anchor.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _anchor.UnregisterCallback<DetachFromPanelEvent>(OnDetached);
            if (Popover.Anchor == _anchor)
            {
                Popover.Anchor = null;
            }
        }

        private void OnDetached(DetachFromPanelEvent change) => Dispose();
    }
}
