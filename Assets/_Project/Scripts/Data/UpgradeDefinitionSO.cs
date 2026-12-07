using UnityEngine;
using GardenArcade.Core;

namespace GardenArcade.Data
{
    public enum GameStatType
    {
        MoveSpeed,
        CutRadius,
        HarvestRate,
        StackCapacity,
        WorkerSpeed,
        WorkerCapacity,
        IncomeMultiplier
    }

    /// <summary>
    /// Modüler yükseltme tanımı (ScriptableObject).
    /// Tüm hesaplamaları tek merkez olan EconomyConfigSO / UpgradeMath üzerinden yapar.
    /// </summary>
    [CreateAssetMenu(fileName = "NewUpgradeDefinition", menuName = "GardenArcade/Upgrades/Upgrade Definition", order = 6)]
    public class UpgradeDefinitionSO : ScriptableObject
    {
        [Header("Yükseltme Bilgisi")]
        public GameStatType statType;
        public string statName = "Koşu Hızı";
        public string statIcon = "";
        public EconomyConfigSO economyConfig;

        public int MaxLevel
        {
            get
            {
                EconomyConfigSO cfg = economyConfig != null ? economyConfig : UpgradeMath.GetFallbackConfig();
                StatUpgradeRule rule = cfg.GetRule(statType);
                return rule != null ? rule.maxLevel : 50;
            }
        }

        public int GetCost(int level)
        {
            EconomyConfigSO cfg = economyConfig != null ? economyConfig : UpgradeMath.GetFallbackConfig();
            return UpgradeMath.CalculateCost(cfg.GetRule(statType), level);
        }

        public float GetValue(int level)
        {
            EconomyConfigSO cfg = economyConfig != null ? economyConfig : UpgradeMath.GetFallbackConfig();
            return UpgradeMath.CalculateValue(cfg.GetRule(statType), level);
        }
    }
}
