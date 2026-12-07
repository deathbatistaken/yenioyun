using UnityEngine;
using DG.Tweening;
using GardenArcade.Core;

namespace GardenArcade.Harvesting
{
    /// <summary>
    /// Zenginlik ve Şans Çeşmesi (Fountain of Wealth).
    /// Mermer basamaklı havuz ve ortasındaki altın çiçek heykeliyle
    /// periyodik olarak zemine bonus para banknotları fırlatır (Pasif gelir).
    /// </summary>
    public class GoldenFountain : MonoBehaviour
    {
        [Header("Çeşme Ayarları")]
        [SerializeField] private GameObject cashPrefab;
        [SerializeField] private Transform fountainCenter;
        [SerializeField] private Transform dropZoneCenter;
        [SerializeField] private float dropInterval = 5f;
        [SerializeField] private int cashAmountPerDrop = 25;

        private float timer = 0f;

        private void Update()
        {
            timer += Time.deltaTime;
            if (timer >= dropInterval)
            {
                timer = 0f;
                SpawnBonusCash();
            }
        }

        public void SpawnBonusCash()
        {
            Vector3 spawnOrigin = fountainCenter != null ? fountainCenter.position : transform.position + Vector3.up * 1.5f;
            Vector3 dropBase = dropZoneCenter != null ? dropZoneCenter.position : transform.position + transform.forward * 2.2f;

            // Havuzun etrafına hafif rastgele saçılma
            Vector3 targetPos = dropBase + new Vector3(
                Random.Range(-1.2f, 1.2f),
                0.1f,
                Random.Range(-1.2f, 1.2f)
            );

            GameObject cash;
            if (cashPrefab != null)
            {
                cash = Instantiate(cashPrefab, spawnOrigin, Quaternion.identity);
            }
            else
            {
                cash = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cash.name = "Bonus_Cash";
                cash.transform.position = spawnOrigin;
                cash.transform.localScale = new Vector3(0.35f, 0.05f, 0.2f);
                var col = cash.GetComponent<Collider>();
                if (col != null) col.isTrigger = true;
                var r = cash.GetComponent<Renderer>();
                if (r != null)
                {
                    var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                    m.color = new Color(0.2f, 0.85f, 0.35f);
                    r.material = m;
                }
                cash.AddComponent<CashPickup>();
            }
            cash.transform.localScale = Vector3.one * 0.1f;
            cash.transform.DOScale(Vector3.one, 0.2f).SetEase(Ease.OutQuad);

            CashPickup cashScript = cash.GetComponent<CashPickup>();
            if (cashScript != null)
            {
                cashScript.SetValue(cashAmountPerDrop);
            }

            cash.transform.DOJump(targetPos, 2.2f, 1, 0.45f)
                .SetEase(Ease.OutQuad)
                .SetLink(cash);
        }
    }
}
