using UnityEngine;
using GardenArcade.Harvesting;
using GardenArcade.Counter;
using GardenArcade.Core;

namespace GardenArcade.Player
{
    /// <summary>
    /// Kiralanan yardımcı işçi yapay zekası (Worker AI).
    /// UnlockZone ile aktif edildiğinde otomatik olarak en yakın olgunlaşmış çiçek buketi bulur,
    /// yanına gidip hasat eder, sırtındaki sepete doldurur.
    /// Taşıma limitine ulaştığında satış tezgahına gidip ürünleri teslim eder ve kesintisiz döngüye devam eder.
    /// </summary>
    [RequireComponent(typeof(ItemStacker))]
    public class WorkerAI : MonoBehaviour
    {
        [Header("İşçi Taşıma Limiti ve Hızı")]
        [SerializeField] private float speed = 4.8f;
        [SerializeField] private int maxCarryLimit = 8;
        [SerializeField] private CheckoutCounter targetCounter;

        [Header("Debug")]
        [SerializeField] private bool showDebugLog = true;

        private ItemStacker stacker;
        private Animator animator;
        private ProceduralBodyAnimator proceduralAnimator;
        private HarvestableBush currentTargetBush;
        private bool isDelivering = false;
        private float unloadTimer = 0f;
        private bool isCurrentlyMoving = false;
        private float searchTimer = 0f;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsCarryingHash = Animator.StringToHash("IsCarrying");

        public int CarryLimit => maxCarryLimit;

        private void Awake()
        {
            EnsureComponents();
        }

        private void OnEnable()
        {
            EnsureComponents();
            GameEvents.OnStatChanged += HandleStatChanged;
            if (showDebugLog)
            {
                Debug.Log($"<color=cyan>[WorkerAI] {name} aktifleşti ve göreve hazır!</color>");
            }
        }

        private void OnDisable()
        {
            GameEvents.OnStatChanged -= HandleStatChanged;
        }

        private void Start()
        {
            EnsureComponents();
            if (PlayerStatsRuntime.Instance != null)
            {
                speed = PlayerStatsRuntime.Instance.WorkerSpeed;
                maxCarryLimit = PlayerStatsRuntime.Instance.WorkerCapacity;
            }
        }

        private void HandleStatChanged(string statName, float value)
        {
            if (statName == "WorkerSpeed")
            {
                speed = value;
            }
            else if (statName == "WorkerCapacity")
            {
                maxCarryLimit = Mathf.RoundToInt(value);
            }
        }

        private void EnsureComponents()
        {
            if (stacker == null) stacker = GetComponent<ItemStacker>();
            if (animator == null)
            {
                Animator[] anims = GetComponentsInChildren<Animator>(true);
                foreach (var a in anims)
                {
                    if (a != null && a.avatar != null && a.runtimeAnimatorController != null) { animator = a; break; }
                }
                if (animator == null) animator = GetComponentInChildren<Animator>();
            }
            if (animator != null) animator.applyRootMotion = false;
            if (proceduralAnimator == null) proceduralAnimator = GetComponentInChildren<ProceduralBodyAnimator>();
            if (targetCounter == null) targetCounter = Object.FindAnyObjectByType<CheckoutCounter>();
        }

        private void Update()
        {
            EnsureComponents();
            isCurrentlyMoving = false;

            if (stacker == null) return;

            // Limit dolduğunda veya teslimattayken hala ürün varken teslimata devam et
            if (stacker.CurrentCount >= maxCarryLimit || (isDelivering && stacker.CurrentCount > 0))
            {
                DeliverToCounter();
            }
            else
            {
                isDelivering = false;
                HarvestCrops();
            }

            if (animator != null && animator.runtimeAnimatorController != null && animator.isActiveAndEnabled)
            {
                animator.SetFloat(SpeedHash, isCurrentlyMoving ? 0.85f : 0f);
                animator.SetBool(IsCarryingHash, stacker.CurrentCount > 0);
            }

            if (proceduralAnimator != null)
            {
                proceduralAnimator.SetSpeed(isCurrentlyMoving ? 0.85f : 0f);
                proceduralAnimator.SetCarrying(stacker.CurrentCount > 0);
            }
        }

        private void HarvestCrops()
        {
            searchTimer += Time.deltaTime;
            if (currentTargetBush == null || !currentTargetBush.gameObject.activeInHierarchy || currentTargetBush.IsHarvested)
            {
                if (searchTimer >= 0.25f)
                {
                    searchTimer = 0f;
                    FindNearestBush();
                }
            }

            if (currentTargetBush != null)
            {
                MoveTowards(currentTargetBush.transform.position);

                float dist = Vector3.Distance(transform.position, currentTargetBush.transform.position);
                if (dist < 1.6f)
                {
                    if (showDebugLog)
                    {
                        Debug.Log($"<color=yellow>[WorkerAI] {name} hasat etti: {currentTargetBush.name} (Sırt: {stacker.CurrentCount + 1}/{maxCarryLimit})</color>");
                    }

                    currentTargetBush.Harvest(stacker);
                    currentTargetBush = null;
                }
            }
        }

        private void DeliverToCounter()
        {
            isDelivering = true;

            if (targetCounter == null)
            {
                targetCounter = Object.FindAnyObjectByType<CheckoutCounter>();
                if (targetCounter == null) return;
            }

            MoveTowards(targetCounter.transform.position);

            float dist = Vector3.Distance(transform.position, targetCounter.transform.position);
            // Tezgaha vardığında sırtındaki ürünleri doğrudan tezgaha boşalt
            if (dist < 2.5f)
            {
                unloadTimer += Time.deltaTime;
                if (unloadTimer >= 0.08f)
                {
                    unloadTimer = 0f;
                    targetCounter.TryUnloadFrom(stacker);

                    // Sırtı tamamen boşaldıysa anında tarlaya geri dön
                    if (stacker.CurrentCount == 0)
                    {
                        isDelivering = false;
                        if (showDebugLog)
                        {
                            Debug.Log($"<color=green>[WorkerAI] {name} tüm ürünleri teslim etti, tarlaya dönüyor.</color>");
                        }
                    }
                }
            }
        }

        private void FindNearestBush()
        {
            HarvestableBush[] allBushes = Object.FindObjectsByType<HarvestableBush>(FindObjectsInactive.Exclude);
            float closestDist = Mathf.Infinity;
            HarvestableBush closest = null;

            foreach (var bush in allBushes)
            {
                if (bush == null || !bush.gameObject.activeInHierarchy || bush.IsHarvested) continue;
                float d = Vector3.Distance(transform.position, bush.transform.position);
                if (d < closestDist)
                {
                    closestDist = d;
                    closest = bush;
                }
            }

            currentTargetBush = closest;
        }

        private void MoveTowards(Vector3 target)
        {
            isCurrentlyMoving = true;
            target.y = transform.position.y;
            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);

            Vector3 look = target - transform.position;
            look.y = 0;
            if (look.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 12f * Time.deltaTime);
            }
        }

        public void UpgradeSpeed(float amount)
        {
            speed += amount;
        }

        public void SetSpeed(float newSpeed)
        {
            speed = Mathf.Max(0.5f, newSpeed);
        }
    }
}
