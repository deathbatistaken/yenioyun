using System.Collections;
using UnityEngine;
using DG.Tweening;
using GardenArcade.Player;
using GardenArcade.Core;

namespace GardenArcade.Harvesting
{
    public enum CropType
    {
        PurpleFlower,
        HoneyJar,
        RedRose,
        Sunflower,
        Strawberry
    }

    /// <summary>
    /// Hasat edilebilir çiçek veya çalı.
    /// Oyuncu yaklaştığında biçilir, ürün fırlatır ve belirli bir süre sonra tekrar büyür.
    /// </summary>
    public class HarvestableBush : MonoBehaviour
    {
        [Header("Ürün Ayarları")]
        [SerializeField] private CropType cropType = CropType.PurpleFlower;
        [SerializeField] private GameObject itemPrefab;
        [SerializeField] private float respawnCooldown = 3.5f;

        private float cooldownMultiplier = 1.0f;

        [Header("Görsel ve Efekt")]
        [SerializeField] private Transform visualModel;
        [SerializeField] private ParticleSystem harvestParticles;

        private bool isHarvested = false;
        private Vector3 initialScale;

        public CropType Type => cropType;
        public bool IsHarvested => isHarvested;

        private void Awake()
        {
            if (visualModel == null) visualModel = transform;
            initialScale = visualModel.localScale;
            if (initialScale.sqrMagnitude < 0.05f) initialScale = Vector3.one;
        }

        private void Start()
        {
            if (visualModel != null && visualModel.localScale.sqrMagnitude > 0.05f)
            {
                initialScale = visualModel.localScale;
            }
        }

        private void OnEnable()
        {
            if (isHarvested)
            {
                StopAllCoroutines();
                StartCoroutine(RespawnRoutine());
            }
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (visualModel != null) visualModel.DOKill();
        }

        private void OnTriggerEnter(Collider other)
        {
            CheckAndHarvest(other);
        }

        private void OnTriggerStay(Collider other)
        {
            CheckAndHarvest(other);
        }

        private void CheckAndHarvest(Collider other)
        {
            if (isHarvested) return;

            // Eğer nesnede HarvestSystem varsa, hasat sırası ve animasyonlu tekil ritim
            // HarvestSystem tarafından yönetilir, trigger üzerinden toplu hasadı engelle
            HarvestSystem hs = other.GetComponent<HarvestSystem>() ?? other.GetComponentInParent<HarvestSystem>() ?? other.GetComponentInChildren<HarvestSystem>();
            if (hs != null) return;

            PlayerController player = other.GetComponent<PlayerController>() ?? other.GetComponentInParent<PlayerController>();
            WorkerAI worker = other.GetComponent<WorkerAI>() ?? other.GetComponentInParent<WorkerAI>();
            ToolTrimmer trimmer = other.GetComponent<ToolTrimmer>() ?? other.GetComponentInParent<ToolTrimmer>() ?? other.GetComponentInChildren<ToolTrimmer>();

            if (player != null || worker != null || trimmer != null || other.CompareTag("Player"))
            {
                ItemStacker stacker = other.GetComponent<ItemStacker>() ?? other.GetComponentInParent<ItemStacker>();
                if (stacker == null && trimmer != null)
                {
                    stacker = trimmer.GetComponentInParent<ItemStacker>();
                }

                if (stacker != null && !stacker.IsFull)
                {
                    if (trimmer != null)
                    {
                        trimmer.PerformSlashVisual();
                    }

                    Harvest(stacker);
                }
            }
        }

        public void Harvest(ItemStacker stacker)
        {
            if (isHarvested) return;
            isHarvested = true;

            // Ses, kombo ve görev sistemleri için hasat olayını tetikle
            GameEvents.TriggerItemHarvested(cropType, 1);

            // Kesilme parçacık efekti
            if (harvestParticles != null)
            {
                harvestParticles.Play();
            }

            // Bitki tatmin edici şekilde hızla büzülüp kaybolur (Squash & Pop)
            visualModel.DOKill();
            visualModel.DOScale(new Vector3(initialScale.x * 1.3f, 0.05f, initialScale.z * 1.3f), 0.08f)
                .SetEase(Ease.OutQuad)
                .OnComplete(() =>
                {
                    visualModel.DOScale(Vector3.zero, 0.12f).SetEase(Ease.InBack);
                });

            // Ürünü nesne havuzundan (CropItemPool) al ve toplayıcının sırtına aktar (Sıfır GC)
            if (stacker != null)
            {
                Vector3 spawnPos = transform.position + Vector3.up * 0.6f;
                CropItemPool pool = CropItemPool.GetOrCreate();
                GameObject droppedItem = pool.SpawnItem(cropType, itemPrefab, spawnPos);

                if (droppedItem != null)
                {
                    stacker.TryAddItem(droppedItem.transform);
                }
            }

            // Yeniden büyüme sürecini başlat
            StartCoroutine(RespawnRoutine());
        }

        private GameObject CreateFallbackItem(Vector3 spawnPos)
        {
            GameObject item = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            item.name = $"CropItem_{cropType}";
            item.transform.position = spawnPos;
            item.transform.localScale = new Vector3(0.35f, 0.35f, 0.35f);
            
            Collider col = item.GetComponent<Collider>();
            if (col != null) Destroy(col);

            Color c = cropType switch
            {
                CropType.PurpleFlower => new Color(0.65f, 0.25f, 0.95f),
                CropType.HoneyJar => new Color(1.0f, 0.8f, 0.1f),
                CropType.RedRose => new Color(0.95f, 0.15f, 0.25f),
                CropType.Sunflower => new Color(1.0f, 0.75f, 0.05f),
                CropType.Strawberry => new Color(0.9f, 0.1f, 0.3f),
                _ => Color.white
            };

            Renderer r = item.GetComponent<Renderer>();
            if (r != null)
            {
                Material m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                m.color = c;
                r.material = m;
            }

            return item;
        }

        public void SetItemPrefab(GameObject prefab)
        {
            itemPrefab = prefab;
        }

        public void SetCooldownMultiplier(float mult)
        {
            cooldownMultiplier = Mathf.Clamp(mult, 0.35f, 1.0f);
        }

        private IEnumerator RespawnRoutine()
        {
            yield return new WaitForSeconds(respawnCooldown * cooldownMultiplier);

            // Tatmin edici pıt pıt büyüme animasyonu (Elastic / OutBack)
            visualModel.DOKill();
            visualModel.localScale = Vector3.zero;
            visualModel.DOScale(initialScale, 0.55f)
                .SetEase(Ease.OutElastic)
                .OnComplete(() =>
                {
                    isHarvested = false;
                });
        }
    }
}
