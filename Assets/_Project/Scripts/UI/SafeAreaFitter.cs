using UnityEngine;

namespace GardenArcade.UI
{
    /// <summary>
    /// Mobil cihazlardaki çentik (notch), kamera deliği ve ana ekran çubuğu gibi
    /// güvenli alan (Safe Area) kısıtlamalarını UI RectTransform'a dinamik uygulayan bileşen.
    /// Root Canvas altında 'SafeAreaPanel' konteynerine yerleştirilir.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform rectTransform;
        private Rect lastSafeArea = Rect.zero;
        private Vector2Int lastScreenSize = Vector2Int.zero;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            ApplySafeArea();
        }

        private void Update()
        {
            if (lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
            {
                ApplySafeArea();
            }
        }

        public void ApplySafeArea()
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();

            // Root canvas üzerinde çalıştırılmasını engelle; bir alt container panel üzerinde olmalıdır
            Canvas parentCanvas = GetComponentInParent<Canvas>();
            if (transform.parent == null || (parentCanvas != null && parentCanvas.gameObject == gameObject))
            {
                return;
            }

            Rect safeArea = Screen.safeArea;
            lastSafeArea = safeArea;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            if (Screen.width <= 0 || Screen.height <= 0) return;

            Vector2 anchorMin = safeArea.position;
            Vector2 anchorMax = safeArea.position + safeArea.size;

            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }
    }
}
