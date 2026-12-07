using System.Collections.Generic;
using UnityEngine;
using GardenArcade.Data;

namespace GardenArcade.Core
{
    /// <summary>
    /// Oyuncunun çalışma anındaki tüm dinamik stat'larını (Hız, Kesme Yarıçapı, Çanta Kapasitesi, İşçi Gücü)
    /// EconomyConfigSO ve UpgradeMath üzerinden hesaplayan tek doğruluk kaynağı (Single Source of Truth).
    /// Kayıtlı oyun seviyeleri (0..50) korunur ve değerler matematiksel formüllerle belirlenir.
    /// </summary>
    public class PlayerStatsRuntime : MonoBehaviour
    {
        public static PlayerStatsRuntime Instance { get; private set; }

        [Header("Tekil Ekonomi & Denge Yapılandırması")]
        [SerializeField] private EconomyConfigSO economyConfig;
        [SerializeField] private ToolDefinitionSO currentTool;

        private readonly Dictionary<GameStatType, int> upgradeLevels = new Dictionary<GameStatType, int>();

        public EconomyConfigSO Config
        {
            get
            {
                if (economyConfig == null)
                {
                    economyConfig = UpgradeMath.GetFallbackConfig();
                }
                return economyConfig;
            }
        }

        public float MoveSpeed => GetStatValue(GameStatType.MoveSpeed, 6.5f);
        public float CutRadius => (currentTool != null ? currentTool.cutRadius : 2.2f) + GetStatValue(GameStatType.CutRadius, 0f);
        public float HarvestPower => (currentTool != null ? currentTool.harvestPower : 1.0f);
        public int StackCapacity => Mathf.RoundToInt(GetStatValue(GameStatType.StackCapacity, 35f));
        public float WorkerSpeed => GetStatValue(GameStatType.WorkerSpeed, 4.5f);
        public int WorkerCapacity => Mathf.RoundToInt(GetStatValue(GameStatType.WorkerCapacity, 8f));
        public float IncomeMultiplier => GetStatValue(GameStatType.IncomeMultiplier, 1.0f);

        public ToolDefinitionSO CurrentTool => currentTool;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else { Destroy(gameObject); return; }

            Config.PopulateDefaultsIfEmpty();
            InitializeLevels();
        }

        public void SetEconomyConfig(EconomyConfigSO config)
        {
            if (config != null)
            {
                economyConfig = config;
                economyConfig.PopulateDefaultsIfEmpty();
            }
        }

        private void InitializeLevels()
        {
            foreach (GameStatType type in System.Enum.GetValues(typeof(GameStatType)))
            {
                if (!upgradeLevels.ContainsKey(type))
                {
                    upgradeLevels[type] = 0;
                }
            }
        }

        public StatUpgradeRule GetRule(GameStatType type)
        {
            return Config.GetRule(type);
        }

        public int GetLevel(GameStatType type)
        {
            return upgradeLevels.TryGetValue(type, out int lvl) ? lvl : 0;
        }

        public int GetMaxLevel(GameStatType type)
        {
            StatUpgradeRule rule = GetRule(type);
            return rule != null ? rule.maxLevel : 50;
        }

        public int GetUpgradeCost(GameStatType type)
        {
            StatUpgradeRule rule = GetRule(type);
            if (rule == null) return -1;
            return UpgradeMath.CalculateCost(rule, GetLevel(type));
        }

        public float GetStatValueAtLevel(GameStatType type, int level)
        {
            StatUpgradeRule rule = GetRule(type);
            return rule != null ? UpgradeMath.CalculateValue(rule, level) : 0f;
        }

        /// <summary>
        /// Mevcut seviyelerde satın alınabilecek en ucuz yükseltme maliyetini döndürür.
        /// Bölüm 5 görev ödülü tavanlamasında kullanılır.
        /// </summary>
        public int GetCheapestAvailableUpgradeCost()
        {
            GameStatType[] activeUpgrades =
            {
                GameStatType.MoveSpeed,
                GameStatType.StackCapacity,
                GameStatType.CutRadius,
                GameStatType.WorkerSpeed,
                GameStatType.WorkerCapacity
            };

            int cheapest = int.MaxValue;
            for (int i = 0; i < activeUpgrades.Length; i++)
            {
                int c = GetUpgradeCost(activeUpgrades[i]);
                if (c > 0 && c < cheapest)
                {
                    cheapest = c;
                }
            }
            return cheapest == int.MaxValue ? 300 : cheapest;
        }

        public void SetLevel(GameStatType type, int level)
        {
            int maxLvl = GetMaxLevel(type);
            upgradeLevels[type] = Mathf.Clamp(level, 0, maxLvl);
            BroadcastStatValue(type);
        }

        public bool UpgradeStat(GameStatType type)
        {
            StatUpgradeRule rule = GetRule(type);
            if (rule == null) return false;

            int currentLvl = GetLevel(type);
            int cost = UpgradeMath.CalculateCost(rule, currentLvl);

            if (cost > 0 && EconomyManager.Instance != null && EconomyManager.Instance.SpendMoney(cost))
            {
                upgradeLevels[type] = currentLvl + 1;
                BroadcastStatValue(type);
                SaveSystem.Instance?.SaveGame();
                return true;
            }

            return false;
        }

        public void SetCurrentTool(ToolDefinitionSO newTool)
        {
            currentTool = newTool;
            if (newTool != null)
            {
                GameEvents.TriggerToolChanged(newTool.toolName);
                GameEvents.TriggerStatChanged(GameStatType.CutRadius.ToString(), CutRadius);
            }
        }

        public float GetStatValue(GameStatType type, float fallback)
        {
            StatUpgradeRule rule = GetRule(type);
            if (rule == null) return fallback;
            return UpgradeMath.CalculateValue(rule, GetLevel(type));
        }

        public Dictionary<GameStatType, int> GetAllLevels()
        {
            return new Dictionary<GameStatType, int>(upgradeLevels);
        }

        public void LoadLevels(Dictionary<GameStatType, int> levels)
        {
            if (levels == null) return;
            foreach (var kvp in levels)
            {
                int maxLvl = GetMaxLevel(kvp.Key);
                upgradeLevels[kvp.Key] = Mathf.Clamp(kvp.Value, 0, maxLvl);
                BroadcastStatValue(kvp.Key);
            }
        }

        private void BroadcastStatValue(GameStatType type)
        {
            float emitted = type == GameStatType.CutRadius ? CutRadius : GetStatValue(type, 0f);
            GameEvents.TriggerStatChanged(type.ToString(), emitted);
        }
    }
}
