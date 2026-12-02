using System.Collections.Generic;
using UnityEngine;

namespace RePrintFixed
{
    /// <summary>
    /// Places a button in the widest free gap of the control row above a card (reshuffle button, archetype / model /
    /// care package pickers), centered in that gap and shrunk to fit. Uses the real rendered rects, so it adapts to
    /// whatever the card layout is (duplicant and care package cards arrange that row differently).
    /// The button must be anchored to the card's top-left corner with pivot.x = 0.
    /// </summary>
    internal sealed class TopRowFitter : MonoBehaviour
    {
        public RectTransform card;
        public readonly List<RectTransform> avoid = new List<RectTransform>();

        private const float Gap = 4f;
        private const float MinWidth = 40f;
        private const float MaxWidth = 150f;

        private RectTransform self;
        private static readonly Vector3[] corners = new Vector3[4];
        private readonly List<Vector2> spans = new List<Vector2>();

        private void LateUpdate()
        {
            if (card == null)
                return;
            if (self == null)
                self = (RectTransform)transform;

            float scale = card.lossyScale.x;
            if (scale <= 0f)
                return;

            self.GetWorldCorners(corners);
            float bottom = corners[0].y, top = corners[1].y;

            card.GetWorldCorners(corners);
            float left = corners[0].x, right = corners[2].x;
            if (right - left <= 1f)
                return;

            spans.Clear();
            foreach (var rt in avoid)
            {
                if (rt == null || !rt.gameObject.activeInHierarchy)
                    continue;
                rt.GetWorldCorners(corners);
                bool sameRow = corners[0].y < top && corners[1].y > bottom;
                if (!sameRow)
                    continue;
                float l = Mathf.Max(corners[0].x, left), r = Mathf.Min(corners[2].x, right);
                if (r > l)
                    spans.Add(new Vector2(l, r));
            }
            spans.Sort((a, b) => a.x.CompareTo(b.x));

            // Widest free interval between the card edges and the occupied spans.
            float bestStart = left, bestLen = -1f, cursor = left;
            foreach (var s in spans)
            {
                if (s.x - cursor > bestLen)
                {
                    bestLen = s.x - cursor;
                    bestStart = cursor;
                }
                cursor = Mathf.Max(cursor, s.y);
            }
            if (right - cursor > bestLen)
            {
                bestLen = right - cursor;
                bestStart = cursor;
            }

            float gapLocal = bestLen / scale;
            float width = Mathf.Clamp(gapLocal - 2f * Gap, MinWidth, MaxWidth);
            float x = (bestStart - left) / scale + Mathf.Max(0f, (gapLocal - width) * 0.5f);

            if (Mathf.Abs(self.sizeDelta.x - width) > 0.5f)
                self.sizeDelta = new Vector2(width, self.sizeDelta.y);
            if (Mathf.Abs(self.anchoredPosition.x - x) > 0.5f)
                self.anchoredPosition = new Vector2(x, self.anchoredPosition.y);
        }
    }
}
