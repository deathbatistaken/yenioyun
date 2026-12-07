using UnityEngine;

namespace GardenArcade.Player
{
    /// <summary>
    /// Mixamo veya harici FBX animasyonları henüz projeye eklenmemişken veya tamamlayıcı olarak;
    /// karakterlere akıcı sekme (bobbing), eğilme (lean), squash-stretch ve taşıma/vuruş hareketleri veren
    /// prosedürel animatör sistemi.
    /// </summary>
    public class ProceduralBodyAnimator : MonoBehaviour
    {
        [Header("Referanslar")]
        [SerializeField] private Transform bodyRoot;
        [SerializeField] private Transform rightHandTool;
        [SerializeField] private Animator animator;

        [Header("Yürüme & Sekme Ayarları")]
        [SerializeField] private float bobFrequency = 9f;
        [SerializeField] private float bobHeight = 0.08f;
        [SerializeField] private float leanAngle = 8f;
        [SerializeField] private float smoothSpeed = 12f;

        [Header("Alet Sallama (Slash)")]
        [SerializeField] private float slashDuration = 0.22f;

        private Vector3 initialLocalPos;
        private Quaternion initialLocalRot;
        private Quaternion initialToolRot;
        private float walkCycle;
        private float currentSpeed;
        private bool isCarrying;
        private float slashTimer = 0f;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsCarryingHash = Animator.StringToHash("IsCarrying");
        private static readonly int SlashHash = Animator.StringToHash("Slash");

        private void Awake()
        {
            if (bodyRoot == null) bodyRoot = transform;
            if (animator == null) animator = GetComponentInChildren<Animator>();

            initialLocalPos = bodyRoot.localPosition;
            initialLocalRot = bodyRoot.localRotation;
            if (rightHandTool != null) initialToolRot = rightHandTool.localRotation;
        }

        public void SetRightHandTool(Transform toolTransform)
        {
            rightHandTool = toolTransform;
            if (rightHandTool != null) initialToolRot = rightHandTool.localRotation;
        }

        public void SetSpeed(float speedNormalized)
        {
            currentSpeed = Mathf.Clamp01(speedNormalized);
            if (animator != null && animator.runtimeAnimatorController != null && animator.isActiveAndEnabled)
            {
                animator.SetFloat(SpeedHash, currentSpeed);
            }
        }

        public void SetCarrying(bool carrying)
        {
            isCarrying = carrying;
            if (animator != null && animator.runtimeAnimatorController != null && animator.isActiveAndEnabled)
            {
                animator.SetBool(IsCarryingHash, carrying);
            }
        }

        public void TriggerSlash()
        {
            slashTimer = slashDuration;
            if (animator != null && animator.runtimeAnimatorController != null && animator.isActiveAndEnabled && animator.GetComponentInParent<GardenArcade.Harvesting.HarvestSystem>() == null)
            {
                animator.ResetTrigger(SlashHash);
                animator.SetTrigger(SlashHash);
            }
        }

        private void Update()
        {
            // Eğer tam bir Mecanim Animator Controller çalışıyorsa ve procedural fallback kapalıysa sadece timer güncelle
            bool hasActiveAnimator = animator != null && animator.runtimeAnimatorController != null && animator.hasBoundPlayables;

            if (slashTimer > 0f)
            {
                slashTimer -= Time.deltaTime;
            }

            if (!hasActiveAnimator)
            {
                UpdateProceduralLocomotion();
            }
        }

        private void UpdateProceduralLocomotion()
        {
            if (currentSpeed > 0.05f)
            {
                walkCycle += Time.deltaTime * bobFrequency * currentSpeed;

                // Yürüme sekmesi (sinüs dalgası)
                float bobY = Mathf.Sin(walkCycle * 2f) * bobHeight * currentSpeed;
                Vector3 targetPos = initialLocalPos + new Vector3(0f, Mathf.Abs(bobY), 0f);
                bodyRoot.localPosition = Vector3.Lerp(bodyRoot.localPosition, targetPos, Time.deltaTime * smoothSpeed);

                // İleri eğilme (lean) ve sağ-sol yuvarlanma (roll)
                float rollZ = Mathf.Sin(walkCycle) * 3f * currentSpeed;
                Quaternion targetRot = initialLocalRot * Quaternion.Euler(leanAngle * currentSpeed, 0f, -rollZ);
                bodyRoot.localRotation = Quaternion.Slerp(bodyRoot.localRotation, targetRot, Time.deltaTime * smoothSpeed);
            }
            else
            {
                // Bekleme (Idle) hafif nefes alma
                walkCycle += Time.deltaTime * 2f;
                float breathY = Mathf.Sin(walkCycle) * 0.02f;
                bodyRoot.localPosition = Vector3.Lerp(bodyRoot.localPosition, initialLocalPos + new Vector3(0f, breathY, 0f), Time.deltaTime * 4f);
                bodyRoot.localRotation = Quaternion.Slerp(bodyRoot.localRotation, initialLocalRot, Time.deltaTime * 6f);
            }

            // Prosedürel alet savurma (Sadece Humanoid Animator yoksa yedek olarak çalışır)
            if (rightHandTool != null && (animator == null || !animator.isHuman))
            {
                if (slashTimer > 0f)
                {
                    float progress = 1f - (slashTimer / slashDuration);
                    float swingAngle = Mathf.Sin(progress * Mathf.PI) * 75f;
                    rightHandTool.localRotation = initialToolRot * Quaternion.Euler(swingAngle, -swingAngle * 0.5f, 0f);
                }
                else
                {
                    rightHandTool.localRotation = Quaternion.Slerp(rightHandTool.localRotation, initialToolRot, Time.deltaTime * 10f);
                }
            }
        }
    }
}
