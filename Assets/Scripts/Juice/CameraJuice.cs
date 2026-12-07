using UnityEngine;
using DG.Tweening;

namespace GardenArcade.Juice
{
    /// <summary>
    /// Ekran sarsıntısı (Screen Shake) ve dinamik kamera geri bildirim yöneticisi (Game JUICE).
    /// Kameranın ana konumunu ezmeden, bağımsız ShakeOffset vektörü üreterek CameraFollow ile pürüzsüz çalışır.
    /// </summary>
    public class CameraJuice : MonoBehaviour
    {
        public static CameraJuice Instance { get; private set; }

        public Vector3 ShakeOffset { get; private set; } = Vector3.zero;
        public float FOVPunchOffset { get; private set; } = 0f;

        private Camera targetCamera;
        private Tweener shakeTween;
        private Tweener fovTween;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(this); return; }

            targetCamera = GetComponent<Camera>();
            if (targetCamera == null) targetCamera = Camera.main;
        }

        private void OnDisable()
        {
            shakeTween?.Kill();
            fovTween?.Kill();
            ShakeOffset = Vector3.zero;
            FOVPunchOffset = 0f;
        }

        /// <summary>
        /// Hafif veya şiddetli ekran sarsıntısı tetikler.
        /// </summary>
        public void Shake(float duration = 0.18f, float strength = 0.28f, int vibrato = 22)
        {
            if (shakeTween != null && shakeTween.IsActive())
            {
                shakeTween.Kill();
                ShakeOffset = Vector3.zero;
            }

            Vector3 punchVector = Random.insideUnitSphere * strength;
            punchVector.y *= 0.5f;

            shakeTween = DOTween.Punch(() => ShakeOffset, x => ShakeOffset = x, punchVector, duration, vibrato, 0.5f)
                .SetLink(gameObject)
                .OnComplete(() => ShakeOffset = Vector3.zero);
        }

        /// <summary>
        /// Büyük kilit açılmalarında veya seviye atlamalarında tatmin edici FOV zoom darbesi uygular.
        /// CameraFollow tarafından taban FOV'a eklenir, böylece takip açısıyla çakışmaz.
        /// </summary>
        public void PunchFOV(float punchAmount = -3f, float duration = 0.25f)
        {
            if (fovTween != null && fovTween.IsActive())
            {
                fovTween.Kill();
                FOVPunchOffset = 0f;
            }

            fovTween = DOTween.To(() => FOVPunchOffset, x => FOVPunchOffset = x, punchAmount, duration * 0.4f)
                .SetEase(Ease.OutQuad)
                .SetLink(gameObject)
                .OnComplete(() =>
                {
                    fovTween = DOTween.To(() => FOVPunchOffset, x => FOVPunchOffset = x, 0f, duration * 0.6f)
                        .SetEase(Ease.OutQuad)
                        .SetLink(gameObject)
                        .OnComplete(() => FOVPunchOffset = 0f);
                });
        }
    }
}
