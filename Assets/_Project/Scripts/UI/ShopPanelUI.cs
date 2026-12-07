using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using GardenArcade.Core;
using GardenArcade.Player;
using GardenArcade.Data;
using GardenArcade.Audio;

namespace GardenArcade.UI
{
    public enum ShopTab
    {
        Tools = 0,
        Upgrades = 1
    }

    /// <summary>
    /// Mobil Arcade Idle standartlarında, Safe Area destekli, yatay/dikey uyumlu,
    /// açılış/kapanış unscaled animasyonlu Geliştirme & Market ekranı.
    /// Geliştirme sekmesinin tek oyun içi giriş noktası UpgradeScreenController.Open() üzerinden tetiklenir.
    /// </summary>
    public class ShopPanelUI : MonoBehaviour
    {
        public static ShopPanelUI Instance { get; private set; }

        [SerializeField] private GameObject overlayRoot;
        [SerializeField] private RectTransform panelCard;
        [SerializeField] private TextMeshProUGUI balanceText;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button tabToolsBtn;
        [SerializeField] private Button tabUpgradesBtn;
        [SerializeField] private Image tabToolsBg;
        [SerializeField] private Image tabUpgradesBg;
        [SerializeField] private TextMeshProUGUI tabToolsText;
        [SerializeField] private TextMeshProUGUI tabUpgradesText;

        [SerializeField] private Transform cardsContainer;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private ShopTab activeTab = ShopTab.Upgrades;

        private Image backdropImage;
        private readonly List<UpgradeCardUI> upgradeCards = new List<UpgradeCardUI>();
        private readonly List<ToolCardUI> toolCards = new List<ToolCardUI>();
        private readonly List<Image> burstParticlePool = new List<Image>();
        private bool isOpen = false;
        private Vector2Int lastScreenSize = Vector2Int.zero;

        public bool IsOpen => isOpen;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }

            if (GetComponent<UpgradeScreenController>() == null)
            {
                gameObject.AddComponent<UpgradeScreenController>();
            }

            EnsureEventSystem();
            BuildShopUIHierarchy();
            AttachAllButtonListeners();
        }

        private void Start()
        {
            isOpen = false;
            AttachAllButtonListeners();
            if (overlayRoot != null) overlayRoot.SetActive(false);
        }

        private void Update()
        {
            if (!isOpen) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CloseShop();
            }

            if (lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
            {
                UpdateResponsiveCardBounds();
            }
        }

        private void OnEnable()
        {
            GameEvents.OnMoneyChanged += HandleMoneyChanged;
            GameEvents.OnStatChanged += HandleStatChanged;
            ToolEquipmentController.OnToolEquipped += HandleToolEquipped;
            ToolEquipmentController.OnToolUnlocked += HandleToolUnlocked;
        }

        private void OnDisable()
        {
            GameEvents.OnMoneyChanged -= HandleMoneyChanged;
            GameEvents.OnStatChanged -= HandleStatChanged;
            ToolEquipmentController.OnToolEquipped -= HandleToolEquipped;
            ToolEquipmentController.OnToolUnlocked -= HandleToolUnlocked;
        }

        private void HandleMoneyChanged(int totalMoney)
        {
            if (isOpen)
            {
                UpdateBalanceText();
                RefreshCurrentTabContent();
            }
        }

        private void HandleStatChanged(string statName, float value)
        {
            if (isOpen)
            {
                RefreshCurrentTabContent();
            }
        }

        private void HandleToolEquipped(ToolDefinitionSO tool)
        {
            if (isOpen) RefreshCurrentTabContent();
        }

        private void HandleToolUnlocked(ToolDefinitionSO tool)
        {
            if (isOpen)
            {
                UpdateBalanceText();
                RefreshCurrentTabContent();
            }
        }

        /// <summary>
        /// UpgradeScreenController tarafından çağrılan resmi açılış girişi.
        /// </summary>
        public void OpenFromController(ShopTab initialTab)
        {
            EnsureEventSystem();
            EnsureReferences();

            if (overlayRoot == null || cardsContainer == null)
            {
                BuildShopUIHierarchy();
            }

            isOpen = true;
            if (overlayRoot != null) overlayRoot.SetActive(true);
            AttachAllButtonListeners();
            UpdateResponsiveCardBounds();
            UpdateBalanceText();
            SwitchTab(initialTab);

            if (cardsContainer != null && cardsContainer.childCount == 0)
            {
                RebuildTabContent();
            }

            PlayOpenAnimation();
        }

        /// <summary>
        /// Geriye dönük editör araçları (ör. AutomationRunner ekran görüntüsü) için uyumluluk metodu.
        /// </summary>
        public void OpenShop()
        {
            OpenFromController(activeTab);
        }

        public void CloseShop()
        {
            if (!isOpen && (overlayRoot == null || !overlayRoot.activeSelf)) return;

            isOpen = false;

            if (!Application.isPlaying)
            {
                if (overlayRoot != null) overlayRoot.SetActive(false);
                return;
            }

            PlayCloseAnimation();
        }

        public void ToggleShop()
        {
            if (isOpen) CloseShop();
            else OpenFromController(ShopTab.Upgrades);
        }

        private void PlayOpenAnimation()
        {
            if (!Application.isPlaying)
            {
                if (panelCard != null) panelCard.localScale = Vector3.one;
                if (backdropImage != null) backdropImage.color = new Color(0.02f, 0.04f, 0.07f, 0.85f);
                return;
            }

            if (backdropImage != null)
            {
                backdropImage.DOKill();
                Color c = backdropImage.color;
                c.a = 0f;
                backdropImage.color = c;
                backdropImage.DOFade(0.85f, 0.22f).SetUpdate(true);
            }

            if (panelCard != null)
            {
                panelCard.DOKill();
                panelCard.localScale = Vector3.one * 0.86f;
                panelCard.DOScale(Vector3.one, 0.28f).SetEase(Ease.OutBack).SetUpdate(true);
            }
        }

        private void PlayCloseAnimation()
        {
            if (backdropImage != null)
            {
                backdropImage.DOKill();
                backdropImage.DOFade(0f, 0.18f).SetUpdate(true);
            }

            if (panelCard != null)
            {
                panelCard.DOKill();
                panelCard.DOScale(Vector3.one * 0.86f, 0.18f)
                    .SetEase(Ease.InBack)
                    .SetUpdate(true)
                    .OnComplete(() =>
                    {
                        if (!isOpen && overlayRoot != null)
                        {
                            overlayRoot.SetActive(false);
                        }
                    });
            }
            else if (overlayRoot != null)
            {
                overlayRoot.SetActive(false);
            }
        }

        private void UpdateResponsiveCardBounds()
        {
            if (panelCard == null) return;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            if (aspect >= 1.25f)
            {
                // Yatay (Landscape) veya 4:3 tablette ortalanmış, taşmayan genişlik
                panelCard.anchorMin = new Vector2(0.14f, 0.05f);
                panelCard.anchorMax = new Vector2(0.86f, 0.95f);
            }
            else
            {
                // Dikey (Portrait) mobilde güvenli alan içine tam oturan düzen
                panelCard.anchorMin = new Vector2(0.03f, 0.04f);
                panelCard.anchorMax = new Vector2(0.97f, 0.96f);
            }
            panelCard.offsetMin = Vector2.zero;
            panelCard.offsetMax = Vector2.zero;
        }

        private void UpdateBalanceText()
        {
            if (balanceText != null && EconomyManager.Instance != null)
            {
                balanceText.text = $"Bakiye: {NumberFormatter.FormatCash(EconomyManager.Instance.CurrentMoney)}";
            }
        }

        public void SwitchTab(ShopTab tab)
        {
            activeTab = tab;

            Color activeBgColor = new Color(0.22f, 0.35f, 0.52f, 1.0f);
            Color inactiveBgColor = new Color(0.12f, 0.16f, 0.22f, 0.90f);
            Color activeTxtColor = new Color(1.0f, 0.92f, 0.35f);
            Color inactiveTxtColor = new Color(0.65f, 0.70f, 0.78f);

            if (tabToolsBg != null) tabToolsBg.color = (tab == ShopTab.Tools) ? activeBgColor : inactiveBgColor;
            if (tabUpgradesBg != null) tabUpgradesBg.color = (tab == ShopTab.Upgrades) ? activeBgColor : inactiveBgColor;
            if (tabToolsText != null) tabToolsText.color = (tab == ShopTab.Tools) ? activeTxtColor : inactiveTxtColor;
            if (tabUpgradesText != null) tabUpgradesText.color = (tab == ShopTab.Upgrades) ? activeTxtColor : inactiveTxtColor;

            RebuildTabContent();
        }

        private void RefreshCurrentTabContent()
        {
            int currentMoney = EconomyManager.Instance != null ? EconomyManager.Instance.CurrentMoney : 0;

            if (activeTab == ShopTab.Tools)
            {
                for (int i = 0; i < toolCards.Count; i++)
                {
                    toolCards[i].UpdateState(currentMoney);
                }
            }
            else
            {
                for (int i = 0; i < upgradeCards.Count; i++)
                {
                    upgradeCards[i].UpdateState(currentMoney);
                }
            }
        }

        private void RebuildTabContent()
        {
            if (cardsContainer == null) return;

            for (int i = cardsContainer.childCount - 1; i >= 0; i--)
            {
                var child = cardsContainer.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }

            toolCards.Clear();
            upgradeCards.Clear();

            Sprite roundedSprite = UISpriteUtility.GetRoundedRectSprite(64, 18);
            Sprite buttonSprite = UISpriteUtility.GetButtonSprite(64, 16);
            Sprite circleSprite = UISpriteUtility.GetCircleSprite(64);

            if (activeTab == ShopTab.Tools)
            {
                BuildToolsTab(roundedSprite, circleSprite, buttonSprite);
            }
            else
            {
                BuildUpgradesTab(roundedSprite, circleSprite, buttonSprite);
            }

            RefreshCurrentTabContent();
            if (cardsContainer is RectTransform crt)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(crt);
            }
        }

        private void BuildToolsTab(Sprite roundedSprite, Sprite circleSprite, Sprite buttonSprite)
        {
            var validTools = new List<ToolDefinitionSO>();
            if (ToolEquipmentController.Instance != null && ToolEquipmentController.Instance.Tools != null)
            {
                foreach (var t in ToolEquipmentController.Instance.Tools)
                {
                    if (t != null) validTools.Add(t);
                }
            }

            if (validTools.Count == 0)
            {
                ToolEquipmentController tec = Object.FindAnyObjectByType<ToolEquipmentController>();
                if (tec != null && tec.Tools != null)
                {
                    foreach (var t in tec.Tools)
                    {
                        if (t != null) validTools.Add(t);
                    }
                }
            }

            if (validTools.Count == 0)
            {
#if UNITY_EDITOR
                string[] toolAssetPaths =
                {
                    "Assets/_Project/ScriptableObjects/Tools/tool_sickle.asset",
                    "Assets/_Project/ScriptableObjects/Tools/tool_spade.asset",
                    "Assets/_Project/ScriptableObjects/Tools/tool_axe.asset",
                    "Assets/_Project/ScriptableObjects/Tools/tool_golden_scythe.asset",
                    "Assets/_Project/ScriptableObjects/Tools/tool_motor_mower.asset"
                };
                foreach (var p in toolAssetPaths)
                {
                    var t = UnityEditor.AssetDatabase.LoadAssetAtPath<ToolDefinitionSO>(p);
                    if (t != null) validTools.Add(t);
                }
#endif
            }

            validTools.Sort((a, b) => a.orderIndex.CompareTo(b.orderIndex));

            foreach (var tool in validTools)
            {
                if (tool == null) continue;
                Sprite icon = tool.toolIcon;
                if (icon == null)
                {
                    switch (tool.tier)
                    {
                        case ToolTier.HandSickle: icon = UISpriteUtility.GetScytheIcon(); break;
                        case ToolTier.Spade: icon = UISpriteUtility.GetShovelIcon(); break;
                        case ToolTier.VikingAxe: icon = UISpriteUtility.GetAxeIcon(); break;
                        case ToolTier.GoldenScythe: icon = UISpriteUtility.GetScytheIcon(); break;
                        default: icon = UISpriteUtility.GetScytheIcon(); break;
                    }
                }

                CreateToolCard(cardsContainer, roundedSprite, circleSprite, buttonSprite, icon, tool);
            }
        }

        private void BuildUpgradesTab(Sprite roundedSprite, Sprite circleSprite, Sprite buttonSprite)
        {
            CreateStatUpgradeCard(cardsContainer, roundedSprite, circleSprite, buttonSprite,
                UISpriteUtility.GetSpeedIcon(), "OYUNCU HIZI", GameStatType.MoveSpeed, "m/s");

            CreateStatUpgradeCard(cardsContainer, roundedSprite, circleSprite, buttonSprite,
                UISpriteUtility.GetBackpackIcon(), "SIRT KAPASİTESİ", GameStatType.StackCapacity, "");

            CreateStatUpgradeCard(cardsContainer, roundedSprite, circleSprite, buttonSprite,
                UISpriteUtility.GetScytheIcon(), "TIRPAN MENZİLİ", GameStatType.CutRadius, "m");

            CreateStatUpgradeCard(cardsContainer, roundedSprite, circleSprite, buttonSprite,
                UISpriteUtility.GetWorkerIcon(), "YARDIMCI İŞÇİ HIZI", GameStatType.WorkerSpeed, "m/s");

            CreateStatUpgradeCard(cardsContainer, roundedSprite, circleSprite, buttonSprite,
                UISpriteUtility.GetBackpackIcon(), "İŞÇİ KAPASİTESİ", GameStatType.WorkerCapacity, "");
        }

        public void EnsureReferences()
        {
            if (overlayRoot == null)
            {
                Transform t = transform.Find("Shop_Overlay");
                if (t != null) overlayRoot = t.gameObject;
            }

            if (overlayRoot != null)
            {
                Transform bd = overlayRoot.transform.Find("Backdrop_Dim");
                if (bd != null) backdropImage = bd.GetComponent<Image>();

                Transform safeContainer = overlayRoot.transform.Find("SafeArea_Container");
                Transform cardSearchRoot = safeContainer != null ? safeContainer : overlayRoot.transform;

                if (panelCard == null)
                {
                    panelCard = cardSearchRoot.Find("Panel_Card") as RectTransform;
                }

                if (panelCard != null)
                {
                    if (cardsContainer == null)
                        cardsContainer = panelCard.Find("Scroll_View/Cards_Content");

                    if (scrollRect == null)
                        scrollRect = panelCard.Find("Scroll_View")?.GetComponent<ScrollRect>();

                    if (balanceText == null)
                        balanceText = panelCard.Find("Header_Area/BalanceText")?.GetComponent<TextMeshProUGUI>();

                    if (closeButton == null)
                        closeButton = panelCard.Find("Header_Area/Close_Button")?.GetComponent<Button>();

                    if (tabToolsBtn == null)
                    {
                        Transform tb = panelCard.Find("Tab_Bar/Tab_Tools");
                        if (tb != null)
                        {
                            tabToolsBtn = tb.GetComponent<Button>();
                            tabToolsBg = tb.GetComponent<Image>();
                            tabToolsText = tb.GetComponentInChildren<TextMeshProUGUI>();
                        }
                    }

                    if (tabUpgradesBtn == null)
                    {
                        Transform ub = panelCard.Find("Tab_Bar/Tab_Upgrades");
                        if (ub != null)
                        {
                            tabUpgradesBtn = ub.GetComponent<Button>();
                            tabUpgradesBg = ub.GetComponent<Image>();
                            tabUpgradesText = ub.GetComponentInChildren<TextMeshProUGUI>();
                        }
                    }
                }
            }

            AttachAllButtonListeners();
        }

        private void EnsureEventSystem()
        {
            if (UnityEngine.EventSystems.EventSystem.current == null && Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem_Auto");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }
        }

        public void AttachAllButtonListeners()
        {
            if (overlayRoot != null)
            {
                Transform bd = overlayRoot.transform.Find("Backdrop_Dim");
                if (bd != null)
                {
                    Button overlayBtn = bd.GetComponent<Button>() ?? bd.gameObject.AddComponent<Button>();
                    overlayBtn.transition = Selectable.Transition.None;
                    overlayBtn.onClick.RemoveAllListeners();
                    overlayBtn.onClick.AddListener(CloseShop);
                }
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(CloseShop);
            }

            if (tabToolsBtn != null)
            {
                tabToolsBtn.onClick.RemoveAllListeners();
                tabToolsBtn.onClick.AddListener(() => SwitchTab(ShopTab.Tools));
            }

            if (tabUpgradesBtn != null)
            {
                tabUpgradesBtn.onClick.RemoveAllListeners();
                tabUpgradesBtn.onClick.AddListener(() => SwitchTab(ShopTab.Upgrades));
            }
        }

        public void BuildShopUIHierarchy()
        {
            EnsureReferences();

            if (overlayRoot != null && cardsContainer != null && overlayRoot.transform.Find("SafeArea_Container") != null)
            {
                if (cardsContainer.childCount == 0)
                {
                    RebuildTabContent();
                }
                return;
            }

            Transform oldOverlay = transform.Find("Shop_Overlay");
            if (oldOverlay != null)
            {
                if (Application.isPlaying) Destroy(oldOverlay.gameObject);
                else DestroyImmediate(oldOverlay.gameObject);
                overlayRoot = null;
                cardsContainer = null;
                panelCard = null;
                closeButton = null;
                balanceText = null;
                tabToolsBtn = null;
                tabUpgradesBtn = null;
            }

            RectTransform myRect = GetComponent<RectTransform>();
            if (myRect == null) myRect = gameObject.AddComponent<RectTransform>();
            myRect.anchorMin = Vector2.zero;
            myRect.anchorMax = Vector2.one;
            myRect.offsetMin = Vector2.zero;
            myRect.offsetMax = Vector2.zero;
            myRect.sizeDelta = Vector2.zero;

            Sprite roundedSprite = UISpriteUtility.GetRoundedRectSprite(64, 18);
            Sprite buttonSprite = UISpriteUtility.GetButtonSprite(64, 16);
            Sprite circleSprite = UISpriteUtility.GetCircleSprite(64);

            // 1. Overlay Kök Kapsayıcısı
            overlayRoot = new GameObject("Shop_Overlay");
            overlayRoot.transform.SetParent(transform, false);

            RectTransform overlayRect = overlayRoot.AddComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;

            // Karartma Arka Planı
            GameObject backdropObj = new GameObject("Backdrop_Dim");
            backdropObj.transform.SetParent(overlayRoot.transform, false);
            RectTransform bdRect = backdropObj.AddComponent<RectTransform>();
            bdRect.anchorMin = Vector2.zero;
            bdRect.anchorMax = Vector2.one;
            bdRect.offsetMin = Vector2.zero;
            bdRect.offsetMax = Vector2.zero;

            backdropImage = backdropObj.AddComponent<Image>();
            backdropImage.color = new Color(0.02f, 0.04f, 0.07f, 0.85f);
            backdropImage.raycastTarget = true;
            Button overlayBtn = backdropObj.AddComponent<Button>();
            overlayBtn.transition = Selectable.Transition.None;
            overlayBtn.onClick.AddListener(CloseShop);

            // 1.5 Safe Area Kapsayıcısı (Mobil çentik & alt çubuk güvenli alanı)
            GameObject safeObj = new GameObject("SafeArea_Container");
            safeObj.transform.SetParent(overlayRoot.transform, false);
            RectTransform safeRect = safeObj.AddComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;
            safeObj.AddComponent<SafeAreaFitter>();

            // 2. Ana Kart (Responsive Modal Card)
            GameObject cardObj = new GameObject("Panel_Card");
            cardObj.transform.SetParent(safeObj.transform, false);
            panelCard = cardObj.AddComponent<RectTransform>();
            UpdateResponsiveCardBounds();

            Image cardImg = cardObj.AddComponent<Image>();
            cardImg.sprite = roundedSprite;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = new Color(0.09f, 0.13f, 0.19f, 0.98f);
            cardImg.raycastTarget = true;

            // 3. Header
            GameObject headerObj = new GameObject("Header_Area");
            headerObj.transform.SetParent(cardObj.transform, false);
            RectTransform headerRect = headerObj.AddComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.anchoredPosition = new Vector2(0f, -16f);
            headerRect.sizeDelta = new Vector2(-36f, 92f);

            GameObject titleObj = new GameObject("TitleText");
            titleObj.transform.SetParent(headerObj.transform, false);
            RectTransform titleRect = titleObj.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 0.48f);
            titleRect.anchorMax = new Vector2(0.78f, 1f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;

            TextMeshProUGUI titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
            titleTmp.text = "GELİŞTİRME & MARKET";
            titleTmp.fontSize = 28f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.color = new Color(1.0f, 0.86f, 0.22f);
            titleTmp.alignment = TextAlignmentOptions.Left;
            titleTmp.enableAutoSizing = true;
            titleTmp.fontSizeMin = 18f;
            titleTmp.fontSizeMax = 32f;

            GameObject balanceObj = new GameObject("BalanceText");
            balanceObj.transform.SetParent(headerObj.transform, false);
            RectTransform balanceRect = balanceObj.AddComponent<RectTransform>();
            balanceRect.anchorMin = new Vector2(0f, 0f);
            balanceRect.anchorMax = new Vector2(0.78f, 0.48f);
            balanceRect.offsetMin = Vector2.zero;
            balanceRect.offsetMax = Vector2.zero;

            balanceText = balanceObj.AddComponent<TextMeshProUGUI>();
            balanceText.text = "Bakiye: $0";
            balanceText.fontSize = 22f;
            balanceText.fontStyle = FontStyles.Bold;
            balanceText.color = new Color(0.35f, 0.92f, 0.48f);
            balanceText.alignment = TextAlignmentOptions.Left;
            balanceText.enableAutoSizing = true;
            balanceText.fontSizeMin = 16f;
            balanceText.fontSizeMax = 24f;

            // Kapat Butonu (Min 48dp -> 84x84px)
            GameObject closeBtnObj = new GameObject("Close_Button");
            closeBtnObj.transform.SetParent(headerObj.transform, false);
            RectTransform closeRect = closeBtnObj.AddComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 0.5f);
            closeRect.anchorMax = new Vector2(1f, 0.5f);
            closeRect.pivot = new Vector2(1f, 0.5f);
            closeRect.anchoredPosition = Vector2.zero;
            closeRect.sizeDelta = new Vector2(84f, 84f);

            Image closeImg = closeBtnObj.AddComponent<Image>();
            closeImg.sprite = circleSprite;
            closeImg.color = new Color(0.92f, 0.24f, 0.24f, 1f);

            closeButton = closeBtnObj.AddComponent<Button>();
            closeButton.onClick.AddListener(CloseShop);

            GameObject closeIconObj = new GameObject("CloseIcon");
            closeIconObj.transform.SetParent(closeBtnObj.transform, false);
            RectTransform cIconRect = closeIconObj.AddComponent<RectTransform>();
            cIconRect.anchorMin = new Vector2(0.24f, 0.24f);
            cIconRect.anchorMax = new Vector2(0.76f, 0.76f);
            cIconRect.offsetMin = Vector2.zero;
            cIconRect.offsetMax = Vector2.zero;
            Image cIconImg = closeIconObj.AddComponent<Image>();
            cIconImg.sprite = UISpriteUtility.GetCloseIcon();
            cIconImg.color = Color.white;
            cIconImg.raycastTarget = false;

            // 4. Tab Bar (Min 48dp yükseklik -> 72px)
            GameObject tabBarObj = new GameObject("Tab_Bar");
            tabBarObj.transform.SetParent(cardObj.transform, false);
            RectTransform tabRect = tabBarObj.AddComponent<RectTransform>();
            tabRect.anchorMin = new Vector2(0.04f, 1f);
            tabRect.anchorMax = new Vector2(0.96f, 1f);
            tabRect.pivot = new Vector2(0.5f, 1f);
            tabRect.anchoredPosition = new Vector2(0f, -118f);
            tabRect.sizeDelta = new Vector2(0f, 72f);

            HorizontalLayoutGroup tabLayout = tabBarObj.AddComponent<HorizontalLayoutGroup>();
            tabLayout.spacing = 14f;
            tabLayout.childControlHeight = true;
            tabLayout.childControlWidth = true;
            tabLayout.childForceExpandHeight = true;
            tabLayout.childForceExpandWidth = true;

            GameObject tab1Obj = new GameObject("Tab_Tools");
            tab1Obj.transform.SetParent(tabBarObj.transform, false);
            tabToolsBg = tab1Obj.AddComponent<Image>();
            tabToolsBg.sprite = buttonSprite;
            tabToolsBg.type = Image.Type.Sliced;
            tabToolsBtn = tab1Obj.AddComponent<Button>();
            tabToolsBtn.onClick.AddListener(() => SwitchTab(ShopTab.Tools));

            GameObject tab1TxtObj = new GameObject("Text");
            tab1TxtObj.transform.SetParent(tab1Obj.transform, false);
            RectTransform t1Rect = tab1TxtObj.AddComponent<RectTransform>();
            t1Rect.anchorMin = Vector2.zero;
            t1Rect.anchorMax = Vector2.one;
            t1Rect.offsetMin = Vector2.zero;
            t1Rect.offsetMax = Vector2.zero;
            tabToolsText = tab1TxtObj.AddComponent<TextMeshProUGUI>();
            tabToolsText.text = "ALETLER";
            tabToolsText.fontStyle = FontStyles.Bold;
            tabToolsText.fontSize = 20f;
            tabToolsText.alignment = TextAlignmentOptions.Center;
            tabToolsText.raycastTarget = false;

            GameObject tab2Obj = new GameObject("Tab_Upgrades");
            tab2Obj.transform.SetParent(tabBarObj.transform, false);
            tabUpgradesBg = tab2Obj.AddComponent<Image>();
            tabUpgradesBg.sprite = buttonSprite;
            tabUpgradesBg.type = Image.Type.Sliced;
            tabUpgradesBtn = tab2Obj.AddComponent<Button>();
            tabUpgradesBtn.onClick.AddListener(() => SwitchTab(ShopTab.Upgrades));

            GameObject tab2TxtObj = new GameObject("Text");
            tab2TxtObj.transform.SetParent(tab2Obj.transform, false);
            RectTransform t2Rect = tab2TxtObj.AddComponent<RectTransform>();
            t2Rect.anchorMin = Vector2.zero;
            t2Rect.anchorMax = Vector2.one;
            t2Rect.offsetMin = Vector2.zero;
            t2Rect.offsetMax = Vector2.zero;
            tabUpgradesText = tab2TxtObj.AddComponent<TextMeshProUGUI>();
            tabUpgradesText.text = "GELİŞTİRMELER";
            tabUpgradesText.fontStyle = FontStyles.Bold;
            tabUpgradesText.fontSize = 20f;
            tabUpgradesText.alignment = TextAlignmentOptions.Center;
            tabUpgradesText.raycastTarget = false;

            // 5. Scroll View
            GameObject scrollObj = new GameObject("Scroll_View");
            scrollObj.transform.SetParent(cardObj.transform, false);
            RectTransform sRect = scrollObj.AddComponent<RectTransform>();
            sRect.anchorMin = Vector2.zero;
            sRect.anchorMax = Vector2.one;
            sRect.pivot = new Vector2(0.5f, 0.5f);
            sRect.offsetMin = new Vector2(20f, 20f);
            sRect.offsetMax = new Vector2(-20f, -204f);

            scrollRect = scrollObj.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 25f;
            scrollObj.AddComponent<RectMask2D>();

            GameObject cardsObj = new GameObject("Cards_Content");
            cardsObj.transform.SetParent(scrollObj.transform, false);
            cardsContainer = cardsObj.transform;

            RectTransform contentRect = cardsObj.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 600f);

            scrollRect.content = contentRect;

            VerticalLayoutGroup vLayout = cardsObj.AddComponent<VerticalLayoutGroup>();
            vLayout.spacing = 14f;
            vLayout.padding = new RectOffset(8, 8, 10, 14);
            vLayout.childControlHeight = true;
            vLayout.childControlWidth = true;
            vLayout.childForceExpandHeight = false;
            vLayout.childForceExpandWidth = true;

            ContentSizeFitter csf = cardsObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RebuildTabContent();
        }

        private void PlayPurchaseBurstFeedback(RectTransform sourceRect)
        {
            if (!Application.isPlaying || sourceRect == null || panelCard == null) return;

            Sprite circle = UISpriteUtility.GetCircleSprite(32);
            for (int i = 0; i < 6; i++)
            {
                Image spark = GetOrCreateBurstParticle(circle);
                if (spark == null) continue;

                spark.gameObject.SetActive(true);
                spark.rectTransform.position = sourceRect.position;
                spark.rectTransform.localScale = Vector3.one * 0.8f;
                spark.color = (i % 2 == 0) ? new Color(1f, 0.86f, 0.2f, 1f) : new Color(0.3f, 0.95f, 0.5f, 1f);

                float angle = (i / 6f) * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(45f, 85f);

                spark.rectTransform.DOKill();
                spark.DOKill();
                spark.rectTransform.DOMove(sourceRect.position + (Vector3)dir, 0.32f).SetEase(Ease.OutQuad).SetUpdate(true);
                spark.rectTransform.DOScale(0f, 0.32f).SetEase(Ease.InQuad).SetUpdate(true);
                spark.DOFade(0f, 0.32f).SetUpdate(true).OnComplete(() => spark.gameObject.SetActive(false));
            }
        }

        private Image GetOrCreateBurstParticle(Sprite circleSprite)
        {
            for (int i = 0; i < burstParticlePool.Count; i++)
            {
                if (burstParticlePool[i] != null && !burstParticlePool[i].gameObject.activeSelf)
                {
                    return burstParticlePool[i];
                }
            }

            if (burstParticlePool.Count >= 24) return null;

            GameObject go = new GameObject("UI_PurchaseSpark");
            go.transform.SetParent(panelCard, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(18f, 18f);
            Image img = go.AddComponent<Image>();
            img.sprite = circleSprite;
            img.raycastTarget = false;
            go.SetActive(false);
            burstParticlePool.Add(img);
            return img;
        }

        private void CreateToolCard(Transform parent, Sprite roundedSprite, Sprite circleSprite, Sprite buttonSprite, Sprite iconSprite, ToolDefinitionSO tool)
        {
            GameObject cardObj = new GameObject($"Card_{tool.toolId}");
            cardObj.transform.SetParent(parent, false);
            RectTransform cardRect = cardObj.AddComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0f, 1f);
            cardRect.anchorMax = new Vector2(1f, 1f);
            cardRect.pivot = new Vector2(0.5f, 1f);
            cardRect.sizeDelta = new Vector2(0f, 148f);

            LayoutElement le = cardObj.AddComponent<LayoutElement>();
            le.minHeight = 148f;
            le.preferredHeight = 148f;
            le.flexibleWidth = 1f;

            Image cardBg = cardObj.AddComponent<Image>();
            cardBg.sprite = roundedSprite;
            cardBg.type = Image.Type.Sliced;
            cardBg.color = new Color(0.14f, 0.19f, 0.27f, 0.96f);

            GameObject iconObj = new GameObject("Icon_Circle");
            iconObj.transform.SetParent(cardObj.transform, false);
            RectTransform iconRect = iconObj.AddComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(16f, 0f);
            iconRect.sizeDelta = new Vector2(84f, 84f);

            Image iconImg = iconObj.AddComponent<Image>();
            iconImg.sprite = circleSprite;
            iconImg.color = new Color(0.20f, 0.28f, 0.38f, 0.90f);

            GameObject iconGraphic = new GameObject("Icon_Graphic");
            iconGraphic.transform.SetParent(iconObj.transform, false);
            RectTransform iGraphRect = iconGraphic.AddComponent<RectTransform>();
            iGraphRect.anchorMin = new Vector2(0.18f, 0.18f);
            iGraphRect.anchorMax = new Vector2(0.82f, 0.82f);
            iGraphRect.offsetMin = Vector2.zero;
            iGraphRect.offsetMax = Vector2.zero;
            Image iGraphicImg = iconGraphic.AddComponent<Image>();
            iGraphicImg.sprite = iconSprite;
            iGraphicImg.color = Color.white;
            iGraphicImg.raycastTarget = false;

            GameObject infoObj = new GameObject("Info_Area");
            infoObj.transform.SetParent(cardObj.transform, false);
            RectTransform infoRect = infoObj.AddComponent<RectTransform>();
            infoRect.anchorMin = new Vector2(0f, 0f);
            infoRect.anchorMax = new Vector2(1f, 1f);
            infoRect.offsetMin = new Vector2(114f, 10f);
            infoRect.offsetMax = new Vector2(-224f, -10f);

            GameObject nameObj = new GameObject("NameText");
            nameObj.transform.SetParent(infoObj.transform, false);
            RectTransform nRect = nameObj.AddComponent<RectTransform>();
            nRect.anchorMin = new Vector2(0f, 0.52f);
            nRect.anchorMax = new Vector2(1f, 1f);
            nRect.offsetMin = Vector2.zero;
            nRect.offsetMax = Vector2.zero;

            TextMeshProUGUI nameTmp = nameObj.AddComponent<TextMeshProUGUI>();
            nameTmp.text = tool.toolName;
            nameTmp.fontSize = 22f;
            nameTmp.fontStyle = FontStyles.Bold;
            nameTmp.color = Color.white;
            nameTmp.alignment = TextAlignmentOptions.Left;
            nameTmp.enableAutoSizing = true;
            nameTmp.fontSizeMin = 15f;
            nameTmp.fontSizeMax = 24f;

            GameObject descObj = new GameObject("DescText");
            descObj.transform.SetParent(infoObj.transform, false);
            RectTransform dRect = descObj.AddComponent<RectTransform>();
            dRect.anchorMin = new Vector2(0f, 0f);
            dRect.anchorMax = new Vector2(1f, 0.52f);
            dRect.offsetMin = Vector2.zero;
            dRect.offsetMax = Vector2.zero;

            TextMeshProUGUI descTmp = descObj.AddComponent<TextMeshProUGUI>();
            descTmp.text = $"Menzil: {tool.cutRadius:F1}m  |  Hız: {tool.swingSpeed:F2}s\n{tool.toolDescription}";
            descTmp.fontSize = 15f;
            descTmp.color = new Color(0.72f, 0.78f, 0.86f);
            descTmp.alignment = TextAlignmentOptions.TopLeft;
            descTmp.enableAutoSizing = true;
            descTmp.fontSizeMin = 11f;
            descTmp.fontSizeMax = 16f;

            GameObject btnObj = new GameObject("Action_Button");
            btnObj.transform.SetParent(cardObj.transform, false);
            RectTransform bRect = btnObj.AddComponent<RectTransform>();
            bRect.anchorMin = new Vector2(1f, 0.5f);
            bRect.anchorMax = new Vector2(1f, 0.5f);
            bRect.pivot = new Vector2(1f, 0.5f);
            bRect.anchoredPosition = new Vector2(-14f, 0f);
            bRect.sizeDelta = new Vector2(198f, 84f);

            Image btnImg = btnObj.AddComponent<Image>();
            btnImg.sprite = buttonSprite;
            btnImg.type = Image.Type.Sliced;
            btnImg.color = new Color(0.18f, 0.76f, 0.44f);

            Button btn = btnObj.AddComponent<Button>();

            GameObject bTxtObj = new GameObject("BtnText");
            bTxtObj.transform.SetParent(btnObj.transform, false);
            RectTransform btRect = bTxtObj.AddComponent<RectTransform>();
            btRect.anchorMin = new Vector2(0.06f, 0.06f);
            btRect.anchorMax = new Vector2(0.94f, 0.94f);
            btRect.offsetMin = Vector2.zero;
            btRect.offsetMax = Vector2.zero;

            TextMeshProUGUI btnText = bTxtObj.AddComponent<TextMeshProUGUI>();
            btnText.text = "SATIN AL";
            btnText.fontSize = 18f;
            btnText.fontStyle = FontStyles.Bold;
            btnText.color = Color.white;
            btnText.alignment = TextAlignmentOptions.Center;
            btnText.enableAutoSizing = true;
            btnText.fontSizeMin = 12f;
            btnText.fontSizeMax = 19f;

            ToolCardUI cardUI = new ToolCardUI(tool, btn, btnImg, btnText);
            btn.onClick.AddListener(() =>
            {
                ToolEquipmentController tec = ToolEquipmentController.Instance ?? Object.FindAnyObjectByType<ToolEquipmentController>();
                if (tec == null) return;
                bool isUnlocked = tec.IsToolUnlocked(tool.toolId);
                bool success = false;
                if (isUnlocked)
                {
                    tec.EquipTool(tool);
                    success = true;
                }
                else
                {
                    success = tec.TryBuyTool(tool);
                }

                if (success)
                {
                    AudioManager.Instance?.PlayButtonClick();
                    if (Application.isPlaying)
                    {
                        btn.transform.DOKill();
                        btn.transform.localScale = Vector3.one;
                        btn.transform.DOPunchScale(Vector3.one * 0.14f, 0.18f).SetUpdate(true);
                        PlayPurchaseBurstFeedback(bRect);
                    }
                }

                UpdateBalanceText();
                RefreshCurrentTabContent();
            });

            toolCards.Add(cardUI);
        }

        private void CreateStatUpgradeCard(Transform parent, Sprite roundedSprite, Sprite circleSprite, Sprite buttonSprite,
            Sprite iconSprite, string title, GameStatType statType, string unitSuffix)
        {
            GameObject cardObj = new GameObject($"Card_{statType}");
            cardObj.transform.SetParent(parent, false);
            RectTransform cardRect = cardObj.AddComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0f, 1f);
            cardRect.anchorMax = new Vector2(1f, 1f);
            cardRect.pivot = new Vector2(0.5f, 1f);
            cardRect.sizeDelta = new Vector2(0f, 156f);

            LayoutElement le = cardObj.AddComponent<LayoutElement>();
            le.minHeight = 156f;
            le.preferredHeight = 156f;
            le.flexibleWidth = 1f;

            Image cardBg = cardObj.AddComponent<Image>();
            cardBg.sprite = roundedSprite;
            cardBg.type = Image.Type.Sliced;
            cardBg.color = new Color(0.14f, 0.19f, 0.27f, 0.96f);

            // Sol İkon
            GameObject iconObj = new GameObject("Icon_Circle");
            iconObj.transform.SetParent(cardObj.transform, false);
            RectTransform iconRect = iconObj.AddComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(16f, 0f);
            iconRect.sizeDelta = new Vector2(84f, 84f);

            Image iconImg = iconObj.AddComponent<Image>();
            iconImg.sprite = circleSprite;
            iconImg.color = new Color(0.20f, 0.28f, 0.38f, 0.90f);

            GameObject iconGraphic = new GameObject("Icon_Graphic");
            iconGraphic.transform.SetParent(iconObj.transform, false);
            RectTransform iGraphRect = iconGraphic.AddComponent<RectTransform>();
            iGraphRect.anchorMin = new Vector2(0.18f, 0.18f);
            iGraphRect.anchorMax = new Vector2(0.82f, 0.82f);
            iGraphRect.offsetMin = Vector2.zero;
            iGraphRect.offsetMax = Vector2.zero;
            Image iGraphicImg = iconGraphic.AddComponent<Image>();
            iGraphicImg.sprite = iconSprite;
            iGraphicImg.color = Color.white;
            iGraphicImg.raycastTarget = false;

            // Orta Bilgi Alanı
            GameObject infoObj = new GameObject("Info_Area");
            infoObj.transform.SetParent(cardObj.transform, false);
            RectTransform infoRect = infoObj.AddComponent<RectTransform>();
            infoRect.anchorMin = new Vector2(0f, 0f);
            infoRect.anchorMax = new Vector2(1f, 1f);
            infoRect.offsetMin = new Vector2(114f, 10f);
            infoRect.offsetMax = new Vector2(-224f, -10f);

            // Ad + Mevcut/Maks Seviye
            GameObject titleObj = new GameObject("TitleText");
            titleObj.transform.SetParent(infoObj.transform, false);
            RectTransform tRect = titleObj.AddComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0f, 0.62f);
            tRect.anchorMax = new Vector2(1f, 1f);
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;

            TextMeshProUGUI titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
            titleTmp.text = title;
            titleTmp.fontSize = 22f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.color = Color.white;
            titleTmp.alignment = TextAlignmentOptions.Left;
            titleTmp.enableAutoSizing = true;
            titleTmp.fontSizeMin = 15f;
            titleTmp.fontSizeMax = 23f;

            // Mevcut Değer -> Sonraki Değer (+Δ)
            GameObject valueObj = new GameObject("ValueDiffText");
            valueObj.transform.SetParent(infoObj.transform, false);
            RectTransform vRect = valueObj.AddComponent<RectTransform>();
            vRect.anchorMin = new Vector2(0f, 0.28f);
            vRect.anchorMax = new Vector2(1f, 0.62f);
            vRect.offsetMin = Vector2.zero;
            vRect.offsetMax = Vector2.zero;

            TextMeshProUGUI valueTmp = valueObj.AddComponent<TextMeshProUGUI>();
            valueTmp.text = "0 -> 0 (+0)";
            valueTmp.fontSize = 18f;
            valueTmp.fontStyle = FontStyles.Bold;
            valueTmp.color = new Color(0.55f, 0.90f, 1.0f);
            valueTmp.alignment = TextAlignmentOptions.Left;
            valueTmp.enableAutoSizing = true;
            valueTmp.fontSizeMin = 13f;
            valueTmp.fontSizeMax = 19f;

            // Maliyet satırı
            GameObject costObj = new GameObject("CostLabelText");
            costObj.transform.SetParent(infoObj.transform, false);
            RectTransform cRect = costObj.AddComponent<RectTransform>();
            cRect.anchorMin = new Vector2(0f, 0f);
            cRect.anchorMax = new Vector2(1f, 0.28f);
            cRect.offsetMin = Vector2.zero;
            cRect.offsetMax = Vector2.zero;

            TextMeshProUGUI costTmp = costObj.AddComponent<TextMeshProUGUI>();
            costTmp.text = "Maliyet: $25";
            costTmp.fontSize = 15f;
            costTmp.color = new Color(0.76f, 0.82f, 0.90f);
            costTmp.alignment = TextAlignmentOptions.Left;
            costTmp.enableAutoSizing = true;
            costTmp.fontSizeMin = 12f;
            costTmp.fontSizeMax = 16f;

            // Sağ Satın Al Butonu (Min 48dp -> 198x84px)
            GameObject btnObj = new GameObject("Upgrade_Button");
            btnObj.transform.SetParent(cardObj.transform, false);
            RectTransform bRect = btnObj.AddComponent<RectTransform>();
            bRect.anchorMin = new Vector2(1f, 0.5f);
            bRect.anchorMax = new Vector2(1f, 0.5f);
            bRect.pivot = new Vector2(1f, 0.5f);
            bRect.anchoredPosition = new Vector2(-14f, 0f);
            bRect.sizeDelta = new Vector2(198f, 84f);

            Image btnImg = btnObj.AddComponent<Image>();
            btnImg.sprite = buttonSprite;
            btnImg.type = Image.Type.Sliced;
            btnImg.color = new Color(0.18f, 0.76f, 0.44f);

            Button btn = btnObj.AddComponent<Button>();

            GameObject bTxtObj = new GameObject("BtnText");
            bTxtObj.transform.SetParent(btnObj.transform, false);
            RectTransform btRect = bTxtObj.AddComponent<RectTransform>();
            btRect.anchorMin = new Vector2(0.06f, 0.06f);
            btRect.anchorMax = new Vector2(0.94f, 0.94f);
            btRect.offsetMin = Vector2.zero;
            btRect.offsetMax = Vector2.zero;

            TextMeshProUGUI btnText = bTxtObj.AddComponent<TextMeshProUGUI>();
            btnText.text = "SATIN AL";
            btnText.fontSize = 18f;
            btnText.fontStyle = FontStyles.Bold;
            btnText.color = Color.white;
            btnText.alignment = TextAlignmentOptions.Center;
            btnText.enableAutoSizing = true;
            btnText.fontSizeMin = 12f;
            btnText.fontSizeMax = 19f;

            UpgradeCardUI card = new UpgradeCardUI(title, statType, unitSuffix, cardBg, titleTmp, valueTmp, costTmp, btnText, btn, btnImg);
            btn.onClick.AddListener(() =>
            {
                if (card.TryApplyUpgrade())
                {
                    AudioManager.Instance?.PlayButtonClick();
                    PlayPurchaseBurstFeedback(bRect);
                }
                UpdateBalanceText();
                RefreshCurrentTabContent();
            });

            upgradeCards.Add(card);
        }

        private class ToolCardUI
        {
            public ToolDefinitionSO Tool { get; }
            private readonly Button actionButton;
            private readonly Image buttonImage;
            private readonly TextMeshProUGUI buttonText;

            public ToolCardUI(ToolDefinitionSO tool, Button btn, Image btnImg, TextMeshProUGUI btnTxt)
            {
                Tool = tool;
                actionButton = btn;
                buttonImage = btnImg;
                buttonText = btnTxt;
            }

            public void UpdateState(int currentMoney)
            {
                ToolEquipmentController tec = ToolEquipmentController.Instance ?? Object.FindAnyObjectByType<ToolEquipmentController>();
                bool isUnlocked = (tec != null)
                    ? tec.IsToolUnlocked(Tool.toolId)
                    : (Tool.unlockCost == 0 || PlayerPrefs.GetInt("Tool_Unlocked_" + Tool.toolId, 0) == 1);

                bool isEquipped = (tec != null && tec.CurrentTool != null)
                    ? (tec.CurrentTool.toolId == Tool.toolId)
                    : (PlayerPrefs.GetString("EquippedToolId", "tool_sickle") == Tool.toolId);

                if (isEquipped)
                {
                    buttonText.text = "KUŞANILDI";
                    buttonImage.color = new Color(0.20f, 0.45f, 0.75f, 0.85f);
                    actionButton.interactable = false;
                }
                else if (isUnlocked)
                {
                    buttonText.text = "KUŞAN";
                    buttonImage.color = new Color(0.15f, 0.65f, 0.85f, 1.0f);
                    actionButton.interactable = true;
                }
                else
                {
                    bool canAfford = currentMoney >= Tool.unlockCost;
                    if (canAfford)
                    {
                        buttonText.text = $"SATIN AL\n{NumberFormatter.FormatCash(Tool.unlockCost)}";
                        buttonImage.color = new Color(0.18f, 0.76f, 0.44f, 1.0f);
                    }
                    else
                    {
                        int missing = Tool.unlockCost - currentMoney;
                        buttonText.text = $"{NumberFormatter.FormatCash(Tool.unlockCost)}\n(-{NumberFormatter.FormatCash(missing)})";
                        buttonImage.color = new Color(0.28f, 0.32f, 0.38f, 0.85f);
                    }
                    actionButton.interactable = canAfford;
                }
            }
        }

        private class UpgradeCardUI
        {
            private readonly string title;
            private readonly GameStatType statType;
            private readonly string unitSuffix;
            private readonly Image cardBg;
            private readonly TextMeshProUGUI titleText;
            private readonly TextMeshProUGUI valueDiffText;
            private readonly TextMeshProUGUI costLabelText;
            private readonly TextMeshProUGUI buttonText;
            private readonly Button button;
            private readonly Image buttonImg;

            private static readonly Color CardNormalColor = new Color(0.14f, 0.19f, 0.27f, 0.96f);
            private static readonly Color CardFlashColor = new Color(0.22f, 0.42f, 0.30f, 1.0f);

            public UpgradeCardUI(string title, GameStatType statType, string unitSuffix, Image cardBg,
                TextMeshProUGUI titleText, TextMeshProUGUI valueDiffText, TextMeshProUGUI costLabelText,
                TextMeshProUGUI buttonText, Button button, Image buttonImg)
            {
                this.title = title;
                this.statType = statType;
                this.unitSuffix = unitSuffix;
                this.cardBg = cardBg;
                this.titleText = titleText;
                this.valueDiffText = valueDiffText;
                this.costLabelText = costLabelText;
                this.buttonText = buttonText;
                this.button = button;
                this.buttonImg = buttonImg;
            }

            public void UpdateState(int currentMoney)
            {
                var stats = PlayerStatsRuntime.Instance;
                int level = stats != null ? stats.GetLevel(statType) : 0;
                int maxLevel = stats != null ? stats.GetMaxLevel(statType) : 10;
                int cost = stats != null ? stats.GetUpgradeCost(statType) : -1;

                titleText.text = $"{title}  <color=#FFD700>Sv. {level}/{maxLevel}</color>";

                float curVal = stats != null ? stats.GetStatValueAtLevel(statType, level) : 0f;
                bool isMax = cost < 0 || level >= maxLevel;

                if (isMax)
                {
                    valueDiffText.text = $"{FormatStatValue(curVal)}{unitSuffix}  <color=#FFD700>(MAX)</color>";
                    costLabelText.text = "Maksimum Seviye";
                    buttonText.text = "MAX";
                    button.interactable = false;
                    buttonImg.color = new Color(0.32f, 0.36f, 0.44f, 0.90f);
                }
                else
                {
                    float nextVal = stats != null ? stats.GetStatValueAtLevel(statType, level + 1) : curVal;
                    float delta = nextVal - curVal;
                    valueDiffText.text = $"{FormatStatValue(curVal)}{unitSuffix} -> {FormatStatValue(nextVal)}{unitSuffix} <color=#69F0AE>(+{FormatStatValue(delta)}{unitSuffix})</color>";
                    costLabelText.text = $"Maliyet: {NumberFormatter.FormatCash(cost)}";

                    bool canAfford = currentMoney >= cost;
                    button.interactable = canAfford;

                    if (canAfford)
                    {
                        buttonText.text = $"SATIN AL\n{NumberFormatter.FormatCash(cost)}";
                        buttonImg.color = new Color(0.18f, 0.76f, 0.44f, 1.0f);
                    }
                    else
                    {
                        int missing = cost - currentMoney;
                        buttonText.text = $"YETERSİZ\n-{NumberFormatter.FormatCash(missing)} eksik";
                        buttonImg.color = new Color(0.28f, 0.32f, 0.38f, 0.85f);
                    }
                }
            }

            private string FormatStatValue(float val)
            {
                if (statType == GameStatType.StackCapacity || statType == GameStatType.WorkerCapacity)
                {
                    return NumberFormatter.FormatNumber(Mathf.RoundToInt(val));
                }
                return val.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            }

            public bool TryApplyUpgrade()
            {
                if (PlayerStatsRuntime.Instance != null && PlayerStatsRuntime.Instance.UpgradeStat(statType))
                {
                    if (Application.isPlaying)
                    {
                        if (button != null)
                        {
                            button.transform.DOKill();
                            button.transform.localScale = Vector3.one;
                            button.transform.DOPunchScale(new Vector3(0.16f, 0.16f, 0.16f), 0.20f).SetUpdate(true);
                        }
                        if (cardBg != null)
                        {
                            cardBg.transform.DOKill();
                            cardBg.transform.localScale = Vector3.one;
                            cardBg.transform.DOPunchScale(new Vector3(0.03f, 0.04f, 0f), 0.20f).SetUpdate(true);
                            cardBg.DOKill();
                            cardBg.color = CardFlashColor;
                            cardBg.DOColor(CardNormalColor, 0.32f).SetUpdate(true);
                        }
                    }
                    return true;
                }
                return false;
            }
        }
    }
}
