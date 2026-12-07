using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using GardenArcade.Core;
using GardenArcade.Audio;
using GardenArcade.Juice;

namespace GardenArcade.UI
{
    public struct QuestPopupData
    {
        public string questTitle;
        public int rewardCash;
        public Action onClaim;
    }

    /// <summary>
    /// Görev tamamlandığında açılan, karartma overlay'i, scale-in yaylanması,
    /// para ödülü ve "ÖDÜLÜ AL" butonlu modern kutlama penceresi.
    /// Referanslar atanmamış olsa dahi Awake'te arayüz hiyerarşisini prosedürel olarak inşa eder.
    /// </summary>
    public class QuestCompletePopup : MonoBehaviour
    {
        public static QuestCompletePopup Instance { get; private set; }

        [Header("UI Elemanları")]
        [SerializeField] private GameObject overlayPanel;
        [SerializeField] private RectTransform cardTransform;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI questNameText;
        [SerializeField] private TextMeshProUGUI rewardText;
        [SerializeField] private Button claimButton;

        private readonly Queue<QuestPopupData> popupQueue = new Queue<QuestPopupData>();
        private bool isShowing = false;
        private QuestPopupData currentData;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (overlayPanel == null)
            {
                BuildPopupHierarchy();
            }

            if (claimButton != null)
            {
                claimButton.onClick.RemoveAllListeners();
                claimButton.onClick.AddListener(OnClaimClicked);
            }

            if (overlayPanel != null)
            {
                overlayPanel.SetActive(false);
            }
        }

        public void BuildPopupHierarchy()
        {
            // Eğer zaten varsa temizle veya bağla
            Transform existingOverlay = transform.Find("Quest_Celebration_Overlay");
            if (existingOverlay != null)
            {
                overlayPanel = existingOverlay.gameObject;
                cardTransform = overlayPanel.transform.Find("Card_Container") as RectTransform;
                titleText = cardTransform?.Find("Header/TitleText")?.GetComponent<TextMeshProUGUI>();
                questNameText = cardTransform?.Find("Body/QuestNameText")?.GetComponent<TextMeshProUGUI>();
                rewardText = cardTransform?.Find("Reward_Box/RewardText")?.GetComponent<TextMeshProUGUI>();
                claimButton = cardTransform?.Find("Claim_Button")?.GetComponent<Button>();
                return;
            }

            Sprite roundedCard = UISpriteUtility.GetRoundedRectSprite(64, 20);
            Sprite buttonSprite = UISpriteUtility.GetButtonSprite(64, 16);
            Sprite circleSprite = UISpriteUtility.GetCircleSprite(64);

            // 1. Overlay (Tüm ekranı karartan arka plan)
            GameObject overlay = new GameObject("Quest_Celebration_Overlay");
            overlay.transform.SetParent(transform, false);
            RectTransform ovRect = overlay.AddComponent<RectTransform>();
            ovRect.anchorMin = Vector2.zero;
            ovRect.anchorMax = Vector2.one;
            ovRect.offsetMin = Vector2.zero;
            ovRect.offsetMax = Vector2.zero;
            Image ovImg = overlay.AddComponent<Image>();
            ovImg.color = new Color(0.04f, 0.08f, 0.14f, 0.75f);
            overlayPanel = overlay;

            // 2. Kart Gövdesi (640 x 480)
            GameObject cardObj = new GameObject("Card_Container");
            cardObj.transform.SetParent(overlay.transform, false);
            RectTransform cRect = cardObj.AddComponent<RectTransform>();
            cRect.anchorMin = new Vector2(0.5f, 0.5f);
            cRect.anchorMax = new Vector2(0.5f, 0.5f);
            cRect.pivot = new Vector2(0.5f, 0.5f);
            cRect.sizeDelta = new Vector2(640f, 480f);
            Image cardBg = cardObj.AddComponent<Image>();
            cardBg.sprite = roundedCard;
            cardBg.type = Image.Type.Sliced;
            cardBg.color = new Color(0.12f, 0.16f, 0.24f, 0.98f);
            cardTransform = cRect;

            // Kart Üst Başlık Şeridi
            GameObject headerObj = new GameObject("Header");
            headerObj.transform.SetParent(cardObj.transform, false);
            RectTransform hRect = headerObj.AddComponent<RectTransform>();
            hRect.anchorMin = new Vector2(0f, 0.72f);
            hRect.anchorMax = new Vector2(1f, 1f);
            hRect.offsetMin = Vector2.zero;
            hRect.offsetMax = Vector2.zero;

            GameObject titleObj = new GameObject("TitleText");
            titleObj.transform.SetParent(headerObj.transform, false);
            RectTransform tRect = titleObj.AddComponent<RectTransform>();
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;
            titleText = titleObj.AddComponent<TextMeshProUGUI>();
            titleText.text = "GÖREV TAMAMLANDI!";
            titleText.fontSize = 28f;
            titleText.fontStyle = FontStyles.Bold;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = new Color(1f, 0.85f, 0.2f);

            // Görev Açıklama / Adı
            GameObject qNameObj = new GameObject("QuestNameText");
            qNameObj.transform.SetParent(cardObj.transform, false);
            RectTransform qnRect = qNameObj.AddComponent<RectTransform>();
            qnRect.anchorMin = new Vector2(0.08f, 0.52f);
            qnRect.anchorMax = new Vector2(0.92f, 0.70f);
            qnRect.offsetMin = Vector2.zero;
            qnRect.offsetMax = Vector2.zero;
            questNameText = qNameObj.AddComponent<TextMeshProUGUI>();
            questNameText.text = "Gül Bahçesini Aç ($30)";
            questNameText.fontSize = 22f;
            questNameText.fontStyle = FontStyles.Normal;
            questNameText.alignment = TextAlignmentOptions.Center;
            questNameText.color = Color.white;
            questNameText.enableAutoSizing = true;
            questNameText.fontSizeMin = 16f;

            // Ödül Kutusu
            GameObject rewardBox = new GameObject("Reward_Box");
            rewardBox.transform.SetParent(cardObj.transform, false);
            RectTransform rbRect = rewardBox.AddComponent<RectTransform>();
            rbRect.anchorMin = new Vector2(0.18f, 0.26f);
            rbRect.anchorMax = new Vector2(0.82f, 0.48f);
            rbRect.offsetMin = Vector2.zero;
            rbRect.offsetMax = Vector2.zero;
            Image rbImg = rewardBox.AddComponent<Image>();
            rbImg.sprite = roundedCard;
            rbImg.type = Image.Type.Sliced;
            rbImg.color = new Color(0.18f, 0.24f, 0.35f, 0.85f);

            // Ödül Metni
            GameObject rewTxtObj = new GameObject("RewardText");
            rewTxtObj.transform.SetParent(rewardBox.transform, false);
            RectTransform rtRect = rewTxtObj.AddComponent<RectTransform>();
            rtRect.anchorMin = Vector2.zero;
            rtRect.anchorMax = Vector2.one;
            rtRect.offsetMin = Vector2.zero;
            rtRect.offsetMax = Vector2.zero;
            rewardText = rewTxtObj.AddComponent<TextMeshProUGUI>();
            rewardText.text = "+$50 NAKİT";
            rewardText.fontSize = 32f;
            rewardText.fontStyle = FontStyles.Bold;
            rewardText.alignment = TextAlignmentOptions.Center;
            rewardText.color = new Color(0.25f, 0.95f, 0.45f);

            // Topla Butonu (Claim Button)
            GameObject btnObj = new GameObject("Claim_Button");
            btnObj.transform.SetParent(cardObj.transform, false);
            RectTransform bRect = btnObj.AddComponent<RectTransform>();
            bRect.anchorMin = new Vector2(0.22f, 0.06f);
            bRect.anchorMax = new Vector2(0.78f, 0.22f);
            bRect.offsetMin = Vector2.zero;
            bRect.offsetMax = Vector2.zero;
            Image btnImg = btnObj.AddComponent<Image>();
            btnImg.sprite = buttonSprite;
            btnImg.type = Image.Type.Sliced;
            btnImg.color = new Color(0.18f, 0.78f, 0.42f, 1f);

            claimButton = btnObj.AddComponent<Button>();
            claimButton.onClick.AddListener(OnClaimClicked);

            GameObject bTxtObj = new GameObject("BtnText");
            bTxtObj.transform.SetParent(btnObj.transform, false);
            RectTransform btRect = bTxtObj.AddComponent<RectTransform>();
            btRect.anchorMin = Vector2.zero;
            btRect.anchorMax = Vector2.one;
            btRect.offsetMin = Vector2.zero;
            btRect.offsetMax = Vector2.zero;
            TextMeshProUGUI btnTxt = bTxtObj.AddComponent<TextMeshProUGUI>();
            btnTxt.text = "ÖDÜLÜ TOPLA";
            btnTxt.fontSize = 24f;
            btnTxt.fontStyle = FontStyles.Bold;
            btnTxt.alignment = TextAlignmentOptions.Center;
            btnTxt.color = Color.white;

            // Varsayılan olarak gizli kalır (sadece görev bittiğinde açılır)
            overlay.SetActive(false);
        }

        public void EnqueuePopup(string questTitle, int rewardCash, Action onClaim = null)
        {
            popupQueue.Enqueue(new QuestPopupData
            {
                questTitle = questTitle,
                rewardCash = rewardCash,
                onClaim = onClaim
            });

            if (!isShowing)
            {
                ShowNext();
            }
        }

        private void ShowNext()
        {
            if (popupQueue.Count == 0)
            {
                isShowing = false;
                if (overlayPanel != null) overlayPanel.SetActive(false);
                return;
            }

            if (overlayPanel == null)
            {
                BuildPopupHierarchy();
            }

            isShowing = true;
            currentData = popupQueue.Dequeue();

            if (overlayPanel != null) overlayPanel.SetActive(true);
            if (questNameText != null) questNameText.text = currentData.questTitle;
            if (rewardText != null) rewardText.text = $"+${currentData.rewardCash} NAKİT";

            if (cardTransform != null)
            {
                cardTransform.DOKill();
                cardTransform.localScale = Vector3.zero;
                cardTransform.DOScale(Vector3.one, 0.38f).SetEase(Ease.OutBack).SetUpdate(true);
            }
        }

        private void OnClaimClicked()
        {
            AudioManager.Instance?.PlayButtonClick();

            if (cardTransform != null)
            {
                cardTransform.DOKill();
                cardTransform.DOScale(Vector3.zero, 0.22f).SetEase(Ease.InBack).SetUpdate(true).OnComplete(() =>
                {
                    currentData.onClaim?.Invoke();
                    ShowNext();
                });
            }
            else
            {
                currentData.onClaim?.Invoke();
                ShowNext();
            }
        }
    }
}
