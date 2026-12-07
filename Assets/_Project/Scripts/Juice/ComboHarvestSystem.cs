using UnityEngine;
using GardenArcade.Core;
using GardenArcade.Harvesting;

namespace GardenArcade.Juice
{
    /// <summary>
    /// Art arda çiçek kesildiğinde (1.5 sn içinde) kombo sayacını artıran,
    /// pitch artışı, ek çarpan ve görsel tatmin (JUICE) sunan kombo sistemi.
    /// </summary>
    public class ComboHarvestSystem : MonoBehaviour
    {
        [Header("Kombo Ayarları")]
        [SerializeField] private float comboWindow = 1.5f;

        private int currentCombo = 0;
        private float lastHarvestTime = -10f;

        private void OnEnable()
        {
            GameEvents.OnItemHarvested += HandleHarvest;
        }

        private void OnDisable()
        {
            GameEvents.OnItemHarvested -= HandleHarvest;
        }

        private void Update()
        {
            if (currentCombo > 0 && Time.time - lastHarvestTime > comboWindow)
            {
                currentCombo = 0;
            }
        }

        private void HandleHarvest(CropType type, int count)
        {
            if (Time.time - lastHarvestTime <= comboWindow)
            {
                currentCombo++;
            }
            else
            {
                currentCombo = 1;
            }

            lastHarvestTime = Time.time;
            GameEvents.TriggerComboHarvested(currentCombo);

            if (currentCombo >= 2)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                Vector3 spawnPos = player != null ? player.transform.position + Vector3.up * 1.5f : transform.position;

                Color comboColor = currentCombo >= 5 ? new Color(1f, 0.25f, 0.1f) : new Color(1f, 0.75f, 0.1f);
                GameEvents.TriggerFloatingText($"COMBO x{currentCombo}!", spawnPos, comboColor);
            }
        }
    }
}
