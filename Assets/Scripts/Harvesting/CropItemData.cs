using UnityEngine;

namespace GardenArcade.Harvesting
{
    /// <summary>
    /// Hasat edilen ürün prefabına eklenir. Satış fiyatını ve ürün tipini belirler.
    /// </summary>
    public class CropItemData : MonoBehaviour
    {
        [SerializeField] private CropType cropType = CropType.PurpleFlower;
        [SerializeField] private int sellPrice = 15;
        [SerializeField] private string cropName = "Mor Çiçek";

        public CropType Type => cropType;
        public int Price => sellPrice;
        public string Name => cropName;

        public void Setup(CropType type, int price, string name)
        {
            cropType = type;
            sellPrice = price;
            cropName = name;
        }
    }
}
