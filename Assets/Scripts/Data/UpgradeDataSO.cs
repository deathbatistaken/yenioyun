using UnityEngine;
using GardenArcade.Core;

namespace GardenArcade.Data
{
    public enum StatType
    {
        PlayerMoveSpeed,
        BackpackCapacity,
        WorkerSpeed,
        ToolCutRadius
    }

    /// <summary>
    /// Eski StatType API'si ile geriye dönük uyumluluk sağlayan sarmalayıcı.
    /// Elle girilmiş değer tabloları kaldırılmıştır; tüm değerler UpgradeMath / EconomyConfig üzerinden hesaplanır.
    /// </summary>
    [CreateAssetMenu(fileName = "UpgradeData", menuName = "GardenArcade/Upgrade Data")]
    public class UpgradeDataSO : ScriptableObject
    {
        public StatType statType;
        public string statName = "Koşu Hızı";
        public string statIcon = "";
        public EconomyConfigSO economyConfig;

        public GameStatType MappedStatType => statType switch
        {
            StatType.PlayerMoveSpeed => GameStatType.MoveSpeed,
            StatType.BackpackCapacity => GameStatType.StackCapacity,
            StatType.WorkerSpeed => GameStatType.WorkerSpeed,
            StatType.ToolCutRadius => GameStatType.CutRadius,
            _ => GameStatType.MoveSpeed
        };

        public int MaxLevel
        {
            get
            {
                var cfg = economyConfig != null ? economyConfig : UpgradeMath.GetFallbackConfig();
                var rule = cfg.GetRule(MappedStatType);
                return rule != null ? rule.maxLevel : 50;
            }
        }

        public int GetCost(int currentLevel)
        {
            var cfg = economyConfig != null ? economyConfig : UpgradeMath.GetFallbackConfig();
            return UpgradeMath.CalculateCost(cfg.GetRule(MappedStatType), currentLevel);
        }

        public float GetValue(int currentLevel)
        {
            var cfg = economyConfig != null ? economyConfig : UpgradeMath.GetFallbackConfig();
            return UpgradeMath.CalculateValue(cfg.GetRule(MappedStatType), currentLevel);
        }
    }
}
