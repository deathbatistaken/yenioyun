using System;
using System.Collections.Generic;
using UnityEngine;
using GardenArcade.Core;
using GardenArcade.Player;
using GardenArcade.Data;
using GardenArcade.Juice;

namespace GardenArcade.Upgrades
{
    /// <summary>
    /// Modüler geliştirme yöneticisi.
    /// ScriptableObject tabanlı stat verilerini yönetir, oyuncuya ve aletlere anında uygular.
    /// </summary>
    public class UpgradeManager : MonoBehaviour
    {
        public static UpgradeManager Instance { get; private set; }

        public event Action<StatType, int, float> OnStatUpgraded;
        public event Action<ToolDataSO> OnToolTierChanged;

        private readonly Dictionary<StatType, int> currentLevels = new Dictionary<StatType, int>();

        [Header("Ekipman Tiers")]
        [SerializeField] private List<ToolDataSO> availableTools = new List<ToolDataSO>();
        private int currentToolIndex = 0;

        private PlayerController player;
        private ItemStacker stacker;
        private ToolTrimmer trimmer;

        public ToolDataSO CurrentTool => (availableTools != null && availableTools.Count > currentToolIndex) ? availableTools[currentToolIndex] : null;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);

            // Başlangıç seviyeleri
            currentLevels[StatType.PlayerMoveSpeed] = 1;
            currentLevels[StatType.BackpackCapacity] = 1;
            currentLevels[StatType.WorkerSpeed] = 1;
            currentLevels[StatType.ToolCutRadius] = 1;
        }

        private void Start()
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                player = playerObj.GetComponent<PlayerController>();
                stacker = playerObj.GetComponent<ItemStacker>();
                trimmer = playerObj.GetComponentInChildren<ToolTrimmer>();
            }
        }

        public int GetLevel(StatType type)
        {
            return currentLevels.ContainsKey(type) ? currentLevels[type] : 1;
        }

        public bool TryUpgradeStat(UpgradeDataSO data)
        {
            if (data == null || EconomyManager.Instance == null) return false;

            int currentLvl = GetLevel(data.statType);
            int cost = data.GetCost(currentLvl - 1);
            if (cost <= 0) return false; // Max level

            if (EconomyManager.Instance.SpendMoney(cost))
            {
                currentLvl++;
                currentLevels[data.statType] = currentLvl;
                float newValue = data.GetValue(currentLvl - 1);

                ApplyStatChange(data.statType, newValue);

                if (CameraJuice.Instance != null)
                {
                    CameraJuice.Instance.Shake(0.15f, 0.22f);
                    CameraJuice.Instance.PunchFOV(-2.5f, 0.2f);
                }

                OnStatUpgraded?.Invoke(data.statType, currentLvl, newValue);
                return true;
            }

            return false;
        }

        private void ApplyStatChange(StatType type, float value)
        {
            switch (type)
            {
                case StatType.PlayerMoveSpeed:
                    if (player != null) player.SetSpeed(value);
                    break;
                case StatType.BackpackCapacity:
                    if (stacker != null) stacker.SetMaxCapacity((int)value);
                    break;
                case StatType.WorkerSpeed:
                    WorkerAI[] workers = UnityEngine.Object.FindObjectsByType<WorkerAI>(FindObjectsInactive.Include);
                    foreach (var w in workers) w.SetSpeed(value);
                    break;
                case StatType.ToolCutRadius:
                    if (trimmer != null) trimmer.SetCutRadius(value);
                    break;
            }
        }

        public void EquipNextToolTier()
        {
            if (availableTools == null || currentToolIndex + 1 >= availableTools.Count) return;

            currentToolIndex++;
            ToolDataSO newTool = availableTools[currentToolIndex];
            if (trimmer != null)
            {
                trimmer.SetCutRadius(newTool.cutRadius);
            }

            if (CameraJuice.Instance != null)
            {
                CameraJuice.Instance.Shake(0.25f, 0.45f);
                CameraJuice.Instance.PunchFOV(-4f, 0.3f);
            }

            OnToolTierChanged?.Invoke(newTool);
        }
    }
}
