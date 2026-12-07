using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using GardenArcade.Data;
using GardenArcade.World;
using GardenArcade.Quests;

namespace GardenArcade.Core
{
    [Serializable]
    public class StatLevelEntry
    {
        public string statKey;
        public int level;
    }

    [Serializable]
    public class GameSaveData
    {
        public int saveVersion = 2;
        public int totalMoney = 50;
        public int currentToolTier = 0;
        public List<string> unlockedZones = new List<string>();
        public List<StatLevelEntry> statLevels = new List<StatLevelEntry>();
        public int questIndex = 0;
        public int questProgress = 0;
        public int dynamicQuestCounter = 0;
        public int pendingUnclaimedQuestReward = 0;
    }

    /// <summary>
    /// JSON formatında para, alet seviyesi, yükseltmeler, harita bölgeleri ve görev ilerlemesini
    /// diske yazan ve açılışta sürüm göçüyle (migration) yükleyen kalıcı kayıt sistemi.
    /// </summary>
    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }

        private string SavePath => Path.Combine(Application.persistentDataPath, "garden_save.json");

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            LoadGame();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) SaveGame();
        }

        private void OnApplicationQuit()
        {
            SaveGame();
        }

        public void SaveGame()
        {
            try
            {
                GameSaveData data = new GameSaveData();

                if (EconomyManager.Instance != null)
                {
                    data.totalMoney = EconomyManager.Instance.CurrentMoney;
                }

                if (ZoneManager.Instance != null)
                {
                    data.unlockedZones = ZoneManager.Instance.GetUnlockedZones();
                }

                if (QuestManager.Instance != null)
                {
                    data.questIndex = QuestManager.Instance.CurrentQuestIndex;
                    data.questProgress = QuestManager.Instance.GetCurrentProgress();
                    data.dynamicQuestCounter = QuestManager.Instance.GetDynamicRepeatCounter();
                    data.pendingUnclaimedQuestReward = QuestManager.Instance.GetPendingUnclaimedRewardSum();
                }

                if (PlayerStatsRuntime.Instance != null)
                {
                    data.currentToolTier = PlayerStatsRuntime.Instance.CurrentTool != null ? (int)PlayerStatsRuntime.Instance.CurrentTool.tier : 0;
                    var levels = PlayerStatsRuntime.Instance.GetAllLevels();
                    data.statLevels = new List<StatLevelEntry>();
                    foreach (var kvp in levels)
                    {
                        data.statLevels.Add(new StatLevelEntry { statKey = kvp.Key.ToString(), level = kvp.Value });
                    }
                }

                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(SavePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Kayıt sırasında hata: {ex.Message}");
            }
        }

        public void LoadGame()
        {
            try
            {
                if (!File.Exists(SavePath)) return;

                string json = File.ReadAllText(SavePath);
                GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);
                if (data == null) return;

                // Sürüm göçü (v1 -> v2): eski kayıtlarda seviye ve para korunur
                if (data.saveVersion < 2)
                {
                    data.saveVersion = 2;
                    data.questProgress = Mathf.Max(0, data.questProgress);
                }

                if (EconomyManager.Instance != null)
                {
                    EconomyManager.Instance.SetMoney(data.totalMoney);
                }

                if (ZoneManager.Instance != null && data.unlockedZones != null)
                {
                    ZoneManager.Instance.LoadUnlockedZones(data.unlockedZones);
                }

                if (PlayerStatsRuntime.Instance != null && data.statLevels != null)
                {
                    var map = new Dictionary<GameStatType, int>();
                    foreach (var item in data.statLevels)
                    {
                        if (Enum.TryParse(item.statKey, out GameStatType type))
                        {
                            map[type] = item.level;
                        }
                    }
                    PlayerStatsRuntime.Instance.LoadLevels(map);
                }

                if (QuestManager.Instance != null)
                {
                    QuestManager.Instance.LoadQuestState(
                        data.questIndex,
                        data.questProgress,
                        data.dynamicQuestCounter,
                        data.pendingUnclaimedQuestReward);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Yükleme sırasında hata: {ex.Message}");
            }
        }

        public void ResetSaveData()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    File.Delete(SavePath);
                }
                PlayerPrefs.DeleteAll();
                PlayerPrefs.Save();
                Debug.Log("<color=yellow>[SaveSystem] Tüm kayıt verileri başarıyla sıfırlandı.</color>");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Sıfırlama hatası: {ex.Message}");
            }
        }
    }
}
