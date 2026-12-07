using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using GardenArcade.Player;
using GardenArcade.Core;

namespace GardenArcade.Harvesting
{
    /// <summary>
    /// Merkezi ve güvenilir hasat sistemi (Harvest System).
    /// Fizik OnTrigger olaylarına bağlı kalmaksızın, her 0.1 saniyede bir Physics.OverlapSphereNonAlloc
    /// ile menzildeki olgun çalıları tarar, biçme animasyonunu tetikler ve ürünleri toplayıcının sırtına aktarır.
    /// </summary>
    public class HarvestSystem : MonoBehaviour
    {
        [Header("Hasat Alanı Ayarları")]
        [SerializeField] private float cutRadius = 2.4f;
        [SerializeField] private float checkInterval = 0.1f;
        [SerializeField] private LayerMask harvestLayerMask = ~0; // Varsayılan olarak tüm layer'lar taranır, filtre kodda yapılır
        [SerializeField] private Transform cutCenterOverride;

        [Header("Gelişmiş & Debug")]
        [SerializeField] private bool showDebugLog = true;
        [SerializeField] private bool drawGizmos = true;
        [SerializeField] private Color gizmoColor = new Color(0.1f, 0.9f, 0.3f, 0.45f);

        private ItemStacker stacker;
        private ToolTrimmer trimmer;
        private PlayerActionStateMachine stateMachine;
        private float checkTimer = 0f;
        private bool isHarvesting = false;
        private readonly Collider[] hitColliders = new Collider[16];

        public float CutRadius
        {
            get => cutRadius;
            set => cutRadius = value;
        }

        public bool ShowDebugLog
        {
            get => showDebugLog;
            set => showDebugLog = value;
        }

        public bool IsHarvesting => isHarvesting;

        private void Awake()
        {
            stacker = GetComponent<ItemStacker>() ?? GetComponentInParent<ItemStacker>();
            trimmer = GetComponentInChildren<ToolTrimmer>() ?? GetComponentInParent<ToolTrimmer>();
            stateMachine = GetComponent<PlayerActionStateMachine>() ?? GetComponentInParent<PlayerActionStateMachine>();
            if (stateMachine == null && CompareTag("Player"))
            {
                stateMachine = gameObject.AddComponent<PlayerActionStateMachine>();
            }
        }

        private void Start()
        {
            if (stacker == null) stacker = GetComponent<ItemStacker>() ?? GetComponentInParent<ItemStacker>();
            if (trimmer == null) trimmer = GetComponentInChildren<ToolTrimmer>() ?? GetComponentInParent<ToolTrimmer>();
            if (stateMachine == null) stateMachine = GetComponent<PlayerActionStateMachine>() ?? GetComponentInParent<PlayerActionStateMachine>();

            if (PlayerStatsRuntime.Instance != null && CompareTag("Player"))
            {
                cutRadius = PlayerStatsRuntime.Instance.CutRadius;
                if (trimmer != null) trimmer.SetCutRadius(cutRadius);
            }
        }

        private void OnEnable()
        {
            GameEvents.OnStatChanged += HandleStatChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnStatChanged -= HandleStatChanged;
        }

        private void HandleStatChanged(string statName, float value)
        {
            if (statName == "CutRadius")
            {
                cutRadius = value;
                if (trimmer != null) trimmer.SetCutRadius(value);
            }
        }

        private void Update()
        {
            checkTimer += Time.deltaTime;
            if (checkTimer >= checkInterval)
            {
                checkTimer = 0f;
                PerformHarvestScan();
            }
        }

        private void PerformHarvestScan()
        {
            if (stacker == null)
            {
                stacker = GetComponent<ItemStacker>() ?? GetComponentInParent<ItemStacker>();
                if (stacker == null)
                {
                    stateMachine?.NotifyFarmTargetInRange(false);
                    return;
                }
            }

            // Sırt çantası doluysa hasat etme ve farm state'ini temiz kapat
            if (stacker.IsFull)
            {
                stateMachine?.NotifyFarmTargetInRange(false);
                return;
            }

            // Eğer karakter zaten bir savurma/kesme döngüsündeyse yeni kesim başlatma ama state machine'i besle
            if (isHarvesting || (trimmer != null && trimmer.IsSwinging))
            {
                return;
            }

            if (trimmer == null) trimmer = GetComponentInChildren<ToolTrimmer>() ?? GetComponentInParent<ToolTrimmer>();

            Vector3 scanCenter = GetCutCenter();
            int hitCount = Physics.OverlapSphereNonAlloc(scanCenter, cutRadius, hitColliders, harvestLayerMask);

            HarvestableBush closestBush = null;
            float closestDist = float.MaxValue;

            // Menzildeki en yakın olgun çiçeği bul (Tekli ve hedefli hasat)
            for (int i = 0; i < hitCount; i++)
            {
                Collider col = hitColliders[i];
                if (col == null) continue;

                HarvestableBush bush = col.GetComponent<HarvestableBush>() ?? col.GetComponentInParent<HarvestableBush>();
                if (bush != null && !bush.IsHarvested && bush.gameObject.activeInHierarchy)
                {
                    float dist = Vector3.Distance(scanCenter, bush.transform.position);
                    if (dist < closestDist)
                    {
                        closestDist = dist;
                        closestBush = bush;
                    }
                }
            }

            if (closestBush != null)
            {
                stateMachine?.NotifyFarmTargetInRange(true);
                ExecuteSingleHarvest(closestBush, scanCenter);
            }
            else
            {
                stateMachine?.NotifyFarmTargetInRange(false);
            }
        }

        private void ExecuteSingleHarvest(HarvestableBush targetBush, Vector3 scanCenter)
        {
            isHarvesting = true;

            // Tüm Animator ve alet savurma geçişleri tek merkezden (PlayerActionStateMachine) tetiklenir
            stateMachine?.NotifyHarvestSwing();

            Vector3 hitPoint = targetBush.transform.position + Vector3.up * 0.4f;

            // Aletin (ToolTrimmer) yay çizerek savrulma animasyonu (animator trigger'ı tekrar tetiklenmez)
            if (trimmer != null)
            {
                trimmer.PerformSlash(targetBush, hitPoint, onImpact: () =>
                {
                    if (showDebugLog)
                    {
                        Debug.Log($"<color=green>[Harvest] Tekli çiçek hasat edildi: {targetBush.name}</color> (Menzil: {Vector3.Distance(scanCenter, targetBush.transform.position):F2}m)");
                    }
                }, onComplete: () =>
                {
                    isHarvesting = false;
                }, triggerCharacterAnimator: false);
            }
            else
            {
                // Trimmer yoksa fallback: akıcı darbe gecikmesiyle çiçeği hasat et
                DG.Tweening.DOVirtual.DelayedCall(0.10f, () =>
                {
                    if (targetBush != null && !targetBush.IsHarvested && stacker != null && !stacker.IsFull)
                    {
                        targetBush.Harvest(stacker);
                    }
                }).OnComplete(() =>
                {
                    isHarvesting = false;
                });
            }
        }

        public Vector3 GetCutCenter()
        {
            if (cutCenterOverride != null) return cutCenterOverride.position;
            if (trimmer != null) return trimmer.transform.position;
            return transform.position + transform.forward * 0.7f + Vector3.up * 0.4f;
        }

        private void OnDrawGizmos()
        {
            if (!drawGizmos) return;

            Vector3 center = Application.isPlaying ? GetCutCenter() : transform.position + transform.forward * 0.7f + Vector3.up * 0.4f;
            Gizmos.color = gizmoColor;
            Gizmos.DrawWireSphere(center, cutRadius);
        }
    }
}
