using UnityEngine;
using TMPro;
using DG.Tweening;
using GardenArcade.Core;
using GardenArcade.Player;
using GardenArcade.World;

namespace GardenArcade.Counter
{
    /// <summary>
    /// Videodaki "$15", "$20", "$60" yazan zemin karesi.
    /// Oyuncu üzerinde bekledikçe parası saniyede birkaç banknot olarak harcanır;
    /// sayaç sıfırlandığında hedef istasyon, çalı alanı veya işçi açılır.
    /// </summary>
    public class UnlockZone : MonoBehaviour
    {
        [Header("Fiyat ve Hedef")]
        [SerializeField] private int requiredCost = 40;
        [SerializeField] private GameObject objectToUnlock;       // Açılacak sera, kovan veya işçi
        [SerializeField] private GameObject nextUnlockPad;        // Bu kilit açılınca belirecek sıradaki kilit alanı
        [SerializeField] private TextMeshPro costText;             // Fiyatı gösteren 3D metin
        [SerializeField] private ParticleSystem unlockParticles;

        [Header("Satın Alma Hızı")]
        [SerializeField] private float payInterval = 0.04f;        // Para eksilme hızı

        private int currentPaid = 0;
        private float payTimer = 0f;
        private bool isUnlocked = false;

        public void SetNextUnlockPad(GameObject nextPad)
        {
            nextUnlockPad = nextPad;
        }

        private void Start()
        {
            UpdateDisplay();
            if (ZoneManager.Instance != null)
            {
                ZoneManager.Instance.RegisterUnlockZone(this);
            }
        }

        public void RestoreAsUnlocked()
        {
            if (isUnlocked) return;
            isUnlocked = true;

            if (objectToUnlock != null)
            {
                var sector = objectToUnlock.GetComponent<GardenArcade.Map.MapSector>();
                if (sector != null)
                {
                    sector.SetUnlockedImmediate();
                }
                else
                {
                    objectToUnlock.SetActive(true);
                    objectToUnlock.transform.localScale = Vector3.one;
                }
            }

            if (nextUnlockPad != null && ZoneManager.Instance != null && !ZoneManager.Instance.IsZoneUnlocked(nextUnlockPad.name))
            {
                nextUnlockPad.SetActive(true);
            }

            gameObject.SetActive(false);
        }

        private void OnTriggerStay(Collider other)
        {
            if (isUnlocked) return;

            if (other.CompareTag("Player") || other.GetComponentInParent<PlayerController>() != null)
            {
                payTimer += Time.deltaTime;
                if (payTimer >= payInterval)
                {
                    payTimer = 0f;
                    TryMakePayment();
                }
            }
        }

        private void TryMakePayment()
        {
            if (EconomyManager.Instance == null) return;

            int remaining = requiredCost - currentPaid;
            if (EconomyManager.Instance.CurrentMoney > 0 && remaining > 0)
            {
                // Para miktarına ve kalan borca göre akıcı para akışı
                int spendChunk = 1;
                if (remaining >= 30 && EconomyManager.Instance.CurrentMoney >= 30) spendChunk = 2;
                if (remaining >= 80 && EconomyManager.Instance.CurrentMoney >= 60) spendChunk = 5;

                spendChunk = Mathf.Min(spendChunk, Mathf.Min(remaining, EconomyManager.Instance.CurrentMoney));

                if (EconomyManager.Instance.SpendMoney(spendChunk))
                {
                    currentPaid += spendChunk;
                    UpdateDisplay();

                    if (currentPaid >= requiredCost)
                    {
                        CompleteUnlock();
                    }
                }
            }
        }

        private void UpdateDisplay()
        {
            if (costText != null)
            {
                costText.text = "$" + (requiredCost - currentPaid);
            }
        }

        private void CompleteUnlock()
        {
            isUnlocked = true;

            GameEvents.TriggerZoneUnlocked(gameObject.name);

            if (unlockParticles != null)
            {
                unlockParticles.Play();
            }

            // Hedef objeyi aktif et ve yaylanarak kutla (Juicy Scale Pop / MapSector Reveal)
            if (objectToUnlock != null)
            {
                var sector = objectToUnlock.GetComponent<GardenArcade.Map.MapSector>();
                if (sector != null)
                {
                    sector.RevealSector();
                }
                else
                {
                    objectToUnlock.SetActive(true);
                    objectToUnlock.transform.localScale = Vector3.one;
                    objectToUnlock.transform.DOPunchScale(new Vector3(0.2f, 0.3f, 0.2f), 0.4f, 8, 0.5f).SetLink(objectToUnlock);
                }
            }

            // Sıradaki satın alma pedini canlandırarak aç
            if (nextUnlockPad != null && (ZoneManager.Instance == null || !ZoneManager.Instance.IsZoneUnlocked(nextUnlockPad.name)))
            {
                nextUnlockPad.SetActive(true);
                nextUnlockPad.transform.localScale = Vector3.zero;
                nextUnlockPad.transform.DOScale(Vector3.one, 0.45f).SetEase(Ease.OutBack).SetLink(nextUnlockPad);
            }

            // Satın alma zeminini küçülterek yok et
            transform.DOScale(Vector3.zero, 0.25f).SetEase(Ease.InBack).SetLink(gameObject).OnComplete(() =>
            {
                Destroy(gameObject);
            });
        }
    }
}
