using System;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace ElementPlus.UI
{
    /// <summary>Defines the string form exposed by a color picker.</summary>
    public enum ElementColorFormat
    {
        Hex,
        Hex3,
        Hex4,
        Hex6,
        Hex8,
        Rgb,
        PercentRgb,
        Hsl,
        Hsv,
        Name
    }

    /// <summary>Translates CSS-style picker values to the Unity color model.</summary>
    internal static class PickerColor
    {
        internal static string Format(Color color, ElementColorFormat format, bool alpha)
        {
            Color32 bytes = color;
            switch (format)
            {
                case ElementColorFormat.Hex3:
                    return Compress(ColorUtility.ToHtmlStringRGB(color));
                case ElementColorFormat.Hex4:
                    return Compress(ColorUtility.ToHtmlStringRGBA(color));
                case ElementColorFormat.Hex6:
                    return "#" + ColorUtility.ToHtmlStringRGB(color).ToLowerInvariant();
                case ElementColorFormat.Hex8:
                    return "#" + ColorUtility.ToHtmlStringRGBA(color).ToLowerInvariant();
                case ElementColorFormat.Rgb:
                    return alpha
                        ? FormattableString.Invariant($"rgba({bytes.r}, {bytes.g}, {bytes.b}, {color.a:0.###})")
                        : FormattableString.Invariant($"rgb({bytes.r}, {bytes.g}, {bytes.b})");
                case ElementColorFormat.PercentRgb:
                    return alpha
                        ? FormattableString.Invariant($"rgba({color.r * 100:0.##}%, {color.g * 100:0.##}%, {color.b * 100:0.##}%, {color.a:0.###})")
                        : FormattableString.Invariant($"rgb({color.r * 100:0.##}%, {color.g * 100:0.##}%, {color.b * 100:0.##}%)");
                case ElementColorFormat.Hsl:
                    ToHsl(color, out float hue, out float hslSaturation, out float lightness);
                    return alpha
                        ? FormattableString.Invariant($"hsla({hue:0.##}, {hslSaturation * 100:0.##}%, {lightness * 100:0.##}%, {color.a:0.###})")
                        : FormattableString.Invariant($"hsl({hue:0.##}, {hslSaturation * 100:0.##}%, {lightness * 100:0.##}%)");
                case ElementColorFormat.Hsv:
                    Color.RGBToHSV(color, out float h, out float s, out float v);
                    return alpha
                        ? FormattableString.Invariant($"hsva({h * 360:0.##}, {s * 100:0.##}%, {v * 100:0.##}%, {color.a:0.###})")
                        : FormattableString.Invariant($"hsv({h * 360:0.##}, {s * 100:0.##}%, {v * 100:0.##}%)");
                case ElementColorFormat.Name:
                    return GetName(bytes) ?? Format(color, ElementColorFormat.Hex, alpha);
                default:
                    return Format(color, alpha ? ElementColorFormat.Hex8 : ElementColorFormat.Hex6, alpha);
            }
        }

        internal static bool TryParse(string text, out Color color)
        {
            color = default;
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            text = text.Trim().ToLowerInvariant();
            if (text[0] == '#')
            {
                return ColorUtility.TryParseHtmlString(text, out color);
            }

            int open = text.IndexOf('(');
            if (open < 0)
            {
                return TryName(text, out color);
            }

            if (text[^1] != ')')
            {
                return false;
            }

            var name = text[..open];
            var parts = text[(open + 1)..^1].Split(',', StringSplitOptions.TrimEntries);
            int required = name.EndsWith("a", StringComparison.Ordinal) ? 4 : 3;
            if (parts.Length != required)
            {
                return false;
            }

            float opacity = 1;
            if (required == 4 && !TryComponent(parts[3], 1, out opacity))
            {
                return false;
            }

            if (name is "rgb" or "rgba")
            {
                if (!TryComponent(parts[0], 255, out float r) || !TryComponent(parts[1], 255, out float g) ||
                    !TryComponent(parts[2], 255, out float b))
                {
                    return false;
                }

                color = new Color(r, g, b, opacity);
                return true;
            }

            if (name is not ("hsl" or "hsla" or "hsv" or "hsva") ||
                !TryNumber(parts[0], out float hue) || !TryComponent(parts[1], 1, out float saturation) ||
                !TryComponent(parts[2], 1, out float third))
            {
                return false;
            }

            float h = Mathf.Repeat(hue, 360) / 360;
            if (name is "hsl" or "hsla")
            {
                var brightness = third + saturation * Mathf.Min(third, 1 - third);
                saturation = brightness == 0 ? 0 : 2 * (1 - third / brightness);
                third = brightness;
            }

            color = Color.HSVToRGB(h, saturation, third);
            color.a = opacity;
            return true;
        }

        private static string Compress(string hex)
        {
            for (int index = 0; index < hex.Length; index += 2)
            {
                if (hex[index] != hex[index + 1])
                {
                    return "#" + hex.ToLowerInvariant();
                }
            }

            return "#" + new string(hex.Where((_, index) => (index & 1) == 0).ToArray()).ToLowerInvariant();
        }

        private static void ToHsl(Color color, out float hue, out float saturation, out float lightness)
        {
            Color.RGBToHSV(color, out hue, out float hsvSaturation, out float value);
            hue *= 360;
            lightness = value * (1 - hsvSaturation / 2);
            saturation = lightness <= 0 || lightness >= 1 ? 0 : (value - lightness) / Mathf.Min(lightness, 1 - lightness);
        }

        private static bool TryComponent(string text, float scale, out float result)
        {
            bool percent = text.EndsWith("%", StringComparison.Ordinal);
            if (!TryNumber(percent ? text[..^1] : text, out result))
            {
                return false;
            }

            result /= percent ? 100 : scale;
            return result >= 0 && result <= 1;
        }

        private static bool TryNumber(string text, out float result)
        {
            return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out result) && float.IsFinite(result);
        }

        private static bool TryName(string name, out Color color)
        {
            switch (name)
            {
                case "transparent":
                    color = Color.clear;
                    return true;
                case "rebeccapurple":
                    color = new Color32(102, 51, 153, 255);
                    return true;
            }

            var known = System.Drawing.Color.FromName(name.Replace("grey", "gray", StringComparison.Ordinal));
            color = new Color32(known.R, known.G, known.B, known.A);
            return known.IsKnownColor && !known.IsSystemColor;
        }

        private static string GetName(Color32 color)
        {
            if (color.a == 0 && color.r == 0 && color.g == 0 && color.b == 0)
            {
                return "transparent";
            }

            if (color.a != byte.MaxValue)
            {
                return null;
            }

            foreach (var entry in Enum.GetValues<System.Drawing.KnownColor>())
            {
                var known = System.Drawing.Color.FromKnownColor(entry);
                if (!known.IsSystemColor && known.A == color.a && known.R == color.r && known.G == color.g && known.B == color.b)
                {
                    return known.Name.ToLowerInvariant();
                }
            }

            return color.r == 102 && color.g == 51 && color.b == 153 ? "rebeccapurple" : null;
        }
    }
}
