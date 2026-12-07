using UnityEngine;
using GardenArcade.UI;

namespace GardenArcade.Player
{
    public enum FarmFlowState
    {
        Idle = 0,
        FarmStart = 1,
        FarmLoop = 2,
        FarmEnd = 3
    }

    public enum PlayerActivityMode
    {
        Idle = 0,
        Moving = 1,
        Farming = 2,
        Selling = 3
    }

    /// <summary>
    /// Oyuncunun hasat (farm) animasyon ve eylem akışını tek bir açık durum makinesiyle yöneten sınıf:
    /// Idle -> FarmStart -> FarmLoop -> FarmEnd -> Idle.
    /// Aynı anda yalnızca bir farm state'i aktiftir; tüm Animator ve alet geçişleri tek noktadan tetiklenir.
    /// </summary>
    [DefaultExecutionOrder(-5)]
    public class PlayerActionStateMachine : MonoBehaviour
    {
        [Header("Farm State Süreleri")]
        [SerializeField] private float farmStartDuration = 0.08f;
        [SerializeField] private float farmEndDuration = 0.14f;
        [SerializeField] private float idleGraceWindow = 0.18f;

        private static readonly int IsFarmingHash = Animator.StringToHash("IsFarming");
        private static readonly int FarmStateHash = Animator.StringToHash("FarmState");

        private Animator animator;
        private HumanoidToolGrip toolGrip;
        private ProceduralBodyAnimator proceduralAnimator;

        private FarmFlowState currentFarmState = FarmFlowState.Idle;
        private PlayerActivityMode currentActivityMode = PlayerActivityMode.Idle;

        private float stateElapsed = 0f;
        private float lastFarmDemandTime = -10f;
        private bool hasFarmDemand = false;
        private bool isSellingBlocked = false;
        private bool lastAnimatorIsFarming = false;

        public FarmFlowState CurrentFarmState => currentFarmState;
        public PlayerActivityMode CurrentActivityMode => currentActivityMode;
        public bool IsFarmingActive => currentFarmState == FarmFlowState.FarmStart || currentFarmState == FarmFlowState.FarmLoop;

        private void Awake()
        {
            ResolveReferences();
        }

        private void Start()
        {
            ResolveReferences();
            ApplyAnimatorState(false, FarmFlowState.Idle, force: true);
        }

        private void OnDisable()
        {
            hasFarmDemand = false;
            isSellingBlocked = false;
            TransitionTo(FarmFlowState.Idle);
        }

        private void ResolveReferences()
        {
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                Animator[] anims = GetComponentsInChildren<Animator>(true);
                foreach (var a in anims)
                {
                    if (a != null && a.avatar != null && a.runtimeAnimatorController != null)
                    {
                        animator = a;
                        break;
                    }
                }
                if (animator == null) animator = GetComponentInChildren<Animator>();
            }

            if (animator != null)
            {
                animator.applyRootMotion = false;
            }

            if (toolGrip == null) toolGrip = GetComponent<HumanoidToolGrip>() ?? GetComponentInChildren<HumanoidToolGrip>();
            if (proceduralAnimator == null) proceduralAnimator = GetComponent<ProceduralBodyAnimator>() ?? GetComponentInChildren<ProceduralBodyAnimator>();
        }

        /// <summary>
        /// Satış tezgahına ürün bırakılırken farm/satış çakışmasını önlemek için kullanılır.
        /// </summary>
        public void SetSellingState(bool selling)
        {
            isSellingBlocked = selling;
            if (selling && IsFarmingActive)
            {
                hasFarmDemand = false;
                TransitionTo(FarmFlowState.FarmEnd);
            }
        }

        /// <summary>
        /// HarvestSystem tarafından menzilde biçilecek çalı algılandığında çağrılır.
        /// Animator trigger spam'ı yapmadan tekil state machine üzerinden geçişi yönetir.
        /// </summary>
        public void NotifyFarmTargetInRange(bool targetInRange)
        {
            if (ShopPanelUI.Instance != null && ShopPanelUI.Instance.IsOpen)
            {
                targetInRange = false;
            }

            if (isSellingBlocked)
            {
                targetInRange = false;
            }

            if (targetInRange)
            {
                hasFarmDemand = true;
                lastFarmDemandTime = Time.time;

                if (currentFarmState == FarmFlowState.Idle || currentFarmState == FarmFlowState.FarmEnd)
                {
                    TransitionTo(FarmFlowState.FarmStart);
                }
            }
            else
            {
                hasFarmDemand = false;
            }
        }

        /// <summary>
        /// Her tekil çiçek biçme darbesinde eldeki aletin savurma hissiyatını tetikler.
        /// </summary>
        public void NotifyHarvestSwing()
        {
            if (currentFarmState == FarmFlowState.Idle || currentFarmState == FarmFlowState.FarmEnd)
            {
                TransitionTo(FarmFlowState.FarmStart);
            }

            lastFarmDemandTime = Time.time;
            hasFarmDemand = true;

            if (toolGrip != null)
            {
                toolGrip.TriggerSlash();
            }

            if (proceduralAnimator != null)
            {
                proceduralAnimator.TriggerSlash();
            }
        }

        private void Update()
        {
            stateElapsed += Time.deltaTime;

            bool blocked = (ShopPanelUI.Instance != null && ShopPanelUI.Instance.IsOpen) || isSellingBlocked;
            if (blocked)
            {
                hasFarmDemand = false;
            }

            bool demandStillValid = hasFarmDemand || (Time.time - lastFarmDemandTime <= idleGraceWindow);

            switch (currentFarmState)
            {
                case FarmFlowState.Idle:
                    if (!blocked && hasFarmDemand)
                    {
                        TransitionTo(FarmFlowState.FarmStart);
                    }
                    break;

                case FarmFlowState.FarmStart:
                    if (blocked || !demandStillValid)
                    {
                        TransitionTo(FarmFlowState.FarmEnd);
                    }
                    else if (stateElapsed >= farmStartDuration)
                    {
                        TransitionTo(FarmFlowState.FarmLoop);
                    }
                    break;

                case FarmFlowState.FarmLoop:
                    if (blocked || !demandStillValid)
                    {
                        TransitionTo(FarmFlowState.FarmEnd);
                    }
                    break;

                case FarmFlowState.FarmEnd:
                    if (!blocked && hasFarmDemand)
                    {
                        TransitionTo(FarmFlowState.FarmStart);
                    }
                    else if (stateElapsed >= farmEndDuration)
                    {
                        TransitionTo(FarmFlowState.Idle);
                    }
                    break;
            }

            UpdateActivityMode();
        }

        private void TransitionTo(FarmFlowState nextState)
        {
            if (currentFarmState == nextState) return;

            currentFarmState = nextState;
            stateElapsed = 0f;

            bool farmingAnimActive = nextState == FarmFlowState.FarmStart || nextState == FarmFlowState.FarmLoop;
            ApplyAnimatorState(farmingAnimActive, nextState, force: false);
        }

        private void ApplyAnimatorState(bool farmingAnimActive, FarmFlowState state, bool force)
        {
            if (animator == null) ResolveReferences();
            if (animator == null || animator.runtimeAnimatorController == null || !animator.isActiveAndEnabled)
                return;

            if (force || lastAnimatorIsFarming != farmingAnimActive)
            {
                lastAnimatorIsFarming = farmingAnimActive;
                animator.SetBool(IsFarmingHash, farmingAnimActive);
            }

            animator.SetInteger(FarmStateHash, (int)state);
        }

        private void UpdateActivityMode()
        {
            if (isSellingBlocked)
            {
                currentActivityMode = PlayerActivityMode.Selling;
            }
            else if (IsFarmingActive)
            {
                currentActivityMode = PlayerActivityMode.Farming;
            }
            else
            {
                PlayerController pc = GetComponent<PlayerController>();
                bool moving = pc != null && pc.MovementDirection.sqrMagnitude > 0.01f;
                currentActivityMode = moving ? PlayerActivityMode.Moving : PlayerActivityMode.Idle;
            }
        }
    }
}

