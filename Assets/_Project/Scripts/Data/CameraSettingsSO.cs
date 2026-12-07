using UnityEngine;

namespace GardenArcade.Data
{
    [CreateAssetMenu(fileName = "CameraSettings", menuName = "GardenArcade/Camera Settings")]
    public class CameraSettingsSO : ScriptableObject
    {
        [Header("Temel Açı ve Konumlandırma (48°-52° İzometrik Eğim)")]
        [Tooltip("Karakterin merkezde net ve yeterince büyük görünmesi için temel mesafe")]
        public float baseDistance = 9.2f;
        public float pitchAngle = 50.0f;
        public float yawAngle = -45.0f;
        public float targetHeightOffset = 1.1f;
        public float smoothSpeed = 0.14f;

        [Header("Ekran Oranı Otomatik Uyumu (Aspect Ratio Adaptation)")]
        [Tooltip("Dikey ekranda (9:16, 9:20) karakterin ekranda büyük ve net görünmesi için mesafe çarpanı")]
        public float portraitDistanceMultiplier = 0.82f;
        public float portraitFOV = 44f;

        [Tooltip("Yatay ekranda (16:9) çevre alanların rahat görünmesi için mesafe çarpanı")]
        public float landscapeDistanceMultiplier = 1.05f;
        public float landscapeFOV = 40f;

        [Tooltip("Tablet ekranında (4:3) dengeli görünüm")]
        public float tabletDistanceMultiplier = 0.95f;
        public float tabletFOV = 42f;

        [Header("Etkileşim / Kasa Odaklanması (Contextual Framing)")]
        [Tooltip("Satış tezgahına yaklaşınca kameranın kadrajı tezgaha doğru kaydırma mesafesi")]
        public float interactionFocusRadius = 6.0f;
        [Tooltip("Kadrajın tezgaha doğru kayma ağırlığı (0: oyuncu tam merkez, 1: tezgah tam merkez)")]
        [Range(0f, 0.5f)]
        public float interactionFocusWeight = 0.26f;

        [Header("Engel ve Duvar Kapanmasını Önleme (Occlusion)")]
        public bool enableOcclusionHandling = true;
        public float occlusionSphereRadius = 0.3f;
        public float minDistance = 4.0f;

        [Header("Bölge Açılışı (Zone Unlock) Sinematik Odak")]
        public Vector3 unlockFocusOffset = new Vector3(6.5f, 11.5f, -6.5f);
        public float unlockFocusFOV = 48f;
        public float focusTransitionTime = 0.6f;
        public float focusHoldTime = 1.2f;
    }
}
