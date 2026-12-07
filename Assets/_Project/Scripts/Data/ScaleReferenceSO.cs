using UnityEngine;

namespace GardenArcade.Data
{
    /// <summary>
    /// Oyun dünyasındaki tüm 3D nesnelerin ve karakterlerin ölçek referans tablosu.
    /// Farklı kaynaklardan gelen varlıkların gerçekçi ve tutarlı oranlarda olmasını garanti eder.
    /// </summary>
    [CreateAssetMenu(fileName = "ScaleReference", menuName = "GardenArcade/Scale Reference")]
    public class ScaleReferenceSO : ScriptableObject
    {
        [Header("İnsansı Karakterler (Metre)")]
        [Tooltip("Oyuncu, İşçi ve Müşteri boyu")]
        public float characterHeight = 1.85f;
        public float characterRadius = 0.45f;

        [Header("Çiçek Çalıları ve Mahsuller")]
        [Tooltip("Normal çiçek buketi yüksekliği (Gül, Mor Çiçek, Çilek)")]
        public float flowerBushHeight = 0.95f;
        [Tooltip("Ayçiçeği buketi yüksekliği (Karakterden hafif uzun)")]
        public float sunflowerBushHeight = 2.05f;
        [Tooltip("Sırt çantasındaki ve eldeki ürün boyutu")]
        public float cropItemSize = 0.32f;

        [Header("Satış Tezgahı ve Binalar")]
        [Tooltip("Tezgah masa yüzeyi yüksekliği (Karakterin bel hizası)")]
        public float counterTableHeight = 1.10f;
        [Tooltip("Tente üst yüksekliği (Karakterin kafasından rahat yüksek)")]
        public float counterCanopyHeight = 2.50f;
        [Tooltip("Kemer / Kapı geçiş yüksekliği")]
        public float archwayHeight = 3.40f;

        [Header("Çevre ve Doğa")]
        [Tooltip("Ağaç gövde ve taç yüksekliği")]
        public float treeHeight = 6.50f;
        [Tooltip("Bahçe çiti yüksekliği")]
        public float fenceHeight = 1.20f;
    }
}
