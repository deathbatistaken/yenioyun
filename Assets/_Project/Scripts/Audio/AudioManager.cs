using UnityEngine;
using GardenArcade.Core;
using GardenArcade.Harvesting;

namespace GardenArcade.Audio
{
    /// <summary>
    /// Merkezi, Event-Driven ve Null-Safe ses yöneticisi (AudioManager).
    /// Projedeki ses dosyası eksikliklerinde prosedürel sentezleyiciyi devreye sokar,
    /// sıfır harici varlık gereksinimiyle canlı, tatmin edici arcade sesleri sunar.
    /// Mobil titreşim (Haptics) desteği içerir.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Ses Kütüphanesi")]
        [SerializeField] private SfxLibrarySO sfxLibrary;

        [Header("Ayarlar")]
        [SerializeField] private bool sfxEnabled = true;
        [SerializeField] private bool hapticsEnabled = true;

        private AudioSource sfxSource;

        // Prosedürel sentezlenmiş yedek ses klipleri (Sıfır asset bağımlılığı)
        private AudioClip synthHarvest;
        private AudioClip synthCashPickup;
        private AudioClip synthSale;
        private AudioClip synthZoneUnlock;
        private AudioClip synthQuestComplete;
        private AudioClip synthCombo;
        private AudioClip synthUpgrade;
        private AudioClip synthButtonClick;

        public bool SfxEnabled
        {
            get => sfxEnabled;
            set => sfxEnabled = value;
        }

        public bool HapticsEnabled
        {
            get => hapticsEnabled;
            set => hapticsEnabled = value;
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                SetupAudioSource();
                InitializeSynthClips();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void SetupAudioSource()
        {
            sfxSource = GetComponent<AudioSource>();
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
            }
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f; // 2D Ses
        }

        private void InitializeSynthClips()
        {
            synthHarvest = AudioSynthesisUtility.CreateHarvestClip();
            synthCashPickup = AudioSynthesisUtility.CreateCashPickupClip();
            synthSale = AudioSynthesisUtility.CreateSaleClip();
            synthZoneUnlock = AudioSynthesisUtility.CreateZoneUnlockClip();
            synthQuestComplete = AudioSynthesisUtility.CreateQuestCompleteClip();
            synthCombo = AudioSynthesisUtility.CreateComboClip();
            synthUpgrade = AudioSynthesisUtility.CreateUpgradeClip();
            synthButtonClick = AudioSynthesisUtility.CreateButtonClickClip();
        }

        private void OnEnable()
        {
            GameEvents.OnItemHarvested += HandleHarvest;
            GameEvents.OnCashCollected += HandleCashCollected;
            GameEvents.OnItemSold += HandleSale;
            GameEvents.OnZoneUnlocked += HandleZoneUnlocked;
            GameEvents.OnQuestCompleted += HandleQuestCompleted;
            GameEvents.OnComboHarvested += HandleCombo;
            GameEvents.OnStatChanged += HandleStatChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnItemHarvested -= HandleHarvest;
            GameEvents.OnCashCollected -= HandleCashCollected;
            GameEvents.OnItemSold -= HandleSale;
            GameEvents.OnZoneUnlocked -= HandleZoneUnlocked;
            GameEvents.OnQuestCompleted -= HandleQuestCompleted;
            GameEvents.OnComboHarvested -= HandleCombo;
            GameEvents.OnStatChanged -= HandleStatChanged;
        }

        public void PlaySfx(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (!sfxEnabled || clip == null || sfxSource == null) return;
            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip, volume);
        }

        public void PlayButtonClick()
        {
            AudioClip clip = (sfxLibrary != null && sfxLibrary.buttonClick != null) ? sfxLibrary.buttonClick : synthButtonClick;
            PlaySfx(clip, 0.7f, 1f);
        }

        public void TriggerHaptic()
        {
            if (!hapticsEnabled) return;
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }

        private void HandleHarvest(CropType type, int count)
        {
            AudioClip clip = (sfxLibrary != null && sfxLibrary.flowerHarvest != null) ? sfxLibrary.flowerHarvest : synthHarvest;
            PlaySfx(clip, 0.75f, Random.Range(0.95f, 1.05f));
            TriggerHaptic();
        }

        private void HandleCashCollected(int amount)
        {
            AudioClip clip = synthCashPickup;
            PlaySfx(clip, 0.8f, Random.Range(0.98f, 1.04f));
            TriggerHaptic();
        }

        private void HandleSale(CropType type, int amount, int cash)
        {
            AudioClip clip = (sfxLibrary != null && sfxLibrary.cashSale != null) ? sfxLibrary.cashSale : synthSale;
            PlaySfx(clip, 0.9f);
        }

        private void HandleZoneUnlocked(string zoneId)
        {
            AudioClip clip = (sfxLibrary != null && sfxLibrary.zoneUnlock != null) ? sfxLibrary.zoneUnlock : synthZoneUnlock;
            PlaySfx(clip, 1f);
            TriggerHaptic();
        }

        private void HandleQuestCompleted(string questId)
        {
            AudioClip clip = (sfxLibrary != null && sfxLibrary.questComplete != null) ? sfxLibrary.questComplete : synthQuestComplete;
            PlaySfx(clip, 1f);
            TriggerHaptic();
        }

        private void HandleCombo(int combo)
        {
            AudioClip clip = (sfxLibrary != null && sfxLibrary.comboHit != null) ? sfxLibrary.comboHit : synthCombo;
            float pitch = Mathf.Clamp(1f + (combo * 0.08f), 1f, 2.2f);
            PlaySfx(clip, 0.85f, pitch);
        }

        private void HandleStatChanged(string statName, float value)
        {
            AudioClip clip = (sfxLibrary != null && sfxLibrary.buyUpgrade != null) ? sfxLibrary.buyUpgrade : synthUpgrade;
            PlaySfx(clip, 0.85f, 1f);
        }
    }
}
