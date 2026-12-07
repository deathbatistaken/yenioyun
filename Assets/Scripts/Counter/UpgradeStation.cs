using UnityEngine;
using TMPro;
using GardenArcade.UI;
using GardenArcade.Core;

namespace GardenArcade.Counter
{
    /// <summary>
    /// Sahnedeki Geliştirme İstasyonu (Upgrade Station).
    /// Ekranı KESİNLİKLE otomatik açmaz; yalnızca görsel işaret, yönlendirme ve bilgilendirme amaçlıdır.
    /// Yüksek kontrastlı billboard world-space etiket, mesafeye göre ölçek ve hafif pulse içerir.
    /// </summary>
    public class UpgradeStation : MonoBehaviour
    {
        [Header("UI ve Görsel Referansları")]
        [SerializeField] private TextMeshPro costText;
        [SerializeField] private Transform rotatingIcon;
        [SerializeField] private Transform pulsingRing;

        [Header("Mesafe & Görsel Ölçek Ayarları")]
        [SerializeField] private float minLabelScale = 0.85f;
        [SerializeField] private float maxLabelScale = 1.45f;
        [SerializeField] private float distanceScaleFactor = 0.085f;

        private Vector3 initialRingScale = Vector3.one;
        private Vector3 initialTextScale = Vector3.one;
        private Renderer ringRenderer;
        private Camera mainCamera;

        private static readonly Color IdleRingColor = new Color(0.28f, 0.72f, 0.95f, 1f);
        private static readonly Color ReadyRingColor = new Color(1.0f, 0.84f, 0.16f, 1f);

        private void Awake()
        {
            if (pulsingRing != null)
            {
                initialRingScale = pulsingRing.localScale;
                ringRenderer = pulsingRing.GetComponent<Renderer>();
            }
            if (costText != null)
            {
                initialTextScale = costText.transform.localScale;
            }
        }

        private void OnEnable()
        {
            GameEvents.OnMoneyChanged += HandleEconomyChanged;
            GameEvents.OnStatChanged += HandleStatChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnMoneyChanged -= HandleEconomyChanged;
            GameEvents.OnStatChanged -= HandleStatChanged;
        }

        private void Start()
        {
            mainCamera = Camera.main;
            UpdateDisplay();
        }

        private void HandleEconomyChanged(int _) => UpdateDisplay();
        private void HandleStatChanged(string _, float __) => UpdateDisplay();

        private void Update()
        {
            if (rotatingIcon != null)
            {
                rotatingIcon.Rotate(Vector3.up, 55f * Time.deltaTime, Space.World);
            }

            if (pulsingRing != null)
            {
                float pulse = 1f + 0.08f * Mathf.Sin(Time.time * 3.8f);
                pulsingRing.localScale = new Vector3(
                    initialRingScale.x * pulse,
                    initialRingScale.y,
                    initialRingScale.z * pulse);
            }

            if (costText != null)
            {
                if (mainCamera == null) mainCamera = Camera.main;
                if (mainCamera != null)
                {
                    costText.transform.rotation = mainCamera.transform.rotation;
                    float dist = Vector3.Distance(mainCamera.transform.position, costText.transform.position);
                    float distScale = Mathf.Clamp(dist * distanceScaleFactor, minLabelScale, maxLabelScale);
                    costText.transform.localScale = initialTextScale * distScale;
                }
            }
        }

        private void UpdateDisplay()
        {
            bool affordable = UpgradeScreenController.HasAffordableUpgrade();

            if (ringRenderer != null && ringRenderer.sharedMaterial != null)
            {
                Color targetColor = affordable ? ReadyRingColor : IdleRingColor;
                ringRenderer.material.color = targetColor;
                if (ringRenderer.material.HasProperty("_BaseColor"))
                {
                    ringRenderer.material.SetColor("_BaseColor", targetColor);
                }
            }

            if (costText != null)
            {
                costText.outlineWidth = 0.24f;
                costText.outlineColor = new Color32(10, 14, 22, 255);
                costText.text = affordable
                    ? "<color=#FFD54F><b>GELİŞTİRME HAZIR</b></color>\n<color=#81C784>Sağ Alt Butondan Aç</color>"
                    : "<b>GELİŞTİRME NOKTASI</b>\n<color=#B0BEC5>HUD Butonundan Aç</color>";
            }
        }
    }
}
