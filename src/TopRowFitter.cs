using System.Collections.Generic;
using UnityEngine;

namespace RePrintFixed
{
    /// <summary>
    /// Keeps a left-anchored button in the row above a card from overlapping the controls on the right of that row
    /// (reshuffle button, archetype / model / care package pickers). Uses the real rendered rects, so it adapts to
    /// whatever the card layout ends up being.
    /// </summary>
    internal sealed class TopRowFitter : MonoBehaviour
    {
        public RectTransform card;
        public readonly List<RectTransform> avoid = new List<RectTransform>();

        private const float Gap = 6f;
        private const float MinWidth = 40f;
        private const float MaxWidth = 160f;

        private RectTransform self;
        private static readonly Vector3[] corners = new Vector3[4];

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
            float left = corners[0].x;
            float limit = corners[2].x;

            foreach (var rt in avoid)
            {
                if (rt == null || !rt.gameObject.activeInHierarchy)
                    continue;
                rt.GetWorldCorners(corners);
                bool sameRow = corners[0].y < top && corners[1].y > bottom;
                if (sameRow && corners[0].x > left)
                    limit = Mathf.Min(limit, corners[0].x);
            }

            float width = Mathf.Clamp((limit - left) / scale - Gap, MinWidth, MaxWidth);
            if (Mathf.Abs(self.sizeDelta.x - width) > 0.5f)
                self.sizeDelta = new Vector2(width, self.sizeDelta.y);
        }
    }
}
