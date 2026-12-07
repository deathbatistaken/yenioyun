using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using GardenArcade.Core;
using GardenArcade.Data;
using GardenArcade.Juice;
using GardenArcade.Counter;

namespace GardenArcade.World
{
    /// <summary>
    /// 3x3 Grid tabanlı genişleyen harita ve sektör kilit yöneticisi.
    /// Satın alınan UnlockZone'ları kalıcı olarak kaydeder, sahneye geri dönüldüğünde
    /// veya oyun yeniden açıldığında tüm açık tarlaları, işçileri ve çeşmeleri eksiksiz geri yükler.
    /// </summary>
    public class ZoneManager : MonoBehaviour
    {
        public static ZoneManager Instance { get; private set; }

        [Header("Bölge Tanımları")]
        [SerializeField] private List<ZoneDefinitionSO> zoneDefinitions = new List<ZoneDefinitionSO>();

        private readonly HashSet<string> unlockedZones = new HashSet<string>();
        private readonly List<UnlockZone> registeredZones = new List<UnlockZone>();

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else { Destroy(gameObject); return; }

            // Varsayılan merkez sektör başlangıçta açıktır
            unlockedZones.Add("Zone_Center");
            unlockedZones.Add("Zone_PurpleFlower");
        }

        private void OnEnable()
        {
            GameEvents.OnZoneUnlocked += HandleZoneUnlocked;
        }

        private void OnDisable()
        {
            GameEvents.OnZoneUnlocked -= HandleZoneUnlocked;
        }

        private void HandleZoneUnlocked(string zoneId)
        {
            if (!string.IsNullOrEmpty(zoneId))
            {
                unlockedZones.Add(zoneId);
                SaveSystem.Instance?.SaveGame();
            }
        }

        public void RegisterUnlockZone(UnlockZone zone)
        {
            if (zone == null) return;
            if (!registeredZones.Contains(zone)) registeredZones.Add(zone);

            // Eğer bu kilit alanı daha önce satın alınmışsa hemen restore et
            if (unlockedZones.Contains(zone.gameObject.name))
            {
                zone.RestoreAsUnlocked();
            }
        }

        public bool IsZoneUnlocked(string zoneId)
        {
            if (string.IsNullOrEmpty(zoneId)) return true;
            return unlockedZones.Contains(zoneId);
        }

        public bool CanUnlockZone(ZoneDefinitionSO zone)
        {
            if (zone == null) return false;
            if (IsZoneUnlocked(zone.zoneId)) return false;

            if (zone.preconditionZoneIds == null || zone.preconditionZoneIds.Count == 0) return true;

            foreach (var preId in zone.preconditionZoneIds)
            {
                if (!IsZoneUnlocked(preId)) return false;
            }
            return true;
        }

        public void UnlockZone(string zoneId, Transform sectorRoot = null, Action onComplete = null)
        {
            if (IsZoneUnlocked(zoneId)) return;

            unlockedZones.Add(zoneId);
            GameEvents.TriggerZoneUnlocked(zoneId);

            ZoneDefinitionSO def = zoneDefinitions.Find(z => z.zoneId == zoneId);
            Vector3 focusPoint = def != null ? def.worldPosition : (sectorRoot != null ? sectorRoot.position : transform.position);

            StartCoroutine(ZoneUnlockSequence(focusPoint, sectorRoot, onComplete));
        }

        private IEnumerator ZoneUnlockSequence(Vector3 focusPoint, Transform sectorRoot, Action onComplete)
        {
            // 1. Ekran JUICE darbesi
            if (CameraJuice.Instance != null)
            {
                CameraJuice.Instance.Shake(0.3f, 0.45f, 25);
                CameraJuice.Instance.PunchFOV(-4f, 0.35f);
            }

            // 2. Sektör zemin animasyonu (aşağıdan elastik çıkış)
            if (sectorRoot != null)
            {
                sectorRoot.gameObject.SetActive(true);
                Vector3 originalPos = sectorRoot.position;
                sectorRoot.position = originalPos + Vector3.down * 4f;
                sectorRoot.localScale = Vector3.one * 0.2f;

                sectorRoot.DOMove(originalPos, 0.85f).SetEase(Ease.OutBack);
                sectorRoot.DOScale(Vector3.one, 0.85f).SetEase(Ease.OutBack);
            }

            yield return new WaitForSeconds(0.9f);
            onComplete?.Invoke();
        }

        public void LoadUnlockedZones(IEnumerable<string> savedZones)
        {
            if (savedZones == null) return;
            foreach (var z in savedZones)
            {
                if (!string.IsNullOrEmpty(z)) unlockedZones.Add(z);
            }

            // Kayıtlı tüm bölgeleri aktif et
            foreach (var zone in registeredZones)
            {
                if (zone != null && unlockedZones.Contains(zone.gameObject.name))
                {
                    zone.RestoreAsUnlocked();
                }
            }

            // Sahnedeki kayıtlı UnlockZone'ları tara ve senkronize et
            UnlockZone[] sceneZones = UnityEngine.Object.FindObjectsByType<UnlockZone>(FindObjectsInactive.Include);
            foreach (var sz in sceneZones)
            {
                if (sz != null && unlockedZones.Contains(sz.gameObject.name))
                {
                    sz.RestoreAsUnlocked();
                }
            }
        }

        public List<string> GetUnlockedZones()
        {
            return new List<string>(unlockedZones);
        }
    }
}
