using UnityEngine;
using UnityEngine.EventSystems;

namespace MisrPetroleum.UI
{
    /// <summary>
    /// عصا تحكم لمسية ناعمة للموبايل (وبتشتغل بالماوس كمان للتجربة).
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform Background;
        public RectTransform Handle;
        public float HandleRange = 64f;
        public Vector2 InputVector { get; private set; }

        public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);

        public void OnDrag(PointerEventData eventData)
        {
            if (Background == null) return;
            Vector2 localPoint;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                Background, eventData.position, eventData.pressEventCamera, out localPoint))
            {
                Vector2 normalized = localPoint / Mathf.Max(1f, HandleRange);
                InputVector = normalized.magnitude > 1f ? normalized.normalized : normalized;
                if (Handle != null)
                {
                    Handle.anchoredPosition = InputVector * HandleRange;
                }
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            InputVector = Vector2.zero;
            if (Handle != null) Handle.anchoredPosition = Vector2.zero;
        }
    }
}
