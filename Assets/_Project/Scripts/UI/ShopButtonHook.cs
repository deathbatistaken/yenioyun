using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;
using GardenArcade.Core;
using GardenArcade.Player;
using GardenArcade.Data;

namespace GardenArcade.UI
{
    /// <summary>
    /// HUD üzerindeki Upgrade/Market butonunun tek giriş noktası üzerinden (UpgradeScreenController.Open)
    /// çalışmasını ve yeterli para olduğunda küçük bildirim noktası + nabız (pulse) göstermesini sağlar.
    /// Ekranı asla kendiliğinden açmaz.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class ShopButtonHook : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private GameObject notificationBadge;
        [SerializeField] private Outline buttonOutline;

        private Button button;
        private Vector3 initialScale;
        private Tween pulseTween;

        private void Awake()
        {
            button = GetComponent<Button>();
            initialScale = transform.localScale;

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(OnUpgradeHudButtonClicked);

            EnsureInputInfrastructure();
            EnsureNotificationBadge();
        }

        private void Start()
        {
            EnsureInputInfrastructure();
            EnsureNotificationBadge();
            RefreshNotificationState();
        }

        private void OnEnable()
        {
            GameEvents.OnMoneyChanged += HandleEconomyChanged;
            GameEvents.OnStatChanged += HandleStatChanged;
            ToolEquipmentController.OnToolUnlocked += HandleToolUnlocked;
        }

        private void OnDisable()
        {
            GameEvents.OnMoneyChanged -= HandleEconomyChanged;
            GameEvents.OnStatChanged -= HandleStatChanged;
            ToolEquipmentController.OnToolUnlocked -= HandleToolUnlocked;
            StopPulse();
        }

        private void HandleEconomyChanged(int _) => RefreshNotificationState();
        private void HandleStatChanged(string _, float __) => RefreshNotificationState();
        private void HandleToolUnlocked(ToolDefinitionSO _) => RefreshNotificationState();

        private void EnsureInputInfrastructure()
        {
            if (EventSystem.current == null && Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem_Auto");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            Canvas parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas != null && parentCanvas.GetComponent<GraphicRaycaster>() == null)
            {
                parentCanvas.gameObject.AddComponent<GraphicRaycaster>();
            }
        }

        private void EnsureNotificationBadge()
        {
            if (notificationBadge == null)
            {
                Transform existing = transform.Find("Notification_Dot");
                if (existing != null)
                {
                    notificationBadge = existing.gameObject;
                }
                else
                {
                    GameObject dotObj = new GameObject("Notification_Dot");
                    dotObj.transform.SetParent(transform, false);
                    RectTransform dotRect = dotObj.AddComponent<RectTransform>();
                    dotRect.anchorMin = new Vector2(1f, 1f);
                    dotRect.anchorMax = new Vector2(1f, 1f);
                    dotRect.pivot = new Vector2(0.5f, 0.5f);
                    dotRect.anchoredPosition = new Vector2(-12f, -12f);
                    dotRect.sizeDelta = new Vector2(26f, 26f);

                    Image dotImg = dotObj.AddComponent<Image>();
                    dotImg.sprite = UISpriteUtility.GetCircleSprite(64);
                    dotImg.color = new Color(0.98f, 0.22f, 0.20f, 1f);
                    dotImg.raycastTarget = false;

                    Outline dotOutline = dotObj.AddComponent<Outline>();
                    dotOutline.effectColor = Color.white;
                    dotOutline.effectDistance = new Vector2(2f, -2f);

                    notificationBadge = dotObj;
                }
            }

            if (buttonOutline == null)
            {
                buttonOutline = GetComponent<Outline>();
                if (buttonOutline == null)
                {
                    buttonOutline = gameObject.AddComponent<Outline>();
                    buttonOutline.effectColor = new Color(1f, 0.92f, 0.45f, 0.75f);
                    buttonOutline.effectDistance = new Vector2(2.5f, -2.5f);
                }
            }
        }

        public void RefreshNotificationState()
        {
            bool hasAffordable = UpgradeScreenController.HasAffordableUpgrade();

            if (notificationBadge != null)
            {
                notificationBadge.SetActive(hasAffordable);
            }

            if (hasAffordable)
            {
                StartPulse();
            }
            else
            {
                StopPulse();
            }
        }

        private void StartPulse()
        {
            if (pulseTween != null && pulseTween.IsActive()) return;

            pulseTween = transform.DOScale(initialScale * 1.05f, 0.55f)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true);

            if (notificationBadge != null)
            {
                notificationBadge.transform.DOKill();
                notificationBadge.transform.localScale = Vector3.one;
                notificationBadge.transform.DOScale(Vector3.one * 1.22f, 0.55f)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine)
                    .SetUpdate(true);
            }
        }

        private void StopPulse()
        {
            if (pulseTween != null)
            {
                pulseTween.Kill();
                pulseTween = null;
            }
            transform.localScale = initialScale;
            if (notificationBadge != null)
            {
                notificationBadge.transform.DOKill();
                notificationBadge.transform.localScale = Vector3.one;
            }
        }

        private void OnUpgradeHudButtonClicked()
        {
            if (UpgradeScreenController.Instance != null)
            {
                UpgradeScreenController.Instance.Toggle();
            }
            else
            {
                UpgradeScreenController ctrl = Object.FindAnyObjectByType<UpgradeScreenController>(FindObjectsInactive.Include);
                if (ctrl != null)
                {
                    ctrl.Toggle();
                }
                else
                {
                    ShopPanelUI found = Object.FindAnyObjectByType<ShopPanelUI>(FindObjectsInactive.Include);
                    if (found != null) found.OpenFromController(ShopTab.Upgrades);
                }
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            transform.DOScale(initialScale * 0.92f, 0.08f).SetUpdate(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            transform.DOScale(initialScale, 0.12f).SetEase(Ease.OutBack).SetUpdate(true);
        }
    }
}
