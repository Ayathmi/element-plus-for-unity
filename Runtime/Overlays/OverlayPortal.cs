using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Preserves the originating style sheets when an overlay leaves its local hierarchy.</summary>
    internal static class OverlayPortal
    {
        internal static VisualElement ResolveOrigin(VisualElement element)
        {
            for (VisualElement ancestor = element; ancestor != null; ancestor = ancestor.parent)
            {
                if (ancestor is OverlayPortalSurface surface && surface.Origin != null)
                {
                    return ResolveOrigin(surface.Origin);
                }
            }

            return element;
        }

        internal static void CopyStyles(VisualElement origin, VisualElement destination)
        {
            if (origin.parent != null)
            {
                CopyStyles(origin.parent, destination);
            }

            for (int index = 0; index < origin.styleSheets.count; index++)
            {
                StyleSheet sheet = origin.styleSheets[index];
                if (!destination.styleSheets.Contains(sheet))
                {
                    destination.styleSheets.Add(sheet);
                }
            }
        }
    }

    /// <summary>Associates a relocated popup surface with its logical focus owner.</summary>
    internal sealed class OverlayPortalSurface : VisualElement
    {
        internal VisualElement Origin { get; set; }
    }
}
