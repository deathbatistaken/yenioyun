using UnityEngine;

namespace GardenArcade.Audio
{
    /// <summary>
    /// Tüm oyun ses kliplerini tek bir ScriptableObject altında toplayan ses kütüphanesi.
    /// Ses klipleri henüz atanmamış olsa bile AudioManager güvenli (null-safe) şekilde sessiz çalışır.
    /// </summary>
    [CreateAssetMenu(fileName = "SfxLibrary", menuName = "GardenArcade/Audio/SFX Library", order = 20)]
    public class SfxLibrarySO : ScriptableObject
    {
        [Header("Hasat & Alet Sesleri")]
        public AudioClip cutScythe;
        public AudioClip flowerHarvest;
        public AudioClip comboHit;

        [Header("Ekonomi & Para Sesleri")]
        public AudioClip cashPickup;
        public AudioClip cashSale;
        public AudioClip buyUpgrade;
        public AudioClip zoneUnlock;

        [Header("Görev & Kutlama Sesleri")]
        public AudioClip questComplete;
        public AudioClip buttonClick;
    }
}
