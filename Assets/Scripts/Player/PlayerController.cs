using UnityEngine;
using GardenArcade.UI;
using GardenArcade.Core;

namespace GardenArcade.Player
{
    /// <summary>
    /// Mobil yüzen dinamik joystick ve oyuncu hareket kontrolcüsü.
    /// Hem mobil dokunmatik ekranı (Touch) hem de Unity Editör fare tıklamasını (Mouse) destekler.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Hareket Ayarları")]
        [SerializeField] private float moveSpeed = 6.5f;
        [SerializeField] private float rotationSpeed = 16f;
        [SerializeField] private float gravity = 15f;

        [Header("Dinamik Joystick UI Referansları")]
        [SerializeField] private RectTransform joystickBackground;
        [SerializeField] private RectTransform joystickHandle;
        [SerializeField] private CanvasGroup joystickCanvasGroup;

        [Header("Animasyon ve Görsel")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Animator animator;
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsCarryingHash = Animator.StringToHash("IsCarrying");

        private CharacterController characterController;
        private ItemStacker itemStacker;
        private Vector2 touchStartPos;
        private Vector2 inputVector;
        private bool isTouching = false;
        private float joystickRadius;

        private float walkCycleTimer = 0f;
        private Vector3 initialVisualPos;
        private Quaternion initialVisualRot;
        private Vector3 initialVisualScale;

        public Vector3 MovementDirection { get; private set; }

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            itemStacker = GetComponent<ItemStacker>() ?? GetComponentInParent<ItemStacker>();

            if (visualRoot == null)
            {
                Transform foundVisual = transform.Find("VisualRoot");
                visualRoot = foundVisual != null ? foundVisual : transform;
            }

            if (animator == null || animator.runtimeAnimatorController == null)
            {
                animator = ResolveValidAnimator();
            }

            if (animator != null)
            {
                animator.applyRootMotion = false;
            }

            if (visualRoot != null && visualRoot != transform)
            {
                initialVisualPos = visualRoot.localPosition;
                initialVisualRot = visualRoot.localRotation;
                initialVisualScale = visualRoot.localScale;
            }
            else
            {
                initialVisualScale = Vector3.one;
            }

            if (joystickBackground != null)
            {
                joystickRadius = joystickBackground.sizeDelta.x * 0.5f;
                HideJoystick();
            }
        }

        private Animator ResolveValidAnimator()
        {
            Animator[] anims = GetComponentsInChildren<Animator>(true);
            foreach (var a in anims)
            {
                if (a != null && a.avatar != null && a.runtimeAnimatorController != null) return a;
            }
            foreach (var a in anims)
            {
                if (a != null && a.runtimeAnimatorController != null) return a;
            }
            return GetComponentInChildren<Animator>();
        }

        private void Start()
        {
            if (PlayerStatsRuntime.Instance != null)
            {
                moveSpeed = PlayerStatsRuntime.Instance.MoveSpeed;
            }
        }

        private void OnEnable()
        {
            GameEvents.OnStatChanged += HandleStatChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnStatChanged -= HandleStatChanged;
        }

        private void HandleStatChanged(string statName, float value)
        {
            if (statName == "MoveSpeed")
            {
                moveSpeed = value;
            }
        }

        private void Update()
        {
            ProcessInput();
            ExecuteMovement();
        }

        private void ProcessInput()
        {
            // Market veya geliştirme modalı açıkken oyuncunun arka planda yürümesini engelle
            if (ShopPanelUI.Instance != null && ShopPanelUI.Instance.IsOpen)
            {
                inputVector = Vector2.zero;
                if (isTouching)
                {
                    isTouching = false;
                    HideJoystick();
                }
                return;
            }

            // Mobil Dokunmatik veya Editör Fare Girdisi
            if (Input.GetMouseButtonDown(0))
            {
                // UI Butonlarına veya panellere tıklandığında joystick'in dokunuşu yutmasını engelle
                if (UnityEngine.EventSystems.EventSystem.current != null)
                {
                    if (Input.touchCount > 0)
                    {
                        if (UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId))
                            return;
                    }
                    else if (UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                    {
                        return;
                    }
                }

                isTouching = true;
                touchStartPos = Input.mousePosition;

                if (joystickBackground != null)
                {
                    joystickBackground.position = touchStartPos;
                    joystickHandle.anchoredPosition = Vector2.zero;
                    ShowJoystick();
                }
            }
            else if (Input.GetMouseButton(0) && isTouching)
            {
                Vector2 currentPos = (Vector2)Input.mousePosition;
                Vector2 offset = currentPos - touchStartPos;

                if (joystickBackground != null)
                {
                    inputVector = Vector2.ClampMagnitude(offset, joystickRadius) / joystickRadius;
                    joystickHandle.anchoredPosition = inputVector * joystickRadius;
                }
                else
                {
                    inputVector = offset.normalized;
                }
            }
            else if (Input.GetMouseButtonUp(0))
            {
                isTouching = false;
                inputVector = Vector2.zero;
                HideJoystick();
            }

            // Klavye girdisi desteği (Editörde kolay test için WASD)
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            if (h != 0 || v != 0)
            {
                inputVector = new Vector2(h, v).normalized;
            }
        }

        private void ExecuteMovement()
        {
            // Kamera açısına göre yatay eksende kamera-yönelimli hareket hesapla
            Vector3 camForward = Vector3.forward;
            Vector3 camRight = Vector3.right;
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                camForward = mainCam.transform.forward;
                camForward.y = 0f;
                camForward.Normalize();

                camRight = mainCam.transform.right;
                camRight.y = 0f;
                camRight.Normalize();
            }

            Vector3 targetDir = (camRight * inputVector.x + camForward * inputVector.y);
            MovementDirection = targetDir;

            if (animator == null || animator.runtimeAnimatorController == null)
            {
                animator = ResolveValidAnimator();
            }

            if (animator != null)
            {
                animator.applyRootMotion = false;
            }

            bool isMoving = targetDir.sqrMagnitude > 0.01f;
            bool hasAnimator = animator != null && animator.runtimeAnimatorController != null && animator.isActiveAndEnabled;
            Vector3 horizontalMove = Vector3.zero;

            if (isMoving)
            {
                // Yön rotasyonu (Yumuşak slerp)
                Quaternion targetRot = Quaternion.LookRotation(targetDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);

                horizontalMove = targetDir * moveSpeed;

                if (hasAnimator)
                {
                    animator.SetFloat(SpeedHash, Mathf.Clamp01(targetDir.magnitude));
                    if (itemStacker != null)
                    {
                        animator.SetBool(IsCarryingHash, itemStacker.CurrentCount > 0);
                    }
                }
                else if (visualRoot != null && visualRoot != transform)
                {
                    walkCycleTimer += Time.deltaTime * 14f;
                    float bobY = Mathf.Abs(Mathf.Sin(walkCycleTimer)) * 0.12f;
                    float rollZ = Mathf.Sin(walkCycleTimer * 0.5f) * 6.5f;
                    float pitchX = 8f;
                    visualRoot.localPosition = initialVisualPos + new Vector3(0f, bobY, 0f);
                    visualRoot.localRotation = Quaternion.Euler(pitchX, 0f, rollZ);
                    float squash = Mathf.Sin(walkCycleTimer);
                    visualRoot.localScale = new Vector3(
                        initialVisualScale.x * (1f + squash * 0.04f),
                        initialVisualScale.y * (1f - squash * 0.06f),
                        initialVisualScale.z * (1f + squash * 0.04f)
                    );
                }
            }
            else
            {
                if (hasAnimator)
                {
                    animator.SetFloat(SpeedHash, 0f);
                    if (itemStacker != null)
                    {
                        animator.SetBool(IsCarryingHash, itemStacker.CurrentCount > 0);
                    }
                }
                else if (visualRoot != null && visualRoot != transform)
                {
                    float breath = Mathf.Sin(Time.time * 3f) * 0.025f;
                    visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, initialVisualPos + new Vector3(0f, breath, 0f), Time.deltaTime * 8f);
                    visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, initialVisualRot, Time.deltaTime * 8f);
                    visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, initialVisualScale + new Vector3(breath * 0.5f, -breath, breath * 0.5f), Time.deltaTime * 8f);
                }
            }

            // Yatay hareket ve yerçekimini tek CharacterController.Move çağrısında birleştir (mikro zıplamayı önler)
            Vector3 finalMotion = horizontalMove + (Vector3.down * gravity);
            characterController.Move(finalMotion * Time.deltaTime);
        }

        private void ShowJoystick()
        {
            if (joystickCanvasGroup != null) joystickCanvasGroup.alpha = 1f;
        }

        private void HideJoystick()
        {
            if (joystickCanvasGroup != null) joystickCanvasGroup.alpha = 0f;
        }

        public void UpgradeSpeed(float amount)
        {
            moveSpeed += amount;
        }

        public void SetSpeed(float newSpeed)
        {
            moveSpeed = newSpeed;
        }
    }
}
