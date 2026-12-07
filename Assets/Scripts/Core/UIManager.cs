using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using GardenArcade.Player;
using GardenArcade.UI;

namespace GardenArcade.Core
{
    /// <summary>
    /// Profesyonel responsive HUD ve oyun içi kullanıcı deneyimi (UI/UX) yöneticisi.
    /// Kırpılmayan K/M formatlı count-up para göstergesi, renk geçişli sırt çantası doluluk barı,
    /// animasyonlu görev bildirimleri ve toast bildirimleri sunar.
    /// Event-Driven mimari ile manager'ları Update'te yoklamaz.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("UI Metinleri")]
        [SerializeField] private TextMeshProUGUI moneyText;
        [SerializeField] private TextMeshProUGUI stackCountText;
        [SerializeField] private TextMeshProUGUI milestoneText;

        [Header("Doluluk Barı")]
        [SerializeField] private Image stackFillBar;

        [Header("Görev Tamamlandı Pop-up")]
        [SerializeField] private GameObject questCelebrationPanel;
        [SerializeField] private TextMeshProUGUI celebrationTitleText;

        [Header("Toast Bildirimi")]
        [SerializeField] private TextMeshProUGUI toastText;
        [SerializeField] private CanvasGroup toastGroup;

        [Header("Referanslar")]
        [SerializeField] private ItemStacker playerStacker;

        private int lastDisplayedMoney = 0;
        private int lastStackCount = -1;
        private Tweener moneyCounterTween;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else { Destroy(gameObject); return; }

            // Doluluk barında sprite yoksa Image.Type.Filled bozulmasını önlemek için yuvarlak köşeli sprite ata
            if (stackFillBar != null && stackFillBar.sprite == null)
            {
                stackFillBar.sprite = UISpriteUtility.GetRoundedRectSprite(32, 6);
            }

            if (questCelebrationPanel != null) questCelebrationPanel.SetActive(false);
            if (toastGroup != null) toastGroup.alpha = 0f;
        }

        private void Start()
        {
            if (playerStacker == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) playerStacker = player.GetComponent<ItemStacker>();
            }

            if (EconomyManager.Instance != null)
            {
                UpdateMoneyDisplay(EconomyManager.Instance.CurrentMoney, false);
            }
        }

        private void OnEnable()
        {
            GameEvents.OnMoneyChanged += HandleMoneyChanged;
            GameEvents.OnBackpackChanged += HandleBackpackChanged;
            GameEvents.OnQuestProgressUpdated += HandleQuestProgressUpdated;
        }

        private void OnDisable()
        {
            GameEvents.OnMoneyChanged -= HandleMoneyChanged;
            GameEvents.OnBackpackChanged -= HandleBackpackChanged;
            GameEvents.OnQuestProgressUpdated -= HandleQuestProgressUpdated;
        }

        private void HandleMoneyChanged(int totalMoney)
        {
            UpdateMoneyDisplay(totalMoney, true);
        }

        private void HandleBackpackChanged(int current, int maxCap)
        {
            UpdateStackDisplayDirect(current, maxCap);
        }

        private void HandleQuestProgressUpdated(string title, int current, int target)
        {
            UpdateMilestone($"HEDEF: {title} ({current}/{target})");
        }

        public void UpdateMoneyDisplay(int currentMoney, bool animate = true)
        {
            if (moneyText == null) return;

            if (!animate)
            {
                lastDisplayedMoney = currentMoney;
                moneyText.text = NumberFormatter.FormatCash(currentMoney);
                return;
            }

            if (moneyCounterTween != null && moneyCounterTween.IsActive()) moneyCounterTween.Kill();

            int startVal = lastDisplayedMoney;
            moneyCounterTween = DOVirtual.Float(startVal, currentMoney, 0.35f, v =>
            {
                lastDisplayedMoney = Mathf.RoundToInt(v);
                moneyText.text = NumberFormatter.FormatCash(lastDisplayedMoney);
            });

            moneyText.transform.DOKill();
            moneyText.transform.localScale = Vector3.one;
            moneyText.transform.DOPunchScale(Vector3.one * 0.20f, 0.16f);
        }

        public void UpdateStackDisplayDirect(int current, int cap)
        {
            cap = Mathf.Max(1, cap);
            float ratio = Mathf.Clamp01((float)current / cap);

            if (current != lastStackCount)
            {
                lastStackCount = current;
                if (stackCountText != null)
                {
                    stackCountText.transform.DOKill();
                    stackCountText.transform.localScale = Vector3.one;
                    stackCountText.transform.DOPunchScale(Vector3.one * 0.16f, 0.12f);
                }
            }

            if (stackFillBar != null)
            {
                stackFillBar.DOKill();
                stackFillBar.DOFillAmount(ratio, 0.15f);

                // Doluluğa göre renk değişimi (Yeşil -> Sarı -> Kırmızı)
                if (ratio >= 0.90f) stackFillBar.color = new Color(0.95f, 0.25f, 0.25f);
                else if (ratio >= 0.55f) stackFillBar.color = new Color(0.95f, 0.80f, 0.20f);
                else stackFillBar.color = new Color(0.30f, 0.85f, 0.40f);
            }

            if (stackCountText != null)
            {
                if (current >= cap)
                {
                    stackCountText.text = "DOLU (MAX)";
                    stackCountText.color = new Color(1f, 0.35f, 0.35f);
                }
                else
                {
                    stackCountText.text = $"{current} / {cap}";
                    stackCountText.color = Color.white;
                }
            }
        }

        public void UpdateMilestone(string text)
        {
            if (milestoneText != null)
            {
                milestoneText.text = text;
                milestoneText.transform.DOKill();
                milestoneText.transform.localScale = Vector3.one;
                milestoneText.transform.DOPunchScale(Vector3.one * 0.14f, 0.22f);
            }
        }

        public void ShowToastNotification(string message, float duration = 2.0f)
        {
            if (toastText == null || toastGroup == null) return;

            toastText.text = message;
            toastGroup.DOKill();
            toastGroup.alpha = 0f;
            toastGroup.DOFade(1f, 0.25f).OnComplete(() =>
            {
                DOVirtual.DelayedCall(duration, () =>
                {
                    toastGroup.DOFade(0f, 0.35f);
                });
            });
        }

        public void ShowCelebrationPopup(string title, int reward)
        {
            if (QuestCompletePopup.Instance != null)
            {
                QuestCompletePopup.Instance.EnqueuePopup(title, reward);
                return;
            }

            if (questCelebrationPanel == null) return;
            questCelebrationPanel.SetActive(true);
            if (celebrationTitleText != null)
            {
                celebrationTitleText.text = $"TEBRİKLER!\n{title}\n+{NumberFormatter.FormatCash(reward)}";
            }

            questCelebrationPanel.transform.DOKill();
            questCelebrationPanel.transform.localScale = Vector3.zero;
            questCelebrationPanel.transform.DOScale(Vector3.one, 0.35f).SetEase(Ease.OutBack)
                .OnComplete(() =>
                {
                    DOVirtual.DelayedCall(2.2f, () =>
                    {
                        questCelebrationPanel.transform.DOScale(Vector3.zero, 0.25f).SetEase(Ease.InBack)
                            .OnComplete(() => questCelebrationPanel.SetActive(false));
                    });
                });
        }
    }
}
