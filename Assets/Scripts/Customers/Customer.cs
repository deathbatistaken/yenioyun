using System;
using UnityEngine;
using UnityEngine.AI;
using TMPro;
using DG.Tweening;
using GardenArcade.Harvesting;

namespace GardenArcade.Customers
{
    public enum CustomerState
    {
        Spawn,
        WalkToQueue,
        WaitInQueue,
        AtRegister,
        Paying,
        Celebrating,
        Leaving,
        Despawn
    }

    /// <summary>
    /// Dayanıklı, durum makinesi (State Machine) mimarisiyle çalışan müşteri yapay zekası.
    /// Akış: Spawn -> WalkToQueue -> WaitInQueue -> AtRegister -> Paying -> Celebrating -> Leaving -> Despawn.
    /// Havuzlamada (pooling) Animator'ı Rebind ile sıfırlar, ilk kare T-pose/A-pose düşmesini önler,
    /// yürüme klibi hızıyla hareket hızını senkronize eder ve Celebrate bitmeden kasadan ayrılmaz.
    /// </summary>
    public class Customer : MonoBehaviour
    {
        [Header("Durum Bilgisi (State Machine)")]
        [SerializeField] private CustomerState currentState = CustomerState.Spawn;
        [SerializeField] private int currentSlotIndex = -1;

        [Header("Sipariş Bilgisi")]
        [SerializeField] private CropType desiredCrop = CropType.PurpleFlower;
        [SerializeField] private int minDemand = 2;
        [SerializeField] private int maxDemand = 4;

        [Header("UI ve Görsel")]
        [SerializeField] private GameObject speechBubble;
        [SerializeField] private TextMeshPro demandText;

        [Header("Hareket ve Yönlendirme")]
        [SerializeField] private float moveSpeed = 2.8f;
        [SerializeField] private float rotationSpeed = 12f;
        [SerializeField] private float stoppingDistance = 0.15f;
        [SerializeField] private float minQueueSeparation = 1.05f;

        private const float MAX_AT_REGISTER_TIMEOUT = 60.0f;
        private const float CELEBRATE_DURATION = 0.65f;
        private const float MAX_LEAVING_TIMEOUT = 8.0f;
        private const float WALK_REFERENCE_SPEED = 2.6f;
        private const float RUN_REFERENCE_SPEED = 4.6f;

        private float stateTimer = 0f;
        private NavMeshAgent agent;
        private Animator animator;
        private Transform visualRoot;
        private GameObject vipHatObj;
        private Camera mainCamera;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int CheerHash = Animator.StringToHash("Cheer");
        private static readonly int IsFarmingHash = Animator.StringToHash("IsFarming");
        private bool animatorParamsCached = false;
        private bool hasSpeedParam = false;
        private bool hasCheerParam = false;
        private bool hasIsFarmingParam = false;

        private int remainingItemsNeeded;
        private bool isOrderComplete = false;
        private bool isVIP = false;

        private Vector3 targetDestination;
        private Vector3 exitPointPos = new Vector3(14.0f, 0f, -4.0f);
        private Vector3 intermediateExitWaypoint = new Vector3(4.2f, 0f, -3.5f);
        private bool hasIntermediateExit = false;
        private bool hasExplicitExitRoute = false;
        private bool isMoving = false;
        private bool isBlockedByQueue = false;
        private float moveStallTimer = 0f;
        private Vector3 lastMoveCheckPos;
        private Vector3 prevFramePos;
        private float smoothedAnimSpeed = 0f;
        private Vector3 initialScale = Vector3.one;
        private Vector3 initialVisualLocalPos = Vector3.zero;
        private Customer blockingCustomerAhead;

        public GameObject SourcePrefab { get; set; }

        public event Action<Customer> OnCustomerFinished;
        public event Action<Customer> OnCustomerDespawned;

        public CustomerState State => currentState;
        public int SlotIndex => currentSlotIndex;
        public bool IsOrderCompleted => isOrderComplete;
        public int RemainingItems => remainingItemsNeeded;
        public CropType DesiredCrop => desiredCrop;
        public bool IsVIP => isVIP;

        private void Awake()
        {
            initialScale = transform.localScale;
            agent = GetComponent<NavMeshAgent>();
            animator = ResolveBestAnimator();
            visualRoot = animator != null && animator.transform != transform
                ? animator.transform
                : transform.Find("VisualRoot");
            if (visualRoot != null)
            {
                initialVisualLocalPos = visualRoot.localPosition;
            }

            mainCamera = Camera.main;
            lastMoveCheckPos = transform.position;
            prevFramePos = transform.position;

            if (agent != null)
            {
                if (!agent.isOnNavMesh)
                {
                    agent.enabled = false;
                }
                else
                {
                    agent.speed = moveSpeed;
                    agent.stoppingDistance = stoppingDistance;
                    agent.avoidancePriority = 50;
                }
            }

            if (speechBubble == null)
            {
                Transform foundBubble = transform.Find("SpeechBubble") ?? transform.Find("SpeechBubble_Anchor");
                if (foundBubble != null) speechBubble = foundBubble.gameObject;
            }
            if (demandText == null && speechBubble != null)
            {
                demandText = speechBubble.GetComponentInChildren<TextMeshPro>();
            }

            ResetAnimatorToIdlePose();
            remainingItemsNeeded = UnityEngine.Random.Range(minDemand, maxDemand + 1);
            UpdateSpeechBubble();
            SetState(CustomerState.Spawn);
        }

        private void OnEnable()
        {
            ResetAnimatorToIdlePose();
        }

        private void OnDisable()
        {
            transform.DOKill();
            if (visualRoot != null) visualRoot.DOKill();
        }

        /// <summary>
        /// Havuzdan (Object Pool) geri alınan müşteriyi tüm durum, görsel ve Animator parametreleriyle sıfırlar.
        /// </summary>
        public void ResetForPool(Vector3 spawnPosition)
        {
            transform.DOKill();
            if (visualRoot != null)
            {
                visualRoot.DOKill();
                visualRoot.localPosition = initialVisualLocalPos;
                visualRoot.localRotation = Quaternion.identity;
            }

            transform.position = new Vector3(spawnPosition.x, 0f, spawnPosition.z);
            transform.rotation = Quaternion.identity;
            transform.localScale = initialScale;

            if (vipHatObj != null)
            {
                vipHatObj.SetActive(false);
            }

            OnCustomerFinished = null;
            OnCustomerDespawned = null;

            isOrderComplete = false;
            isVIP = false;
            isMoving = false;
            isBlockedByQueue = false;
            hasIntermediateExit = false;
            hasExplicitExitRoute = false;
            currentSlotIndex = -1;
            blockingCustomerAhead = null;
            stateTimer = 0f;
            moveStallTimer = 0f;
            smoothedAnimSpeed = 0f;
            lastMoveCheckPos = transform.position;
            prevFramePos = transform.position;

            remainingItemsNeeded = UnityEngine.Random.Range(minDemand, maxDemand + 1);
            if (speechBubble != null) speechBubble.SetActive(true);
            UpdateSpeechBubble();

            ResetAnimatorToIdlePose();
            SetState(CustomerState.Spawn);
        }

        private void CacheAnimatorParams()
        {
            if (animatorParamsCached || animator == null || animator.runtimeAnimatorController == null) return;
            hasSpeedParam = false;
            hasCheerParam = false;
            hasIsFarmingParam = false;
            int count = animator.parameterCount;
            for (int i = 0; i < count; i++)
            {
                AnimatorControllerParameter p = animator.GetParameter(i);
                if (p.nameHash == SpeedHash) hasSpeedParam = true;
                else if (p.nameHash == CheerHash) hasCheerParam = true;
                else if (p.nameHash == IsFarmingHash) hasIsFarmingParam = true;
            }
            animatorParamsCached = true;
        }

        private void ResetAnimatorToIdlePose()
        {
            if (animator == null)
            {
                animator = ResolveBestAnimator();
                animatorParamsCached = false;
            }
            if (animator == null) return;

            animator.enabled = true;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            if (animator.runtimeAnimatorController != null && animator.gameObject.activeInHierarchy)
            {
                CacheAnimatorParams();
                if (hasCheerParam) animator.ResetTrigger(CheerHash);
                if (hasIsFarmingParam) animator.SetBool(IsFarmingHash, false);
                if (hasSpeedParam) animator.SetFloat(SpeedHash, 0f);
                animator.Rebind();
                animator.Update(0f);
            }
        }

        private Animator ResolveBestAnimator()
        {
            Animator[] animators = GetComponentsInChildren<Animator>(true);
            Animator best = null;

            foreach (var anim in animators)
            {
                if (anim == null) continue;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                if (anim.avatar != null && anim.avatar.isValid && anim.runtimeAnimatorController != null)
                {
                    best = anim;
                    break;
                }
                if (best == null && anim.runtimeAnimatorController != null)
                {
                    best = anim;
                }
            }

            foreach (var anim in animators)
            {
                if (anim != null && best != null && anim != best)
                {
                    anim.enabled = false;
                }
            }

            return best != null ? best : GetComponentInChildren<Animator>();
        }

        public void SetupDesiredCrop(CropType crop, int amount)
        {
            desiredCrop = crop;
            remainingItemsNeeded = amount;
            UpdateSpeechBubble();
        }

        public void MakeVIP()
        {
            isVIP = true;
            remainingItemsNeeded = UnityEngine.Random.Range(3, 6);

            if (vipHatObj == null)
            {
                vipHatObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                vipHatObj.name = "VIP_TopHat";
                vipHatObj.transform.SetParent(transform, false);
                vipHatObj.transform.localPosition = new Vector3(0f, 2.05f, 0f);
                vipHatObj.transform.localScale = new Vector3(0.42f, 0.28f, 0.42f);

                var hatRenderer = vipHatObj.GetComponent<Renderer>();
                if (hatRenderer != null)
                {
                    Material m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                    m.color = new Color(1f, 0.82f, 0.12f);
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(1f, 0.82f, 0.12f));
                    hatRenderer.sharedMaterial = m;
                }
                if (vipHatObj.GetComponent<Collider>() != null)
                {
                    Destroy(vipHatObj.GetComponent<Collider>());
                }
            }

            vipHatObj.SetActive(true);
            UpdateSpeechBubble();
        }

        public void SetBlockingCustomerAhead(Customer ahead)
        {
            blockingCustomerAhead = ahead;
        }

        private void SetState(CustomerState newState)
        {
            if (currentState == newState && newState != CustomerState.Spawn) return;

            currentState = newState;
            stateTimer = 0f;

            switch (newState)
            {
                case CustomerState.Spawn:
                    isMoving = false;
                    break;
                case CustomerState.WalkToQueue:
                    break;
                case CustomerState.WaitInQueue:
                    isMoving = false;
                    FaceCounter();
                    break;
                case CustomerState.AtRegister:
                    isMoving = false;
                    FaceCounter();
                    if (speechBubble != null) speechBubble.SetActive(true);
                    UpdateSpeechBubble();
                    break;
                case CustomerState.Paying:
                    isMoving = false;
                    break;
                case CustomerState.Celebrating:
                    isMoving = false;
                    if (speechBubble != null) speechBubble.SetActive(false);
                    TriggerCheerAnimation();
                    break;
                case CustomerState.Leaving:
                    if (speechBubble != null) speechBubble.SetActive(false);
                    StartLeavingMovement();
                    break;
                case CustomerState.Despawn:
                    isMoving = false;
                    OnCustomerDespawned?.Invoke(this);
                    break;
            }
        }

        private void FaceCounter()
        {
            // Tezgah -X yönünde olduğu için bekleyen müşteri sola (-X) bakar
            transform.rotation = Quaternion.LookRotation(Vector3.left, Vector3.up);
        }

        private void Update()
        {
            stateTimer += Time.deltaTime;

            UpdateMovement();
            UpdateAnimation();
            UpdateSpeechBubbleBillboard();
            HandleStateTimeouts();
        }

        private void UpdateMovement()
        {
            if (!isMoving) return;

            // Kuyruktayken öndeki müşteri (veya kasadan ayrılmakta olan önceki müşteri) ile üst üste binmeyi önle
            if (currentState == CustomerState.WalkToQueue && blockingCustomerAhead != null &&
                blockingCustomerAhead.gameObject.activeInHierarchy &&
                blockingCustomerAhead.State != CustomerState.Despawn)
            {
                bool aheadStillInLane = blockingCustomerAhead.State != CustomerState.Leaving ||
                    Vector3.Distance(blockingCustomerAhead.transform.position, targetDestination) < minQueueSeparation;
                float distToAhead = Vector3.Distance(transform.position, blockingCustomerAhead.transform.position);
                if (aheadStillInLane && distToAhead < minQueueSeparation)
                {
                    isBlockedByQueue = true;
                    if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
                    {
                        agent.isStopped = true;
                    }
                    return;
                }
            }
            isBlockedByQueue = false;

            Vector3 currentPos = transform.position;
            Vector3 dest = targetDestination;
            dest.y = 0f;
            currentPos.y = 0f;

            float dist = Vector3.Distance(currentPos, dest);

            bool usedNavMesh = false;
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                agent.SetDestination(dest);
                usedNavMesh = true;
                if (!agent.pathPending && dist <= stoppingDistance + 0.08f && agent.remainingDistance <= stoppingDistance + 0.08f)
                {
                    OnDestinationReached();
                }
            }

            if (!usedNavMesh)
            {
                Vector3 moveDir = (dest - currentPos);
                if (moveDir.sqrMagnitude > 0.0001f)
                {
                    moveDir.Normalize();
                    Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
                }

                Vector3 nextPos = Vector3.MoveTowards(currentPos, dest, moveSpeed * Time.deltaTime);
                nextPos.y = 0f;
                transform.position = nextPos;

                if (Vector3.Distance(nextPos, dest) <= stoppingDistance)
                {
                    transform.position = dest;
                    OnDestinationReached();
                }
            }

            if ((transform.position - lastMoveCheckPos).sqrMagnitude < 0.0001f)
            {
                moveStallTimer += Time.deltaTime;
                if (moveStallTimer >= 2.5f && agent != null && agent.enabled)
                {
                    agent.enabled = false;
                    moveStallTimer = 0f;
                }
            }
            else
            {
                moveStallTimer = 0f;
                lastMoveCheckPos = transform.position;
            }
        }

        private void OnDestinationReached()
        {
            if (currentState == CustomerState.WalkToQueue)
            {
                isMoving = false;
                SetState(currentSlotIndex == 0 ? CustomerState.AtRegister : CustomerState.WaitInQueue);
            }
            else if (currentState == CustomerState.Leaving)
            {
                if (hasIntermediateExit)
                {
                    hasIntermediateExit = false;
                    MoveToInternal(exitPointPos);
                }
                else
                {
                    isMoving = false;
                    SetState(CustomerState.Despawn);
                }
            }
        }

        private void UpdateAnimation()
        {
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            float actualHorizontalSpeed = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(prevFramePos.x, 0f, prevFramePos.z)) / dt;
            prevFramePos = transform.position;

            if (animator == null || animator.runtimeAnimatorController == null || !animator.isActiveAndEnabled) return;

            bool walking = isMoving && !isBlockedByQueue && (currentState == CustomerState.WalkToQueue || currentState == CustomerState.Leaving);
            float targetAnimParam = 0f;
            if (walking)
            {
                // Yürüme klibi hızıyla (0.5 Walk / 1.0 Run) gerçek hareket hızını eşle (kaymayı önle)
                float normalized = Mathf.InverseLerp(0f, RUN_REFERENCE_SPEED, Mathf.Max(actualHorizontalSpeed, WALK_REFERENCE_SPEED * 0.9f));
                targetAnimParam = Mathf.Clamp(normalized, 0.45f, 0.85f);
            }

            smoothedAnimSpeed = Mathf.MoveTowards(smoothedAnimSpeed, targetAnimParam, dt * 8f);
            CacheAnimatorParams();
            if (hasSpeedParam) animator.SetFloat(SpeedHash, smoothedAnimSpeed);
        }

        private void UpdateSpeechBubbleBillboard()
        {
            if (speechBubble != null && speechBubble.activeSelf)
            {
                if (mainCamera == null) mainCamera = Camera.main;
                if (mainCamera != null)
                {
                    speechBubble.transform.rotation = mainCamera.transform.rotation;
                }
            }
        }

        private void HandleStateTimeouts()
        {
            switch (currentState)
            {
                case CustomerState.AtRegister:
                case CustomerState.Paying:
                    if (stateTimer >= MAX_AT_REGISTER_TIMEOUT)
                    {
                        Debug.LogWarning($"[Customer] {name} kasa başında zaman aşımına uğradı ({stateTimer:F1}s). Zorla ayrılmaya geçiriliyor.");
                        ForceCompleteAndLeave();
                    }
                    break;

                case CustomerState.Celebrating:
                    if (stateTimer >= CELEBRATE_DURATION)
                    {
                        // Celebrate bittikten sonra ayrılmayı başlat ve sıradaki müşteri için slotu serbest bırak
                        CompleteCelebrationAndLeave();
                    }
                    break;

                case CustomerState.Leaving:
                    if (stateTimer >= MAX_LEAVING_TIMEOUT)
                    {
                        SetState(CustomerState.Despawn);
                    }
                    break;
            }
        }

        public void AssignToSlot(int slotIndex, Vector3 slotPosition)
        {
            currentSlotIndex = slotIndex;
            MoveToInternal(slotPosition);
            SetState(CustomerState.WalkToQueue);
        }

        private void MoveToInternal(Vector3 destination)
        {
            destination.y = 0f;
            targetDestination = destination;
            isMoving = true;

            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                agent.SetDestination(destination);
            }
        }

        /// <summary>
        /// Kasa veya stoktan ürün teslim alındığında çağrılır.
        /// Sipariş tamamlandığında önce Celebrating durumuna geçer; Celebrate bitince ayrılır.
        /// </summary>
        public bool ReceiveItem()
        {
            if (isOrderComplete || currentState == CustomerState.Celebrating ||
                currentState == CustomerState.Leaving || currentState == CustomerState.Despawn)
            {
                return true;
            }

            stateTimer = 0f;
            SetState(CustomerState.Paying);
            remainingItemsNeeded--;
            UpdateSpeechBubble();

            transform.DOKill();
            transform.localScale = initialScale;
            transform.DOPunchScale(new Vector3(0.14f, -0.14f, 0.14f), 0.16f).SetLink(gameObject);

            if (remainingItemsNeeded <= 0)
            {
                isOrderComplete = true;
                SetState(CustomerState.Celebrating);
                return true;
            }

            return false;
        }

        public void SetExitRoute(Vector3 finalExitPos, Vector3 intermediateWaypoint)
        {
            exitPointPos = finalExitPos;
            intermediateExitWaypoint = intermediateWaypoint;
            hasExplicitExitRoute = true;
        }

        private void TriggerCheerAnimation()
        {
            if (animator != null && animator.runtimeAnimatorController != null && animator.isActiveAndEnabled)
            {
                CacheAnimatorParams();
                if (hasCheerParam)
                {
                    animator.ResetTrigger(CheerHash);
                    animator.SetTrigger(CheerHash);
                }
            }

            // Kök transformu değil yalnızca görseli zıplat (kök XZ hareketiyle çakışmaz ve ayak Y=0'da kalır)
            if (visualRoot != null)
            {
                visualRoot.DOKill();
                visualRoot.localPosition = initialVisualLocalPos;
                Sequence hop = DOTween.Sequence();
                hop.SetLink(gameObject);
                hop.Append(visualRoot.DOLocalMoveY(initialVisualLocalPos.y + 0.35f, 0.18f).SetEase(Ease.OutQuad));
                hop.Append(visualRoot.DOLocalMoveY(initialVisualLocalPos.y, 0.20f).SetEase(Ease.InQuad));
            }
        }

        private void CompleteCelebrationAndLeave()
        {
            if (visualRoot != null)
            {
                visualRoot.DOKill();
                visualRoot.localPosition = initialVisualLocalPos;
            }

            if (hasExplicitExitRoute)
            {
                hasIntermediateExit = true;
                MoveToInternal(intermediateExitWaypoint);
            }
            else
            {
                hasIntermediateExit = false;
                MoveToInternal(exitPointPos);
            }

            SetState(CustomerState.Leaving);
            OnCustomerFinished?.Invoke(this);
        }

        public void StartLeaving(Vector3 finalExitPos, Vector3? intermediateWaypoint = null)
        {
            if (currentState == CustomerState.Leaving || currentState == CustomerState.Despawn) return;

            exitPointPos = finalExitPos;
            hasExplicitExitRoute = true;

            if (intermediateWaypoint.HasValue)
            {
                hasIntermediateExit = true;
                intermediateExitWaypoint = intermediateWaypoint.Value;
                MoveToInternal(intermediateExitWaypoint);
            }
            else
            {
                hasIntermediateExit = false;
                MoveToInternal(exitPointPos);
            }

            SetState(CustomerState.Leaving);
        }

        private void StartLeavingMovement()
        {
            if (!isMoving)
            {
                if (hasIntermediateExit)
                {
                    MoveToInternal(intermediateExitWaypoint);
                }
                else
                {
                    MoveToInternal(exitPointPos);
                }
            }
        }

        public void ForceCompleteAndLeave()
        {
            if (currentState == CustomerState.Leaving || currentState == CustomerState.Despawn) return;

            isOrderComplete = true;
            CompleteCelebrationAndLeave();
        }

        private void UpdateSpeechBubble()
        {
            if (demandText != null)
            {
                string label = desiredCrop switch
                {
                    CropType.PurpleFlower => "Mor",
                    CropType.RedRose => "Gül",
                    CropType.Sunflower => "Ayçiçek",
                    CropType.Strawberry => "Çilek",
                    CropType.HoneyJar => "Bal",
                    _ => "Mor"
                };
                demandText.text = isVIP ? $"[VIP] {label} x{remainingItemsNeeded}" : $"{label} x{remainingItemsNeeded}";
                demandText.color = isVIP ? new Color(1f, 0.88f, 0.2f) : Color.white;
            }
        }
    }
}
