using UnityEngine;

namespace GardenArcade.Data
{
    public enum ToolTier
    {
        HandSickle = 0,     // El Orağı
        Spade = 1,          // Bahçıvan Küreği (Spade3.fbx)
        VikingAxe = 2,      // Hasat Baltası (Fish1.obj)
        GoldenScythe = 3,   // Altın Tırpan
        MotorMower = 4      // Motorlu Biçici
    }

    /// <summary>
    /// Seviyeli hasat aleti tanımı (ScriptableObject).
    /// El Orağından Bahçıvan Küreğine, Baltaya ve Altın Tırpana kadar
    /// alet sıralaması, satın alma bedeli ve hasat çarpanları burada tutulur.
    /// </summary>
    [CreateAssetMenu(fileName = "ToolDefinition", menuName = "GardenArcade/Tools/Tool Definition", order = 5)]
    public class ToolDefinitionSO : ScriptableObject
    {
        [Header("Ekipman Kimliği")]
        public string toolId = "tool_sickle";
        public ToolTier tier = ToolTier.HandSickle;
        public int orderIndex = 0;
        public string toolName = "El Orağı";
        [TextArea(2, 4)]
        public string toolDescription = "Temel bahçıvan orağı. Hızlı ve kıvrak hasat.";
        public Sprite toolIcon;
        public int unlockCost = 0;

        [Header("Mekanik Özellikler & Çarpanlar")]
        public float cutRadius = 2.2f;
        public float swingSpeed = 0.12f;
        public float harvestPower = 1.0f; // Vuruş hasarı / tek vuruşta kesme gücü
        public float damageMultiplier = 1.0f; // Vuruş / hasat gücü
        public float bonusCashMultiplier = 1.0f; // Satış bonusu çarpanı

        [Header("Görsel & El Konumlandırması")]
        public GameObject modelPrefab;
        public Vector3 handOffsetPosition = Vector3.zero;
        public Vector3 handOffsetRotation = Vector3.zero;
        public Vector3 handScale = Vector3.one;

        [Header("Efektler")]
        public Color bladeGlowColor = Color.white;
        public GameObject slashVFXPrefab;
        public AudioClip slashSfx;
    }
}
