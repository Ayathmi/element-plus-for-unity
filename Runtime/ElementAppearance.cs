using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Specifies the semantic color of an Element Plus control.</summary>
    public enum ElementTone
    {
        Default,
        Primary,
        Success,
        Info,
        Warning,
        Danger
    }

    /// <summary>Specifies a standard size of an Element Plus control.</summary>
    public enum ElementSize
    {
        Default,
        Small,
        Large
    }

    /// <summary>Applies the USS modifiers associated with shared appearance options.</summary>
    internal static class ElementAppearance
    {
        /// <summary>Replaces the previous USS modifier with the new modifier.</summary>
        internal static void SetModifier<TOption>(
            VisualElement element,
            string prefix,
            ref TOption current,
            TOption value)
            where TOption : struct, System.Enum
        {
            element.RemoveFromClassList(prefix + current.ToString().ToLowerInvariant());
            current = value;
            element.AddToClassList(prefix + current.ToString().ToLowerInvariant());
        }
    }
}
