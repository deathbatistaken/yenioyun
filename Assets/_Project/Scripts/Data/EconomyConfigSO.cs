using System;
using System.Collections.Generic;
using UnityEngine;
using GardenArcade.Harvesting;

namespace GardenArcade.Data
{
    public enum StatFormulaType
    {
        Linear = 0,              // Value(L) = Base + Step * L
        Multiplier = 1,          // Value(L) = Base * (1 + k * L)
        BoundedExponential = 2   // Value(L) = Base + Max * (1 - e^(-L / tau))
    }

    public enum QuestDifficulty
    {
        Easy = 0,
        Normal = 1,
        Hard = 2
    }

    [Serializable]
    public class StatUpgradeRule
    {
        public GameStatType statType;
        public string displayName;
        public string unitSuffix;
        public StatFormulaType formulaType = StatFormulaType.Linear;

        [Header("Maliyet Parametreleri: Cost(L) = ceil(BaseCost * r^L)")]
        [Min(1)] public int maxLevel = 50;
        [Min(10)] public float baseCost = 260f;
        [Range(1.12f, 1.18f)] public float costGrowthRate = 1.138f;
        [Range(2, 3)] public int significantDigits = 3;

        [Header("Kazanç Formül Katsayıları")]
        public float baseValue = 1f;
        [Tooltip("Lineer için Step, Çarpan için k oranı")]
        public float stepOrRate = 1f;
        [Tooltip("Sınırlı azalan getiri için maksimum bonus (Max)")]
        public float maxBonus = 5f;
        [Tooltip("Sınırlı azalan getiri için zaman sabiti (tau)")]
        public float decayTau = 16f;

        [Header("Gelir Etki Ağırlığı (Payback Tahmini)")]
        [Min(0.05f)] public float incomeSensitivity = 0.25f;
    }

    [Serializable]
    public class CropEconomyEntry
    {
        public CropType cropType;
        public int unitPrice = 15;
    }

    /// <summary>
    /// Tüm yükseltme, ekonomi ve görev dengesi katsayılarını tek merkezde tutan ScriptableObject yapılandırması.
    /// <para><b>Matematiksel Formüller:</b></para>
    /// <list type="bullet">
    /// <item>Maliyet: <c>Cost(L) = RoundSig(ceil(BaseCost * r^L), 2..3)</c>, <c>r in [1.12, 1.18]</c></item>
    /// <item>Lineer Stat: <c>Value(L) = Base + Step * L</c></item>
    /// <item>Çarpan Stat: <c>Value(L) = Base * (1 + k * L)</c></item>
    /// <item>Sınırlı Stat: <c>Value(L) = Base + Max * (1 - e^(-L / tau))</c></item>
    /// <item>Payback: <c>Payback(L) = Cost(L) / DeltaIncomePerSec(L)</c></item>
    /// <item>Görev Hedefi: <c>Target = max(MinTarget, round(ExpectedItemsPerMin * QuestMinutes * DifficultyMult))</c></item>
    /// <item>Görev Ödülü: <c>Reward = clamp(round(Target * AvgUnitValue * RewardMult), 0.30 * MinUpgradeCost, 1.00 * MinUpgradeCost)</c></item>
    /// </list>
    /// </summary>
    [CreateAssetMenu(fileName = "EconomyConfig", menuName = "GardenArcade/Economy/Economy Config", order = 0)]
    public class EconomyConfigSO : ScriptableObject
    {
        [Header("Yükseltme Kuralları")]
        public List<StatUpgradeRule> statRules = new List<StatUpgradeRule>();

        [Header("Ürün Birim Değerleri")]
        public List<CropEconomyEntry> cropPrices = new List<CropEconomyEntry>();

        [Header("Aktif Ekonomi Tabanı")]
        public float baseActiveIncomePerSec = 11.2f;
        public float earlyIncomeGrowthPerLevel = 1.042f;
        public float midIncomeGrowthPerLevel = 1.055f;
        public float lateIncomeGrowthPerLevel = 1.118f;
        public int earlyMaxLevel = 10;
        public int midMaxLevel = 25;

        [Header("Görev Formül Katsayıları")]
        public float easyTargetMultiplier = 0.6f;
        public float normalTargetMultiplier = 1.0f;
        public float hardTargetMultiplier = 1.5f;

        public float easyRewardMultiplier = 1.2f;
        public float normalRewardMultiplier = 1.5f;
        public float hardRewardMultiplier = 2.0f;

        [Range(0.1f, 1.0f)] public float minQuestRewardToUpgradeRatio = 0.30f;
        [Range(0.3f, 2.0f)] public float maxQuestRewardToUpgradeRatio = 1.00f;

        [Header("Pacing Hedef Aralıkları (Saniye)")]
        public float earlyMinSec = 20f;
        public float earlyMaxSec = 60f;
        public float midMinSec = 60f;
        public float midMaxSec = 180f;
        public float lateMinSec = 180f;
        public float lateMaxSec = 360f;

        public void PopulateDefaultsIfEmpty()
        {
            if (statRules == null) statRules = new List<StatUpgradeRule>();
            if (statRules.Count == 0)
            {
                statRules.Add(new StatUpgradeRule
                {
                    statType = GameStatType.MoveSpeed,
                    displayName = "OYUNCU HIZI",
                    unitSuffix = "m/s",
                    formulaType = StatFormulaType.BoundedExponential,
                    maxLevel = 50,
                    baseCost = 250f,
                    costGrowthRate = 1.135f,
                    significantDigits = 3,
                    baseValue = 6.5f,
                    maxBonus = 6.0f,
                    decayTau = 16f,
                    incomeSensitivity = 0.30f
                });

                statRules.Add(new StatUpgradeRule
                {
                    statType = GameStatType.StackCapacity,
                    displayName = "SIRT KAPASİTESİ",
                    unitSuffix = "",
                    formulaType = StatFormulaType.Linear,
                    maxLevel = 50,
                    baseCost = 265f,
                    costGrowthRate = 1.137f,
                    significantDigits = 3,
                    baseValue = 35f,
                    stepOrRate = 4f,
                    incomeSensitivity = 0.25f
                });

                statRules.Add(new StatUpgradeRule
                {
                    statType = GameStatType.CutRadius,
                    displayName = "TIRPAN MENZİLİ",
                    unitSuffix = "m",
                    formulaType = StatFormulaType.BoundedExponential,
                    maxLevel = 50,
                    baseCost = 280f,
                    costGrowthRate = 1.138f,
                    significantDigits = 3,
                    baseValue = 0f,
                    maxBonus = 3.2f,
                    decayTau = 18f,
                    incomeSensitivity = 0.22f
                });

                statRules.Add(new StatUpgradeRule
                {
                    statType = GameStatType.WorkerSpeed,
                    displayName = "YARDIMCI İŞÇİ HIZI",
                    unitSuffix = "m/s",
                    formulaType = StatFormulaType.Multiplier,
                    maxLevel = 50,
                    baseCost = 295f,
                    costGrowthRate = 1.138f,
                    significantDigits = 3,
                    baseValue = 4.5f,
                    stepOrRate = 0.05f,
                    incomeSensitivity = 0.28f
                });

                statRules.Add(new StatUpgradeRule
                {
                    statType = GameStatType.WorkerCapacity,
                    displayName = "İŞÇİ KAPASİTESİ",
                    unitSuffix = "",
                    formulaType = StatFormulaType.Linear,
                    maxLevel = 50,
                    baseCost = 300f,
                    costGrowthRate = 1.137f,
                    significantDigits = 3,
                    baseValue = 8f,
                    stepOrRate = 2f,
                    incomeSensitivity = 0.24f
                });

                statRules.Add(new StatUpgradeRule
                {
                    statType = GameStatType.IncomeMultiplier,
                    displayName = "SATIŞ ÇARPANI",
                    unitSuffix = "x",
                    formulaType = StatFormulaType.Multiplier,
                    maxLevel = 50,
                    baseCost = 315f,
                    costGrowthRate = 1.137f,
                    significantDigits = 3,
                    baseValue = 1.0f,
                    stepOrRate = 0.06f,
                    incomeSensitivity = 0.35f
                });
            }

            if (cropPrices == null) cropPrices = new List<CropEconomyEntry>();
            if (cropPrices.Count == 0)
            {
                cropPrices.Add(new CropEconomyEntry { cropType = CropType.PurpleFlower, unitPrice = 15 });
                cropPrices.Add(new CropEconomyEntry { cropType = CropType.RedRose, unitPrice = 25 });
                cropPrices.Add(new CropEconomyEntry { cropType = CropType.HoneyJar, unitPrice = 40 });
                cropPrices.Add(new CropEconomyEntry { cropType = CropType.Sunflower, unitPrice = 60 });
                cropPrices.Add(new CropEconomyEntry { cropType = CropType.Strawberry, unitPrice = 85 });
            }
        }

        public StatUpgradeRule GetRule(GameStatType type)
        {
            PopulateDefaultsIfEmpty();
            for (int i = 0; i < statRules.Count; i++)
            {
                if (statRules[i] != null && statRules[i].statType == type)
                    return statRules[i];
            }
            return null;
        }

        public int GetCropPrice(CropType cropType)
        {
            PopulateDefaultsIfEmpty();
            for (int i = 0; i < cropPrices.Count; i++)
            {
                if (cropPrices[i] != null && cropPrices[i].cropType == cropType)
                    return cropPrices[i].unitPrice;
            }
            return 15;
        }
    }
}

