using UnityEngine;
using GardenArcade.Harvesting;

namespace GardenArcade.Data
{
    /// <summary>
    /// Görsel varlıkları (3D model ve prefab'ları) koddan tamamen ayıran ScriptableObject mimarisi.
    /// Geliştirici veya tasarımcı Unity Inspector üzerinden sürükle-bırak ile tüm görsel seti tek noktadan değiştirebilir.
    /// </summary>
    [CreateAssetMenu(fileName = "VisualPrefabSet", menuName = "GardenArcade/Visuals/Visual Prefab Set", order = 1)]
    public class VisualPrefabSetSO : ScriptableObject
    {
        [Header("Karakterler (Characters)")]
        public GameObject playerPrefab;
        public GameObject customerPrefab;
        public GameObject workerAssistantPrefab;
        public GameObject workerSpecialistPrefab;

        [Header("Hasat Edilebilir Bitkiler (Crops / Bushes)")]
        public GameObject bushPurpleFlower;
        public GameObject bushRedRose;
        public GameObject bushSunflower;
        public GameObject bushStrawberry;
        public GameObject beehiveStation;

        [Header("Taşınabilir Ürün Nesneleri (Drop / Stack Items)")]
        public GameObject itemPurpleFlower;
        public GameObject itemRedRose;
        public GameObject itemSunflower;
        public GameObject itemStrawberry;
        public GameObject itemHoneyJar;

        [Header("Ekonomi & İstasyonlar (Economy & Stations)")]
        public GameObject cashBundlePrefab;
        public GameObject checkoutCounterPrefab;
        public GameObject goldenFountainPrefab;
        public GameObject sprinklerSystemPrefab;
        public GameObject unlockZonePrefab;
        public GameObject upgradeStationPrefab;

        [Header("Çevre & Dekorasyon (Environment & Props)")]
        public GameObject stonePathwayTilePrefab;
        public GameObject picketFencePrefab;
        public GameObject archwayPrefab;
        public GameObject treePrefabA;
        public GameObject treePrefabB;

        [Header("Partikül & Görsel Efektler (Juice & VFX)")]
        public GameObject floatingTextPrefab;
        public GameObject leafCutVFXPrefab;
        public GameObject harvestPoofVFXPrefab;
        public GameObject confettiVFXPrefab;
        public GameObject waterSplashVFXPrefab;

        public GameObject GetCropBushPrefab(CropType type)
        {
            switch (type)
            {
                case CropType.PurpleFlower: return bushPurpleFlower;
                case CropType.RedRose: return bushRedRose;
                case CropType.Sunflower: return bushSunflower;
                case CropType.Strawberry: return bushStrawberry;
                case CropType.HoneyJar: return beehiveStation;
                default: return bushPurpleFlower;
            }
        }

        public GameObject GetCropItemPrefab(CropType type)
        {
            switch (type)
            {
                case CropType.PurpleFlower: return itemPurpleFlower;
                case CropType.RedRose: return itemRedRose;
                case CropType.Sunflower: return itemSunflower;
                case CropType.Strawberry: return itemStrawberry;
                case CropType.HoneyJar: return itemHoneyJar;
                default: return itemPurpleFlower;
            }
        }
    }
}
