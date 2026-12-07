using GardenArcade.Data;

namespace GardenArcade.Quests
{
    public enum QuestType
    {
        HarvestCount,
        SellCount,
        UnlockZone,
        ReachMoney,
        BuyTool
    }

    [System.Serializable]
    public class QuestData
    {
        public string questId;
        public string title;
        public string description;
        public int rewardCash;
        public QuestType questType;
        public QuestDifficulty difficulty;
        public float questMinutes;
        public int minTarget;
        public string targetTargetString; // e.g. "UnlockZone_Rose"
        public int targetAmount;          // e.g. 15
        public int currentProgress;
        public bool isCompleted;
        public bool isClaimed;

        public QuestData(
            string id,
            string t,
            string desc,
            int reward,
            QuestType type = QuestType.UnlockZone,
            string targetStr = "",
            int amount = 1,
            QuestDifficulty diff = QuestDifficulty.Normal,
            float minutes = 0.5f,
            int minTgt = 1)
        {
            questId = id;
            title = t;
            description = desc;
            rewardCash = reward;
            questType = type;
            difficulty = diff;
            questMinutes = minutes;
            minTarget = minTgt;
            targetTargetString = targetStr;
            targetAmount = amount;
            currentProgress = 0;
            isCompleted = false;
            isClaimed = false;
        }
    }
}
