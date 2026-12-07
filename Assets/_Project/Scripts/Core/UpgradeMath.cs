using System;
using UnityEngine;
using GardenArcade.Data;
using GardenArcade.Harvesting;

namespace GardenArcade.Core
{
    /// <summary>
    /// GardenArcade Ekonomi, Yükseltme ve Görev Matematik Motoru.
    /// <para><b>Kullanılan Formüller ve Başlangıç Katsayıları:</b></para>
    /// <list type="bullet">
    /// <item><b>Maliyet:</b> <c>Cost(L) = RoundSig(ceil(BaseCost * r^L), 3)</c>, <c>r in [1.12, 1.18]</c>
    /// (MoveSpeed: Base=250, r=1.135; StackCapacity: Base=265, r=1.137; CutRadius: Base=280, r=1.138;
    /// WorkerSpeed: Base=295, r=1.138; WorkerCapacity: Base=300, r=1.137; IncomeMultiplier: Base=315, r=1.137)</item>
    /// <item><b>Lineer Kazanç (StackCapacity, WorkerCapacity):</b> <c>Value(L) = Base + Step * L</c>
    /// (Stack: Base=35, Step=4; WorkerCap: Base=8, Step=2)</item>
    /// <item><b>Çarpan Kazanç (WorkerSpeed, IncomeMultiplier):</b> <c>Value(L) = Base * (1 + k * L)</c>
    /// (WorkerSpeed: Base=4.5, k=0.05; Income: Base=1.0, k=0.06)</item>
    /// <item><b>Sınırlı Azalan Getiri (MoveSpeed, CutRadius):</b> <c>Value(L) = Base + Max * (1 - e^(-L / tau))</c>
    /// (MoveSpeed: Base=6.5, Max=6.0, tau=16; CutRadius Bonus: Base=0, Max=3.2, tau=18)</item>
    /// <item><b>Geri Ödeme / Pacing:</b> <c>Payback(L) = Cost(L) / DeltaIncomePerSec(L)</c>,
    /// Hedefler: Erken(1-10)=20-60sn, Orta(10-25)=60-180sn, İleri(25+)=180-360sn</item>
    /// <item><b>Görev Hedefi:</b> <c>Target = max(MinTarget, round(ExpectedItemsPerMin * QuestMinutes * Zorluk))</c>
    /// (Kolay=0.6, Orta=1.0, Zor=1.5)</item>
    /// <item><b>Görev Ödülü:</b> <c>Reward = clamp(round(Target * AvgUnitValue * RewardMult), 0.30 * MinUpgradeCost, 1.00 * MinUpgradeCost)</c>
    /// (Kolay=1.2, Orta=1.5, Zor=2.0)</item>
    /// </list>
    /// </summary>
    public static class UpgradeMath
    {
        private static EconomyConfigSO cachedFallbackConfig;

        public static EconomyConfigSO GetFallbackConfig()
        {
            if (cachedFallbackConfig == null)
            {
                cachedFallbackConfig = ScriptableObject.CreateInstance<EconomyConfigSO>();
                cachedFallbackConfig.PopulateDefaultsIfEmpty();
            }
            return cachedFallbackConfig;
        }

        /// <summary>
        /// Pozitif sayıyı belirtilen anlamlı hane sayısına (2-3) yukarı yuvarlar ve monoton artışı korur.
        /// </summary>
        public static int RoundUpToSignificantDigits(double value, int sigDigits = 3)
        {
            if (value <= 0d) return 0;
            sigDigits = Mathf.Clamp(sigDigits, 2, 3);
            double magnitude = Math.Floor(Math.Log10(value));
            double scale = Math.Pow(10d, magnitude - sigDigits + 1);
            if (scale <= 1d) return (int)Math.Ceiling(value);
            return (int)(Math.Ceiling(value / scale) * scale);
        }

        public static int CalculateCost(StatUpgradeRule rule, int currentLevel)
        {
            if (rule == null) return -1;
            if (currentLevel >= rule.maxLevel) return -1;

            int levelForFormula = Mathf.Max(0, currentLevel);
            double r = Mathf.Clamp(rule.costGrowthRate, 1.12f, 1.18f);
            double raw = Math.Ceiling(rule.baseCost * Math.Pow(r, levelForFormula));
            int rounded = RoundUpToSignificantDigits(raw, rule.significantDigits);
            return Mathf.Max(10, rounded);
        }

        public static float CalculateValue(StatUpgradeRule rule, int level)
        {
            if (rule == null) return 0f;
            int L = Mathf.Clamp(level, 0, rule.maxLevel);

            switch (rule.formulaType)
            {
                case StatFormulaType.Linear:
                    return rule.baseValue + (rule.stepOrRate * L);

                case StatFormulaType.Multiplier:
                    return rule.baseValue * (1f + (rule.stepOrRate * L));

                case StatFormulaType.BoundedExponential:
                    float tau = Mathf.Max(0.1f, rule.decayTau);
                    return rule.baseValue + (rule.maxBonus * (1f - Mathf.Exp(-L / tau)));

                default:
                    return rule.baseValue;
            }
        }

        public static float CalculateDelta(StatUpgradeRule rule, int currentLevel)
        {
            if (rule == null || currentLevel >= rule.maxLevel) return 0f;
            return CalculateValue(rule, currentLevel + 1) - CalculateValue(rule, currentLevel);
        }

        /// <summary>
        /// Belirtilen ilerleme seviyesindeki aktif oyuncunun saniyelik gelir beklentisini hesaplar.
        /// </summary>
        public static float EstimateActiveIncomePerSec(EconomyConfigSO config, int progressionLevel)
        {
            if (config == null) config = GetFallbackConfig();
            int L = Mathf.Max(0, progressionLevel);

            if (L <= config.earlyMaxLevel)
            {
                return config.baseActiveIncomePerSec * Mathf.Pow(config.earlyIncomeGrowthPerLevel, L);
            }
            if (L <= config.midMaxLevel)
            {
                float atEarlyEnd = config.baseActiveIncomePerSec * Mathf.Pow(config.earlyIncomeGrowthPerLevel, config.earlyMaxLevel);
                return atEarlyEnd * Mathf.Pow(config.midIncomeGrowthPerLevel, L - config.earlyMaxLevel);
            }

            float atMidEnd = config.baseActiveIncomePerSec
                             * Mathf.Pow(config.earlyIncomeGrowthPerLevel, config.earlyMaxLevel)
                             * Mathf.Pow(config.midIncomeGrowthPerLevel, config.midMaxLevel - config.earlyMaxLevel);
            return atMidEnd * Mathf.Pow(config.lateIncomeGrowthPerLevel, L - config.midMaxLevel);
        }

        /// <summary>
        /// L -> L+1 yükseltmesinin getirdiği marjinal saniyelik gelir artışı (ΔIncomePerSec).
        /// </summary>
        public static float EstimateDeltaIncomePerSec(EconomyConfigSO config, StatUpgradeRule rule, int level)
        {
            if (config == null) config = GetFallbackConfig();
            if (rule == null) return 1f;

            float baseIncome = EstimateActiveIncomePerSec(config, level);
            float curVal = Mathf.Max(0.01f, CalculateValue(rule, level));
            float deltaVal = Mathf.Max(0.0001f, CalculateDelta(rule, level));
            float relGain = (rule.statType == GameStatType.CutRadius)
                ? deltaVal / (2.2f + curVal)
                : deltaVal / curVal;

            // Ekonomi katkısı (aktif toplama + satış + açılan bölgeler sinerjisi)
            float effectiveDelta = baseIncome * Mathf.Max(0.04f, relGain * (1f + rule.incomeSensitivity));
            return Mathf.Max(0.1f, effectiveDelta);
        }

        /// <summary>
        /// Bir sonraki yükseltmeye kadar geçen süre (Cost / IncomePerSec) ve marjinal geri ödeme süresi.
        /// </summary>
        public static float CalculateTimeToUpgradeSeconds(EconomyConfigSO config, StatUpgradeRule rule, int level)
        {
            int cost = CalculateCost(rule, level);
            if (cost <= 0) return 0f;
            float incomePerSec = Mathf.Max(0.1f, EstimateActiveIncomePerSec(config, level));
            return cost / incomePerSec;
        }

        public static float CalculatePaybackSeconds(EconomyConfigSO config, StatUpgradeRule rule, int level)
        {
            int cost = CalculateCost(rule, level);
            if (cost <= 0) return 0f;
            float deltaIncome = EstimateDeltaIncomePerSec(config, rule, level);
            return cost / Mathf.Max(0.1f, deltaIncome);
        }

        /// <summary>
        /// Oyuncunun anlık statları ve açık tarla sayısına göre dakikada beklenen ürün toplama/satma kapasitesi.
        /// Bölüm 5 (QuestManager) ile aynı kaynaktan beslenir.
        /// </summary>
        public static float CalculateExpectedItemsPerMin(
            float moveSpeed,
            int stackCapacity,
            float cutRadius,
            int activeWorkerCount,
            float workerSpeed,
            int workerCapacity)
        {
            // Aktif oyuncunun bir tur süresi: tarlaya gidiş + biçme + tezgaha dönüş + boşaltma
            float tripDistance = 15f;
            float travelTime = tripDistance / Mathf.Max(2f, moveSpeed);
            float harvestRatePerSec = 3.2f + Mathf.Max(0f, cutRadius - 2.2f) * 0.9f;
            int realisticBatch = Mathf.Clamp(stackCapacity, 8, 45);
            float harvestTime = realisticBatch / harvestRatePerSec;
            float unloadTime = realisticBatch * 0.08f;
            float cycleSec = Mathf.Max(5f, travelTime + harvestTime + unloadTime);
            float playerItemsPerMin = (realisticBatch / cycleSec) * 60f;

            // İşçilerin katkısı
            float workerItemsPerMin = 0f;
            if (activeWorkerCount > 0)
            {
                float wTrip = 14f / Mathf.Max(1.5f, workerSpeed);
                float wCycle = Mathf.Max(6f, wTrip + workerCapacity * 0.35f);
                workerItemsPerMin = activeWorkerCount * (workerCapacity / wCycle) * 60f;
            }

            return Mathf.Clamp(playerItemsPerMin + workerItemsPerMin, 18f, 220f);
        }

        public static float GetDifficultyTargetMultiplier(EconomyConfigSO config, QuestDifficulty difficulty)
        {
            if (config == null) config = GetFallbackConfig();
            return difficulty switch
            {
                QuestDifficulty.Easy => config.easyTargetMultiplier,
                QuestDifficulty.Hard => config.hardTargetMultiplier,
                _ => config.normalTargetMultiplier
            };
        }

        public static float GetDifficultyRewardMultiplier(EconomyConfigSO config, QuestDifficulty difficulty)
        {
            if (config == null) config = GetFallbackConfig();
            return difficulty switch
            {
                QuestDifficulty.Easy => config.easyRewardMultiplier,
                QuestDifficulty.Hard => config.hardRewardMultiplier,
                _ => config.normalRewardMultiplier
            };
        }

        /// <summary>
        /// Bölüm 5 Görev Hedefi Formülü:
        /// Target = max(MinTarget, round(ExpectedItemsPerMin * QuestMinutes * DifficultyMult)),
        /// ayrıca oyuncunun kapasite ve görev süresi ile ulaşılabilir üst sınıra kırpılır.
        /// </summary>
        public static int CalculateQuestTarget(
            EconomyConfigSO config,
            float expectedItemsPerMin,
            float questMinutes,
            QuestDifficulty difficulty,
            int minTarget,
            int playerCapacity)
        {
            float mult = GetDifficultyTargetMultiplier(config, difficulty);
            int rawTarget = Mathf.RoundToInt(expectedItemsPerMin * Mathf.Max(0.15f, questMinutes) * mult);
            // Görev hedefi görev süresinde oyuncunun mevcut kapasite/hızı ile makul turlarda ulaşılabilir kalır
            int reachableUpperBound = Mathf.Max(minTarget, Mathf.RoundToInt(expectedItemsPerMin * Mathf.Max(0.25f, questMinutes) * 1.65f));
            return Mathf.Clamp(Mathf.Max(minTarget, rawTarget), minTarget, Mathf.Max(minTarget, Mathf.Min(reachableUpperBound, Mathf.Max(minTarget, playerCapacity * 4))));
        }

        /// <summary>
        /// Bölüm 5 Görev Ödülü Formülü:
        /// Reward = round(Target * AvgUnitValue * RewardMult),
        /// mevcut en ucuz yükseltme maliyetinin [%30, %100] aralığına tavanlanır.
        /// </summary>
        public static int CalculateQuestReward(
            EconomyConfigSO config,
            int target,
            float avgUnitValue,
            QuestDifficulty difficulty,
            int cheapestUpgradeCost)
        {
            if (config == null) config = GetFallbackConfig();
            float rMult = GetDifficultyRewardMultiplier(config, difficulty);
            int rawReward = Mathf.RoundToInt(target * Mathf.Max(1f, avgUnitValue) * rMult);

            if (cheapestUpgradeCost > 0)
            {
                int minCap = Mathf.Max(10, Mathf.RoundToInt(cheapestUpgradeCost * config.minQuestRewardToUpgradeRatio));
                int maxCap = Mathf.Max(minCap, Mathf.RoundToInt(cheapestUpgradeCost * config.maxQuestRewardToUpgradeRatio));
                return Mathf.Clamp(rawReward, minCap, maxCap);
            }

            return Mathf.Max(10, rawReward);
        }

        public static float CalculateAverageUnlockedCropValue(EconomyConfigSO config, bool roseUnlocked, bool honeyUnlocked, bool sunflowerUnlocked, bool strawberryUnlocked)
        {
            if (config == null) config = GetFallbackConfig();
            int sum = config.GetCropPrice(CropType.PurpleFlower);
            int count = 1;
            if (roseUnlocked) { sum += config.GetCropPrice(CropType.RedRose); count++; }
            if (honeyUnlocked) { sum += config.GetCropPrice(CropType.HoneyJar); count++; }
            if (sunflowerUnlocked) { sum += config.GetCropPrice(CropType.Sunflower); count++; }
            if (strawberryUnlocked) { sum += config.GetCropPrice(CropType.Strawberry); count++; }
            return (float)sum / count;
        }
    }
}

