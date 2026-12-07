using UnityEngine;

namespace GardenArcade.Data
{
    [CreateAssetMenu(fileName = "ToolData", menuName = "GardenArcade/Tool Data")]
    public class ToolDataSO : ScriptableObject
    {
        [Header("Ekipman Kimliği")]
        public string toolName = "Rustik El Orağı";
        public int tier = 1;
        public int unlockCost = 0;

        [Header("Mekanik Özellikler")]
        public float cutRadius = 2.2f;
        public float swingSpeed = 0.12f;
        public float damageMultiplier = 1.0f;

        [Header("Görsel Özellikler")]
        public Color bladeColor = new Color(0.9f, 0.2f, 0.25f);
        public Vector3 bladeScale = new Vector3(3.4f, 0.18f, 3.4f);
    }
}
