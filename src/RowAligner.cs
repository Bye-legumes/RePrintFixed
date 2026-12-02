using System.Collections.Generic;
using UnityEngine;

namespace RePrintFixed
{
    /// <summary>
    /// Fits the control row above a printing pod card into the card's magenta header strip (about 30 units tall,
    /// directly above the card): every control is vertically centered on the strip, and icon-style controls are
    /// scaled down to <see cref="TargetHeight"/>.
    /// Works on rendered world rects, so it does not depend on how the card prefab parents or anchors them.
    /// </summary>
    internal sealed class RowAligner : MonoBehaviour
    {
        /// <summary>Height of the controls, in card units.</summary>
        public const float TargetHeight = 26f;

        /// <summary>Center of the header strip, in card units above the card's top edge.</summary>
        private const float StripCenter = 15f;

        private sealed class Item
        {
            public RectTransform move;
            public RectTransform visual;
            public bool scale;
            public bool scaled;
        }

        public RectTransform card;
        private readonly List<Item> items = new List<Item>();
        private static readonly Vector3[] corners = new Vector3[4];

        /// <summary>
        /// Keep <paramref name="visual"/> centered on the strip by moving <paramref name="move"/> (its container, or itself).
        /// With <paramref name="scale"/>, <paramref name="move"/> is also scaled once so the visual is TargetHeight tall.
        /// </summary>
        public void Add(RectTransform move, RectTransform visual = null, bool scale = false)
        {
            if (move == null)
                return;
            items.Add(new Item { move = move, visual = visual != null ? visual : move, scale = scale });
        }

        private void LateUpdate()
        {
            if (card == null)
                return;
            float unit = card.lossyScale.y;
            if (unit <= 0f)
                return;
            card.GetWorldCorners(corners);
            float target = corners[1].y + StripCenter * unit;

            foreach (var item in items)
            {
                if (item.move == null || item.visual == null || !item.visual.gameObject.activeInHierarchy)
                    continue;

                item.visual.GetWorldCorners(corners);
                float height = corners[1].y - corners[0].y;

                if (item.scale && !item.scaled && height > 0.01f)
                {
                    float factor = TargetHeight * unit / height;
                    if (factor < 0.999f)
                        item.move.localScale *= factor;
                    item.scaled = true;
                    item.visual.GetWorldCorners(corners);
                }

                float delta = target - (corners[0].y + corners[1].y) * 0.5f;
                if (Mathf.Abs(delta) > 0.01f)
                    item.move.position += new Vector3(0f, delta, 0f);
            }
        }
    }
}
