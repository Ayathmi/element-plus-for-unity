using UnityEngine;

namespace ElementPlus.UI
{
    /// <summary>Places a guide card and points its arrow toward the highlighted rectangle.</summary>
    internal static class ElTourPosition
    {
        private enum Edge
        {
            Top,
            Bottom,
            Left,
            Right
        }

        /// <summary>Places the card inside the viewport, flipping to a roomier edge when needed.</summary>
        internal static Rect Place(Rect viewport, Rect target, Vector2 size, ElTourPlacement placement, out Vector2 arrow)
        {
            const float margin = 8f;
            const float separation = 10f;
            Edge edge = placement switch
            {
                ElTourPlacement.Top or ElTourPlacement.TopStart or ElTourPlacement.TopEnd => Edge.Top,
                ElTourPlacement.Left or ElTourPlacement.LeftStart or ElTourPlacement.LeftEnd => Edge.Left,
                ElTourPlacement.Right or ElTourPlacement.RightStart or ElTourPlacement.RightEnd => Edge.Right,
                _ => Edge.Bottom
            };
            Edge opposite = (Edge)((int)edge ^ 1);
            bool vertical = edge == Edge.Top || edge == Edge.Bottom;
            float needed = (vertical ? size.y : size.x) + separation + margin;
            if (Available(edge) < needed && Available(opposite) > Available(edge))
            {
                edge = opposite;
            }

            int alignment = placement switch
            {
                ElTourPlacement.TopStart or ElTourPlacement.BottomStart or ElTourPlacement.LeftStart or ElTourPlacement.RightStart => -1,
                ElTourPlacement.TopEnd or ElTourPlacement.BottomEnd or ElTourPlacement.LeftEnd or ElTourPlacement.RightEnd => 1,
                _ => 0
            };
            float x = vertical ? Align(target.xMin, target.xMax, size.x, alignment)
                : edge == Edge.Left ? target.xMin - size.x - separation : target.xMax + separation;
            float y = vertical ? edge == Edge.Top ? target.yMin - size.y - separation : target.yMax + separation
                : Align(target.yMin, target.yMax, size.y, alignment);
            x = Mathf.Clamp(x, viewport.xMin + margin, Mathf.Max(viewport.xMin + margin, viewport.xMax - size.x - margin));
            y = Mathf.Clamp(y, viewport.yMin + margin, Mathf.Max(viewport.yMin + margin, viewport.yMax - size.y - margin));
            var card = new Rect(x, y, size.x, size.y);
            float arrowMarginX = Mathf.Min(16f, size.x / 2);
            float arrowMarginY = Mathf.Min(16f, size.y / 2);
            arrow = vertical
                ? new Vector2(Mathf.Clamp(target.center.x, card.xMin + arrowMarginX, card.xMax - arrowMarginX),
                    edge == Edge.Top ? card.yMax : card.yMin)
                : new Vector2(edge == Edge.Left ? card.xMax : card.xMin,
                    Mathf.Clamp(target.center.y, card.yMin + arrowMarginY, card.yMax - arrowMarginY));
            return card;

            float Available(Edge side)
            {
                return side switch
                {
                    Edge.Top => target.yMin - viewport.yMin,
                    Edge.Bottom => viewport.yMax - target.yMax,
                    Edge.Left => target.xMin - viewport.xMin,
                    _ => viewport.xMax - target.xMax
                };
            }
        }

        private static float Align(float minimum, float maximum, float size, int alignment)
        {
            return alignment switch
            {
                -1 => minimum,
                1 => maximum - size,
                _ => (minimum + maximum - size) / 2
            };
        }
    }
}
