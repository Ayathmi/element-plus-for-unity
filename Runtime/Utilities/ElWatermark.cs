using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Repeats rotated text or image marks over a regular, interactive content slot.</summary>
    [UxmlElement]
    public partial class ElWatermark : VisualElement
    {
        private readonly VisualElement _content = new();
        private readonly VisualElement _overlay = new();
        private readonly List<VisualElement> _tiles = new();
        private string _text = "Element Plus";
        private Texture2D _image;
        private FontAsset _font;
        private FontStyle _fontStyle;
        private TextAnchor _textAlign = TextAnchor.MiddleCenter;
        private Color _textColor = new(0f, 0f, 0f, 0.15f);
        private float _fontSize = 16f;
        private float _lineGap = 3f;
        private float _tileWidth = 120f;
        private float _tileHeight = 64f;
        private float _gapX = 100f;
        private float _gapY = 100f;
        private float _offsetX = float.NaN;
        private float _offsetY = float.NaN;
        private float _rotation = -22f;
        private float _imageOpacity = 1f;
        private bool _paintBehindContent;

        /// <summary>Gets the regular content displayed with the watermark.</summary>
        public override VisualElement contentContainer => _content;

        /// <summary>Gets or sets the visible text. Newlines create separate text rows.</summary>
        [UxmlAttribute]
        public string Text
        {
            get => _text;
            set => Set(ref _text, value);
        }

        /// <summary>Gets or sets an optional image asset, which takes precedence over text.</summary>
        [UxmlAttribute]
        public Texture2D Image
        {
            get => _image;
            set => Set(ref _image, value);
        }

        /// <summary>Gets or sets the opacity of the image watermark.</summary>
        [UxmlAttribute]
        public float ImageOpacity
        {
            get => _imageOpacity;
            set => Set(ref _imageOpacity, float.IsFinite(value) ? Mathf.Clamp01(value) : 1f);
        }

        /// <summary>Gets or sets a TextCore font asset for text watermarks.</summary>
        [UxmlAttribute]
        public FontAsset Font
        {
            get => _font;
            set => Set(ref _font, value);
        }

        /// <summary>Gets or sets the normal, bold or italic style of text watermarks.</summary>
        [UxmlAttribute]
        public FontStyle FontStyle
        {
            get => _fontStyle;
            set => Set(ref _fontStyle, value);
        }

        /// <summary>Gets or sets the alignment of individual text rows.</summary>
        [UxmlAttribute]
        public TextAnchor TextAlign
        {
            get => _textAlign;
            set => Set(ref _textAlign, value);
        }

        /// <summary>Gets or sets the text color, including alpha.</summary>
        [UxmlAttribute]
        public Color TextColor
        {
            get => _textColor;
            set => Set(ref _textColor, value);
        }

        /// <summary>Gets or sets the text size in panel units.</summary>
        [UxmlAttribute]
        public float FontSize
        {
            get => _fontSize;
            set => Set(ref _fontSize, AtLeast(value, 1f, 16f));
        }

        /// <summary>Gets or sets the vertical spacing between text rows.</summary>
        [UxmlAttribute]
        public float LineGap
        {
            get => _lineGap;
            set => Set(ref _lineGap, AtLeast(value, 0f, 3f));
        }

        /// <summary>Gets or sets the width of one repeated mark.</summary>
        [UxmlAttribute]
        public float TileWidth
        {
            get => _tileWidth;
            set => Set(ref _tileWidth, AtLeast(value, 1f, 120f));
        }

        /// <summary>Gets or sets the height of one repeated mark.</summary>
        [UxmlAttribute]
        public float TileHeight
        {
            get => _tileHeight;
            set => Set(ref _tileHeight, AtLeast(value, 1f, 64f));
        }

        /// <summary>Gets or sets the horizontal spacing between repeated marks.</summary>
        [UxmlAttribute]
        public float GapX
        {
            get => _gapX;
            set => Set(ref _gapX, AtLeast(value, 0f, 100f));
        }

        /// <summary>Gets or sets the vertical spacing between repeated marks.</summary>
        [UxmlAttribute]
        public float GapY
        {
            get => _gapY;
            set => Set(ref _gapY, AtLeast(value, 0f, 100f));
        }

        /// <summary>Gets or sets the horizontal pattern origin. NaN uses half the horizontal gap.</summary>
        [UxmlAttribute]
        public float OffsetX
        {
            get => _offsetX;
            set => Set(ref _offsetX, float.IsFinite(value) ? value : float.NaN);
        }

        /// <summary>Gets or sets the vertical pattern origin. NaN uses half the vertical gap.</summary>
        [UxmlAttribute]
        public float OffsetY
        {
            get => _offsetY;
            set => Set(ref _offsetY, float.IsFinite(value) ? value : float.NaN);
        }

        /// <summary>Gets or sets the rotation of every repeated mark in degrees.</summary>
        [UxmlAttribute]
        public float Rotation
        {
            get => _rotation;
            set => Set(ref _rotation, float.IsFinite(value) ? value % 360f : -22f);
        }

        /// <summary>Gets or sets whether the watermark is painted before the slotted content.</summary>
        [UxmlAttribute]
        public bool PaintBehindContent
        {
            get => _paintBehindContent;
            set
            {
                _paintBehindContent = value;
                if (value)
                {
                    _overlay.PlaceBehind(_content);
                }
                else
                {
                    _overlay.PlaceInFront(_content);
                }
            }
        }

        /// <summary>Creates a content container with a clipped, pointer-transparent watermark surface.</summary>
        public ElWatermark()
        {
            AddToClassList("el-watermark");
            _content.AddToClassList("el-watermark__content");
            _overlay.AddToClassList("el-watermark__overlay");
            _overlay.pickingMode = PickingMode.Ignore;
            hierarchy.Add(_content);
            hierarchy.Add(_overlay);
            RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        }

        /// <summary>Sets text from a sequence of separate lines.</summary>
        public void SetLines(IEnumerable<string> lines)
        {
            ArgumentNullException.ThrowIfNull(lines);
            Text = string.Join("\n", lines);
        }

        private void OnGeometryChanged(GeometryChangedEvent change)
        {
            if (change.newRect.size != change.oldRect.size)
            {
                UpdateGrid();
            }
        }

        private void Set<TValue>(ref TValue field, TValue value)
        {
            if (EqualityComparer<TValue>.Default.Equals(field, value))
            {
                return;
            }

            field = value;
            ClearTiles();
            UpdateGrid();
        }

        private void UpdateGrid()
        {
            Vector2 size = layout.size;
            if (!float.IsFinite(size.x) || !float.IsFinite(size.y) || size.x <= 0f || size.y <= 0f ||
                (_image == null && string.IsNullOrEmpty(_text)))
            {
                ClearTiles();
                return;
            }

            float columnStep = TileWidth + GapX;
            float rowStep = TileHeight + GapY;
            float originX = float.IsNaN(OffsetX) ? GapX / 2 : OffsetX;
            float originY = float.IsNaN(OffsetY) ? GapY / 2 : OffsetY;
            float radians = Rotation * Mathf.Deg2Rad;
            float edgeX = (Mathf.Abs(Mathf.Cos(radians)) * TileWidth + Mathf.Abs(Mathf.Sin(radians)) * TileHeight) / 2;
            float edgeY = (Mathf.Abs(Mathf.Sin(radians)) * TileWidth + Mathf.Abs(Mathf.Cos(radians)) * TileHeight) / 2;
            const int maximumMarksPerAxis = 64;
            columnStep = Mathf.Max(columnStep, (size.x + edgeX * 2) / maximumMarksPerAxis);
            rowStep = Mathf.Max(rowStep, (size.y + edgeY * 2) / maximumMarksPerAxis);
            float centerX = originX % columnStep + TileWidth / 2;
            float centerY = originY % rowStep + TileHeight / 2;
            int firstRow = Mathf.FloorToInt((-edgeY - centerY) / rowStep);
            int lastRow = Mathf.CeilToInt((size.y + edgeY - centerY) / rowStep);
            string[] lines = _image != null ? Array.Empty<string>() : _text.Split('\n');
            int used = 0;
            for (int row = firstRow; row <= lastRow; row++)
            {
                float offset = (row & 1) == 0 ? centerX : centerX + columnStep / 2;
                int firstColumn = Mathf.CeilToInt((-edgeX - offset) / columnStep);
                int lastColumn = Mathf.FloorToInt((size.x + edgeX - offset) / columnStep);
                for (int column = firstColumn; column <= lastColumn; column++)
                {
                    if (used == _tiles.Count)
                    {
                        _tiles.Add(CreateTile(lines));
                        _overlay.Add(_tiles[used]);
                    }

                    VisualElement tile = _tiles[used++];
                    tile.style.left = offset + column * columnStep - TileWidth / 2;
                    tile.style.top = centerY + row * rowStep - TileHeight / 2;
                }
            }

            for (int index = _tiles.Count - 1; index >= used; index--)
            {
                _tiles[index].RemoveFromHierarchy();
                _tiles.RemoveAt(index);
            }
        }

        private VisualElement CreateTile(string[] lines)
        {
            var tile = new VisualElement { pickingMode = PickingMode.Ignore };
            tile.AddToClassList("el-watermark__tile");
            tile.style.width = TileWidth;
            tile.style.height = TileHeight;
            tile.style.rotate = new Rotate(new Angle(Rotation));
            if (_image != null)
            {
                var image = new Image { image = _image, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
                image.AddToClassList("el-watermark__image");
                image.style.opacity = ImageOpacity;
                tile.Add(image);
                return tile;
            }

            for (int index = 0; index < lines.Length; index++)
            {
                var line = new Label(lines[index]) { pickingMode = PickingMode.Ignore };
                line.AddToClassList("el-watermark__line");
                line.style.color = TextColor;
                line.style.fontSize = FontSize;
                line.style.unityFontStyleAndWeight = FontStyle;
                line.style.unityTextAlign = TextAlign;
                line.style.marginBottom = index + 1 == lines.Length ? 0f : LineGap;
                if (Font != null)
                {
                    line.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromSDFFont(Font));
                }

                tile.Add(line);
            }

            return tile;
        }

        private void ClearTiles()
        {
            _overlay.Clear();
            _tiles.Clear();
        }

        private static float AtLeast(float value, float minimum, float fallback)
        {
            return float.IsFinite(value) ? Mathf.Max(value, minimum) : fallback;
        }
    }
}
