using System.Collections.Generic;
using UnityEngine;
using TMPro;
using DG.Tweening;
using GardenArcade.Core;

namespace GardenArcade.Player
{
    /// <summary>
    /// Karakterin sırtındaki hasır sepet içerisinde çiçekleri çakışmasız slot düzeniyle istifleyen,
    /// eklenmede ease-out-back + overshoot + squash/settle animasyonu, alt uçtan rüzgar salınımı (±2-5°)
    /// ve hareket anında yay/sönümleme (spring-damped) ikincil salınım uygulayan sıfır-GC sepet sistemi.
    /// </summary>
    public class ItemStacker : MonoBehaviour
    {
        private struct StackSlotEntry
        {
            public Transform transform;
            public float phaseOffset;
            public float baseYaw;
            public float settleEndTime;
        }

        [Header("İstifleme Slot Ayarları")]
        [SerializeField] private Transform stackRoot;
        [SerializeField] private int maxCapacity = 35;
        [SerializeField] private float layerHeight = 0.12f;
        [SerializeField] private float colSpacing = 0.165f;
        [SerializeField] private float rowSpacing = 0.15f;
        [SerializeField] private float itemScale = 0.26f;

        [Header("Rüzgar & Yay/Sönümleme (Secondary Motion)")]
        [SerializeField] private float windSwayAngle = 3.8f;
        [SerializeField] private float windFrequency = 2.6f;
        [SerializeField] private float springStiffness = 110f;
        [SerializeField] private float springDamping = 14f;
        [SerializeField] private float maxSecondaryTilt = 14f;

        [Header("Görsel Sepet ve MAX Rozeti")]
        [SerializeField] private Transform basketTransform;
        [SerializeField] private GameObject maxBadgeObj;

        private readonly List<StackSlotEntry> stackEntries = new List<StackSlotEntry>(64);
        private ProceduralBodyAnimator proceduralAnimator;
        private Animator animator;
        private static readonly int IsCarryingHash = Animator.StringToHash("IsCarrying");
        private bool isPlayer = false;

        private Vector3 lastPosition;
        private Vector3 lastVelocity;
        private Quaternion initialRootRot;

        // Yay-sönümleme (Spring-Damper) ikincil hareket durum değişkenleri (GC allocation yok)
        private Vector2 springAngle = Vector2.zero;
        private Vector2 springVelocity = Vector2.zero;

        public bool IsFull => stackEntries.Count >= maxCapacity;
        public int CurrentCount => stackEntries.Count;
        public int Capacity => maxCapacity;

        private void Awake()
        {
            isPlayer = CompareTag("Player");
            proceduralAnimator = GetComponentInChildren<ProceduralBodyAnimator>();
            animator = GetComponentInChildren<Animator>();

            EnsureStackRootAndBasket();
            EnsureMaxBadge();
        }

        private void EnsureStackRootAndBasket()
        {
            if (stackRoot == null || stackRoot == transform)
            {
                Transform found = transform.Find("StackRoot");
                if (found != null && found != transform)
                {
                    stackRoot = found;
                }
                else
                {
                    GameObject root = new GameObject("StackRoot");
                    root.transform.SetParent(transform, false);
                    root.transform.localPosition = new Vector3(0f, 1.05f, -0.28f);
                    root.transform.localRotation = Quaternion.identity;
                    stackRoot = root.transform;
                }
            }

            stackRoot.localPosition = new Vector3(0f, 1.05f, -0.28f);
            initialRootRot = stackRoot.localRotation;

            if (basketTransform == null)
            {
                Transform foundBasket = stackRoot.Find("Harvest_Basket");
                if (foundBasket != null)
                {
                    basketTransform = foundBasket;
                }
                else
                {
                    GameObject basket = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    basket.name = "Harvest_Basket";
                    basket.transform.SetParent(stackRoot, false);
                    basket.transform.localPosition = Vector3.zero;
                    basket.transform.localRotation = Quaternion.identity;
                    basket.transform.localScale = new Vector3(0.58f, 0.42f, 0.36f);
                    Collider bCol = basket.GetComponent<Collider>();
                    if (bCol != null) Destroy(bCol);

                    Material basketMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                    basketMat.color = new Color(0.48f, 0.32f, 0.18f);
                    basketMat.enableInstancing = true;
                    Renderer bRend = basket.GetComponent<Renderer>();
                    if (bRend != null) bRend.sharedMaterial = basketMat;

                    Material strapMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                    strapMat.color = new Color(0.22f, 0.16f, 0.10f);
                    strapMat.enableInstancing = true;

                    CreateBasketStrap(stackRoot, "Strap_L", new Vector3(-0.18f, 0.04f, 0.18f), strapMat);
                    CreateBasketStrap(stackRoot, "Strap_R", new Vector3(0.18f, 0.04f, 0.18f), strapMat);

                    basketTransform = basket.transform;
                }
            }
        }

        private void CreateBasketStrap(Transform parent, string strapName, Vector3 localPos, Material mat)
        {
            if (parent.Find(strapName) != null) return;

            GameObject strap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strap.name = strapName;
            strap.transform.SetParent(parent, false);
            strap.transform.localPosition = localPos;
            strap.transform.localRotation = Quaternion.Euler(15f, 0f, 0f);
            strap.transform.localScale = new Vector3(0.06f, 0.32f, 0.28f);

            Collider col = strap.GetComponent<Collider>();
            if (col != null) Destroy(col);

            Renderer rend = strap.GetComponent<Renderer>();
            if (rend != null) rend.sharedMaterial = mat;
        }

        private void EnsureMaxBadge()
        {
            if (maxBadgeObj != null) return;

            Transform found = stackRoot.Find("Max_Badge");
            if (found != null)
            {
                maxBadgeObj = found.gameObject;
                maxBadgeObj.SetActive(false);
                return;
            }

            GameObject badge = new GameObject("Max_Badge");
            badge.transform.SetParent(stackRoot, false);
            badge.transform.localPosition = new Vector3(0f, 1.8f, 0f);
            badge.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            TextMeshPro tmp = badge.AddComponent<TextMeshPro>();
            tmp.text = "MAX!";
            tmp.fontSize = 3.6f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1.0f, 0.22f, 0.15f);

            maxBadgeObj = badge;
            maxBadgeObj.SetActive(false);
        }

        private void Start()
        {
            lastPosition = transform.position;

            if (isPlayer && PlayerStatsRuntime.Instance != null)
            {
                maxCapacity = PlayerStatsRuntime.Instance.StackCapacity;
            }

            if (isPlayer)
            {
                GameEvents.TriggerBackpackChanged(stackEntries.Count, maxCapacity);
            }
        }

        private void OnEnable()
        {
            if (isPlayer)
            {
                GameEvents.OnStatChanged += HandleStatChanged;
            }
        }

        private void OnDisable()
        {
            if (isPlayer)
            {
                GameEvents.OnStatChanged -= HandleStatChanged;
            }
        }

        private void HandleStatChanged(string statName, float value)
        {
            if (statName == "StackCapacity")
            {
                maxCapacity = Mathf.RoundToInt(value);
                CheckMaxBadge();
                GameEvents.TriggerBackpackChanged(stackEntries.Count, maxCapacity);
            }
        }

        private void LateUpdate()
        {
            AnimateBasketAndFlowers();
            CheckMaxBadgePosition();
        }

        /// <summary>
        /// Çiçeği çakışmasız slot düzenine Ease.OutBack + overshoot + squash/settle animasyonu ile yerleştirir.
        /// </summary>
        public bool TryAddItem(Transform itemTransform)
        {
            if (IsFull || itemTransform == null) return false;

            int index = stackEntries.Count;
            float phase = (index * 1.17f) % (Mathf.PI * 2f);
            float yaw = (index * 47f) % 360f;
            float settleDuration = 0.28f;

            stackEntries.Add(new StackSlotEntry
            {
                transform = itemTransform,
                phaseOffset = phase,
                baseYaw = yaw,
                settleEndTime = Time.time + settleDuration
            });

            itemTransform.DOKill();
            itemTransform.SetParent(stackRoot, false);

            Vector3 targetLocalPos = CalculateSlotLocalPosition(index);
            Vector3 targetScale = Vector3.one * itemScale;

            // Başlangıç: hafif yukarıdan yaylanarak inen yerleşim (Ease.OutBack ile overshoot)
            itemTransform.localPosition = targetLocalPos + new Vector3(0f, 0.52f, 0.08f);
            itemTransform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            itemTransform.localScale = targetScale * 0.45f;

            itemTransform.DOLocalMove(targetLocalPos, 0.22f).SetEase(Ease.OutBack, 1.45f).SetLink(itemTransform.gameObject);

            // Squash & Stretch yerleşim sekansı (alt uç sabit kalarak ezilip oturur)
            Sequence settleSeq = DOTween.Sequence();
            settleSeq.SetLink(itemTransform.gameObject);
            settleSeq.Append(itemTransform.DOScale(new Vector3(targetScale.x * 1.24f, targetScale.y * 0.74f, targetScale.z * 1.24f), 0.12f).SetEase(Ease.OutQuad));
            settleSeq.Append(itemTransform.DOScale(new Vector3(targetScale.x * 0.92f, targetScale.y * 1.10f, targetScale.z * 0.92f), 0.08f).SetEase(Ease.OutQuad));
            settleSeq.Append(itemTransform.DOScale(targetScale, 0.08f).SetEase(Ease.OutSine));

            // Sepete küçük geri tepme
            if (basketTransform != null)
            {
                basketTransform.DOKill();
                basketTransform.localScale = new Vector3(0.58f, 0.42f, 0.36f);
                basketTransform.DOPunchScale(new Vector3(0.05f, -0.05f, 0.05f), 0.16f, 6, 0.4f).SetLink(basketTransform.gameObject);
            }

            if (proceduralAnimator != null) proceduralAnimator.SetCarrying(true);
            if (animator != null && animator.runtimeAnimatorController != null && animator.isActiveAndEnabled)
            {
                animator.SetBool(IsCarryingHash, true);
            }

            CheckMaxBadge();
            if (isPlayer) GameEvents.TriggerBackpackChanged(stackEntries.Count, maxCapacity);

            return true;
        }

        public Transform PopItem()
        {
            if (stackEntries.Count == 0) return null;

            int lastIdx = stackEntries.Count - 1;
            Transform item = stackEntries[lastIdx].transform;
            stackEntries.RemoveAt(lastIdx);

            if (item != null)
            {
                item.DOKill();
            }

            bool hasItems = stackEntries.Count > 0;
            if (proceduralAnimator != null) proceduralAnimator.SetCarrying(hasItems);
            if (animator != null && animator.runtimeAnimatorController != null && animator.isActiveAndEnabled)
            {
                animator.SetBool(IsCarryingHash, hasItems);
            }

            CheckMaxBadge();
            if (isPlayer) GameEvents.TriggerBackpackChanged(stackEntries.Count, maxCapacity);

            return item;
        }

        private Vector3 CalculateSlotLocalPosition(int index)
        {
            // 3x2 = 6 ürünlü çakışmasız slot düzeni
            const int itemsPerLayer = 6;
            int layer = index / itemsPerLayer;
            int slot = index % itemsPerLayer;

            int col = slot % 3;
            int row = slot / 3;

            float x = (col - 1) * colSpacing;
            float z = (row == 0) ? -rowSpacing * 0.5f : rowSpacing * 0.5f;
            float y = 0.08f + (layer * layerHeight);

            return new Vector3(x, y, z);
        }

        private void CheckMaxBadge()
        {
            if (maxBadgeObj == null) return;

            bool shouldShow = IsFull;
            if (maxBadgeObj.activeSelf != shouldShow)
            {
                maxBadgeObj.SetActive(shouldShow);
                if (shouldShow)
                {
                    maxBadgeObj.transform.localScale = Vector3.zero;
                    maxBadgeObj.transform.DOScale(Vector3.one, 0.25f).SetEase(Ease.OutBack);
                }
            }
        }

        private void CheckMaxBadgePosition()
        {
            if (maxBadgeObj == null || !maxBadgeObj.activeSelf) return;

            int highestLayer = stackEntries.Count > 0 ? (stackEntries.Count - 1) / 6 : 0;
            float targetY = 0.24f + ((highestLayer + 1) * layerHeight) + 0.35f;
            maxBadgeObj.transform.localPosition = new Vector3(0f, targetY, 0f);

            Camera cam = Camera.main;
            if (cam != null)
            {
                maxBadgeObj.transform.rotation = cam.transform.rotation;
            }
        }

        /// <summary>
        /// Sepet hareket ederken yay-sönümleme (spring-damper) ile gecikmeli ikincil hareket
        /// ve sepetteki her çiçeğe benzersiz fazlı rüzgar salınımı (±2-5°) uygular. Sıfır GC.
        /// </summary>
        private void AnimateBasketAndFlowers()
        {
            if (stackRoot == null) return;

            float dt = Mathf.Clamp(Time.deltaTime, 0.0001f, 0.05f);
            Vector3 worldVel = (transform.position - lastPosition) / dt;
            lastPosition = transform.position;

            Vector3 localVel = transform.InverseTransformDirection(worldVel);
            Vector3 accel = (localVel - lastVelocity) / dt;
            lastVelocity = localVel;

            // Hedef eğim: hızın tersine atalet + ivme darbesi
            float targetPitch = Mathf.Clamp(-localVel.z * 1.45f - accel.z * 0.12f, -maxSecondaryTilt, maxSecondaryTilt);
            float targetRoll = Mathf.Clamp(localVel.x * 1.45f + accel.x * 0.12f, -maxSecondaryTilt, maxSecondaryTilt);

            // 2. dereceden yay-sönümleme integrasyonu (F = k*(x_target - x) - c*v)
            float forcePitch = springStiffness * (targetPitch - springAngle.x) - springDamping * springVelocity.x;
            float forceRoll = springStiffness * (targetRoll - springAngle.y) - springDamping * springVelocity.y;

            springVelocity.x += forcePitch * dt;
            springVelocity.y += forceRoll * dt;
            springAngle.x = Mathf.Clamp(springAngle.x + springVelocity.x * dt, -maxSecondaryTilt, maxSecondaryTilt);
            springAngle.y = Mathf.Clamp(springAngle.y + springVelocity.y * dt, -maxSecondaryTilt, maxSecondaryTilt);

            stackRoot.localRotation = initialRootRot * Quaternion.Euler(springAngle.x, 0f, springAngle.y);

            // Her çiçeğe kendi alt pivotundan hafif rüzgar salınımı + gecikmeli ikincil salınım uygula
            float t = Time.time;
            float secondaryLagPitch = -springAngle.x * 0.35f;
            float secondaryLagRoll = -springAngle.y * 0.35f;

            for (int i = 0; i < stackEntries.Count; i++)
            {
                StackSlotEntry entry = stackEntries[i];
                if (entry.transform == null) continue;
                if (t < entry.settleEndTime) continue;

                float phase = entry.phaseOffset;
                float swayX = Mathf.Sin(t * windFrequency + phase) * windSwayAngle + secondaryLagPitch;
                float swayZ = Mathf.Cos(t * (windFrequency * 0.85f) + phase * 1.3f) * (windSwayAngle * 0.85f) + secondaryLagRoll;

                entry.transform.localRotation = Quaternion.Euler(swayX, entry.baseYaw, swayZ);
            }
        }

        public void IncreaseCapacity(int amount)
        {
            maxCapacity += amount;
            CheckMaxBadge();
            if (isPlayer) GameEvents.TriggerBackpackChanged(stackEntries.Count, maxCapacity);
        }

        public void SetMaxCapacity(int capacity)
        {
            maxCapacity = capacity;
            CheckMaxBadge();
            if (isPlayer) GameEvents.TriggerBackpackChanged(stackEntries.Count, maxCapacity);
        }
    }
}
