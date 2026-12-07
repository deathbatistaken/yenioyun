using System.Collections.Generic;
using UnityEngine;

namespace GardenArcade.Data
{
    /// <summary>
    /// Modüler harita genişletme sektör tanımı (ScriptableObject).
    /// Her bölgenin koordinatı, açılış maliyeti, önkoşulları ve prefab içeriği burada tutulur.
    /// </summary>
    [CreateAssetMenu(fileName = "NewZoneDefinition", menuName = "GardenArcade/Map/Zone Definition", order = 10)]
    public class ZoneDefinitionSO : ScriptableObject
    {
        [Header("Bölge Tanımı")]
        public string zoneId;
        public string displayName;
        [TextArea(2, 3)] public string description;

        [Header("Maliyet & Önkoşul")]
        public int unlockCost = 50;
        public List<string> preconditionZoneIds = new List<string>();

        [Header("Grid & Konum (24m x 24m)")]
        public Vector2Int gridCoord; // (0,0) Merkez başlangıç
        public Vector3 worldPosition;

        [Header("İçerik & Prefab")]
        public GameObject sectorContentPrefab;

        [Header("Kamera Odak Noktası")]
        public Vector3 cameraFocusPoint;

        public bool IsUnlockedByDefault => unlockCost <= 0 || preconditionZoneIds.Count == 0 && zoneId == "Zone_Center";
    }
}
