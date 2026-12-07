using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

namespace GardenArcade.Map
{
    /// <summary>
    /// Modüler bölge/arsa genişleme bileşeni (Grid Sector Expansion).
    /// Kilit açıldığında arazinin ve yapıların topraktan yaylanarak yükselmesini yönetir.
    /// </summary>
    public class MapSector : MonoBehaviour
    {
        [Header("Bölge Kimliği")]
        public string sectorId = "Sector_North";
        public string sectorDisplayName = "Kuzey Vadisi";
        public int unlockCost = 80;

        [Header("Bölge Öğeleri")]
        [SerializeField] private List<GameObject> objectsToReveal = new List<GameObject>();
        [SerializeField] private Transform sectorGroundTile;
        [SerializeField] private List<GameObject> boundaryBarriers = new List<GameObject>();

        private bool isUnlocked = false;

        public bool IsUnlocked => isUnlocked;

        public void RevealSector()
        {
            if (isUnlocked) return;
            isUnlocked = true;

            // Sınır bariyerlerini küçülterek yok et
            if (boundaryBarriers != null)
            {
                foreach (var barrier in boundaryBarriers)
                {
                    if (barrier != null)
                    {
                        barrier.transform.DOScale(Vector3.zero, 0.3f).SetEase(Ease.InBack)
                            .OnComplete(() => Destroy(barrier));
                    }
                }
            }

            // Zemin parçasının topraktan yaylanarak yükselmesi
            if (sectorGroundTile != null)
            {
                Vector3 finalPos = sectorGroundTile.position;
                sectorGroundTile.position = finalPos + Vector3.down * 3f;
                sectorGroundTile.gameObject.SetActive(true);
                sectorGroundTile.DOMove(finalPos, 0.45f).SetEase(Ease.OutBack);
            }

            // İçindeki tarlaları ve yapıları sırayla pıt pıt canlandırarak aç
            for (int i = 0; i < objectsToReveal.Count; i++)
            {
                GameObject obj = objectsToReveal[i];
                if (obj != null)
                {
                    obj.SetActive(true);
                    obj.transform.localScale = Vector3.zero;
                    obj.transform.DOScale(Vector3.one, 0.4f)
                        .SetEase(Ease.OutBack)
                        .SetDelay(0.12f * i);
                }
            }
        }

        /// <summary>
        /// Kayıtlı oyundan geri yükleme sırasında animasyon ve gecikme olmaksızın anında açar.
        /// </summary>
        public void SetUnlockedImmediate()
        {
            if (isUnlocked) return;
            isUnlocked = true;

            if (boundaryBarriers != null)
            {
                foreach (var barrier in boundaryBarriers)
                {
                    if (barrier != null) Destroy(barrier);
                }
            }

            if (sectorGroundTile != null)
            {
                sectorGroundTile.gameObject.SetActive(true);
            }

            if (objectsToReveal != null)
            {
                foreach (var obj in objectsToReveal)
                {
                    if (obj != null)
                    {
                        obj.SetActive(true);
                        obj.transform.localScale = Vector3.one;
                    }
                }
            }
        }
    }
}
