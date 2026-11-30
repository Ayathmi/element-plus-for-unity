using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Arranges action buttons in a joined horizontal group.</summary>
    [UxmlElement]
    public partial class ElButtonGroup : VisualElement
    {
        /// <summary>Creates an adjacent button group.</summary>
        public ElButtonGroup()
        {
            AddToClassList("el-button-group");
        }
    }

    /// <summary>Activates a hyperlink with native pointer and keyboard input.</summary>
    [UxmlElement]
    public partial class ElLink : ElButton
    {
        /// <summary>Gets or sets the absolute HTTP or HTTPS address opened when activated.</summary>
        [UxmlAttribute]
        public string Href { get; set; }

        /// <summary>Gets or sets whether to underline the link.</summary>
        [UxmlAttribute]
        public bool Underline
        {
            get => ClassListContains("el-link--underline");
            set => EnableInClassList("el-link--underline", value);
        }

        /// <summary>Creates a primary link that can optionally open a web address.</summary>
        public ElLink()
        {
            AddToClassList("el-link");
            Appearance = ElementButtonAppearance.Link;
            Tone = ElementTone.Primary;
            clicked += OpenLink;
        }

        /// <summary>Opens a supported URI through the platform browser.</summary>
        private void OpenLink()
        {
            if (Uri.TryCreate(Href, UriKind.Absolute, out Uri target)
                && (target.Scheme == Uri.UriSchemeHttp || target.Scheme == Uri.UriSchemeHttps))
            {
                Application.OpenURL(target.AbsoluteUri);
            }
        }
    }

    /// <summary>Displays a graphic or a font glyph as an icon.</summary>
    [UxmlElement]
    public partial class ElIcon : Label
    {
        private Texture2D _image;
        private float _rotation;

        /// <summary>Gets or sets the texture rendered inside the icon.</summary>
        [UxmlAttribute]
        public Texture2D Image
        {
            get => _image;
            set
            {
                _image = value;
                style.backgroundImage = new StyleBackground(_image);
            }
        }

        /// <summary>Gets or sets the clockwise icon rotation in degrees.</summary>
        [UxmlAttribute]
        public float Rotation
        {
            get => _rotation;
            set
            {
                _rotation = value;
                style.rotate = new Rotate(new Angle(value));
            }
        }

        /// <summary>Creates a decorative icon.</summary>
        public ElIcon()
        {
            AddToClassList("el-icon");
            pickingMode = PickingMode.Ignore;
        }
    }

    /// <summary>Represents a selectable filter tag with a bindable checked value.</summary>
    [UxmlElement]
    public partial class ElCheckTag : Toggle
    {
        private ElementTone _tone;

        /// <summary>Gets or sets the semantic color of the checked tag.</summary>
        [UxmlAttribute]
        public ElementTone Tone
        {
            get => _tone;
            set => ElementAppearance.SetModifier(this, "el-tone--", ref _tone, value);
        }

        /// <summary>Gets or sets whether the tag is disabled.</summary>
        [UxmlAttribute]
        public bool Disabled
        {
            get => !enabledSelf;
            set => SetEnabled(!value);
        }

        /// <summary>Creates a primary-tone check tag using native toggle input.</summary>
        public ElCheckTag()
        {
            AddToClassList("el-check-tag");
            Tone = ElementTone.Primary;
        }
    }
}
