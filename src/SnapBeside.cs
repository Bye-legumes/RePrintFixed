using UnityEngine;

namespace RePrintFixed
{
    /// <summary>
    /// Keeps this RectTransform directly beside another one (same vertical center), in world space, so it works no
    /// matter which parent either of them has. Used to move controls the printing pod card prefab stacks on top of
    /// each other (archetype picker under the reshuffle button) into a free spot.
    /// </summary>
    internal sealed class SnapBeside : MonoBehaviour
    {
        public RectTransform anchor;
        public RectTransform fallbackAnchor;
        public bool leftOf = true;
        public float gap = 4f;

        private RectTransform self;
        private static readonly Vector3[] corners = new Vector3[4];

        private void LateUpdate()
        {
            RectTransform target = anchor != null && anchor.gameObject.activeInHierarchy ? anchor : null;
            bool left = leftOf;
            if (target == null)
            {
                // Without the primary anchor (e.g. model picker hidden without the Bionic DLC), sit to the right of the fallback.
                target = fallbackAnchor != null && fallbackAnchor.gameObject.activeInHierarchy ? fallbackAnchor : null;
                left = false;
            }
            if (target == null)
                return;
            if (self == null)
                self = (RectTransform)transform;

            Vector3 scale = self.lossyScale;
            if (scale.x <= 0f || scale.y <= 0f)
                return;

            target.GetWorldCorners(corners);
            float centerY = (corners[0].y + corners[1].y) * 0.5f;
            float width = self.rect.width * scale.x, height = self.rect.height * scale.y;
            float g = gap * scale.x;

            float x = left
                ? corners[0].x - g - (1f - self.pivot.x) * width
                : corners[2].x + g + self.pivot.x * width;
            float y = centerY + (self.pivot.y - 0.5f) * height;

            Vector3 current = self.position;
            if (Mathf.Abs(current.x - x) > 0.01f || Mathf.Abs(current.y - y) > 0.01f)
                self.position = new Vector3(x, y, current.z);
        }
    }
}
