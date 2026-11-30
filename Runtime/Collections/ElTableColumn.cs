using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine.UIElements;

namespace ElementPlus.UI
{
    /// <summary>Defines a table's data accessor, cell presentation, dimensions, and sort behavior.</summary>
    [UxmlElement]
    public partial class ElTableColumn : VisualElement
    {
        private readonly Dictionary<Type, PropertyInfo> _properties = new();
        private string _field;

        /// <summary>Gets or sets the case-sensitive property or dictionary key.</summary>
        [UxmlAttribute]
        public string Field
        {
            get => _field;
            set
            {
                _field = value;
                _properties.Clear();
            }
        }

        /// <summary>Gets or sets the visible header text.</summary>
        [UxmlAttribute]
        public string Title { get; set; }

        /// <summary>Gets or sets the initial width in panel pixels.</summary>
        [UxmlAttribute]
        public float ColumnWidth { get; set; } = 144;

        /// <summary>Gets or sets the lower bound when resizing this column.</summary>
        [UxmlAttribute]
        public float MinimumWidth { get; set; } = 40;

        /// <summary>Gets or sets whether the header can sort by this column.</summary>
        [UxmlAttribute]
        public bool Sortable { get; set; }

        /// <summary>Gets or sets whether the user can resize the column.</summary>
        [UxmlAttribute]
        public bool Resizable { get; set; } = true;

        /// <summary>Gets or sets whether the column consumes remaining table width.</summary>
        [UxmlAttribute]
        public bool Stretch { get; set; }

        /// <summary>Gets or sets a typed lookup in place of the field name.</summary>
        public Func<object, object> ReadValue { get; set; }

        /// <summary>Gets or sets a reusable cell factory.</summary>
        public Func<VisualElement> MakeCell { get; set; }

        /// <summary>Gets or sets a binder taking the cell, source record, and resolved value.</summary>
        public Action<VisualElement, object, object> BindCell { get; set; }

        /// <summary>Gets or sets a callback that detaches state from recycled cells.</summary>
        public Action<VisualElement, object> UnbindCell { get; set; }

        /// <summary>Gets or sets comparison for resolved values.</summary>
        public Comparison<object> CompareValues { get; set; }

        internal string Key => string.IsNullOrWhiteSpace(name) ? Field : name;

        internal object GetValue(object record)
        {
            if (ReadValue != null)
            {
                return ReadValue(record);
            }

            if (record == null || string.IsNullOrEmpty(Field))
            {
                return record;
            }

            if (record is IReadOnlyDictionary<string, object> readOnly)
            {
                return readOnly.TryGetValue(Field, out object value) ? value : null;
            }

            if (record is IDictionary dictionary)
            {
                return dictionary[Field];
            }

            var type = record.GetType();
            if (!_properties.TryGetValue(type, out var property))
            {
                property = type.GetProperty(Field, BindingFlags.Public | BindingFlags.Instance, null, null, Type.EmptyTypes, null);
                _properties.Add(type, property);
            }

            return property?.GetValue(record);
        }

        internal int Compare(object left, object right)
        {
            var a = GetValue(left);
            var b = GetValue(right);
            if (CompareValues != null)
            {
                return Math.Sign(CompareValues(a, b));
            }

            if (a == null)
            {
                return b == null ? 0 : -1;
            }

            if (b == null)
            {
                return 1;
            }

            if (a.GetType() == b.GetType() && a is IComparable comparable)
            {
                return Math.Sign(comparable.CompareTo(b));
            }

            return Math.Sign(StringComparer.CurrentCulture.Compare(Format(a), Format(b)));
        }

        internal static string Format(object value)
        {
            return Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty;
        }
    }
}
