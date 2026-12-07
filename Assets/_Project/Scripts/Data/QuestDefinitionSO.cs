using UnityEngine;
using GardenArcade.Harvesting;

namespace GardenArcade.Data
{
    public enum QuestObjectiveType
    {
        HarvestCrops,
        EarnMoney,
        SellCrops,
        UnlockZone
    }

    /// <summary>
    /// Sıralı veya süreli görev tanımı (ScriptableObject).
    /// </summary>
    [CreateAssetMenu(fileName = "NewQuestDefinition", menuName = "GardenArcade/Quests/Quest Definition", order = 15)]
    public class QuestDefinitionSO : ScriptableObject
    {
        [Header("Görev Tanımı")]
        public string questId;
        public string title;
        [TextArea(2, 3)] public string description;

        [Header("Hedef & Koşullar")]
        public QuestObjectiveType objectiveType;
        public CropType targetCrop = CropType.PurpleFlower;
        public int targetAmount = 10;
        public string targetZoneId;

        [Header("Süre Limiti (0 = Süresiz)")]
        public float timeLimitSeconds = 0f;

        [Header("Ödül & Sıradaki Görev")]
        public int cashReward = 50;
        public QuestDefinitionSO nextQuest;
    }
}
