using System;
using System.Globalization;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Applies a local culture, density, and disabled state to contained controls.</summary>
    [UxmlElement]
    public partial class ElConfigProvider : VisualElement
    {
        /// <summary>Raised when a configuration property is updated.</summary>
        public event Action ConfigurationChanged;

        private CultureInfo _culture;

        /// <summary>Gets the closest configured culture.</summary>
        public CultureInfo Culture => _culture ?? GetCulture(parent);

        /// <summary>Gets or sets a local locale name such as en-US or zh-CN.</summary>
        [UxmlAttribute]
        public string CultureName
        {
            get => _culture?.Name;
            set
            {
                _culture = string.IsNullOrWhiteSpace(value) ? null : CultureInfo.GetCultureInfo(value);
                RefreshCulture();
                ConfigurationChanged?.Invoke();
            }
        }

        /// <summary>Gets or sets whether descendant input controls use compact styling.</summary>
        [UxmlAttribute]
        public bool Compact
        {
            get => ClassListContains("el-config--compact");
            set
            {
                EnableInClassList("el-config--compact", value);
                ConfigurationChanged?.Invoke();
            }
        }

        /// <summary>Gets or sets whether to disable interaction within this local scope.</summary>
        [UxmlAttribute]
        public bool Disabled
        {
            get => !enabledSelf;
            set
            {
                SetEnabled(!value);
                ConfigurationChanged?.Invoke();
            }
        }

        /// <summary>Creates a scope inheriting the current locale by default.</summary>
        public ElConfigProvider()
        {
            AddToClassList("el-config");
            RegisterCallback<AttachToPanelEvent>(_ => RefreshCulture());
        }

        /// <summary>Finds the effective locale for a visual element.</summary>
        public static CultureInfo GetCulture(VisualElement element)
        {
            if (element is ElConfigProvider scope && scope._culture != null)
            {
                return scope._culture;
            }

            return element?.GetFirstAncestorOfType<ElConfigProvider>()?.Culture ?? CultureInfo.CurrentCulture;
        }

        /// <summary>Refreshes the built-in elements that display localized numbers and durations.</summary>
        private void RefreshCulture()
        {
            this.Query<ElStatistic>().ForEach(statistic => statistic.RefreshValue());
            this.Query<ElCountdown>().ForEach(countdown => countdown.UpdateText());
        }
    }
}
