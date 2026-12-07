using System;
using System.Collections.Generic;
using UnityEngine;
using GardenArcade.Core;
using GardenArcade.Data;
using GardenArcade.World;
using GardenArcade.Harvesting;
using GardenArcade.Player;
using GardenArcade.UI;

namespace GardenArcade.Quests
{
    /// <summary>
    /// Bölüm 3 ekonomi modeli (EconomyConfigSO + UpgradeMath) ile tam entegre görev yöneticisi.
    /// <list type="bullet">
    /// <item>Hedef ve ödüller oyuncunun anlık statlarına, açık ürün değerine ve en ucuz upgrade maliyetine göre hesaplanır.</item>
    /// <item>Çift abonelik, hedef aşımı (clamp), çift ödül/kayıp ödül (isClaimed), kayıt/yükleme tutarsızlığı buglarına karşı korumalıdır.</item>
    /// </list>
    /// </summary>
    public class QuestManager : MonoBehaviour
    {
        public static QuestManager Instance { get; private set; }

        public event Action<QuestData> OnQuestUpdated;
        public event Action<QuestData> OnQuestCompleted;

        private readonly List<QuestData> quests = new List<QuestData>();
        private int currentQuestIndex = 0;
        private int dynamicRepeatCounter = 0;
        private bool isSubscribed = false;
        private bool isCompletingQuest = false;

        public int CurrentQuestIndex => currentQuestIndex;
        public QuestData CurrentQuest => (currentQuestIndex >= 0 && currentQuestIndex < quests.Count) ? quests[currentQuestIndex] : null;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else { Destroy(gameObject); return; }

            InitializeQuests();
        }

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void SubscribeEvents()
        {
            if (isSubscribed) return;
            isSubscribed = true;

            GameEvents.OnItemHarvested += HandleItemHarvested;
            GameEvents.OnItemSold += HandleItemSold;
            GameEvents.OnZoneUnlocked += HandleZoneUnlocked;
            GameEvents.OnMoneyChanged += HandleMoneyChanged;
            ToolEquipmentController.OnToolUnlocked += HandleToolUnlocked;
        }

        private void UnsubscribeEvents()
        {
            if (!isSubscribed) return;
            isSubscribed = false;

            GameEvents.OnItemHarvested -= HandleItemHarvested;
            GameEvents.OnItemSold -= HandleItemSold;
            GameEvents.OnZoneUnlocked -= HandleZoneUnlocked;
            GameEvents.OnMoneyChanged -= HandleMoneyChanged;
            ToolEquipmentController.OnToolUnlocked -= HandleToolUnlocked;
        }

        private void Start()
        {
            RecalculateActiveQuestEconomy();
            CheckPreExistingConditions();
            NotifyCurrentQuest();
        }

        private void InitializeQuests()
        {
            quests.Clear();
            quests.Add(new QuestData("q1", "İlk Hasat", "Mor çiçek biç", 0, QuestType.HarvestCount, "", 10, QuestDifficulty.Easy, 0.35f, 8));
            quests.Add(new QuestData("q2", "Kasa Satışı", "Müşterilere ürün teslim et", 0, QuestType.SellCount, "", 8, QuestDifficulty.Easy, 0.40f, 6));
            quests.Add(new QuestData("q3", "Gül Bahçesini Aç ($30)", "Kırmızı gül tarlanı satın al", 0, QuestType.UnlockZone, "UnlockZone_Rose", 1, QuestDifficulty.Easy, 0.45f, 1));
            quests.Add(new QuestData("q4", "İlk Yardımcını Tut ($40)", "Bahçene otomatik hasatçı işçi kirala", 0, QuestType.UnlockZone, "UnlockZone_Worker1", 1, QuestDifficulty.Normal, 0.50f, 1));
            quests.Add(new QuestData("q5", "Arı Kovanını Kur ($55)", "Arıları getir ve bal kavanozları üret", 0, QuestType.UnlockZone, "UnlockZone_Beehive", 1, QuestDifficulty.Normal, 0.55f, 1));
            quests.Add(new QuestData("q6", "Sulama Fıskiyesini Aç ($75)", "Büyüme hızını artıran fıskiyeyi kur", 0, QuestType.UnlockZone, "UnlockZone_Sprinkler", 1, QuestDifficulty.Normal, 0.60f, 1));
            quests.Add(new QuestData("q7", "Altın Ayçiçeği Vadisini Aç ($100)", "Kuzey çayırında değerli ayçiçekleri ek", 0, QuestType.UnlockZone, "UnlockZone_Sunflower", 1, QuestDifficulty.Normal, 0.65f, 1));
            quests.Add(new QuestData("q8", "Uzman Çiftçiyi İşe Al ($130)", "Büyük tarlalar için 2. işçiyi tut", 0, QuestType.UnlockZone, "UnlockZone_Worker2", 1, QuestDifficulty.Hard, 0.70f, 1));
            quests.Add(new QuestData("q9", "Tatlı Çilek Bahçesini Aç ($180)", "En değerli meyve tarlasını satın al", 0, QuestType.UnlockZone, "UnlockZone_Strawberry", 1, QuestDifficulty.Hard, 0.75f, 1));
            quests.Add(new QuestData("q10", "Zenginlik Çeşmesini Aç ($250)", "Bahçene pasif para yağmuru kazandır", 0, QuestType.UnlockZone, "UnlockZone_Fountain", 1, QuestDifficulty.Hard, 0.80f, 1));
            quests.Add(new QuestData("q11", "Bahçe Zengini", "Cüzdanında nakit biriktir", 0, QuestType.ReachMoney, "", 600, QuestDifficulty.Hard, 0.85f, 400));

            for (int i = 0; i < quests.Count; i++)
            {
                ComputeQuestNumbers(quests[i], preserveExistingProgress: false);
            }
        }

        private void RecalculateActiveQuestEconomy()
        {
            if (CurrentQuest != null && !CurrentQuest.isCompleted && CurrentQuest.currentProgress == 0)
            {
                ComputeQuestNumbers(CurrentQuest, preserveExistingProgress: true);
            }
        }

        private void ComputeQuestNumbers(QuestData q, bool preserveExistingProgress)
        {
            if (q == null) return;

            var stats = PlayerStatsRuntime.Instance != null
                ? PlayerStatsRuntime.Instance
                : FindAnyObjectByType<PlayerStatsRuntime>();
            EconomyConfigSO config = stats != null ? stats.Config : UpgradeMath.GetFallbackConfig();

            float moveSpeed = stats != null ? stats.MoveSpeed : 6.5f;
            int stackCap = stats != null ? stats.StackCapacity : 35;
            float cutRadius = stats != null ? stats.CutRadius : 2.2f;
            float workerSpeed = stats != null ? stats.WorkerSpeed : 4.5f;
            int workerCap = stats != null ? stats.WorkerCapacity : 8;

            var zm = ZoneManager.Instance != null
                ? ZoneManager.Instance
                : FindAnyObjectByType<ZoneManager>();
            int activeWorkers = 0;
            if (zm != null)
            {
                if (zm.IsZoneUnlocked("UnlockZone_Worker1")) activeWorkers++;
                if (zm.IsZoneUnlocked("UnlockZone_Worker2")) activeWorkers++;
            }

            float expectedItemsPerMin = UpgradeMath.CalculateExpectedItemsPerMin(
                moveSpeed, stackCap, cutRadius, activeWorkers, workerSpeed, workerCap);

            bool rose = zm != null && zm.IsZoneUnlocked("UnlockZone_Rose");
            bool honey = zm != null && zm.IsZoneUnlocked("UnlockZone_Beehive");
            bool sunflower = zm != null && zm.IsZoneUnlocked("UnlockZone_Sunflower");
            bool strawberry = zm != null && zm.IsZoneUnlocked("UnlockZone_Strawberry");
            float avgUnitValue = UpgradeMath.CalculateAverageUnlockedCropValue(config, rose, honey, sunflower, strawberry);

            int cheapestUpgradeCost = stats != null ? stats.GetCheapestAvailableUpgradeCost() : 285;

            if (!preserveExistingProgress || q.targetAmount <= 1)
            {
                if (q.questType == QuestType.HarvestCount || q.questType == QuestType.SellCount)
                {
                    q.targetAmount = UpgradeMath.CalculateQuestTarget(
                        config, expectedItemsPerMin, q.questMinutes, q.difficulty, q.minTarget, stackCap);
                }
                else if (q.questType == QuestType.ReachMoney)
                {
                    int scaledMoneyTarget = Mathf.RoundToInt(cheapestUpgradeCost * 1.4f);
                    q.targetAmount = Mathf.Max(q.minTarget, UpgradeMath.RoundUpToSignificantDigits(scaledMoneyTarget, 2));
                }
            }

            // Ödül hesaplaması her zaman mevcut ekonomiye göre en ucuz upgrade maliyetinin %30-%100 aralığında tutulur
            int referenceCountForReward = (q.questType == QuestType.HarvestCount || q.questType == QuestType.SellCount)
                ? q.targetAmount
                : Mathf.Max(6, Mathf.RoundToInt(expectedItemsPerMin * q.questMinutes * 0.5f));

            q.rewardCash = UpgradeMath.CalculateQuestReward(
                config, referenceCountForReward, avgUnitValue, q.difficulty, cheapestUpgradeCost);

            if (q.questType == QuestType.HarvestCount)
            {
                q.title = $"{q.targetAmount} Çiçek Hasat Et";
            }
            else if (q.questType == QuestType.SellCount)
            {
                q.title = $"{q.targetAmount} Ürün Sat";
            }
            else if (q.questType == QuestType.ReachMoney)
            {
                q.title = $"Cüzdanda {NumberFormatter.FormatCash(q.targetAmount)} Topla";
            }

            q.currentProgress = Mathf.Clamp(q.currentProgress, 0, q.targetAmount);
        }

        private QuestData CreateNextDynamicQuest()
        {
            dynamicRepeatCounter++;
            QuestType type = (dynamicRepeatCounter % 2 == 1) ? QuestType.HarvestCount : QuestType.SellCount;
            QuestDifficulty diff = (dynamicRepeatCounter % 3) switch
            {
                0 => QuestDifficulty.Hard,
                2 => QuestDifficulty.Normal,
                _ => QuestDifficulty.Easy
            };
            float minutes = diff == QuestDifficulty.Hard ? 0.90f : (diff == QuestDifficulty.Normal ? 0.65f : 0.45f);
            int minT = diff == QuestDifficulty.Hard ? 18 : 10;

            QuestData q = new QuestData(
                $"dyn_{dynamicRepeatCounter}",
                "Hasat Görevi",
                "Bahçeden ürün topla ve sat",
                0,
                type,
                "",
                minT,
                diff,
                minutes,
                minT);

            ComputeQuestNumbers(q, preserveExistingProgress: false);
            return q;
        }

        private void CheckPreExistingConditions()
        {
            if (CurrentQuest == null || CurrentQuest.isCompleted) return;

            if (CurrentQuest.questType == QuestType.UnlockZone && ZoneManager.Instance != null)
            {
                if (ZoneManager.Instance.IsZoneUnlocked(CurrentQuest.targetTargetString))
                {
                    CurrentQuest.currentProgress = CurrentQuest.targetAmount;
                    CompleteCurrentQuest();
                }
            }
            else if (CurrentQuest.questType == QuestType.ReachMoney && EconomyManager.Instance != null)
            {
                CurrentQuest.currentProgress = Mathf.Clamp(EconomyManager.Instance.CurrentMoney, 0, CurrentQuest.targetAmount);
                if (EconomyManager.Instance.CurrentMoney >= CurrentQuest.targetAmount)
                {
                    CompleteCurrentQuest();
                }
            }
            else if (CurrentQuest.questType == QuestType.BuyTool && ToolEquipmentController.Instance != null)
            {
                if (!string.IsNullOrEmpty(CurrentQuest.targetTargetString) &&
                    ToolEquipmentController.Instance.IsToolUnlocked(CurrentQuest.targetTargetString))
                {
                    CurrentQuest.currentProgress = CurrentQuest.targetAmount;
                    CompleteCurrentQuest();
                }
            }
        }

        private void HandleItemHarvested(CropType crop, int count)
        {
            if (count <= 0 || CurrentQuest == null || CurrentQuest.isCompleted) return;
            if (CurrentQuest.questType != QuestType.HarvestCount) return;

            AdvanceProgress(count);
        }

        private void HandleItemSold(CropType crop, int amount, int earnedCash)
        {
            if (amount <= 0 || CurrentQuest == null || CurrentQuest.isCompleted) return;
            if (CurrentQuest.questType != QuestType.SellCount) return;

            AdvanceProgress(amount);
        }

        private void HandleZoneUnlocked(string zoneId)
        {
            if (CurrentQuest == null || CurrentQuest.isCompleted) return;
            if (CurrentQuest.questType != QuestType.UnlockZone) return;

            if (CurrentQuest.targetTargetString == zoneId)
            {
                CurrentQuest.currentProgress = CurrentQuest.targetAmount;
                CompleteCurrentQuest();
            }
        }

        private void HandleMoneyChanged(int totalMoney)
        {
            if (CurrentQuest == null || CurrentQuest.isCompleted) return;
            if (CurrentQuest.questType != QuestType.ReachMoney) return;

            CurrentQuest.currentProgress = Mathf.Clamp(totalMoney, 0, CurrentQuest.targetAmount);
            GameEvents.TriggerQuestProgressUpdated(CurrentQuest.title, CurrentQuest.currentProgress, CurrentQuest.targetAmount);

            if (totalMoney >= CurrentQuest.targetAmount)
            {
                CompleteCurrentQuest();
            }
        }

        private void HandleToolUnlocked(ToolDefinitionSO tool)
        {
            if (tool == null || CurrentQuest == null || CurrentQuest.isCompleted) return;
            if (CurrentQuest.questType != QuestType.BuyTool) return;

            if (string.IsNullOrEmpty(CurrentQuest.targetTargetString) || CurrentQuest.targetTargetString == tool.toolId)
            {
                CurrentQuest.currentProgress = CurrentQuest.targetAmount;
                CompleteCurrentQuest();
            }
        }

        private void AdvanceProgress(int delta)
        {
            if (CurrentQuest == null || CurrentQuest.isCompleted) return;

            CurrentQuest.currentProgress = Mathf.Clamp(CurrentQuest.currentProgress + delta, 0, CurrentQuest.targetAmount);
            GameEvents.TriggerQuestProgressUpdated(CurrentQuest.title, CurrentQuest.currentProgress, CurrentQuest.targetAmount);

            if (CurrentQuest.currentProgress >= CurrentQuest.targetAmount)
            {
                CompleteCurrentQuest();
            }
            else
            {
                NotifyCurrentQuest();
            }
        }

        public void CompleteCurrentQuest()
        {
            if (isCompletingQuest || CurrentQuest == null || CurrentQuest.isCompleted) return;
            isCompletingQuest = true;

            try
            {
                QuestData finished = CurrentQuest;
                finished.currentProgress = finished.targetAmount;
                finished.isCompleted = true;

                GameEvents.TriggerQuestCompleted(finished.questId);

                TriggerRewardDelivery(finished);
                OnQuestCompleted?.Invoke(finished);

                AdvanceToNextQuest();
                SaveSystem.Instance?.SaveGame();
                NotifyCurrentQuest();
            }
            finally
            {
                isCompletingQuest = false;
            }

            // Zincirleme görev kontrolü (stack-safe)
            CheckPreExistingConditions();
        }

        private void TriggerRewardDelivery(QuestData finished)
        {
            if (finished == null || finished.isClaimed) return;

            int reward = finished.rewardCash;
            if (QuestCompletePopup.Instance != null)
            {
                QuestCompletePopup.Instance.EnqueuePopup(finished.title, reward, () =>
                {
                    ClaimRewardOnce(finished);
                });
            }
            else if (UIManager.Instance != null)
            {
                ClaimRewardOnce(finished);
                UIManager.Instance.ShowCelebrationPopup(finished.title, reward);
            }
            else
            {
                ClaimRewardOnce(finished);
            }
        }

        private void ClaimRewardOnce(QuestData quest)
        {
            if (quest == null || quest.isClaimed) return;
            quest.isClaimed = true;

            if (EconomyManager.Instance != null && quest.rewardCash > 0)
            {
                EconomyManager.Instance.AddMoney(quest.rewardCash);
            }

            SaveSystem.Instance?.SaveGame();
        }

        private void AdvanceToNextQuest()
        {
            currentQuestIndex++;
            if (currentQuestIndex >= quests.Count)
            {
                quests.Add(CreateNextDynamicQuest());
            }
            else
            {
                ComputeQuestNumbers(quests[currentQuestIndex], preserveExistingProgress: false);
            }
        }

        public void LoadQuestIndex(int index)
        {
            LoadQuestState(index, 0, 0, 0);
        }

        /// <summary>
        /// Kayıtlı görev indeksini, aktif ilerlemeyi ve dinamik görev sayacını tutarlı şekilde geri yükler.
        /// </summary>
        public void LoadQuestState(int index, int savedProgress, int savedDynamicCounter, int pendingUnclaimedReward)
        {
            dynamicRepeatCounter = Mathf.Max(0, savedDynamicCounter);

            while (index >= quests.Count)
            {
                quests.Add(CreateNextDynamicQuest());
            }

            currentQuestIndex = Mathf.Clamp(index, 0, quests.Count - 1);
            for (int i = 0; i < currentQuestIndex; i++)
            {
                quests[i].isCompleted = true;
                quests[i].isClaimed = true;
                quests[i].currentProgress = quests[i].targetAmount;
            }

            if (CurrentQuest != null)
            {
                ComputeQuestNumbers(CurrentQuest, preserveExistingProgress: false);
                CurrentQuest.currentProgress = Mathf.Clamp(savedProgress, 0, CurrentQuest.targetAmount);
                CurrentQuest.isCompleted = false;
                CurrentQuest.isClaimed = false;
            }

            // Eğer önceki oturumda popup açıkken çıkıldıysa ödülü güvenli şekilde teslim et
            if (pendingUnclaimedReward > 0 && EconomyManager.Instance != null)
            {
                MarkPendingRewardsClaimed();
                EconomyManager.Instance.AddMoney(pendingUnclaimedReward);
                SaveSystem.Instance?.SaveGame();
            }

            NotifyCurrentQuest();
            CheckPreExistingConditions();
        }

        public int GetCurrentProgress()
        {
            return CurrentQuest != null ? Mathf.Clamp(CurrentQuest.currentProgress, 0, CurrentQuest.targetAmount) : 0;
        }

        public int GetDynamicRepeatCounter() => dynamicRepeatCounter;

        public int GetPendingUnclaimedRewardSum()
        {
            int sum = 0;
            for (int i = 0; i < quests.Count; i++)
            {
                if (quests[i].isCompleted && !quests[i].isClaimed)
                {
                    sum += quests[i].rewardCash;
                }
            }
            return sum;
        }

        public void MarkPendingRewardsClaimed()
        {
            for (int i = 0; i < quests.Count; i++)
            {
                if (quests[i].isCompleted && !quests[i].isClaimed)
                {
                    quests[i].isClaimed = true;
                }
            }
        }

        private void NotifyCurrentQuest()
        {
            OnQuestUpdated?.Invoke(CurrentQuest);

            if (UIManager.Instance != null && CurrentQuest != null)
            {
                string progressText = (CurrentQuest.targetAmount > 1)
                    ? $" ({CurrentQuest.currentProgress}/{CurrentQuest.targetAmount})"
                    : "";
                UIManager.Instance.UpdateMilestone($"GÖREV: {CurrentQuest.title}{progressText} | +{NumberFormatter.FormatCash(CurrentQuest.rewardCash)}");
            }
        }
    }
}
