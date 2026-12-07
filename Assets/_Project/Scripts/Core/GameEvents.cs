using System;
using UnityEngine;
using GardenArcade.Harvesting;

namespace GardenArcade.Core
{
    /// <summary>
    /// Merkezi ve gevşek bağlı (Decoupled) Event-Driven Mimari Olay Kanalı.
    /// UI ve sistemler manager'ları Update'te yoklamak yerine bu olaylara abone olur.
    /// </summary>
    public static class GameEvents
    {
        // Ekonomi & Kaynak Olayları
        public static event Action<int> OnMoneyChanged;
        public static void TriggerMoneyChanged(int totalMoney) => OnMoneyChanged?.Invoke(totalMoney);

        public static event Action<int> OnCashCollected;
        public static void TriggerCashCollected(int amount) => OnCashCollected?.Invoke(amount);

        // Envanter & Çanta Olayları
        public static event Action<int, int> OnBackpackChanged;
        public static void TriggerBackpackChanged(int currentCount, int maxCapacity) => OnBackpackChanged?.Invoke(currentCount, maxCapacity);

        // Hasat & Satış Olayları
        public static event Action<CropType, int> OnItemHarvested;
        public static void TriggerItemHarvested(CropType cropType, int count = 1) => OnItemHarvested?.Invoke(cropType, count);

        public static event Action<CropType, int, int> OnItemSold;
        public static void TriggerItemSold(CropType cropType, int amount, int earnedCash) => OnItemSold?.Invoke(cropType, amount, earnedCash);

        // Kombo Hasat Olayı
        public static event Action<int> OnComboHarvested;
        public static void TriggerComboHarvested(int comboCount) => OnComboHarvested?.Invoke(comboCount);

        // Harita & Bölge Açılış Olayları
        public static event Action<string> OnZoneUnlocked;
        public static void TriggerZoneUnlocked(string zoneId) => OnZoneUnlocked?.Invoke(zoneId);

        // Görev Olayları
        public static event Action<string> OnQuestCompleted;
        public static void TriggerQuestCompleted(string questId) => OnQuestCompleted?.Invoke(questId);

        public static event Action<string, int, int> OnQuestProgressUpdated;
        public static void TriggerQuestProgressUpdated(string questTitle, int current, int target) => OnQuestProgressUpdated?.Invoke(questTitle, current, target);

        // Stat & Alet Geliştirme Olayları
        public static event Action<string, float> OnStatChanged;
        public static void TriggerStatChanged(string statName, float newValue) => OnStatChanged?.Invoke(statName, newValue);

        public static event Action<string> OnToolChanged;
        public static void TriggerToolChanged(string toolName) => OnToolChanged?.Invoke(toolName);

        // Görsel Geri Bildirim & Floating Text
        public static event Action<string, Vector3, Color> OnFloatingTextRequested;
        public static void TriggerFloatingText(string text, Vector3 worldPos, Color color) => OnFloatingTextRequested?.Invoke(text, worldPos, color);

        public static event Action<Vector3, int> OnCashSpillRequested;
        public static void TriggerCashSpill(Vector3 origin, int amount) => OnCashSpillRequested?.Invoke(origin, amount);
    }
}
