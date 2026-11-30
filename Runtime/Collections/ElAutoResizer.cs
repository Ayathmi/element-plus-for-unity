using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Reports the available content size when its UI Toolkit layout changes.</summary>
    [UxmlElement]
    public partial class ElAutoResizer : VisualElement
    {
        /// <summary>Reports a change to the finite content dimensions.</summary>
        public event Action<Vector2> SizeChanged;

        /// <summary>Gets the last measured size in panel pixels.</summary>
        public Vector2 ContentSize { get; private set; }

        /// <summary>Creates a flexible measurement wrapper for table and list viewports.</summary>
        public ElAutoResizer()
        {
            AddToClassList("el-auto-resizer");
            RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        }

        private void OnGeometryChanged(GeometryChangedEvent change)
        {
            var size = contentRect.size;
            if (float.IsFinite(size.x) && float.IsFinite(size.y) && size != ContentSize)
            {
                ContentSize = size;
                SizeChanged?.Invoke(size);
            }
        }
    }
}
